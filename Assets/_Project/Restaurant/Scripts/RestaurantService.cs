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
        private bool _attention = true;
        private IncomeEstimate _estimate;
        private double _estimateTotal;
        private bool _estimateStale = true;

        public RestaurantService(RestaurantConfig config, PlayerSave save, Wallet wallet, Roster roster, System.Random random, IClock clock,
            LevelConfig levelConfig, Func<bool> persist, PlayerLevelService playerLevel = null, System.Random iconicRandom = null)
        {
            _levelConfig = levelConfig ?? throw new ArgumentNullException(nameof(levelConfig));
            _levelConfigValid = levelConfig.Validate().Count == 0;
            _random = random;
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            // Dùng chung bản của game (nhận Changed khi lên cấp); không có thì tự dựng bản chỉ đọc từ save.
            PlayerLevel = playerLevel ?? new PlayerLevelService(save, wallet, levelConfig, persist);

            var errors = config.Validate();
            IsRunning = errors.Count == 0;
            if (!IsRunning) Debug.LogError($"{nameof(RestaurantService)}: invalid config, restaurant not running:\n- {string.Join("\n- ", errors)}");

            Simulation = new RestaurantSimulation(config, random);
            Hygiene = new HygieneModel(save, config);
            Quality = new RestaurantQuality(save, config, clock ?? throw new ArgumentNullException(nameof(clock)),
                category => Furniture?.PlacedPoints(category) ?? 0.0, () => Weather?.IsRaining ?? false, () => Hygiene.Dirt);
            Weather = new WeatherService(config, save, clock, random, persist);
            Afk = new AfkService(save, wallet, config, clock, () => Estimate.CoinsPerSecond, levelConfig, persist);
            // Catalog thiếu là lỗi cấu hình (đã báo ở trên): không có dịch vụ nâng cấp, view phải kiểm null.
            if (config.Upgrades != null) Upgrades = new UpgradeService(save, wallet, config.Upgrades, persist, () => PlayerLevel.Level);
            // Như Upgrades: catalog thiếu thì không có dịch vụ nội thất và điểm trang trí = 0.
            if (config.Furniture != null) Furniture = new FurnitureService(save, wallet, config, () => Profile.Tables, persist, () => PlayerLevel.Level);
            RebuildProfile();

            // Khách quen và sự kiện (spec redesign 6): RNG riêng để không đổi thứ tự bốc của mô phỏng (hợp đồng RNG ở RestaurantSimulation).
            if (config.Iconic != null)
            {
                var directorRandom = _directorRandom = iconicRandom ?? new System.Random();
                Affinity = new AffinityService(save, wallet, config.Iconic, persist, Furniture != null ? Furniture.Grant : null);
                Iconic = new IconicDirector(config.Iconic, Simulation, Affinity, wallet);
                Events = new EventDirector(config.Iconic, new EventWorld(this), directorRandom);
                Iconic.GuestArrived += _ => Events.NotifyIconicSpawned();
                Simulation.ArrivalHook = RollArrival;
                Affinity.StoryOpened += StoryUnlocks.Enqueue;
            }
            Simulation.CustomerPaid += OnCustomerPaid;
            Simulation.ServeRated += Quality.RecordServe;
            roster.Changed += OnRosterChanged;
            // Lên cấp mở sàn/sân mới và nội thất: bắt view vẽ lại.
            PlayerLevel.Changed += OnPlayerLevelChanged;
            if (Upgrades != null) Upgrades.Changed += OnRosterChanged;

            // Cấu hình lỗi thì Estimate = 0 và AFK đứng yên, giữ nguyên số đã có trong save.
            // Weather.CatchUp cũng chỉ chạy khi cấu hình đúng: AwayResetMinutes hỏng không được xoá bộ đếm hay ghi mốc (L-016).
            if (IsRunning)
            {
                Afk.ApplyOfflineReport();
                Weather.CatchUp();
            }
        }

        public PlayerLevelService PlayerLevel { get; }
        public HygieneModel Hygiene { get; }
        // Xác suất rơi thuốc EXP mỗi khách trả tiền (%), đã nhân hệ số chất lượng.
        public double PotionChancePercent => _levelConfigValid ? _levelConfig.RestaurantPotionChancePercent * Quality.Effect.PotionChance : 0.0;
        public RestaurantConfig Config => _config;
        public bool IsRunning { get; }
        public RestaurantSimulation Simulation { get; }
        public UpgradeService Upgrades { get; }
        public FurnitureService Furniture { get; }
        public RestaurantQuality Quality { get; }
        public AfkService Afk { get; }
        // Null khi RestaurantConfig không có IconicConfig.
        public AffinityService Affinity { get; }
        // Đoạn cốt truyện vừa mở khoá chờ popup "Cốt truyện mới!" (StoryUnlockPresenter lấy ra khi không popup nào chặn).
        public StoryUnlockQueue StoryUnlocks { get; } = new();
        public IconicDirector Iconic { get; }
        public EventDirector Events { get; }
        public WeatherService Weather { get; }
        public RestaurantProfile Profile { get; private set; }
        // Thu nhập lý thuyết theo hồ sơ và điểm chất lượng hiện tại; tính lại khi một trong hai đổi.
        public IncomeEstimate Estimate
        {
            get
            {
                if (!IsRunning) return default;
                var total = Quality.Total;
                if (_estimateStale || total != _estimateTotal)
                {
                    _estimateTotal = total;
                    _estimateStale = false;
                    _estimate = IncomeCalculator.Estimate(_config, Profile, Quality.Effect);
                }

                return _estimate;
            }
        }
        public bool IsPresent { get; private set; }

        public event Action ProfileChanged;

        // Sau khi ResetRuntime xoá trạng thái chạy: popup đang mở giữ số cũ (vd. "Đã nhận X Coin") phải tự đóng.
        public event Action RuntimeReset;

        private System.Random _directorRandom;

        // Mỗi khách đến quán bốc một lần: iconic / sự kiện / thường (ArrivalRoll). Chỉ khi người chơi đang nhìn quán; true = lượt này không sinh khách thường.
        private bool RollArrival()
        {
            if (!IsWatching || Iconic == null) return false;
            switch (ArrivalRoll.Decide(_directorRandom.NextDouble(), Iconic.ArrivalChance(), Events.ArrivalChance()))
            {
                case ArrivalKind.Iconic: return Iconic.Spawn(_directorRandom.NextDouble()) != null;
                case ArrivalKind.Event: return Events.Spawn(_directorRandom.NextDouble());
                default: return false;
            }
        }

        public void SetPresent(bool present) => IsPresent = present;

        // Người chơi đang nhìn màn quán (không trang toàn màn, không tab khác): đếm ngược khách quen và sự kiện chỉ chạy khi đúng (spec 6.2.2).
        // Một chủ duy nhất (IconicWorldView) nên dùng bool; mặc định true để test và chế độ không có hub vẫn chạy.
        public void SetAttention(bool attention) => _attention = attention;
        public bool IsWatching => IsPresent && _attention;

        private bool _giftsClaimed;

        public void Update(float unscaledDt)
        {
            if (!IsRunning) return;

            if (!_giftsClaimed)
            {
                _giftsClaimed = true;
                Affinity?.ClaimPendingGifts(); // save cũ đã ở mức 4 trước khi có quà: nhận bù một lần
            }

            Weather.Update(unscaledDt);
            Simulation.ArrivalSlowdown = Weather.ArrivalSlowdown;
            var effect = Quality.Effect;
            Simulation.ArrivalQuality = effect.ArrivalInterval * (Events?.ArrivalFactor ?? 1f);
            Simulation.PatienceQuality = effect.Patience * (Events?.PatienceFactor ?? 1f);
            Simulation.CoinBonus = effect.CoinBonus;
            Simulation.Tick(unscaledDt);
            Hygiene.Tick(unscaledDt, Furniture?.CleaningPerSecond ?? 0.0);
            Iconic?.Tick(unscaledDt, IsWatching);
            Events?.Tick(unscaledDt, IsWatching);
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
            if (!IsRunning) return;
            Afk.Heartbeat();
            Weather.Heartbeat();
        }

        public void OnAppResume()
        {
            if (!IsRunning) return;
            Afk.ApplyOfflineReport();
            Weather.CatchUp();
        }

        // Dữ liệu trong PlayerSave đã bị ghi đè trước khi gọi; ở đây chỉ xoá trạng thái chạy.
        public void ResetRuntime()
        {
            Simulation.Reset();
            Simulation.ArrivalSlowdown = 1;
            Simulation.ArrivalQuality = 1;
            Simulation.PatienceQuality = 1;
            Simulation.CoinBonus = 0;
            Weather.ResetRuntime();
            Iconic?.Clear();
            Events?.Clear();
            Afk.TakePendingReport();
            _autosaveTimer = 0;
            // Save đã bị ghi đè: bố cục về mặc định, view vẽ lại trước khi chế độ đặt thoát (RuntimeReset).
            Furniture?.Refresh();
            RuntimeReset.SafeInvoke();
        }

        private sealed class EventWorld : IEventWorld
        {
            private readonly RestaurantService _service;

            public EventWorld(RestaurantService service) => _service = service;

            public double Quality(QualityCategory category) => _service.Quality.Score(category);
            public double CoinsPerSecond => _service.Estimate.CoinsPerSecond;
            public bool TrySpend(long coins) => _service._wallet.TrySpend(new CurrencyAmount(CurrencyType.Coin, coins));
            public void Add(long coins) => _service._wallet.Add(CurrencyType.Coin, coins);
            public void AddDirt(double amount) => _service.Hygiene.Add(amount);
        }

        private void OnRosterChanged()
        {
            RebuildProfile();
            // Số bàn đổi thì bố cục resolve lại (bàn mới lấy ô mặc định hoặc ô trống đầu tiên).
            Furniture?.Refresh();
            ProfileChanged.SafeInvoke();
        }

        private void OnPlayerLevelChanged() => Furniture?.Refresh();

        private void RebuildProfile()
        {
            Profile = RestaurantProfile.Build(_config, _save, _roster);
            // Cấu hình lỗi (vd. số bàn âm) làm SetProfile ném lỗi ngay trong Awake của Boot; mô phỏng không chạy nên không cần hồ sơ.
            if (IsRunning) Simulation.SetProfile(Profile);
            _estimateStale = true;
        }

        // Khách trả tiền có xác suất rơi 1 thuốc EXP (nhân theo điểm chất lượng); dùng nguồn ngẫu nhiên của service để test được.
        private void OnCustomerPaid(int customerId, long coins)
        {
            _wallet.Add(CurrencyType.Coin, coins);
            Hygiene.CustomerLeft(Weather.IsRaining, Quality.Score(QualityCategory.BadWeather));
            // Phần trăm × 100 để giữ độ phân giải 0,01% (3,3%, 3,75%) mà vẫn dùng một lần Next.
            if (_levelConfigValid && _random.Next(10000) < _levelConfig.RestaurantPotionChancePercent * 100.0 * Quality.Effect.PotionChance)
                _wallet.Add(CurrencyType.ExpPotion, 1);
        }
    }
}
