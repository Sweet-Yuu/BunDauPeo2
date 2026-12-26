using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Thanh dưới của Lobby (spec UI hub 5.3): 6 ô, 3 panel kín màn, Menu. Quán vẫn chạy bên dưới nên RestaurantView không tắt;
    // panel hay Menu mở thì đồng hồ sự cố dừng. Luật chọn ô nằm ở HubNavState.
    public class HubNav : MonoBehaviour
    {
        public const string SceneName = "Restaurant";
        // Dùng chung cho builder và test: không nút nào của game được lọt vào dải 0–BarHeight px của khung 1920×1080.
        public static float BarHeight => UiTuning.Current.Layout.NavBarHeight;

        // Thứ tự đúng HubTab.
        [SerializeField] private Button[] _tabButtons;
        [SerializeField] private GameObject _bar;
        [SerializeField] private GameObject _charactersPanel;
        [SerializeField] private GameObject _stagesPanel;
        // Panel Cốt truyện (Phiên 5c); tuỳ chọn để HubNav dựng tay trong test cũ vẫn chạy.
        [SerializeField] private GameObject _storyPanel;
        [SerializeField] private GameObject _gachaPanel;
        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private GameObject _comingSoonToast;
        // Dòng báo cách mở của nút chưa mở (GateButton); tuỳ chọn để HubNav dựng tay trong test vẫn chạy.
        [SerializeField] private GameObject _lockedToast;
        [SerializeField] private Text _lockedToastText;
        // Mỗi phần tử cài IHubPage; bấm ô khác thì trang đang mở đóng qua Close().
        [SerializeField] private MonoBehaviour[] _pages;
        // HUD của Lobby (spec UI hub B 5.1): chỉ bật khi ResourceBarRule.IsLobbyLayout. Ba trường dưới tuỳ chọn để HubNav dựng tay trong test vẫn chạy.
        [SerializeField] private GameObject _lobbyHud;
        // Shop: bấm ra dòng "Sắp có". Banner Gacha: bấm mở ô Gacha. Avatar: bấm mở Hồ sơ (ProfilePopup nằm trong _pages), tuỳ chọn.
        [SerializeField] private Button[] _comingSoonButtons;
        [SerializeField] private Button _bannerButton;
        [SerializeField] private Button _profileButton;
        // Bản đồ (trang con của Chọn chế độ), tuỳ chọn: ô chờ có stageMap thì Awake mở nó.
        [SerializeField] private StageMapView _stageMap;
        // Nút Thông báo, tuỳ chọn: ẩn cùng thanh dưới (Gacha lúc cutscene, lộ, tổng).
        [SerializeField] private GameObject _notifyButton;

        private readonly HashSet<object> _barHiders = new();
        private readonly List<IHubPage> _openPages = new();
        private RestaurantService _service;
        private TweenCallback _hideToast;
        private TweenCallback _hideLockedToast;

        public HubNavState State { get; private set; } = new HubNavState();

        // Thanh dưới đang bị ẩn (Gacha lúc cutscene, lộ, tổng); thanh tài nguyên ẩn theo.
        public bool BarHidden => _barHiders.Count > 0;

        public bool AnyPageOpen
        {
            get
            {
                if (_pages == null) return false;
                // Vòng lặp thường, không LINQ: HubNav.Update gọi mỗi khung.
                for (var i = 0; i < _pages.Length; i++)
                    if (_pages[i] is IHubPage page && page.IsOpen && page is not IHubOverlay) return true;
                return false;
            }
        }

        public static bool CoversBar(IEnumerable<IHubPage> pages) => pages.Any(p => p.IsOpen && p is IHubFullScreen);

        private bool FullPageOpen
        {
            get
            {
                if (_pages == null) return false;
                // Vòng lặp thường, không LINQ: gọi mỗi khung.
                for (var i = 0; i < _pages.Length; i++)
                    if (_pages[i] is IHubFullScreen page && page.IsOpen) return true;
                return false;
            }
        }

        private void ApplyBar()
        {
            // Rời scene thì _bar có thể đã bị huỷ trước OnDisable của người gọi.
            if (_bar == null) return;
            var show = _barHiders.Count == 0 && !FullPageOpen;
            if (_bar.activeSelf != show) _bar.SetActive(show);
            if (_notifyButton != null && _notifyButton.activeSelf != show) _notifyButton.SetActive(show);
        }

        // Trang đang mở quyết định bố cục và đồng hồ quán; hộp nổi (IHubOverlay) không tính.
        public static IEnumerable<IHubPage> LayoutPages(IEnumerable<IHubPage> pages) => pages.Where(p => p.IsOpen && p is not IHubOverlay);

        // Các trang đang mở. Trả về cùng một danh sách dùng lại mỗi lần gọi: đọc ngay, đừng giữ.
        public IEnumerable<IHubPage> OpenPages
        {
            get
            {
                _openPages.Clear();
                if (_pages == null) return _openPages;
                for (var i = 0; i < _pages.Length; i++)
                    if (_pages[i] is IHubPage page && page.IsOpen && page is not IHubOverlay) _openPages.Add(page);
                return _openPages;
            }
        }

        // Gọi trước LoadScene("Restaurant"): Awake của lần nạp sau mở đúng ô (và Menu) rồi xoá.
        public static void OpenOnNextLoad(HubTab tab, bool menu, bool stageMap = false, string focusStageId = null) =>
            HubPending.Set(tab, menu, stageMap, focusStageId);

        private void Awake()
        {
            if (!HasAllReferences()) return;

            if (HubPending.TryTake(out var tab, out var menu, out var stageMap, out var focusStageId)) State = HubNavState.FromPending(tab, menu);
            ApplyPanels();
            // FromPending có thể đổi tab về Quán (tab hỏng): cờ chỉ có nghĩa khi đang ở Màn chơi.
            if (stageMap && State.Current == HubTab.Stages && _stageMap != null)
            {
                _stageMap.Open(focusStageId);
                ApplyLobbyHud();
                switch (HubFocus.TakeStage())
                {
                    case StageOpen.Info: _stageMap.OpenInfo(focusStageId); break;
                    case StageOpen.Formation: _stageMap.OpenFormation(focusStageId); break;
                }
            }

            // Mèo cần mở chi tiết do CharactersView lấy lúc bật panel; ô chờ không phải Nhân vật thì bỏ để lần sau không mở nhầm.
            if (State.Current != HubTab.Characters) HubFocus.TakeCharacter(out _, out _);
        }

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                // Mở không qua Boot: thanh vẫn chạy, chỉ không dừng được đồng hồ sự cố.
                Debug.LogError($"{nameof(HubNav)}: {e.Message}", this);
                _service = null;
            }

            for (var i = 0; i < _tabButtons.Length; i++)
            {
                var tab = (HubTab)i;
                _tabButtons[i].onClick.AddListener(() => Select(tab));
            }

            if (_comingSoonButtons != null)
                foreach (var button in _comingSoonButtons)
                    if (button != null) button.onClick.AddListener(ShowComingSoon);
            if (_bannerButton != null) _bannerButton.onClick.AddListener(OpenGacha);
            if (_profileButton != null) _profileButton.onClick.AddListener(OpenProfile);

            Refresh();
        }

        private void OnDisable()
        {
            if (_tabButtons != null)
                foreach (var button in _tabButtons)
                    if (button != null) button.onClick.RemoveAllListeners();
            if (_comingSoonButtons != null)
                foreach (var button in _comingSoonButtons)
                    if (button != null) button.onClick.RemoveListener(ShowComingSoon);
            if (_bannerButton != null) _bannerButton.onClick.RemoveListener(OpenGacha);
            if (_profileButton != null) _profileButton.onClick.RemoveListener(OpenProfile);
            // Rời scene (vào trận) thì trả chủ dừng, để sự cố của lần sau không kẹt.
            _service = null;
        }

        private void Update()
        {
            // Trang của quán mở từ nút trong thanh quán nên không có event: xét lại mỗi khung (rẻ).
            ApplyLobbyHud();
            ApplyBar();
        }

        private bool HasAllReferences()
        {
            var tabs = _tabButtons != null && _tabButtons.Length == Enum.GetValues(typeof(HubTab)).Length && Array.TrueForAll(_tabButtons, b => b != null);
            var pages = _pages != null && Array.TrueForAll(_pages, p => p is IHubPage);
            var ok = tabs && pages && _bar != null && _charactersPanel != null && _stagesPanel != null && _gachaPanel != null && _menuPanel != null
                     && _comingSoonToast != null;
            if (!ok)
                Debug.LogError($"{nameof(HubNav)}: references are not assigned (tabs {tabs}, pages implementing {nameof(IHubPage)} {pages}, " +
                               $"bar {_bar != null}, panels {_charactersPanel != null}/{_stagesPanel != null}/{_gachaPanel != null}/{_menuPanel != null}, toast {_comingSoonToast != null}).", this);
            return ok;
        }

        public void Select(HubTab tab)
        {
            switch (State.Select(tab))
            {
                case HubNavResult.Changed:
                    CloseOpenPages();
                    ApplyPanels();
                    break;
                case HubNavResult.MenuOpened:
                    ApplyPanels();
                    break;
                case HubNavResult.ComingSoon:
                    ShowComingSoon();
                    return;
            }

            Refresh();
        }

        // Dòng "Sắp có" tự tắt sau vài giây; dùng chung cho thẻ Sự kiện, avatar, Shop và các nút + của thanh tài nguyên.
        public void ShowComingSoon()
        {
            if (_lockedToast != null) _lockedToast.SetActive(false);
            ShowToast(_comingSoonToast, _hideToast ??= () => _comingSoonToast.SetActive(false));
        }

        public void ShowHint(string text)
        {
            if (_lockedToast == null || _lockedToastText == null) return;
            _comingSoonToast.SetActive(false);
            _lockedToastText.text = text;
            ShowToast(_lockedToast, _hideLockedToast ??= () => _lockedToast.SetActive(false));
        }

        private static void ShowToast(GameObject toast, TweenCallback hide)
        {
            toast.SetActive(true);
            DOTween.Kill(toast);
            DOVirtual.DelayedCall(UiTuning.Current.Toast.ComingSoonSeconds, hide).SetUpdate(true).SetTarget(toast).SetLink(toast);
        }

        private void OpenGacha() => Select(HubTab.Gacha);

        private void OpenProfile() => _pages.OfType<ProfilePopup>().FirstOrDefault()?.Open();

        // Nút Đóng của Menu.
        public void CloseMenu()
        {
            State.CloseMenu();
            ApplyPanels();
            Refresh();
        }

        // Thanh ẩn khi còn ít nhất một chủ (Gacha ẩn lúc cutscene, lộ, tổng). Gọi lặp lại cùng chủ không lệch.
        public void SetBarHidden(object owner, bool hidden)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (hidden) _barHiders.Add(owner);
            else _barHiders.Remove(owner);
            ApplyBar();
        }

        // Bấm ô khác: trang kín màn đang mở đóng qua đúng đường nút Quay lại của nó (trả SetSpawnBlocked...).
        public static void ClosePages(IEnumerable<IHubPage> pages)
        {
            foreach (var page in pages)
                if (page.IsOpen) page.Close();
        }

        public void CloseOpenPages() => ClosePages(_pages.OfType<IHubPage>());

        private void ApplyPanels()
        {
            _charactersPanel.SetActive(State.Current == HubTab.Characters);
            _stagesPanel.SetActive(State.Current == HubTab.Stages);
            if (_storyPanel != null) _storyPanel.SetActive(State.Current == HubTab.Story);
            _gachaPanel.SetActive(State.Current == HubTab.Gacha);
            _menuPanel.SetActive(State.MenuOpen);
            ApplyLobbyHud();
            ApplyBar();
        }

        private void ApplyLobbyHud()
        {
            if (_lobbyHud == null) return;

            var lobby = ResourceBarRule.IsLobbyLayout(State.Current, State.MenuOpen, AnyPageOpen);
            if (_lobbyHud.activeSelf != lobby) _lobbyHud.SetActive(lobby);
        }

        // Màu từng ô tab do ảnh nút tự có (user chốt 2026-12-20): không tô lại Graphic.
        private void Refresh()
        {
        }
    }
}
