using BunDauPeo.Combat;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class ChapterServiceTests
    {
        // Phẳng: s1, b1 | b2, b3 | b4. Chapter 3 chỉ một màn.
        private static (CombatRig rig, ChapterService chapters) Rig(bool withChapters = true)
        {
            StageDefinition Battle(string id) => CombatTestData.Stage(id);
            var s1 = CombatTestData.Story("s1");
            var b1 = Battle("b1");
            var b2 = Battle("b2");
            var b3 = Battle("b3");
            var b4 = Battle("b4");
            var rig = new CombatRig(new[] { s1, b1, b2, b3, b4 }, configEdit: so =>
            {
                if (!withChapters) return;
                so.FindProperty("_chapters").objectReferenceValue = CombatTestData.Chapters(
                    CombatTestData.Chapter("c1", 0, 1, s1, b1),
                    CombatTestData.Chapter("c2", 0, 2, b2, b3),
                    CombatTestData.Chapter("c3", 0, 3, b4));
            });
            return (rig, new ChapterService(rig.Config, rig.Progress));
        }

        // Phẳng: b1, ải ngoài chương, b2.
        private static CombatRig OffChapterRig(bool withChapters)
        {
            var b1 = CombatTestData.Stage("b1");
            var order = CombatTestData.Stage("order");
            TestData.Edit(order, so => so.FindProperty("_offChapter").boolValue = true);
            var b2 = CombatTestData.Stage("b2");
            return new CombatRig(new[] { b1, order, b2 }, configEdit: so =>
            {
                if (withChapters) so.FindProperty("_chapters").objectReferenceValue = CombatTestData.Chapters(CombatTestData.Chapter("c1", 0, 1, b1, b2));
            });
        }

        [Test]
        public void OffChapterStage_NotInAnyChapter_NotInTheWay()
        {
            foreach (var withChapters in new[] { true, false })
            {
                var rig = OffChapterRig(withChapters);
                CollectionAssert.IsEmpty(rig.Config.Validate(), $"chapters {withChapters}");
                var chapters = new ChapterService(rig.Config, rig.Progress);
                CollectionAssert.AreEqual(new[] { "b1", "b2" }, System.Linq.Enumerable.Select(chapters.Stages(0), s => s.Id));
                Assert.AreEqual(-1, chapters.IndexOfStage("order"));
                Assert.AreEqual(StageStatus.Locked, rig.Progress.GetStatus("b2"));
                Assert.AreEqual("b2", rig.Progress.NextStage("b1").Id);
                Assert.IsNull(rig.Progress.NextStage("b2"));
                Assert.IsNull(rig.Progress.NextStage("order"));
                rig.Clear("order");
                Assert.AreEqual(StageStatus.Locked, rig.Progress.GetStatus("b2"), "the off-chapter stage opens nothing");
                rig.Clear("b1");
                Assert.AreEqual(StageStatus.Available, rig.Progress.GetStatus("b2"));
            }
        }

        [Test]
        public void OffChapterStage_OpenOnlyWhenTheQuestSaysSo()
        {
            var rig = OffChapterRig(true);
            rig.Clear("b1");
            Assert.AreEqual(StageStatus.Locked, rig.Progress.GetStatus("order"), "not assigned to a quest");
            rig.Progress.QuestStageOpen = id => id == "order";
            Assert.AreEqual(StageStatus.Available, rig.Progress.GetStatus("order"));
            rig.Clear("order");
            Assert.AreEqual(StageStatus.Cleared, rig.Progress.GetStatus("order"));
            rig.Progress.QuestStageOpen = _ => false;
            Assert.AreEqual(StageStatus.Locked, rig.Progress.GetStatus("order"), "the quest is over");
        }

        // Màn trong chương mà gắn cờ, hoặc ải ngoài chương mà xếp vào chương: hai nơi hiểu khác nhau.
        [Test]
        public void OffChapterStage_ListedInChapter_IsAnError()
        {
            var order = CombatTestData.Stage("order");
            TestData.Edit(order, so => so.FindProperty("_offChapter").boolValue = true);
            var config = CombatTestData.ConfigWith(new[] { CombatTestData.Chapter("c1", 0, 1, CombatTestData.Stage("b1"), order) });
            StringAssert.Contains("Chapters: stages of all chapters", string.Join("\n", config.Validate()));
        }

        // Save thử nghiệm cũ có id màn đã bỏ/đổi nghĩa (st_1_story1, st_1_5…): đọc được, không làm lỗi tiến trình (D-020).
        [Test]
        public void Status_SaveWithRetiredStageIds_DoesNotThrow()
        {
            var (rig, chapters) = Rig();
            foreach (var id in new[] { "st_1_story1", "st_1_story2", "st_1_5", "ch0_3" }) rig.Save.ClearedStages.Add(id);
            Assert.DoesNotThrow(() =>
            {
                for (var i = 0; i < chapters.Count; i++)
                {
                    chapters.GetStatus(i);
                    chapters.ClearedCount(i);
                    chapters.Stages(i);
                }

                chapters.DefaultIndex();
                chapters.MaxReachableIndex();
            });
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(0), "id lạ không mở màn nào");
        }

        [Test]
        public void Status_Fresh_FirstAvailableRestLocked()
        {
            var (_, chapters) = Rig();
            Assert.AreEqual(3, chapters.Count);
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(0));
            Assert.AreEqual(ChapterStatus.Locked, chapters.GetStatus(1));
            Assert.AreEqual(ChapterStatus.Locked, chapters.GetStatus(2));
        }

        [Test]
        public void Status_ClearLastStageOfChapter1_Chapter2Available()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1", "b1");
            Assert.AreEqual(ChapterStatus.Cleared, chapters.GetStatus(0));
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(1));
            Assert.AreEqual(ChapterStatus.Locked, chapters.GetStatus(2));
        }

        [Test]
        public void Status_ClearedOnlyOneOfTwo_StillAvailable()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1");
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(0));
            Assert.AreEqual(ChapterStatus.Locked, chapters.GetStatus(1));
        }

        [Test]
        public void Status_AllCleared_Cleared()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1", "b1", "b2", "b3", "b4");
            for (var i = 0; i < 3; i++) Assert.AreEqual(ChapterStatus.Cleared, chapters.GetStatus(i), $"chapter {i}");
        }

        [Test]
        public void Status_UnknownIndex_Unknown()
        {
            var (_, chapters) = Rig();
            Assert.AreEqual(ChapterStatus.Unknown, chapters.GetStatus(-1));
            Assert.AreEqual(ChapterStatus.Unknown, chapters.GetStatus(3));
        }

        [Test]
        public void ClearedCount_CountsOnlyOwnStages()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1", "b1", "b2");
            Assert.AreEqual(2, chapters.ClearedCount(0));
            Assert.AreEqual(1, chapters.ClearedCount(1));
            Assert.AreEqual(0, chapters.ClearedCount(2));
        }

        [Test]
        public void IndexOfStage_Unknown_MinusOne()
        {
            var (_, chapters) = Rig();
            Assert.AreEqual(0, chapters.IndexOfStage("b1"));
            Assert.AreEqual(1, chapters.IndexOfStage("b3"));
            Assert.AreEqual(2, chapters.IndexOfStage("b4"));
            Assert.AreEqual(-1, chapters.IndexOfStage("zzz"));
            Assert.AreEqual(-1, chapters.IndexOfStage(null));
        }

        [Test]
        public void DefaultIndex_ContainsNext()
        {
            var (rig, chapters) = Rig();
            Assert.AreEqual(0, chapters.DefaultIndex());
            rig.Clear("s1", "b1");
            Assert.AreEqual(1, chapters.DefaultIndex());
            rig.Clear("b2", "b3");
            Assert.AreEqual(2, chapters.DefaultIndex());
        }

        [Test]
        public void DefaultIndex_AllCleared_LastChapter()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1", "b1", "b2", "b3", "b4");
            Assert.AreEqual(2, chapters.DefaultIndex());
        }

        [Test]
        public void MaxReachableIndex_FirstLockedOrLast()
        {
            var (rig, chapters) = Rig();
            Assert.AreEqual(1, chapters.MaxReachableIndex());
            rig.Clear("s1", "b1");
            Assert.AreEqual(2, chapters.MaxReachableIndex());
            rig.Clear("b2", "b3", "b4");
            Assert.AreEqual(2, chapters.MaxReachableIndex(), "nothing locked: the last chapter");
        }

        [Test]
        public void AfterResetToDefaults_BackToFirstChapter()
        {
            var (rig, chapters) = Rig();
            rig.Clear("s1", "b1", "b2", "b3", "b4");
            rig.Save.ClearedStages.Clear();
            Assert.AreEqual(0, chapters.DefaultIndex());
            Assert.AreEqual(ChapterStatus.Locked, chapters.GetStatus(1));
        }

        [Test]
        public void UnknownIdInClearedStages_DoesNotBreak()
        {
            var (rig, chapters) = Rig();
            rig.Clear("zzz");
            Assert.AreEqual(0, chapters.DefaultIndex());
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(0));
            Assert.AreEqual(0, chapters.ClearedCount(0));
        }

        [Test]
        public void NoChapters_VirtualSingleChapterWithAllStages()
        {
            var (rig, chapters) = Rig(withChapters: false);
            Assert.IsFalse(chapters.HasChapters);
            Assert.AreEqual(1, chapters.Count);
            Assert.IsNull(chapters.Get(0));
            Assert.AreEqual(5, chapters.Stages(0).Count);
            Assert.AreEqual(ChapterStatus.Available, chapters.GetStatus(0));
            Assert.AreEqual(0, chapters.DefaultIndex());
            Assert.AreEqual(0, chapters.IndexOfStage("b4"));
        }

        [Test]
        public void CombatService_ExposesChapters() =>
            Assert.AreEqual(3, Rig().rig.Service.Chapters.Count);
    }
}
