using System;

namespace BunDauPeo.Combat
{
    // Giá trị số được dùng làm chỉ số mảng và lưu: chỉ thêm ở cuối.
    public enum BattlePosition { Front = 0, Mid = 1, Back = 2 }

    // Sự kiện cho Aura (Energy): trúng đòn, dùng skill, đánh thường.
    public enum AuraEvent { Hit, Skill, Basic }

    // Tỉ lệ rút ba bậc lõi (Thường, Hiếm, Thần) của một wave; là trọng số, không cần cộng đủ 100.
    [Serializable]
    public struct CoreTierWeights
    {
        public float Common, Rare, Mythic;

        public CoreTierWeights(float common, float rare, float mythic)
        {
            Common = common;
            Rare = rare;
            Mythic = mythic;
        }
    }
}
