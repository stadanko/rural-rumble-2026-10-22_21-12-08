using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RuralRumble.Core;
using UnityEditor;
using UnityEngine;

namespace RuralRumble.EditorTooling
{
    /// <summary>
    /// Lands the Dynamic Content Pipeline's approved JSON (Tools/DynamicContent/outputs/) in the game with no
    /// hand copying: it writes each wrestler's full name, tagline and victory lines into its WrestlerDefinition
    /// (Assets/Data/Wrestlers/&lt;Id&gt;.asset), which Character Select and the Victory screen already read.
    /// Runs automatically: on Editor load and whenever an output file changes (checked every 2 s), and only
    /// writes when the text differs. Manual: Rural Rumble &gt; Import Pipeline Content. Toggle the automatic
    /// import with Rural Rumble &gt; Auto-import Pipeline Content (on by default).
    /// </summary>
    [InitializeOnLoad]
    public static class PipelineContentImporter
    {
        public const string OutputsDir = "Tools/DynamicContent/outputs";
        private const string ImportMenu = "Rural Rumble/Import Pipeline Content";
        private const string AutoMenu = "Rural Rumble/Auto-import Pipeline Content";
        private const string AutoPref = "RuralRumble.PipelineContent.AutoImport";
        private const double PollSeconds = 2.0;

        private static double nextPoll;
        private static string lastStamp;

        static PipelineContentImporter()
        {
            EditorApplication.delayCall += () => { if (AutoEnabled) CheckForChanges(); };
            EditorApplication.update += Poll;
        }

        private static bool AutoEnabled
        {
            get => EditorPrefs.GetBool(AutoPref, true);
            set => EditorPrefs.SetBool(AutoPref, value);
        }

        [MenuItem(AutoMenu)] private static void ToggleAuto() => AutoEnabled = !AutoEnabled;
        [MenuItem(AutoMenu, true)] private static bool ToggleAutoValidate() { Menu.SetChecked(AutoMenu, AutoEnabled); return true; }

        [MenuItem(ImportMenu)]
        public static void ImportFromMenu() => Import(verbose: true);

        private static void Poll()
        {
            if (!AutoEnabled || EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + PollSeconds;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            CheckForChanges();
        }

        private static void CheckForChanges()
        {
            var stamp = Stamp();
            if (stamp == lastStamp) return;
            lastStamp = stamp;
            if (stamp.Length > 0) Import(verbose: false);
        }

        /// <summary>File names, sizes and write times of the outputs; changes when the pipeline writes.</summary>
        private static string Stamp()
        {
            if (!Directory.Exists(OutputsDir)) return string.Empty;
            return string.Join("|", Directory.GetFiles(OutputsDir, "*.json").OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => { var f = new FileInfo(p); return $"{f.Name}:{f.Length}:{f.LastWriteTimeUtc.Ticks}"; }));
        }

        /// <summary>Imports every output file. Returns the number of wrestler assets changed.</summary>
        public static int Import(bool verbose)
        {
            if (!Directory.Exists(OutputsDir))
            {
                if (verbose) Debug.LogWarning($"[PipelineContent] {OutputsDir} not found; nothing to import.");
                return 0;
            }

            var files = Directory.GetFiles(OutputsDir, "*.json").OrderBy(p => p, StringComparer.Ordinal)
                .Select(p => new KeyValuePair<string, string>(Path.GetFileName(p), File.ReadAllText(p)));
            var plan = PipelineContent.Build(files);
            foreach (var w in plan.Warnings) Debug.LogWarning("[PipelineContent] " + w);

            var defs = AssetDatabase.FindAssets("t:" + nameof(WrestlerDefinition))
                .Select(g => AssetDatabase.LoadAssetAtPath<WrestlerDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(d => d != null)
                .ToDictionary(d => PipelineContent.Normalize(d.name), d => d);

            var changed = new List<string>();
            foreach (var content in plan.Wrestlers.Values)
            {
                if (!defs.TryGetValue(content.Id, out var def))
                {
                    Debug.LogWarning($"[PipelineContent] No WrestlerDefinition named '{content.Id}' (from {string.Join(", ", content.Sources)}); skipped.");
                    continue;
                }
                var fields = Apply(def, content);
                if (fields.Count > 0) changed.Add($"{AssetDatabase.GetAssetPath(def)} ({string.Join(", ", fields)})");
            }

            if (changed.Count > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[PipelineContent] Imported pipeline content into {changed.Count} wrestler(s): {string.Join("; ", changed)}.\n" +
                          string.Join("\n", plan.Notes));
            }
            else if (verbose)
            {
                Debug.Log("[PipelineContent] Wrestler definitions already match the pipeline outputs; nothing changed.\n" + string.Join("\n", plan.Notes));
            }
            return changed.Count;
        }

        /// <summary>Writes the planned values into the definition's serialized fields. Returns the names of fields that changed.</summary>
        private static List<string> Apply(WrestlerDefinition def, PipelineContent.WrestlerContent content)
        {
            var so = new SerializedObject(def);
            var fields = new List<string>();

            void SetString(string prop, string value)
            {
                if (value == null) return;
                var p = so.FindProperty(prop);
                if (p == null || p.stringValue == value) return;
                p.stringValue = value;
                fields.Add(prop);
            }

            SetString("fullName", content.FullName);
            SetString("tagline", content.Tagline);

            if (content.VictoryLines != null)
            {
                var p = so.FindProperty("victoryLines");
                var current = Enumerable.Range(0, p.arraySize).Select(i => p.GetArrayElementAtIndex(i).stringValue);
                if (!current.SequenceEqual(content.VictoryLines))
                {
                    p.arraySize = content.VictoryLines.Count;
                    for (var i = 0; i < content.VictoryLines.Count; i++) p.GetArrayElementAtIndex(i).stringValue = content.VictoryLines[i];
                    fields.Add("victoryLines");
                }
            }

            if (fields.Count > 0)
            {
                so.ApplyModifiedProperties(); // records its own Undo step
                EditorUtility.SetDirty(def);
            }
            return fields;
        }
    }
}
