using System;

namespace BunDauPeo.Characters
{
    // Chỉ số cờ của nhân vật người chơi ở một cấp và số lần nâng sao, cho màn nâng cấp. Phải ra đúng số ChessRules.Setup dùng trong trận.
    public static class GrowthStats
    {
        public static CombatStats Get(CharacterDefinition character, int starUps, int level,
            int statPercentPerStar, int statPercentPerLevel)
        {
            if (character == null) throw new ArgumentNullException(nameof(character));
            var percent = 100L + (long)statPercentPerStar * Math.Max(starUps, 0)
                               + (long)statPercentPerLevel * (Math.Max(level, 1) - 1);
            return new CombatStats { HP = Scale(character.ChessHp, percent), Attack = Scale(character.ChessAttack, percent) };
        }

        private static int Scale(int baseValue, long percent) => (int)((baseValue * percent + 50) / 100);
    }
}
