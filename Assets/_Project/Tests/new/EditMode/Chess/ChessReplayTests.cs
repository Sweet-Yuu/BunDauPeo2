using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Chơi lại trận như server (spec Trận cờ 5.4) và so kết quả Unity với dotnet.
    public class ChessReplayTests
    {
        private GameData _data;

        [SetUp]
        public void SetUp() => _data = ChessTestData.Data();

        [Test]
        public void Run_RecordedWin_ReturnsWon_SameChecksum()
        {
            var game = RecordWin();
            var result = Run(game, game.PlayerMoves);
            Assert.AreEqual((ChessReplayStatus.Won, game.Final.TurnsUsed, game.Final.Checksum()), (result.Status, result.TurnsUsed, result.Checksum));
            Assert.AreNotEqual(result.Checksum, ChessReplay.Run(_data, game.Stage, game.Team, game.Seed + 1, game.PlayerMoves).Checksum, "seed khác thì trận khác");
        }

        [Test]
        public void Run_IllegalMove_Rejected()
        {
            var game = RecordWin();
            var moves = game.PlayerMoves.ToList();
            var bad = moves[1];
            bad.To = -1;
            moves[1] = bad;
            Assert.AreEqual(ChessReplayStatus.IllegalMove, Run(game, moves).Status);
            moves[1] = new ChessMove { PieceId = game.Final.Pieces.Last().Id + 50 };
            Assert.AreEqual(ChessReplayStatus.IllegalMove, Run(game, moves).Status);
        }

        [Test]
        public void Run_MovesAfterEnd_Rejected()
        {
            var game = RecordWin();
            Assert.AreEqual(ChessReplayStatus.IllegalMove, Run(game, game.PlayerMoves.Append(game.PlayerMoves[0]).ToList()).Status);
        }

        [Test]
        public void Run_MissingMoves_Unfinished()
        {
            var game = RecordWin();
            Assert.AreEqual(ChessReplayStatus.Unfinished, Run(game, game.PlayerMoves.Take(game.PlayerMoves.Count - 1).ToList()).Status);
            Assert.AreEqual(ChessReplayStatus.Unfinished, Run(game, new List<ChessMove>()).Status);
            Assert.AreEqual(ChessReplayStatus.Unfinished, Run(game, null).Status, "gói tin thiếu danh sách nước");
        }

        [Test]
        public void Run_Over100Moves_TooManyMoves()
        {
            var game = RecordWin();
            Assert.AreEqual(ChessReplayStatus.TooManyMoves, Run(game, Enumerable.Repeat(game.PlayerMoves[0], 101).ToList()).Status);
            Assert.AreEqual(ChessReplayStatus.IllegalMove, Run(game, Enumerable.Repeat(game.PlayerMoves[0], 100).ToList()).Status, "đúng trần thì vẫn xét từng nước");
        }

        [Test]
        public void Run_PlayerKingDies_ReturnsLost()
        {
            for (uint seed = 1; seed < 100; seed++)
            {
                var game = ChessTestData.Play(_data, seed, (int)ChessAiLevel.Easy, (int)ChessAiLevel.Normal);
                if (game.Final.Result != (int)ChessResult.Lost) continue;
                Assert.AreEqual(ChessReplayStatus.Lost, Run(game, game.PlayerMoves).Status);
                return;
            }
            Assert.Fail("không có trận thua nào trong 100 seed");
        }

        [Test]
        public void DataMark_ChangesWithSkillNumber_NotWithGachaPrice()
        {
            var mark = ChessReplay.DataMark(_data);
            Assert.AreEqual(mark, ChessReplay.DataMark(ChessTestData.Data()));

            _data.Banners.Add(new BannerData { Id = "b", SingleCostGem = 160 });
            _data.Characters[0].Rarity = 2;
            _data.Stages.Add(new StageData { Id = "s", StaminaCost = 5 });
            var withStage = ChessReplay.DataMark(_data);
            _data.Stages[0].StaminaCost = 6;
            _data.Stages[0].Repeat.Coin = 100;
            _data.Stages[0].RecommendedLevel = 9;
            Assert.AreEqual(withStage, ChessReplay.DataMark(_data), "giá, thưởng, thể lực không đổi trận");
        }

        // Đổi luật hoặc AI không đổi số liệu nào, nên dấu phải có phiên bản luật (ChessReplay.RulesVersion).
        [Test]
        public void DataMark_ChangesWithRulesVersion()
        {
            Assert.AreEqual(ChessReplay.DataMark(_data), ChessReplay.DataMark(_data, rulesVersion: ChessReplay.RulesVersion));
            Assert.AreNotEqual(ChessReplay.DataMark(_data), ChessReplay.DataMark(_data, rulesVersion: ChessReplay.RulesVersion + 1));
        }

        // Quên một trường trong DataMark thì máy và server khác số liệu mà không ai biết: thử đổi từng trường một.
        [Test]
        public void DataMark_ChangesWithEveryBattleField()
        {
            _data.Stages.Add(new StageData { Id = "s", Enemies = { ChessTestData.Enemy(ChessClass.King, 0, 5) } });
            var before = ChessReplay.DataMark(_data);
            var notBattle = new[] { "Rarity", "BaseStars", "StoryOnly", "StaminaCost", "RecommendedLevel", "FirstClear", "Repeat", "UnlockStageId" };
            var tried = 0;
            void Check(string path)
            {
                Assert.AreNotEqual(before, ChessReplay.DataMark(_data), path);
                tried++;
            }
            EachLeaf(_data.Chess, "Chess", notBattle, () => { }, Check);
            foreach (var c in _data.Characters) EachLeaf(c, c.Id, notBattle, () => { }, Check);
            EachLeaf(_data.Stages[0], "Stage", notBattle.Append("Kind").Append("OffChapter").ToArray(), () => { }, Check);
            Assert.Greater(tried, 300);
            Assert.AreEqual(before, ChessReplay.DataMark(_data), "đã trả mọi giá trị về cũ");
        }

        // Thêm hay sửa ải của mèo khách không được làm máy cũ hết vào được các màn đang có (🧭 2026-12-26).
        [Test]
        public void DataMark_OffChapterStage_CountsOnlyForItself()
        {
            _data.Stages.Add(new StageData { Id = "s", Enemies = { ChessTestData.Enemy(ChessClass.King, 0, 5) } });
            var before = ChessReplay.DataMark(_data);
            var order = new StageData { Id = "order", OffChapter = true, Enemies = { ChessTestData.Enemy(ChessClass.King, 0, 5) } };
            _data.Stages.Add(order);
            Assert.AreEqual(before, ChessReplay.DataMark(_data));
            Assert.AreEqual(before, ChessReplay.DataMark(_data, _data.Stages[0]), "a chapter stage uses the common mark");

            var own = ChessReplay.DataMark(_data, order);
            Assert.AreNotEqual(before, own);
            EachLeaf(order, "Order", new[] { "Kind", "OffChapter", "StaminaCost", "RecommendedLevel", "FirstClear", "Repeat", "UnlockStageId" }, () => { }, path =>
            {
                Assert.AreEqual(before, ChessReplay.DataMark(_data), path);
                Assert.AreNotEqual(own, ChessReplay.DataMark(_data, order), path);
            });
        }

        // Đổi từng giá trị trong cây dữ liệu rồi trả lại. commit ghi struct đã đổi về danh sách chứa nó.
        private static void EachLeaf(object node, string path, string[] skip, System.Action commit, System.Action<string> check)
        {
            foreach (var field in node.GetType().GetFields())
            {
                if (skip.Contains(field.Name)) continue;
                var value = field.GetValue(node);
                var name = $"{path}.{field.Name}";
                if (value is System.Collections.IList list)
                    for (var i = 0; i < list.Count; i++)
                    {
                        var index = i;
                        var item = list[i];
                        if (Changed(item) != null) Try(x => list[index] = x, item, $"{name}[{i}]", commit, check);
                        else EachLeaf(item, $"{name}[{i}]", skip, () => list[index] = item, check);
                    }
                else if (Changed(value) != null) Try(x => field.SetValue(node, x), value, name, commit, check);
                else EachLeaf(value, name, skip, commit, check);
            }
        }

        private static void Try(System.Action<object> set, object value, string name, System.Action commit, System.Action<string> check)
        {
            set(Changed(value));
            commit();
            check(name);
            set(value);
            commit();
        }

        private static object Changed(object value) =>
            value is int i ? i + 1 : value is uint u ? u + 1 : value is bool b ? !b : value is string s ? s + "x" : (object)null;

        // Nhiều trận ngẫu nhiên: mọi nước hợp lệ (Apply ném lỗi nếu không), luôn xong trong 50 lượt, chơi lại ra đúng trạng thái cuối.
        [Test]
        public void RandomGames_AlwaysEndWithin50Turns_ReplayMatches()
        {
            var results = new HashSet<ChessReplayStatus>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var game = ChessTestData.Play(_data, seed, (int)(seed % 2), (int)(seed / 2 % 2));
                Assert.AreNotEqual((int)ChessResult.None, game.Final.Result, $"seed {seed}");
                Assert.LessOrEqual(game.Final.TurnsUsed, 50, $"seed {seed}");
                Assert.LessOrEqual(game.PlayerMoves.Count, 100, $"seed {seed}");
                AssertSane(game.Final, seed);
                var replay = Run(game, game.PlayerMoves);
                Assert.AreEqual((game.Final.Checksum(), game.Final.TurnsUsed), (replay.Checksum, replay.TurnsUsed), $"seed {seed}");
                Assert.AreEqual(game.Final.Result == (int)ChessResult.Won ? ChessReplayStatus.Won : ChessReplayStatus.Lost, replay.Status, $"seed {seed}");
                results.Add(replay.Status);
            }
            Assert.AreEqual(2, results.Count, "mẫu phải có cả thắng lẫn thua");
        }

        // Nước chọn bừa đi tới những thế AI không bao giờ tự đi vào.
        [Test]
        public void RandomMoves_StateStaysSane()
        {
            uint random = 77;
            var events = new List<ChessEvent>();
            for (uint seed = 1; seed <= 60; seed++)
            {
                var s = ChessTestData.Start(_data, seed);
                for (var i = 0; s.Result == (int)ChessResult.None; i++)
                {
                    Assert.Less(i, 201, $"seed {seed}");
                    var legal = ChessRules.LegalMoves(_data, s);
                    Assert.IsNotEmpty(legal, $"seed {seed}, nước {i}: chưa xong mà không có nước đi");
                    ChessRules.Apply(_data, s, legal[ChessRandom.Next(ref random, legal.Count)], events);
                    AssertSane(s, seed);
                }
                Assert.LessOrEqual(s.TurnsUsed, 50);
            }
            foreach (ChessEventKind kind in System.Enum.GetValues(typeof(ChessEventKind)))
                if (kind != ChessEventKind.TurnPassed) Assert.IsTrue(events.Any(e => e.Kind == (int)kind), $"chưa gặp {kind}");
        }

        // Cùng hằng số với ChessParityTests của server: lệch một nước là người chơi mất thưởng oan.
        [Test]
        public void ChessParity_200Games_ChecksumMatches() =>
            Assert.AreEqual(ChessTestData.ParityExpected, ChessTestData.ParityChecksum(), ChessTestData.ParityHelp);

        // Thêm trường vào ChessState/ChessPiece mà quên CopyFrom thì AI tính trên trạng thái sai: test này đỏ.
        [Test]
        public void Clone_CopiesEveryField_Independent()
        {
            var s = new ChessState { Side = 1, TurnsUsed = 2, ExtraMovePieceId = 3, Castled = new[] { true, false }, Random = 4, NoCrit = true, Result = 1 };
            s.Pieces.Add(new ChessPiece
            {
                Id = 1, Class = 2, Side = 1, Cell = 4, Hp = 5, MaxHp = 6, Attack = 7, Crit = 8, CharacterId = "x", Promoted = true,
                Cooldowns = new[] { 1, 2, 3, 4 }, Statuses = { new ChessStatus { Kind = 1, Value = 2, TurnsLeft = 3, Fresh = true, FromFoe = true } },
            });
            var copy = s.Clone();
            AssertFields(s, copy);
            AssertFields(s.Pieces[0], copy.Pieces[0]);
            var before = s.Checksum();
            Assert.AreEqual(before, copy.Checksum());

            copy.Castled[1] = true;
            copy.Pieces[0].Cooldowns[0] = 9;
            copy.Pieces[0].Statuses.Clear();
            copy.Pieces.Clear();
            Assert.AreEqual(before, s.Checksum(), "sửa bản sao không đụng bản gốc");
            EachLeaf(s, "state", new string[0], () => { }, path => Assert.AreNotEqual(before, s.Checksum(), path));
            Assert.AreEqual(before, s.Checksum(), "đã trả mọi giá trị về cũ");
        }

        private static void AssertFields(object source, object copy)
        {
            foreach (var field in source.GetType().GetFields())
            {
                var value = field.GetValue(source);
                Assert.AreNotEqual(field.FieldType.IsValueType ? System.Activator.CreateInstance(field.FieldType) : null, value, $"{field.Name}: cho giá trị khác mặc định trong test này");
                if (field.Name != nameof(ChessState.Pieces)) Assert.AreEqual(value, field.GetValue(copy), field.Name);
            }
        }

        private static void AssertSane(ChessState s, uint seed)
        {
            Assert.AreEqual(s.Pieces.Count, s.Pieces.Select(p => p.Cell).Distinct().Count(), $"seed {seed}: hai quân một ô");
            foreach (var p in s.Pieces)
            {
                Assert.That(p.Cell, Is.InRange(0, 35), $"seed {seed}");
                Assert.That(p.Hp, Is.InRange(1, p.MaxHp), $"seed {seed}");
                Assert.IsTrue(p.Cooldowns.All(c => c >= 0), $"seed {seed}");
                Assert.IsTrue(p.Statuses.All(x => x.TurnsLeft > 0 && (!x.Fresh || s.ExtraMovePieceId != 0)), $"seed {seed}");
                Assert.LessOrEqual(p.Statuses.Count(x => x.Kind == (int)ChessEffectKind.Stun), 1, $"seed {seed}: choáng không cộng dồn");
            }
        }

        private ChessTestData.Game RecordWin()
        {
            for (uint seed = 1; seed < 100; seed++)
            {
                var game = ChessTestData.Play(_data, seed, (int)ChessAiLevel.Normal, (int)ChessAiLevel.Easy);
                if (game.Final.Result == (int)ChessResult.Won) return game;
            }
            throw new AssertionException("không có trận thắng nào trong 100 seed");
        }

        private ChessReplayResult Run(ChessTestData.Game game, List<ChessMove> moves) => ChessReplay.Run(_data, game.Stage, game.Team, game.Seed, moves);
    }
}
