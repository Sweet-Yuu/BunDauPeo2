using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Màn trận s1, s2, s3 và cốt truyện st (thứ tự s1, s2, st, s3). Thể lực 100, hồi 300 giây/điểm.
    // Trận là trận thật trên ChessTestData: mỗi màn chỉ có một Vua địch nên đội mẫu (Vua, Hậu, Mã) luôn thắng.
    public class HandlerStageTests
    {
        const long Regen = 300L * TimeSpan.TicksPerSecond;
        static readonly DateTime T0 = new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc);

        int _ids;

        [SetUp]
        public void SetUp() => _ids = 0;

        static StageData Stage(string id, int kind, int cost, long onceGem, long onceCoin, long fixedGem, long fixedCoin)
        {
            var stage = ChessTestData.EasyStage(id);
            stage.Kind = kind;
            stage.StaminaCost = cost;
            stage.FirstClear = new RewardData { Gem = onceGem, Coin = onceCoin };
            stage.Repeat = new RewardData { Gem = fixedGem, Coin = fixedCoin };
            return stage;
        }

        static GameData Data()
        {
            var data = ChessTestData.Data();
            data.Stamina = new StaminaData { Max = 100, RegenSeconds = 300 };
            data.Stages = new List<StageData>
            {
                Stage("s1", 0, 10, 100, 5, 10, 1),
                Stage("s2", 0, 20, 200, 7, 20, 2),
                Stage("st", 1, 0, 0, 0, 0, 0),
                Stage("s3", 0, 30, 300, 9, 30, 3),
            };
            data.NewGame = new NewGameData { StartingGem = 1500, StarterCharacterIds = new List<string> { "king", "knight" } };
            // Cấp 1→2 cần 10 EXP, 2→3 cần 15; thưởng 5 Coin × cấp mới; tối đa cấp 3.
            data.Leveling = new LevelingData { MaxPlayerLevel = 3, ExpBase = 5, ExpPerLevel = 5, LevelUpRewardCoinPerLevel = 5 };
            data.Items = new List<ItemData>
            {
                new ItemData { Id = "item_farm", Group = (int)ItemGroup.FarmIngredient },
                new ItemData { Id = "item_frag_a", Group = (int)ItemGroup.Fragment, CharacterId = "king" },
                new ItemData { Id = ServerHandlers.SweepTicketId, Group = (int)ItemGroup.SweepTicket },
            };
            data.IngredientCap = 50;
            return data;
        }

        static ServerState State(params string[] cleared)
        {
            var s = ServerState.NewGame(Data());
            s.OwnedCharacterIds = new List<string> { "king", "queen", "knight", "bishop", "rook" };
            s.ClearedStages.AddRange(cleared);
            return s;
        }

        ServerContext Ctx(DateTime? now = null) =>
            new ServerContext { NowUtc = now ?? T0, NewId = () => "t" + (++_ids), Random = new Random(_ids + 1) };

        static List<ChessPlacement> Team() => ChessTestData.Team();

        // Mọi field của state, để so "từ chối thì không đổi gì" (Clone phòng handler sửa tại chỗ rồi mới từ chối).
        static string Snap(ServerState s) => UnityEngine.JsonUtility.ToJson(s);

        static void AssertRejected(HandlerOutcome r, CommandCode code, ServerState original, string snap, string label)
        {
            Assert.AreEqual(code, r.Code, label);
            Assert.IsNull(r.State, label);
            Assert.AreEqual(snap, Snap(original), label + ": the stored state is untouched");
        }

        static HandlerOutcome EnterWith(ServerState s, GameData data, ServerContext ctx, string stage, List<ChessPlacement> team) =>
            ServerHandlers.EnterStage(s, data, ctx, stage, team, ChessReplay.DataMark(data));

        HandlerOutcome Enter(ServerState s, string stage, GameData data = null) => EnterWith(s, data ?? Data(), Ctx(), stage, Team());

        // Nước đi thắng của đúng trận đang chờ trong state.
        static List<ChessMove> WinningMoves(ServerState s, GameData data)
        {
            var game = ChessTestData.PlayOut(data, data.Stages.Find(x => x.Id == s.PendingStageId), s.PendingBattle.Team, s.PendingBattle.Seed);
            Assert.AreEqual((int)ChessResult.Won, game.Final.Result, "setup: the easy stage is always won");
            return game.PlayerMoves;
        }

        // Vào màn rồi thắng.
        HandlerOutcome Win(ServerState s, string stage, GameData data = null, ServerContext ctx = null)
        {
            data ??= Data();
            ctx ??= Ctx();
            Assert.AreEqual(CommandCode.Ok, EnterWith(s, data, ctx, stage, Team()).Code, $"setup: enter {stage}");
            return ServerHandlers.CompleteStage(s, data, ctx, s.PendingTicket, WinningMoves(s, data));
        }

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

            void Case(string label, ServerState s, string stage, List<ChessPlacement> team, CommandCode expected, string mark = null)
            {
                var snap = Snap(s);
                var r = ServerHandlers.EnterStage(s, data, Ctx(), stage, team, mark ?? ChessReplay.DataMark(data));
                AssertRejected(r, expected, s, snap, label);
            }

            var none = new List<ChessPlacement>();
            var unowned = new List<ChessPlacement> { ChessTestData.Place(ChessClass.Pawn, 0, 5) };
            data.Stages.Add(new StageData { Id = "empty" });
            Case("wrong data mark, unknown stage", Drained(), "nope", none, CommandCode.DataMismatch, "other");
            Case("unknown stage", Drained(), "nope", none, CommandCode.Invalid);
            Case("null stage id", Drained(), null, none, CommandCode.Invalid);
            Case("story stage, locked, empty team", Drained(), "st", none, CommandCode.WrongKind);
            Case("stage without enemies, locked", Drained(), "empty", none, CommandCode.Invalid);
            Case("locked battle stage", Drained(), "s2", none, CommandCode.Locked);
            Case("empty team", Drained(), "s1", none, CommandCode.EmptyTeam);
            Case("null team", Drained(), "s1", null, CommandCode.EmptyTeam);
            Case("unowned member on a bad cell", Drained(), "s1", unowned, CommandCode.NotOwned);
            Case("null member", Drained(), "s1", new List<ChessPlacement> { null }, CommandCode.NotOwned);
            Case("member without id", Drained(), "s1", new List<ChessPlacement> { new ChessPlacement { CharacterId = null } }, CommandCode.NotOwned);
            Case("no King", Drained(), "s1", Team().GetRange(1, 2), CommandCode.BadFormation);
            Case("not enough stamina", Drained(), "s1", Team(), CommandCode.NotEnoughStamina);

            // Thiếu thể lực sau khi đã hồi một phần: mốc và số hồi của state gốc vẫn y nguyên.
            var partial = State();
            partial.Stamina = new StaminaState { Current = 5, AnchorUtcTicks = T0.Ticks - 650 * TimeSpan.TicksPerSecond };
            Case("not enough stamina after regen", partial, "s1", Team(), CommandCode.NotEnoughStamina);

            // Đối chứng: mở khoá đúng thì qua; chính màn đã qua luôn mở dù màn trước chưa qua.
            Assert.AreEqual(CommandCode.Ok, Enter(State("s1"), "s2").Code, "s2 opens once s1 is cleared");
            Assert.AreEqual(CommandCode.Ok, Enter(State("s2"), "s2").Code, "a cleared stage stays open even if the one before is not cleared");
            Assert.AreEqual(CommandCode.Ok, Enter(State("s1", "s2", "st"), "s3").Code, "clearing the story opens s3");
            Assert.AreEqual(CommandCode.Locked, Enter(State("s1", "s2"), "s3").Code, "s3 waits for the story stage");
        }

        [Test]
        public void Enter_BadFormation_NoStaminaSpent()
        {
            var s = State();
            s.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks - 100 * TimeSpan.TicksPerSecond };
            var snap = Snap(s);
            void Case(string label, params ChessPlacement[] team) =>
                AssertRejected(EnterWith(s, Data(), Ctx(T0.AddSeconds(1000)), "s1", new List<ChessPlacement>(team)), CommandCode.BadFormation, s, snap, label);
            var king = ChessTestData.Place(ChessClass.King, 0, 0);

            Case("the King alone", king);
            Case("third row", king, ChessTestData.Place(ChessClass.Queen, 0, 2));
            Case("two pieces on one cell", king, ChessTestData.Place(ChessClass.Queen, 0, 0));
            Case("the same character twice", king, ChessTestData.Place(ChessClass.Rook, 1, 0), ChessTestData.Place(ChessClass.Rook, 2, 0));
            Case("negative cell", king, new ChessPlacement { CharacterId = "queen", Cell = -1 });
        }

        [Test]
        public void Enter_DataMismatch_NoStaminaSpent()
        {
            var s = State();
            var snap = Snap(s);
            foreach (var mark in new[] { null, "", ChessReplay.DataMark(Data(), rulesVersion: ChessReplay.RulesVersion + 1) })
                AssertRejected(ServerHandlers.EnterStage(s, Data(), Ctx(), "s1", Team(), mark), CommandCode.DataMismatch, s, snap, $"mark '{mark}'");
        }

        [Test]
        public void Enter_UsesServerLevelsAndStars_IgnoresClient()
        {
            var s = State();
            s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "queen", Level = 4 });
            s.StarUps.Add(new StarUpEntry { CharacterId = "knight", Count = 2 });
            var sent = Team();
            sent.Reverse();
            foreach (var t in sent) (t.Level, t.StarUps) = (99, 9);

            var payload = (EnterStagePayload)EnterWith(s, Data(), Ctx(), "s1", sent).Payload;

            var expected = new[] { ("knight", 3, 1, 2), ("queen", 2, 4, 0), ("king", 0, 1, 0) };
            CollectionAssert.AreEqual(expected, s.PendingBattle.Team.ConvertAll(t => (t.CharacterId, t.Cell, t.Level, t.StarUps)), "the order sent is kept");
            CollectionAssert.AreEqual(expected, payload.Team.ConvertAll(t => (t.CharacterId, t.Cell, t.Level, t.StarUps)));
            Assert.AreNotEqual(0u, s.PendingBattle.Seed);
            Assert.AreEqual(s.PendingBattle.Seed, payload.Seed);
        }

        [Test]
        public void Enter_TeamNotOwned_Rejected_NoStaminaSpent()
        {
            var s = State();
            s.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks - 100 * TimeSpan.TicksPerSecond };
            s.OwnedCharacterIds.Remove("queen");
            var snap = Snap(s);

            AssertRejected(EnterWith(s, Data(), Ctx(T0.AddSeconds(1000)), "s1", Team()), CommandCode.NotOwned, s, snap, "unowned member");

            s.OwnedCharacterIds.Add("queen");
            Assert.AreEqual(CommandCode.Ok, EnterWith(s, Data(), Ctx(T0.AddSeconds(1000)), "s1", Team()).Code, "the same state accepts a valid team afterwards");
        }

        [Test]
        public void Enter_SpendsStamina_ByServerTime_IssuesTicket()
        {
            // 2,5 chặng đã trôi tới giờ server: +2 điểm, mốc giữ nửa chặng dở.
            var s = State();
            s.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks - 750 * TimeSpan.TicksPerSecond };

            var r = Enter(s, "s1");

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
            Assert.AreEqual(CommandCode.Ok, Enter(full, "s1").Code);
            Assert.AreEqual((90, T0.Ticks), (full.Stamina.Current, full.Stamina.AnchorUtcTicks));

            // Cùng state, giờ server khác thì kết quả khác: thể lực đo theo ctx, không theo máy.
            var later = State();
            later.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = T0.Ticks };
            EnterWith(later, Data(), Ctx(T0.AddSeconds(3 * 300)), "s1", Team());
            Assert.AreEqual(43, later.Stamina.Current, "50 + 3 - 10");
        }

        [Test]
        public void Enter_NewTicketReplacesOld()
        {
            var data = Data();
            var s = State("s1");
            var ctx = Ctx();

            Assert.AreEqual(CommandCode.Ok, EnterWith(s, data, ctx, "s1", Team()).Code);
            var (oldTicket, oldSeed) = (s.PendingTicket, s.PendingBattle.Seed);
            Assert.AreEqual(CommandCode.Ok, EnterWith(s, data, ctx, "s2", Team()).Code);

            Assert.AreNotEqual(oldTicket, s.PendingTicket);
            Assert.AreNotEqual(oldSeed, s.PendingBattle.Seed);
            Assert.AreEqual("s2", s.PendingStageId);
            Assert.AreEqual(100 - 10 - 20, s.Stamina.Current, "both entries paid");

            var moves = WinningMoves(s, data);
            var snap = Snap(s);
            AssertRejected(ServerHandlers.CompleteStage(s, data, Ctx(), oldTicket, moves), CommandCode.TicketMismatch, s, snap, "the replaced ticket");
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, Ctx(), s.PendingTicket, moves).Code);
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
                AssertRejected(ServerHandlers.CompleteStage(none, data, Ctx(), ticket, null), CommandCode.TicketMismatch, none, snap, $"no pending, ticket '{ticket}'");
            }

            var pending = State();
            Enter(pending, "s1");
            pending.PendingTicket = "t5";
            var moves = WinningMoves(pending, data);
            foreach (var ticket in new[] { "", null, "t4", "T5", "t5 " })
            {
                var snap = Snap(pending);
                AssertRejected(ServerHandlers.CompleteStage(pending, data, Ctx(), ticket, moves), CommandCode.TicketMismatch, pending, snap, $"ticket '{ticket}'");
            }

            // Ticket đúng nhưng màn đã biến khỏi dữ liệu: từ chối, không ghi gì.
            pending.PendingStageId = "gone";
            var goneSnap = Snap(pending);
            AssertRejected(ServerHandlers.CompleteStage(pending, data, Ctx(), "t5", moves), CommandCode.Invalid, pending, goneSnap, "stage missing from data");
        }

        [Test]
        public void Complete_ReplayWon_GrantsFixedPlusOnce_FirstTime()
        {
            var s = State();
            s.Gem = 1000;

            var r = Win(s, "s1");

            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (StageRewardPayload)r.Payload;
            Assert.AreEqual((true, 110L, 6L), (p.FirstClear, p.Gem, p.Coin), "fixed 10 + 1, one-time 100 + 5");
            Assert.AreEqual((10L, 1L, 100L, 5L), (p.Fixed.Gem, p.Fixed.Coin, p.Once.Gem, p.Once.Coin));
            Assert.AreEqual(1110, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages);
            Assert.AreEqual(("", "", 0u, 0), (s.PendingTicket, s.PendingStageId, s.PendingBattle.Seed, s.PendingBattle.Team.Count), "the ticket is spent");
            Assert.IsEmpty(s.StageStars, "stars are no longer recorded");
        }

        [Test]
        public void Complete_SecondWin_FixedOnly()
        {
            var s = State();
            s.Gem = 1000;
            Win(s, "s1");

            var p = (StageRewardPayload)Win(s, "s1").Payload;

            Assert.AreEqual((false, 10L, 1L), (p.FirstClear, p.Gem, p.Coin));
            Assert.AreEqual((10L, 0L, 0L, 0), (p.Fixed.Gem, p.Once.Gem, p.Once.Coin, p.Once.Items.Count));
            Assert.AreEqual(1120, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages, "cleared once, not twice");

            // Màn khác có số khác: thưởng lấy đúng màn đã vào, không phải màn đầu danh sách.
            var other = (StageRewardPayload)Win(s, "s2").Payload;
            Assert.AreEqual((true, 220L, 9L), (other.FirstClear, other.Gem, other.Coin));
        }

        // Không ra thắng: ghi state (vé mất) nhưng không thưởng, không qua màn, không tính trận thắng.
        void AssertLost(string label, Func<List<ChessMove>, List<ChessMove>> change, GameData data = null)
        {
            data ??= Data();
            var s = State();
            s.Gem = 1000;
            EnterWith(s, data, Ctx(), "s1", Team());
            var moves = change(ChessTestData.PlayOut(data, data.Stages[0], s.PendingBattle.Team, s.PendingBattle.Seed).PlayerMoves);
            var (ticket, coin, stamina) = (s.PendingTicket, s.Coin, s.Stamina.Current);

            var r = ServerHandlers.CompleteStage(s, data, Ctx(), ticket, moves);

            Assert.AreEqual(CommandCode.BattleRejected, r.Code, label);
            Assert.AreSame(s, r.State, label + ": the spent ticket is saved");
            Assert.IsNull(r.Payload, label);
            Assert.AreEqual((1000L, coin, stamina, 0), (s.Gem, s.Coin, s.Stamina.Current, s.Missions.DailyWins), label);
            CollectionAssert.IsEmpty(s.ClearedStages, label);
            CollectionAssert.IsEmpty(s.Items, label);
            Assert.AreEqual(("", "", 0u), (s.PendingTicket, s.PendingStageId, s.PendingBattle.Seed), label);
            Assert.AreEqual(CommandCode.TicketMismatch, ServerHandlers.CompleteStage(s, data, Ctx(), ticket, moves).Code, label + ": no second try");
        }

        // Server lên số liệu mới giữa trận: nước thắng cũ không còn thắng thì hoàn thể lực, mã riêng, vé vẫn mất.
        [Test]
        public void Complete_StageChangedMidBattle_Outdated_StaminaBack()
        {
            var s = State();
            s.Gem = 1000;
            var before = s.Stamina.Current;
            EnterWith(s, Data(), Ctx(), "s1", Team());
            var moves = WinningMoves(s, Data());
            var data = Data();
            data.Stages[0].Enemies[0].Hp = 50000;

            var r = ServerHandlers.CompleteStage(s, data, Ctx(), s.PendingTicket, moves);

            Assert.AreEqual(CommandCode.BattleOutdated, r.Code);
            Assert.AreSame(s, r.State);
            Assert.AreEqual((before, 1000L, "", ""), (s.Stamina.Current, s.Gem, s.PendingTicket, s.PendingBattle.DataMark));
            CollectionAssert.IsEmpty(s.ClearedStages);
        }

        // Bản mới bỏ mất nhân vật đang trong trận: không được ném lỗi (máy gửi lại mãi), vé xoá và hoàn thể lực.
        [Test]
        public void Complete_CharacterRemovedMidBattle_Outdated_TicketCleared()
        {
            var s = State();
            var before = s.Stamina.Current;
            EnterWith(s, Data(), Ctx(), "s1", Team());
            var moves = WinningMoves(s, Data());
            var data = Data();
            data.Characters.RemoveAll(c => c.Id == Team()[0].CharacterId);
            Assert.Catch(() => ChessReplay.Run(data, data.Stages[0], s.PendingBattle.Team, s.PendingBattle.Seed, moves), "setup: the replay throws");

            var r = ServerHandlers.CompleteStage(s, data, Ctx(), s.PendingTicket, moves);

            Assert.AreEqual((CommandCode.BattleOutdated, before, ""), (r.Code, s.Stamina.Current, s.PendingTicket));
        }

        // Số liệu đổi ở chỗ khác, hoặc nhân vật lên cấp giữa trận: trận vẫn ra thắng nên vẫn có thưởng.
        [Test]
        public void Complete_OtherStageChangedOrLevelUpMidBattle_StillPaid()
        {
            var s = State();
            s.Gem = 1000;
            EnterWith(s, Data(), Ctx(), "s1", Team());
            var moves = WinningMoves(s, Data());
            var data = Data();
            data.Stages[1].Enemies[0].Hp = 50000;
            s.CharacterLevels.RemoveAll(e => e.CharacterId == "queen");
            s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "queen", Level = 9 });

            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, Ctx(), s.PendingTicket, moves).Code);
            Assert.AreEqual(1110, s.Gem);
        }

        [Test]
        public void Complete_IllegalMove_NoReward_TicketCleared()
        {
            AssertLost("first move goes off the board", moves =>
            {
                var bad = moves[0];
                bad.To = 99;
                moves[0] = bad;
                return moves;
            });
            AssertLost("a move after the end", moves => { moves.Add(moves[0]); return moves; });
            AssertLost("too many moves", moves => { while (moves.Count <= 100) moves.Add(moves[0]); return moves; });
        }

        [Test]
        public void Complete_Unfinished_NoReward()
        {
            AssertLost("last move missing", moves => moves.GetRange(0, moves.Count - 1));
            AssertLost("no moves", moves => new List<ChessMove>());
            AssertLost("null moves", moves => null);
        }

        [Test]
        public void Complete_ReplayLost_NoReward()
        {
            var data = Data();
            data.Stages[0].AiLevel = (int)ChessAiLevel.Normal;
            for (var column = 0; column < 6; column++) data.Stages[0].Enemies.Add(ChessTestData.Enemy(ChessClass.Queen, column, 4, 100));
            AssertLost("a real battle that was lost", moves => moves, data);
        }

        // Vé cấp trước trận cờ (state cũ) không có hạt giống.
        [Test]
        public void Complete_OldTicketWithoutSeed_BattleRejected()
        {
            var s = State();
            (s.PendingTicket, s.PendingStageId) = ("t", "s1");
            Assert.AreEqual(CommandCode.BattleRejected, ServerHandlers.CompleteStage(s, Data(), Ctx(), "t", new List<ChessMove>()).Code);
        }

        static ServerRequest Req(string id) => new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = id };

        static string Json(object value) => UnityEngine.JsonUtility.ToJson(value);

        [Test]
        public void Complete_SameRequestId_RewardOnce_SamePayload()
        {
            var data = Data();
            var s = State();
            s.ActiveSessionId = "sess";
            s.Gem = 1000;
            var entered = CommandRunner.Run(s, Req("enter"), x => EnterWith(x, data, Ctx(), "s1", Team()), Json).ToWrite;
            var moves = WinningMoves(entered, data);
            CommandRun Complete(ServerState from) =>
                CommandRunner.Run(from, Req("win"), x => ServerHandlers.CompleteStage(x, data, Ctx(), entered.PendingTicket, moves), Json);

            var first = Complete(entered);
            var second = Complete(first.ToWrite);

            Assert.AreEqual(((int)CommandCode.Ok, 1110L), (first.Response.Code, first.ToWrite.Gem));
            Assert.IsNull(second.ToWrite);
            Assert.AreEqual((first.Response.Code, first.Response.ResultJson), (second.Response.Code, second.Response.ResultJson));
            Assert.AreEqual(1110, second.Response.State.Gem);
        }

        // Bản trễ của lệnh vào màn hoặc quét (đã chạy trước lệnh cuối) không trừ thể lực, không cấp vé lần hai.
        [Test]
        public void LateEnterOrSweep_NotRunAgain()
        {
            var data = Data();
            var s = State("s1");
            s.ActiveSessionId = "sess";
            s.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, 5));
            CommandRun Sweep(ServerState from, string id) => CommandRunner.Run(from, Req(id), x => ServerHandlers.SweepStage(x, data, Ctx(), "s1"), Json);
            CommandRun Enter1(ServerState from, string id) => CommandRunner.Run(from, Req(id), x => EnterWith(x, data, Ctx(), "s1", Team()), Json);

            var state = Enter1(Sweep(Enter1(s, "a").ToWrite, "b").ToWrite, "c").ToWrite;
            var snap = Snap(state);

            foreach (var late in new[] { Enter1(state, "a"), Sweep(state, "b") })
            {
                Assert.AreEqual((int)CommandCode.AlreadyDone, late.Response.Code);
                Assert.IsNull(late.ToWrite);
                Assert.AreEqual(snap, Snap(late.Response.State));
            }
        }

        // ---- Quét ----

        static ServerState WithTickets(int tickets, params string[] cleared)
        {
            var s = State(cleared);
            s.Gem = 1000;
            if (tickets > 0) s.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, tickets));
            return s;
        }

        [Test]
        public void Sweep_NotCleared_Rejected()
        {
            // s2 đang mở (s1 đã qua) nhưng chưa thắng lần nào.
            var s = WithTickets(1, "s1", "st");
            foreach (var (stage, code) in new[] { ("s2", CommandCode.NotCleared), ("st", CommandCode.WrongKind), ("nope", CommandCode.Invalid) })
            {
                var snap = Snap(s);
                AssertRejected(ServerHandlers.SweepStage(s, Data(), Ctx(), stage), code, s, snap, stage);
            }
        }

        // Tài khoản cũ đã qua màn mà chương chưa có đội địch: không quét lấy Gem được.
        [Test]
        public void Sweep_StageWithoutEnemies_Rejected()
        {
            var data = Data();
            data.Stages[0].Enemies.Clear();
            var s = WithTickets(1, "s1");
            var snap = Snap(s);
            AssertRejected(ServerHandlers.SweepStage(s, data, Ctx(), "s1"), CommandCode.Invalid, s, snap, "no enemies");
        }

        [Test]
        public void Sweep_NoTicket_Rejected_NoStamina()
        {
            var s = WithTickets(0, "s1");
            var snap = Snap(s);
            AssertRejected(ServerHandlers.SweepStage(s, Data(), Ctx(), "s1"), CommandCode.NotEnoughTickets, s, snap, "no ticket");

            // Có vé nhưng thiếu thể lực: vé cũng không mất.
            var tired = WithTickets(1, "s1");
            tired.Stamina = new StaminaState { Current = 9, AnchorUtcTicks = T0.Ticks };
            snap = Snap(tired);
            AssertRejected(ServerHandlers.SweepStage(tired, Data(), Ctx(), "s1"), CommandCode.NotEnoughStamina, tired, snap, "low stamina");
        }

        [Test]
        public void Sweep_GrantsFixed_ExpAndDailyWin()
        {
            var s = WithTickets(2, "s1");
            var coin = s.Coin;
            var data = ItemData();

            var r = ServerHandlers.SweepStage(s, data, Ctx(), "s1");

            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (StageRewardPayload)r.Payload;
            Assert.AreEqual((false, 10L, 1L, 10, 1, 10L), (p.FirstClear, p.Gem, p.Coin, p.StaminaCost, p.PlayerLevelsGained, p.LevelUpCoin));
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 1) }, p.Items, "fixed items only");
            Assert.AreEqual((0L, 0), (p.Once.Gem, p.Once.Items.Count));
            Assert.AreEqual((1010L, coin + 1 + 10, 90, 10L, 1), (s.Gem, s.Coin, s.Stamina.Current, s.PlayerExp, s.Missions.DailyWins));
            Assert.AreEqual((1L, 1L), (InventoryRules.Count(s, ServerHandlers.SweepTicketId), InventoryRules.Count(s, "item_farm")));
            Assert.AreEqual("", s.PendingTicket, "a sweep never touches the pending battle");
        }

        // Màn s1 thưởng Item: Một lần 4 nguyên liệu + 3 mảnh, Cố định 1 nguyên liệu.
        static GameData ItemData()
        {
            var data = Data();
            data.Stages[0].FirstClear.Items = new List<ItemCount> { new ItemCount("item_farm", 4), new ItemCount("item_frag_a", 3) };
            data.Stages[0].Repeat.Items = new List<ItemCount> { new ItemCount("item_farm", 1) };
            return data;
        }

        [Test]
        public void CompleteStage_Won_GrantsGemCoinItems_ThroughGrant()
        {
            var s = State();
            var coin = s.Coin;
            var p = (StageRewardPayload)Win(s, "s1", ItemData()).Payload;
            CollectionAssert.AreEquivalent(new[] { new ItemCount("item_farm", 5), new ItemCount("item_frag_a", 3) }, p.Items, "fixed 1 + one-time 4 in one line");
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 1) }, p.Fixed.Items);
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 4), new ItemCount("item_frag_a", 3) }, p.Once.Items);
            CollectionAssert.IsEmpty(p.Mailed);
            Assert.AreEqual(coin + 10 + 6, s.Coin, "entry level-up 10 + stage Coin 6");
            Assert.AreEqual((5L, 3L), (InventoryRules.Count(s, "item_farm"), InventoryRules.Count(s, "item_frag_a")));

            var repeat = (StageRewardPayload)Win(s, "s1", ItemData()).Payload;
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 1) }, repeat.Items);
            Assert.AreEqual(6L, InventoryRules.Count(s, "item_farm"));
        }

        [Test]
        public void CompleteStage_KhoDay_PayloadHasMailed()
        {
            var s = State();
            s.Items.Add(new ItemCount("item_farm", 48));
            var p = (StageRewardPayload)Win(s, "s1", ItemData()).Payload;
            CollectionAssert.AreEquivalent(new[] { new ItemCount("item_farm", 2), new ItemCount("item_frag_a", 3) }, p.Items, "the fragment does not count toward the cap");
            CollectionAssert.AreEqual(new[] { new ItemCount("item_farm", 3) }, p.Mailed);
            Assert.AreEqual(1, s.RewardMails.Count, "fixed and one-time overflow share one mail");
            Assert.AreEqual((ServerHandlers.MailSourceStage, "s1"), (s.RewardMails[0].SourceKey, s.RewardMails[0].SourceArg));
            Assert.AreEqual(50L, InventoryRules.Count(s, "item_farm"));
        }

        [Test]
        public void CompleteStage_UnknownItem_ChangesNothing()
        {
            var data = Data();
            data.Stages[0].Repeat.Items = new List<ItemCount> { new ItemCount("nope", 1) };
            var s = State();
            var r = Win(s, "s1", data);
            Assert.AreEqual((CommandCode.UnknownItem, (ServerState)null), (r.Code, r.State));
        }

        // ---- EXP người chơi khi vào màn (spec Item 7.1) ----

        [Test]
        public void EnterStage_AddsStaminaCostAsExp()
        {
            var s = State("s1", "s2", "st");
            var r = Enter(s, "s3");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.AreEqual(30, s.PlayerExp);
        }

        [Test]
        public void EnterStage_LevelUp_AddsCoinPerLevelTimesNewLevel()
        {
            var s = State();
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s1").Payload;
            Assert.AreEqual((1, 10L), (p.PlayerLevelsGained, p.LevelUpCoin), "10 EXP: level 1 -> 2, 5 Coin x 2");
            Assert.AreEqual(coin + 10, s.Coin);
        }

        [Test]
        public void EnterStage_TwoLevelsAtOnce_SumsBoth()
        {
            var s = State("s1", "s2", "st");
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s3").Payload;
            Assert.AreEqual((2, 25L), (p.PlayerLevelsGained, p.LevelUpCoin), "30 EXP: level 1 -> 3, 5 x 2 + 5 x 3");
            Assert.AreEqual(coin + 25, s.Coin);
        }

        [Test]
        public void EnterStage_AtMaxPlayerLevel_ExpAddsNoCoin()
        {
            var s = State("s1", "s2", "st");
            s.PlayerExp = 25;
            var coin = s.Coin;
            var p = (EnterStagePayload)Enter(s, "s3").Payload;
            Assert.AreEqual((0, 0L), (p.PlayerLevelsGained, p.LevelUpCoin));
            Assert.AreEqual(55, s.PlayerExp, "EXP still adds past the max level");
            Assert.AreEqual(coin, s.Coin);
        }

        [Test]
        public void Complete_SameTicketTwice_SecondMismatch()
        {
            var data = Data();
            var s = State();
            s.Gem = 1000;
            EnterWith(s, data, Ctx(), "s1", Team());
            var (ticket, moves) = (s.PendingTicket, WinningMoves(s, data));
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.CompleteStage(s, data, Ctx(), ticket, moves).Code);
            var snap = Snap(s);

            AssertRejected(ServerHandlers.CompleteStage(s, data, Ctx(), ticket, moves), CommandCode.TicketMismatch, s, snap, "the same ticket again");
            Assert.AreEqual(1110, s.Gem, "paid once");
        }

        // ---- Đăng nhập: cấp bù quân khởi đầu (spec Trận cờ 3.3) ----

        [Test]
        public void Bootstrap_MissingStarter_Granted_Once()
        {
            var old = State();
            old.OwnedCharacterIds = new List<string> { "queen", "knight" };

            var first = ServerHandlers.Bootstrap(old, Data(), Ctx()).State;
            CollectionAssert.AreEqual(new[] { "queen", "knight", "king" }, first.OwnedCharacterIds);
            var second = ServerHandlers.Bootstrap(first, Data(), Ctx()).State;
            CollectionAssert.AreEqual(new[] { "queen", "knight", "king" }, second.OwnedCharacterIds);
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
            Assert.AreEqual(CommandCode.Locked, Enter(s, "s3").Code, "setup: s3 is locked behind the story");

            var r = ServerHandlers.CompleteStory(s, data, "st");

            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.IsNull(r.Payload);
            CollectionAssert.AreEqual(new[] { "s1", "s2", "st" }, s.ClearedStages);
            Assert.AreEqual(before, (s.Gem, s.Stamina.Current, s.Stamina.AnchorUtcTicks), "no reward, no stamina");
            Assert.AreEqual(CommandCode.Ok, Enter(s, "s3").Code, "clearing the story opens the next stage");
        }

        [Test]
        public void ResetState_NewGamePlusSession()
        {
            var data = Data();

            var s = ServerHandlers.ResetState(data, "keep-me", DateTime.UtcNow);

            Assert.AreEqual("keep-me", s.ActiveSessionId);
            Assert.AreEqual(1500, s.Gem);
            CollectionAssert.AreEqual(new[] { "king", "knight" }, s.OwnedCharacterIds);
            Assert.AreEqual((100, 0L), (s.Stamina.Current, s.Stamina.AnchorUtcTicks), "full stamina");
            Assert.AreEqual(0, s.Revision);
            CollectionAssert.IsEmpty(s.ClearedStages);
            Assert.AreEqual(("", "", "", ""), (s.PendingTicket, s.PendingStageId, s.LastRequestId, s.LastResultJson));

            s.OwnedCharacterIds.Add("x");
            var again = ServerHandlers.ResetState(data, "other", DateTime.UtcNow);
            CollectionAssert.AreEqual(new[] { "king", "knight" }, again.OwnedCharacterIds, "each reset is a fresh state");
            CollectionAssert.AreEqual(new[] { "king", "knight" }, data.NewGame.StarterCharacterIds, "the data is not shared with the state");
        }
    

        [Test]
        public void CompleteStage_Won_CountsDailyWins()
        {
            var s = State();
            Win(s, "s1");
            Win(s, "s1");
            Assert.AreEqual(2, s.Missions.DailyWins, "a repeated stage still counts");
            Assert.AreEqual(MissionRules.DayIndex(T0), s.Missions.DailyDay);
        }

        [Test]
        public void CompleteStage_NewDay_ResetsWinsThenCounts()
        {
            var s = State();
            s.Missions.DailyDay = MissionRules.DayIndex(T0);
            s.Missions.DailyWins = 4;
            s.Missions.DailyClaimed.Add("daily_win_5");
            var nextDay = T0.AddDays(1);
            Win(s, "s1", ctx: Ctx(nextDay));

            Assert.AreEqual(1, s.Missions.DailyWins, "the old 4 are gone, today's win is 1");
            CollectionAssert.IsEmpty(s.Missions.DailyClaimed);
            Assert.AreEqual(MissionRules.DayIndex(nextDay), s.Missions.DailyDay);
        }
    }
}
