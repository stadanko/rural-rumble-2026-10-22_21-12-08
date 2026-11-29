using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RuralRumble.Core;
using RuralRumble.EditorTooling;
using UnityEditor;
using UnityEngine;

namespace RuralRumble.Tests.EditMode.Tooling
{
    /// <summary>Dynamic Content Pipeline → WrestlerDefinition import (PipelineContent / PipelineContentImporter).</summary>
    public class PipelineContentTests
    {
        private static KeyValuePair<string, string> F(string name, string json) => new KeyValuePair<string, string>(name, json);

        [Test]
        public void Character_MapsDisplayNameAndTagline_ById()
        {
            var plan = PipelineContent.Build(new[]
            {
                F("barry_character.json", "{\"id\":\"Barry\",\"display_name\":\"Barry \\\"Hot Potato\\\" Lankford\",\"tagline\":\" Retired trucker. \",\"description\":\"not imported\"}"),
            });
            var w = plan.Wrestlers["barry"];
            Assert.AreEqual("Barry \"Hot Potato\" Lankford", w.FullName);
            Assert.AreEqual("Retired trucker.", w.Tagline);
            Assert.IsNull(w.VictoryLines, "a character file carries no victory lines");
            Assert.IsEmpty(plan.Warnings);
        }

        [Test]
        public void Victory_GroupsLinesByWinner_InFileOrder()
        {
            var plan = PipelineContent.Build(new[]
            {
                F("victory_messages.json", "{\"messages\":[{\"winner\":\"barry\",\"text\":\"B1\"},{\"winner\":\"peaux\",\"text\":\"P1\"},{\"winner\":\"barry\",\"text\":\"B2\"}]}"),
            });
            CollectionAssert.AreEqual(new[] { "B1", "B2" }, plan.Wrestlers["barry"].VictoryLines);
            CollectionAssert.AreEqual(new[] { "P1" }, plan.Wrestlers["peaux"].VictoryLines);
            Assert.IsNull(plan.Wrestlers["barry"].FullName, "victory file leaves names alone");
        }

        [Test]
        public void BadOrUnknownFiles_WarnOrAreIgnored_NeverThrow()
        {
            var plan = PipelineContent.Build(new[]
            {
                F("notes.json", "{\"anything\":1}"),
                F("ghost_character.json", "{\"tagline\":\"no id\"}"),
                F("victory_messages.json", "{\"messages\":[{\"winner\":\"\",\"text\":\"x\"}]}"),
            });
            Assert.IsEmpty(plan.Wrestlers);
            Assert.AreEqual(2, plan.Warnings.Count);
        }

        /// <summary>
        /// The committed wrestler assets match the committed pipeline outputs, i.e. the game shows exactly what the
        /// pipeline produced. Fails if someone hand-edits a WrestlerDefinition or the outputs without importing.
        /// </summary>
        [Test]
        public void ProjectWrestlers_MatchPipelineOutputs()
        {
            Assume.That(Directory.Exists(PipelineContentImporter.OutputsDir), "pipeline outputs folder not present");
            var plan = PipelineContent.Build(Directory.GetFiles(PipelineContentImporter.OutputsDir, "*.json")
                .Select(p => F(Path.GetFileName(p), File.ReadAllText(p))));
            Assert.IsNotEmpty(plan.Wrestlers);

            foreach (var content in plan.Wrestlers.Values)
            {
                var def = AssetDatabase.FindAssets("t:" + nameof(WrestlerDefinition))
                    .Select(g => AssetDatabase.LoadAssetAtPath<WrestlerDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                    .SingleOrDefault(d => d != null && PipelineContent.Normalize(d.name) == content.Id);
                Assert.IsNotNull(def, $"no WrestlerDefinition for pipeline id '{content.Id}'");
                if (content.FullName != null) Assert.AreEqual(content.FullName, def.FullName, $"{def.name} full name");
                if (content.Tagline != null) Assert.AreEqual(content.Tagline, def.Tagline, $"{def.name} tagline");
                if (content.VictoryLines != null) CollectionAssert.AreEqual(content.VictoryLines, def.VictoryLines.ToList(), $"{def.name} victory lines");
            }
        }
    }
}
