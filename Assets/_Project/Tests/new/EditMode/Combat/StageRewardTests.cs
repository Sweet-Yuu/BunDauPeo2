using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Thưởng Ngẫu nhiên và thứ tự mở màn (spec hành trình 4.1, 4.3). Trận thật trên ChessTestData: mỗi màn một Vua địch nên luôn thắng.
    public class StageRewardTests
    {
        const string Ticket = ServerHandlers.SweepTicketId, Farm = "item_farm";
        static readonly DateTime Now = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc);

        int _ids;

        [SetUp]
        public void SetUp() => _ids = 0;

        // Màn Khó đứng CUỐI danh sách nhưng mở theo 2-10.
        static GameData Data(params RandomReward[] random)
        {
            var data = ChessTestData.Data();
            data.Stamina = new StaminaData { Max = 100, RegenSeconds = 300 };
            data.IngredientCap = 50;
            data.Items = new List<ItemData>
            {
                new ItemData { Id = Ticket, Group = (int)ItemGroup.SweepTicket }, new ItemData { Id = Farm, Group = (int)ItemGroup.FarmIngredient },
            };
            data.Stages = new[] { "st_1_1", "st_2_10", "st_3_1", "st_3_10", "st_h_1" }.Select(id => ChessTestData.EasyStage(id)).ToList();
            data.Stages[0].Repeat.Random.AddRange(random);
            data.Stages[4].UnlockStageId = "st_2_10";
            return data;
        }

        static ServerState State(params string[] cleared)
        {
            var s = new ServerState { ActiveSessionId = "sess", Stamina = new StaminaState { Current = 100 } };
            s.OwnedCharacterIds.AddRange(ChessTestData.Data().Characters.Select(c => c.Id));
            s.ClearedStages.AddRange(cleared);
            return s;
        }

        ServerContext Ctx(int seed = 1) => new ServerContext { NowUtc = Now, NewId = () => "t" + (++_ids), Random = new Random(seed) };

        HandlerOutcome Enter(ServerState s, GameData data, string stage) =>
            ServerHandlers.EnterStage(s, data, Ctx(), stage, ChessTestData.Team(), ChessReplay.DataMark(data));

        static List<ChessMove> WinningMoves(ServerState s, GameData data) =>
            ChessTestData.PlayOut(data, data.Stages.Find(x => x.Id == s.PendingStageId), s.PendingBattle.Team, s.PendingBattle.Seed).PlayerMoves;

        StageRewardPayload Win(ServerState s, GameData data)
        {
            Assert.AreEqual(CommandCode.Ok, Enter(s, data, "st_1_1").Code, "setup");
            return (StageRewardPayload)ServerHandlers.CompleteStage(s, data, Ctx(), s.PendingTicket, WinningMoves(s, data)).Payload;
        }

        static RandomReward Reward(string id, int chance, int min, int max) => new RandomReward { Id = id, ChancePercent = chance, Min = min, Max = max };

        [Test]
        public void Ticket_30Percent_1To2_FixedSeed()
        {
            var reward = new RewardData { Random = { Reward(Ticket, 30, 1, 2) } };
            var random = new Random(12345);
            var counts = new int[3];
            for (var i = 0; i < 10_000; i++)
            {
                var lucky = ServerHandlers.RollRandom(reward, random);
                counts[lucky.Count == 0 ? 0 : (int)lucky[0].Count]++;
            }

            Assert.That(counts[1] + counts[2], Is.InRange(2800, 3200));
            Assert.That(counts[1], Is.InRange(1300, 1700), "1 and 2 are equally likely");
        }

        [Test]
        public void Lucky_AddedToItems_ShownApart()
        {
            var data = Data(Reward(Ticket, 100, 2, 2), Reward(Farm, 0, 5, 5));
            data.Stages[0].Repeat.Items.Add(new ItemCount(Ticket, 1));
            var s = State();
            var p = Win(s, data);
            CollectionAssert.AreEqual(new[] { new ItemCount(Ticket, 2) }, p.Lucky.Items);
            CollectionAssert.AreEqual(new[] { new ItemCount(Ticket, 1) }, p.Fixed.Items);
            CollectionAssert.AreEqual(new[] { new ItemCount(Ticket, 3) }, p.Items);
            Assert.AreEqual(3, InventoryRules.Count(s, Ticket));
        }

        [Test]
        public void Sweep_NeverRollsRandom()
        {
            var data = Data(Reward(Farm, 100, 1, 1));
            var s = State("st_1_1");
            s.Items.Add(new ItemCount(Ticket, 1));
            var p = (StageRewardPayload)ServerHandlers.SweepStage(s, data, Ctx(), "st_1_1").Payload;
            CollectionAssert.IsEmpty(p.Lucky.Items);
            CollectionAssert.IsEmpty(s.Items, "the ticket is spent, nothing is rolled");
        }

        [Test]
        public void SameRequestId_SameLucky_NotGrantedTwice()
        {
            var data = Data(Reward(Farm, 100, 1, 9));
            var entered = State();
            Assert.AreEqual(CommandCode.Ok, Enter(entered, data, "st_1_1").Code, "setup");
            var moves = WinningMoves(entered, data);
            var request = new ServerRequest { ProtocolVersion = ServerProtocol.Version, SessionId = "sess", RequestId = "win" };
            var seed = 0;
            StageRewardPayload paid = null;
            CommandRun Complete(ServerState from) => CommandRunner.Run(from, request, x =>
            {
                var r = ServerHandlers.CompleteStage(x, data, Ctx(++seed), entered.PendingTicket, moves);
                paid = (StageRewardPayload)r.Payload;
                return r;
            }, o => UnityEngine.JsonUtility.ToJson(o));

            var first = Complete(entered);
            Assert.AreEqual((int)CommandCode.Ok, first.Response.Code);
            Assert.AreEqual(1, paid.Lucky.Items.Count);
            Assert.AreEqual(paid.Lucky.Items[0].Count, InventoryRules.Count(first.ToWrite, Farm));
            var again = Complete(first.ToWrite);
            Assert.AreEqual(first.Response.ResultJson, again.Response.ResultJson);
            Assert.IsNull(again.ToWrite);
            Assert.AreEqual(1, seed, "the second call never rolls");
        }

        [Test]
        public void Lucky_InventoryFull_GoesToMail()
        {
            var data = Data(Reward(Farm, 100, 5, 5));
            var s = State();
            s.Items.Add(new ItemCount(Farm, 48));
            var p = Win(s, data);
            CollectionAssert.AreEqual(new[] { new ItemCount(Farm, 5) }, p.Lucky.Items);
            CollectionAssert.AreEqual(new[] { new ItemCount(Farm, 3) }, p.Mailed);
            Assert.AreEqual((50L, 1), (InventoryRules.Count(s, Farm), s.RewardMails.Count));
        }

        [Test]
        public void HardFirst_NeedsStage210_NotStage310()
        {
            Assert.AreEqual(CommandCode.Locked, Enter(State("st_1_1", "st_3_10"), Data(), "st_h_1").Code);
            Assert.AreEqual(CommandCode.Ok, Enter(State("st_1_1", "st_2_10"), Data(), "st_h_1").Code);
        }

        [Test]
        public void Stage31_NeedsStage210()
        {
            Assert.AreEqual(CommandCode.Locked, Enter(State("st_1_1"), Data(), "st_3_1").Code);
            Assert.AreEqual(CommandCode.Ok, Enter(State("st_1_1", "st_2_10"), Data(), "st_3_1").Code);
        }
    }
}
