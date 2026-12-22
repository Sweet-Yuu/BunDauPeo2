using System.Collections.Generic;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Wordle tiếng Anh (spec redesign 9): đoán từ 5 chữ trong 6 lượt; chấm xanh/vàng/xám; chỉ nhận từ trong bộ từ hợp lệ.
    // Bộ từ trong test là bộ nhỏ tự viết; bộ thật là TextAsset (xem WordListTests).
    public class WordleTests
    {
        private const LetterMark G = LetterMark.Correct;
        private const LetterMark Y = LetterMark.Present;
        private const LetterMark X = LetterMark.Absent;

        private static readonly string[] Valid = { "SAUCE", "SPICE", "SPOON", "CHILI", "LEMON", "TASTY", "SALTY", "ABBEY", "ALLOW", "OCEAN" };

        private static WordleGame Game(string answer = "SAUCE", int guesses = 6, float time = 90f) => new(answer, new HashSet<string>(Valid), guesses, time);

        [Test]
        public void Score_AllCorrect()
        {
            CollectionAssert.AreEqual(new[] { G, G, G, G, G }, WordleGame.Score("SAUCE", "SAUCE"));
        }

        [Test]
        public void Score_Mixed_Green_And_Gray()
        {
            // SAUCE vs SPICE: S xanh, P/I xám, C xanh, E xanh.
            CollectionAssert.AreEqual(new[] { G, X, X, G, G }, WordleGame.Score("SAUCE", "SPICE"));
        }

        [Test]
        public void Score_Yellow_When_Letter_Is_Elsewhere()
        {
            // OCEAN vs ALLOW: A và O đều có nhưng sai chỗ.
            CollectionAssert.AreEqual(new[] { Y, X, X, Y, X }, WordleGame.Score("OCEAN", "ALLOW"));
        }

        [Test]
        public void Score_Repeated_Guess_Letter_Is_Yellow_Only_As_Often_As_In_Answer()
        {
            // LEMON có một L: L đầu tiên của ALLOW vàng, L thứ hai xám; O đúng chỗ.
            CollectionAssert.AreEqual(new[] { X, Y, X, G, X }, WordleGame.Score("LEMON", "ALLOW"));
        }

        [Test]
        public void Score_Greens_Are_Counted_Before_Yellows()
        {
            // ABBEY có hai B, cả hai bị ô xanh dùng hết nên B ở ô 0, 3, 4 xám.
            CollectionAssert.AreEqual(new[] { X, G, G, X, X }, WordleGame.Score("ABBEY", "BBBBB"));
            CollectionAssert.AreEqual(new[] { X, G, X, X, X }, WordleGame.Score("ABBEY", "OBOOO"));
        }

        [Test]
        public void Rejects_Word_Not_In_List_And_Wrong_Length_Without_Using_A_Guess()
        {
            var game = Game();
            Assert.AreEqual(WordleSubmit.NotInList, game.Submit("ZZZZZ"));
            Assert.AreEqual(WordleSubmit.WrongLength, game.Submit("SAU"));
            Assert.AreEqual(0, game.GuessCount);
        }

        [Test]
        public void Accepts_Lowercase_Guess()
        {
            var game = Game();
            Assert.AreEqual(WordleSubmit.Accepted, game.Submit("spice"));
            Assert.AreEqual(1, game.GuessCount);
            Assert.AreEqual('S', game.Letter(0, 0));
            Assert.AreEqual(G, game.Mark(0, 0));
        }

        [Test]
        public void Correct_Guess_Wins()
        {
            var game = Game();
            game.Submit("SAUCE");
            Assert.AreEqual(MiniGameState.Win, game.State);
        }

        [Test]
        public void Six_Wrong_Guesses_Lose()
        {
            var game = Game();
            for (var i = 0; i < 5; i++) game.Submit("SPICE");
            Assert.AreEqual(MiniGameState.Running, game.State);
            Assert.AreEqual(1, game.GuessesLeft);
            game.Submit("SPOON");
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void Winning_On_The_Last_Guess_Wins()
        {
            var game = Game();
            for (var i = 0; i < 5; i++) game.Submit("SPICE");
            game.Submit("SAUCE");
            Assert.AreEqual(MiniGameState.Win, game.State);
        }

        [Test]
        public void Time_Out_Loses_And_Blocks_Input()
        {
            var game = Game(time: 10f);
            game.Tick(9f);
            Assert.AreEqual(MiniGameState.Running, game.State);
            game.Tick(1.5f);
            Assert.AreEqual(MiniGameState.Lose, game.State);
            Assert.AreEqual(WordleSubmit.Closed, game.Submit("SAUCE"));
            Assert.AreEqual(0, game.GuessCount);
        }

        [Test]
        public void Typing_Builds_The_Row_Backspace_Removes_Enter_Submits()
        {
            var game = Game();
            foreach (var c in "spic") game.Type(c);
            game.Type('1');
            Assert.AreEqual("SPIC", game.Typed);
            game.Backspace();
            Assert.AreEqual("SPI", game.Typed);
            game.Type('c');
            game.Type('e');
            game.Type('x');
            Assert.AreEqual("SPICE", game.Typed, "tối đa 5 chữ");
            Assert.AreEqual(WordleSubmit.Accepted, game.Enter());
            Assert.AreEqual("", game.Typed);
            Assert.AreEqual(1, game.GuessCount);
        }

        [Test]
        public void Enter_With_Short_Row_Does_Not_Submit()
        {
            var game = Game();
            game.Type('s');
            Assert.AreEqual(WordleSubmit.WrongLength, game.Enter());
            Assert.AreEqual("S", game.Typed);
        }

        [Test]
        public void Keyboard_Marks_Keep_The_Best_Result_Per_Letter()
        {
            var game = Game();
            game.Submit("SPICE");
            game.Submit("SPOON");
            Assert.AreEqual(G, game.KeyMark('S'));
            Assert.AreEqual(X, game.KeyMark('P'));
            Assert.AreEqual(null, game.KeyMark('Z'));
        }

        [Test]
        public void Tap_Is_Ignored_Forfeit_Loses()
        {
            var game = Game();
            game.Tap(3);
            Assert.AreEqual(MiniGameState.Running, game.State);
            game.Forfeit();
            Assert.AreEqual(MiniGameState.Lose, game.State);
        }

        [Test]
        public void Pick_Never_Repeats_The_Last_Answer()
        {
            var answers = new[] { "SAUCE", "SPICE", "CHILI" };
            var random = new System.Random(5);
            var last = "SAUCE";
            for (var i = 0; i < 200; i++)
            {
                var next = WordleWords.Pick(answers, last, random);
                Assert.AreNotEqual(last, next);
                last = next;
            }
        }

        [Test]
        public void Pick_With_A_Single_Answer_Returns_It()
        {
            Assert.AreEqual("SAUCE", WordleWords.Pick(new[] { "SAUCE" }, "SAUCE", new System.Random(1)));
        }

        [Test]
        public void Parse_Keeps_Only_Five_Letter_Words_Uppercased_And_Distinct()
        {
            var words = WordleWords.Parse("sauce\r\nSPICE\n  chili \nab\ntoolong\nsauce\n\nr0ast\n");
            CollectionAssert.AreEquivalent(new[] { "SAUCE", "SPICE", "CHILI" }, words);
        }

        [Test]
        public void ForLevel_Adds_Ten_Seconds_Per_Level_And_Six_Guesses()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<IconicConfig>();
            try
            {
                var game = WordleGame.ForLevel(config, 2, "SAUCE", new HashSet<string>(Valid));
                Assert.AreEqual(110f, game.TimeLeft, 0.001f);
                Assert.AreEqual(6, game.GuessesLeft);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
    }
}
