using System;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NovaExplorer
{
    /// <summary>
    /// Starter mod / exploration plugin for Flight of Nova (Unity 6000.2, Mono backend).
    ///
    /// What it does:
    ///   * Logs the structure of each scene as it loads (root GameObjects + components) —
    ///     the fastest way to learn what lives where in the game.
    ///   * Registers example Harmony patches (see Patches.cs) that observe the game's
    ///     player/save manager (obfuscated class `vk`) and the player data (PlayerBasicDataSet).
    ///   * Provides the Poke window (F1, or [Window] Open in BepInEx.cfg) for finding any
    ///     loaded object instance and reading/editing its fields live (PokeWindow.cs, Poke.cs).
    ///
    /// All output goes to:  <game>/BepInEx/LogOutput.log
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class NovaExplorerPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.jader467.novaexplorer";
        public const string PluginName = "Nova Explorer";
        public const string PluginVersion = "1.0.0";

        public static ManualLogSource Log { get; private set; }
        public static NovaExplorerPlugin Instance { get; private set; }

        private Harmony _harmony;
        private ConfigEntry<bool> _windowOpen;
        private bool _hotkeyAvailable = true;

        private void Awake()
        {
            Instance = this;
            Log = base.Logger;

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded into BepInEx.");

            _windowOpen = Config.Bind(
                "Window",
                "Open",
                false,
                "Show the poke window at startup. Press F1 in game to toggle it.");

            // Harmony patches. Wrapped in try/catch so one missing/renamed target
            // (the game re-obfuscates names on updates!) can't kill the whole plugin.
            _harmony = new Harmony(PluginGuid + ".patches");
            try
            {
                _harmony.PatchAll(typeof(Patches).Assembly);
                Log.LogInfo("Harmony patches applied.");
            }
            catch (Exception e)
            {
                Log.LogError($"Harmony patching failed: {e}");
            }

            SceneManager.activeSceneChanged += OnSceneChanged;
            LogSceneStructure(SceneManager.GetActiveScene());
        }

        private void Update()
        {
            if (!_hotkeyAvailable) return;
            try
            {
                if (Input.GetKeyDown(KeyCode.F1))
                    _windowOpen.Value = !_windowOpen.Value;
            }
            catch (Exception)
            {
                // The game may disable the legacy Input system (it uses Rewired).
                _hotkeyAvailable = false;
                Log.LogWarning("Legacy Input unavailable — set [Window] Open = true in BepInEx.cfg instead of using F1.");
            }
        }

        private void OnGUI()
        {
            if (_windowOpen.Value)
                PokeWindow.Draw();
        }

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            try { _harmony?.UnpatchSelf(); } catch { /* shutdown */ }
        }

        private void OnSceneChanged(Scene oldScene, Scene newScene) => LogSceneStructure(newScene);

        /// <summary>Logs what a scene contains: root GameObjects and their component types.</summary>
        private static void LogSceneStructure(Scene scene)
        {
            if (Log == null || !scene.IsValid()) return;
            try
            {
                var roots = scene.GetRootGameObjects();
                Log.LogInfo($"[scene] '{scene.name}' — {roots.Length} root object(s)");

                int shown = 0;
                foreach (var go in roots)
                {
                    if (shown++ >= 20)
                    {
                        Log.LogInfo("  ... (more roots not shown)");
                        break;
                    }
                    var comps = go.GetComponents<Component>()
                        .Where(c => c != null)
                        .Select(c => c.GetType().Name)
                        .Take(8);
                    Log.LogInfo($"  - {go.name}: {string.Join(", ", comps)}");
                }
            }
            catch (Exception e)
            {
                Log.LogInfo($"[scene] logging failed: {e.Message}");
            }
        }
    }
}