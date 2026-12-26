using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn của chế độ Xây (khung G, G2): 3 tab, danh sách thẻ, nút nổi trên món đang cầm, hộp hỏi trước khi xây. Luật nằm ở BuildMode;
    // lớp này cũng nhận cú kéo món đang cầm từ CafeCamera.
    public class BuildBar : MonoBehaviour, CafeCamera.IGrab
    {
        // Thanh danh sách che bấy nhiêu phần dưới màn hình (270/1080).
        public const float BarShare = 0.25f;

        [SerializeField] private GameObject _root;
        [SerializeField] private Button _doneButton;
        [SerializeField] private Button[] _tabs;
        [SerializeField] private RectTransform _cardList;
        [SerializeField] private BuildCardView _cardTemplate;
        [SerializeField] private Button _buyMore;
        [SerializeField] private GameObject _empty;
        [Header("Nút nổi")]
        [SerializeField] private RectTransform _controls;
        [SerializeField] private Button _okButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _rotateButton;
        [SerializeField] private Button _storeButton;
        [Header("Hỏi trước khi xây")]
        [SerializeField] private GameObject _askPanel;
        [SerializeField] private Text _askText;
        [SerializeField] private Button _askYes;
        [SerializeField] private Button _askNo;
        [SerializeField] private Text _message;
        [Header("Ngoài màn này")]
        [SerializeField] private CanvasGroup[] _hud;
        [SerializeField] private FurnitureShopPanel _shop;
        [SerializeField] private CafeCamera _camera;

        private readonly List<BuildCardView> _cards = new();
        private CafeConfig _config;
        private RestaurantService _old;
        private PlayerLevelService _player;
        private Vector2 _grabOffset;

        public BuildMode Mode { get; private set; }
        public bool IsOpen { get; private set; }
        // Khung hình của món đang cầm, để biết ngón tay có đặt trúng nó không và nút nổi ở đâu. CafeView đặt sau mỗi lần vẽ.
        public Bounds HeldBounds { get; set; }

        // Mở, đóng hoặc bản nháp đổi: CafeView vẽ lại sân.
        public event Action Changed;

        public void Prepare(CafeService cafe, CafeConfig config, RestaurantService old)
        {
            _config = config;
            _old = old;
            ServiceLocator.TryGet(out _player);
            Mode = new BuildMode(cafe, config, old.Config.Furniture);
            Mode.Changed += Refresh;
            _doneButton.onClick.AddListener(Close);
            for (var i = 0; i < _tabs.Length; i++)
            {
                var tab = (BuildTab)i;
                _tabs[i].onClick.AddListener(() => Mode.ShowTab(tab));
            }

            _okButton.onClick.AddListener(() => Mode.Confirm());
            _askYes.onClick.AddListener(() => Mode.Confirm());
            _cancelButton.onClick.AddListener(Mode.Cancel);
            _askNo.onClick.AddListener(Mode.Cancel);
            _rotateButton.onClick.AddListener(Mode.Rotate);
            _storeButton.onClick.AddListener(Mode.Store);
            _buyMore.onClick.AddListener(OpenShop);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            _root.SetActive(true);
            HideHud(true);
            _camera.Grabber = this;
            _camera.BottomInset = BarShare;
            _old.Furniture.Changed += Refresh;
            Mode.Open();
        }

        public void Close()
        {
            if (!IsOpen || Mode.Sending) return;
            _old.Furniture.Changed -= Refresh;
            _camera.Grabber = null;
            _camera.BottomInset = 0f;
            IsOpen = false;
            Mode.Cancel();
            Mode.Cancel();
            _shop.Close();
            HideHud(false);
            _root.SetActive(false);
            Changed.SafeInvoke();
        }

        private void HideHud(bool hide)
        {
            foreach (var group in _hud)
            {
                group.alpha = hide ? 0f : 1f;
                group.interactable = group.blocksRaycasts = !hide;
            }
        }

        private void OpenShop() =>
            _shop.OpenFor(Mode.Tab == BuildTab.Yard ? FurniturePlace.Yard : FurniturePlace.Indoor, Pick);

        // Món mới hiện ở chỗ trống gần giữa phần sân đang nhìn thấy.
        private void Pick(string id)
        {
            if (!IsOpen) return;
            Mode.Focus = CafeLayout.ToCell(_camera.Camera.ViewportToWorldPoint(new Vector3(0.5f, (1f + BarShare) * 0.5f))) - CafeLayout.OriginOf(Mode.Area);
            Mode.Pick(id);
        }

        public bool InView(Vector2 world)
        {
            var point = _camera.Camera.WorldToViewportPoint(world);
            return point.x is > 0.1f and < 0.9f && point.y > BarShare + 0.05f && point.y < 0.85f;
        }

        // Rời scene lúc đang xây: bản nháp bỏ, không để dịch vụ gọi vào màn đã huỷ.
        private void OnDisable()
        {
            if (!IsOpen) return;
            _old.Furniture.Changed -= Refresh;
            IsOpen = false;
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            var palette = UiPalette.Current.Cafe;
            for (var i = 0; i < _tabs.Length; i++) _tabs[i].targetGraphic.color = i == (int)Mode.Tab ? palette.Selected : palette.Unselected;

            var cards = Mode.Cards();
            while (_cards.Count < cards.Count) _cards.Add(NewCard());
            for (var i = 0; i < _cards.Count; i++)
            {
                _cards[i].gameObject.SetActive(i < cards.Count);
                if (i < cards.Count) Bind(_cards[i], cards[i]);
            }

            var decor = Mode.Tab != BuildTab.Buildings;
            _buyMore.gameObject.SetActive(decor);
            _buyMore.transform.SetAsLastSibling();
            _empty.SetActive(!decor && cards.Count == 0);

            _okButton.interactable = Mode.Valid && !Mode.Sending;
            _cancelButton.interactable = !Mode.Sending;
            _rotateButton.gameObject.SetActive(Mode.CanRotate);
            _storeButton.gameObject.SetActive(Mode.CanStore);
            _askPanel.SetActive(Mode.Asking);
            if (Mode.Asking) _askText.text = AskLine(_config.Building(Mode.HeldBuilding));
            _message.text = Mode.Refused is { } code && code is not (CommandCode.Ok or CommandCode.AlreadyDone) ? CafeViewText.ErrorLine(code) : Mode.SaveFailed ? UiText.Get("furniture.msg_unsaved") : "";
            Changed.SafeInvoke();
            PlaceControls();
        }

        private static string AskLine(BuildingDefinition building)
        {
            var first = building.Levels[0];
            return UiText.Format("cafe.build_ask", building.DisplayName, CafeViewText.Number(first.Coin), CafeViewText.Duration(first.Seconds));
        }

        private BuildCardView NewCard()
        {
            var card = Instantiate(_cardTemplate, _cardList);
            card.Button.onClick.AddListener(() => Pick(card.Id));
            return card;
        }

        private void Bind(BuildCardView card, BuildCard data)
        {
            var held = Mode.HeldBuilding == data.Id || Mode.HeldIndex < 0 && Mode.HeldDecor != null && Mode.HeldDecor.Id == data.Id;
            var building = _config.Building(data.Id);
            if (building != null)
            {
                var first = building.Levels[0];
                var locked = _player != null && _player.Level < first.PlayerLevel;
                card.Show(data.Id, building.ImageOf(1), building.DisplayName,
                    locked ? UiText.Format("cafe.need_level", first.PlayerLevel)
                        : UiText.Format("cafe.build_cost", CafeViewText.Number(first.Coin), CafeViewText.Duration(first.Seconds)), held, locked);
            }
            else if (_old.Config.Furniture.TryGet(data.Id, out var decor)) card.Show(data.Id, decor.Picture, decor.DisplayName, "×" + data.Count, held);
        }

        // Nút nổi bám món đang cầm, không trôi ra ngoài màn hay xuống dưới thanh danh sách.
        private void PlaceControls()
        {
            _controls.gameObject.SetActive(Mode.Holding && !Mode.Asking);
            if (!Mode.Holding) return;
            var top = _camera.Camera.WorldToViewportPoint(new Vector3(HeldBounds.center.x, HeldBounds.max.y, 0f));
            _controls.anchorMin = _controls.anchorMax = new Vector2(Mathf.Clamp(top.x, 0.2f, 0.8f), Mathf.Clamp(top.y, BarShare + 0.03f, 0.86f));
            _controls.anchoredPosition = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (IsOpen && Mode.Holding) PlaceControls();
        }

        bool CafeCamera.IGrab.Grab(Vector2 world)
        {
            if (!Mode.Holding || Mode.Asking || Mode.Sending) return false;
            var cell = CafeLayout.ToCell(world) - CafeLayout.OriginOf(Mode.Area);
            var bounds = HeldBounds;
            if (!Mode.Cells.Contains(cell) && (world.x < bounds.min.x || world.x > bounds.max.x || world.y < bounds.min.y || world.y > bounds.max.y)) return false;
            _grabOffset = CafeLayout.ToCells(world) - (Vector2)(CafeLayout.OriginOf(Mode.Area) + Mode.Cells.position);
            return true;
        }

        void CafeCamera.IGrab.Move(Vector2 world) =>
            Mode.Drag(Vector2Int.RoundToInt(CafeLayout.ToCells(world) - _grabOffset) - CafeLayout.OriginOf(Mode.Area));
    }
}
