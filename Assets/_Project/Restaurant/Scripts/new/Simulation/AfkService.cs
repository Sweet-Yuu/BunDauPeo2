using System;
using BunDauPeo.Characters;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    // Kết quả một lần vắng đủ dài: Coin và thuốc EXP đã được cộng vào ví. Saved = false khi lưu lỗi (lần lưu sau thử lại).
    public readonly struct AfkReport
    {
        public AfkReport(double absenceSeconds, long coins, long potions, bool capped, bool saved)
        {
            AbsenceSeconds = absenceSeconds;
            Coins = coins;
            Potions = potions;
            Capped = capped;
            Saved = saved;
        }

        public double AbsenceSeconds { get; }
        public long Coins { get; }
        public long Potions { get; }
        // Vắng lâu hơn trần: phần dư mất.
        public bool Capped { get; }
        public bool Saved { get; }
    }

    // AFK theo spec redesign 7: thoát/ra nền thì chốt thu nhập lý thuyết/giây (đã gồm điểm chất lượng lúc thoát); mở lại sau
    // đủ lâu thì thu = lý thuyết × hệ số cố định, TỰ CỘNG ví. Trạng thái cần lưu nằm trong PlayerSave.Afk; đọc `_save.Afk`
    // mỗi lần vì Reset ghi đè save tại chỗ. Báo cáo đang chờ hiện không lưu (view lấy một lần).
    public sealed class AfkService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly RestaurantConfig _config;
        private readonly IClock _clock;
        private readonly Func<double> _currentIncomePerSecond;
        private readonly LevelConfig _levelConfig;
        private readonly bool _levelConfigValid;
        private readonly Func<bool> _persist;
        private AfkReport? _pending;

        public AfkService(PlayerSave save, Wallet wallet, RestaurantConfig config, IClock clock,
            Func<double> currentIncomePerSecond, LevelConfig levelConfig, Func<bool> persist)
        {
            _levelConfig = levelConfig ?? throw new ArgumentNullException(nameof(levelConfig));
            _levelConfigValid = levelConfig.Validate().Count == 0;
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _currentIncomePerSecond = currentIncomePerSecond ?? throw new ArgumentNullException(nameof(currentIncomePerSecond));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
        }

        private double MaxSeconds => _config.AfkMaxHours * 3600.0;

        // Rate chốt ở đây (không đọc lại lúc mở game), để không gian lận bằng cách xếp người giỏi sát lúc quay lại.
        public void Heartbeat()
        {
            var rate = _currentIncomePerSecond();
            _save.Afk.LastActiveUtcTicks = _clock.UtcNow.Ticks;
            _save.Afk.RatePerSecond = rate > 0 ? rate : 0;
        }

        // Gọi lúc mở game và lúc quay lại từ nền. Tiêu thụ khoảng vắng đúng một lần: gọi lại liền sau trả null.
        // Vắng dưới AfkPopupMinSeconds thì không có thưởng (chỉ dời mốc).
        public AfkReport? ApplyOfflineReport()
        {
            var afk = _save.Afk;
            var now = _clock.UtcNow.Ticks;
            if (afk.LastActiveUtcTicks == 0)
            {
                afk.LastActiveUtcTicks = now;
                return null;
            }

            var elapsed = Math.Max(0.0, (now - afk.LastActiveUtcTicks) / (double)TimeSpan.TicksPerSecond);
            afk.LastActiveUtcTicks = now;
            if (elapsed < _config.AfkPopupMinSeconds) return null;

            var counted = Math.Min(elapsed, MaxSeconds);
            // Save cũ còn "Coin lý thuyết đang chờ" (chưa thu): gộp vào lần này một lần rồi về 0.
            var theoretical = afk.RatePerSecond * counted + afk.PendingTheoretical;
            afk.PendingTheoretical = 0;
            var coins = ToCoins(theoretical * _config.AfkFixedFactor);
            // Quán không kiếm tiền (rate 0) thì không có gì để báo.
            if (coins <= 0) return null;
            _wallet.Add(CurrencyType.Coin, coins);
            var potions = ConvertCoinsToPotions(coins);
            _save.AfkCollected = true;
            // Lưu lỗi thì giữ nguyên bộ nhớ (đã cộng Coin); lần lưu sau thử lại.
            var report = new AfkReport(elapsed, coins, potions, elapsed > MaxSeconds, _persist());
            _pending = report;
            return report;
        }

        public AfkReport? TakePendingReport()
        {
            var report = _pending;
            _pending = null;
            return report;
        }

        private static long ToCoins(double value)
        {
            var coins = Math.Floor(value);
            return coins >= long.MaxValue ? long.MaxValue : coins > 0 ? (long)coins : 0;
        }

        // Coin quy ra thuốc EXP; phần chưa đủ 1 thuốc nằm lại ở AfkPotionRemainderCoin. Config lỗi: bỏ phần thuốc, giữ dư cũ.
        private long ConvertCoinsToPotions(long coins)
        {
            if (!_levelConfigValid) return 0;
            var perPotion = (long)_levelConfig.AfkCoinPerPotion;
            var remainder = Math.Max(_save.AfkPotionRemainderCoin, 0);
            // Chia trước khi cộng để Coin cực lớn không tràn long.
            var potions = coins / perPotion + (coins % perPotion + remainder) / perPotion;
            _save.AfkPotionRemainderCoin = (coins % perPotion + remainder) % perPotion;
            _wallet.Add(CurrencyType.ExpPotion, potions);
            return potions;
        }

        // Chỉ DevOverlay dùng: lùi mốc để thử AFK mà không phải chờ.
        public void Rewind(TimeSpan by)
        {
            if (_save.Afk.LastActiveUtcTicks == 0) _save.Afk.LastActiveUtcTicks = _clock.UtcNow.Ticks;
            _save.Afk.LastActiveUtcTicks -= by.Ticks;
        }
    }
}
