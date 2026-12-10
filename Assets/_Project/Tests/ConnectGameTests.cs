using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Nối cặp (spec redesign 9): lưới 8×6 hình món; hai ô cùng hình nối được bằng đường ≤3 đoạn thẳng đi qua ô trống (kể cả vòng ngoài rìa).
    public class ConnectGameTests
    {
        private const int None = -1;

        // 4 cột × 3 hàng: mọi cặp đều bị chặn (cặp góc chéo cần 4 đoạn; ô giữa bị vây kín).
        private static readonly int[] Deadlock = { 0, 4, 2, 1, 4, 2, 3, 5, 1, 3, 5, 0 };

        private static ConnectGame Board(int[] cells, int cols, int rows, float time = 60f, int shuffles = 2, int seed = 1) =>
            new(cells, cols, rows, time, shuffles, seed);

        [Test]
        public void Random_Board_Is_8x6_And_Every_Id_Appears_In_Pairs()
        {
            var game = ConnectGame.Create(7, 6, 60f, 2);
            Assert.AreEqual(48, game.CellCount);
            var counts = new int[6];
            for (var i = 0; i < game.CellCount; i++) counts[game.CellId(i)]++;
            foreach (var c in counts) Assert.AreEqual(0, c % 2);
            Assert.IsTrue(game.HasMove());
        }

        [Test]
        public void Adjacent_Pair_Connects_And_Both_Are_Removed()
        {
            var game = Board(new[] { 0, 0, 1, 1 }, 2, 2);
            game.Tap(0);
            game.Tap(1);
            Assert.AreEqual(None, game.CellId(0));
            Assert.AreEqual(None, game.CellId(1));
            Assert.AreEqual(1, game.PairsLeft);
        }

        [Test]
        public void Different_Ids_Do_Not_Connect_Second_Tap_Becomes_Selection()
        {
            var game = Board(new[] { 0, 1, 0, 1 }, 2, 2);
            game.Tap(0);
            game.Tap(1);
            Assert.AreEqual(0, game.CellId(0));
            Assert.AreEqual(1, game.CellId(1));
            Assert.IsFalse(game.IsSelected(0));
            Assert.IsTrue(game.IsSelected(1));
        }

        [Test]
        public void Tap_Same_Cell_Twice_Deselects()
        {
            var game = Board(new[] { 0, 1, 0, 1 }, 2, 2);
            game.Tap(0);
            game.Tap(0);
            Assert.IsFalse(game.IsSelected(0));
        }

        [Test]
        public void Same_Edge_Pair_Connects_Around_The_Outside_With_Three_Segments()
        {
            // Cột trái 0 và 0 cách nhau một ô: đi ra rìa, xuống, vào lại = 3 đoạn.
            var game = Board(new[] { 0, 1, 2, 3, 3, 4, 0, 4 }, 2, 4);
            Assert.IsTrue(game.CanConnect(0, 6));
        }

        [Test]
        public void Opposite_Corners_Need_Four_Segments_So_They_Do_Not_Connect()
        {
            Assert.IsFalse(Board(Deadlock, 4, 3).CanConnect(0, 11));
        }

        [Test]
        public void Blocked_Interior_Cell_Does_Not_Connect()
        {
            Assert.IsFalse(Board(Deadlock, 4, 3).CanConnect(5, 2));
        }

        [Test]
        public void Removing_Cells_Opens_A_Path()
        {
            // Hai ô 0 ở hai đầu hàng giữa bị ô 1 chắn; xoá cặp 1 thì hàng thông.
            var game = Board(new[] { 1, 1, 0, 0, 0, 0, 1, 1 }, 4, 2);
            Assert.IsTrue(game.CanConnect(0, 1));
            Assert.IsFalse(game.CanConnect(2, 5));
            game.Tap(0);
            game.Tap(1);
            Assert.IsTrue(game.CanConnect(2, 5));
        }

        [Test]
        public void Clearing_All_Pairs_Wins()
        {
            var game = Board(new[] { 0, 0, 1, 1 }, 2, 2);
            game.Tap(0);
            game.Tap(1);
            game.Tap(2);
            game.Tap(3);
            Assert.AreEqual(MiniGameState.Win, game.State);
        }

        [Test]
        public void Deadlock_With_No_Shuffles_Left_Loses()
        {
            var game = Board(Deadlock, 4, 3, shuffles: 0);
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void Deadlock_With_Shuffles_Left_Gets_A_Move_Or_Spends_Them_All()
        {
            var game = Board(Deadlock, 4, 3, shuffles: 2, seed: 3);
            Assert.AreEqual(game.State == MiniGameState.Running, game.HasMove());
            Assert.LessOrEqual(game.ShufflesLeft, 1);
            Assert.AreEqual(12, game.PairsLeft * 2);
        }

        [Test]
        public void Shuffle_Keeps_The_Same_Multiset_Of_Ids()
        {
            var game = Board(Deadlock, 4, 3, seed: 3);
            var counts = new int[6];
            for (var i = 0; i < 12; i++) if (game.CellId(i) >= 0) counts[game.CellId(i)]++;
            CollectionAssert.AreEqual(new[] { 2, 2, 2, 2, 2, 2 }, counts);
        }

        [Test]
        public void Time_Runs_Out_Loses_And_Forfeit_Loses()
        {
            var game = Board(new[] { 0, 0, 1, 1 }, 2, 2, time: 5f);
            game.Tick(2f);
            Assert.AreEqual(MiniGameState.Running, game.State);
            game.Tick(3.5f);
            Assert.AreEqual(MiniGameState.Lose, game.State);
            var quit = Board(new[] { 0, 0, 1, 1 }, 2, 2);
            quit.Forfeit();
            Assert.AreEqual(MiniGameState.Lose, quit.State);
        }

        [Test]
        public void Taps_After_The_End_Are_Ignored()
        {
            var game = Board(new[] { 0, 0, 1, 1 }, 2, 2);
            game.Forfeit();
            game.Tap(0);
            game.Tap(1);
            Assert.AreEqual(0, game.CellId(0));
        }

        [Test]
        public void ForLevel_Adds_Time_Per_Affinity_Level()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<IconicConfig>();
            try
            {
                var l0 = ConnectGame.ForLevel(config, 0, 1);
                var l3 = ConnectGame.ForLevel(config, 3, 1);
                Assert.AreEqual(60f, l0.TimeLeft, 0.001f);
                Assert.AreEqual(78f, l3.TimeLeft, 0.001f);
                Assert.AreEqual(2, l0.ShufflesLeft);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
    }
}
