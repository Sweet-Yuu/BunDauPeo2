using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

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

        // Server không biết chapter: GameData sinh từ asset thật phải đúng danh sách cố định trước khi có chapter (id, thứ tự, thưởng).
        [Test]
        public void Seed_GameDataEqualsBeforeChapters()
        {
            var fields = typeof(StageData).GetFields().Select(f => f.Name).ToArray();
            CollectionAssert.DoesNotContain(fields, "IsBoss");
            Assert.That(fields, Has.None.Contain("Chapter"));

            var data = ServerDataExport.BuildFromProject(out var errors);
            CollectionAssert.IsEmpty(errors);
            var battle = (int)StageKind.Battle;
            var story = (int)StageKind.Story;
            var potion1 = ProjectSetup.FirstClearExpPotion;
            var potion2 = ProjectSetup.RepeatExpPotion;
            // id | kind | thể lực | thưởng lần đầu (Material, Gem, ExpPotion) | thưởng đánh lại (Material, Gem, ExpPotion): bản trước chapter.
            var expected = new[]
            {
                $"st_1_story1|{story}|0|0,0,0|0,0,0",
                $"st_1_1|{battle}|10|30,150,{potion1}|30,30,{potion2}",
                $"st_1_2|{battle}|10|40,150,{potion1}|40,30,{potion2}",
                $"st_1_story2|{story}|0|0,0,0|0,0,0",
                $"st_1_3|{battle}|10|50,200,{potion1}|50,40,{potion2}",
                $"st_1_4|{battle}|10|60,200,{potion1}|60,40,{potion2}",
                $"st_1_5|{battle}|10|100,500,{potion1}|100,100,{potion2}",
            };
            var actual = data.Stages.Select(st =>
                $"{st.Id}|{st.Kind}|{st.StaminaCost}|{st.FirstClear.Material},{st.FirstClear.Gem},{st.FirstClear.ExpPotion}|{st.Repeat.Material},{st.Repeat.Gem},{st.Repeat.ExpPotion}").ToArray();
            CollectionAssert.AreEqual(expected, actual);
        }

        // Bảng StageTable và ChapterTable phải khớp: quên ghi một màn vào chapter thì StageCatalog ghép từ chapter mất màn đó.
        [Test]
        public void CheckChapterTables_ForgottenStage_IsReported()
        {
            CollectionAssert.IsEmpty(ProjectSetup.CheckSeedTables());
            var errors = ProjectSetup.CheckChapterTables(new[] { "a", "b", "c" }, new[] { new[] { "a" }, new[] { "c" } });
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("'b'", errors[0]);
            Assert.AreEqual(1, ProjectSetup.CheckChapterTables(new[] { "a" }, new[] { new[] { "a", "z" } }).Count, "màn lạ trong ChapterTable");
            Assert.AreEqual(1, ProjectSetup.CheckChapterTables(new[] { "a" }, new[] { new[] { "a" }, new[] { "a" } }).Count, "một màn ở hai chapter");
        }

        // (a) thêm dòng chapter mới vào bảng thì catalog nhận thêm; (b) sửa danh sách màn của chapter có sẵn được áp, nhưng khi đã đủ thì giữ bản user chỉnh.
        [Test]
        public void EnsureObjects_AddsMissing_KeepsUserOrderWhenComplete()
        {
            var s1 = NewStage("s1");
            var s2 = NewStage("s2");
            var s3 = NewStage("s3");
            var chapter = ScriptableObject.CreateInstance<ChapterDefinition>();
            try
            {
                new SerializedObject(chapter).FindProperty("_stages").arraySize = 0;
                Assert.IsTrue(ProjectSetup.EnsureObjects(chapter, "_stages", new Object[] { s1, s2 }));
                CollectionAssert.AreEqual(new[] { s1, s2 }, chapter.Stages);

                Assert.IsTrue(ProjectSetup.EnsureObjects(chapter, "_stages", new Object[] { s1, s2, s3 }), "màn mới trong bảng được áp");
                CollectionAssert.AreEqual(new[] { s1, s2, s3 }, chapter.Stages);

                var so = new SerializedObject(chapter);
                var list = so.FindProperty("_stages");
                list.GetArrayElementAtIndex(0).objectReferenceValue = s3;
                list.GetArrayElementAtIndex(2).objectReferenceValue = s1;
                so.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsFalse(ProjectSetup.EnsureObjects(chapter, "_stages", new Object[] { s1, s2, s3 }), "đã đủ màn: không đè thứ tự user đã chỉnh");
                CollectionAssert.AreEqual(new[] { s3, s2, s1 }, chapter.Stages);
            }
            finally
            {
                Object.DestroyImmediate(chapter);
                foreach (var s in new[] { s1, s2, s3 }) Object.DestroyImmediate(s);
            }
        }

        [Test]
        public void EnsureObjects_NewChapterRow_AppendsToCatalog_AndConfigStaysValid()
        {
            var catalog = ScriptableObject.CreateInstance<ChapterCatalog>();
            var extra = ScriptableObject.CreateInstance<ChapterDefinition>();
            try
            {
                var seeded = Config().Chapters.Items.Cast<Object>().ToArray();
                Assert.IsTrue(ProjectSetup.EnsureObjects(catalog, "_items", seeded));
                CollectionAssert.AreEqual(seeded, catalog.Items);
                Assert.IsTrue(ProjectSetup.EnsureObjects(catalog, "_items", seeded.Append(extra).ToArray()), "dòng chapter mới trong bảng");
                Assert.AreEqual(4, catalog.Items.Count);
                CollectionAssert.IsEmpty(Config().Validate(), "asset thật không đổi");
            }
            finally
            {
                Object.DestroyImmediate(catalog);
                Object.DestroyImmediate(extra);
            }
        }

        // Đổi màn thủ lĩnh trong bảng: cờ cũ phải tắt, không ép true mỗi lần chạy.
        [Test]
        public void ApplyBossFlags_MovesBossFlag()
        {
            var a = NewStage("a");
            var b = NewStage("b");
            try
            {
                ProjectSetup.ApplyBossFlags(new[] { a, b }, new[] { "a" });
                Assert.IsTrue(a.IsBoss);
                Assert.IsFalse(b.IsBoss);
                ProjectSetup.ApplyBossFlags(new[] { a, b }, new[] { "b" });
                Assert.IsFalse(a.IsBoss, "cờ cũ tắt");
                Assert.IsTrue(b.IsBoss);
                ProjectSetup.ApplyBossFlags(new[] { a, b }, new string[0]);
                Assert.IsFalse(a.IsBoss || b.IsBoss);
            }
            finally
            {
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        private static StageDefinition NewStage(string id)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            var so = new SerializedObject(stage);
            so.FindProperty("_id").stringValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
            return stage;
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
