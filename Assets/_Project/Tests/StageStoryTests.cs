using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Cốt truyện màn đánh (demo, D-020): mở khi thắng lần đầu, "đã xem" lưu ở PlayerSave.StageStorySeen, hàng chờ popup chỉ trong bộ nhớ.
    public class StageStoryTests
    {
        private static StoryScript Script()
        {
            var script = ScriptableObject.CreateInstance<StoryScript>();
            var so = new SerializedObject(script);
            var lines = so.FindProperty("_lines");
            lines.arraySize = 1;
            lines.GetArrayElementAtIndex(0).FindPropertyRelative("TextVi").stringValue = "xin chào";
            lines.GetArrayElementAtIndex(0).FindPropertyRelative("TextEn").stringValue = "hello";
            so.ApplyModifiedPropertiesWithoutUndo();
            return script;
        }

        private static StageDefinition Battle(string id, bool story)
        {
            var stage = CombatTestData.Stage(id, new[] { CombatTestData.Enemy(hp: 1) });
            if (story)
            {
                var so = new SerializedObject(stage);
                so.FindProperty("_story").objectReferenceValue = Script();
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return stage;
        }

        private static CombatRig Rig() => new CombatRig(new[] { Battle("b1", true), Battle("b2", true), Battle("b3", false) });

        private static void Win(CombatRig rig, string id)
        {
            CombatTestData.PaidWin(rig.Service, id);
            Assert.AreEqual(StageCompleteStatus.Success, rig.Progress.CompleteBattleAsync(rig.Service.Current).Sync().Status);
        }

        [Test]
        public void Fresh_NothingOpen_TotalCountsOnlyStagesWithStory()
        {
            var rig = Rig();
            Assert.AreEqual(2, rig.Progress.StoryTotal());
            Assert.AreEqual(0, rig.Progress.StoryOpened());
            Assert.AreEqual(0, rig.Progress.StoryUnseen());
            Assert.IsFalse(rig.Progress.IsStoryOpen("b1"));
        }

        [Test]
        public void FirstWin_OpensStory_QueuesPopup_AndRepeatDoesNotQueueAgain()
        {
            var rig = Rig();
            Win(rig, "b1");

            Assert.IsTrue(rig.Progress.IsStoryOpen("b1"));
            Assert.IsTrue(rig.Progress.IsStoryNew("b1"));
            Assert.AreEqual(1, rig.Progress.StoryUnseen());
            Assert.AreEqual(1, rig.Progress.PendingStoryCount);
            Assert.IsFalse(rig.Progress.TryTakePendingStory(blocked: true, out _), "a blocking popup holds it");
            Assert.IsTrue(rig.Progress.TryTakePendingStory(blocked: false, out var id));
            Assert.AreEqual("b1", id);

            Win(rig, "b1");
            Assert.AreEqual(0, rig.Progress.PendingStoryCount, "replaying a cleared stage shows no popup");
        }

        [Test]
        public void StageWithoutStory_OpensNothing()
        {
            var rig = Rig();
            rig.Clear("b1", "b2");
            Win(rig, "b3");
            Assert.IsFalse(rig.Progress.HasStory("b3"));
            Assert.AreEqual(0, rig.Progress.PendingStoryCount);
        }

        [Test]
        public void Cancel_KeepsStoryNew_UntilMarkedSeen()
        {
            var rig = Rig();
            Win(rig, "b1");
            rig.Progress.TryTakePendingStory(false, out _); // Huỷ: chỉ đóng popup
            Assert.IsTrue(rig.Progress.IsStoryNew("b1"));

            var persists = rig.PersistCalls;
            Assert.IsTrue(rig.Progress.MarkStorySeen("b1"));
            Assert.IsFalse(rig.Progress.IsStoryNew("b1"));
            Assert.IsTrue(rig.Progress.IsStorySeen("b1"));
            Assert.AreEqual(0, rig.Progress.StoryUnseen());
            Assert.AreEqual(1, rig.Progress.StoryOpened());
            Assert.Greater(rig.PersistCalls, persists, "seen flag is persisted");
            Assert.IsFalse(rig.Progress.MarkStorySeen("b1"), "second mark changes nothing");
            CollectionAssert.AreEqual(new[] { "b1" }, rig.Save.StageStorySeen);
        }

        [Test]
        public void MarkStorySeen_LockedStory_IsRefused()
        {
            var rig = Rig();
            Assert.IsFalse(rig.Progress.MarkStorySeen("b2"));
            CollectionAssert.IsEmpty(rig.Save.StageStorySeen);
        }

        [Test]
        public void ResetRuntime_ClearsPendingQueue()
        {
            var rig = Rig();
            Win(rig, "b1");
            rig.Service.ResetRuntime();
            Assert.AreEqual(0, rig.Progress.PendingStoryCount);
        }

        [Test]
        public void PlayerSave_OldJsonWithoutStageStorySeen_ReadsEmpty_AndResetClearsIt()
        {
            var old = JsonUtility.FromJson<PlayerSave>("{\"ClearedStages\":[\"st_1_story1\",\"st_1_5\"]}");
            Assert.IsNotNull(old.StageStorySeen);
            Assert.AreEqual(0, old.StageStorySeen.Count);
            Assert.IsFalse(old.DemoCapNoticeSeen);

            var save = new PlayerSave();
            save.StageStorySeen.Add("st_1_1");
            save.DemoCapNoticeSeen = true;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), save); // cách GameSession.ResetToDefaults xoá save
            Assert.AreEqual(0, save.StageStorySeen.Count);
            Assert.IsFalse(save.DemoCapNoticeSeen);
        }

        [Test]
        public void UnknownSeenIds_AreKept()
        {
            var rig = Rig();
            rig.Save.StageStorySeen.Add("st_1_story1");
            Win(rig, "b1");
            Assert.IsTrue(rig.Progress.MarkStorySeen("b1"));
            CollectionAssert.AreEqual(new[] { "st_1_story1", "b1" }, rig.Save.StageStorySeen.ToArray());
        }
    }
}
