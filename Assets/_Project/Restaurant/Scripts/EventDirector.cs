using System;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    // Những gì khách sự kiện cần từ quán; RestaurantService cài đặt, test dùng bản giả.
    public interface IEventWorld
    {
        double Quality(QualityCategory category);
        // Thu nhập lý thuyết mỗi giây (để quy "phút thu nhập" ra Coin).
        double CoinsPerSecond { get; }
        bool TrySpend(long coins);
        void Add(long coins);
        void AddDirt(double amount);
    }

    public sealed class ActiveEvent
    {
        internal ActiveEvent(EventDefinition definition, float seconds)
        {
            Definition = definition;
            Remaining = seconds;
        }

        public EventDefinition Definition { get; }
        public float Remaining { get; internal set; }
    }

    // Khách sự kiện (spec redesign 6.4): đứng ở cửa, popup 2–3 lựa chọn; không chiếm bàn, không có thân thiết, không mini game.
    // Như iconic, chỉ đếm giờ khi người chơi ở màn quán (present); sinh theo lượt khách đến (RestaurantService.RollArrival).
    public sealed class EventDirector
    {
        private const float Epsilon = 1e-4f;

        private readonly IconicConfig _config;
        private readonly IEventWorld _world;
        private readonly Random _random;
        // Chưa có iconic nào: coi như đã cách rất lâu.
        private float _sinceIconic = float.MaxValue / 2f;
        private float _patienceLeft;
        private float _arrivalLeft;

        public EventDirector(IconicConfig config, IEventWorld world, Random random)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public ActiveEvent Active { get; private set; }
        public event Action Opened;
        public event Action Closed;

        // Hệ số tạm lên kiên nhẫn khách thường (≤ 1) và khoảng cách khách đến (≥ 1); 1 khi không có hiệu ứng.
        public float PatienceFactor => _patienceLeft > 0f ? _config.PatienceFactor : 1f;
        public float ArrivalFactor => _arrivalLeft > 0f ? _config.ArrivalFactor : 1f;

        public void NotifyIconicSpawned() => _sinceIconic = 0f;

        public void Tick(float dt, bool present)
        {
            if (!present || !(dt > 0f)) return;
            _patienceLeft = Math.Max(0f, _patienceLeft - dt);
            _arrivalLeft = Math.Max(0f, _arrivalLeft - dt);
            if (_sinceIconic < float.MaxValue / 4f) _sinceIconic += dt;
            if (Active != null)
            {
                Active.Remaining -= dt;
                if (Active.Remaining <= Epsilon) Apply(Active.Definition.Choices[Active.Definition.Choices.Length - 1]);
                return;
            }
        }

        // Xác suất một lượt khách đến là khách sự kiện (spec 6.4, user chốt 2026-12-10): EventChance; 0 khi đang có sự kiện
        // (tối đa 1 cùng lúc) hoặc vừa có khách iconic chưa đủ EventGapAfterIconicSeconds.
        public double ArrivalChance() =>
            Active != null || _sinceIconic < _config.EventGapAfterIconicSeconds - Epsilon ? 0.0 : _config.EventChance;

        // Mở một sự kiện (`pick` ∈ [0, 1) chọn loại); false nếu đang có sự kiện.
        public bool Spawn(double pick)
        {
            if (Active != null) return false;
            var events = _config.Events;
            var index = Math.Min((int)(pick * events.Count), events.Count - 1);
            Active = new ActiveEvent(events[index], _config.EventChoiceSeconds);
            Opened.SafeInvoke();
            return true;
        }

        // Lựa chọn miễn phí chỉ mở khi mục chất lượng liên quan đủ ngưỡng.
        public bool ChoiceAvailable(int index)
        {
            if (Active == null || index < 0 || index >= Active.Definition.Choices.Length) return false;
            var choice = Active.Definition.Choices[index];
            return choice.Kind != EventChoiceKind.Free || _world.Quality(Active.Definition.Category) >= _config.FreeChoiceThreshold;
        }

        public long CostOf(int index) =>
            Active == null ? 0 : (long)Math.Round(Active.Definition.Choices[index].CostMinutes * 60.0 * _world.CoinsPerSecond, MidpointRounding.AwayFromZero);

        // false: lựa chọn đang khoá hoặc không đủ Coin; sự kiện vẫn mở.
        public bool Choose(int index)
        {
            if (!ChoiceAvailable(index)) return false;
            var choice = Active.Definition.Choices[index];
            var cost = CostOf(index);
            if (cost > 0 && !_world.TrySpend(cost)) return false;
            Apply(choice);
            return true;
        }

        // Dọn trạng thái chạy (Reset Save Data): không hiệu ứng, bốc lại khoảng chờ.
        public void Clear()
        {
            var wasOpen = Active != null;
            Active = null;
            _patienceLeft = 0f;
            _arrivalLeft = 0f;
            _sinceIconic = float.MaxValue / 2f;
            if (wasOpen) Closed.SafeInvoke();
        }

        private void Apply(EventChoice choice)
        {
            if (choice.RewardMinutes > 0f)
                _world.Add((long)Math.Round(choice.RewardMinutes * 60.0 * _world.CoinsPerSecond, MidpointRounding.AwayFromZero));
            if (choice.DirtDelta != 0f) _world.AddDirt(choice.DirtDelta);
            if (choice.Effect == EventEffect.PatienceSlow) _patienceLeft = _config.EventEffectSeconds;
            if (choice.Effect == EventEffect.ArrivalSlow) _arrivalLeft = _config.EventEffectSeconds;
            Active = null;
            Closed.SafeInvoke();
        }
    }
}
