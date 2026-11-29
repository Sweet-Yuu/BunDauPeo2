using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Bảng chapter tạm do ProjectSetup dựng (spec Nhiều chương mục 8) và chữ UiText khu chapter.
    public class ChapterSeedTests
    {
        private static readonly string[] FlatOrder =
            { "st_1_story1", "st_1_1", "st_1_2", "st_1_story2", "st_1_3", "st_1_4", "st_1_5" };

        private static CombatConfig Config() => AssetDatabase.LoadAssetAtPath<CombatConfig>(ProjectSetup.CombatConfigPath);

        // Dựng asset chapter trước khi kiểm (idempotent, như Setup_RerunKeepsEditedCombatValues).
        [OneTimeSetUp]
        public void BuildSeed() => ProjectSetup.Run();

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        [Test]
        public void Seed_CreatesThreeChaptersWithBossLast()
        {
            var config = Config();
            CollectionAssert.IsEmpty(config.Validate());
            Assert.AreEqual(3, config.Chapters.Items.Count);
            CollectionAssert.AreEqual(new[] { "ch0_1", "ch0_2", "ch0_3" }, config.Chapters.Items.Select(c => c.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, config.Chapters.Items.Select(c => c.Number).ToArray());

            var bosses = config.Stages.Items.Where(s => s.IsBoss).Select(s => s.Id).ToArray();
            CollectionAssert.AreEqual(new[] { "st_1_5" }, bosses);
            Assert.IsTrue(config.Chapters.Items[2].Stages[0].IsBoss);
        }

        [Test]
        public void Seed_UnionEqualsExistingStageOrder()
        {
            var config = Config();
            CollectionAssert.AreEqual(FlatOrder, config.Stages.Items.Select(s => s.Id).ToArray());
            CollectionAssert.AreEqual(FlatOrder, config.Chapters.Items.SelectMany(c => c.Stages).Select(s => s.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 3, 1 }, config.Chapters.Items.Select(c => c.Stages.Count).ToArray());
        }

        [Test]
        public void Seed_ChaptersHaveBothTitlesAndDistinctTints()
        {
            var chapters = Config().Chapters.Items;
            foreach (var c in chapters)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(c.Title), c.Id);
                Assert.IsNull(c.MapSprite, c.Id);
            }

            Assert.AreEqual(3, chapters.Select(c => c.MapTint).Distinct().Count());
        }

        // Server không biết chapter: StageData chỉ có các field cũ, GameData sinh ra vẫn đủ 7 màn đúng thứ tự.
        [Test]
        public void Seed_GameDataEqualsBeforeChapters()
        {
            var fields = typeof(StageData).GetFields().Select(f => f.Name).ToArray();
            CollectionAssert.DoesNotContain(fields, "IsBoss");
            Assert.That(fields, Has.None.Contain("Chapter"));
        }

        [Test]
        public void Seed_Rerun_IsIdempotent()
        {
            ProjectSetup.Run();
            var config = Config();
            CollectionAssert.IsEmpty(config.Validate());
            CollectionAssert.AreEqual(FlatOrder, config.Stages.Items.Select(s => s.Id).ToArray());
            Assert.AreEqual(3, config.Chapters.Items.Count);
        }

        [Test]
        public void UiText_ChapterKeys_BothLanguagesAndPlaceholders()
        {
            foreach (var key in new[] { "chapter.label", "chapter.locked_title", "chapter.locked_hint", "chapter.progress", "chapter.story_only", "chapter.boss" })
            {
                GameLanguage.Current = Language.Vi;
                Assert.AreNotEqual("#" + key, UiText.Get(key), key);
                GameLanguage.Current = Language.En;
                Assert.AreNotEqual("#" + key, UiText.Get(key), key);
            }

            GameLanguage.Current = Language.Vi;
            Assert.AreEqual("Chương 0 · Chapter 2", UiText.Format("chapter.label", 0, 2));
            Assert.AreEqual("Clear chapter 0-1 để mở", UiText.Format("chapter.locked_hint", "0-1"));
            GameLanguage.Current = Language.En;
            Assert.AreEqual("Part 0 · Chapter 2", UiText.Format("chapter.label", 0, 2));
            Assert.AreEqual("1/6 stages", UiText.Format("chapter.progress", 1, 6));
        }
    }
}
