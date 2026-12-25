#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Số liệu trận cờ (spec Trận cờ 3, 5.2). Enum lưu dạng số: chỉ thêm ở cuối.
    public enum ChessClass { None, King, Queen, Rook, Bishop, Knight, Pawn }

    // Around: không cần chọn, vùng tính từ chính quân dùng. Move: chiêu di chuyển.
    public enum ChessTarget { Self, Ally, AllyOther, Enemy, Cell, Around, Move }

    // Any: tính cả chéo và ô đang đứng, bỏ qua quân chắn. Line (thẳng + chéo) và Diagonal bị chắn. SameRowColumn không bị chắn.
    public enum ChessRange { Any, Line, Diagonal, SameRowColumn, KnightJump }

    public enum ChessArea { Single, Cross, Square3, RowColumn, RowColumnDiagonals }

    // Các loại tới ReduceCooldown áp lên quân trong vùng; từ MoveAs trở đi mô tả cách đi của chính quân dùng.
    public enum ChessEffectKind { Damage, Heal, AttackPercent, TakenPercent, CritBonus, Stun, ReduceCooldown, MoveAs, DoubleMove, ExtraMoveOnKill }

    [Serializable]
    public class ChessEffectData
    {
        public int Kind;
        public int Value;
        public int Turns;
        public int MoveClass;   // 0: đi theo class của chính quân đó
        public int MoveLimit;   // 0: không giới hạn
        public bool IgnoreBlockers;
        public bool OnAllies;
    }

    [Serializable]
    public class ChessSkillData
    {
        public string Id = "";   // rỗng: không có chiêu ở ô này
        public int Cooldown;
        public int Target;
        public int Range;
        public int RangeCells;   // 0: không giới hạn
        public int Area;
        public List<ChessEffectData> Effects = new();
    }

    [Serializable]
    public class ChessPromotionData
    {
        public int Class;   // 0: không phong cấp
        public int HpPercent;
        public int AttackPercent;
        public int HealPercent;
        public ChessSkillData Ultimate = new();
    }

    [Serializable]
    public class ChessClassData
    {
        public int Class;
        public int Slots;
        public int MaxCount;   // 0: không giới hạn
    }

    [Serializable]
    public class ChessRulesData
    {
        public int TurnLimit;
        public int CritPercent;
        public int UltimateStartCooldown;
        public int SlotLimit;
        public int PercentPerLevel;
        public int PercentPerStar;
        public List<ChessClassData> Classes = new();
    }

    [Serializable]
    public class ChessEnemyData
    {
        public string CharacterId = "";
        public int Level;   // Chỉ là nhãn hiển thị, không ảnh hưởng chỉ số
        public int Column;
        public int Row;
        // Số trong trận đúng bằng số ở đây (spec 3.1, user chốt 2026-12-25): không nhân cấp, sao hay khoảng class.
        public int Hp;
        public int Attack;
        public int CritPercent;
    }

    // Trần số của địch: Hp và Attack lớn nhất mà phép nhân % của luật (phong cấp ×150%, sát thương ×1000 × các %) còn vừa số nguyên.
    public static class ChessEnemyLimits
    {
        public const int MaxStat = 1_000_000;
    }
}
