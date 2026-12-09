using System;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Restaurant
{
    public readonly struct AffinityChange
    {
        public AffinityChange(int oldLevel, int newLevel, int points)
        {
            OldLevel = oldLevel;
            NewLevel = newLevel;
            Points = points;
        }

        public int OldLevel { get; }
        public int NewLevel { get; }
        public int Points { get; }
        public bool LeveledUp => NewLevel > OldLevel;
    }

    // Thân thiết khách quen (spec redesign 6.3). Đọc ghi thẳng PlayerSave.Affinity (D-005); số liệu trong IconicConfig.
    // Mức đã đạt là sàn: điểm không tụt dưới ngưỡng của HighestLevel, nên quà lên mức chỉ trả một lần.
    public sealed class AffinityService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly IconicConfig _config;
        private readonly Func<bool> _persist;

        public AffinityService(PlayerSave save, Wallet wallet, IconicConfig config, Func<bool> persist)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
        }

        public event Action Changed;

        public int MaxLevel => _config.MaxLevel;

        public int Level(string id)
        {
            var index = IndexOf(id);
            return index < 0 ? 0 : Math.Clamp(_save.Affinity[index].HighestLevel, 0, MaxLevel);
        }

        public int Points(string id)
        {
            var index = IndexOf(id);
            return index < 0 ? 0 : Math.Max(0, _save.Affinity[index].Points);
        }

        public double RewardMultiplier(string id) => _config.AffinityMultipliers[Level(id)];

        // Số đoạn cốt truyện đã mở = mức đã đạt (mức 1 mở đoạn 1 … mức 4 mở đoạn 4).
        public int StoryUnlocked(string id) => Level(id);

        public int Threshold(int level) => _config.AffinityThresholds[Math.Clamp(level, 0, MaxLevel)];

        public AffinityChange Win(IconicCustomerDefinition customer)
        {
            if (customer == null) throw new ArgumentNullException(nameof(customer));
            var index = Ensure(customer.Id);
            var entry = _save.Affinity[index];
            var oldLevel = Math.Clamp(entry.HighestLevel, 0, MaxLevel);
            entry.Points = Math.Max(0, entry.Points) + _config.WinPoints;
            var level = oldLevel;
            while (level < MaxLevel && entry.Points >= _config.AffinityThresholds[level + 1]) level++;
            entry.HighestLevel = level;
            _save.Affinity[index] = entry;
            for (var reached = oldLevel + 1; reached <= level; reached++)
            {
                var gift = customer.LevelGift(reached);
                if (gift.Amount > 0 && gift.Type != CurrencyType.Gem) _wallet.Add(gift.Type, gift.Amount);
            }
            return Done(new AffinityChange(oldLevel, level, entry.Points));
        }

        public AffinityChange Lose(string id)
        {
            var index = Ensure(id);
            var entry = _save.Affinity[index];
            var level = Math.Clamp(entry.HighestLevel, 0, MaxLevel);
            entry.Points = Math.Max(_config.AffinityThresholds[level], Math.Max(0, entry.Points) - _config.LosePoints);
            _save.Affinity[index] = entry;
            return Done(new AffinityChange(level, level, entry.Points));
        }

        private AffinityChange Done(AffinityChange change)
        {
            // Lưu lỗi không rút lại điểm: autosave của quán ghi lại ở chu kỳ sau.
            _persist();
            Changed.SafeInvoke();
            return change;
        }

        private int IndexOf(string id)
        {
            for (var i = 0; i < _save.Affinity.Count; i++)
                if (_save.Affinity[i].CustomerId == id) return i;
            return -1;
        }

        private int Ensure(string id)
        {
            var index = IndexOf(id);
            if (index >= 0) return index;
            _save.Affinity.Add(new AffinityEntry { CustomerId = id });
            return _save.Affinity.Count - 1;
        }
    }
}
