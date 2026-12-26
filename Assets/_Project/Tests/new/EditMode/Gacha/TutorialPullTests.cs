using System;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Lượt gacha đầu của bài hướng dẫn (spec hành trình 5.1): miễn phí, một lần, luôn ra nhân vật ghi trong dữ liệu.
    public class TutorialPullTests
    {
        // Trong GachaRulesTests.Data() đây là một nhân vật SR.
        const string Gift = "s0";
        static readonly DateTime Now = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc);

        GameData _data;
        ServerState _s;

        [SetUp]
        public void SetUp()
        {
            _data = GachaRulesTests.Data();
            _data.Leveling = CafeTestData.Data().Leveling;
            _data.NewGame = new NewGameData { FirstPullBannerId = "b", FirstPullCharacterId = Gift };
            _data.Missions.Add(new MissionData { Id = "first_pull_mission", Tab = 1, Counter = MissionRules.CounterGachaEver, Target = 1 });
            _data.Missions.Add(new MissionData { Id = "pull_today", Counter = MissionRules.CounterPulls, Target = 1 });
            _s = CafeTestData.State(3);
            _s.Gem = 1500;
        }

        // Random null: lượt này không được tung gì.
        HandlerOutcome Pull() => ServerHandlers.TutorialPull(_s, _data, new ServerContext { NowUtc = Now, NewId = () => "id" });

        [Test]
        public void Gives_MamTom_NoGem_PityUnchanged()
        {
            _s.GachaPity.Add(new Core.PityEntry { BannerId = "b", Pulls = 7 });
            var r = Pull();
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var pulls = ((GachaPullPayload)r.Payload).Pulls;
            Assert.AreEqual((1, Gift, true), (pulls.Count, pulls[0].CharacterId, pulls[0].IsNew));
            Assert.AreEqual((1500L, 7), (_s.Gem, _s.GachaPity[0].Pulls));
            CollectionAssert.AreEqual(new[] { Gift }, _s.OwnedCharacterIds);
            CollectionAssert.AreEqual(new[] { ServerHandlers.FirstPullMark }, _s.TutorialsDone);
        }

        [Test]
        public void CountsForFirstPullMission()
        {
            Pull();
            Assert.AreEqual((1, "b"), (_s.GachaHistory.Count, _s.GachaHistory[0].BannerId));
            Assert.AreEqual(1, _s.Missions.DailyPulls);
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.ClaimMission(_s, _data, new ServerContext { NowUtc = Now, NewId = () => "id" }, "first_pull_mission", new System.Collections.Generic.List<string>()).Code);
        }

        [Test]
        public void SecondCall_Rejected_AlreadyClaimed()
        {
            Pull();
            var before = UnityEngine.JsonUtility.ToJson(_s);
            Assert.AreEqual(CommandCode.AlreadyClaimed, Pull().Code);
            Assert.AreEqual(before, UnityEngine.JsonUtility.ToJson(_s));
        }

        [Test]
        public void SameRequestId_SameResult_OneCharacter()
        {
            _s.ActiveSessionId = "sess";
            var request = new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = "r" };
            CommandRun Run(ServerState from) => CommandRunner.Run(from, request,
                x => ServerHandlers.TutorialPull(x, _data, new ServerContext { NowUtc = Now, NewId = () => "id" }), o => UnityEngine.JsonUtility.ToJson(o));
            var first = Run(_s);
            var again = Run(first.ToWrite);
            Assert.AreEqual(((int)CommandCode.Ok, (int)CommandCode.Ok), (first.Response.Code, again.Response.Code));
            Assert.AreEqual(first.Response.ResultJson, again.Response.ResultJson);
            Assert.IsNull(again.ToWrite);
            CollectionAssert.AreEqual(new[] { Gift }, first.ToWrite.OwnedCharacterIds);
        }

        [Test]
        public void BeforeGachaOpen_Locked()
        {
            _data.Features.Add(new FeatureUnlockData { Id = FeatureRules.Gacha, PlayerLevel = 4 });
            Assert.AreEqual(CommandCode.Locked, Pull().Code);
            CollectionAssert.IsEmpty(_s.TutorialsDone);
        }

        [Test]
        public void AlreadyOwned_GivesFragments()
        {
            FragmentItems.With(_data);
            _s.OwnedCharacterIds.Add(Gift);
            var pull = ((GachaPullPayload)Pull().Payload).Pulls[0];
            Assert.AreEqual((false, _data.Banners[0].DupFragmentsSR), (pull.IsNew, pull.Fragments));
            Assert.AreEqual(pull.Fragments, InventoryRules.Count(_s, ServerHandlers.FragmentItem(_data, Gift).Id));
        }

        // Dữ liệu chưa khai báo quà: từ chối, không ghi dấu, để sửa dữ liệu xong vẫn nhận được.
        [Test]
        public void NoGiftInData_Invalid()
        {
            _data.NewGame = new NewGameData();
            Assert.AreEqual(CommandCode.Invalid, Pull().Code);
            CollectionAssert.IsEmpty(_s.TutorialsDone);
        }
    }
}
