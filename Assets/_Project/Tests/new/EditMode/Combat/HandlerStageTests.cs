using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Màn trận s1, s2, s3 và cốt truyện st (thứ tự s1, s2, st, s3). Thể lực 100, hồi 300 giây/điểm, đội tối đa 3.
    public class HandlerStageTests
    {
        const long Regen = 300L * TimeSpan.TicksPerSecond;
        static readonly DateTime T0 = new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc);

        int _ids;

        [SetUp]
        public void SetUp() => _ids = 0;

        static StageData Stage(string id, int kind, int cost, long firstGem, long firstCoin, long repeatGem, long repeatCoin) => new StageData
        {
            Id = id,
            Kind = kind,
            StaminaCost = cost,
            FirstClear = new RewardData { Gem = firstGem, Coin = firstCoin },
            Repeat = new RewardData { Gem = repeatGem, Coin = repeatCoin },
        };

        static GameData Data() => new GameData
        {
            Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
            MaxTeamSize = 3,
            Stages = new List<StageData>
            {
                Stage("s1", 0, 10, 100, 5, 10, 1),
                Stage("s2", 0, 20, 200, 7, 20, 2),
                Stage("st", 1, 0, 0, 0, 0, 0),
                Stage("s3", 0, 30, 300, 9, 30, 3),
            },
            NewGame = new NewGameData { StartingGem = 1500, StarterCharacterIds = new List<string> { "a", "b" } },
            // Cấp 1→2 cần 10 EXP, 2→3 cần 15; thưởng 5 Coin × cấp mới; tối đa cấp 3.
            Leveling = new LevelingData { MaxPlayerLevel = 3, ExpBase = 5, ExpPerLevel = 5, LevelUpRewardCoinPerLevel = 5 },
            Items = new List<ItemData>
            {
                new ItemData { Id = "item_farm", Group = (int)ItemGroup.FarmIngredient },
                new ItemData { Id = "item_frag_a", Group = (int)ItemGroup.Fragment, CharacterId = "a" },
            },
            IngredientCap = 50,
        };

        static ServerState State(params string[] cleared)
        {
            var s = ServerState.NewGame(Data());
            s.OwnedCharacterIds = new List<string> { "a", "b", "c", "d" };
            s.ClearedStages.AddRange(cleared);
            return s;
        }

        ServerContext Ctx(DateTime? now = null) => new ServerContext { NowUtc = now ?? T0, NewId = () => "t" + (++_ids) };

        static List<string> Team(params string[] ids) => new List<string>(ids);

        // Mọi field của state, để so "từ chối thì không đổi gì" (Clone phòng handler sửa tại chỗ rồi mới từ chối).
        static string Snap(ServerState s) =>
            $"{s.Revision}|{s.Gem}|{string.Join(",", s.OwnedCharacterIds)}|{s.Coin}|{s.PlayerExp}|{s.Items.Count}|{s.RewardMails.Count}|{s.StarUps.Count}|{s.GachaPity.Count}|{s.GachaHistory.Count}" +
            $"|{s.Stamina.Current}|{s.Stamina.AnchorUtcTicks}|{string.Join(",", s.ClearedStages)}|{s.PendingTicket}|{s.PendingStageId}|{s.ActiveSessionId}" +
            $"|{string.Join(",", s.StageStars.ConvertAll(e => e.Id + ":" + e.Stars))}";

        static void AssertRejected(HandlerOutcome r, CommandCode code, ServerState original, string snap, string label)
        {
            Assert.AreEqual(code, r.Code, label);
            Assert.IsNull(r.State, label);
            Assert.AreEqual(snap, Snap(original), label + ": the stored state is untouched");
        }

        HandlerOutcome Enter(ServerState s, string stage, params string[] team) => ServerHandlers.EnterStage(s, Data(), Ctx(), stage, Team(team));

        [Test]
        public void Enter_CheckOrder()
        {
            var data = Data();

            // Mỗi ca vi phạm luật của nó và mọi luật đứng sau (thể lực 0): thứ tự đảo thì mã đổi.
            ServerState Drained(params string[] cleared)
            {
                var s = State(cleared);
                s.Stamina = new StaminaState { Current = 0, AnchorUtcTicks = T0.Ticks };
                return s;
            }

            void Case(string label, ServerState s, string stage, List<string> team, CommandCode expected)
            {
                var snap = Snap(s);
                var r = ServerHandlers.EnterStage(s, data, Ctx(), stage, team);
                AssertRejected(r, expected, s, snap, label);
            }

            Case("unknown stage", Drained(), "nope", Team(), CommandCode.Invalid);
            Case("null stage id", Drained(), null, Team(), CommandCode.Invalid);
            Case("story stage, locked, empty team", Drained(), "st", Team(), CommandCode.WrongKind);
            Case("locked battle stage", Drained(), "s2", Team(), CommandCode.Locked);
            Case("empty team", Drained(), "s1", Team(), CommandCode.EmptyTeam);
            Case("null team", Drained(), "s1", null, CommandCode.EmptyTeam);
            Case("over MaxTeamSize, unowned member", Drained(), "s1", Team("a", "b", "c", "zzz"), CommandCode.Invalid);
            Case("duplicate id, unowned member", Drained(), "s1", Team("a", "a", "zzz"), CommandCode.Invalid);
            Case("unowned member", Drained(), "s1", Team("a", "zzz"), CommandCode.NotOwned);
            Case("null member", Drained(), "s1", Team("a", null), CommandCode.NotOwned);
            Case("not enough stamina", Drained(), "s1", Team("a"), CommandCode.NotEnoughStamina);

            // Thiếu thể lực sau khi đã hồi một phần: mốc và số hồi của state gốc vẫn y nguyên.
            var partial = State();
            partial.Stamina = new StaminaState { Current = 5, AnchorUtcTicks = T0.Ticks - 650 * TimeSpan.TicksPerSecond };
            Case("not enough stamina after regen", partial, "s1", Team("a"), CommandCode.NotEnoughStamina);

            // Đối chứng: mở khoá đúng thì qua; chính màn đã qua luôn mở dù màn trước chưa qua.
            Assert.AreEqual(CommandCode.Ok, Enter(State("s1"), "s2", "a").Code, "s2 opens once s1 is cleared");
            Assert.AreEqual(CommandCode.Ok, Enter(State("s2"), "s2", "a").Code, "a cleared stage stays open even if the one before is not cleared");
            Assert.AreEqual(CommandCode.Ok, Enter(State("s1", "s2", "st"), "s3", "a", "b", "c").Code, "three members is the limit, and clearing the story opens s3");
            Assert.AreEqual(CommandCode.Locked, Enter(State("s1", "s2"), "s3", "a").Code, "s3 waits for the story stage");
        }

        [Test]
        public void Enter_TeamNotOwned_Rejected_NoStaminaSpent()
        {
            var s = State();
            s.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks - 100 * TimeSpan.TicksPerSecond };
            var snap = Snap(s);

            var r = ServerHandlers.EnterStage(s, Data(), Ctx(T0.AddSeconds(1000)), "s1", Team("a", "zzz"));

            AssertRejected(r, CommandCode.NotOwned, s, snap, "unowned member");
            Assert.AreEqual("", s.PendingTicket);

            var ok = ServerHandlers.EnterStage(s, Data(), Ctx(T0.AddSeconds(1000)), "s1", Team("a", "b"));
            Assert.AreEqual(CommandCode.Ok, ok.Code, "the same state accepts a valid team afterwards");
        }

        [Test]
        public void Enter_SpendsStamina_ByServerTime_IssuesTicket()
        {
            // 2,5 chặng đã trôi tới giờ server: +2 điểm, mốc giữ nửa chặng dở.
            var s = State();
            s.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks - 750 * TimeSpan.TicksPerSecond };

            var r = Enter(s, "s1", "a", "b");

            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.AreSame(s, r.State);
            Assert.AreEqual(42, s.Stamina.Current, "50 + 2 regen points - 10");
            Assert.AreEqual(T0.Ticks - 150 * TimeSpan.TicksPerSecond, s.Stamina.AnchorUtcTicks, "half an interval of progress is kept");
            Assert.AreEqual("t1", s.PendingTicket);
            Assert.AreEqual("s1", s.PendingStageId);
            var payload = (EnterStagePayload)r.Payload;
            Assert.AreEqual(("t1", 10), (payload.Ticket, payload.StaminaCost));

            // Từ đầy: mốc hồi bắt đầu đúng giờ server.
            var full = State();
            Assert.AreEqual(CommandCode.Ok, Enter(full, "s1", "a").Code);
            Assert.AreEqual((90, T0.Ticks), (full.Stamina.Current, full.Stamina.AnchorUtcTicks));

            // Cùng state, giờ server khác thì kết quả khác: thể lực đo theo ctx, không theo máy.
            var later = State();
            later.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks };
            ServerHandlers.EnterStage(later, Data(), Ctx(T0.AddSeconds(3 * 300)), "s1", Team("a"));
            Assert.AreEqual(43, later.Stamina.Current, "50 + 3 - 10");
        }

        [Test]
        public void Enter_Again_ReplacesTicket()
        {
            var data = Data();
            var s = State("s1");
            var ctx = Ctx();

            var first = ServerHandlers.EnterStage(s, data, ctx, "s1", Team("a"));
            var oldTicket = ((EnterStagePayload)first.Payload).Ticket;
            var second = ServerHandlers.EnterStage(first.State, data, ctx, "s2", Team("a"));

            Assert.AreEqual(CommandCode.Ok, second.Code);
            var newTicket = ((EnterStagePayload)second.Payload).Ticket;
            Assert.AreNotEqual(oldTicket, newTicket);
            Assert.AreEqual((newTicket, "s2"), (s.PendingTicket, s.PendingStageId));
            Assert.AreEqual(100 - 10 - 20, s.Stamina.Current, "both entries paid");

            var snap = Snap(s);
            var stale = ServerHandlers.CompleteStage(s, data, Ctx(), oldTicket, true);
            AssertRejected(stale, CommandCode.TicketMismatch, s, snap, "the replaced ticket");
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, Ctx(), newTicket, true).Code);
        }

        [Test]
        public void Complete_WrongOrOldTicket_Mismatch()
        {
            var data = Data();

            // Không có ticket đang chờ: chuỗi rỗng không được khớp chuỗi rỗng.
            var none = State();
            foreach (var ticket in new[] { "", null, "t1" })
            {
                var snap = Snap(none);
                AssertRejected(ServerHandlers.CompleteStage(none, data, Ctx(), ticket, true), CommandCode.TicketMismatch, none, snap, $"no pending, ticket '{ticket}'");
            }

            var pending = State();
            pending.PendingTicket = "t5";
            pending.PendingStageId = "s1";
            foreach (var ticket in new[] { "", null, "t4", "T5", "t5 " })
            {
                var snap = Snap(pending);
                AssertRejected(ServerHandlers.CompleteStage(pending, data, Ctx(), ticket, true), CommandCode.TicketMismatch, pending, snap, $"ticket '{ticket}'");
                AssertRejected(ServerHandlers.CompleteStage(pending, data, Ctx(), ticket, false), CommandCode.TicketMismatch, pending, snap, $"lost, ticket '{ticket}'");
            }

            // Ticket đúng nhưng màn đã biến khỏi dữ liệu: từ chối, không ghi gì.
            pending.PendingStageId = "gone";
            var goneSnap = Snap(pending);
            AssertRejected(ServerHandlers.CompleteStage(pending, data, Ctx(), "t5", true), CommandCode.Invalid, pending, goneSnap, "stage missing from data");
        }

        [Test]
        public void Complete_Won_FirstThenRepeat()
        {
            var data = Data();
            var s = State();
            s.Gem = 1000;
            var ctx = Ctx();

            var enter = ServerHandlers.EnterStage(s, data, ctx, "s1", Team("a"));
            var first = ServerHandlers.CompleteStage(s, data, Ctx(), ((EnterStagePayload)enter.Payload).Ticket, true);

            Assert.AreEqual(CommandCode.Ok, first.Code);
            var p1 = (StageRewardPayload)first.Payload;
            Assert.AreEqual((true, 100L, 5L), (p1.FirstClear, p1.Gem, p1.Coin));
            Assert.AreEqual(1100, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages);
            Assert.AreEqual(("", ""), (s.PendingTicket, s.PendingStageId), "the ticket is spent");

            var again = ServerHandlers.EnterStage(s, data, ctx, "s1", Team("a"));
            var repeat = ServerHandlers.CompleteStage(s, data, Ctx(), ((EnterStagePayload)again.Payload).Ticket, true);

            var p2 = (StageRewardPayload)repeat.Payload;
            Assert.AreEqual((false, 10L, 1L), (p2.FirstClear, p2.Gem, p2.Coin));
            Assert.AreEqual(1110, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages, "cleared once, not twice");

            // Màn khác có số khác: thưởng lấy đúng màn đã vào, không phải màn đầu danh sách.
            var s2 = ServerHandlers.EnterStage(s, data, ctx, "s2", Team("a"));
            var p3 = (StageRewardPayload)ServerHandlers.CompleteStage(s, data, Ctx(), ((EnterStagePayload)s2.Payload).Ticket, true).Payload;
            Assert.AreEqual((true, 200L, 7L), (p3.FirstClear, p3.Gem, p3.Coin));
            Assert.AreEqual(1310, s.Gem);
        }

        // Màn s1 thưởng Item: lần đầu 4 nguyên liệu + 3 mảnh, đánh lại 1 nguyên liệu.
        static GameData ItemData()
        {
            var data = Data();
            data.Stages[0].FirstClear.Items = new List<ItemCount> { new ItemCount("item_farm", 4), new ItemCount("item_frag_a", 3) };
            data.Stages[0].Repeat.Items = new List<ItemCount> { new ItemCount("item_farm", 1) };
            return data;
        }

        StageRewardPayload Complete(ServerState s, GameData data, bool won)
        {
            var enter = ServerHandlers.EnterStage(s, data, Ctx(), "s1", Team("a"));
            return (StageRewardPayload)ServerHandlers.CompleteStage(s, data, Ctx(), ((EnterStagePayload)enter.Payload).Ticket, won).Payload;
        }

        [Test]
        public void CompleteStage_Won_GrantsGemCoinItems_ThroughGrant()
        {
            var s = State();
            s.Gem = 1000;
            var coin = s.Coin;
            var p = Complete(s, ItemData(), true);
            Assert.AreEqual((true, 100L, 5L), (p.FirstClear, p.Gem, p.Coin));
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 4), new ItemCount("item_frag_a", 3) }, p.Items);
            CollectionAssert.IsEmpty(p.Mailed);
            Assert.AreEqual(1100, s.Gem);
            Assert.AreEqual(coin + 10 + 5, s.Coin, "entry level-up 10 + stage Coin 5");
            Assert.AreEqual((4L, 3L), (InventoryRules.Count(s, "item_farm"), InventoryRules.Count(s, "item_frag_a")));

            var repeat = Complete(s, ItemData(), true);
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 1) }, repeat.Items);
            Assert.AreEqual(5L, InventoryRules.Count(s, "item_farm"));
        }

        [Test]
        public void CompleteStage_KhoDay_PayloadHasMailed()
        {
            var s = State();
            s.Gem = 1000;
            s.Items.Add(new ItemCount("item_farm", 48));
            var p = Complete(s, ItemData(), true);
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 2), new ItemCount("item_frag_a", 3) }, p.Items, "the fragment does not count toward the cap");
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 2) }, p.Mailed);
            Assert.AreEqual(1, s.RewardMails.Count);
            Assert.AreEqual((ServerHandlers.MailSourceStage, "s1"), (s.RewardMails[0].SourceKey, s.RewardMails[0].SourceArg));
            Assert.AreEqual(50L, InventoryRules.Count(s, "item_farm"));
        }

        [Test]
        public void CompleteStage_Lost_GrantsNothing()
        {
            var s = State();
            s.Gem = 1000;
            var coin = s.Coin;
            var p = Complete(s, ItemData(), false);
            Assert.AreEqual((0L, 0L), (p.Gem, p.Coin));
            CollectionAssert.IsEmpty(p.Items);
            CollectionAssert.IsEmpty(s.Items);
            Assert.AreEqual(1000, s.Gem);
            Assert.AreEqual(coin + 10, s.Coin, "only the entry level-up Coin, no stage Coin");
            CollectionAssert.IsEmpty(s.ClearedStages);
        }

        // ---- EXP người chơi khi vào màn (spec Item 7.1) ----

        [Test]
        public void EnterStage_AddsStaminaCostAsExp()
        {
            var s = State("s1", "s2", "st");
            var r = Enter(s, "s3", "a");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.AreEqual(30, s.PlayerExp);
        }

        [Test]
        public void EnterStage_LevelUp_AddsCoinPerLevelTimesNewLevel()
        {
            var s = State();
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s1", "a").Payload;
            Assert.AreEqual((1, 10L), (p.PlayerLevelsGained, p.LevelUpCoin), "10 EXP: level 1 -> 2, 5 Coin x 2");
            Assert.AreEqual(coin + 10, s.Coin);
        }

        [Test]
        public void EnterStage_TwoLevelsAtOnce_SumsBoth()
        {
            var s = State("s1", "s2", "st");
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s3", "a").Payload;
            Assert.AreEqual((2, 25L), (p.PlayerLevelsGained, p.LevelUpCoin), "30 EXP: level 1 -> 3, 5 x 2 + 5 x 3");
            Assert.AreEqual(coin + 25, s.Coin);
        }

        [Test]
        public void EnterStage_AtMaxPlayerLevel_ExpAddsNoCoin()
        {
            var s = State("s1", "s2", "st");
            s.PlayerExp = 25;
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s3", "a").Payload;
            Assert.AreEqual((0, 0L), (p.PlayerLevelsGained, p.LevelUpCoin));
            Assert.AreEqual(55, s.PlayerExp, "EXP still adds past the max level");
            Assert.AreEqual(coin, s.Coin);
        }

        [Test]
        public void Complete_Lost_ClearsTicket_NoReward()
        {
            var data = Data();
            var s = State();
            s.Gem = 1000;
            var enter = ServerHandlers.EnterStage(s, data, Ctx(), "s1", Team("a"));
            var stamina = (s.Stamina.Current, s.Stamina.AnchorUtcTicks);

            var lost = ServerHandlers.CompleteStage(s, data, Ctx(), ((EnterStagePayload)enter.Payload).Ticket, false);

            Assert.AreEqual(CommandCode.Ok, lost.Code);
            var p = (StageRewardPayload)lost.Payload;
            Assert.AreEqual((false, 0L, 0L), (p.FirstClear, p.Gem, p.Coin));
            Assert.AreEqual(1000, s.Gem);
            CollectionAssert.IsEmpty(s.ClearedStages);
            Assert.AreEqual(("", ""), (s.PendingTicket, s.PendingStageId));
            Assert.AreEqual(stamina, (s.Stamina.Current, s.Stamina.AnchorUtcTicks), "the entry cost is not refunded");
        }

        [Test]
        public void Complete_SameTicketTwice_SecondMismatch()
        {
            var data = Data();
            var s = State();
            s.Gem = 1000;
            var ticket = ((EnterStagePayload)ServerHandlers.EnterStage(s, data, Ctx(), "s1", Team("a")).Payload).Ticket;
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, Ctx(), ticket, true).Code);
            var snap = Snap(s);

            var second = ServerHandlers.CompleteStage(s, data, Ctx(), ticket, true);

            AssertRejected(second, CommandCode.TicketMismatch, s, snap, "the same ticket again");
            Assert.AreEqual(1100, s.Gem, "paid once");
        }

        // ---- Sao (Combat 2, phương án B): server giữ sao tốt nhất của mỗi màn ----

        HandlerOutcome Finish(ServerState s, string stage, bool won, int stars)
        {
            var enter = ServerHandlers.EnterStage(s, Data(), Ctx(), stage, Team("a"));
            Assert.AreEqual(CommandCode.Ok, enter.Code, $"setup: enter {stage}");
            return ServerHandlers.CompleteStage(s, Data(), Ctx(), ((EnterStagePayload)enter.Payload).Ticket, won, stars);
        }

        // Không có mục thì struct mặc định cho 0.
        static int StarsOf(ServerState s, string id) => s.StageStars.Find(e => e.Id == id).Stars;

        [Test]
        public void CompleteStage_Won_ClampsStars_AtLeastOne()
        {
            foreach (var (sent, kept) in new[] { (-4, 1), (0, 1), (1, 1), (2, 2), (3, 3), (9, 3) })
            {
                var s = State();
                var p = (StageRewardPayload)Finish(s, "s1", true, sent).Payload;
                Assert.AreEqual(kept, StarsOf(s, "s1"), $"sent {sent}");
                Assert.AreEqual(kept, p.Stars, $"payload, sent {sent}");
                Assert.AreEqual(1, s.StageStars.Count, $"one entry, sent {sent}");
            }
        }

        [Test]
        public void CompleteStage_Won_FewerStarsLater_KeepsBest()
        {
            var s = State();
            Finish(s, "s1", true, 3);

            var p2 = (StageRewardPayload)Finish(s, "s1", true, 2).Payload;
            var p1 = (StageRewardPayload)Finish(s, "s1", true, 1).Payload;

            Assert.AreEqual(3, StarsOf(s, "s1"));
            Assert.AreEqual((3, 3), (p2.Stars, p1.Stars), "the payload reports the best, not this run");
            Assert.AreEqual(1, s.StageStars.Count);
        }

        [Test]
        public void CompleteStage_Won_MoreStarsLater_RaisesBest_PerStage()
        {
            var s = State();
            Finish(s, "s1", true, 1);
            Finish(s, "s2", true, 2);

            var p = (StageRewardPayload)Finish(s, "s1", true, 3).Payload;

            Assert.AreEqual(3, p.Stars);
            Assert.AreEqual(3, StarsOf(s, "s1"));
            Assert.AreEqual(2, StarsOf(s, "s2"), "another stage keeps its own stars");
            Assert.AreEqual(2, s.StageStars.Count, "raised in place, not added twice");
        }

        [Test]
        public void CompleteStage_Lost_RecordsNoStars()
        {
            var s = State();
            Finish(s, "s1", true, 1);

            var p = (StageRewardPayload)Finish(s, "s1", false, 3).Payload;

            Assert.AreEqual(1, StarsOf(s, "s1"), "a loss never raises stars, whatever the client sends");
            Assert.AreEqual(0, p.Stars);
            var fresh = State();
            Finish(fresh, "s1", false, 3);
            Assert.IsEmpty(fresh.StageStars);
        }

        [Test]
        public void CompleteStage_Rejected_LeavesStarsUntouched()
        {
            var data = Data();
            var s = State();
            Finish(s, "s1", true, 1);
            ServerHandlers.EnterStage(s, data, Ctx(), "s1", Team("a"));
            var snap = Snap(s);

            AssertRejected(ServerHandlers.CompleteStage(s, data, Ctx(), "wrong", true, 3), CommandCode.TicketMismatch, s, snap, "wrong ticket");
            Assert.AreEqual(1, StarsOf(s, "s1"));
        }

        [Test]
        public void Story_HasNoStars()
        {
            var s = State("s1", "s2");
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStory(s, Data(), "st").Code);
            Assert.IsEmpty(s.StageStars);
        }

        [Test]
        public void ResetState_ClearsStars()
        {
            var s = State();
            Finish(s, "s1", true, 3);
            Assert.IsNotEmpty(s.StageStars, "setup");

            Assert.IsEmpty(ServerHandlers.ResetState(Data(), "keep", DateTime.UtcNow).StageStars);
        }

        [Test]
        public void Story_LockedOrCleared_Rejected()
        {
            var data = Data();

            void Case(string label, ServerState s, string stage, CommandCode expected)
            {
                var snap = Snap(s);
                AssertRejected(ServerHandlers.CompleteStory(s, data, stage), expected, s, snap, label);
            }

            Case("unknown stage", State("s2"), "nope", CommandCode.Invalid);
            Case("battle stage", State("s1", "s2"), "s2", CommandCode.WrongKind);
            Case("locked: s2 not cleared", State("s1"), "st", CommandCode.Locked);
            Case("locked: nothing cleared", State(), "st", CommandCode.Locked);
            Case("already cleared", State("s1", "s2", "st"), "st", CommandCode.AlreadyCleared);
        }

        [Test]
        public void Story_MarksCleared_NoReward()
        {
            var data = Data();
            var s = State("s1", "s2");
            var before = (s.Gem, s.Stamina.Current, s.Stamina.AnchorUtcTicks);
            Assert.AreEqual(CommandCode.Locked, Enter(s, "s3", "a").Code, "setup: s3 is locked behind the story");

            var r = ServerHandlers.CompleteStory(s, data, "st");

            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.IsNull(r.Payload);
            CollectionAssert.AreEqual(new[] { "s1", "s2", "st" }, s.ClearedStages);
            Assert.AreEqual(before, (s.Gem, s.Stamina.Current, s.Stamina.AnchorUtcTicks), "no reward, no stamina");
            Assert.AreEqual(CommandCode.Ok, Enter(s, "s3", "a").Code, "clearing the story opens the next stage");
        }

        [Test]
        public void ResetState_NewGamePlusSession()
        {
            var data = Data();

            var s = ServerHandlers.ResetState(data, "keep-me", DateTime.UtcNow);

            Assert.AreEqual("keep-me", s.ActiveSessionId);
            Assert.AreEqual(1500, s.Gem);
            CollectionAssert.AreEqual(new[] { "a", "b" }, s.OwnedCharacterIds);
            Assert.AreEqual((100, 0L), (s.Stamina.Current, s.Stamina.AnchorUtcTicks), "full stamina");
            Assert.AreEqual(0, s.Revision);
            CollectionAssert.IsEmpty(s.ClearedStages);
            Assert.AreEqual(("", "", "", ""), (s.PendingTicket, s.PendingStageId, s.LastRequestId, s.LastResultJson));

            s.OwnedCharacterIds.Add("x");
            var again = ServerHandlers.ResetState(data, "other", DateTime.UtcNow);
            CollectionAssert.AreEqual(new[] { "a", "b" }, again.OwnedCharacterIds, "each reset is a fresh state");
            CollectionAssert.AreEqual(new[] { "a", "b" }, data.NewGame.StarterCharacterIds, "the data is not shared with the state");
        }
    

        [Test]
        public void CompleteStage_Won_CountsDailyWins()
        {
            var data = Data();
            var s = State();
            var ctx = Ctx();

            foreach (var stage in new[] { "s1", "s1" })
            {
                var enter = ServerHandlers.EnterStage(s, data, ctx, stage, Team("a"));
                Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, ctx, ((EnterStagePayload)enter.Payload).Ticket, true).Code);
            }
            Assert.AreEqual(2, s.Missions.DailyWins, "a repeated stage still counts");
            Assert.AreEqual(MissionRules.DayIndex(T0), s.Missions.DailyDay);

            var lost = ServerHandlers.EnterStage(s, data, ctx, "s1", Team("a"));
            ServerHandlers.CompleteStage(s, data, ctx, ((EnterStagePayload)lost.Payload).Ticket, false);
            Assert.AreEqual(2, s.Missions.DailyWins, "a loss does not count");
        }

        [Test]
        public void CompleteStage_NewDay_ResetsWinsThenCounts()
        {
            var data = Data();
            var s = State();
            s.Missions.DailyDay = MissionRules.DayIndex(T0);
            s.Missions.DailyWins = 4;
            s.Missions.DailyClaimed.Add("daily_win_5");
            var nextDay = T0.AddDays(1);
            var ctx = Ctx(nextDay);

            var enter = ServerHandlers.EnterStage(s, data, ctx, "s1", Team("a"));
            ServerHandlers.CompleteStage(s, data, ctx, ((EnterStagePayload)enter.Payload).Ticket, true);

            Assert.AreEqual(1, s.Missions.DailyWins, "the old 4 are gone, today's win is 1");
            CollectionAssert.IsEmpty(s.Missions.DailyClaimed);
            Assert.AreEqual(MissionRules.DayIndex(nextDay), s.Missions.DailyDay);
        }
    }
}
