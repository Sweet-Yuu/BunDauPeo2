using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Lệnh quán qua CommandRunner như server thật (spec Quán 5.3).
    public class CafeCommandTests
    {
        private const string QuestStage = "order_1";

        private GameData _data;
        private ServerState _s;
        private DateTime _now;
        private int _ids;
        private int _requests;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State(20, 100_000);
            _s.Gem = 1_000;
            _now = At(DayWithHot(_data, MatchaLatte, MilkTea), 9, 0);
            _ids = _requests = 0;
            foreach (var id in new[] { Milk, Tea, Matcha }) Give(_s, id, 50);
            foreach (var id in new[] { Blueprint2, Blueprint3, Koi }) Give(_s, id, 10);
        }

        private ServerContext Ctx() => new ServerContext { NowUtc = _now, Random = new System.Random(1), NewId = () => "id" + ++_ids };

        private CommandResponse Send(string requestId, Func<ServerState, ServerContext, HandlerOutcome> handler)
        {
            var request = new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = _s.ActiveSessionId, RequestId = requestId };
            var run = CommandRunner.Run(_s, request, s => handler(s, Ctx()), JsonUtility.ToJson);
            if (run.ToWrite != null) _s = run.ToWrite;
            return run.Response;
        }

        private CommandResponse Send(Func<ServerState, ServerContext, HandlerOutcome> handler) => Send("r" + ++_requests, handler);

        private T SendOk<T>(Func<ServerState, ServerContext, HandlerOutcome> handler)
        {
            var response = Send(handler);
            Assert.AreEqual((int)CommandCode.Ok, response.Code);
            return JsonUtility.FromJson<T>(response.ResultJson);
        }

        private void SendOk(Func<ServerState, ServerContext, HandlerOutcome> handler) =>
            Assert.AreEqual((int)CommandCode.Ok, Send(handler).Code);

        private HandlerOutcome Sell(ServerState s, ServerContext c, params ItemCount[] sold) => ServerHandlers.SellDishes(s, _data, c, sold.ToList());

        // Gửi A, gửi B, rồi bản A trễ tới: chạy lại là trừ hoặc cộng lần hai.
        [Test]
        public void LateDuplicate_EveryCafeCommand_AlreadyDone()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 20));
            _s.Cafe.DishDay = MissionRules.DayIndex(_now);
            AddBuilding(_s, Kitchen, 1, _now);
            AddBuilding(_s, Pond, 1, _now.AddHours(-3));
            var upgrading = AddBuilding(_s, TeaGarden, 1, _now);
            upgrading.JobTargetLevel = 2;
            upgrading.JobEndUtcTicks = _now.AddHours(1).Ticks;

            var commands = new (string Name, Func<ServerState, ServerContext, HandlerOutcome> Run)[]
            {
                ("BuildBuilding", (s, c) => ServerHandlers.BuildBuilding(s, _data, c, MilkFarm)),
                ("SpeedUpBuilding", (s, c) => ServerHandlers.SpeedUpBuilding(s, _data, c, TeaGarden, 20)),
                ("CollectBuilding", (s, c) => ServerHandlers.CollectBuilding(s, _data, c, Pond)),
                ("UpgradeBuilding", (s, c) => ServerHandlers.UpgradeBuilding(s, _data, c, Pond, 2)),
                ("CookDish", (s, c) => ServerHandlers.CookDish(s, _data, c, 0, MilkTea, 5)),
                ("SellDishes", (s, c) => Sell(s, c, new ItemCount(MilkTea, 2))),
                ("FishStart", (s, c) => ServerHandlers.FishStart(s, _data, c)),
                ("FishFinish", (s, c) => ServerHandlers.FishFinish(s, _data, c, s.Cafe.FishTicket, true)),
                ("SellFish", (s, c) => ServerHandlers.SellFish(s, _data, c, Koi, 1)),
                ("DeliverQuest", (s, c) => ServerHandlers.DeliverQuest(s, _data, c, Guest, 0)),
                ("UnlockFloor", (s, c) => ServerHandlers.UnlockFloor(s, _data, c, 2)),
            };
            foreach (var (name, run) in commands)
            {
                Assert.AreEqual((int)CommandCode.Ok, Send(name, run).Code, name);
                SendOk((s, c) => Sell(s, c, new ItemCount(MilkTea, 1)));
                var after = JsonUtility.ToJson(_s);
                Assert.AreEqual((int)CommandCode.AlreadyDone, Send(name, run).Code, name + " late");
                Assert.AreEqual(after, JsonUtility.ToJson(_s), name + " late changes nothing");
            }
        }

        // Lệnh đầu tiên sau một đêm vắng: việc xong lúc đi vắng và ngày mới phải được tính trước khi xét lệnh.
        [Test]
        public void EveryCafeCommand_SettlesFirst()
        {
            var yesterday = _now.AddDays(-1);
            _s.Cafe.DishDay = _s.Cafe.FishDay = MissionRules.DayIndex(yesterday);
            _s.Cafe.FishUsed = 5;
            _s.Cafe.FishTicket = "t";
            _s.Cafe.FishItemId = Silver;
            AddBuilding(_s, Kitchen, 1, yesterday);
            var pond = AddBuilding(_s, Pond, 1, yesterday);
            pond.JobTargetLevel = 2;
            pond.JobEndUtcTicks = yesterday.AddHours(4).Ticks;
            var tea = AddBuilding(_s, TeaGarden, 1, yesterday);
            tea.JobTargetLevel = 2;
            tea.JobEndUtcTicks = _now.AddHours(1).Ticks;

            var commands = new (string Name, Func<ServerState, ServerContext, HandlerOutcome> Run)[]
            {
                ("BuildBuilding", (s, c) => ServerHandlers.BuildBuilding(s, _data, c, MilkFarm)),
                ("UpgradeBuilding", (s, c) => ServerHandlers.UpgradeBuilding(s, _data, c, Pond, 3)),
                ("SpeedUpBuilding", (s, c) => ServerHandlers.SpeedUpBuilding(s, _data, c, TeaGarden, 20)),
                ("CollectBuilding", (s, c) => ServerHandlers.CollectBuilding(s, _data, c, Pond)),
                ("CookDish", (s, c) => ServerHandlers.CookDish(s, _data, c, 0, MilkTea, 1)),
                ("SellDishes", (s, c) => Sell(s, c)),
                ("FishStart", (s, c) => ServerHandlers.FishStart(s, _data, c)),
                ("FishFinish", (s, c) => ServerHandlers.FishFinish(s, _data, c, "t", true)),
                ("SellFish", (s, c) => ServerHandlers.SellFish(s, _data, c, Koi, 1)),
                ("DeliverQuest", (s, c) => ServerHandlers.DeliverQuest(s, _data, c, Guest, 0)),
                ("UnlockFloor", (s, c) => ServerHandlers.UnlockFloor(s, _data, c, 2)),
                ("DevSkipCafeTime", (s, c) => ServerHandlers.DevSkipCafeTime(s, _data, c, 1)),
            };
            var away = _s;
            foreach (var (name, run) in commands)
            {
                _s = away.Clone();
                Assert.AreEqual((int)CommandCode.Ok, Send(name, run).Code, name);
                Assert.AreEqual((MissionRules.DayIndex(_now), 2), (_s.Cafe.DishDay, _s.Cafe.Buildings[1].Level), name);
            }
        }

        // Review Focus 1: máy bán ngầm, mất trả lời, người chơi bấm lệnh khác, rồi bản bán cũ mới tới.
        [Test]
        public void LateSellDishes_AfterForegroundCommand_PaidOnce()
        {
            AddBuilding(_s, Kitchen, 1, _now);
            var coin = _s.Coin;
            SendOk((s, c) => ServerHandlers.CookDish(s, _data, c, 0, MatchaLatte, 10));
            _now = _now.AddMinutes(30);
            Func<ServerState, ServerContext, HandlerOutcome> sell = (s, c) => Sell(s, c, new ItemCount(MatchaLatte, 4));
            Assert.AreEqual((int)CommandCode.Ok, Send("sell-1", sell).Code);
            Assert.AreEqual((int)CommandCode.Ok, Send("sell-1", sell).Code, "resent at once: the same answer");
            SendOk((s, c) => ServerHandlers.FishStart(WithPond(s), _data, c));
            Assert.AreEqual((int)CommandCode.AlreadyDone, Send("sell-1", sell).Code);
            Assert.AreEqual((4 * 60L, 6L), (_s.Coin - coin, _s.Cafe.Counter[0].Count));

            // Máy chưa thấy trả lời nên gom 4 phần đó vào lượt sau, mã mới: chỉ còn món có thật mới ra Coin.
            Assert.AreEqual(360, SendOk<SellDishesPayload>((s, c) => Sell(s, c, new ItemCount(MatchaLatte, 10))).Coin);
            Assert.AreEqual(10 * 60L, _s.Coin - coin, "never more than what was cooked");
        }

        private ServerState WithPond(ServerState s)
        {
            if (!s.Cafe.Buildings.Exists(b => b.Id == Pond)) AddBuilding(s, Pond, 1, _now);
            return s;
        }

        // Bản gửi trễ sống qua một lần hết giờ rồi gửi lại, cộng thời gian trên đường của lần gửi lại đó.
        [Test]
        public void SellDishes_Every15Seconds_10Minutes_LateRetryStillRemembered()
        {
            AddBuilding(_s, Kitchen, 1, _now);
            _s.Cafe.DishDay = MissionRules.DayIndex(_now);
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 40));
            var lifetime = CommandGate.Timeout.TotalSeconds * 2;

            // Chơi thường: 15 giây một lượt bán, 10 phút.
            for (var i = 0; i < 40; i++) SendOk((s, c) => Sell(s, c, new ItemCount(MilkTea, 1)));
            AssertAllRemembered((int)Math.Ceiling(lifetime / 15));

            // Bấm liên tục: mỗi 0,65 giây một lệnh, lần nào cũng kèm một lượt bán đẩy trước.
            for (var i = 0; i < 100; i++) SendOk((s, c) => Sell(s, c, new ItemCount(MilkTea, 1)));
            AssertAllRemembered((int)Math.Ceiling(lifetime / 0.65 * 2));
        }

        private void AssertAllRemembered(int newest)
        {
            var coin = _s.Coin;
            for (var i = _requests - 1; i >= _requests - newest; i--)
                Assert.AreEqual((int)CommandCode.AlreadyDone, Send("r" + i, (s, c) => Sell(s, c, new ItemCount(MilkTea, 1))).Code, $"{_requests - i} requests ago");
            Assert.AreEqual(coin, _s.Coin);
        }

        [Test]
        public void SpeedUp_AfterJobDone_Rejected()
        {
            var b = AddBuilding(_s, Pond, 1, _now);
            b.JobTargetLevel = 2;
            b.JobEndUtcTicks = _now.AddMinutes(1).Ticks;
            _now = _now.AddMinutes(1);
            Assert.AreEqual((int)CommandCode.NothingToClaim, Send((s, c) => ServerHandlers.SpeedUpBuilding(s, _data, c, Pond, 99)).Code);
            Assert.AreEqual(1_000, _s.Gem);
        }

        [Test]
        public void Bootstrap_SettlesCafe()
        {
            AddBuilding(_s, Kitchen, 1, _now);
            var pond = AddBuilding(_s, Pond, 1, _now);
            pond.JobTargetLevel = 2;
            pond.JobEndUtcTicks = _now.AddHours(1).Ticks;
            _s.Cafe.DishDay = MissionRules.DayIndex(_now);
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 10));
            _now = _now.AddDays(1);

            var state = ServerHandlers.Bootstrap(_s, _data, Ctx()).State;
            Assert.AreEqual((2, 0, 1, 210L), (state.Cafe.Buildings[1].Level, state.Cafe.Counter.Count, state.RewardMails.Count, state.RewardMails[0].Coin));
            Assert.AreNotEqual(state.ActiveSessionId, state.RewardMails[0].Id);

            var again = ServerHandlers.Bootstrap(state, _data, Ctx()).State;
            Assert.AreEqual(1, again.RewardMails.Count);
        }

        // Tài khoản mới và Reset: máy vẽ được Bếp và thực đơn ngay, không đợi lệnh đầu tiên.
        [Test]
        public void NewGame_And_Reset_HaveTodayAndCookSlots()
        {
            foreach (var state in new[] { ServerHandlers.Bootstrap(null, _data, Ctx()).State, ServerHandlers.ResetState(_data, "sess", _now, _s) })
                Assert.AreEqual((3, MissionRules.DayIndex(_now), 0, 0), (state.Cafe.CookSlots.Count, state.Cafe.DishDay, state.Cafe.Buildings.Count, state.RewardMails.Count));
        }

        [Test]
        public void ClaimMails_CoinOnly_CountsAsClaimed()
        {
            void AddMail(string id, long coin) => _s.RewardMails.Add(new RewardMail { Id = id, Coin = coin });
            AddMail("a", 100);
            AddMail("b", 20);
            AddMail("c", 3);
            Give(_s, Fish, 300);
            var coin = _s.Coin;
            var one = SendOk<RewardMailClaimPayload>((s, c) => ServerHandlers.ClaimRewardMail(s, _data, "a"));
            Assert.AreEqual((100L, 2, 0), (one.Coin, one.MailsLeft, one.Stored.Count));
            var all = SendOk<RewardMailClaimPayload>((s, c) => ServerHandlers.ClaimAllRewardMails(s, _data));
            Assert.AreEqual((23L, 0, coin + 123), (all.Coin, all.MailsLeft, _s.Coin));
        }

        // ---- Ải của mèo khách ----

        private void AddStages()
        {
            StageData Stage(string id, bool off = false) => new StageData { Id = id, OffChapter = off, Enemies = { new ChessEnemyData() } };
            _data.Stages.AddRange(new[] { Stage("s1"), Stage(QuestStage, true), Stage("s2") });
            _data.Cafe.Guests[0].Quests[1] = BattleQuest(QuestStage);
        }

        // Không cần đội thật: qua được bước kiểm mở màn thì lỗi kế tiếp là EmptyTeam.
        private CommandCode Enter(string stageId) =>
            (CommandCode)Send((s, c) => ServerHandlers.EnterStage(s, _data, c, stageId, null, ChessReplay.DataMark(_data, _data.Stages.Find(x => x.Id == stageId)))).Code;

        [Test]
        public void EnterStage_QuestStage_Locked_UnlessCurrentQuest()
        {
            AddStages();
            _s.ClearedStages.Add("s1");
            Assert.AreEqual(CommandCode.Locked, Enter(QuestStage), "quest 1 is not the current one, whatever stage stands before it");
            SendOk((s, c) => ServerHandlers.DeliverQuest(s, _data, c, Guest, 0));
            Assert.AreEqual(CommandCode.EmptyTeam, Enter(QuestStage));

            _s.ClearedStages.Add(QuestStage);
            Assert.AreEqual(CommandCode.EmptyTeam, Enter(QuestStage), "won but the reward is not taken yet");
            SendOk((s, c) => ServerHandlers.DeliverQuest(s, _data, c, Guest, 1));
            Assert.AreEqual(CommandCode.Locked, Enter(QuestStage), "done");
            Assert.AreEqual((int)CommandCode.Locked, Send((s, c) => ServerHandlers.SweepStage(s, _data, c, QuestStage)).Code);
        }

        [Test]
        public void EnterStage_ChapterStages_IgnoreQuestStages()
        {
            AddStages();
            Assert.AreEqual(CommandCode.EmptyTeam, Enter("s1"));
            Assert.AreEqual(CommandCode.Locked, Enter("s2"));
            _s.ClearedStages.Add(QuestStage);
            Assert.AreEqual(CommandCode.Locked, Enter("s2"), "a quest stage does not open the next chapter stage");
            _s.ClearedStages.Add("s1");
            Assert.AreEqual(CommandCode.EmptyTeam, Enter("s2"));
        }

        [Test]
        public void EnterStage_TwoQuestStagesInARow_BothSkipped()
        {
            AddStages();
            _data.Stages.Insert(2, new StageData { Id = "order_2", OffChapter = true, Enemies = { new ChessEnemyData() } });
            _data.Cafe.Guests[0].Hidden = BattleQuest("order_2");
            _s.ClearedStages.Add("order_2");
            Assert.AreEqual(CommandCode.Locked, Enter("s2"));
            _s.ClearedStages.Add("s1");
            Assert.AreEqual(CommandCode.EmptyTeam, Enter("s2"));
        }

        // Ải làm sẵn chưa nhiệm vụ nào dùng (spec Quán 3.5): luôn khoá, và không chắn màn nào.
        [Test]
        public void EnterStage_OffChapterStage_NotAssigned_AlwaysLocked()
        {
            AddStages();
            _data.Cafe.Guests[0].Quests[1] = DeliverQuest(Milk, 10);
            _s.ClearedStages.Add("s1");
            Assert.AreEqual(CommandCode.Locked, Enter(QuestStage));
            Assert.AreEqual(CommandCode.EmptyTeam, Enter("s2"));
            _s.ClearedStages.Add(QuestStage);
            Assert.AreEqual(CommandCode.Locked, Enter(QuestStage));
            Assert.AreEqual((int)CommandCode.Locked, Send((s, c) => ServerHandlers.SweepStage(s, _data, c, QuestStage)).Code);
        }

        // Số địch của ải ngoài chương khác server thì chỉ ải đó bị chặn.
        [Test]
        public void EnterStage_OffChapterStage_OldEnemyNumbers_DataMismatch()
        {
            AddStages();
            SendOk((s, c) => ServerHandlers.DeliverQuest(s, _data, c, Guest, 0));
            var stage = _data.Stages.Find(x => x.Id == QuestStage);
            var old = ChessReplay.DataMark(_data, stage);
            stage.Enemies[0] = new ChessEnemyData { Hp = 5 };
            CommandCode With(string id, string mark) => (CommandCode)Send((s, c) => ServerHandlers.EnterStage(s, _data, c, id, null, mark)).Code;
            Assert.AreEqual(CommandCode.DataMismatch, With(QuestStage, old));
            Assert.AreEqual(CommandCode.DataMismatch, With(QuestStage, ChessReplay.DataMark(_data)), "the common mark does not cover this stage");
            Assert.AreEqual(CommandCode.EmptyTeam, With("s1", ChessReplay.DataMark(_data)));
        }

        // ---- Dev ----

        [Test]
        public void DevSkip_4Hours_FillsFarm()
        {
            var pond = AddBuilding(_s, Pond, 1, _now);
            var tea = AddBuilding(_s, TeaGarden, 1, _now);
            tea.JobTargetLevel = 2;
            tea.JobEndUtcTicks = _now.AddHours(1).Ticks;
            SendOk((s, c) => ServerHandlers.DevSkipCafeTime(s, _data, c, 4 * 3600));
            pond = _s.Cafe.Buildings.Find(b => b.Id == Pond);
            tea = _s.Cafe.Buildings.Find(b => b.Id == TeaGarden);
            Assert.AreEqual(20, CafeRules.Ready(pond, _data.Cafe.Buildings.Find(b => b.Id == Pond), _now));
            Assert.AreEqual((2, 22L), (tea.Level, CafeRules.Ready(tea, _data.Cafe.Buildings.Find(b => b.Id == TeaGarden), _now)), "done 3 hours ago, 8 minutes each");
        }

        // Qua 0 giờ: món thừa vào thư, lượt câu đầy lại; giờ server không đổi nên thực đơn vẫn của hôm nay.
        [Test]
        public void DevSkip_PastMidnight_MailsLeftovers()
        {
            AddBuilding(_s, Kitchen, 1, _now);
            AddBuilding(_s, Pond, 1, _now);
            SendOk((s, c) => ServerHandlers.CookDish(s, _data, c, 0, MilkTea, 10));
            _s.Cafe.FishedEver = true; // lượt đầu trong đời không tính vào lượt ngày
            SendOk((s, c) => ServerHandlers.FishStart(s, _data, c));
            SendOk((s, c) => ServerHandlers.DevSkipCafeTime(s, _data, c, 14 * 3600));
            Assert.AreEqual((10L, 0, 1), (_s.Cafe.Counter[0].Count, _s.RewardMails.Count, _s.Cafe.FishUsed), "23:00 the same day");
            SendOk((s, c) => ServerHandlers.DevSkipCafeTime(s, _data, c, 15 * 3600));
            Assert.AreEqual((0, 1, 210L, 0), (_s.Cafe.Counter.Count, _s.RewardMails.Count, _s.RewardMails[0].Coin, _s.Cafe.FishUsed));
            SendOk((s, c) => ServerHandlers.CookDish(s, _data, c, 0, MilkTea, 1));
        }

        [Test]
        public void DevAddPlayerLevels_StopsAtMax_PaysLevelCoin()
        {
            _s.PlayerExp = 0;
            const int before = 1;
            var coin = _s.Coin;
            SendOk((s, c) => ServerHandlers.DevAddPlayerLevels(s, _data, c, 2));
            Assert.AreEqual(before + 2, PlayerLevelRules.LevelOf(_s.PlayerExp, _data.Leveling));
            Assert.AreEqual(coin + _data.Leveling.LevelUpRewardCoinPerLevel * (2 * before + 3), _s.Coin);
            SendOk((s, c) => ServerHandlers.DevAddPlayerLevels(s, _data, c, _data.Leveling.MaxPlayerLevel));
            Assert.AreEqual(_data.Leveling.MaxPlayerLevel, PlayerLevelRules.LevelOf(_s.PlayerExp, _data.Leveling));
            foreach (var levels in new[] { 0, -1, _data.Leveling.MaxPlayerLevel + 1 })
                Assert.AreEqual((int)CommandCode.Invalid, Send((s, c) => ServerHandlers.DevAddPlayerLevels(s, _data, c, levels)).Code, "levels " + levels);
        }

        [Test]
        public void DevSkip_RejectedWhenDevOff()
        {
            var server = Local();
            server.RejectDev = true;
            Assert.AreEqual(CommandCode.DevOnly, Code(server.DevSkipCafeTimeAsync("r", 3600)));
            Assert.AreEqual(CommandCode.DevOnly, Code(server.DevAddPlayerLevelsAsync("r2", 1)));
        }

        // Server trong bộ nhớ nối đúng từng lệnh: mỗi lệnh trả mã (hoặc đổi state) mà chỉ luật của nó cho ra.
        [Test]
        public void LocalServer_EveryCafeCommand_ReachesItsRule()
        {
            var server = Local();
            Assert.AreEqual(CommandCode.Ok, Code(server.BuildBuildingAsync("1", Pond)));
            Assert.AreEqual(CommandCode.Busy, Code(server.UpgradeBuildingAsync("2", Pond, 2)));
            Assert.AreEqual(CommandCode.Invalid, Code(server.SpeedUpBuildingAsync("3", Pond, 0)));
            Assert.AreEqual(CommandCode.Ok, Code(server.DevSkipCafeTimeAsync("4", 3600)));
            Assert.AreEqual(CommandCode.Ok, Code(server.CollectBuildingAsync("5", Pond)));
            Assert.AreEqual(4, InventoryRules.Count(server.State, Fish));
            Assert.AreEqual(CommandCode.Locked, Code(server.CookDishAsync("6", 0, MilkTea, 1)));
            Assert.AreEqual(CommandCode.Ok, Code(server.SellDishesAsync("7", null)));
            Assert.AreEqual(CommandCode.Ok, Code(server.FishStartAsync("8")));
            Assert.AreEqual(CommandCode.Ok, Code(server.FishFinishAsync("9", server.State.Cafe.FishTicket, false)));
            Assert.AreEqual(CommandCode.NotEnoughItems, Code(server.SellFishAsync("10", Koi, 1)));
            Assert.AreEqual(CommandCode.NeedPlayerLevel, Code(server.DeliverQuestAsync("11", Guest, 0)));
            Assert.AreEqual(CommandCode.NotEnoughCoin, Code(server.UnlockFloorAsync("12", 2)));
        }

        private LocalGameServer Local()
        {
            var server = new LocalGameServer(() => _now, _data);
            Assert.AreEqual(OnlineStatus.Ok, server.SignInAsync().Result);
            Assert.IsTrue(server.BootstrapAsync().Result.Ok);
            return server;
        }

        private static CommandCode Code(System.Threading.Tasks.Task<OnlineResult<CommandResponse>> call) => (CommandCode)call.Result.Value.Code;

        [Test]
        public void DevSkip_BadSeconds_Rejected()
        {
            foreach (var seconds in new[] { 0, -1, int.MinValue, int.MaxValue, ServerHandlers.MaxDevSkipSeconds + 1 })
                Assert.AreEqual((int)CommandCode.Invalid, Send((s, c) => ServerHandlers.DevSkipCafeTime(s, _data, c, seconds)).Code, "seconds " + seconds);
        }
    }
}
