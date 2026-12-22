using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Các hộp tài khoản (spec đợt 3 8.3): chọn cách (Liên kết / Đăng nhập), tên + mật khẩu, chuyển tài khoản, xác nhận mất tiến độ, itch.io.
    // Nạp prefab Resources/AccountBoxes một lần (spec 2026-12-16 5.5) để có trên Tiêu đề và Hồ sơ/Hộp thư mà không scene nào phải giữ.
    // Vẽ dưới OnlineOverlay (hộp Mất kết nối nằm trên), nên lỗi mạng giữa chừng hiện hộp đó và Thử lại chạy lại đúng bước.
    public static class AccountBoxes
    {
        public const int SortingOrder = 1090;
        public const string ResourcePath = "new/AccountBoxes";

        private static AccountBoxesView _view;
        private static RectTransform _current;
        private static bool _shown;
        private static Vector2 _userPassHome;
        private static int _itchRun;
        // Sau chừng này giây chờ mà chưa có mã, hộp hiện ô dán (dự phòng khi trang trung gian không gửi được về). Test chỉnh.
        public static float PasteDelaySeconds = 20f;

        private static AccountFlow _flow;
        private static bool _signIn;
        private static bool _busy;
        private static string _lastUser = "", _lastPass = "";
        private static AccountMethod _lastMethod;

        // Người chơi đóng hộp bằng Huỷ (không bắn khi hộp tự đóng sau khi xong); Tiêu đề nghe để quay về hộp cha.
        public static event Action Closed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _view = null;
            _current = null;
            _shown = false;
            _flow = null;
            _busy = false;
            _lastUser = "";
            _lastPass = "";
            _itchRun = 0;
            Closed = null;
        }

        public static bool IsShown => _view != null && _shown;

        // Dựng luồng từ service đã đăng ký (Boot); afterSwitch: về Tiêu đề (giữa game) hay vào game (ở Tiêu đề).
        // Caller (MonoBehaviour) cung cấp dependencies qua tham số; không dùng ServiceLocator bên trong.
        public static AccountFlow NewFlow(Action afterSwitch, IAccountService account, AccountSwitcher switcher, LocalProgress progress) => new(
            account, switcher, afterSwitch, () => progress != null && progress.Exists);

        // Hộp Liên kết tài khoản (Hồ sơ, Hộp thư).
        public static void ShowLink(AccountFlow flow) => ShowChoose(flow, signIn: false);

        // Hộp Đăng nhập bằng tài khoản (Tiêu đề).
        public static void ShowSignIn(AccountFlow flow) => ShowChoose(flow, signIn: true);

        public static void Hide()
        {
            // Đang chờ cửa sổ itch.io thì bỏ lượt chờ: lượt chờ trả Cancelled, hộp đã đóng nên không hiện gì.
            _itchRun++;
            _flow?.CancelItch();
            // _busy do lệnh đang chạy tự hạ khi xong (finally), không hạ ở đây để Huỷ rồi mở lại không chạy hai lệnh cùng lúc.
            if (_view == null || !_shown) return;
            _shown = false;
            PopupTween.Hide(_current, _view.Dim, _view.Tween, null);
        }

        // Đang gửi thì không huỷ được: lệnh đổi tài khoản vẫn chạy tiếp, Tiêu đề mở lại hộp cha sẽ cho vào game song song với nó.
        private static void Cancel()
        {
            if (_busy) return;
            Hide();
            Closed.SafeInvoke();
        }

        // Luồng giữ cờ chờ: hộp chọn đóng khi người chơi bấm Huỷ, không phải khi đang gửi.
        private static void ShowChoose(AccountFlow flow, bool signIn)
        {
            // Web chỉ còn itch.io: bỏ qua hộp chọn cách (spec 3.1).
            if (flow.Account.Available.Count == 1 && flow.Account.Available[0] == AccountMethod.Itch)
            {
                ShowItch(flow, signIn);
                return;
            }

            Build();
            _flow = flow;
            _signIn = signIn;
            _view.ChooseTitle.text = UiText.Get(signIn ? "account.choose_signin" : "account.choose_link");
            var warn = signIn && flow.NeedsLoseWarning;
            _view.ChooseNote.text = warn ? UiText.Get("account.warn_lose") : "";
            var google = HasMethod(flow, AccountMethod.Google);
            _view.Google.gameObject.SetActive(google);
            // Chỉ còn một nút thì nút đó lên chỗ nút đầu.
            ((RectTransform)_view.UserPass.transform).anchoredPosition =
                google ? _userPassHome : ((RectTransform)_view.Google.transform).anchoredPosition;
            Show(_view.Choose);
        }

        private static bool HasMethod(AccountFlow flow, AccountMethod method)
        {
            foreach (var m in flow.Account.Available)
                if (m == method) return true;
            return false;
        }

        private static void Show(RectTransform box)
        {
            _view.Choose.gameObject.SetActive(box == _view.Choose);
            _view.Credential.gameObject.SetActive(box == _view.Credential);
            _view.Conflict.gameObject.SetActive(box == _view.Conflict);
            _view.Confirm.gameObject.SetActive(box == _view.Confirm);
            _view.ItchShort.Root.gameObject.SetActive(box == _view.ItchShort.Root);
            _view.ItchPaste.Root.gameObject.SetActive(box == _view.ItchPaste.Root);
            foreach (var label in _view.Labels) label.Text.text = UiText.Get(label.Key);
            _current = box;
            if (_shown)
            {
                PopupTween.Snap(box);
                return;
            }

            _shown = true;
            PopupTween.Show(box, _view.Dim, _view.Tween);
        }

        private static void OnGoogle() => _ = RunAsync(AccountMethod.Google, "", "");

        private static void OnUserPass()
        {
            if (_busy) return;
            _view.CredTitle.text = UiText.Get(_signIn ? "account.choose_signin" : "account.choose_link");
            _view.CredActionLabel.text = UiText.Get(_signIn ? "account.signin" : "account.create");
            _view.User.SetTextWithoutNotify("");
            _view.Pass.SetTextWithoutNotify("");
            _view.CredError.text = "";
            _view.CredHint.text = _signIn ? "" : UiText.Get("account.hint_pass");
            Show(_view.Credential);
        }

        private static void OnCredentialAction()
        {
            if (_busy) return;
            var user = _view.User.text.Trim();
            var pass = _view.Pass.text;
            if (!_signIn)
            {
                // Báo nhanh phía máy theo luật UGS; server vẫn là bên quyết định.
                if (!AccountRules.ValidName(user))
                {
                    _view.CredError.text = UiText.Get("account.err_name");
                    return;
                }

                if (!AccountRules.StrongPassword(pass))
                {
                    _view.CredError.text = UiText.Get("account.err_weak");
                    return;
                }
            }

            _ = RunAsync(AccountMethod.UserPass, user, pass);
        }

        private static async Task RunAsync(AccountMethod method, string user, string pass, bool confirmed = false)
        {
            if (_busy || _flow == null) return;
            _lastMethod = method;
            _lastUser = user;
            _lastPass = pass;
            if (_signIn && !confirmed && _flow.NeedsLoseWarning)
            {
                Show(_view.Confirm);
                return;
            }

            // Từ hộp xác nhận quay về hộp đang làm để dòng đang gửi / lỗi hiện đúng chỗ.
            if (_view.Confirm.gameObject.activeSelf) Show(method == AccountMethod.UserPass ? _view.Credential : _view.Choose);
            _busy = true;
            SetInteractable(false);
            _view.CredError.text = UiText.Get("online.sending");
            var flow = _flow;
            AccountResult result;
            try
            {
                result = _signIn
                    ? await flow.SignInAsync(method, user, pass, confirmedLoss: confirmed)
                    : await flow.LinkAsync(method, user, pass);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Account] {method} failed: {e}");
                result = new AccountResult(AccountStatus.Unavailable);
            }
            finally
            {
                _busy = false;
                if (_view != null) SetInteractable(true);
            }

            if (_view == null) return;

            switch (result.Status)
            {
                case AccountStatus.Ok:
                    Hide();
                    if (!_signIn && flow.FinishAfterLink) flow.Finish();
                    break;
                case AccountStatus.Offline:
                    // Không đổi gì; Thử lại chạy lại đúng bước này.
                    _view.CredError.text = "";
                    OnlineOverlay.ShowLost(() =>
                    {
                        OnlineOverlay.Hide();
                        _ = RunAsync(method, user, pass, confirmed);
                    });
                    break;
                case AccountStatus.Conflict:
                    Show(_view.Conflict);
                    _view.ConflictBody.text = UiText.Get("account.conflict_body");
                    break;
                case AccountStatus.Cancelled:
                    _view.CredError.text = "";
                    break;
                default:
                    var key = result.Status switch
                    {
                        AccountStatus.UsernameTaken => "account.err_taken",
                        AccountStatus.WeakPassword => "account.err_weak",
                        AccountStatus.WrongCredentials => "account.err_wrong",
                        _ => "account.err_other",
                    };
                    // Lỗi hiện ở chỗ người chơi đang nhìn: dòng lỗi của hộp tên + mật khẩu, hay dòng ghi chú của hộp chọn.
                    if (_view.Credential.gameObject.activeSelf) _view.CredError.text = UiText.Get(key);
                    else _view.ChooseNote.text = UiText.Get(key);
                    break;
            }
        }

        // Chuyển = đăng nhập bằng danh tính đã thuộc người khác (đã xác nhận mất tiến độ ở hộp này).
        private static async Task SwitchAsync()
        {
            if (_busy || _flow == null) return;
            _busy = true;
            SetInteractable(false);
            AccountResult result;
            try
            {
                result = await _flow.SignInAsync(_lastMethod, _lastUser, _lastPass, confirmedLoss: true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Account] switch failed: {e}");
                result = new AccountResult(AccountStatus.Unavailable);
            }
            finally
            {
                _busy = false;
                if (_view != null) SetInteractable(true);
            }

            if (_view == null) return;

            if (result.Ok) Hide();
            else if (result.Status == AccountStatus.Offline)
                OnlineOverlay.ShowLost(() =>
                {
                    OnlineOverlay.Hide();
                    _ = SwitchAsync();
                });
            else if (_lastMethod == AccountMethod.Itch)
            {
                SetItch(_view.ItchShort, ItchState.Error, "account.itch_err_failed");
                Show(_view.ItchShort.Root);
            }
            else
            {
                Show(_view.Choose);
                _view.ChooseNote.text = UiText.Get("account.err_other");
            }
        }

        private static void SetInteractable(bool value)
        {
            _view.Google.interactable = value;
            _view.UserPass.interactable = value;
            _view.CredAction.interactable = value;
            _view.ChooseCancel.interactable = value;
            _view.CredCancel.interactable = value;
            _view.ConfirmCancel.interactable = value;
            _view.ConflictCancel.interactable = value;
        }

        // Nạp prefab một lần; đổi scene hay test dọn mà object bị huỷ thì nạp lại (L-046).
        private static void Build()
        {
            if (_view != null) return;
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) throw new InvalidOperationException($"Missing Resources/{ResourcePath} prefab (Tools: AccountBoxesPrefabBuilder.Build).");

            var root = UnityEngine.Object.Instantiate(prefab);
            root.name = prefab.name;
            UnityEngine.Object.DontDestroyOnLoad(root);
            _view = root.GetComponent<AccountBoxesView>();
            _shown = false;
            _current = null;
            _userPassHome = ((RectTransform)_view.UserPass.transform).anchoredPosition;

            _view.Google.onClick.AddListener(OnGoogle);
            _view.UserPass.onClick.AddListener(OnUserPass);
            _view.ChooseCancel.onClick.AddListener(Cancel);
            _view.CredAction.onClick.AddListener(OnCredentialAction);
            _view.CredCancel.onClick.AddListener(Cancel);
            _view.ConfirmOk.onClick.AddListener(() => _ = RunAsync(_lastMethod, _lastUser, _lastPass, confirmed: true));
            _view.ConfirmCancel.onClick.AddListener(Cancel);
            _view.ConflictSwitch.onClick.AddListener(() => _ = SwitchAsync());
            _view.ConflictCancel.onClick.AddListener(Cancel);
            _view.ItchShort.Primary.onClick.AddListener(() => _ = RunItchAsync());
            _view.ItchShort.Cancel.onClick.AddListener(Cancel);
            _view.ItchPaste.Primary.onClick.AddListener(() => _ = RunItchAsync());
            _view.ItchPaste.Confirm.onClick.AddListener(OnItchConfirmCode);
            _view.ItchPaste.Cancel.onClick.AddListener(Cancel);
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                var rect = (RectTransform)button.transform;
                button.onClick.AddListener(() => PopupTween.Press(rect, _view.Tween));
            }
        }

        // ---- Hộp itch.io (D-021, spec 3.1 ảnh 2a-2d): Giới thiệu -> Chờ (ô dán sau PasteDelaySeconds) -> lỗi. Lỗi không đổi gì. ----
        private enum ItchState { Intro, Waiting, Verifying, Error }

        private static void ShowItch(AccountFlow flow, bool signIn)
        {
            Build();
            _flow = flow;
            _signIn = signIn;
            _itchRun++;
            SetItch(_view.ItchShort, ItchState.Intro, "");
            Show(_view.ItchShort.Root);
        }

        private static void SetItch(AccountBoxesView.ItchBox view, ItchState state, string noteKey)
        {
            view.Title.text = UiText.Get(state == ItchState.Waiting || state == ItchState.Verifying ? "account.itch_waiting_title" : "account.itch_title");
            view.Body.text = UiText.Get(state switch
            {
                ItchState.Waiting => "account.itch_waiting",
                ItchState.Verifying => "account.itch_verifying",
                _ => "account.itch_intro",
            });
            view.PrimaryLabel.text = UiText.Get(state == ItchState.Intro ? "account.itch_continue" : "account.itch_reopen");
            view.Note.text = string.IsNullOrEmpty(noteKey) ? "" : UiText.Get(noteKey);
        }

        // Mở cửa sổ ngay trong cú bấm (trình duyệt chỉ cho window.open khi có thao tác người dùng): không await gì trước AuthorizeAsync.
        private static async Task RunItchAsync()
        {
            if (_flow == null) return;
            var flow = _flow;
            flow.CancelItch();
            var run = ++_itchRun;
            SetItch(_view.ItchShort, ItchState.Waiting, "");
            Show(_view.ItchShort.Root);
            _ = ShowPasteLaterAsync(run);
            AccountResult result;
            try
            {
                result = await flow.LinkAsync(AccountMethod.Itch, "", "");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Account] itch failed: {e.GetType().Name}");
                result = new AccountResult(AccountStatus.Failed);
            }

            // Lượt cũ (Mở lại cửa sổ, Huỷ) hay hộp đã đóng: bỏ kết quả.
            if (run != _itchRun || !IsShown) return;
            _lastMethod = AccountMethod.Itch;
            switch (result.Status)
            {
                case AccountStatus.Ok:
                    Hide();
                    if (_signIn) flow.Finish();
                    break;
                case AccountStatus.Conflict:
                    Show(_view.Conflict);
                    _view.ConflictBody.text = UiText.Format("account.itch_conflict_body", result.Detail);
                    break;
                case AccountStatus.Offline:
                    SetItch(_view.ItchShort, ItchState.Error, "");
                    Show(_view.ItchShort.Root);
                    OnlineOverlay.ShowLost(() =>
                    {
                        OnlineOverlay.Hide();
                        _ = RunItchAsync();
                    });
                    break;
                default:
                    var key = result.Status switch
                    {
                        AccountStatus.Blocked => "account.itch_err_blocked",
                        AccountStatus.TimedOut => "account.itch_err_timeout",
                        AccountStatus.Cancelled => "account.itch_err_denied",
                        _ => "account.itch_err_failed",
                    };
                    SetItch(_view.ItchShort, ItchState.Error, key);
                    Show(_view.ItchShort.Root);
                    break;
            }
        }

        private static async Task ShowPasteLaterAsync(int run)
        {
            await Awaitable.WaitForSecondsAsync(PasteDelaySeconds);
            if (run != _itchRun || !IsShown || !_view.ItchShort.Root.gameObject.activeSelf) return;
            SetItch(_view.ItchPaste, ItchState.Waiting, "");
            _view.ItchPaste.Input.SetTextWithoutNotify("");
            Show(_view.ItchPaste.Root);
        }

        private static void OnItchConfirmCode()
        {
            var code = _view.ItchPaste.Input.text.Trim();
            if (code.Length == 0 || _flow == null) return;
            SetItch(_view.ItchPaste, ItchState.Verifying, "");
            _flow.SubmitItchCode(code);
        }
    }
}
