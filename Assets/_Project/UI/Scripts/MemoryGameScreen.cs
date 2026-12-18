using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Lật hình (spec redesign 9, mockup 5): màn kín, thanh trên có tên khách, giờ, lượt, nút Thoát (có xác nhận); 12 thẻ 4×3.
    // View chỉ vẽ MemoryGame và chuyển chạm; thắng/thua do IconicDirector.Resolve xử lý (thưởng, thân thiết, khách ăn hoặc bỏ đi).
    // Thẻ là hình món (Image lấy từ _tiles, thay được qua Inspector), không chữ. App ra nền thì ván tạm dừng.
    public class MemoryGameScreen : MiniGameScreen
    {
        // Giờ tối đa mỗi khung: sau khi treo máy lâu, một khung không được ăn hết ván.
        private const float MaxDelta = 0.25f;

        [SerializeField] private GameObject _root;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _timeText;
        [SerializeField] private Text _turnsText;
        [SerializeField] private Button _quitButton;
        [SerializeField] private GameObject _quitConfirm;
        [SerializeField] private Button _quitYesButton;
        [SerializeField] private Button _quitNoButton;
        // 12 thẻ theo thứ tự hàng; mỗi thẻ là Button trên Image mặt sau (Card_PH_96x96), con đầu "Face" là hình món.
        [SerializeField] private Button[] _cards;
        [SerializeField] private Image[] _faces;
        // Mẫu hình món (Dish_*_PH_96x96): thẻ id n lấy sprite và màu của mẫu n.
        [SerializeField] private Image[] _tiles;
        [SerializeField] private GameObject _resultRoot;
        [SerializeField] private Text _resultTitle;
        [SerializeField] private Text _resultLine;
        [SerializeField] private Text _resultAffinity;
        [SerializeField] private Text _resultLevelUp;
        [SerializeField] private Button _resultClose;
        // Điểm hiệu ứng thắng trong màn (D-023 mục 8.3); null thì không có hiệu ứng.
        [SerializeField] private FxSpot _winFx;

        private static Color BackColor => UiPalette.Current.Common.Accent;
        private static Color MatchedColor => UiPalette.Current.MiniGames.MemoryMatched;

        private RestaurantService _service;
        private IconicGuest _guest;
        private MiniGameSession _session;
        private MemoryGame _game;
        private bool _finished;
        private readonly TimerWarning _timerWarning = new();
        private bool _backgrounded;

        public override bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!HasAllReferences()) return;
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(MemoryGameScreen)}: {e.Message}", this);
                _service = null;
                return;
            }
            _service.RuntimeReset += Abort;
            _quitButton.onClick.AddListener(AskQuit);
            _quitYesButton.onClick.AddListener(ConfirmQuit);
            _quitNoButton.onClick.AddListener(CancelQuit);
            _resultClose.onClick.AddListener(CloseResult);
            for (var i = 0; i < _cards.Length; i++)
            {
                var index = i;
                _cards[i].onClick.AddListener(() => OnCard(index));
            }
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.RuntimeReset -= Abort;
            _quitButton.onClick.RemoveListener(AskQuit);
            _quitYesButton.onClick.RemoveListener(ConfirmQuit);
            _quitNoButton.onClick.RemoveListener(CancelQuit);
            _resultClose.onClick.RemoveListener(CloseResult);
            foreach (var card in _cards) card.onClick.RemoveAllListeners();
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _nameText != null && _timeText != null && _turnsText != null && _quitButton != null && _quitConfirm != null
                     && _quitYesButton != null && _quitNoButton != null && _cards != null && _faces != null && _tiles != null
                     && _resultRoot != null && _resultTitle != null && _resultLine != null && _resultAffinity != null && _resultLevelUp != null
                     && _resultClose != null && _cards.Length == _faces.Length && Array.TrueForAll(_cards, c => c != null)
                     && Array.TrueForAll(_faces, f => f != null) && Array.TrueForAll(_tiles, t => t != null);
            if (!ok) Debug.LogError($"{nameof(MemoryGameScreen)}: a serialized reference is not assigned.", this);
            return ok;
        }

        // Ra nền thì tạm dừng (spec 6.2.1); trở lại thì chạy tiếp.
        private void OnApplicationPause(bool paused) => _backgrounded = paused;

        public override void Open(IconicGuest guest)
        {
            if (_service == null || guest == null) return;
            var config = _service.Config.Iconic;
            _guest = guest;
            _game = MemoryGame.ForLevel(config, _service.Affinity.Level(guest.Definition.Id), Environment.TickCount);
            if (_game.CardCount != _cards.Length)
            {
                Debug.LogError($"{nameof(MemoryGameScreen)}: {_cards.Length} card slots for {_game.CardCount} cards.", this);
                _service.Iconic.CancelGame(guest);
                return;
            }
            _session = new MiniGameSession(_game);
            _finished = false;
            _nameText.text = guest.Definition.DisplayName;
            for (var i = 0; i < _faces.Length; i++)
            {
                var tile = _tiles[_game.CardId(i) % _tiles.Length];
                _faces[i].sprite = tile.sprite;
                _faces[i].color = tile.color;
            }
            _quitConfirm.SetActive(false);
            _resultRoot.SetActive(false);
            PopupMotion.Open(_root);
            _timerWarning.Reset();
            AudioPlayer.Sound.PlayMusic(MusicTrack.MiniGame);
            AudioPlayer.Sound.Play(SoundCue.MgStart);
            Refresh();
        }

        private void Update()
        {
            if (_session == null || _finished || !IsOpen) return;
            // Dừng khi hộp xác nhận thoát đang mở: đang nghĩ có nên bỏ không thì giờ không chạy.
            _session.Paused = _quitConfirm.activeSelf || _backgrounded;
            _session.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxDelta));
            if (_timerWarning.Step(_game.TimeLeft)) AudioPlayer.Sound.Play(SoundCue.MgTimerWarn);
            Refresh();
            if (_session.Result.HasValue) Finish(_session.Result.Value.Win);
        }

        private void OnCard(int index)
        {
            if (_session == null || _finished || _quitConfirm.activeSelf) return;
            var wasUp = _game.IsFaceUp(index);
            var turns = _game.TurnsLeft;
            _game.Tap(index);
            var cue = MiniGameCues.Memory(wasUp, _game.IsFaceUp(index), turns, _game.TurnsLeft, _game.IsMatched(index));
            if (cue.HasValue) AudioPlayer.Sound.Play(cue.Value);
            Refresh();
            if (_session.Result.HasValue) Finish(_session.Result.Value.Win);
        }

        private void Refresh()
        {
            if (_game == null) return;
            _timeText.text = UiText.Format("iconic.seconds", Mathf.CeilToInt(Mathf.Max(0f, _game.TimeLeft)));
            _turnsText.text = UiText.Format("iconic.turns", _game.TurnsLeft);
            for (var i = 0; i < _cards.Length; i++)
            {
                var up = _game.IsFaceUp(i) || _game.IsMatched(i);
                if (_faces[i].gameObject.activeSelf != up) _faces[i].gameObject.SetActive(up);
                ((Image)_cards[i].targetGraphic).color = _game.IsMatched(i) ? MatchedColor : BackColor;
            }
        }

        private void AskQuit()
        {
            if (!_finished) _quitConfirm.SetActive(true);
        }

        private void CancelQuit() => _quitConfirm.SetActive(false);

        private void ConfirmQuit()
        {
            _quitConfirm.SetActive(false);
            if (_session == null || _finished) return;
            _session.Quit();
            Finish(false);
        }

        // Một lần: trả kết quả cho IconicDirector (thưởng, thân thiết, khách ăn hoặc đi) rồi hiện bảng kết quả.
        private void Finish(bool win)
        {
            if (_finished) return;
            _finished = true;
            if (win && _winFx != null) _winFx.Play();
            var definition = _guest.Definition;
            var affinity = _service.Affinity;
            var before = affinity.Points(definition.Id);
            var reward = _service.Iconic.Resolve(_guest, win);
            var delta = affinity.Points(definition.Id) - before;
            _resultTitle.text = UiText.Get(win ? "iconic.win_title" : "iconic.lose_title");
            _resultLine.text = win ? UiText.Format("iconic.win_line", reward.Coin, reward.Potion) : UiText.Format("iconic.lose_line", definition.DisplayName);
            _resultAffinity.text = win ? UiText.Format("iconic.affinity_up", delta) : UiText.Format("iconic.affinity_down", -delta);
            var up = reward.Change.LeveledUp;
            _resultLevelUp.gameObject.SetActive(up);
            if (up) _resultLevelUp.text = UiText.Format("iconic.level_up", IconicText.LevelName(reward.Change.NewLevel));
            _resultRoot.SetActive(true);
            AudioPlayer.Sound.Play(win ? SoundCue.MgWin : SoundCue.MgLose);
            if (up) AudioPlayer.Sound.Play(SoundCue.AffinityUp);
        }

        private void CloseResult()
        {
            AudioPlayer.Sound.PlayMusic(MusicTrack.Restaurant);
            PopupMotion.Close(_root, () => _resultRoot.SetActive(false));
            _session = null;
            _game = null;
            _guest = null;
        }

        // Reset Save Data giữa ván: khách đã bị dọn, đóng hết không trao thưởng.
        private void Abort()
        {
            AudioPlayer.Sound.PlayMusic(MusicTrack.Restaurant);
            if (_resultRoot != null) _resultRoot.SetActive(false);
            if (_quitConfirm != null) _quitConfirm.SetActive(false);
            if (_root != null) PopupMotion.Close(_root);
            _session = null;
            _game = null;
            _guest = null;
        }
    }
}
