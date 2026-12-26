#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Cấp người chơi suy từ PlayerExp theo bảng ExpToNext (spec hành trình 3.2).
    public static class PlayerLevelRules
    {
        public static int LevelOf(long exp, LevelingData l)
        {
            var level = 1;
            var max = Math.Min(l.MaxPlayerLevel, l.ExpToNext.Count + 1);
            while (level < max && exp >= l.ExpToNext[level - 1])
            {
                exp -= l.ExpToNext[level - 1];
                level++;
            }

            return level;
        }

        // Cộng EXP; mỗi cấp mới cộng LevelUpRewardCoinPerLevel × cấp mới và lọ EXP theo LevelRewards, dừng ở MaxPlayerLevel (EXP vẫn cộng).
        // Trả Coin thưởng đã cộng; lọ đã nhận gộp thêm vào granted.
        public static long AddExp(ServerState s, GameData d, ServerContext ctx, long exp, out int levelsGained, List<ItemCount> granted)
        {
            levelsGained = 0;
            if (exp <= 0) return 0;
            var before = LevelOf(s.PlayerExp, d.Leveling);
            s.PlayerExp = s.PlayerExp > long.MaxValue - exp ? long.MaxValue : s.PlayerExp + exp;
            var after = LevelOf(s.PlayerExp, d.Leveling);
            long coin = 0;
            var potions = new List<ItemCount>();
            for (var level = before + 1; level <= after; level++)
            {
                coin += d.Leveling.LevelUpRewardCoinPerLevel * level;
                var reward = RewardAt(d.Leveling, level);
                if (reward != null) InventoryRules.Merge(potions, reward.ItemId, reward.Count);
            }

            // Lọ EXP không tính trần kho nên không bao giờ sinh thư.
            foreach (var line in InventoryRules.Grant(s, d, potions, ServerHandlers.MailSourceStage, "", ctx).Stored)
                InventoryRules.Merge(granted, line.Id, line.Count);
            levelsGained = after - before;
            s.Coin += coin;
            return coin;
        }

        // Quà của một cấp; null khi cấp đó không có lọ. Máy dùng lại để hiện popup lên cấp.
        public static LevelRewardData RewardAt(LevelingData l, int level)
        {
            foreach (var reward in l.LevelRewards)
                if (level <= reward.UpToLevel) return reward;
            return null;
        }
    }
}
