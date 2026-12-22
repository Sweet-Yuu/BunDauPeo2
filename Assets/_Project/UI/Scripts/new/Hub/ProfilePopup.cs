using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hộp Hồ sơ giữa màn (spec UI hub C 5.4, gacha-total-profile Việc 9): tên hiện dạng chữ, bút mở hộp con đổi tên (luật 30 ngày ở PlayerProfile.TryRename),
    // avatar chọn trong lưới nhân vật đã sở hữu (số cột theo bề rộng khung); hàng Link account + Gift code; ID người chơi + icon sao chép (Online 5.9).
    // Component nằm trên root của hộp nên IsOpen = root bật. Là hộp nổi (IHubOverlay): không đổi bố cục Lobby.
    public class ProfilePopup : MonoBehaviour, IHubOverlay
    {
        private const string RingName = "AvatarSelected_PH_136x136";
        private static float Pitch => UiTuning.Current.Layout.ProfilePitch;
        private static float CellSize => UiTuning.Current.Layout.ProfileCellSize;
        // Viền vàng của ô thò ra Pad px; khung cuộn nới đúng Pad px mỗi cạnh nên viền không bị cắt.
        private static float Pad => UiTuning.Current.Layout.ProfilePad;

        [SerializeField] private Text _nameText;
        [SerializeField] private Button _nameEditButton;
        // Hộp con đổi tên (con của root, tắt lúc đầu).
        [SerializeField] private GameObject _renameBox;
        [SerializeField] private InputField _renameInput;
        [SerializeField] private Text _renameInfo;
        [SerializeField] private Button _renameConfirm;
        [SerializeField] private Button _renameCancel;
        // TODO(user): chưa có luồng "mã quà" (GiftService chỉ có danh sách quà server); nút chỉ báo "Sắp có" tới khi user chọn luồng.
        [SerializeField] private Button _giftButton;
        // Viewport của khung avatar: rộng bao nhiêu thì chia bấy nhiêu cột.
        [SerializeField] private RectTransform _gridViewport;
        [SerializeField] private Text _status;
        [SerializeField] private AvatarView _bigAvatar;
        [SerializeField] private RectTransform _gridContent;
        [SerializeField] private Button _cellTemplate;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Text _idText;
        [SerializeField] private Button _copyButton;
        [SerializeField] private GameObject _copiedText;
        // Dòng Tài khoản (Online đợt 3, spec 8.3); không bắt buộc để scene dựng trước đợt 3 vẫn mở được.
        [SerializeField] private Text _accountText;
        [SerializeField] private Button _accountButton;


        private sealed class Cell
        {
            public Button Button;
            public AvatarView View;
            public GameObject Ring;
            public string Id = "";
        }

        private readonly List<Cell> _cells = new();
        private PlayerProfile _profile;
        private Roster _roster;
        private RestaurantService _service;
        private IGameServer _server;
        private IAccountService _account;
        private TweenCallback _hideCopied;
        private bool _wired;
        // Chỉ nhận cú kết thúc gõ khi hộp mở: InputField còn focus bắn onEndEdit lúc bị tắt (Close, nạp lại scene).
        private bool _open;

        public bool IsOpen => PopupMotion.IsShown(gameObject);

        public void Open()
        {
            if (!HasAllReferences()) return;

            Wire();
            PopupMotion.Open(gameObject);
            if (_profile == null || _roster == null) return;

            _open = true;
            _renameBox.SetActive(false);
            RefreshName();
            _status.text = "";
            // Đọc lại mỗi lần mở: Xoá tài khoản rồi vào lại là người chơi mới.
            _idText.text = UiText.Format("profile.player_id", PlayerId());
            DOTween.Kill(_copiedText);
            _copiedText.SetActive(false);
            RefreshAccount();
            RebuildGrid();
            _bigAvatar.Show(AvatarView.Current());
        }

        // Chữ gõ dở trong hộp đổi tên bị bỏ khi đóng (chỉ Xác nhận mới đổi tên và ghi mốc 30 ngày). Reset/đổi ngôn ngữ cũng đi đường này (HubNav.CloseOpenPages, L-035).
        public void Close()
        {
            if (!IsOpen) return;

            _open = false;
            _renameInput.DeactivateInputField();
            _renameBox.SetActive(false);
            PopupMotion.Close(gameObject);
        }

        // Root kéo giãn theo canvas: đổi tỉ lệ màn thì chia lại cột.
        private void OnRectTransformDimensionsChange()
        {
            if (_open && _roster != null && _gridContent != null) RebuildGrid();
        }

        // Panel che quán nên không sinh sự cố mới trong lúc hộp mở (như NotifyPopup; cờ nhiều chủ, L-015).
        private void OnEnable()
        {
            try
            {
                _profile = ServiceLocator.Get<PlayerProfile>();
                _roster = ServiceLocator.Get<Roster>();
                _server = ServiceLocator.Get<IGameServer>();
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(ProfilePopup)}: {e.Message}", this);
                _service = null;
            }

            // Không bắt buộc: test dựng Hồ sơ không đăng ký tài khoản thì dòng Tài khoản ẩn.
            try
            {
                _account = ServiceLocator.Get<IAccountService>();
                _account.Changed += RefreshAccount;
            }
            catch (InvalidOperationException)
            {
                _account = null;
            }
        }

        private void OnDisable()
        {
            _open = false;
            if (_account != null) _account.Changed -= RefreshAccount;
            _account = null;
            _service = null;
            _profile = null;
            _roster = null;
            _server = null;
        }

        private string PlayerId() => _server?.PlayerId ?? "";

        // shortcut: WebGL có thể không chép ra clipboard của trình duyệt qua systemCopyBuffer; nâng khi playtest WebGL thấy lỗi (kế hoạch Task 7).
        private void CopyId()
        {
            GUIUtility.systemCopyBuffer = PlayerId();
            _copiedText.SetActive(true);
            _hideCopied ??= () => _copiedText.SetActive(false);
            DOTween.Kill(_copiedText);
            DOVirtual.DelayedCall(UiTuning.Current.Toast.CopiedSeconds, _hideCopied)
                .SetUpdate(true).SetTarget(_copiedText).SetLink(_copiedText);
        }

        private bool HasAllReferences()
        {
            var ok = _nameText != null && _nameEditButton != null && _renameBox != null && _renameInput != null && _renameInfo != null
                     && _renameConfirm != null && _renameCancel != null && _giftButton != null && _gridViewport != null && _status != null && _bigAvatar != null && _gridContent != null && _cellTemplate != null && _closeButton != null
                     && _idText != null && _copyButton != null && _copiedText != null;
            if (!ok) Debug.LogError($"{nameof(ProfilePopup)}: references are not assigned.", this);
            return ok;
        }

        // Một lần, lúc mở lần đầu (root còn tắt tới lúc đó).
        private void Wire()
        {
            if (_wired) return;

            _wired = true;
            _nameEditButton.onClick.AddListener(OpenRename);
            _renameConfirm.onClick.AddListener(ConfirmRename);
            _renameCancel.onClick.AddListener(() => _renameBox.SetActive(false));
            _giftButton.onClick.AddListener(() => _status.text = UiText.Get("hub.coming_soon"));
            _closeButton.onClick.AddListener(Close);
            _copyButton.onClick.AddListener(CopyId);
            if (_accountButton != null) _accountButton.onClick.AddListener(OpenLink);
        }

        private void RefreshAccount()
        {
            if (_accountText == null || _accountButton == null) return;
            var show = _account != null;
            // Web: không có cách liên kết nào (D-021) nên chỉ còn dòng "Ẩn danh", không nút.
            var canLink = show && _account.Available.Count > 0;
            _accountText.gameObject.SetActive(show);
            _accountButton.gameObject.SetActive(canLink);
            _accountButton.interactable = canLink && !_account.IsLinked;
            if (!show) return;
            // Web (D-021): itch.io là cách duy nhất. Đã đăng nhập: "Tài khoản: itch.io · tên", không nút; chưa: dòng ẩn danh + nút.
            var itchOnly = _account.Available.Count == 1 && _account.Available[0] == AccountMethod.Itch;
            if (itchOnly || _account.ItchName != null)
            {
                AccountButtonLabel.Apply(_accountButton, _account);
                var linked = _account.ItchName != null;
                _accountButton.gameObject.SetActive(!linked && itchOnly);
                _accountText.text = UiText.Get("account.row") + ": " + (linked
                    ? (_account.ItchName == "itch.io" ? "itch.io" : UiText.Format("account.itch_linked", _account.ItchName))
                    : UiText.Get("account.web_anonymous"));
                return;
            }

            if (!canLink && !_account.IsLinked)
            {
                _accountText.text = UiText.Get("account.row") + ": " + UiText.Get("account.web_anonymous");
                return;
            }

            var state = _account.IsLinked ? UiText.Format("account.linked", string.Join(", ", _account.LinkedNames)) : UiText.Get("account.not_linked");
            _accountText.text = UiText.Get("account.row") + ": " + state;
        }

        // Liên kết: Conflict → hộp chuyển tài khoản; Chuyển → session bỏ, về Tiêu đề (không còn gì ở đây để cập nhật).
        private void OpenLink() =>
            AccountBoxes.ShowLink(AccountBoxes.NewFlow(() => SceneManager.LoadScene(TitleView.TitleScene), 
                _account, ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>()));

        private void RefreshName() => _nameText.text = PlayerNameRule.Display(_profile.Name);

        private void OpenRename()
        {
            if (_profile == null) return;

            ((Text)_renameInput.placeholder).text = PlayerNameRule.Display("");
            _renameInput.SetTextWithoutNotify(_profile.Name);
            RefreshRenameState();
            _renameBox.SetActive(true);
        }

        // Còn ngày chờ thì ô nhập và Xác nhận tắt, dòng báo "Còn N ngày"; không thì dòng báo luật.
        private void RefreshRenameState()
        {
            var days = _profile.NameDaysLeft;
            var open = days <= 0;
            _renameInput.interactable = open;
            _renameConfirm.interactable = open;
            _renameInfo.text = open ? UiText.Get("profile.rename_free") : UiText.Format("profile.rename_days", days);
        }

        private void ConfirmRename()
        {
            if (_profile == null) return;

            // Chuẩn hoá ở đây: luật 30 ngày ở GameSession chỉ cắt khoảng trắng hai đầu.
            var name = PlayerNameRule.Normalize(_renameInput.text);
            switch (_profile.TryRename(name))
            {
                case RenameResult.Empty:
                    _renameInfo.text = UiText.Get("profile.rename_empty");
                    return;
                case RenameResult.Locked:
                    RefreshRenameState();
                    return;
                case RenameResult.SaveFailed:
                    Report(false);
                    break;
                default:
                    Report(true);
                    break;
            }

            RefreshName();
            _renameBox.SetActive(false);
        }

        private void OnCellClicked(Cell cell)
        {
            if (_profile == null) return;

            Report(_profile.SetAvatar(cell.Id));
            Highlight(cell.Id);
            _bigAvatar.Show(AvatarView.Current());
        }

        // Lưu lỗi: giá trị mới vẫn nằm trong bộ nhớ, dòng báo cho người chơi biết (như cờ thanh quán).
        private void Report(bool saved) => _status.text = saved ? "" : UiText.Get("profile.not_saved");

        private void RebuildGrid()
        {
            var owned = _roster.GetOwned();
            var columns = ColumnsFor(_gridViewport.rect.width);
            for (var i = 0; i < owned.Count; i++)
            {
                if (i == _cells.Count) _cells.Add(NewCell());
                var cell = _cells[i];
                cell.Id = owned[i].Id;
                cell.View.Show(owned[i]);
                var rect = (RectTransform)cell.Button.transform;
                rect.anchoredPosition = new Vector2(Pad + i % columns * Pitch, -(Pad + i / columns * Pitch));
                cell.Button.gameObject.SetActive(true);
            }

            for (var i = owned.Count; i < _cells.Count; i++) _cells[i].Button.gameObject.SetActive(false);
            var rows = (owned.Count + columns - 1) / columns;
            _gridContent.sizeDelta = new Vector2(_gridContent.sizeDelta.x, rows == 0 ? 0f : Pad * 2 + (rows - 1) * Pitch + CellSize);
            Highlight(AvatarView.Current()?.Id);
        }

        // Số cột vừa bề rộng khung nhìn (đã trừ lề Pad hai bên); ít nhất 1.
        public static int ColumnsFor(float width) => Mathf.Max(1, Mathf.FloorToInt((width - Pad * 2f - CellSize) / Pitch) + 1);

        private Cell NewCell()
        {
            var button = Instantiate(_cellTemplate, _gridContent);
            button.name = _cellTemplate.name;
            var cell = new Cell { Button = button, View = button.GetComponent<AvatarView>(), Ring = button.transform.Find(RingName).gameObject };
            button.onClick.AddListener(() => OnCellClicked(cell));
            return cell;
        }

        private void Highlight(string selectedId)
        {
            foreach (var cell in _cells) cell.Ring.SetActive(!string.IsNullOrEmpty(selectedId) && cell.Id == selectedId);
        }
    }
}
