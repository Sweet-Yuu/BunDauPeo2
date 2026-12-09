using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Số khởi điểm theo spec Restaurant 3.3; chỉnh trong Inspector, không cần sửa code.
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Config")]
    public class RestaurantConfig : ScriptableObject
    {
        [SerializeField] private DishDefinition[] _dishes = Array.Empty<DishDefinition>();
        [SerializeField] private CustomerDefinition[] _customers = Array.Empty<CustomerDefinition>();
        [SerializeField] private IncidentDefinition[] _incidents = Array.Empty<IncidentDefinition>();
        [SerializeField] private UpgradeCatalog _upgrades;
        [SerializeField] private FurnitureCatalog _furniture;

        [Header("Quán")]
        [SerializeField] private int _baseTables = 3;
        [SerializeField] private int _baseCookSlots = 1;
        [SerializeField] private int _baseServeSlots = 1;
        [SerializeField] private int _baseCashierSlots = 1;
        // Tối đa nhân viên trong quán (user 2026-12-03); vai tự xếp, không còn chọn.
        [UnityEngine.Serialization.FormerlySerializedAs("_maxStaff")] [SerializeField] private int _maxCast = 5;
        // Trung bình; khoảng cách thực tế = giá trị × ngẫu nhiên đều từ 0,5 đến 1,5.
        [SerializeField] private float _baseArrivalInterval = 15f;
        // Hàng chờ bàn tối đa; khách đến khi hàng đầy thì không vào và tính là bỏ về.
        [SerializeField] private int _maxWaitingLine = 4;

        [Header("Thời gian gốc")]
        [SerializeField] private float _serveSeconds = 4f;
        [SerializeField] private float _eatSeconds = 8f;
        [SerializeField] private float _cashierSeconds = 3f;

        [Header("Chất lượng")]
        [SerializeField] private float _attendanceMax = 40f;
        [SerializeField] private float _incidentMax = 40f;
        [SerializeField] private float _dailyGoalSeconds = 300f;

        [Header("Nội thất")]
        [SerializeField] private float _decorMax = 20f;
        // Nửa chiều cao khung nhìn (đơn vị thế giới) và hộp kéo camera quanh sàn; Task 3 chỉnh khi nhìn.
        // _cameraSize: cũ, camera quán không đọc nữa (nay dùng MinCameraSize + FloorFitWidth); giữ vì ProjectSetup còn vá nó.
        [SerializeField] private float _cameraSize = 3.9f;
        // Cỡ camera mặc định = max(MinCameraSize, FloorFitWidth / tỉ lệ màn): sàn 10×10 kín bề ngang ở 4:3, các màn rộng thì phóng to tới MinCameraSize.
        [SerializeField] private float _minCameraSize = 3.3f;
        [SerializeField] private float _floorFitWidth = 6.5f;
        [SerializeField] private float _panLimit = 3f;
        [SerializeField] private FurnitureSlot _kitchenDefault = new(-3, 1, 1);
        [SerializeField] private FurnitureSlot _cashierDefault = new(5, 0, 0);
        // Bàn n (n = 1…8) lấy ô thứ n; số bàn tối đa của quán = độ dài danh sách.
        [SerializeField] private FurnitureSlot[] _tableDefaults =
        {
            new(4, 3), new(6, 3), new(4, 5), new(6, 5), new(3, 6), new(6, 6), new(3, 7), new(6, 7),
        };
        // Lối vào (dưới cổng tường sau) và ô trước cửa bếp: không món nào đặt được lên các ô này (spec Thiết kế lại quán 5.6).
        [SerializeField] private Vector2Int[] _doorLobby = { new(3, 0), new(4, 0), new(3, 1), new(4, 1), new(0, 2), new(0, 3) };

        [Header("Sự cố")]
        [SerializeField] private float _incidentSpawnMin = 60f;
        [SerializeField] private float _incidentSpawnMax = 120f;
        [SerializeField] private float _incidentFastSeconds = 8f;
        [SerializeField] private float _incidentLateSeconds = 20f;
        // Có nhân viên thì sự cố tự xử lý sau (số này ÷ số nhân viên) giây; phải < IncidentFastSeconds để tính là kịp.
        [SerializeField] private float _incidentAutoSeconds = 6f;

        [Header("AFK")]
        [SerializeField] private float _afkMaxHours = 12f;
        [SerializeField] private float _afkFactorMin = 0.1f;
        [SerializeField] private float _afkFactorMax = 0.5f;
        [SerializeField] private float _afkPopupMinSeconds = 300f;

        [Header("Thời tiết")]
        [SerializeField] private float _rainMinutes = 10f;
        [SerializeField] private float _awayResetMinutes = 10f;
        [SerializeField] private float _rollIntervalMinutes = 5f;
        // Dưới mốc này xác suất 0; từ đây tới SlowStart là BaseChance.
        [SerializeField] private float _graceMinutes = 15f;
        [SerializeField] private float _baseChance = 0.05f;
        // Từ SlowStart tăng đều từ BaseChance lên FastStartChance ở phút FastStart; sau đó cộng FastStepChance mỗi lần quay.
        [SerializeField] private float _slowStartMinutes = 90f;
        [SerializeField] private float _fastStartMinutes = 180f;
        [SerializeField] private float _fastStartChance = 0.15f;
        [SerializeField] private float _fastStepChance = 0.15f;
        [SerializeField] private float _maxChance = 0.9f;
        [SerializeField] private float _rainArrivalMultiplier = 2f;

        [Header("Lưu")]
        [SerializeField] private float _autosaveSeconds = 60f;

        public IReadOnlyList<DishDefinition> Dishes => _dishes;
        public IReadOnlyList<CustomerDefinition> Customers => _customers;
        public IReadOnlyList<IncidentDefinition> Incidents => _incidents;
        public UpgradeCatalog Upgrades => _upgrades;
        public FurnitureCatalog Furniture => _furniture;
        public float DecorMax => _decorMax;
        public float CameraSize => _cameraSize;
        public float MinCameraSize => _minCameraSize;
        public float FloorFitWidth => _floorFitWidth;
        public float PanLimit => _panLimit;
        public FurnitureSlot KitchenDefault => _kitchenDefault;
        public FurnitureSlot CashierDefault => _cashierDefault;
        public IReadOnlyList<FurnitureSlot> TableDefaults => _tableDefaults;
        public IReadOnlyList<Vector2Int> DoorLobby => _doorLobby;
        public int BaseTables => _baseTables;
        public int BaseCookSlots => _baseCookSlots;
        public int BaseServeSlots => _baseServeSlots;
        public int BaseCashierSlots => _baseCashierSlots;
        public int MaxCast => _maxCast;
        public float BaseArrivalInterval => _baseArrivalInterval;
        public int MaxWaitingLine => _maxWaitingLine;
        public float ServeSeconds => _serveSeconds;
        public float EatSeconds => _eatSeconds;
        public float CashierSeconds => _cashierSeconds;
        public float AttendanceMax => _attendanceMax;
        public float IncidentMax => _incidentMax;
        public float DailyGoalSeconds => _dailyGoalSeconds;
        public float IncidentSpawnMin => _incidentSpawnMin;
        public float IncidentSpawnMax => _incidentSpawnMax;
        public float IncidentFastSeconds => _incidentFastSeconds;
        public float IncidentLateSeconds => _incidentLateSeconds;
        public float IncidentAutoSeconds => _incidentAutoSeconds;
        public float AfkMaxHours => _afkMaxHours;
        public float AfkFactorMin => _afkFactorMin;
        public float AfkFactorMax => _afkFactorMax;
        public float AfkPopupMinSeconds => _afkPopupMinSeconds;
        public float AutosaveSeconds => _autosaveSeconds;
        public float RainMinutes => _rainMinutes;
        public float AwayResetMinutes => _awayResetMinutes;
        public float RollIntervalMinutes => _rollIntervalMinutes;
        public float GraceMinutes => _graceMinutes;
        public float BaseChance => _baseChance;
        public float SlowStartMinutes => _slowStartMinutes;
        public float FastStartMinutes => _fastStartMinutes;
        public float FastStartChance => _fastStartChance;
        public float FastStepChance => _fastStepChance;
        public float MaxChance => _maxChance;
        public float RainArrivalMultiplier => _rainArrivalMultiplier;

        // Mỗi lỗi bắt đầu bằng tên field ("Dishes: ...", "BaseTables: ...").
        public List<string> Validate()
        {
            var errors = new List<string>();

            CheckList(errors, "Dishes", _dishes, (dish, prefix) =>
            {
                if (dish.BasePrice < 1) errors.Add($"{prefix}.BasePrice: must be >= 1");
                if (!(dish.CookSeconds > 0f)) errors.Add($"{prefix}.CookSeconds: must be > 0");
            });
            CheckList(errors, "Customers", _customers, (customer, prefix) =>
            {
                if (!(customer.SpawnWeight > 0f)) errors.Add($"{prefix}.SpawnWeight: must be > 0");
                if (!(customer.PatienceSeconds > 0f)) errors.Add($"{prefix}.PatienceSeconds: must be > 0");
                if (!(customer.PayMultiplier > 0f)) errors.Add($"{prefix}.PayMultiplier: must be > 0");
            });
            CheckList(errors, "Incidents", _incidents, null);

            Positive(errors, "BaseTables", _baseTables);
            Positive(errors, "BaseCookSlots", _baseCookSlots);
            Positive(errors, "BaseServeSlots", _baseServeSlots);
            Positive(errors, "BaseCashierSlots", _baseCashierSlots);
            Positive(errors, "MaxCast", _maxCast);
            Positive(errors, "BaseArrivalInterval", _baseArrivalInterval);
            Positive(errors, "ServeSeconds", _serveSeconds);
            Positive(errors, "EatSeconds", _eatSeconds);
            Positive(errors, "CashierSeconds", _cashierSeconds);

            if (_attendanceMax < 0f || _incidentMax < 0f || _decorMax < 0f) errors.Add("AttendanceMax, IncidentMax, DecorMax: must be >= 0");
            if (Mathf.Abs(_attendanceMax + _incidentMax + _decorMax - 100f) > 0.0001f)
                errors.Add("AttendanceMax + IncidentMax + DecorMax: must add up to 100");

            if (_afkFactorMin < 0f) errors.Add("AfkFactorMin: must be >= 0");
            else if (_afkFactorMin > _afkFactorMax) errors.Add("AfkFactorMin: must be <= AfkFactorMax");
            if (_afkFactorMax >= 1f) errors.Add("AfkFactorMax: must be < 1");
            Positive(errors, "AfkMaxHours", _afkMaxHours);

            if (_incidentSpawnMin > _incidentSpawnMax) errors.Add("IncidentSpawnMin: must be <= IncidentSpawnMax");
            if (_incidentFastSeconds >= _incidentLateSeconds) errors.Add("IncidentFastSeconds: must be < IncidentLateSeconds");
            if (!(_incidentAutoSeconds > 0f) || _incidentAutoSeconds >= _incidentFastSeconds)
                errors.Add("IncidentAutoSeconds: must be > 0 and < IncidentFastSeconds");

            Positive(errors, "AutosaveSeconds", _autosaveSeconds);
            // 0 ở ba field này lọt qua mà làm chất lượng NaN, mọi khách bỏ về, hoặc popup mất số giây vắng.
            Positive(errors, "DailyGoalSeconds", _dailyGoalSeconds);
            Positive(errors, "AfkPopupMinSeconds", _afkPopupMinSeconds);
            if (_maxWaitingLine < 1) errors.Add("MaxWaitingLine: must be >= 1");

            CheckWeather(errors);
            CheckUpgrades(errors);
            CheckFurniture(errors);
            return errors;
        }

        private void CheckWeather(List<string> errors)
        {
            Positive(errors, "RainMinutes", _rainMinutes);
            Positive(errors, "AwayResetMinutes", _awayResetMinutes);
            Positive(errors, "RollIntervalMinutes", _rollIntervalMinutes);
            if (!(_graceMinutes >= 0f && _graceMinutes <= _slowStartMinutes)) errors.Add("GraceMinutes: must be >= 0 and <= SlowStartMinutes");
            if (!(_slowStartMinutes < _fastStartMinutes)) errors.Add("SlowStartMinutes: must be < FastStartMinutes");
            if (!(_baseChance >= 0f && _baseChance <= _fastStartChance)) errors.Add("BaseChance: must be in [0, FastStartChance]");
            if (!(_fastStartChance <= _maxChance && _maxChance <= 1f)) errors.Add("MaxChance: must be >= FastStartChance and <= 1");
            if (!(_fastStepChance >= 0f && _fastStepChance <= 1f)) errors.Add("FastStepChance: must be in [0, 1]");
            if (!(_rainArrivalMultiplier >= 1f)) errors.Add("RainArrivalMultiplier: must be >= 1");
        }

        private static void Positive(List<string> errors, string field, float value)
        {
            if (!(value > 0f)) errors.Add($"{field}: must be > 0");
        }

        private static void CheckList<T>(List<string> errors, string field, T[] items, Action<T, string> checkItem)
            where T : UnityEngine.Object
        {
            if (items == null || items.Length == 0)
            {
                errors.Add($"{field}: must not be empty");
                return;
            }

            for (var i = 0; i < items.Length; i++)
            {
                if (items[i] == null) errors.Add($"{field}[{i}]: missing reference");
                else checkItem?.Invoke(items[i], $"{field}[{i}]");
            }
        }

        private void CheckUpgrades(List<string> errors)
        {
            if (_upgrades == null)
            {
                errors.Add("Upgrades: missing catalog");
                return;
            }

            foreach (var error in _upgrades.Validate()) errors.Add($"Upgrades: {error}");

            var seen = new HashSet<UpgradeEffect>();
            for (var i = 0; i < _upgrades.Items.Count; i++)
            {
                var upgrade = _upgrades.Items[i];
                if (upgrade == null) continue;
                if (!seen.Add(upgrade.Effect)) errors.Add($"Upgrades: more than one upgrade has Effect {upgrade.Effect}");
                foreach (var error in upgrade.Validate()) errors.Add($"Upgrades[{i}] ({upgrade.Id}): {error}");
            }
        }

        private void CheckFurniture(List<string> errors)
        {
            if (_furniture == null)
            {
                errors.Add("Furniture: missing catalog");
                return;
            }

            foreach (var error in _furniture.Validate()) errors.Add($"Furniture: {error}");
            foreach (var kind in new[] { FurnitureKind.Table, FurnitureKind.Kitchen, FurnitureKind.Cashier })
                if (_furniture.OfKind(kind) == null) errors.Add($"Furniture: no {kind} definition");
            for (var i = 0; i < _furniture.Items.Count; i++)
            {
                var item = _furniture.Items[i];
                if (item == null) continue;
                foreach (var error in item.Validate()) errors.Add($"Furniture[{i}] ({item.Id}): {error}");
            }

            if (_tableDefaults == null || _tableDefaults.Length < _baseTables) errors.Add("TableDefaults: must have a slot for every table");
            if (_cameraSize <= 0f) errors.Add("CameraSize: must be > 0");
            if (_minCameraSize <= 0f) errors.Add("MinCameraSize: must be > 0");
            if (_floorFitWidth <= 0f) errors.Add("FloorFitWidth: must be > 0");
            if (_panLimit < 0f) errors.Add("PanLimit: must be >= 0");
        }

        private void OnValidate()
        {
            foreach (var error in Validate()) Debug.LogWarning($"{name} - {error}", this);
        }
    }
}
