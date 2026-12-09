using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Chỉ vẽ: mỗi khung đối chiếu Simulation.Customers/Workers theo Id rồi dời người tới điểm mốc. Không giữ luật nào.
    // Đi lại chỉ là hoạt hình, không ảnh hưởng thu nhập.
    public class RestaurantView : MonoBehaviour
    {
        private const float WalkSeconds = 1.5f;

        [SerializeField] private Transform _actors;
        // Nơi có điểm đứng và đĩa: lấy từ bố cục nội thất (FurnitureWorldView.Spots), không còn RectTransform trong scene.
        [SerializeField] private FurnitureWorldView _furniture;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _customerTemplate;
        [SerializeField] private Transform _workerTemplate;
        // Hình mèo tạm (Cat_*_PH): mỗi người một con, chọn theo id (khách) hoặc id nhân vật (cast).
        [SerializeField] private Sprite[] _cats;
        // Bong bóng "!" của sự cố: nút bấm có hai chữ con (tên sự cố, gợi ý xếp người); đặt trên trạm của sự cố.
        [SerializeField] private Button _incidentButton;
        [SerializeField] private Text _incidentLabel;
        [SerializeField] private Text _incidentHint;
        // Chỗ tạm: dấu và hiệu ứng khi nhân vật trong quán tự xử lý sự cố (có thể để trống).
        [SerializeField] private GameObject _autoMark;
        [SerializeField] private ParticleSystem _autoEffect;
        // Hiện khi vừa vắng đủ lâu; view là nơi duy nhất lấy số giây vắng (TakePendingAbsence) vì chỉ nó biết màn quán đang mở.
        [SerializeField] private AfkPopup _afkPopup;

        private sealed class Actor
        {
            public Transform Rect;
            public SpriteRenderer Body;
            public Transform Figure;
            public SortingGroup Group;
            // Bóng trạng thái chỉ có ở khách (null ở nhân vật trong quán).
            public GameObject Bubble, FoodDots, PayCoin;
            public CustomerBubbleKind Kind = CustomerBubbleKind.None;
            public TextMesh Label;
            public Vector3 Origin;
            public Vector3 Target;
            // Điểm giữa (cửa bếp) khi Origin và Target ở hai phía tường bếp.
            public Vector3 Via;
            public bool HasVia;
            public float Elapsed;
            public bool Seen;
            // Hướng nhìn (+1 phải, −1 trái; đổi theo hướng đi), pha nhịp thở và cờ đang làm việc (ăn, nấu, bưng): chỉ để diễn hoạt hình.
            public float Face = 1f, Phase;
            public bool Busy;
            // Không có trạm: giây còn lại trước khi đi tiếp tới ô khác.
            public float WanderWait;
        }

        // 1 px của HUD cũ = 0,01 đơn vị thế giới (độ nhún khi đi).
        private const float PixelToWorld = 0.01f;
        // Thứ tự vẽ của người = (c + r) × 10 + 1 = −40·y + 1: cùng thang với FurnitureWorldView, người vẽ sau món cùng độ sâu.
        private const float OrderPerWorldY = -40f;
        private bool[] _occupied;

        private readonly Dictionary<int, Actor> _customers = new();
        private readonly Dictionary<string, Actor> _workers = new();
        private readonly List<Actor> _all = new();
        private readonly List<int> _staleCustomers = new();
        private readonly List<string> _staleWorkers = new();
        private readonly int[] _perRole = new int[3];
        // Id nhân vật trong quán, dựng lại khi cast đổi (Update không được cấp phát).
        private readonly List<string> _castIds = new();
        private readonly System.Random _wanderRandom = new();

        private RestaurantService _service;
        private Roster _roster;
        // Khung đầu sau khi mở màn: đặt thẳng mọi người vào điểm mốc, không cho đi từ cửa.
        private bool _settle;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
                _roster = ServiceLocator.Get<Roster>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(RestaurantView)}: {e.Message}", this);
                _service = null;
                return;
            }

            _service.SetPresent(true);
            _service.ProfileChanged += RefreshCast;
            _service.Incidents.AutoResolved += OnAutoResolved;
            RefreshCast();
            _incidentButton.onClick.AddListener(OnIncidentClicked);
            _incidentButton.gameObject.SetActive(false);
            _settle = true;
        }

        private void OnDisable()
        {
            if (_service == null) return;
            _service.SetPresent(false);
            _service.ProfileChanged -= RefreshCast;
            _service.Incidents.AutoResolved -= OnAutoResolved;
            _incidentButton.onClick.RemoveListener(OnIncidentClicked);
            _incidentButton.gameObject.SetActive(false);
            _service = null;
            for (var i = 0; i < FurnitureWorldView.MaxTables; i++)
            {
                var dish = _furniture.Dish(i);
                if (dish != null) dish.SetActive(false);
            }

            // Thế giới là object riêng ngoài Canvas: lúc dỡ scene người có thể đã bị huỷ trước view.
            foreach (var actor in _all)
                if (actor.Rect != null) Destroy(actor.Rect.gameObject);
            _all.Clear();
            _customers.Clear();
            _workers.Clear();
        }

        private void Update()
        {
            if (_service == null) return;

            var simulation = _service.Simulation;
            foreach (var actor in _all) actor.Seen = false;
            SyncCustomers(simulation);
            var dt = Mathf.Min(Time.unscaledDeltaTime, RestaurantRunner.MaxDelta);
            SyncWorkers(simulation, dt);
            RemoveUnseen();
            Move(dt);
            SortByDepth();
            ShowDishes(simulation);
            ShowIncident();
            ShowPendingAbsence();
            _settle = false;
        }

        // Lấy ở Update (không ở OnEnable) vì thứ tự OnEnable giữa view và popup không được đảm bảo; khung đầu tiên đã sau mọi OnEnable.
        private void ShowPendingAbsence()
        {
            var afk = _service.Afk;
            var seconds = afk.TakePendingAbsence();
            if (seconds > 0 && afk.PreviewCollect() > 0) _afkPopup.Show(seconds);
        }

        // Chế độ đặt nội thất ẩn dấu "!" (spec Nội thất mục 6); sự cố vẫn chạy.
        public bool IncidentHidden { get; set; }

        // Chế độ đặt/xây dựng ẩn nhân vật và khách để dễ trang trí; mô phỏng vẫn chạy.
        public bool ActorsHidden
        {
            get => _actors != null && !_actors.gameObject.activeSelf;
            set { if (_actors != null) _actors.gameObject.SetActive(!value); }
        }

        public FurnitureWorldView World => _furniture;

        private void OnIncidentClicked() => _service.Incidents.Resolve();

        private IncidentDefinition _shownDefinition;
        private StationRole _shownRole;
        private int _shownCast = -1;

        private Vector3 _lastIncidentStation;

        private void OnAutoResolved()
        {
            // "!" đang ẩn (Xây dựng) thì cả hiệu ứng cũng không phát.
            if (_autoEffect == null || IncidentHidden) return;
            _autoEffect.transform.position = _lastIncidentStation;
            _autoEffect.Play();
        }

        private void ShowIncident()
        {
            var active = _service.Incidents.Active;
            var show = active.HasValue && !IncidentHidden;
            _incidentButton.gameObject.SetActive(show);
            if (!show) return;

            var incident = active.Value;
            var spots = _furniture.Spots;
            var station = incident.Role switch
            {
                StationRole.Cook => spots.Cook(0),
                StationRole.Server => spots.Server(0),
                _ => spots.Cashier(0),
            };
            // "!" nằm ở tầng Canvas, neo vào trạm bằng toạ độ màn hình của camera quán.
            var screen = _camera.WorldToScreenPoint(new Vector3(station.x, station.y + 0.9f, 0f));
            _incidentButton.transform.position = new Vector3(screen.x, screen.y, 0f);
            // Chữ chỉ dựng lại khi sự cố hoặc số nhân viên đổi (chuỗi mới mỗi khung là GC).
            _lastIncidentStation = new Vector3(station.x, station.y, 0f);
            var cast = _roster.CastCount(_service.Config.MaxCast);
            if (_autoMark != null) _autoMark.SetActive(cast > 0);
            if (!ReferenceEquals(incident.Definition, _shownDefinition) || incident.Role != _shownRole || cast != _shownCast)
            {
                _shownDefinition = incident.Definition;
                _shownRole = incident.Role;
                _shownCast = cast;
                _incidentLabel.text = RestaurantViewText.IncidentLabel(incident);
                _incidentHint.text = RestaurantViewText.IncidentHint(cast);
            }
        }

        private bool HasAllReferences()
        {
            var ok = _actors != null && _furniture != null && _camera != null && _customerTemplate != null && _workerTemplate != null
                     && _incidentButton != null && _incidentLabel != null && _incidentHint != null && _afkPopup != null;
            if (!ok) Debug.LogError($"{nameof(RestaurantView)}: a serialized reference is not assigned.", this);
            return ok;
        }

        private void SyncCustomers(RestaurantSimulation simulation)
        {
            var queued = 0;
            // Vòng chỉ số: foreach qua IReadOnlyList tạo enumerator mỗi khung (performance.md).
            var customers = simulation.Customers;
            for (var i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                var target = CustomerTarget(customer, ref queued);
                if (!_customers.TryGetValue(customer.Id, out var actor))
                {
                    actor = Create(_customerTemplate, customer.Id);
                    _customers.Add(customer.Id, actor);
                    Place(actor, _settle ? target : RestaurantSpots.DoorSpot, target);
                }

                actor.Seen = true;
                Retarget(actor, target);
                actor.Busy = customer.State == CustomerState.Eating;
                ShowBubble(actor, CustomerBubble.For(customer.State));
            }
        }

        private void RefreshCast()
        {
            _castIds.Clear();
            var cast = _roster.GetCast(_service.Config.MaxCast);
            for (var i = 0; i < cast.Count; i++) _castIds.Add(cast[i].Id);
        }

        private void SyncWorkers(RestaurantSimulation simulation, float dt)
        {
            Array.Clear(_perRole, 0, _perRole.Length);
            var workers = simulation.Workers;
            for (var i = 0; i < workers.Count; i++)
            {
                var worker = workers[i];
                var index = _perRole[(int)worker.Role]++;
                // Trạm trống chạy tốc độ gốc bằng "người" không có Id: không có hình.
                if (worker.CharacterId == null) continue;
                var target = WorkerTarget(worker, index, simulation);
                if (!_workers.TryGetValue(worker.CharacterId, out var actor))
                {
                    actor = Create(_workerTemplate, CatKey(worker.CharacterId));
                    actor.Label.text = NameOf(worker.CharacterId);
                    _workers.Add(worker.CharacterId, actor);
                    Place(actor, target, target);
                }

                // Một người phụ nhiều trạm chỉ đi theo trạm đầu tiên (một hình, một đích).
                if (actor.Seen) continue;
                actor.Seen = true;
                actor.Busy = worker.Role == StationRole.Cook || worker.CustomerId >= 0;
                Retarget(actor, target);
            }

            // Nhân vật không có trạm đi loanh quanh các ô sàn trống.
            var spots = _furniture.Spots;
            for (var i = 0; i < _castIds.Count; i++)
            {
                var id = _castIds[i];
                if (!_workers.TryGetValue(id, out var actor))
                {
                    actor = Create(_workerTemplate, CatKey(id));
                    actor.Label.text = NameOf(id);
                    _workers.Add(id, actor);
                    var start = spots.Wander(_wanderRandom.Next(Mathf.Max(1, spots.WanderCount)));
                    Place(actor, start, start);
                }

                if (actor.Seen) continue;
                actor.Seen = true;
                actor.WanderWait -= dt;
                if (actor.WanderWait > 0f || actor.Elapsed < WalkSeconds) continue;
                actor.WanderWait = 1f + (float)_wanderRandom.NextDouble() * 3f;
                Retarget(actor, spots.Wander(_wanderRandom.Next(Mathf.Max(1, spots.WanderCount))));
            }
        }

        private Vector3 CustomerTarget(CustomerSnapshot customer, ref int queued)
        {
            switch (customer.State)
            {
                case CustomerState.WaitingForTable:
                    var place = queued++;
                    // Xếp hàng phía trên cổng, mỗi người lùi lên nửa ô; quá 3 người thì chồng ở chỗ cuối (chỉ hình).
                    return GridMath.CellToWorld(RestaurantSpots.DoorCell.x, RestaurantSpots.DoorCell.y - 0.5f * Mathf.Min(place, 3));
                case CustomerState.WaitingForCashier:
                case CustomerState.Paying:
                    // Khách trả tiền đứng phía trước quầy; điểm mốc của thu ngân nằm sau quầy.
                    return (_furniture.Spots.Cashier(0) + GridMath.CellToWorld(1.3f, 0f));
                default:
                    return (_furniture.Spots.Table(Mathf.Max(0, customer.TableIndex)) + new Vector2(0f, 0.1f));
            }
        }

        private Vector3 WorkerTarget(WorkerSnapshot worker, int index, RestaurantSimulation simulation)
        {
            switch (worker.Role)
            {
                case StationRole.Cook:
                    return _furniture.Spots.Cook(index);
                case StationRole.Cashier:
                    return _furniture.Spots.Cashier(index);
                default:
                    // Đang bưng thì đứng cạnh bàn của khách.
                    if (worker.CustomerId >= 0)
                    {
                        var customers = simulation.Customers; // vòng chỉ số: foreach qua interface cấp phát mỗi khung
                        for (var i = 0; i < customers.Count; i++)
                            if (customers[i].Id == worker.CustomerId)
                                return (_furniture.Spots.Table(Mathf.Max(0, customers[i].TableIndex)) + new Vector2(0.35f, -0.1f));
                    }

                    return _furniture.Spots.Server(index);
            }
        }

        // Khoá ổn định theo chữ của id (không dùng GetHashCode: đổi giữa các lần chạy) để một nhân vật luôn là một con mèo.
        private static int CatKey(string id)
        {
            var key = 0;
            for (var i = 0; i < id.Length; i++) key = key * 31 + id[i];
            return key & 0x7fffffff;
        }

        private Actor Create(Transform template, int catKey)
        {
            var go = Instantiate(template.gameObject, _actors, false);
            go.SetActive(true);
            var rect = go.transform;
            var bubble = rect.Find("StatusBubble_PH_64x44");
            var label = rect.Find("NameText");
            var actor = new Actor
            {
                Rect = rect,
                Figure = rect.Find("Figure"),
                Group = go.GetComponent<SortingGroup>(),
                Body = rect.Find("Figure/Body").GetComponent<SpriteRenderer>(),
                Label = label != null ? label.GetComponent<TextMesh>() : null,
                Bubble = bubble != null ? bubble.gameObject : null,
                FoodDots = bubble != null ? bubble.Find("FoodDots").gameObject : null,
                PayCoin = bubble != null ? bubble.Find("PayCoin").gameObject : null,
            };
            if (_cats != null && _cats.Length > 0) actor.Body.sprite = _cats[catKey % _cats.Length];
            actor.Phase = catKey % 17 * 0.37f;
            _all.Add(actor);
            return actor;
        }

        // Chỉ chạm vào object khi loại bóng đổi.
        private static void ShowBubble(Actor actor, CustomerBubbleKind kind)
        {
            if (actor.Bubble == null || actor.Kind == kind) return;
            actor.Kind = kind;
            actor.Bubble.SetActive(kind != CustomerBubbleKind.None);
            actor.FoodDots.SetActive(kind == CustomerBubbleKind.Food);
            actor.PayCoin.SetActive(kind == CustomerBubbleKind.Pay);
        }

        // Một đĩa mỗi bàn có khách đang ăn; bàn nhiều hơn đĩa thì bỏ qua phần dư.
        private void ShowDishes(RestaurantSimulation simulation)
        {
            if (_occupied == null) _occupied = new bool[FurnitureWorldView.MaxTables];
            TableDishes.Fill(simulation.Customers, _occupied);
            for (var i = 0; i < _occupied.Length; i++)
            {
                var dish = _furniture.Dish(i);
                if (dish != null && dish.activeSelf != _occupied[i]) dish.SetActive(_occupied[i]);
            }
        }

        private void Place(Actor actor, Vector3 start, Vector3 target)
        {
            actor.Origin = start;
            actor.Target = target;
            actor.HasVia = RestaurantSpots.Route(start, target, out var via);
            actor.Via = via;
            actor.Elapsed = _settle ? WalkSeconds : 0f;
            actor.Rect.position = _settle ? target : start;
        }

        // Đổi đích khi chưa tới nơi thì nhảy thẳng tới đích cũ rồi mới đi tiếp.
        private void Retarget(Actor actor, Vector3 target)
        {
            if ((actor.Target - target).sqrMagnitude < 1e-4f) return;
            actor.Origin = actor.Target;
            actor.Target = target;
            actor.HasVia = RestaurantSpots.Route(actor.Origin, target, out var via);
            actor.Via = via;
            actor.Elapsed = 0f;
        }

        private void RemoveUnseen()
        {
            _staleCustomers.Clear();
            foreach (var pair in _customers)
                if (!pair.Value.Seen) _staleCustomers.Add(pair.Key);
            foreach (var id in _staleCustomers) Remove(_customers[id], () => _customers.Remove(id));

            _staleWorkers.Clear();
            foreach (var pair in _workers)
                if (!pair.Value.Seen) _staleWorkers.Add(pair.Key);
            foreach (var id in _staleWorkers) Remove(_workers[id], () => _workers.Remove(id));
        }

        private void Remove(Actor actor, Action unregister)
        {
            unregister();
            _all.Remove(actor);
            Destroy(actor.Rect.gameObject);
        }

        private void Move(float dt)
        {
            foreach (var actor in _all)
            {
                actor.Elapsed += dt;
                var along = Mathf.Clamp01(actor.Elapsed / WalkSeconds);
                var heading = actor.Target;
                if (actor.HasVia)
                {
                    // Đường gấp khúc Origin → Via → Target, đi theo quãng đường nên tốc độ đều.
                    var first = Vector3.Distance(actor.Origin, actor.Via);
                    var total = first + Vector3.Distance(actor.Via, actor.Target);
                    var at = along * total;
                    if (at < first)
                    {
                        actor.Rect.position = Vector3.Lerp(actor.Origin, actor.Via, first > 0f ? at / first : 1f);
                        heading = actor.Via;
                    }
                    else
                    {
                        actor.Rect.position = Vector3.Lerp(actor.Via, actor.Target, total > first ? (at - first) / (total - first) : 1f);
                    }
                }
                else
                {
                    actor.Rect.position = Vector3.Lerp(actor.Origin, actor.Target, along);
                }

                // Đang đi thì Figure nhún, đung đưa, co giãn và quay mặt theo hướng đi; đứng yên thì thở nhẹ, đang làm việc (ăn, nấu, bưng) thì nhấp nhô nhanh hơn. Bóng không đổi.
                var walking = actor.Elapsed < WalkSeconds && (actor.Target - actor.Origin).sqrMagnitude > 1e-4f;
                var pose = walking ? WalkPose.At(actor.Elapsed) : WalkPose.Idle;
                var lift = pose.Lift;
                var squash = WalkPose.Squash(pose.Lift);
                if (walking)
                {
                    var dx = heading.x - actor.Rect.position.x;
                    if (Mathf.Abs(dx) > 0.01f) actor.Face = dx > 0f ? 1f : -1f;
                }
                else
                {
                    var t = Time.time + actor.Phase;
                    if (actor.Busy)
                    {
                        lift = WalkPose.Bounce(t);
                        squash = WalkPose.Squash(lift / WalkPose.BounceLiftPx * WalkPose.LiftPx);
                    }
                    else
                    {
                        squash = WalkPose.Breathe(t);
                    }
                }

                actor.Figure.localPosition = new Vector3(0f, lift * PixelToWorld, 0f);
                actor.Figure.localRotation = Quaternion.Euler(0f, 0f, pose.Angle);
                actor.Figure.localScale = new Vector3(actor.Face * squash.X, squash.Y, 1f);
            }
        }

        // Thấp hơn trên màn hình = gần người xem hơn = vẽ sau; số thứ tự theo y nên không cần sắp xếp.
        private void SortByDepth()
        {
            foreach (var actor in _all)
            {
                var order = Mathf.RoundToInt(actor.Rect.position.y * OrderPerWorldY) + 1;
                if (actor.Group.sortingOrder != order) actor.Group.sortingOrder = order;
            }
        }

        private string NameOf(string characterId)
        {
            foreach (var character in _roster.GetOwned())
                if (character.Id == characterId) return character.DisplayName;
            return characterId;
        }
    }
}
