using System.Collections.Generic;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Lật hình (spec redesign 9): 6 cặp hình món trên lưới 4×3, ghép đủ trong giới hạn lượt và giờ; thẻ chỉ là id hình món, không chữ.
    public class MemoryGameTests
    {
        private static MemoryGame Game(int seed = 1, int turns = 14, float time = 40f) => new(seed, 6, turns, time, 0.7f);

        private static (int A, int B) PairOf(MemoryGame game, int id)
        {
            var found = new List<int>();
            for (var i = 0; i < game.CardCount; i++) if (game.CardId(i) == id) found.Add(i);
            return (found[0], found[1]);
        }

        private static (int A, int B) Mismatch(MemoryGame game)
        {
            for (var i = 1; i < game.CardCount; i++)
                if (game.CardId(i) != game.CardId(0) && !game.IsMatched(i)) return (0, i);
            throw new System.InvalidOperationException("no mismatch");
        }

        private static void Solve(MemoryGame game)
        {
            for (var id = 0; id < 6; id++)
            {
                var (a, b) = PairOf(game, id);
                game.Tap(a);
                game.Tap(b);
            }
        }

        [Test]
        public void Layout_HasTwelveCards_EachOfSixIdsTwice()
        {
            var game = Game();
            Assert.AreEqual(12, game.CardCount);
            for (var id = 0; id < 6; id++)
            {
                var count = 0;
                for (var i = 0; i < 12; i++) if (game.CardId(i) == id) count++;
                Assert.AreEqual(2, count, $"id {id}");
            }
        }

        [Test]
        public void Layout_FollowsSeed()
        {
            var a = Game(7);
            var b = Game(7);
            for (var i = 0; i < 12; i++) Assert.AreEqual(a.CardId(i), b.CardId(i));
            var differs = false;
            for (var seed = 1; seed < 30 && !differs; seed++)
            {
                var c = Game(seed);
                for (var i = 0; i < 12; i++) differs |= c.CardId(i) != a.CardId(i);
            }
            Assert.IsTrue(differs, "other seeds shuffle differently");
        }

        [Test]
        public void MatchingPair_StaysUp_AndUsesOneTurn()
        {
            var game = Game();
            var (a, b) = PairOf(game, game.CardId(0));
            game.Tap(a);
            Assert.IsTrue(game.IsFaceUp(a));
            Assert.AreEqual(14, game.TurnsLeft, "first flip of a turn costs nothing yet");
            game.Tap(b);
            Assert.IsTrue(game.IsMatched(a) && game.IsMatched(b));
            Assert.AreEqual(13, game.TurnsLeft);
            Assert.AreEqual(MiniGameState.Running, game.State);
        }

        [Test]
        public void WrongPair_ShowsThenFlipsBack_AfterTheDelay()
        {
            var game = Game();
            var (a, b) = Mismatch(game);
            game.Tap(a);
            game.Tap(b);
            Assert.IsTrue(game.IsFaceUp(a) && game.IsFaceUp(b));
            Assert.AreEqual(13, game.TurnsLeft);
            game.Tick(0.69f);
            Assert.IsTrue(game.IsFaceUp(a), "still showing");
            game.Tick(0.02f);
            Assert.IsFalse(game.IsFaceUp(a) || game.IsFaceUp(b));
            Assert.IsFalse(game.IsMatched(a) || game.IsMatched(b));
        }

        [Test]
        public void TappingWhileAMismatchShows_FlipsItBackAndPlaysTheTap()
        {
            var game = Game();
            var (a, b) = Mismatch(game);
            game.Tap(a);
            game.Tap(b);
            var other = 0;
            for (var i = 0; i < 12; i++) if (i != a && i != b) { other = i; break; }
            game.Tap(other);
            Assert.IsFalse(game.IsFaceUp(a) || game.IsFaceUp(b));
            Assert.IsTrue(game.IsFaceUp(other));
        }

        [Test]
        public void TappingTheSameOrAMatchedCard_IsIgnored()
        {
            var game = Game();
            game.Tap(3);
            game.Tap(3);
            Assert.AreEqual(14, game.TurnsLeft);
            Assert.IsTrue(game.IsFaceUp(3));
            var matchedGame = Game();
            var (a, b) = PairOf(matchedGame, 0);
            matchedGame.Tap(a);
            matchedGame.Tap(b);
            matchedGame.Tap(a);
            Assert.AreEqual(13, matchedGame.TurnsLeft);
            Assert.AreEqual(MiniGameState.Running, matchedGame.State);
        }

        [Test]
        public void Win_WhenAllPairsMatched_WithinTurns()
        {
            var game = Game();
            Solve(game);
            Assert.AreEqual(MiniGameState.Win, game.State);
            Assert.AreEqual(8, game.TurnsLeft);
        }

        [Test]
        public void Win_OnTheLastAllowedTurn_BeatsTurnLimit()
        {
            var game = Game(turns: 6);
            Solve(game);
            Assert.AreEqual(MiniGameState.Win, game.State);
        }

        [Test]
        public void Lose_WhenTurnsRunOutBeforeAllMatched()
        {
            var game = Game(turns: 2);
            var (a, b) = Mismatch(game);
            game.Tap(a);
            game.Tap(b);
            game.Tick(1f);
            Assert.AreEqual(MiniGameState.Running, game.State);
            game.Tap(a);
            game.Tap(b);
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void Lose_WhenTimeRunsOut()
        {
            var game = Game(time: 40f);
            game.Tick(39.9f);
            Assert.AreEqual(MiniGameState.Running, game.State);
            game.Tick(0.2f);
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void AfterTheEnd_TapsAndTicksChangeNothing()
        {
            var game = Game();
            Solve(game);
            var turns = game.TurnsLeft;
            game.Tap(0);
            game.Tick(100f);
            Assert.AreEqual((MiniGameState.Win, turns), (game.State, game.TurnsLeft));
            var lost = Game(time: 1f);
            lost.Tick(2f);
            lost.Tap(0);
            Assert.IsFalse(lost.IsFaceUp(0));
        }

        [Test]
        public void Forfeit_IsALoss()
        {
            var game = Game();
            game.Forfeit();
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void ForLevel_AddsTwoTurnsPerAffinityLevel()
        {
            var config = IconicTestData.Config();
            for (var level = 0; level <= 4; level++)
            {
                var game = MemoryGame.ForLevel(config, level, 1);
                Assert.AreEqual(14 + 2 * level, game.TurnsLeft, $"level {level}");
                Assert.AreEqual(40f, game.TimeLeft, $"level {level}");
            }
        }

        [Test]
        public void Session_PausedStopsTheClock_AndQuitLoses()
        {
            var game = Game();
            var session = new MiniGameSession(game);
            session.Tick(10f);
            Assert.AreEqual(30f, game.TimeLeft, 1e-3f);
            session.Paused = true;
            session.Tick(100f);
            Assert.AreEqual(30f, game.TimeLeft, 1e-3f);
            Assert.IsNull(session.Result);
            session.Paused = false;
            session.Quit();
            Assert.AreEqual(MiniGameState.Lose, game.State);
            Assert.IsFalse(session.Result.Value.Win);
        }

        [Test]
        public void Session_ReportsWinAsResult()
        {
            var game = Game();
            var session = new MiniGameSession(game);
            Solve(game);
            Assert.IsTrue(session.Result.Value.Win);
        }
    }
}
