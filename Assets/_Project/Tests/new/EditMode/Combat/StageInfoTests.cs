using System.Linq;
using System.Reflection;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Hộp thông tin màn (spec Trận cờ 6, khung L) mở trên scene thật với dịch vụ của CombatRig.
    public class StageInfoTests
    {
        private static void WithInfo(CombatRig rig, string stageId, System.Action<StageInfoPopup, SerializedObject> check) =>
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var popup = RestaurantSceneTests.All<StageInfoPopup>(scene).Single();
                popup.Open(rig.Service, rig.Config.Stages.Items.Single(s => s.Id == stageId));
                Assert.IsTrue(popup.IsOpen);
                try
                {
                    check(popup, new SerializedObject(popup));
                }
                finally
                {
                    popup.Close();
                }
            });

        private static T Ref<T>(SerializedObject so, string field) where T : Object => (T)so.FindProperty(field).objectReferenceValue;

        private static string[] Labels(RewardPanel panel) =>
            panel.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();

        private static CombatRig Rig(int tickets = 0)
        {
            var hero = CombatTestData.Hero("a");
            var king = CombatTestData.Hero("king");
            TestData.Edit(king, so => so.FindProperty("_chessClass").intValue = (int)ChessClass.King);
            var stage = CombatTestData.Stage("b1", new[] { CombatTestData.Enemy() });
            TestData.Edit(stage, so => ChessDataSetup.WriteStage(so, 7, ChessAiLevel.Normal, new[] { (king, 0, 5), (hero, 1, 5), (hero, 2, 5) }));
            var rig = new CombatRig(new[] { stage });
            rig.Data.Items.Add(new ItemData { Id = ServerHandlers.SweepTicketId, Group = (int)ItemGroup.SweepTicket });
            if (tickets == 0) return rig;
            rig.Server.State.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, tickets));
            rig.Save.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, tickets));
            return rig;
        }

        [Test]
        public void StageInfo_ShowsEnemies_RecommendedLevel() =>
            WithInfo(Rig(), "b1", (_, so) =>
            {
                var enemies = so.FindProperty("_enemies");
                var shown = Enumerable.Range(0, enemies.arraySize).Count(i => ((Image)enemies.GetArrayElementAtIndex(i).objectReferenceValue).transform.parent.gameObject.activeSelf);
                Assert.AreEqual(3, shown);
                StringAssert.Contains("7", Ref<Text>(so, "_infoLine").text);
                Assert.IsTrue(Ref<Button>(so, "_challengeButton").interactable);
            });

        [Test]
        public void StageInfo_ShowsFixedAndOnce() =>
            WithInfo(Rig(), "b1", (_, so) =>
            {
                CollectionAssert.Contains(Labels(Ref<RewardPanel>(so, "_fixed")), UiText.Get("stage.reward_fixed"));
                CollectionAssert.Contains(Labels(Ref<RewardPanel>(so, "_once")), UiText.Get("stage.reward_once"));
                Assert.IsTrue(Labels(Ref<RewardPanel>(so, "_fixed")).Any(t => t.EndsWith("30")));
                Assert.IsTrue(Labels(Ref<RewardPanel>(so, "_once")).Any(t => t.EndsWith("150")));
                Assert.IsFalse(Ref<RewardPanel>(so, "_once").Claimed);
            });

        [Test]
        public void StageInfo_OnceClaimed_Dimmed()
        {
            var rig = Rig();
            rig.Clear("b1");
            WithInfo(rig, "b1", (_, so) =>
            {
                Assert.IsTrue(Ref<RewardPanel>(so, "_once").Claimed);
                Assert.IsFalse(Ref<RewardPanel>(so, "_fixed").Claimed, "the fixed reward is paid every time");
            });
        }

        [Test]
        public void Sweep_ButtonStates()
        {
            void Check(CombatRig rig, bool on, string line) => WithInfo(rig, "b1", (_, so) =>
            {
                Assert.AreEqual(on, Ref<Button>(so, "_sweepButton").interactable, line);
                StringAssert.Contains(line, Ref<Text>(so, "_sweepLabel").text);
            });

            Check(Rig(1), false, UiText.Get("stage.sweep_locked"));
            var none = Rig();
            none.Clear("b1");
            Check(none, false, UiText.Get("stage.sweep_no_ticket"));
            var tired = Rig(1);
            tired.Clear("b1");
            tired.SetStamina(0);
            Check(tired, false, CombatViewText.EnterFailedLine(EnterStageStatus.NotEnoughStamina));
            var ready = Rig(1);
            ready.Clear("b1");
            Check(ready, true, UiText.Format("stage.sweep_cost", "1", ready.Config.Stages.Items[0].StaminaCost));
        }

        [Test]
        public void Sweep_ShowsRewardAndRefreshesTickets()
        {
            var rig = Rig(1);
            rig.Clear("b1");
            WithInfo(rig, "b1", (popup, so) =>
            {
                typeof(StageInfoPopup).GetMethod("OnSweep", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(popup, null);

                Assert.AreEqual(0, rig.Progress.SweepTickets);
                StringAssert.Contains("30", Ref<Text>(so, "_messageText").text);
                StringAssert.Contains(UiText.Get("stage.sweep_no_ticket"), Ref<Text>(so, "_sweepLabel").text);
                Assert.IsFalse(Ref<Button>(so, "_sweepButton").interactable);
            });
        }
    }
}
