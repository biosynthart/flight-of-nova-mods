using HarmonyLib;

namespace NovaExplorer
{
    /// <summary>
    /// Harmony patches — the main tool for observing/changing game behavior.
    ///
    /// Class + member names below match the game's (partially obfuscated) code.
    /// The decompiled sources are in ../decompiled/ — search there for the class
    /// you want to patch, then reference it directly:
    ///
    ///   [HarmonyPatch(typeof(SomeClass), "SomeMethod")]
    ///   [HarmonyPrefix]                 // runs BEFORE the original method
    ///   private static void Prefix(SomeClass __instance, ...)
    ///   {
    ///       // __instance  = the object the method is called on
    ///       // other params are injected by name; __result = return value (postfix)
    ///       // AccessTools.Field(typeof(X), "privateName").GetValue/SetValue(...) for private fields
    ///       // return false;  // skip the original method entirely
    ///   }
    /// </summary>
    public static class Patches
    {
        // --- Example 1: OBSERVE. Log the player/save manager when the game initializes it. ---
        // `vk` is the MonoBehaviour that owns the save-slot data (playersDataSet[3],
        // playerDataSet, CampaignsProgress, ...). Start() is private — Harmony finds it anyway.
        [HarmonyPatch(typeof(vk), "Start")]
        [HarmonyPostfix]
        private static void VkStart_Postfix(vk __instance)
        {
            NovaExplorerPlugin.Log.LogInfo("[Patch] vk.Start ran — player/save manager initialized.");
            NovaExplorerPlugin.Log.LogInfo("[Patch] vk state:\n" + Poke.Dump(__instance, maxDepth: 1));
        }

        // --- Example 2: READ PRIVATE STATE after the active save slot is selected. ---
        // vk.jak() copies playersDataSet[bbjd-1] -> playerDataSet (i.e. "load the chosen slot").
        // PlayerBasicDataSet fields are private, so we read them via AccessTools/reflection.
        [HarmonyPatch(typeof(vk), "jak")]
        [HarmonyPostfix]
        private static void VkJak_Postfix(vk __instance)
        {
            var dataSet = AccessTools.Field(typeof(vk), "playerDataSet").GetValue(__instance)
                          as PlayerBasicDataSet;
            if (dataSet == null) return;

            var name = AccessTools.Field(typeof(PlayerBasicDataSet), "playerName").GetValue(dataSet);
            var grade = AccessTools.Field(typeof(PlayerBasicDataSet), "playerGrade").GetValue(dataSet);
            var ashirUnlocked = AccessTools.Field(typeof(PlayerBasicDataSet), "moon_Ashir_Unlocked").GetValue(dataSet);

            NovaExplorerPlugin.Log.LogInfo(
                $"[Patch] Active slot -> player '{name}', grade {grade}, moon_Ashir_Unlocked={ashirUnlocked}");
        }

        // --- Example 3 (TEMPLATE for changing behavior): a prefix that tweaks fields. ---
        // Uncomment and adapt. Anything you set on __instance before the original runs
        // changes what the game sees. For return values, use a postfix with __result.
        //
        // [HarmonyPatch(typeof(SomeSystem), "SomeMethod")]
        // [HarmonyPrefix]
        // private static void SomeMethod_Prefix(SomeSystem __instance)
        // {
        //     AccessTools.Field(typeof(SomeSystem), "someSpeed").SetValue(__instance, 999f);
        //     // return false;  // <- uncomment to skip the original method entirely
        // }
    }
}