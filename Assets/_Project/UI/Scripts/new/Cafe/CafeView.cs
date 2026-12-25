using System;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Màn quán mới (spec Quán 5.4): bật tắt cả màn theo công tắc DEV, chạy khách, nối chạm sân với popup. Hình khách lấy từ kho có sẵn trong scene.
    // shortcut: công tắc chỉ sống tới khi thoát Play, bỏ cùng màn cũ ở Task 15.
    public class CafeView : MonoBehaviour
    {
        // Khung đứng hình không được làm khách nhảy một đoạn dài.
        private const float MaxDelta = 0.5f;
        private const float PixelToWorld = 0.01f;
        // Mặt ghế cao bấy nhiêu đơn vị thế giới.
        private const float SeatLift = 0.2f;

        [SerializeField] private GameObject _world;
        [SerializeField] private GameObject _hud;
        [SerializeField] private CafeCamera _camera;
        // Mọi thứ của màn cũ phải ẩn khi quán mới bật.
        [SerializeField] private GameObject[] _oldScreen;
        [SerializeField] private BuildingView[] _buildings;
        [SerializeField] private SortingGroup[] _customers;
        [SerializeField] private SortingGroup _cashier;
        [SerializeField] private Sprite[] _cats;
        [SerializeField] private Text[] _gainTexts;
        [SerializeField] private Button _hotButton;
        [SerializeField] private TrendBoard _board;
        [SerializeField] private BuildingPopup _buildingPopup;
        [SerializeField] private KitchenPopup _kitchenPopup;
        [SerializeField] private TrendPopup _trendPopup;

        private sealed class Actor
        {
            public SortingGroup Group;
            public Transform Figure;
            public SpriteRenderer Body;
            public int CustomerId;
            public float Face = 1f;
        }

        private static readonly Func<bool> NoOldGuests = () => true;
        private static Func<bool> _oldArrivals;

        public static bool NewCafe { get; private set; }
        private static event Action Switched;

        private readonly bool[] _blocked = new bool[CafeLayout.FloorSize * CafeLayout.FloorSize];
        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;
        private RestaurantService _old;
        private CustomerFlow _flow;
        private Func<string, bool> _sell;
        private Actor[] _actors;
        private Actor _cashierActor;
        private bool[] _oldActive;
        private TweenCallback[] _hideGain;
        private bool _on;
        private float _second;
        private int _nextGain;
        private Vector3 _bubbleCamera;
        private Vector2 _bubbleView;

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
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config) || !ServiceLocator.TryGet(out _old))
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
            _actors = Array.ConvertAll(_customers, ToActor);
            _cashierActor = ToActor(_cashier);
            _hideGain = Array.ConvertAll(_gainTexts, text => (TweenCallback)(() => text.gameObject.SetActive(false)));
            foreach (var building in _buildings)
            {
                var view = building;
                view.Bubble.onClick.AddListener(() => TapBubble(view));
            }

            _hotButton.onClick.AddListener(_trendPopup.Open);
            _board.Button.onClick.AddListener(_trendPopup.Open);
            _kitchenPopup.UpgradeRequested += id => _buildingPopup.Open(id);
            _trendPopup.CookRequested += dish => OpenKitchen(dish);
        }

        private static Actor ToActor(SortingGroup group)
        {
            var figure = group.transform.Find("Figure");
            return new Actor { Group = group, Figure = figure, Body = figure.GetComponentInChildren<SpriteRenderer>(true) };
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
                _camera.gameObject.SetActive(true);
                Hook(true);
                BlockOldGuests(true);
                Show();
                return;
            }

            Hook(false);
            BlockOldGuests(false);
            _buildingPopup.Close();
            _kitchenPopup.Close();
            _trendPopup.Close();
            _camera.gameObject.SetActive(false);
            _hud.SetActive(false);
            _world.SetActive(false);
            for (var i = 0; i < _oldScreen.Length; i++) _oldScreen[i].SetActive(_oldActive[i]);
        }

        private void Hook(bool on)
        {
            if (on)
            {
                _cafe.Changed += RefreshBuildings;
                _camera.Tapped += Tap;
            }
            else
            {
                _cafe.Changed -= RefreshBuildings;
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
            var catalog = _old.Config.Furniture;
            CafeLayout.FillBlocked(_cafe.Home, catalog, _blocked);
            foreach (var building in _buildings) building.PlaceAt(CafeLayout.SpotOf(_cafe.Home, _config.Building(building.Id), catalog));
            _flow.Clear();
            foreach (var actor in _actors) Release(actor);
            foreach (var text in _gainTexts) text.gameObject.SetActive(false);
            var foot = CafeLayout.FloorToWorld(CafeLayout.CashierCell);
            _cashier.transform.position = foot;
            _cashier.sortingOrder = CafeSorting.OrderOf(foot);
            _second = 0f;
            _bubbleView = Vector2.zero;
            _cafe.Tick();
        }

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
            DrawCustomers();
            Pose(_cashierActor, 0f, false, Time.time);
        }

        private void LateUpdate()
        {
            if (_on) MoveBubbles();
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
        }

        // Neo theo tỉ lệ khung nhìn (CafeHud phủ kín màn) nên đúng ở mọi cỡ Canvas.
        private void Pin(RectTransform rect, Vector3 world) => PinAt(rect, _camera.Camera.WorldToViewportPoint(world));

        private static void PinAt(RectTransform rect, Vector2 viewport)
        {
            rect.anchorMin = rect.anchorMax = viewport;
            rect.anchoredPosition = Vector2.zero;
        }

        private void RefreshBuildings()
        {
            foreach (var building in _buildings) building.Refresh(_cafe, _items);
            // Công trình vừa hiện hoặc đổi hình: đặt lại bong bóng.
            _bubbleView = Vector2.zero;
        }

        private void DrawCustomers()
        {
            var customers = _flow.Customers;
            for (var i = 0; i < _actors.Length; i++)
                if (_actors[i].CustomerId != 0 && Find(customers, _actors[i].CustomerId) == null) Release(_actors[i]);

            for (var i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                var actor = ActorOf(customer.Id);
                if (actor == null) continue;
                var foot = CafeLayout.FloorToWorld(customer.Cell);
                actor.Group.transform.position = foot;
                var order = CafeSorting.OrderOf(foot);
                if (actor.Group.sortingOrder != order) actor.Group.sortingOrder = order;
                // Cột tăng thì sang phải màn hình, hàng tăng thì sang trái.
                var right = customer.Facing.x - customer.Facing.y;
                if (right != 0) actor.Face = right > 0 ? 1f : -1f;
                Pose(actor, customer.State == CafeCustomerState.Sitting ? SeatLift : 0f, customer.Walking, Time.time + customer.Id * 0.37f);
            }
        }

        private static CafeCustomer Find(System.Collections.Generic.IReadOnlyList<CafeCustomer> customers, int id)
        {
            for (var i = 0; i < customers.Count; i++)
                if (customers[i].Id == id) return customers[i];
            return null;
        }

        // Hình đang giữ khách này, hoặc hình trống đầu tiên.
        private Actor ActorOf(int id)
        {
            Actor free = null;
            foreach (var actor in _actors)
            {
                if (actor.CustomerId == id) return actor;
                if (free == null && actor.CustomerId == 0) free = actor;
            }

            if (free == null) return null;
            free.CustomerId = id;
            free.Body.sprite = _cats[id % _cats.Length];
            free.Group.gameObject.SetActive(true);
            return free;
        }

        private static void Release(Actor actor)
        {
            actor.CustomerId = 0;
            actor.Group.gameObject.SetActive(false);
        }

        private static void Pose(Actor actor, float lift, bool walking, float time)
        {
            var pose = walking ? WalkPose.At(time) : WalkPose.Idle;
            var squash = walking ? WalkPose.Squash(pose.Lift) : WalkPose.Breathe(time);
            actor.Figure.localPosition = new Vector3(0f, lift + pose.Lift * PixelToWorld, 0f);
            actor.Figure.localRotation = Quaternion.Euler(0f, 0f, pose.Angle);
            actor.Figure.localScale = new Vector3(actor.Face * squash.X, squash.Y, 1f);
        }

        private void OnBought(CafeCustomer customer, string dishId)
        {
            var dish = _config.Dish(dishId);
            if (dish != null) Gain(_camera.Camera.WorldToViewportPoint(CafeLayout.FloorToWorld(customer.Cell) + Vector2.up), CafeViewText.Number(dish.Price));
        }

        private void Gain(Vector2 viewport, string amount)
        {
            if (!_hud.activeInHierarchy) return;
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

        private void Tap(Vector2 world)
        {
            BuildingView top = null;
            foreach (var building in _buildings)
                if (building.Hit(world) && (top == null || building.Order > top.Order)) top = building;
            if (top != null) OpenBuilding(top.Id);
        }

        private void OpenBuilding(string id)
        {
            var state = _cafe.Building(id);
            if (state == null) return;
            var kitchen = _config.Building(id).Kind == BuildingKind.Kitchen;
            if (kitchen && state.JobTargetLevel == 0) _kitchenPopup.Open(id);
            else _buildingPopup.Open(id);
        }

        private void OpenKitchen(string dishId)
        {
            var kitchen = KitchenOf(_cafe);
            if (kitchen != null) _kitchenPopup.Open(kitchen.Id, dishId);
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
