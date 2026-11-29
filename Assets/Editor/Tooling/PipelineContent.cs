using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuralRumble.EditorTooling
{
    /// <summary>
    /// Pure mapping from the Dynamic Content Pipeline's JSON (Tools/DynamicContent/outputs/) to the values the
    /// wrestler definitions hold. No Editor or asset access, so it is unit-tested directly.
    /// <list type="bullet">
    /// <item><c>&lt;id&gt;_character.json</c>: <c>display_name</c> → WrestlerDefinition.fullName, <c>tagline</c> → tagline.
    /// <c>description</c> has no in-game field (Character Select shows the trading card) and is not imported.</item>
    /// <item><c>victory_messages.json</c>: each <c>{winner, text}</c> → that wrestler's victoryLines, in file order.</item>
    /// </list>
    /// </summary>
    public static class PipelineContent
    {
        [Serializable] public sealed class Provenance { public string origin; public string review_status; public string model; public string generated_at; }
        [Serializable] public sealed class CharacterJson { public string id; public string display_name; public string tagline; public Provenance provenance; }
        [Serializable] public sealed class VictoryMessage { public string winner; public string text; }
        [Serializable] public sealed class VictoryJson { public VictoryMessage[] messages; public Provenance provenance; }

        /// <summary>What one wrestler should end up with. Null members mean "no content for this field; leave it".</summary>
        public sealed class WrestlerContent
        {
            public string Id;
            public string FullName;
            public string Tagline;
            public List<string> VictoryLines;
            public readonly List<string> Sources = new List<string>();
        }

        public sealed class Plan
        {
            public readonly SortedDictionary<string, WrestlerContent> Wrestlers = new SortedDictionary<string, WrestlerContent>(StringComparer.Ordinal);
            public readonly List<string> Warnings = new List<string>();
            public readonly List<string> Notes = new List<string>();
        }

        /// <summary>Builds the import plan from (file name, JSON text) pairs. Unrecognised files are ignored.</summary>
        public static Plan Build(IEnumerable<KeyValuePair<string, string>> files)
        {
            var plan = new Plan();
            foreach (var file in files)
            {
                var name = file.Key;
                try
                {
                    if (name.EndsWith("_character.json", StringComparison.OrdinalIgnoreCase))
                        AddCharacter(plan, name, JsonUtility.FromJson<CharacterJson>(file.Value));
                    else if (string.Equals(name, "victory_messages.json", StringComparison.OrdinalIgnoreCase))
                        AddVictory(plan, name, JsonUtility.FromJson<VictoryJson>(file.Value));
                }
                catch (Exception e)
                {
                    plan.Warnings.Add($"{name}: not valid JSON ({e.Message}); skipped.");
                }
            }
            return plan;
        }

        private static void AddCharacter(Plan plan, string file, CharacterJson c)
        {
            var id = Normalize(c?.id);
            if (id == null) { plan.Warnings.Add($"{file}: no \"id\"; skipped."); return; }
            var w = Get(plan, id);
            if (!string.IsNullOrWhiteSpace(c.display_name)) w.FullName = c.display_name.Trim();
            if (!string.IsNullOrWhiteSpace(c.tagline)) w.Tagline = c.tagline.Trim();
            w.Sources.Add(file);
            plan.Notes.Add(Describe(file, c.provenance));
        }

        private static void AddVictory(Plan plan, string file, VictoryJson v)
        {
            if (v?.messages == null || v.messages.Length == 0) { plan.Warnings.Add($"{file}: no \"messages\"; skipped."); return; }
            foreach (var m in v.messages)
            {
                var id = Normalize(m?.winner);
                if (id == null || string.IsNullOrWhiteSpace(m.text)) { plan.Warnings.Add($"{file}: a message with no winner or text; skipped."); continue; }
                var w = Get(plan, id);
                if (w.VictoryLines == null) { w.VictoryLines = new List<string>(); w.Sources.Add(file); }
                w.VictoryLines.Add(m.text.Trim());
            }
            plan.Notes.Add(Describe(file, v.provenance));
        }

        private static WrestlerContent Get(Plan plan, string id)
        {
            if (!plan.Wrestlers.TryGetValue(id, out var w)) plan.Wrestlers[id] = w = new WrestlerContent { Id = id };
            return w;
        }

        /// <summary>Pipeline ids are lower-case asset names ("barry" ↔ Barry.asset).</summary>
        public static string Normalize(string id) => string.IsNullOrWhiteSpace(id) ? null : id.Trim().ToLowerInvariant();

        private static string Describe(string file, Provenance p) =>
            p == null ? $"{file}: no provenance block"
                      : $"{file}: {p.origin}, {p.review_status}, {p.model}, generated {p.generated_at}";
    }
}
