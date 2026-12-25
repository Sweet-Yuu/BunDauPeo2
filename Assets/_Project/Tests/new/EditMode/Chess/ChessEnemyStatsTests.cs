using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Quân địch có Máu, Tấn công, Chí mạng riêng gõ ở màn (spec Trận cờ 3.1, user chốt 2026-12-25).
    public class ChessEnemyStatsTests
    {
        private GameData _data;

        [SetUp]
        public void SetUp() => _data = ChessTestData.Data();

        private static ChessPiece EnemyOf(ChessState s, ChessClass c) => s.Pieces.Single(p => p.Side == (int)ChessSide.Enemy && p.Class == (int)c);

        [TestCase(1)]
        [TestCase(9)]
        [TestCase(50)]
        public void Create_EnemyNumbersAreExactlyAsTyped_WhateverLevel(int level)
        {
            var stage = new StageData
            {
                Id = "s",
                Enemies = { ChessTestData.EnemyWith(ChessClass.King, 3, 5, level, 777, 33, 7), ChessTestData.EnemyWith(ChessClass.Pawn, 2, 4, level, 1, 0, 100) },
            };
            var s = ChessRules.Create(_data, stage, ChessTestData.Team(), 1);

            var king = EnemyOf(s, ChessClass.King);
            Assert.AreEqual((777, 777, 33, 7), (king.Hp, king.MaxHp, king.Attack, king.Crit));
            var pawn = EnemyOf(s, ChessClass.Pawn);
            Assert.AreEqual((1, 1, 0, 100), (pawn.Hp, pawn.MaxHp, pawn.Attack, pawn.Crit));
        }

        [Test]
        public void Create_PlayerPieces_KeepClassFormula()
        {
            // Vua 300 máu, 15 tấn công; cấp 5 + 2 sao = 100 + 2×4 + 10×2 = 128%. Tốt 70 máu, 18 tấn công, cấp 3 + 1 sao = 114%.
            var team = new[] { ChessTestData.Place(ChessClass.King, 0, 0, 5, 2), ChessTestData.Place(ChessClass.Pawn, 1, 1, 3, 1) };
            var stage = new StageData { Id = "s", Enemies = { ChessTestData.EnemyWith(ChessClass.King, 3, 5, 9, 50, 5, 0) } };
            var s = ChessRules.Create(_data, stage, team, 1);

            var king = s.Pieces.Single(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.King);
            Assert.AreEqual((384, 19, 0), (king.MaxHp, king.Attack, king.Crit));
            var pawn = s.Pieces.Single(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.Pawn);
            Assert.AreEqual((80, 21, 10), (pawn.MaxHp, pawn.Attack, pawn.Crit));
        }

        [Test]
        public void Create_EnemyWithoutHp_Throws()
        {
            var stage = new StageData { Id = "s", Enemies = { ChessTestData.EnemyWith(ChessClass.King, 3, 5, 1, 0, 15, 0) } };
            Assert.Throws<System.ArgumentException>(() => ChessRules.Create(_data, stage, ChessTestData.Team(), 1));
        }

        [Test]
        public void DataMark_ChangesWithEnemyHpAttackAndCrit()
        {
            var enemy = ChessTestData.EnemyWith(ChessClass.King, 3, 5, 1, 100, 10, 5);
            _data.Stages.Add(new StageData { Id = "s", Enemies = { enemy } });
            var before = ChessReplay.DataMark(_data);
            enemy.Hp++;
            Assert.AreNotEqual(before, ChessReplay.DataMark(_data), "Hp");
            enemy.Hp--;
            enemy.Attack++;
            Assert.AreNotEqual(before, ChessReplay.DataMark(_data), "Attack");
            enemy.Attack--;
            enemy.CritPercent++;
            Assert.AreNotEqual(before, ChessReplay.DataMark(_data), "CritPercent");
            enemy.CritPercent--;
            Assert.AreEqual(before, ChessReplay.DataMark(_data));
        }

        [Test]
        public void Replay_TypedEnemyNumbers_ServerReplaysSameChecksum()
        {
            var stage = new StageData { Id = "s", Enemies = { ChessTestData.EnemyWith(ChessClass.King, 3, 5, 1, 90, 12, 0), ChessTestData.EnemyWith(ChessClass.Pawn, 2, 4, 1, 35, 10, 5) } };
            var game = ChessTestData.PlayOut(_data, stage, ChessTestData.Team(), 3);
            var result = ChessReplay.Run(_data, stage, game.Team, game.Seed, game.PlayerMoves);
            Assert.AreEqual((game.Final.Result == (int)ChessResult.Won ? ChessReplayStatus.Won : ChessReplayStatus.Lost, game.Final.Checksum()), (result.Status, result.Checksum));
        }

        [Test]
        public void Create_LowEnemyHp_MakesShorterBattle()
        {
            int Turns(int hp) => ChessTestData.PlayOut(_data,
                new StageData { Id = "s", Enemies = { ChessTestData.EnemyWith(ChessClass.King, 3, 5, 1, hp, 15, 0) } }, ChessTestData.Team(), 1).Final.TurnsUsed;
            Assert.Less(Turns(30), Turns(3000));
        }

        [Test]
        public void RulesVersion_IsTwo() => Assert.AreEqual(2, ChessReplay.RulesVersion, "Số của địch gõ ở màn là luật mới: máy cũ phải cập nhật");
    }
}
