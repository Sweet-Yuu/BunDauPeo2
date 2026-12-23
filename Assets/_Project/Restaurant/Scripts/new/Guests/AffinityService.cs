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

    // Một đoạn cốt truyện vừa mở khoá khi khách lên mức (Index 0..3).
    public readonly struct StoryUnlock
    {
        public StoryUnlock(string customerId, int index)
        {
            CustomerId = customerId;
            Index = index;
        }

        public string CustomerId { get; }
        public int Index { get; }
    }

    // Thân thiết khách quen (spec redesign 6.3). Đọc ghi thẳng PlayerSave.Affinity (D-005); số liệu trong IconicConfig.
    // Mức đã đạt là sàn: điểm không tụt dưới ngưỡng của HighestLevel, nên quà lên mức chỉ trả một lần.
    public sealed class AffinityService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly IconicConfig _config;
        private readonly Func<bool> _persist;
        // Tặng món nội thất theo id (FurnitureService.Grant); null = không có quà.
        private readonly Func<string, bool> _grantGift;

        public AffinityService(PlayerSave save, Wallet wallet, IconicConfig config, Func<bool> persist, Func<string, bool> grantGift = null)
        {
            _grantGift = grantGift;
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
        }

        public event Action Changed;

        // Mỗi mức mới đạt bắn một lần cho đoạn tương ứng (đoạn luôn được lưu ở mức đã đạt; "đã xem" là cờ riêng).
        public event Action<StoryUnlock> StoryOpened;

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
                if (gift.Amount > 0 && gift.Type == CurrencyType.Coin) _wallet.AddPendingCoin(gift.Amount);
            }
            if (oldLevel < IconicCustomerDefinition.GiftLevel && level >= IconicCustomerDefinition.GiftLevel) GrantGift(customer);
            var change = Done(new AffinityChange(oldLevel, level, _save.Affinity[index].Points));
            for (var reached = oldLevel + 1; reached <= level; reached++) StoryOpened.SafeInvoke(new StoryUnlock(customer.Id, reached - 1));
            return change;
        }

        public bool IsGiftGranted(string id)
        {
            var entry = IndexOf(id);
            return entry >= 0 && _save.Affinity[entry].GiftGranted;
        }

        // Save cũ đã ở mức 4 trước khi có quà: nhận bù một lần khi nạp.
        public void ClaimPendingGifts()
        {
            foreach (var customer in _config.Customers)
                if (customer != null && Level(customer.Id) >= IconicCustomerDefinition.GiftLevel) GrantGift(customer);
        }

        private void GrantGift(IconicCustomerDefinition customer)
        {
            if (_grantGift == null || string.IsNullOrEmpty(customer.GiftFurnitureId)) return;
            var index = IndexOf(customer.Id);
            if (index < 0 || _save.Affinity[index].GiftGranted || !_grantGift(customer.GiftFurnitureId)) return;
            var entry = _save.Affinity[index];
            entry.GiftGranted = true;
            _save.Affinity[index] = entry;
        }

        // Đoạn `index` (0..3) đã xem: phát hết hoặc bấm Bỏ qua.
        public bool IsStorySeen(string id, int index)
        {
            var entry = IndexOf(id);
            return entry >= 0 && index >= 0 && index < IconicCustomerDefinition.StoryCount && (_save.Affinity[entry].StorySeen & (1 << index)) != 0;
        }

        // Đánh dấu đã xem; chỉ đoạn đã mở khoá mới nhận.
        public void MarkStorySeen(string id, int index)
        {
            if (index < 0 || index >= UnlockedCount(id) || IsStorySeen(id, index)) return;
            var entry = IndexOf(id);
            var value = _save.Affinity[entry];
            value.StorySeen |= 1 << index;
            _save.Affinity[entry] = value;
            Done(new AffinityChange(Level(id), Level(id), value.Points));
        }

        // Số đoạn đã mở mà chưa xem của một khách.
        public int UnseenCount(string id)
        {
            var count = 0;
            for (var i = 0; i < UnlockedCount(id); i++) if (!IsStorySeen(id, i)) count++;
            return count;
        }

        // Tổng số đoạn mở chưa xem của mọi khách trong cấu hình (chấm đỏ ô Cốt truyện).
        public int UnseenTotal()
        {
            var total = 0;
            foreach (var customer in _config.Customers) if (customer != null) total += UnseenCount(customer.Id);
            return total;
        }

        // Đoạn mở chưa xem đầu tiên (dòng Alerts); null nếu không còn.
        public StoryUnlock? FirstUnseen()
        {
            foreach (var customer in _config.Customers)
            {
                if (customer == null) continue;
                for (var i = 0; i < UnlockedCount(customer.Id); i++)
                    if (!IsStorySeen(customer.Id, i)) return new StoryUnlock(customer.Id, i);
            }
            return null;
        }

        private int UnlockedCount(string id) => Math.Min(StoryUnlocked(id), IconicCustomerDefinition.StoryCount);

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
