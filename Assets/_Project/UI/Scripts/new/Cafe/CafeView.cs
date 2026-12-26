using System;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn quán mới (spec Quán 5.4): bật tắt cả màn theo công tắc DEV, chạy khách, đổi tầng, vẽ lại sân theo chế độ Xây, nối chạm sân với popup.
    // shortcut: công tắc chỉ sống tới khi thoát Play, bỏ cùng màn cũ ở Task 15.
    public class CafeView : MonoBehaviour
    {
        // Khung đứng hình không được làm khách nhảy một đoạn dài.
        private const float MaxDelta = 0.5f;
        // Biển "Hết món" nằm trên quầy, bong bóng của quầy cao bấy nhiêu đơn vị thế giới.
        private const float SoldOutRise = 1.6f;
        // Chạm vào phần cao của cầu thang cũng tính là chạm cầu thang.
        private const float StairsRise = 0.6f;
        // Cột nút tròn bên phải: cách mép 25, rộng 110, chừa thêm 10.
        private const float ButtonColumn = 145f;

        [SerializeField] private GameObject _world;
        [SerializeField] private GameObject _hud;
        [SerializeField] private GameObject _buildLayer;
        [SerializeField] private CafeCamera _camera;
        // Mọi thứ của màn cũ phải ẩn khi quán mới bật.
        [SerializeField] private GameObject[] _oldScreen;
        [Header("Thế giới")]
        [SerializeField] private BuildingView[] _buildings;
        [SerializeField] private CafeCrowd _crowd;
        [SerializeField] private DecorLayer _decor;
        [SerializeField] private BuildOverlay _overlay;
        // Chỉ thuộc tầng 1 và sân: ẩn khi xem tầng 2.
        [SerializeField] private GameObject[] _firstFloorOnly;
        [SerializeField] private GameObject[] _secondFloorOnly;
        [Header("HUD")]
        [SerializeField] private Text[] _gainTexts;
        [SerializeField] private Button _soldOut;
        [SerializeField] private Button _hotButton;
        [SerializeField] private Button _buildButton;
        [SerializeField] private TrendBoard _board;
        [SerializeField] private CafeDots _dots;
        [SerializeField] private FloorSwitch _floors;
        [SerializeField] private BuildBar _build;
        [Header("Popup")]
        [SerializeField] private BuildingPopup _buildingPopup;
        [SerializeField] private KitchenPopup _kitchenPopup;
        [SerializeField] private TrendPopup _trendPopup;
        [SerializeField] private FishingScreen _fishing;
        [SerializeField] private FishSellPopup _fishSell;
        [SerializeField] private GuestQuestPopup _guestPopup;

        private static readonly Func<bool> NoOldGuests = () => true;
        private static Func<bool> _oldArrivals;

        public static bool NewCafe { get; private set; }
        private static event Action Switched;

        private readonly bool[] _blocked = new bool[CafeLayout.FloorSize * CafeLayout.FloorSize];
        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;
        private RestaurantService _old;
        private GuestVisits _visits;
        private CustomerFlow _flow;
        private Func<string, bool> _sell;
        private bool[] _oldActive;
        private TweenCallback[] _hideGain;
        private bool _on;
        private bool _secondFloor;
        private float _second;
        private int _nextGain;
        private Vector3 _bubbleCamera;
        private Vector2 _bubbleView;
        // Món vừa cầm trong chế độ Xây, để camera chỉ đưa tới một lần.
        private string _heldBuilding = "";
        private FurnitureDefinition _heldDecor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            NewCafe = false;
            Switched = null;
            _oldArrivals = null;
        }

        // Công tắc "Quán mới" ở bảng DEV.
        public static void SetNewCafe(bool on)
        {
            NewCafe = on;
            Switched.SafeInvoke();
        }

        public static BuildingState KitchenOf(CafeService cafe)
        {
            var data = cafe.Data.Buildings.Find(b => b.Kind == (int)BuildingKind.Kitchen);
            return data == null ? null : cafe.Building(data.Id);
        }

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config) || !ServiceLocator.TryGet(out _old) || !ServiceLocator.TryGet(out _visits))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            if (_flow == null) Prepare();
            Switched += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            Switched -= Apply;
            if (_on) Hook(false);
            _on = false;
            _cafe = null;
        }

        private void Prepare()
        {
            _flow = new CustomerFlow(_config, new System.Random());
            _flow.Bought += OnBought;
            _sell = dish => _cafe.Sales.TrySell(dish);
            _crowd.Prepare(_config);
            _hideGain = Array.ConvertAll(_gainTexts, text => (TweenCallback)(() => text.gameObject.SetActive(false)));
            foreach (var building in _buildings)
            {
                var view = building;
                view.Bubble.onClick.AddListener(() => TapBubble(view));
            }

            _hotButton.onClick.AddListener(OpenHot);
            _board.Button.onClick.AddListener(OpenHot);
            _soldOut.onClick.AddListener(() => OpenKitchen(""));
            _kitchenPopup.UpgradeRequested += id => _buildingPopup.Open(id);
            _trendPopup.CookRequested += OpenKitchen;
            _build.Prepare(_cafe, _config, _old);
            _build.Changed += OnBuildChanged;
            _buildButton.onClick.AddListener(OpenBuild);
            _floors.Picked += PickArea;
        }

        private void Apply()
        {
            if (_on == NewCafe) return;
            _on = NewCafe;
            if (_on)
            {
                _oldActive = Array.ConvertAll(_oldScreen, o => o.activeSelf);
                foreach (var part in _oldScreen) part.SetActive(false);
                _world.SetActive(true);
                _hud.SetActive(true);
                _buildLayer.SetActive(true);
                _camera.gameObject.SetActive(true);
                Hook(true);
                BlockOldGuests(true);
                Show();
                return;
            }

            _build.Close();
            Hook(false);
            BlockOldGuests(false);
            _buildingPopup.Close();
            _kitchenPopup.Close();
            _trendPopup.Close();
            _fishing.Close();
            _fishSell.Close();
            _guestPopup.Close();
            _camera.gameObject.SetActive(false);
            _buildLayer.SetActive(false);
            _hud.SetActive(false);
            _world.SetActive(false);
            for (var i = 0; i < _oldScreen.Length; i++) _oldScreen[i].SetActive(_oldActive[i]);
        }

        private void Hook(bool on)
        {
            if (on)
            {
                _cafe.Changed += Refresh;
                _camera.Tapped += Tap;
            }
            else
            {
                _cafe.Changed -= Refresh;
                _camera.Tapped -= Tap;
            }
        }

        // Quán cũ vẫn chạy ngầm ở service; không cho khách mới vào thì nó không kiếm Coin song song với quán mới.
        private void BlockOldGuests(bool block)
        {
            var simulation = _old.Simulation;
            if (simulation == null) return;
            if (block && simulation.ArrivalHook != NoOldGuests)
            {
                _oldArrivals = simulation.ArrivalHook;
                simulation.ArrivalHook = NoOldGuests;
            }
            else if (!block && simulation.ArrivalHook == NoOldGuests) simulation.ArrivalHook = _oldArrivals;
        }

        private void Show()
        {
            _flow.Clear();
            _crowd.Clear();
            foreach (var text in _gainTexts) text.gameObject.SetActive(false);
            SetFloor(false);
            Redraw();
            _floors.Show(CafeArea.Floor1, false);
            _second = 0f;
            _cafe.Tick();
        }

        private void ShowFloor(bool second)
        {
            SetFloor(second);
            _floors.Show(second ? CafeArea.Floor2 : CafeArea.Floor1, false);
            _camera.FocusOn(CafeCamera.Home);
            Redraw();
        }

        private void SetFloor(bool second)
        {
            _secondFloor = second;
            foreach (var part in _firstFloorOnly) part.SetActive(!second);
            foreach (var part in _secondFloorOnly) part.SetActive(second);
        }

        // Bố cục hoặc bản nháp của chế độ Xây đổi: đặt lại công trình, đồ trang trí, lưới, đường đi của khách.
        private void Redraw()
        {
            var home = _cafe.Home;
            var catalog = _old.Config.Furniture;
            var mode = _build.IsOpen ? _build.Mode : null;
            foreach (var building in _buildings)
            {
                var held = mode != null && mode.HeldBuilding == building.Id;
                building.Preview = held;
                if (held) building.PlaceAt(mode.Cells.position);
                else if (_cafe.Building(building.Id) != null) building.PlaceAt(CafeLayout.SpotOf(home, _config.Building(building.Id), catalog));
                building.Refresh(_cafe, _items);
                if (held) _build.HeldBounds = building.Bounds;
            }

            _decor.Show(home, catalog, _secondFloor, mode);
            if (_decor.Held != null) _build.HeldBounds = _decor.Held.bounds;
            _overlay.gameObject.SetActive(mode != null);
            if (mode != null) _overlay.Show(mode);
            CafeLayout.FillBlocked(home, catalog, _blocked);
            _crowd.Arrange(home, catalog, _decor);
            _bubbleView = Vector2.zero;
        }

        // ---------- chế độ Xây ----------

        private void OpenBuild()
        {
            if (_secondFloor) ShowFloor(false);
            _build.Open();
        }

        private void OnBuildChanged()
        {
            if (!_on) return;
            // Xong: về lại màn quán, vẫn ở tầng đang xem.
            if (!_build.IsOpen)
            {
                _heldBuilding = "";
                _heldDecor = null;
                _floors.Show(_secondFloor ? CafeArea.Floor2 : CafeArea.Floor1, false);
                Redraw();
                Refresh();
                return;
            }

            var mode = _build.Mode;
            var second = mode.Area == CafeArea.Floor2;
            if (second != _secondFloor)
            {
                SetFloor(second);
                _camera.FocusOn(CafeCamera.Home);
            }

            _floors.Show(mode.Area, true);
            Redraw();
            if (mode.HeldBuilding == _heldBuilding && mode.HeldDecor == _heldDecor) return;
            _heldBuilding = mode.HeldBuilding;
            _heldDecor = mode.HeldDecor;
            if (mode.Holding && !_build.InView(_build.HeldBounds.center)) _camera.FocusOn(_build.HeldBounds.center);
        }

        private void PickArea(CafeArea area)
        {
            if (!_build.IsOpen) ShowFloor(area == CafeArea.Floor2);
            else if (!_build.Mode.Sending) _build.Mode.ShowArea(area);
        }

        // Đang cầm một món thì chạm chỗ khác không đổi gì: phải bấm ✔ hoặc ✕ trước.
        private void TapInBuild(Vector2 world)
        {
            var mode = _build.Mode;
            if (mode.Holding || mode.Sending) return;
            var index = _decor.Hit(world, _cafe.Home, _old.Config.Furniture);
            if (index >= 0)
            {
                if (FeatureGate.LockedHint(FeatureRules.Decor) != "") return;
                var area = (CafeArea)_cafe.Home.Placed[index].Area;
                if (area != mode.Area) mode.ShowArea(area);
                mode.Select(index);
                return;
            }

            var building = _secondFloor ? null : BuildingAt(world);
            if (building == null) return;
            if (mode.Area != CafeArea.Yard) mode.ShowTab(BuildTab.Buildings);
            mode.SelectBuilding(building.Id);
        }

        // ---------- mỗi khung ----------

        private void Update()
        {
            if (!_on) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, MaxDelta);
            _second += dt;
            if (_second >= 1f)
            {
                _second -= 1f;
                _cafe.Tick();
            }

            _flow.Tick(dt, _blocked, _sell, _cafe.OnCounter);
            if (!_secondFloor) _crowd.Draw(_flow.Customers, dt, Time.time);
        }

        private void LateUpdate()
        {
            if (_on && !_secondFloor) MoveBubbles();
        }

        // Bong bóng là UI bám điểm trên sân: chỉ dời khi camera đổi, để Canvas không vẽ lại mỗi khung.
        private void MoveBubbles()
        {
            var camera = _camera.Camera;
            var view = new Vector2(camera.orthographicSize, camera.aspect);
            if (camera.transform.position == _bubbleCamera && view == _bubbleView) return;
            _bubbleCamera = camera.transform.position;
            _bubbleView = view;
            foreach (var building in _buildings) Pin((RectTransform)building.Bubble.transform, building.BubblePoint);
            var counter = CafeLayout.Counter;
            Pin((RectTransform)_soldOut.transform, CafeLayout.FloorToWorld(counter.center - Vector2.one * 0.5f) + Vector2.up * SoldOutRise);
        }

        // Neo theo tỉ lệ khung nhìn (CafeHud phủ kín màn) nên đúng ở mọi cỡ Canvas.
        private void Pin(RectTransform rect, Vector3 world)
        {
            var viewport = _camera.Camera.WorldToViewportPoint(world);
            viewport.x = BesideButtons(viewport.x, ((RectTransform)rect.parent).rect.width, rect.rect.width);
            PinAt(rect, viewport);
        }

        // Bong bóng còn trên màn thì không nằm dưới cột nút bên phải; công trình đã ra khỏi màn thì để nó đi theo.
        public static float BesideButtons(float x, float screenWidth, float width) =>
            x > 1f || screenWidth <= 0f ? x : Mathf.Min(x, 1f - (ButtonColumn + width * 0.5f) / screenWidth);

        private static void PinAt(RectTransform rect, Vector2 viewport)
        {
            rect.anchorMin = rect.anchorMax = viewport;
            rect.anchoredPosition = Vector2.zero;
        }

        // Mỗi giây và mỗi khi state đổi.
        private void Refresh()
        {
            foreach (var building in _buildings) building.Refresh(_cafe, _items);
            for (var i = 0; i < _visits.Guests.Count; i++)
            {
                var guest = _visits.Guests[i];
                _crowd.ShowGuest(i, _visits.IsHere(guest), _visits.HasMark(guest), _visits.HiddenReady(guest));
            }

            var soldOut = _cafe.OnCounter.Count == 0 && KitchenOf(_cafe) is { Level: > 0 };
            if (_soldOut.gameObject.activeSelf != soldOut) _soldOut.gameObject.SetActive(soldOut);
            _dots.Refresh(_cafe);
            // Công trình vừa hiện hoặc đổi hình: đặt lại bong bóng.
            _bubbleView = Vector2.zero;
        }

        private void OnBought(CafeCustomer customer, string dishId)
        {
            var dish = _config.Dish(dishId);
            if (dish != null) Gain(_camera.Camera.WorldToViewportPoint(CafeLayout.FloorToWorld(customer.Cell) + Vector2.up), CafeViewText.Number(dish.Price));
        }

        private void Gain(Vector2 viewport, string amount)
        {
            if (!_hud.activeInHierarchy || _secondFloor) return;
            var i = _nextGain;
            _nextGain = (_nextGain + 1) % _gainTexts.Length;
            var text = _gainTexts[i];
            DOTween.Kill(text);
            DOTween.Kill(text.rectTransform);
            text.text = "+" + amount;
            text.color = UiPalette.Current.Cafe.Gain;
            PinAt(text.rectTransform, viewport);
            text.gameObject.SetActive(true);
            var tuning = UiTuning.Current.Restaurant;
            UiTween.AnchorPos(text.rectTransform, new Vector2(0f, tuning.CoinFloatRise), tuning.CoinFloatSeconds, Ease.Linear);
            UiTween.Alpha(text, 0f, tuning.CoinFloatSeconds, Ease.Linear).OnComplete(_hideGain[i]);
        }

        // ---------- chạm ----------

        private void Tap(Vector2 world)
        {
            if (_build.IsOpen)
            {
                TapInBuild(world);
                return;
            }

            if (OnStairs(world))
            {
                _floors.Pick(_secondFloor ? CafeArea.Floor1 : CafeArea.Floor2);
                return;
            }

            if (_secondFloor) return;
            var guest = _crowd.GuestAt(world);
            if (guest >= 0)
            {
                OpenGuest(_visits.Guests[guest]);
                return;
            }

            var building = BuildingAt(world);
            if (building != null) OpenBuilding(building.Id);
        }

        private static bool OnStairs(Vector2 world)
        {
            var stairs = CafeLayout.Stairs;
            return stairs.Contains(CafeLayout.ToCell(world) - CafeLayout.FloorOrigin)
                   || stairs.Contains(CafeLayout.ToCell(world + Vector2.down * StairsRise) - CafeLayout.FloorOrigin);
        }

        private BuildingView BuildingAt(Vector2 world)
        {
            BuildingView top = null;
            foreach (var building in _buildings)
                if (building.Hit(world) && (top == null || building.Order > top.Order)) top = building;
            return top;
        }

        // Mèo khách đang ở quán và có nhiệm vụ giao được ngay hoặc chưa làm; null khi quán mới đang tắt.
        public GuestDefinition WaitingGuest
        {
            get
            {
                if (!_on) return null;
                foreach (var guest in _visits.Guests)
                    if (_visits.IsHere(guest) && _visits.HasMark(guest)) return guest;
                return null;
            }
        }

        // Cũng từ dòng "mèo khách đang đợi" trong 🔔.
        public void OpenGuest(GuestDefinition guest)
        {
            if (_on) _guestPopup.Open(guest);
        }

        private void OpenHot()
        {
            _trendPopup.Open();
            CafeDots.MarkHotSeen(_cafe);
            _dots.Refresh(_cafe);
        }

        private void OpenBuilding(string id)
        {
            var state = _cafe.Building(id);
            if (state == null) return;
            var kitchen = _config.Building(id).Kind == BuildingKind.Kitchen;
            if (kitchen && state.JobTargetLevel == 0) _kitchenPopup.Open(id);
            else _buildingPopup.Open(id);
        }

        // Bếp đang xây hoặc nâng thì mở đồng hồ của nó.
        private void OpenKitchen(string dishId)
        {
            var kitchen = KitchenOf(_cafe);
            if (kitchen == null) return;
            if (kitchen.JobTargetLevel > 0) _buildingPopup.Open(kitchen.Id);
            else _kitchenPopup.Open(kitchen.Id, dishId);
        }

        // Có nguyên liệu thì thu ngay; còn lại mở popup của công trình.
        private async void TapBubble(BuildingView building)
        {
            var ready = _cafe.Ready(building.Id);
            if (ready == 0)
            {
                OpenBuilding(building.Id);
                return;
            }

            try
            {
                var before = Stock(building.Id);
                var code = await _cafe.CollectBuilding(building.Id);
                if (this == null || _cafe == null || code is not { } answer) return;
                if (answer == CommandCode.Ok) Gain(((RectTransform)building.Bubble.transform).anchorMin, CafeViewText.Number(Stock(building.Id) - before));
                else if (answer != CommandCode.AlreadyDone) _buildingPopup.Open(building.Id, CafeViewText.ErrorLine(answer));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private long Stock(string buildingId) => ServiceLocator.Get<Inventory>().Count(_config.Building(buildingId).ItemId);
    }
}
