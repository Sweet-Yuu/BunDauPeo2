using System;

namespace BunDauPeo.Restaurant
{
    public enum MiniGameState { Running, Win, Lose }

    // Khung mini game (spec redesign 9): logic thuần tách khỏi view, test được EditMode. Phiên 5 thêm Nối cặp và Wordle bằng cách cài đặt interface này.
    public interface IMiniGame
    {
        MiniGameState State { get; }
        float TimeLeft { get; }
        // Chạy đồng hồ của ván (Session không gọi khi tạm dừng).
        void Tick(float dt);
        // Chạm ô `index`; ý nghĩa ô do từng trò định nghĩa.
        void Tap(int index);
        // Thoát giữa ván = thua.
        void Forfeit();
    }

    public readonly struct MiniGameResult
    {
        public MiniGameResult(bool win) => Win = win;
        public bool Win { get; }
    }

    // Một ván đang chơi: thêm tạm dừng (app ra nền) và thoát (= thua). Kết quả null khi chưa xong.
    public sealed class MiniGameSession
    {
        public MiniGameSession(IMiniGame game) => Game = game ?? throw new ArgumentNullException(nameof(game));

        public IMiniGame Game { get; }
        public bool Paused { get; set; }

        public MiniGameResult? Result => Game.State == MiniGameState.Running ? null : new MiniGameResult(Game.State == MiniGameState.Win);

        public void Tick(float dt)
        {
            if (!Paused) Game.Tick(dt);
        }

        public void Quit() => Game.Forfeit();
    }

    // Lật hình: lưới thẻ úp, mỗi hình món có đúng hai thẻ; lật hai thẻ cùng hình thì giữ, khác thì úp lại sau một nhịp.
    // Thẻ chỉ là id hình món (0..pairs-1), không chữ. Một "lượt" = một lần lật cặp; hết lượt hoặc hết giờ mà chưa đủ cặp thì thua.
    public sealed class MemoryGame : IMiniGame
    {
        private const float Epsilon = 1e-4f;

        private readonly int[] _cards;
        private readonly bool[] _up;
        private readonly bool[] _matched;
        private readonly float _flipBackSeconds;
        private int _first = -1;
        private int _pendingA = -1;
        private int _pendingB = -1;
        private float _flipBackLeft;
        private int _pairsLeft;

        public MemoryGame(int seed, int pairs, int turns, float timeSeconds, float flipBackSeconds)
        {
            if (pairs < 1) throw new ArgumentOutOfRangeException(nameof(pairs));
            _cards = new int[pairs * 2];
            _up = new bool[_cards.Length];
            _matched = new bool[_cards.Length];
            for (var i = 0; i < _cards.Length; i++) _cards[i] = i / 2;
            // Fisher–Yates theo seed để ván tái hiện được và test được.
            var random = new Random(seed);
            for (var i = _cards.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
            }
            _pairsLeft = pairs;
            TurnsLeft = turns;
            TimeLeft = timeSeconds;
            _flipBackSeconds = flipBackSeconds;
        }

        // Độ khó theo thân thiết (spec 6.3): +2 lượt mỗi mức; số liệu ở IconicConfig.
        public static MemoryGame ForLevel(IconicConfig config, int level, int seed) =>
            new(seed, config.MemoryPairs, config.MemoryBaseTurns + config.MemoryTurnsPerLevel * Math.Max(0, level),
                config.MemoryTimeSeconds, config.MemoryFlipBackSeconds);

        public MiniGameState State { get; private set; } = MiniGameState.Running;
        public int TurnsLeft { get; private set; }
        public float TimeLeft { get; private set; }
        public int CardCount => _cards.Length;

        public int CardId(int index) => _cards[index];
        public bool IsFaceUp(int index) => _up[index];
        public bool IsMatched(int index) => _matched[index];

        public void Tick(float dt)
        {
            if (State != MiniGameState.Running || !(dt > 0f)) return;
            TimeLeft -= dt;
            if (_flipBackLeft > 0f)
            {
                _flipBackLeft -= dt;
                if (_flipBackLeft <= Epsilon) FlipBack();
            }
            if (TimeLeft <= Epsilon) State = MiniGameState.Lose;
        }

        public void Tap(int index)
        {
            if (State != MiniGameState.Running || index < 0 || index >= _cards.Length) return;
            // Chạm khi cặp sai còn đang lộ: úp lại ngay rồi xử lý chạm này.
            if (_pendingA >= 0) FlipBack();
            if (_matched[index] || _up[index]) return;
            _up[index] = true;
            if (_first < 0)
            {
                _first = index;
                return;
            }

            var first = _first;
            _first = -1;
            TurnsLeft--;
            if (_cards[first] == _cards[index])
            {
                _matched[first] = _matched[index] = true;
                _pairsLeft--;
            }
            else
            {
                _pendingA = first;
                _pendingB = index;
                _flipBackLeft = _flipBackSeconds;
            }

            if (_pairsLeft == 0) State = MiniGameState.Win;
            else if (TurnsLeft <= 0) State = MiniGameState.Lose;
        }

        public void Forfeit()
        {
            if (State == MiniGameState.Running) State = MiniGameState.Lose;
        }

        private void FlipBack()
        {
            if (_pendingA >= 0) _up[_pendingA] = false;
            if (_pendingB >= 0) _up[_pendingB] = false;
            _pendingA = _pendingB = -1;
            _flipBackLeft = 0f;
        }
    }
}
