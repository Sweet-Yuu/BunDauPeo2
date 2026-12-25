using System;
using System.Collections.Generic;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    public class CombatConfigTests
    {
        private static List<string> Validate(Action<SerializedObject> edit) => CombatTestData.Config(edit).Validate();

        [Test]
        public void Defaults_MatchSpecTable()
        {
            var c = CombatTestData.Config();
            Assert.AreEqual(100, c.MaxStamina);
            Assert.AreEqual(300, c.StaminaRegenSeconds);
        }

        [Test]
        public void Validate_Defaults_NoErrors() => CollectionAssert.IsEmpty(CombatTestData.Config().Validate());

        [Test]
        public void Validate_MaxStaminaBelowOne_Reported()
        {
            foreach (var value in new[] { 0, -1 })
                Assert.That(Validate(so => so.FindProperty("_maxStamina").intValue = value),
                    Has.Some.StartsWith("MaxStamina"), $"MaxStamina = {value}");
            Assert.That(Validate(so => so.FindProperty("_maxStamina").intValue = 1), Has.None.StartsWith("MaxStamina"));
        }

        [Test]
        public void Validate_MissingStages_Reported() =>
            Assert.That(Validate(so => so.FindProperty("_stages").objectReferenceValue = null), Has.Some.StartsWith("Stages"));

        [Test]
        public void Validate_EmptyStages_Reported() =>
            Assert.That(Validate(so => so.FindProperty("_stages").objectReferenceValue = CombatTestData.Catalog()),
                Has.Some.StartsWith("Stages").And.Some.Contains("empty"));

        [Test]
        public void Validate_DuplicateStageId_Reported()
        {
            var catalog = CombatTestData.Catalog(
                CombatTestData.Stage("dup"),
                CombatTestData.Stage("dup"));
            Assert.That(Validate(so => so.FindProperty("_stages").objectReferenceValue = catalog),
                Has.Some.StartsWith("Stages").And.Some.Contains("duplicate"));
        }

        [Test]
        public void Validate_BrokenStage_Reported()
        {
            var bad = CombatTestData.Stage("bad");
            TestData.Edit(bad, so => so.FindProperty("_staminaCost").intValue = 0);
            var catalog = CombatTestData.Catalog(bad);
            Assert.That(Validate(so => so.FindProperty("_stages").objectReferenceValue = catalog),
                Has.Some.StartsWith("Stages[0] (bad)"));
        }

        [Test]
        public void Validate_StageCostAboveMaxStamina_Reported()
        {
            foreach (var (cost, reported) in new[] { (101, true), (100, false) })
            {
                var stage = CombatTestData.Stage("st");
                TestData.Edit(stage, so => so.FindProperty("_staminaCost").intValue = cost);
                var errors = Validate(so => so.FindProperty("_stages").objectReferenceValue = CombatTestData.Catalog(stage));
                if (reported) Assert.That(errors, Has.Some.StartsWith("Stages[0] (st): StaminaCost"), $"cost {cost}");
                else Assert.That(errors, Has.None.Contains("StaminaCost"), $"cost {cost}");
            }
        }

        // 0 chia cho 0 ở StaminaService, nên phải bị chặn ở config (L-016).
        [Test]
        public void Validate_StaminaRegenNonPositive_Reported()
        {
            foreach (var value in new[] { 0, -1 })
                Assert.That(Validate(so => so.FindProperty("_staminaRegenSeconds").intValue = value),
                    Has.Some.StartsWith("StaminaRegenSeconds"), $"StaminaRegenSeconds = {value}");
            Assert.That(Validate(so => so.FindProperty("_staminaRegenSeconds").intValue = 1),
                Has.None.StartsWith("StaminaRegenSeconds"));
        }

        private static StageDefinition B(string id) => CombatTestData.Stage(id);

        private static ChapterDefinition Ch(string id, int number, params StageDefinition[] stages) =>
            CombatTestData.Chapter(id, 0, number, stages);

        [Test]
        public void Chapters_UnionEqualsStageCatalog_Ok()
        {
            StageDefinition a = B("a"), b = B("b"), c = B("c");
            CollectionAssert.IsEmpty(CombatTestData.ConfigWith(new[] { Ch("c1", 1, a, b), Ch("c2", 2, c) }).Validate());
        }

        [Test]
        public void Chapters_MissingStage_Error()
        {
            StageDefinition a = B("a"), b = B("b"), c = B("c");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 1, a), Ch("c2", 2, c) }, new[] { a, b, c });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters:"));
        }

        [Test]
        public void Chapters_ExtraStage_Error()
        {
            StageDefinition a = B("a"), b = B("b"), c = B("c");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 1, a, b), Ch("c2", 2, c) }, new[] { a, b });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters:"));
        }

        [Test]
        public void Chapters_WrongOrder_Error()
        {
            StageDefinition a = B("a"), b = B("b"), c = B("c");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 1, b, a), Ch("c2", 2, c) }, new[] { a, b, c });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters:"));
        }

        [Test]
        public void Chapters_StageInTwoChapters_Error()
        {
            StageDefinition a = B("a"), b = B("b");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 1, a, b), Ch("c2", 2, b) }, new[] { a, b });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters:"));
        }

        [Test]
        public void Chapters_DuplicateId_Error()
        {
            StageDefinition a = B("a"), b = B("b");
            var config = CombatTestData.ConfigWith(new[] { Ch("same", 1, a), Ch("same", 2, b) });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters:").And.Some.Contain("duplicate Id"));
        }

        [Test]
        public void Chapters_DuplicatePartNumber_Error()
        {
            StageDefinition a = B("a"), b = B("b");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 1, a), Ch("c2", 1, b) });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters[1]").And.Some.Contain("duplicate (Part"));
        }

        [Test]
        public void Chapters_InvalidChapter_ErrorHasChapterPrefix()
        {
            StageDefinition a = B("a");
            var config = CombatTestData.ConfigWith(new[] { Ch("c1", 0, a) });
            Assert.That(config.Validate(), Has.Some.StartsWith("Chapters[0] (c1): Number"));
        }

        [Test]
        public void Chapters_Null_VirtualSingleChapter_NoErrors()
        {
            var config = CombatTestData.Config();
            Assert.IsNull(config.Chapters);
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(12, config.MaxStagesPerChapter);
        }
    }
}
