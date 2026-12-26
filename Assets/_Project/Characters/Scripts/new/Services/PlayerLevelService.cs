using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Characters
{
    // Cấp người chơi suy ra từ tổng EXP server giữ (bản chép PlayerSave.PlayerExp); server cộng EXP và Coin thưởng khi vào màn (spec Item 7.1).
    public sealed class PlayerLevelService
    {
        private readonly PlayerSave _save;
        private readonly LevelConfig _config;
        private readonly Func<bool> _persist;
        private long _notifiedExp;

        public bool IsConfigValid { get; }
        public event Action Changed;

        public PlayerLevelService(PlayerSave save, LevelConfig config, Func<bool> persist)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            IsConfigValid = _config.Validate().Count == 0;
            _notifiedExp = save.PlayerExp;
        }

        // Cấp 1..MaxPlayerLevel; config lỗi coi như cấp 1.
        public int Level => IsConfigValid ? Resolve(out _) : 1;

        // EXP trong cấp hiện tại (không phải tổng).
        public long Exp
        {
            get
            {
                if (!IsConfigValid) return 0;
                Resolve(out var left);
                return left;
            }
        }

        public bool IsMaxLevel => IsConfigValid && Level >= _config.MaxPlayerLevel;
        // Popup "cấp tối đa của bản demo" hiện đúng một lần (cờ lưu trong PlayerSave, Reset xoá).
        public bool DemoCapNoticePending => IsMaxLevel && !_save.DemoCapNoticeSeen;

        public void MarkDemoCapNoticeSeen()
        {
            if (_save.DemoCapNoticeSeen) return;
            _save.DemoCapNoticeSeen = true;
            _persist();
        }

        public long ExpToNext => !IsConfigValid || IsMaxLevel ? 0 : _config.ExpToNext(Level);

        // Gọi sau mỗi lần áp state server: chỉ báo khi EXP thật sự đổi, vì người nghe vẽ lại cả quán.
        public void NotifyStateApplied()
        {
            if (_save.PlayerExp == _notifiedExp) return;
            _notifiedExp = _save.PlayerExp;
            Changed.SafeInvoke();
        }

        // Coin server đã cộng cho các cấp (from, to], để popup lên cấp hiện lại.
        public long LevelRewardBetween(int from, int to)
        {
            long coin = 0;
            for (var level = from + 1; level <= to; level++) coin += (long)_config.LevelUpRewardCoinPerLevel * level;
            return coin;
        }

        // Lọ EXP server đã cộng cho cùng khoảng cấp đó.
        public List<ItemCount> PotionsBetween(int from, int to)
        {
            var potions = new List<ItemCount>();
            var leveling = _config.ToData();
            for (var level = from + 1; level <= to; level++)
                if (PlayerLevelRules.RewardAt(leveling, level) is { } reward) InventoryRules.Merge(potions, reward.ItemId, reward.Count);
            return potions;
        }

        // Lặp trừ ExpToNext từ tổng EXP, dừng ở cấp tối đa.
        private int Resolve(out long left)
        {
            left = Math.Max(_save.PlayerExp, 0);
            var level = 1;
            while (level < _config.MaxPlayerLevel)
            {
                var need = _config.ExpToNext(level);
                if (left < need) break;
                left -= need;
                level++;
            }

            if (level >= _config.MaxPlayerLevel) left = 0;
            return level;
        }
    }
}
