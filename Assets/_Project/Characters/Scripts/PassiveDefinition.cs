using System;
using System.Collections.Generic;

namespace BunDauPeo.Characters
{
    // Nội Tại mức tối thiểu (spec Combat 2 mục 5): chỉ số tĩnh cộng vào đầu trận, theo %. 10 = +10%, -10 = -10%.
    // Không có ô chữ: tên và mô tả nằm ở bảng Names (<file nhân vật>.passive / .passive_desc).
    [Serializable]
    public struct PassiveDefinition
    {
        // Khung chặn nhập nhầm trong Inspector (vd 1000), không phải luật chơi.
        public const float MinPercent = -90f, MaxPercent = 300f;

        public float HpPercent;
        public float AttackPercent;
        public float DefensePercent;
        public float SpeedPercent;

        public bool IsEmpty => HpPercent == 0f && AttackPercent == 0f && DefensePercent == 0f && SpeedPercent == 0f;

        // Số nguyên làm tròn xa 0; chỉ số có bonus không xuống dưới 1.
        public CombatStats Apply(CombatStats stats) => new CombatStats
        {
            HP = Scale(stats.HP, HpPercent),
            Attack = Scale(stats.Attack, AttackPercent),
            Defense = Scale(stats.Defense, DefensePercent),
            Speed = Scale(stats.Speed, SpeedPercent),
        };

        public void Validate(List<string> errors)
        {
            Check(errors, "HpPercent", HpPercent);
            Check(errors, "AttackPercent", AttackPercent);
            Check(errors, "DefensePercent", DefensePercent);
            Check(errors, "SpeedPercent", SpeedPercent);
        }

        private static int Scale(int value, float percent) =>
            percent == 0f ? value : Math.Max(1, (int)Math.Round(value * (1d + percent / 100d), MidpointRounding.AwayFromZero));

        // !(x >= min && x <= max) để NaN cũng bị bắt.
        private static void Check(List<string> errors, string field, float value)
        {
            if (!(value >= MinPercent && value <= MaxPercent))
                errors.Add($"Passive.{field}: must be in [{MinPercent}, {MaxPercent}], found {value}");
        }
    }
}
