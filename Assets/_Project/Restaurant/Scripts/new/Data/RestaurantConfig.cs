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
        [SerializeField] private UpgradeCatalog _upgrades;
        [SerializeField] private FurnitureCatalog _furniture;
        // Khách quen, sự kiện, mini game (spec redesign 6, 9); null = không có khách iconic/sự kiện (save và test cũ vẫn chạy).
        [SerializeField] private IconicConfig _iconic;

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
        // Số món trong thực đơn lúc chưa mua Thực đơn mở món: lấy từ đầu danh sách Dishes.
        [SerializeField] private int _baseMenuDishes = 3;

        [Header("Thời gian gốc")]
        [SerializeField] private float _serveSeconds = 4f;
        [SerializeField] private float _eatSeconds = 8f;
        [SerializeField] private float _cashierSeconds = 3f;

        [Header("Chất lượng")]
        [SerializeField] private float _dailyGoalSeconds = 300f;
        // Phục vụ nhanh (spec redesign 4.5): cửa sổ N khách gần nhất; khách có chờ món < tỉ lệ này × kiên nhẫn gốc thì tính là nhanh.
        [SerializeField] private int _fastServeWindow = 20;
        [SerializeField] private float _fastServeRatio = 0.5f;
        // Bảng tác dụng của điểm chung (spec 4.3), nội suy từng đoạn. CHỜ USER DUYỆT số liệu.
        [SerializeField] private QualityTier[] _qualityTiers =
        {
            new() { Score = 0f, ArrivalIntervalMultiplier = 1.4f, PatienceMultiplier = 0.7f, CoinBonus = 0f, PotionChanceMultiplier = 1f },
            new() { Score = 50f, ArrivalIntervalMultiplier = 1f, PatienceMultiplier = 1f, CoinBonus = 0.10f, PotionChanceMultiplier = 1.1f },
            new() { Score = 100f, ArrivalIntervalMultiplier = 0.7f, PatienceMultiplier = 1.3f, CoinBonus = 0.25f, PotionChanceMultiplier = 1.25f },
        };

        [Header("Nội thất")]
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

        [Header("Độ bẩn (spec redesign 4.4, CHỜ USER DUYỆT)")]
        [SerializeField] private float _dirtPerCustomer = 1.5f;
        // Cộng thêm cho mỗi khách khi mưa, trừ khi mục Thời tiết xấu đạt ngưỡng dưới.
        [SerializeField] private float _dirtPerRainyCustomer = 1f;
        [SerializeField] private float _rainShieldScore = 50f;

        [Header("AFK")]
        [SerializeField] private float _afkMaxHours = 12f;
        // Thu AFK = thu nhập lý thuyết × hệ số này (spec redesign 7). CHỜ USER DUYỆT (đề xuất 0,3).
        [SerializeField] private float _afkFixedFactor = 0.3f;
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
        // Trần Coin/phút của lệnh tạm ReportRestaurantCoin (spec Item 7.6) = 2 × 60/(15 × 0.59 × 0.7) khách/phút × 40 × 1,5 × 1,5 × 1,25 Coin ≈ 2 × 1090.
        [SerializeField] private long _coinPerMinuteCap = 2180;

        public IReadOnlyList<DishDefinition> Dishes => _dishes;
        public IReadOnlyList<CustomerDefinition> Customers => _customers;
        public UpgradeCatalog Upgrades => _upgrades;
        public FurnitureCatalog Furniture => _furniture;
        public IconicConfig Iconic => _iconic;
        public int FastServeWindow => _fastServeWindow;
        public float FastServeRatio => _fastServeRatio;
        public IReadOnlyList<QualityTier> QualityTiers => _qualityTiers;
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
        public int BaseMenuDishes => _baseMenuDishes;
        public float DirtPerCustomer => _dirtPerCustomer;
        public float DirtPerRainyCustomer => _dirtPerRainyCustomer;
        public float RainShieldScore => _rainShieldScore;
        public float ServeSeconds => _serveSeconds;
        public float EatSeconds => _eatSeconds;
        public float CashierSeconds => _cashierSeconds;
        public float DailyGoalSeconds => _dailyGoalSeconds;
        public float AfkMaxHours => _afkMaxHours;
        public float AfkFixedFactor => _afkFixedFactor;
        public float AfkPopupMinSeconds => _afkPopupMinSeconds;
        public float AutosaveSeconds => _autosaveSeconds;
        public long CoinPerMinuteCap => _coinPerMinuteCap;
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

            Positive(errors, "BaseTables", _baseTables);
            Positive(errors, "BaseCookSlots", _baseCookSlots);
            Positive(errors, "BaseServeSlots", _baseServeSlots);
            Positive(errors, "BaseCashierSlots", _baseCashierSlots);
            Positive(errors, "MaxCast", _maxCast);
            Positive(errors, "BaseArrivalInterval", _baseArrivalInterval);
            Positive(errors, "ServeSeconds", _serveSeconds);
            Positive(errors, "EatSeconds", _eatSeconds);
            Positive(errors, "CashierSeconds", _cashierSeconds);

            if (!(_afkFixedFactor >= 0f && _afkFixedFactor < 1f)) errors.Add("AfkFixedFactor: must be in [0, 1)");
            if (_fastServeWindow < 1) errors.Add("FastServeWindow: must be >= 1");
            if (!(_fastServeRatio > 0f && _fastServeRatio <= 1f)) errors.Add("FastServeRatio: must be in (0, 1]");
            CheckQualityTiers(errors);
            Positive(errors, "AfkMaxHours", _afkMaxHours);

            Positive(errors, "AutosaveSeconds", _autosaveSeconds);
            // 0 ở ba field này lọt qua mà làm chất lượng NaN, mọi khách bỏ về, hoặc popup mất số giây vắng.
            Positive(errors, "DailyGoalSeconds", _dailyGoalSeconds);
            Positive(errors, "AfkPopupMinSeconds", _afkPopupMinSeconds);
            if (_maxWaitingLine < 1) errors.Add("MaxWaitingLine: must be >= 1");
            if (_baseMenuDishes < 1) errors.Add("BaseMenuDishes: must be >= 1");
            if (_dirtPerCustomer < 0f) errors.Add("DirtPerCustomer: must be >= 0");
            if (_dirtPerRainyCustomer < 0f) errors.Add("DirtPerRainyCustomer: must be >= 0");
            if (_rainShieldScore < 0f || _rainShieldScore > 100f) errors.Add("RainShieldScore: must be in [0, 100]");

            CheckWeather(errors);
            if (_iconic != null)
                foreach (var error in _iconic.Validate()) errors.Add($"Iconic.{error}");
            CheckUpgrades(errors);
            CheckFurniture(errors);
            return errors;
        }

        private void CheckQualityTiers(List<string> errors)
        {
            if (_qualityTiers == null || _qualityTiers.Length < 2)
            {
                errors.Add("QualityTiers: needs at least 2 tiers");
                return;
            }

            if (_qualityTiers[0].Score != 0f || _qualityTiers[_qualityTiers.Length - 1].Score != 100f)
                errors.Add("QualityTiers: first tier must be at score 0 and last at 100");
            for (var i = 0; i < _qualityTiers.Length; i++)
            {
                var tier = _qualityTiers[i];
                if (i > 0 && !(tier.Score > _qualityTiers[i - 1].Score)) errors.Add($"QualityTiers[{i}].Score: must be greater than the previous tier");
                if (!(tier.ArrivalIntervalMultiplier > 0f)) errors.Add($"QualityTiers[{i}].ArrivalIntervalMultiplier: must be > 0");
                if (!(tier.PatienceMultiplier > 0f)) errors.Add($"QualityTiers[{i}].PatienceMultiplier: must be > 0");
                if (!(tier.CoinBonus >= 0f)) errors.Add($"QualityTiers[{i}].CoinBonus: must be >= 0");
                if (!(tier.PotionChanceMultiplier >= 0f)) errors.Add($"QualityTiers[{i}].PotionChanceMultiplier: must be >= 0");
            }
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
