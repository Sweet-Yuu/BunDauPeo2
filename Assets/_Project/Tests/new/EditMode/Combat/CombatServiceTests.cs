using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    public class CombatServiceTests
    {
        [Test]
        public void InvalidConfig_NullStages_ConstructorDoesNotThrow()
        {
            var config = CombatTestData.Config(so => so.FindProperty("_stages").objectReferenceValue = null);
            LogAssert.Expect(LogType.Error, new Regex("invalid config"));

            CombatService service = null;
            Assert.DoesNotThrow(() => service = CombatTestData.Service(config));

            Assert.IsFalse(service.IsRunning);
        }

        [Test]
        public void Persist_ReturnsPersistResult()
        {
            foreach (var result in new[] { true, false })
            {
                var calls = 0;
                var service = CombatTestData.Service(persist: () =>
                {
                    calls++;
                    return result;
                });

                Assert.AreEqual(result, service.Persist(), $"persist returns {result}");
                Assert.AreEqual(1, calls, $"persist returns {result}");
            }
        }

        [Test]
        public void Stamina_IsExposedByService()
        {
            var stamina = new StaminaService(new PlayerSave(), CombatTestData.Config(), () => DateTime.UtcNow);

            Assert.AreSame(stamina, CombatTestData.Service(stamina: stamina).Stamina);
            Assert.IsNotNull(CombatTestData.Service().Stamina, "the helper supplies one when a test does not care");
        }

        [Test]
        public void Progress_IsExposedByService()
        {
            var progress = new StageProgressService(new PlayerSave(), null,
                new StaminaService(new PlayerSave(), CombatTestData.Config(), () => DateTime.UtcNow), new LocalGameServer(),
                new CommandGate(_ => new System.Threading.Tasks.TaskCompletionSource<bool>().Task), _ => true);

            Assert.AreSame(progress, CombatTestData.Service(progress: progress).Progress);
            Assert.IsNotNull(CombatTestData.Service().Progress, "the helper supplies one when a test does not care");
        }

        private static CombatRig EnterRig(Action<UnityEditor.SerializedObject> configEdit = null, CharacterDefinition[] team = null) =>
            new CombatRig(new[] { CombatTestData.Stage("b1"), CombatTestData.Story("story"), CombatTestData.Stage("b2") }, team, configEdit);

        [Test]
        public void EnterStage_Success_SpendsStageCost_PersistsOnce_BuildsBattle()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(EnterStageStatus.Entered, result.Status);
            Assert.IsTrue(result.Saved);
            Assert.AreEqual(10, result.StaminaSpent);
            Assert.AreEqual(90, rig.Stamina.Current);
            Assert.AreEqual(1, rig.PersistCalls);
            Assert.AreEqual(90, rig.Snapshots[0].StaminaCurrent, "stamina was already spent when persist ran");
            Assert.AreEqual("b1", result.Battle.Stage.Id);
        }

        [Test]
        public void EnterStageAsync_Ok_TicketSet_StaminaFromServer()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(EnterStageStatus.Entered, result.Status);
            Assert.IsNotEmpty(result.Battle.Ticket);
            Assert.AreEqual(rig.Server.State.PendingTicket, result.Battle.Ticket, "the ticket is the one the server holds");
            Assert.AreEqual(90, rig.Server.State.Stamina.Current, "the server charged the stamina");
            Assert.AreEqual(90, rig.Save.Stamina.Current, "the device shows what the server returned");
            Assert.AreEqual(1, rig.Server.CommandCalls);
        }

        [Test]
        public void EnterStageAsync_NotEnoughStamina_NoServerCall()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            rig.SetStamina(9);

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(EnterStageStatus.NotEnoughStamina, result.Status);
            Assert.AreEqual(0, rig.Server.CommandCalls);
        }

        [Test]
        public void EnterStageAsync_ServerRejectsNotOwned_MapsStatus_NoSession()
        {
            // Máy tưởng đã có nhân vật, server không: server là bản chính.
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            rig.Server.State.OwnedCharacterIds.Clear();
            var before = rig.State();

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(1, rig.Server.CommandCalls);
            Assert.AreEqual(EnterStageStatus.InvalidCharacter, result.Status);
            Assert.IsNull(result.Battle);
            Assert.AreEqual(before, rig.State());
            Assert.AreEqual(0L, rig.Server.State.Stamina.AnchorUtcTicks, "nothing was charged: the bar is still full");
        }

        [Test]
        public void EnterStageAsync_Offline_NoSession_NoChange()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            var before = rig.State();
            rig.Server.FailNext(OnlineStatus.NetworkError);

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(EnterStageStatus.Offline, result.Status);
            Assert.IsNull(result.Battle);
            Assert.AreEqual(before, rig.State());
            Assert.AreEqual(0, rig.PersistCalls);
        }

        // Mất trả lời EnterStage, bấm Thử lại: thể lực trừ một lần, vé là vé server giữ, server nhận hai lệnh cùng RequestId.
        [Test]
        public void EnterStage_LostReplyThenRetry_StaminaOnce_SameTicket()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            var lost = 0;
            rig.Gate.Lost += retry =>
            {
                lost++;
                retry();
            };
            rig.Server.LoseNextReply();

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual(1, lost, "the player saw the Lost box once and pressed Retry");
            Assert.AreEqual(EnterStageStatus.Entered, result.Status);
            Assert.AreEqual(90, rig.Server.State.Stamina.Current, "charged once, not twice");
            Assert.AreEqual(90, rig.Save.Stamina.Current);
            Assert.AreEqual(rig.Server.State.PendingTicket, result.Battle.Ticket, "the retry got the first ticket back");
            Assert.AreEqual(2, rig.Server.CommandCalls, "the lost send plus the retry");
        }

        [Test]
        public void EnterStage_Success_AddsExpEqualToStaminaCost()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });

            rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.AreEqual((2, 0L), (rig.PlayerLevel.Level, rig.PlayerLevel.Exp), "10 EXP is exactly level 2");
            Assert.AreEqual(10, rig.Save.PlayerExp);
            Assert.AreEqual(1, rig.PersistCalls, "the EXP is saved by the same persist as the entry");
        }

        [Test]
        public void EnterStage_Rejected_AddsNoExp()
        {
            var lowStamina = new CombatRig(new[] { CombatTestData.Stage("b1") });
            lowStamina.SetStamina(9);
            Assert.AreEqual(EnterStageStatus.NotEnoughStamina, lowStamina.Service.EnterStageAsync("b1", lowStamina.Team).Sync().Status);
            Assert.AreEqual(0, lowStamina.Save.PlayerExp, "not enough stamina");

            var locked = EnterRig();
            Assert.AreEqual(EnterStageStatus.Locked, locked.Service.EnterStageAsync("b2", locked.Team).Sync().Status);
            Assert.AreEqual(0, locked.Save.PlayerExp, "locked stage");

            var noTeam = new CombatRig(new[] { CombatTestData.Stage("b1") }, new CharacterDefinition[0]);
            Assert.AreEqual(EnterStageStatus.EmptyTeam, noTeam.Service.EnterStageAsync("b1", noTeam.Team).Sync().Status);
            Assert.AreEqual(0, noTeam.Save.PlayerExp, "empty team");
        }

        [Test]
        public void EnterStage_Offline_AddsNoExp()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            rig.Server.FailNext(OnlineStatus.NetworkError);

            Assert.AreEqual(EnterStageStatus.Offline, rig.Service.EnterStageAsync("b1", rig.Team).Sync().Status);

            Assert.AreEqual(0, rig.Save.PlayerExp);
        }

        [Test]
        public void EnterStage_LostReplyRetrySameRequest_AddsExpOnce()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            rig.Gate.Lost += retry => retry();
            rig.Server.LoseNextReply();

            Assert.AreEqual(EnterStageStatus.Entered, rig.Service.EnterStageAsync("b1", rig.Team).Sync().Status);

            Assert.AreEqual(10, rig.Save.PlayerExp, "10 stamina = 10 EXP once, not twice");
        }

        [Test]
        public void EnterStage_StarredCharacter_HasScaledStats()
        {
            var rig = EnterRig();
            rig.StarUp("a", 1);

            // Trận cờ: Vua của rig 3000 máu, 1000 tấn công, mỗi sao +10%.
            var king = rig.Enter("b1").State.Pieces.Single(p => p.CharacterId == "a");
            Assert.AreEqual((3300, 1100), (king.MaxHp, king.Attack));
        }

        [Test]
        public void EnterStage_EachStageRejection_SpendsNothing_PersistsNothing()
        {
            var bad = CombatTestData.Stage("bad");
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1"), CombatTestData.Story("story"), bad, CombatTestData.Stage("b2") });
            var before = rig.State();

            void Check(string name, string id, EnterStageStatus expected)
            {
                var result = rig.Service.EnterStageAsync(id, rig.Team).Sync();
                Assert.AreEqual(expected, result.Status, name);
                Assert.IsNull(result.Battle, name);
                Assert.IsFalse(result.Saved, name);
                Assert.AreEqual(before, rig.State(), name);
                Assert.AreEqual(0, rig.PersistCalls, name);
            }

            Check("unknown id", "nope", EnterStageStatus.Unknown);
            rig.Clear("b1");
            before = rig.State();
            Check("story stage", "story", EnterStageStatus.WrongKind);
            rig.Clear("story");
            // Màn hỏng sau khi dịch vụ đã dựng (config hỏng ngay từ đầu thì IsRunning = false và EnterStage dừng ở InvalidConfig).
            TestData.Edit(bad, so => so.FindProperty("_staminaCost").intValue = 0);
            before = rig.State();
            Check("broken stage", "bad", EnterStageStatus.Invalid);
            rig.Save.ClearedStages.Clear();
            rig.Server.State.ClearedStages.Clear();
            before = rig.State();
            Check("locked stage", "b2", EnterStageStatus.Locked);

            rig.Clear("b1", "story", "bad");
            rig.SetStamina(9);
            before = rig.State();
            Check("stamina 9", "b2", EnterStageStatus.NotEnoughStamina);

            foreach (var hero in rig.Roster.GetBattleTeam().ToArray()) rig.Roster.RemoveFromTeam(hero.Id);
            Check("empty team (stamina is also short, team is checked first)", "b2", EnterStageStatus.EmptyTeam);
        }

        [Test]
        public void EnterStage_FormationWithoutKing_SpendsNothing()
        {
            var rig = EnterRig();
            var before = rig.State();

            // Bỏ Vua (quân đầu của rig): đội không vào trận được.
            var result = rig.Service.EnterStageAsync("b1", rig.Team.Skip(1).ToList()).Sync();

            Assert.AreEqual(EnterStageStatus.BadFormation, result.Status);
            Assert.AreEqual(0, rig.Server.CommandCalls);
            Assert.IsNull(result.Battle);
            Assert.AreEqual(before, rig.State());
            Assert.AreEqual(100, rig.Stamina.Current);
            Assert.AreEqual(0, rig.PersistCalls);
        }

        [Test]
        public void EnterStage_InvalidConfig_SpendsNothing()
        {
            LogAssert.Expect(LogType.Error, new Regex("invalid config"));
            var rig = EnterRig(so => so.FindProperty("_maxStamina").intValue = 0);
            var before = rig.State();

            var result = rig.Service.EnterStageAsync("b1", rig.Team).Sync();

            Assert.IsFalse(rig.Service.IsRunning);
            Assert.AreEqual(EnterStageStatus.InvalidConfig, result.Status);
            Assert.AreEqual(before, rig.State());
            Assert.AreEqual(0, rig.PersistCalls);
        }

        [Test]
        public void EnterStage_BrokenStaminaConfig_InvalidConfig_NoThrow()
        {
            foreach (var field in new[] { "_staminaRegenSeconds", "_maxStamina" })
            {
                LogAssert.Expect(LogType.Error, new Regex("invalid config"));
                CombatRig rig = null;
                Assert.DoesNotThrow(() => rig = EnterRig(so => so.FindProperty(field).intValue = 0), $"{field} = 0");

                Assert.IsFalse(rig.Service.IsRunning, $"{field} = 0");
                Assert.AreEqual(EnterStageStatus.InvalidConfig, rig.Service.EnterStageAsync("b1", rig.Team).Sync().Status, $"{field} = 0");
                Assert.AreEqual(0, rig.PersistCalls, $"{field} = 0");
            }
        }

        [Test]
        public void EnterStage_Again_ChargesAgain_NewTicket()
        {
            var rig = new CombatRig(new[] { CombatTestData.Stage("b1") });
            var first = rig.Enter("b1");
            var again = rig.Enter("b1");

            Assert.AreNotEqual(first.Ticket, again.Ticket, "leaving a battle and entering again is a new ticket");
            Assert.AreEqual(80, rig.Stamina.Current);
            Assert.AreEqual(2, rig.PersistCalls);
        }

        [Test]
        public void EnterStage_SpendsTheStagesOwnCost()
        {
            var stage = CombatTestData.Stage("big");
            TestData.Edit(stage, so => so.FindProperty("_staminaCost").intValue = 25);
            var rig = new CombatRig(new[] { stage });

            var result = rig.Service.EnterStageAsync("big", rig.Team).Sync();

            Assert.AreEqual(EnterStageStatus.Entered, result.Status);
            Assert.AreEqual(25, result.StaminaSpent);
            Assert.AreEqual(75, rig.Stamina.Current);
        }
    }
}
