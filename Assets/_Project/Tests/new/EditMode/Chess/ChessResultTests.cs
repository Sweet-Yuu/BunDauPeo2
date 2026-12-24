using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Màn Thắng và màn Thua của trận cờ (spec Trận cờ 6, khung G và H): thống kê, MVP, gợi ý tăng sức mạnh, chữ thưởng và lý do thua.
    public class ChessResultTests
    {
        private const int Cat1 = 1, Cat2 = 2, Foe = 10;

        private static ChessState Start(int foeHp = 100)
        {
            var state = new ChessState();
            state.Pieces.Add(new ChessPiece { Id = Cat1, Side = (int)ChessSide.Player, Hp = 50, MaxHp = 50, CharacterId = "a" });
            state.Pieces.Add(new ChessPiece { Id = Cat2, Side = (int)ChessSide.Player, Hp = 50, MaxHp = 50, CharacterId = "b" });
            state.Pieces.Add(new ChessPiece { Id = Foe, Side = (int)ChessSide.Enemy, Hp = foeHp, MaxHp = foeHp, CharacterId = "x" });
            return state;
        }

        private static ChessEvent Struck(int attacker, int target, int value) =>
            new() { Kind = (int)ChessEventKind.Struck, PieceId = attacker, OtherId = target, Value = value };

        private static ChessEvent Healed(int healed, int healer, int value) =>
            new() { Kind = (int)ChessEventKind.Healed, PieceId = healed, OtherId = healer, Value = value };

        private static ChessEvent Died(int dead, int killer) =>
            new() { Kind = (int)ChessEventKind.Died, PieceId = dead, OtherId = killer };

        private static BattleStatRow Row(BattleStats stats, string id) => stats.Rows.Single(r => r.CharacterId == id);

        [Test]
        public void Stats_DealtCapsAtRemainingHp()
        {
            var stats = new BattleStats(Start(foeHp: 30));
            stats.Add(Struck(Cat1, Foe, 20));
            stats.Add(Struck(Cat1, Foe, 50));
            Assert.AreEqual(30, Row(stats, "a").Dealt, "đòn thứ hai chỉ tính 10 máu còn lại");
        }

        [Test]
        public void Stats_CounterDamageCounts()
        {
            var stats = new BattleStats(Start());
            stats.Add(Struck(Cat1, Foe, 12));
            stats.Add(Struck(Foe, Cat1, 7));
            Assert.AreEqual(12, Row(stats, "a").Dealt);
            Assert.AreEqual(7, Row(stats, "a").Taken, "đòn trả của địch là sát thương nhận");
            Assert.AreEqual(0, Row(stats, "b").Taken);
            Assert.IsFalse(stats.Rows.Any(r => r.CharacterId == "x"), "chỉ liệt kê mèo của người chơi");
        }

        [Test]
        public void Mvp_DealtPlusHealed_TieByKills()
        {
            var stats = new BattleStats(Start());
            stats.Add(Struck(Cat1, Foe, 10));
            Assert.AreEqual("a", stats.Mvp.CharacterId);

            stats.Add(Struck(Cat2, Foe, 5));
            stats.Add(Healed(Cat1, Cat2, 5));
            Assert.AreEqual(10, Row(stats, "b").Score);
            Assert.AreEqual("a", stats.Mvp.CharacterId, "bằng điểm, bằng quân hạ: mèo xếp trước");

            stats.Add(Died(Foe, Cat2));
            Assert.AreEqual("b", stats.Mvp.CharacterId, "bằng điểm thì nhiều quân hạ hơn thắng");
        }

        [Test]
        public void Stats_DeadPieceStillListed()
        {
            var stats = new BattleStats(Start());
            stats.Add(Struck(Foe, Cat2, 50));
            stats.Add(Died(Cat2, Foe));
            Assert.AreEqual(2, stats.Rows.Count);
            Assert.AreEqual(50, Row(stats, "b").Taken);
        }

        [Test]
        public void Tips_OnlyAffordable()
        {
            var team = new[] { new TipMember("a", 2, canLevelUp: true, canStarUp: false), new TipMember("b", 3, canLevelUp: false, canStarUp: false) };
            var tips = PowerTips.Build(team, null, canPull: false);
            Assert.AreEqual(1, tips.Count);
            Assert.AreEqual(PowerTipKind.LevelUp, tips[0].Kind);
            Assert.AreEqual("a", tips[0].CharacterId);
        }

        [Test]
        public void Tips_LowestLevelFirst_Max4()
        {
            var levels = new[] { 5, 3, 9, 1, 7 };
            var team = levels.Select((level, i) => new TipMember($"c{i}", level, canLevelUp: true, canStarUp: true)).ToList();
            var tips = PowerTips.Build(team, "spare", canPull: true);
            Assert.AreEqual(PowerTips.Max, tips.Count);
            CollectionAssert.AreEqual(new[] { "c3", "c1", "c0", "c4" }, tips.Select(t => t.CharacterId));
            Assert.IsTrue(tips.All(t => t.Kind == PowerTipKind.LevelUp), "lên cấp đứng trước nâng sao, thêm mèo, gacha");
        }

        [Test]
        public void Tips_NothingAffordable_ShowsNoList()
        {
            var team = new[] { new TipMember("a", 2, false, false) };
            Assert.AreEqual(0, PowerTips.Build(team, null, canPull: false).Count);
            Assert.AreEqual(0, PowerTips.Build(new List<TipMember>(), "", canPull: false).Count);
        }

        [Test]
        public void Win_RewardWaitsForServer_ThenShows()
        {
            var waiting = ChessResultText.Reward(null);
            Assert.IsTrue(waiting.Waiting);
            Assert.AreEqual("", waiting.Fixed);
            Assert.AreEqual("", waiting.Once);
            Assert.AreEqual(UiTextOf("chess.reward_wait"), waiting.Status);

            var fixedReward = new RewardData { Gem = 50, Coin = 300 };
            var result = new StageCompleteResult(StageCompleteStatus.Success, firstClear: true, staminaSpent: 8, fixedReward: fixedReward, onceReward: new RewardData { Gem = 120 });
            var shown = ChessResultText.Reward(result);
            Assert.IsFalse(shown.Waiting);
            StringAssert.Contains("300", shown.Fixed);
            StringAssert.Contains("120", shown.Once);
            StringAssert.Contains("8", shown.Status, "dòng EXP người chơi");
        }

        [Test]
        public void Win_ServerRejected_ShowsMessageNoReward()
        {
            var shown = ChessResultText.Reward(new StageCompleteResult(StageCompleteStatus.Rejected));
            Assert.IsFalse(shown.Waiting);
            Assert.AreEqual("", shown.Fixed);
            Assert.AreEqual("", shown.Once);
            Assert.AreEqual(CombatViewText.NoRewardLine(StageCompleteStatus.Rejected), shown.Status);
            Assert.AreNotEqual("", shown.Status);
        }

        [Test]
        public void Win_OverflowToMail_LineShown()
        {
            var mailed = new[] { new ItemCount("item_x", 3) };
            var result = new StageCompleteResult(StageCompleteStatus.Success, fixedReward: new RewardData { Coin = 10 }, mailed: mailed);
            var shown = ChessResultText.Reward(result);
            var line = CombatViewText.OverflowLine(mailed);
            Assert.AreNotEqual("", line);
            StringAssert.Contains(line, shown.Status);
        }

        [Test]
        public void Lose_ReasonKingOrTurns()
        {
            Assert.AreEqual(UiTextOf("chess.lose_turns", 50), ChessResultText.LoseReason(kingAlive: true, 50, 50));
            Assert.AreEqual(UiTextOf("chess.lose_king", 31, 50), ChessResultText.LoseReason(kingAlive: false, 31, 50));
            Assert.AreNotEqual(ChessResultText.LoseReason(true, 31, 50), ChessResultText.LoseReason(false, 31, 50));
        }

        private static string UiTextOf(string key, params object[] args) => UiText.Format(key, args);
    }
}
