#nullable disable
using System;

namespace BunDauPeo.Rules
{
    // Cấp người chơi suy từ PlayerExp (spec Item 7.1). EXP lên cấp L→L+1 = ExpBase + ExpPerLevel × L, như LevelConfig.ExpToNext.
    public static class PlayerLevelRules
    {
        public static int LevelOf(long exp, LevelingData l)
        {
            var level = 1;
            var max = Math.Max(1, l.MaxPlayerLevel);
            while (level < max)
            {
                var need = l.ExpBase + l.ExpPerLevel * level;
                // need <= 0 (dữ liệu hỏng) thì dừng, không lặp vô tận.
                if (need <= 0 || exp < need) break;
                exp -= need;
                level++;
            }

            return level;
        }

        // Cộng EXP; mỗi cấp mới cộng LevelUpRewardCoinPerLevel × cấp mới, dừng ở MaxPlayerLevel (EXP vẫn cộng). Trả Coin thưởng đã cộng.
        public static long AddExp(ServerState s, GameData d, long exp, out int levelsGained)
        {
            levelsGained = 0;
            if (exp <= 0) return 0;
            var before = LevelOf(s.PlayerExp, d.Leveling);
            s.PlayerExp = s.PlayerExp > long.MaxValue - exp ? long.MaxValue : s.PlayerExp + exp;
            var after = LevelOf(s.PlayerExp, d.Leveling);
            long coin = 0;
            for (var level = before + 1; level <= after; level++) coin += d.Leveling.LevelUpRewardCoinPerLevel * level;
            levelsGained = after - before;
            s.Coin += coin;
            return coin;
        }
    }
}
