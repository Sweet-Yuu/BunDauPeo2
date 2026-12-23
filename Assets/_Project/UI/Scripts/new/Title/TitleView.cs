using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn Tiêu đề (spec UI hub C 5.1, Online 5.4, 2026-12-16): chạm → lần đầu thì hộp lần đầu, không thì "Đang kết nối…" →
    // dựng session từ server → Lobby. Hiện gì do TitleEntryRule quyết định.
    // Lỗi ở bước nào thì hộp Không kết nối được; Thử lại chạy tiếp từ bước đó (IGameStarter giữ bước đã xong).
    public class TitleView : MonoBehaviour
    {
        public const string TitleScene = "Title";

        [SerializeField] private Button _tapArea;
        [SerializeField] private Text _tapHint;
        [SerializeField] private Text _versionText;
        // Nút Tài khoản ở góc (web có itch.io: Đăng nhập itch.io).
        [SerializeField] private Button _accountButton;
        [SerializeField] private FirstRunBox _firstRunBox;
        [SerializeField] private AccountMenuBox _accountMenuBox;
        // Bảng âm thanh (asset); Tiêu đề là scene đầu có UI nên tạo AudioPlayer ở đây. Trống = im lặng, không lỗi.
        [SerializeField] private SoundBank _soundBank;

        private bool _ready;
        // Chạm thêm khi đang kết nối, hay chạm lần hai cùng khung, không được dựng session hay nạp Restaurant lần nữa: sẽ có hai HubNav.
        private bool _connecting;
        private bool _entering;
        private bool _pulsing;
        // Lần đầu (spec 5.1): đọc khi mở màn và mỗi lần chạm, không đọc file mỗi khung.
        private bool _firstRun;
        // Hộp cha mở lại khi người chơi bấm Huỷ ở hộp con của AccountBoxes.
        private Action _reopen;
        // Dịch vụ tài khoản (để không gọi ServiceLocator trong Update).
        private IAccountService _accountService;

        private void OnEnable()
        {
            _ready = _tapArea != null && _tapHint != null && _versionText != null && _accountButton != null
                && _firstRunBox != null && _accountMenuBox != null;
            if (!_ready)
            {
                Debug.LogError($"{nameof(TitleView)}: references are not assigned.", this);
                return;
            }

            AudioPlayer.Ensure(_soundBank);
            ServiceLocator.TryGet(out _accountService); // Mở Tiêu đề không qua Boot: null.
            _tapHint.text = UiText.Get("title.tap_to_start");
            _versionText.text = UiText.Format("title.version", Application.version);
            _tapArea.onClick.AddListener(OnTap);
            _accountButton.onClick.AddListener(OnAccount);
            AccountButtonLabel.Apply(_accountButton, _accountService);
            _firstRunBox.SignInClicked += OnSignIn;
            _firstRunBox.GuestClicked += Enter;
            _accountMenuBox.LinkClicked += OnLink;
            _accountMenuBox.SwitchClicked += OnSwitch;
            AccountBoxes.Closed += OnAccountBoxClosed;
            _firstRun = ReadFirstRun();
        }

        private void OnDisable()
        {
            if (!_ready) return;
            SetPulse(false);
            _tapArea.onClick.RemoveListener(OnTap);
            _accountButton.onClick.RemoveListener(OnAccount);
            _firstRunBox.SignInClicked -= OnSignIn;
            _firstRunBox.GuestClicked -= Enter;
            _accountMenuBox.LinkClicked -= OnLink;
            _accountMenuBox.SwitchClicked -= OnSwitch;
            AccountBoxes.Closed -= OnAccountBoxClosed;
        }

        private void Update()
        {
            if (!_ready) return;

            var busy = _connecting || _entering;
            // Đang kết nối thì chữ đứng yên, không nhấp nháy. Tween chỉ tạo/kill khi đổi trạng thái.
            if (_pulsing == busy) SetPulse(!busy);
            // Ẩn lúc "Đang kết nối…" và khi đã vào game: không đổi người chơi giữa chừng một lượt kết nối.
            var methods = _accountService != null ? _accountService.Available.Count : 0;
            _accountButton.gameObject.SetActive(TitleEntryRule.ShowAccountCorner(_firstRun, methods, busy));
        }

        // "Chạm để vào" nhấp nháy 1 ↔ PulseMinAlpha (Yoyo vô hạn, InSine = |cos| cũ); tắt thì đứng ở alpha 1.
        private void SetPulse(bool on)
        {
            _pulsing = on;
            DOTween.Kill(_tapHint);
            var color = _tapHint.color;
            color.a = 1f;
            _tapHint.color = color;
            if (!on) return;
            var t = UiTuning.Current.Title;
            UiTween.Alpha(_tapHint, t.PulseMinAlpha, t.PulseHalfPeriod, t.PulseEase)?.SetLoops(-1, LoopType.Yoyo);
        }

        // Mở Tiêu đề không qua Boot thì không có service: coi như không phải lần đầu.
        private bool ReadFirstRun() =>
            TitleEntryRule.ShowFirstRunBox(_accountService != null && TitleEntryRule.HasPhoneMethods(_accountService.Available), 
                ServiceLocator.TryGet<LocalProgress>(out var progress) && progress.Exists, 
                progress?.FirstRunPending ?? false);

        private void OnTap()
        {
            if (_connecting || _entering) return;
            _firstRun = ReadFirstRun();
            if (_firstRun) _firstRunBox.Show();
            else Enter();
        }

        // Kết nối và vào game, không hỏi gì (nút Khách, AccountFlow và Thử lại đều gọi đây).
        public void Enter()
        {
            if (_connecting || _entering) return;
            _firstRunBox.Hide();
            _accountMenuBox.Hide();
            _ = ConnectAsync();
        }

        private void OnSignIn()
        {
            _firstRunBox.Hide();
            _reopen = _firstRunBox.Show;
            AccountBoxes.ShowSignIn(AccountBoxes.NewFlow(Enter, _accountService, ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>()));
        }

        private void OnAccount()
        {
            if (_connecting || _entering || !ServiceLocator.TryGet<IAccountService>(out var account)) return;
            // Web chỉ có itch.io: mở thẳng luồng itch.io, không qua hộp Tài khoản.
            if (TitleEntryRule.ItchOnly(account.Available))
            {
                _reopen = null;
                AccountBoxes.ShowSignIn(AccountBoxes.NewFlow(Enter, _accountService, ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>()));
                return;
            }

            _ = OpenAccountMenuAsync(account);
        }

        // Cần đăng nhập ẩn danh trước để biết đã liên kết chưa (spec 5.2); chưa dựng session.
        private async Task OpenAccountMenuAsync(IAccountService account)
        {
            _connecting = true;
            _tapHint.text = UiText.Get("online.connecting");
            AccountResult result;
            try
            {
                result = await account.EnsureSignedInAsync();
            }
            catch (Exception e)
            {
                // Ném lỗi thì vẫn hạ "Đang kết nối…" và hiện Thử lại, không kẹt màn.
                Debug.LogError($"{nameof(TitleView)}: account sign in failed: {e}", this);
                result = new AccountResult(AccountStatus.Failed);
            }

            if (this == null) return;
            _connecting = false;
            _tapHint.text = UiText.Get("title.tap_to_start");

            if (!result.Ok)
            {
                OnlineOverlay.ShowConnectFailed(() =>
                {
                    OnlineOverlay.Hide();
                    OnAccount();
                });
                return;
            }

            ShowAccountMenu();
        }

        private void ShowAccountMenu()
        {
            var account = ServiceLocator.Get<IAccountService>();
            _accountMenuBox.Show(account.IsLinked, account.IsLinked ? account.LinkedNames[0] : "");
        }

        private void OnLink()
        {
            _accountMenuBox.Hide();
            _reopen = ShowAccountMenu;
            var flow = AccountBoxes.NewFlow(Enter, _accountService, ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>());
            flow.FinishAfterLink = true;
            AccountBoxes.ShowLink(flow);
        }

        private void OnSwitch()
        {
            _accountMenuBox.Hide();
            _reopen = ShowAccountMenu;
            AccountBoxes.ShowSignIn(AccountBoxes.NewFlow(Enter, _accountService, ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>()));
        }

        private void OnAccountBoxClosed()
        {
            var reopen = _reopen;
            _reopen = null;
            reopen?.Invoke();
        }

        private async Task ConnectAsync()
        {
            _connecting = true;
            _tapHint.text = UiText.Get("online.connecting");
            IGameStarter starter;
            try
            {
                starter = ServiceLocator.Get<IGameStarter>();
            }
            catch (InvalidOperationException e)
            {
                // Mở Tiêu đề không qua Boot: không có server để đăng nhập.
                Debug.LogError($"{nameof(TitleView)}: {e.Message}", this);
                _connecting = false;
                return;
            }

            OnlineOverlay.Watch(starter);
            // Cổng lệnh có từ lúc dựng starter (qua RegisterBase), nên hộp và màn chờ nghe được cả lệnh đầu tiên của game.
            var gate = ServiceLocator.Get<CommandGate>();
            OnlineOverlay._cloudSyncFactory = () => ServiceLocator.TryGet<CloudSync>(out var s) ? s : null;
            OnlineOverlay.Watch(gate);
            WaitOverlay.Watch(gate);
            var status = await starter.StartAsync();
            // Scene đã đổi trong lúc chờ (vd. test nạp lại Tiêu đề): view cũ không làm gì nữa.
            if (this == null) return;
            _connecting = false;

            if (status != OnlineStatus.Ok)
            {
                if (status == OnlineStatus.ClientTooOld) OnlineOverlay.ShowTooOld();
                else OnlineOverlay.ShowConnectFailed(Retry);
                return;
            }

            _entering = true;
            // Đã vào game từ Tiêu đề thì hết "lần đầu" (spec 5.2).
            if (ServiceLocator.TryGet<LocalProgress>(out var progress)) progress.ClearFirstRun();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Panel DEV cần service game, nên chỉ dựng được sau khi có session.
            DevOverlay.Build();
#endif
            SceneManager.LoadScene(BattleView.RestaurantScene);
        }

        private void Retry()
        {
            OnlineOverlay.Hide();
            Enter();
        }
    }
}
