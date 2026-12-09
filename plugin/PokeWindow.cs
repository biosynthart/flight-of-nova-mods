using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace NovaExplorer
{
    /// <summary>
    /// IMGUI window for live poking: search any loaded object by name or type,
    /// then read and edit its fields (including private ones) via reflection.
    /// Toggle with F1, or set [Window] Open = true in BepInEx.cfg.
    /// </summary>
    public static class PokeWindow
    {
        private const int WindowId = 190742;
        private const int MaxResults = 200;

        private static string _search = "";
        private static bool _searchByType;
        private static readonly List<UnityEngine.Object> _results = new List<UnityEngine.Object>();
        private static int _selected = -1;
        private static Vector2 _listScroll;
        private static Vector2 _fieldsScroll;
        private static readonly Dictionary<FieldInfo, string> _editBuffers = new Dictionary<FieldInfo, string>();
        private static string _status = "";

        public static void Draw()
        {
            GUILayout.Window(WindowId, new Rect(24f, 24f, 780f, 500f), DrawWindow, "Nova Poke — F1 toggles");
        }

        private static void DrawWindow(int id)
        {
            // --- search row ---
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find", GUILayout.Width(36));
            _search = GUILayout.TextField(_search, GUILayout.MinWidth(220));
            _searchByType = GUILayout.Toggle(_searchByType, "by type", GUILayout.Width(72));
            if (GUILayout.Button("Search", GUILayout.Width(70))) DoSearch();
            if (GUILayout.Button("Clear", GUILayout.Width(56)))
            {
                _results.Clear();
                _selected = -1;
                _editBuffers.Clear();
                _status = "";
            }
            GUILayout.EndHorizontal();
            GUILayout.Label(_searchByType
                ? "Type mode: matches type names in any loaded assembly (e.g. vk, PlayerBasicDataSet, Vessel)"
                : "Name mode: substring match on GameObject names");

            // --- results list ---
            _listScroll = GUILayout.BeginScrollView(_listScroll, GUILayout.Height(150));
            for (int i = 0; i < _results.Count; i++)
            {
                if (_results[i] == null) continue;
                var style = _selected == i ? GUI.skin.toggle : GUI.skin.button;
                if (GUILayout.Button(Poke.Describe(_results[i]), style))
                {
                    _selected = i;
                    _editBuffers.Clear();
                }
            }
            if (_results.Count == 0) GUILayout.Label("(no results yet — type a search term, then Search)");
            GUILayout.EndScrollView();

            // --- field editor for the selected instance ---
            var selected = Selected();
            if (selected != null) DrawFields(selected);

            // --- bottom row ---
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Dump selected to log", GUILayout.Width(170)) && selected != null)
                NovaExplorerPlugin.Log.LogInfo("[PokeWindow] " + Poke.Dump(selected, maxDepth: 3));
            GUILayout.Label(_status);
            GUILayout.EndHorizontal();

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private static UnityEngine.Object Selected() =>
            _selected >= 0 && _selected < _results.Count ? _results[_selected] : null;

        private static void DoSearch()
        {
            _results.Clear();
            _selected = -1;
            _editBuffers.Clear();

            var term = (_search ?? "").Trim();
            if (term.Length == 0) { _status = "Enter a search term first."; return; }

            var found = new List<UnityEngine.Object>();
            try
            {
                if (_searchByType)
                {
                    var types = Poke.AllTypes()
                        .Where(t => t.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                        .Where(t => typeof(UnityEngine.Object).IsAssignableFrom(t) && !t.IsAbstract)
                        .Take(32);
                    foreach (var type in types)
                        foreach (var obj in Resources.FindObjectsOfTypeAll(type))
                            if (obj != null) found.Add(obj);
                }
                else
                {
                    foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                        if (go.scene.IsValid() && go.name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                            found.Add(go);
                    foreach (var comp in Resources.FindObjectsOfTypeAll<Component>())
                        if (comp.gameObject.scene.IsValid() &&
                            comp.gameObject.name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                            found.Add(comp);
                }
            }
            catch (Exception e)
            {
                _status = "Search failed: " + e.Message;
                return;
            }

            foreach (var obj in found.Take(MaxResults)) _results.Add(obj);
            _status = found.Count > MaxResults
                ? $"{found.Count} match(es), showing first {MaxResults}."
                : $"{found.Count} match(es).";
        }

        private static void DrawFields(UnityEngine.Object target)
        {
            GUILayout.Label($"Fields of {Poke.Describe(target)}");
            _fieldsScroll = GUILayout.BeginScrollView(_fieldsScroll, GUILayout.Height(200));

            foreach (var field in Poke.InstanceFields(target.GetType()))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{Poke.ShortTypeName(field.FieldType)} {field.Name}", GUILayout.Width(290));

                object current;
                try { current = field.GetValue(target); }
                catch (Exception e)
                {
                    GUILayout.Label($"<unreadable: {e.Message}>");
                    GUILayout.EndHorizontal();
                    continue;
                }

                if (IsEditable(field.FieldType))
                {
                    if (!_editBuffers.TryGetValue(field, out var buffer))
                    {
                        buffer = current is string str ? str : Poke.FormatValue(current);
                        _editBuffers[field] = buffer;
                    }
                    var updated = GUILayout.TextField(buffer);
                    if (updated != buffer) _editBuffers[field] = updated;
                }
                else
                {
                    GUILayout.Label(Poke.FormatValue(current));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply edits", GUILayout.Width(110))) ApplyEdits(target);
            if (GUILayout.Button("Reload values", GUILayout.Width(110))) _editBuffers.Clear();
            GUILayout.EndHorizontal();
        }

        private static bool IsEditable(Type type)
        {
            var t = Poke.Unwrap(type);
            return t == typeof(string) || t.IsPrimitive || t.IsEnum ||
                   t == typeof(Vector3) || t == typeof(decimal);
        }

        private static void ApplyEdits(UnityEngine.Object target)
        {
            int applied = 0;
            var failures = new List<string>();

            foreach (var kv in _editBuffers)
            {
                try
                {
                    var value = Poke.ParseValue(kv.Value, kv.Key.FieldType);
                    kv.Key.SetValue(target, value);
                    applied++;
                }
                catch (Exception e)
                {
                    failures.Add($"{kv.Key.Name}: {e.Message}");
                }
            }

            _status = failures.Count == 0
                ? $"Applied {applied} edit(s)."
                : $"Applied {applied}, {failures.Count} failed — {string.Join(" | ", failures.Take(2))}";
            NovaExplorerPlugin.Log.LogInfo("[PokeWindow] " + _status);
        }
    }
}