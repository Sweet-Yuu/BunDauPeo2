using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Nối mô phỏng với ví, Roster và save. Thuần C#: RestaurantRunner chỉ gọi Update mỗi khung.
    public sealed class RestaurantService
    {
        private readonly RestaurantConfig _config;
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly Roster _roster;
        private readonly Func<bool> _persist;
        private readonly LevelConfig _levelConfig;
        private readonly bool _levelConfigValid;
        private readonly System.Random _random;
        // double: cộng 0,1f nhiều lần bằng float sẽ lệch khỏi mốc 60 giây.
        private double _autosaveTimer;

        public RestaurantService(RestaurantConfig config, PlayerSave save, Wallet wallet, Roster roster, System.Random random, IClock clock,
            LevelConfig levelConfig, Func<bool> persist)
        {
            _levelConfig = levelConfig ?? throw new ArgumentNullException(nameof(levelConfig));
            _levelConfigValid = levelConfig.Validate().Count == 0;
            _random = random;
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));

            var errors = config.Validate();
            IsRunning = errors.Count == 0;
            if (!IsRunning) Debug.LogError($"{nameof(RestaurantService)}: invalid config, restaurant not running:\n- {string.Join("\n- ", errors)}");

            Simulation = new RestaurantSimulation(config, random);
            Quality = new RestaurantQuality(save, config, clock ?? throw new ArgumentNullException(nameof(clock)), () => Furniture?.DecorPoints ?? 0.0);
            Incidents = new IncidentDirector(config, random, Simulation, Quality, () => Staffing.Count);
            Weather = new WeatherService(config, save, clock, random, persist);
            Afk = new AfkService(save, wallet, config, clock, Quality, () => Estimate.CoinsPerSecond, levelConfig, persist);
            Staffing = new StaffingService(roster, config);
            // Catalog thiếu là lỗi cấu hình (đã báo ở trên): không có dịch vụ nâng cấp, view phải kiểm null.
            if (config.Upgrades != null) Upgrades = new UpgradeService(save, wallet, config.Upgrades, persist);
            // Như Upgrades: catalog thiếu thì không có dịch vụ nội thất và điểm trang trí = 0.
            if (config.Furniture != null) Furniture = new FurnitureService(save, wallet, config, () => Profile.Tables, persist);
            // Save cũ có thể có hơn MaxStaff nhân viên (ô nâng cấp tới 3 mỗi vai): giữ người đầu, lưu lại qua đường persist.
            if (IsRunning && roster.TrimStaff(config.MaxStaff) > 0) TryPersist();
            RebuildProfile();

            Simulation.CustomerPaid += OnCustomerPaid;
            roster.Changed += OnRosterChanged;
            if (Upgrades != null) Upgrades.Changed += OnRosterChanged;

            // Cấu hình lỗi thì Estimate = 0 và AFK đứng yên, giữ nguyên số đã có trong save.
            // Weather.CatchUp cũng chỉ chạy khi cấu hình đúng: AwayResetMinutes hỏng không được xoá bộ đếm hay ghi mốc (L-016).
            if (IsRunning)
            {
                Afk.CatchUp();
                Weather.CatchUp();
            }
        }

        public RestaurantConfig Config => _config;
        public bool IsRunning { get; }
        public RestaurantSimulation Simulation { get; }
        public StaffingService Staffing { get; }
        public UpgradeService Upgrades { get; }
        public FurnitureService Furniture { get; }
        public RestaurantQuality Quality { get; }
        public IncidentDirector Incidents { get; }
        public AfkService Afk { get; }
        public WeatherService Weather { get; }
        public RestaurantProfile Profile { get; private set; }
        public IncomeEstimate Estimate { get; private set; }
        public bool IsPresent { get; private set; }

        public event Action ProfileChanged;

        // Sau khi ResetRuntime xoá trạng thái chạy: popup đang mở giữ số cũ (vd. "Đã nhận X Coin") phải tự đóng.
        public event Action RuntimeReset;

        public void SetPresent(bool present)
        {
            IsPresent = present;
            Incidents.SetPresent(present);
        }

        public void Update(float unscaledDt)
        {
            if (!IsRunning) return;

            Weather.Update(unscaledDt);
            Simulation.ArrivalSlowdown = Weather.ArrivalSlowdown;
            Simulation.Tick(unscaledDt);
            Incidents.Update(unscaledDt);
            if (IsPresent) Quality.RecordPresence(unscaledDt);
            _autosaveTimer += unscaledDt;
            if (_autosaveTimer < _config.AutosaveSeconds) return;

            // Lưu lỗi thì thử lại ở chu kỳ sau thay vì mỗi khung.
            _autosaveTimer -= _config.AutosaveSeconds;
            // Heartbeat trước persist để file save luôn mang mốc mới: app bị kill chỉ lệch tối đa một chu kỳ.
            Afk.Heartbeat();
            Weather.Heartbeat();
            try
            {
                if (!_persist()) Debug.LogWarning($"{nameof(RestaurantService)}: autosave did not complete.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{nameof(RestaurantService)}: autosave failed: {e.Message}");
            }
        }

        // GameBootstrap gọi OnAppPause TRƯỚC Persist để file mang mốc Heartbeat mới.
        public void OnAppPause()
        {
            Incidents.Cancel();
            if (!IsRunning) return;
            Afk.Heartbeat();
            Weather.Heartbeat();
        }

        public void OnAppResume()
        {
            if (!IsRunning) return;
            Afk.CatchUp();
            Weather.CatchUp();
        }

        // Dữ liệu trong PlayerSave đã bị ghi đè trước khi gọi; ở đây chỉ xoá trạng thái chạy.
        public void ResetRuntime()
        {
            Simulation.Reset();
            Incidents.Reset();
            Simulation.ArrivalSlowdown = 1;
            Weather.ResetRuntime();
            Afk.TakePendingAbsence();
            _autosaveTimer = 0;
            // Save đã bị ghi đè: bố cục về mặc định, view vẽ lại trước khi chế độ đặt thoát (RuntimeReset).
            Furniture?.Refresh();
            RuntimeReset.SafeInvoke();
        }

        private void TryPersist()
        {
            try
            {
                if (!_persist()) Debug.LogWarning($"{nameof(RestaurantService)}: save after trimming staff did not complete.");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{nameof(RestaurantService)}: save after trimming staff failed: {e.Message}");
            }
        }

        private void OnRosterChanged()
        {
            RebuildProfile();
            // Số bàn đổi thì bố cục resolve lại (bàn mới lấy ô mặc định hoặc ô trống đầu tiên).
            Furniture?.Refresh();
            ProfileChanged.SafeInvoke();
        }

        private void RebuildProfile()
        {
            Profile = RestaurantProfile.Build(_config, _save, _roster);
            // Cấu hình lỗi (vd. số bàn âm) làm SetProfile ném lỗi ngay trong Awake của Boot; mô phỏng không chạy nên không cần hồ sơ.
            if (IsRunning) Simulation.SetProfile(Profile);
            // Cấu hình lỗi có thể làm công thức chia cho 0 hoặc duyệt danh sách rỗng.
            Estimate = IsRunning ? IncomeCalculator.Estimate(_config, Profile) : default;
        }

        // Khách trả tiền có xác suất rơi 1 thuốc EXP; dùng nguồn ngẫu nhiên của service để test được.
        private void OnCustomerPaid(int customerId, long coins)
        {
            _wallet.Add(CurrencyType.Coin, coins);
            if (_levelConfigValid && _random.Next(100) < _levelConfig.RestaurantPotionChancePercent)
                _wallet.Add(CurrencyType.ExpPotion, 1);
        }
    }
}
