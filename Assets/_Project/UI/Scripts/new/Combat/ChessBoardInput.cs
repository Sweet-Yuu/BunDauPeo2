using System;
using System.Collections.Generic;
using BunDauPeo.Combat;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    [Flags]
    public enum ChessCellMark { None = 0, Move = 1, Attack = 2, Range = 4, Area = 8 }

    // Người chơi đang chọn gì trên bàn cờ, không dính Unity. Trả nước đi để màn hình đưa vào ChessBattle; không tự đổi trận.
    public sealed class ChessBoardInput
    {
        private readonly ChessBattle _battle;
        private List<ChessMove> _legal = new();

        public ChessBoardInput(ChessBattle battle)
        {
            _battle = battle;
            Refresh();
        }

        // Quân đang xem ở hai bên; quân mình thì cũng là quân sẽ đi. 0: chưa chọn.
        public int SelectedId { get; private set; }
        // -1: không ở chế độ dùng chiêu.
        public int Skill { get; private set; } = -1;
        // Ô đã chọn cho chiêu; -1: chưa chọn.
        public int Target { get; private set; } = -1;
        // Hoạt cảnh đang chạy hoặc lượt địch: mọi thao tác bị bỏ qua, nên bấm dồn không ghi thêm nước.
        public bool Locked { get; private set; }

        public bool ExtraMove => !Locked && _battle.State.ExtraMovePieceId != 0;
        public bool CanConfirm => Find(ChessMoveKind.Skill, Target) != null;

        public void Lock()
        {
            Locked = true;
            Cancel();
        }

        // Gọi khi tới lượt người chơi: tính lại nước hợp lệ.
        public void Refresh()
        {
            Cancel();
            Locked = !_battle.IsPlayerTurn;
            _legal = Locked ? new List<ChessMove>() : _battle.LegalMoves();
            if (_battle.State.ExtraMovePieceId != 0 && !Locked) SelectedId = _battle.State.ExtraMovePieceId;
            else if (_battle.State.Pieces.Find(p => p.Id == SelectedId) == null) SelectedId = 0;
        }

        // Nước cần đi ngay, hoặc null nếu lần chạm chỉ đổi lựa chọn.
        public ChessMove? Tap(int cell)
        {
            if (Locked) return null;
            if (Skill >= 0)
            {
                if (Find(ChessMoveKind.Skill, cell) != null) Target = cell;
                return null;
            }

            var move = Find(ChessMoveKind.Move, cell) ?? Find(ChessMoveKind.Castle, cell);
            if (move == null) Select(cell);
            return move;
        }

        // Giữ luôn là xem, kể cả địch đang có viền đỏ.
        public void Hold(int cell)
        {
            if (Locked) return;
            Cancel();
            Select(cell);
        }

        public bool CanUse(int skill) => _legal.Exists(m => m.Kind == (int)ChessMoveKind.Skill && m.PieceId == SelectedId && m.Skill == skill);

        public void StartSkill(int skill)
        {
            if (Locked || !CanUse(skill)) return;
            Skill = skill;
            var targets = _legal.FindAll(m => m.Kind == (int)ChessMoveKind.Skill && m.PieceId == SelectedId && m.Skill == skill);
            // Chỉ có một chỗ dùng (chiêu lên bản thân, quanh mình) thì chọn sẵn, người chơi chỉ cần bấm Dùng.
            Target = targets.Count == 1 ? targets[0].To : -1;
        }

        public ChessMove? Confirm() => Locked ? null : Find(ChessMoveKind.Skill, Target);

        public void Cancel()
        {
            Skill = -1;
            Target = -1;
        }

        public ChessMove? SkipExtra() => Locked ? null : First(m => m.Kind == (int)ChessMoveKind.SkipExtra);

        // Dấu trên 36 ô cho lựa chọn hiện tại.
        public ChessCellMark[] Marks()
        {
            var marks = new ChessCellMark[ChessBoard.Cells];
            if (Locked || SelectedId == 0) return marks;
            foreach (var m in _legal)
            {
                if (m.PieceId != SelectedId || m.Kind == (int)ChessMoveKind.SkipExtra) continue;
                if (Skill < 0 ? m.Kind == (int)ChessMoveKind.Skill : m.Kind != (int)ChessMoveKind.Skill || m.Skill != Skill) continue;
                var target = PieceAt(m.To);
                marks[m.To] |= target != null && target.Side == (int)ChessSide.Enemy ? ChessCellMark.Attack : ChessCellMark.Move;
            }

            if (Skill < 0) return marks;
            foreach (var cell in ChessRules.RangeCells(_battle.Data, _battle.State, SelectedId, Skill)) marks[cell] |= ChessCellMark.Range;
            if (Target < 0) return marks;
            foreach (var cell in ChessRules.AreaCells(SkillData(), Selected.Cell, Target)) marks[cell] |= ChessCellMark.Area;
            return marks;
        }

        public ChessPiece Selected => _battle.State.Pieces.Find(p => p.Id == SelectedId);

        private ChessSkillData SkillData()
        {
            var piece = Selected;
            var character = _battle.Data.Characters.Find(c => c.Id == piece.CharacterId);
            if (Skill < ChessRules.UltimateIndex) return character.Skills[Skill];
            return piece.Promoted ? character.Promotion.Ultimate : character.Ultimate;
        }

        private void Select(int cell) => SelectedId = PieceAt(cell)?.Id ?? 0;

        private ChessPiece PieceAt(int cell) => _battle.State.Pieces.Find(p => p.Cell == cell);

        private ChessMove? Find(ChessMoveKind kind, int cell) => First(m =>
            m.Kind == (int)kind && m.PieceId == SelectedId && m.To == cell && (kind != ChessMoveKind.Skill || m.Skill == Skill));

        // ChessMove là struct nên List.Find trả nước rỗng chứ không trả null.
        private ChessMove? First(Predicate<ChessMove> match)
        {
            var i = _legal.FindIndex(match);
            return i < 0 ? null : _legal[i];
        }
    }
}
