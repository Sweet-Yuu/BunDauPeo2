using System.Collections.Generic;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class ChapterDefinitionTests
    {
        private static StageDefinition Battle(string id = "b") => CombatTestData.Stage(id, new[] { CombatTestData.Enemy() });

        private static ChapterDefinition Valid() =>
            CombatTestData.Chapter("c", 0, 1, CombatTestData.Story("s"), Battle("b1"), Battle("b2"));

        private static List<string> Edited(ChapterDefinition chapter, System.Action<SerializedObject> edit)
        {
            TestData.Edit(chapter, edit);
            return chapter.Validate();
        }

        [Test]
        public void Validate_Valid_NoErrors() => CollectionAssert.IsEmpty(Valid().Validate());

        [Test]
        public void Validate_MissingId_Reported() =>
            Assert.That(Edited(Valid(), so => so.FindProperty("_id").stringValue = " "), Has.Some.StartsWith("Id"));

        [Test]
        public void Validate_MissingTitle_Reported() =>
            Assert.That(Edited(Valid(), so => so.FindProperty("_title").stringValue = ""), Has.Some.StartsWith("Title:"));

        [Test]
        public void Validate_MissingTitleEn_Reported() =>
            Assert.That(Edited(Valid(), so => so.FindProperty("_titleEn").stringValue = ""), Has.Some.StartsWith("TitleEn"));

        [Test]
        public void Validate_EmptyStages_Reported() =>
            Assert.That(CombatTestData.Chapter("c", 0, 1).Validate(), Has.Some.StartsWith("Stages"));

        [Test]
        public void Validate_NullStage_Reported() =>
            Assert.That(CombatTestData.Chapter("c", 0, 1, Battle(), null).Validate(), Has.Some.StartsWith("Stages[1]"));

        [Test]
        public void Validate_NumberBelowOne_Reported()
        {
            Assert.That(CombatTestData.Chapter("c", 0, 0, Battle()).Validate(), Has.Some.StartsWith("Number"));
            Assert.That(CombatTestData.Chapter("c", -1, 1, Battle()).Validate(), Has.Some.StartsWith("Part"));
        }

        [Test]
        public void Validate_NodePositionsWrongLength_Reported()
        {
            var chapter = Valid();
            Assert.That(Edited(chapter, so => so.FindProperty("_nodePositions").arraySize = 2), Has.Some.StartsWith("NodePositions"));
            Assert.That(Edited(chapter, so => so.FindProperty("_nodePositions").arraySize = 3), Has.None.StartsWith("NodePositions"));
            Assert.That(Edited(chapter, so => so.FindProperty("_nodePositions").arraySize = 0), Has.None.StartsWith("NodePositions"));
        }

        [Test]
        public void Validate_TwoBoss_Reported() =>
            Assert.That(CombatTestData.Chapter("c", 0, 1, CombatTestData.Boss(Battle("b1")), CombatTestData.Boss(Battle("b2"))).Validate(),
                Has.Some.StartsWith("Stages").And.Some.Contain("at most one"));

        [Test]
        public void Validate_BossOnStory_Reported() =>
            Assert.That(CombatTestData.Boss(CombatTestData.Story("s")).Validate(), Has.Some.StartsWith("IsBoss"));

        [Test]
        public void Validate_BossNotLastBattle_Reported() =>
            Assert.That(CombatTestData.Chapter("c", 0, 1, CombatTestData.Boss(Battle("b1")), Battle("b2")).Validate(),
                Has.Some.StartsWith("Stages[0]").And.Some.Contain("last Battle"));

        [Test]
        public void Validate_BossFollowedByStory_Ok() =>
            CollectionAssert.IsEmpty(CombatTestData.Chapter("c", 0, 1, Battle("b1"), CombatTestData.Boss(Battle("b2")), CombatTestData.Story("s")).Validate());

        [Test]
        public void StoryOnlyChapterWithBoss_ReportedByStage()
        {
            var story = CombatTestData.Boss(CombatTestData.Story("s"));
            var chapter = CombatTestData.Chapter("c", 0, 1, story);
            CollectionAssert.IsEmpty(chapter.Validate(), "the chapter itself is fine");
            Assert.That(story.Validate(), Has.Some.StartsWith("IsBoss"), "the stage reports it (CombatConfig adds both)");
        }

        [Test]
        public void OverMaxStages_IsWarningNotError()
        {
            var stages = new StageDefinition[13];
            for (var i = 0; i < stages.Length; i++) stages[i] = Battle($"b{i}");
            var chapter = CombatTestData.Chapter("c", 0, 1, stages);
            CollectionAssert.IsEmpty(chapter.Validate());
            Assert.That(chapter.Warnings(12), Has.Some.StartsWith("Stages"));
            CollectionAssert.IsEmpty(chapter.Warnings(13));
        }

        [Test]
        public void Defaults_AreSafe()
        {
            var chapter = ScriptableObject.CreateInstance<ChapterDefinition>();
            Assert.AreEqual(1, chapter.Number);
            Assert.IsNull(chapter.MapSprite);
            Assert.AreEqual(0, chapter.NodePositions.Count);
        }
    }
}
