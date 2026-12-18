using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Khung chung của màn mini game (spec redesign 9, mockup 5): thanh trên (tên khách, giờ, dòng phụ, nút Thoát có xác nhận) và bảng kết quả.
    // Nối cặp và Wordle gắn khung này; thắng/thua giao cho IconicDirector.Resolve (thưởng, thân thiết, khách ăn hoặc bỏ đi).
    // Giờ chạy theo unscaledDeltaTime (kẹp MaxDelta), tạm dừng khi app ra nền hoặc hộp xác nhận thoát đang mở.
    public class MiniGameFrame : MonoBehaviour
    {
        private const float MaxDelta = 0.25f;

        [SerializeField] private GameObject _root;
        [SerializeField] private Text _nameText;
        [SerializeField] private Text _timeText;
        [SerializeField] private Text _infoText;
        [SerializeField] private Button _quitButton;
        [SerializeField] private GameObject _quitConfirm;
        [SerializeField] private Button _quitYesButton;
        [SerializeField] private Button _quitNoButton;
        [SerializeField] private GameObject _resultRoot;
        [SerializeField] private Text _resultTitle;
        [SerializeField] private Text _resultLine;
        [SerializeField] private Text _resultAffinity;
        [SerializeField] private Text _resultLevelUp;
        [SerializeField] private Button _resultClose;
        // Điểm hiệu ứng thắng trong màn (D-023 mục 8.3); null thì không có hiệu ứng.
        [SerializeField] private FxSpot _winFx;

        private RestaurantService _service;
        private IconicGuest _guest;
        private MiniGameSession _session;
        private bool _finished;
        private bool _backgrounded;

        // Gọi mỗi khung khi ván đang mở, sau khi đã chạy giờ: màn vẽ lại.
        public event Action Refresh;

        public bool IsOpen => PopupMotion.IsShown(_root);
        public bool Finished => _finished;
        public bool InputBlocked => _session == null || _finished || _quitConfirm.activeSelf;
        public Text InfoText => _infoText;
        public RestaurantService Service => _service;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;
            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(MiniGameFrame)}: {e.Message}", this);
                _service = null;
                return;
            }
            _service.RuntimeReset += Abort;
            _quitButton.onClick.AddListener(AskQuit);
            _quitYesButton.onClick.AddListener(ConfirmQuit);
            _quitNoButton.onClick.AddListener(CancelQuit);
            _resultClose.onClick.AddListener(CloseResult);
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
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _root != null && _nameText != null && _timeText != null && _infoText != null && _quitButton != null && _quitConfirm != null
                     && _quitYesButton != null && _quitNoButton != null && _resultRoot != null && _resultTitle != null && _resultLine != null
                     && _resultAffinity != null && _resultLevelUp != null && _resultClose != null;
            if (!ok) Debug.LogError($"{nameof(MiniGameFrame)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private readonly TimerWarning _timerWarning = new();

        private void OnApplicationPause(bool paused) => _backgrounded = paused;

        // Mở ván cho khách; màn con đã dựng xong ván và vẽ lần đầu sau khi gọi.
        public void Begin(IconicGuest guest, IMiniGame game)
        {
            _guest = guest;
            _session = new MiniGameSession(game);
            _finished = false;
            _nameText.text = guest.Definition.DisplayName;
            _quitConfirm.SetActive(false);
            _resultRoot.SetActive(false);
            PopupMotion.Open(_root);
            _timerWarning.Reset();
            AudioPlayer.Sound.PlayMusic(MusicTrack.MiniGame);
            AudioPlayer.Sound.Play(SoundCue.MgStart);
            UpdateTime();
        }

        private void Update()
        {
            if (_session == null || _finished || !IsOpen) return;
            _session.Paused = _quitConfirm.activeSelf || _backgrounded;
            _session.Tick(Mathf.Min(Time.unscaledDeltaTime, MaxDelta));
            if (_timerWarning.Step(_session.Game.TimeLeft)) AudioPlayer.Sound.Play(SoundCue.MgTimerWarn);
            UpdateTime();
            Refresh?.Invoke();
            CheckResult();
        }

        private void UpdateTime() => _timeText.text = UiText.Format("iconic.seconds", Mathf.CeilToInt(Mathf.Max(0f, _session.Game.TimeLeft)));

        // Màn con gọi sau mỗi chạm: có kết quả thì chốt.
        public void CheckResult()
        {
            if (_session != null && !_finished && _session.Result.HasValue) Finish(_session.Result.Value.Win);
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

        // Một lần: trả kết quả cho IconicDirector rồi hiện bảng kết quả.
        private void Finish(bool win)
        {
            if (_finished) return;
            _finished = true;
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
            if (win && _winFx != null) _winFx.Play();
            if (up) AudioPlayer.Sound.Play(SoundCue.AffinityUp);
        }

        private void CloseResult()
        {
            AudioPlayer.Sound.PlayMusic(MusicTrack.Restaurant);
            PopupMotion.Close(_root, () => _resultRoot.SetActive(false));
            _session = null;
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
            _guest = null;
        }
    }
}
