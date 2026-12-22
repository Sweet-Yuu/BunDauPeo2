using System;
using System.Collections.Generic;

namespace BunDauPeo.Restaurant
{
    public enum LetterMark { Absent = 0, Present = 1, Correct = 2 }

    public enum WordleSubmit { Accepted, WrongLength, NotInList, Closed }

    // Wordle tiếng Anh (spec redesign 9): đoán từ 5 chữ trong `maxGuesses` lượt; mỗi chữ được chấm xanh (đúng chỗ), vàng (sai chỗ), xám (không có).
    // Chữ lặp theo luật Wordle: xanh tính trước, rồi vàng chỉ tới số lần chữ đó còn lại trong đáp án.
    public sealed class WordleGame : IMiniGame
    {
        public const int WordLength = 5;
        private const float Epsilon = 1e-4f;

        private readonly string _answer;
        private readonly HashSet<string> _valid;
        private readonly List<string> _guesses = new();
        private readonly List<LetterMark[]> _marks = new();
        private readonly Dictionary<char, LetterMark> _keys = new();
        private readonly int _maxGuesses;
        private string _typed = "";

        // `valid`: từ được phép đoán (chữ hoa); đáp án luôn được phép.
        public WordleGame(string answer, HashSet<string> valid, int maxGuesses, float timeSeconds)
        {
            if (answer == null || answer.Length != WordLength) throw new ArgumentException("answer must have 5 letters", nameof(answer));
            _answer = answer.ToUpperInvariant();
            _valid = valid ?? new HashSet<string>();
            _maxGuesses = Math.Max(1, maxGuesses);
            TimeLeft = timeSeconds;
        }

        // Độ khó theo thân thiết (spec 6.3): +10 giây mỗi mức; số lượt cố định theo luật Wordle.
        public static WordleGame ForLevel(IconicConfig config, int level, string answer, HashSet<string> valid) =>
            new(answer, valid, config.WordleGuesses, config.WordleTimeSeconds + config.WordleTimePerLevel * Math.Max(0, level));

        public MiniGameState State { get; private set; } = MiniGameState.Running;
        public float TimeLeft { get; private set; }
        public int GuessCount => _guesses.Count;
        public int GuessesLeft => _maxGuesses - _guesses.Count;
        public int MaxGuesses => _maxGuesses;
        public string Typed => _typed;
        // Đáp án chỉ để màn hiện khi thua; không đưa ra khi đang chơi.
        public string Answer => _answer;

        public char Letter(int row, int col) => _guesses[row][col];
        public LetterMark Mark(int row, int col) => _marks[row][col];
        // Màu tốt nhất của một chữ trên bàn phím (xanh > vàng > xám); null nếu chưa đoán chữ đó.
        public LetterMark? KeyMark(char letter) => _keys.TryGetValue(char.ToUpperInvariant(letter), out var mark) ? mark : null;

        public void Tick(float dt)
        {
            if (State != MiniGameState.Running || !(dt > 0f)) return;
            TimeLeft -= dt;
            if (TimeLeft <= Epsilon) State = MiniGameState.Lose;
        }

        // Wordle gõ bằng bàn phím (Type/Backspace/Enter); chạm ô không có nghĩa.
        public void Tap(int index) { }

        public void Forfeit()
        {
            if (State == MiniGameState.Running) State = MiniGameState.Lose;
        }

        public void Type(char letter)
        {
            if (State != MiniGameState.Running || _typed.Length >= WordLength || !IsLetter(letter)) return;
            _typed += char.ToUpperInvariant(letter);
        }

        public void Backspace()
        {
            if (State == MiniGameState.Running && _typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
        }

        // Nộp hàng đang gõ; hàng không hợp lệ giữ nguyên để người chơi sửa.
        public WordleSubmit Enter()
        {
            var result = Submit(_typed);
            if (result == WordleSubmit.Accepted) _typed = "";
            return result;
        }

        public WordleSubmit Submit(string guess)
        {
            if (State != MiniGameState.Running) return WordleSubmit.Closed;
            if (guess == null || guess.Length != WordLength) return WordleSubmit.WrongLength;
            guess = guess.ToUpperInvariant();
            if (guess != _answer && !_valid.Contains(guess)) return WordleSubmit.NotInList;
            var marks = Score(_answer, guess);
            _guesses.Add(guess);
            _marks.Add(marks);
            for (var i = 0; i < WordLength; i++)
                if (!_keys.TryGetValue(guess[i], out var best) || marks[i] > best) _keys[guess[i]] = marks[i];
            if (guess == _answer) State = MiniGameState.Win;
            else if (_guesses.Count >= _maxGuesses) State = MiniGameState.Lose;
            return WordleSubmit.Accepted;
        }

        public static LetterMark[] Score(string answer, string guess)
        {
            var marks = new LetterMark[WordLength];
            var left = new Dictionary<char, int>();
            for (var i = 0; i < WordLength; i++)
            {
                if (guess[i] == answer[i]) marks[i] = LetterMark.Correct;
                else left[answer[i]] = (left.TryGetValue(answer[i], out var n) ? n : 0) + 1;
            }
            for (var i = 0; i < WordLength; i++)
            {
                if (marks[i] == LetterMark.Correct) continue;
                if (left.TryGetValue(guess[i], out var n) && n > 0)
                {
                    marks[i] = LetterMark.Present;
                    left[guess[i]] = n - 1;
                }
            }
            return marks;
        }

        private static bool IsLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
    }

    // Bộ từ: đọc từ TextAsset (mỗi dòng một từ) và chọn đáp án.
    public static class WordleWords
    {
        public static HashSet<string> Parse(string text)
        {
            var set = new HashSet<string>();
            if (string.IsNullOrEmpty(text)) return set;
            foreach (var line in text.Split('\n'))
            {
                var word = line.Trim().ToUpperInvariant();
                if (word.Length != WordleGame.WordLength) continue;
                var ok = true;
                foreach (var c in word) ok &= c >= 'A' && c <= 'Z';
                if (ok) set.Add(word);
            }
            return set;
        }

        // Đáp án ngẫu nhiên, không trùng `last` (lượt gần nhất) trừ khi chỉ có một đáp án.
        public static string Pick(IReadOnlyList<string> answers, string last, Random random)
        {
            if (answers == null || answers.Count == 0) throw new ArgumentException("no answers", nameof(answers));
            if (answers.Count == 1) return answers[0];
            string pick;
            do pick = answers[random.Next(answers.Count)]; while (pick == last);
            return pick;
        }
    }
}
