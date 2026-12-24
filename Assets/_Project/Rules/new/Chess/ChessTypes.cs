#nullable disable
using System;

namespace BunDauPeo.Rules
{
    // Enum lưu dạng số: chỉ thêm ở cuối.
    public enum ChessSide { Player, Enemy }

    public enum ChessResult { None, Won, Lost }

    public enum ChessMoveKind { Move, Skill, Castle, SkipExtra }

    public enum ChessEventKind
    {
        Moved, Struck, Bounced, Died, Healed, StatusAdded, CooldownReduced, SkillUsed, Castled, Promoted, ExtraMoveGranted, TurnPassed, Finished
    }

    public enum ChessFormationError
    {
        None, NoKing, TooManyKings, TooManyQueens, TooManySlots, TooFewPieces, DuplicateCharacter, BadCell, UnknownCharacter
    }

    // Ô = hàng × 6 + cột. Skill 0–2 là Kĩ năng, 3 là Ulti; nước không dùng chiêu thì 0.
    // To: ô đến; nhập thành là ô của Xe; chiêu không cần chọn và SkipExtra là ô đang đứng.
    [Serializable]
    public struct ChessMove
    {
        public int Kind;
        public int PieceId;
        public int Skill;
        public int To;
    }

    // Kind quyết định nghĩa các ô còn lại:
    // Moved: From → To. Struck: PieceId đánh OtherId, Value sát thương, Skill -1 là đòn thường. Bounced: từ ô địch From về ô cũ To.
    // Died: OtherId là quân hạ. Healed: OtherId hồi cho PieceId Value máu. StatusAdded: OtherId đặt lên PieceId, Value là ChessEffectKind.
    // CooldownReduced: Value nước. SkillUsed: PieceId ở From nhắm To. Castled: Vua PieceId From → To, Xe OtherId tới ô Value.
    // Promoted: Value là class mới. TurnPassed: Value là bên hết nước đi. Finished: Value là ChessResult.
    public struct ChessEvent
    {
        public int Kind;
        public int PieceId;
        public int OtherId;
        public int From;
        public int To;
        public int Value;
        public int Skill;
        public bool Crit;
    }

    // Một quân người chơi xếp trước trận.
    [Serializable]
    public class ChessPlacement
    {
        public string CharacterId = "";
        public int Cell;
        public int Level;
        public int StarUps;

        public ChessPlacement Clone() => (ChessPlacement)MemberwiseClone();
    }
}
