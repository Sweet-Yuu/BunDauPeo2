using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    [Flags]
    public enum ChessCellMark { None = 0, Move = 1, Attack = 2, Range = 4, Area = 8, Castle = 16, Old = 32 }

    // Cách người chơi chỉ chỗ dùng chiêu (spec Trận cờ 6.1): chọn quân hoặc ô hợp lệ, vuốt đặt vùng, hay tung ngay từ chỗ đang đứng.
    public enum ChessAimKind { Target, Place, FromSelf }

    // Người chơi đang chọn gì trên bàn cờ, không dính Unity. Trả nước đi để màn hình đưa vào ChessBattle; không tự đổi trận.
    public sealed class ChessBoardInput
    {
        private readonly ChessBattle _battle;
        private List<ChessMove> _legal = new();
        // Trận đang vẽ. Lúc khoá là bản chụp trước nước đang phát, để xem quân giữa hoạt cảnh không lộ trước kết quả.
        private ChessState _shown;
        private ChessMove? _castle;
        private bool _busy;
        private bool _viewOnly;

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
        // Hoạt cảnh đang chạy, lượt địch, hoặc Auto đang đi hộ: chạm chỉ để xem, nên bấm dồn không ghi thêm nước.
        public bool Locked => _busy || _viewOnly;

        // Auto đang bật. Bật thì bỏ chiêu đang chọn dở; tắt lúc đang tới lượt mình thì được đi ngay.
        public bool ViewOnly
        {
            get => _viewOnly;
            set
            {
                _viewOnly = value;
                if (_busy) Cancel();
                else Refresh();
            }
        }

        public bool ExtraMove => !Locked && _battle.State.ExtraMovePieceId != 0;
        public bool CanConfirm => Castling || Find(ChessMoveKind.Skill, Target) != null;
        public ChessAimKind AimKind => Skill < 0 ? ChessAimKind.Target : AimKindOf((ChessTarget)SkillData().Target);

        public static ChessAimKind AimKindOf(ChessTarget target) => target switch
        {
            ChessTarget.Cell => ChessAimKind.Place,
            ChessTarget.Self or ChessTarget.Around => ChessAimKind.FromSelf,
            _ => ChessAimKind.Target,
        };

        // Gọi trước khi trận đổi (nước của mình hay của địch).
        public void Lock()
        {
            _busy = true;
            Cancel();
            _shown = _battle.State.Clone();
        }

        // Gọi khi hoạt cảnh xong: tính lại nước hợp lệ nếu tới lượt người chơi.
        public void Refresh()
        {
            Cancel();
            _shown = _battle.State;
            _busy = !_battle.IsPlayerTurn;
            _legal = Locked ? new List<ChessMove>() : _battle.LegalMoves();
            if (_battle.State.ExtraMovePieceId != 0 && !Locked) SelectedId = _battle.State.ExtraMovePieceId;
            else if (Selected == null) SelectedId = 0;
        }

        // Nước cần đi ngay, hoặc null nếu lần chạm chỉ đổi lựa chọn.
        public ChessMove? Tap(int cell)
        {
            if (Skill >= 0)
            {
                if (Find(ChessMoveKind.Skill, cell) != null) Target = cell;
                // Đặt chiêu ra ô không dùng được thì bỏ vùng cũ, nút Dùng tắt.
                else if (AimKind == ChessAimKind.Place) Target = -1;
                return null;
            }

            if (Castling)
            {
                foreach (var m in CastleMoves())
                    if (m.To == cell) SetCastle(m);
                return null;
            }

            var move = Locked ? null : Find(ChessMoveKind.Move, cell);
            if (move == null) Select(cell);
            return move;
        }

        // Giữ luôn là xem, kể cả địch đang có viền đỏ.
        public void Hold(int cell)
        {
            Cancel();
            Select(cell);
        }

        public bool CanUse(int skill) => _legal.Exists(m => m.Kind == (int)ChessMoveKind.Skill && m.PieceId == SelectedId && m.Skill == skill);

        public void StartSkill(int skill)
        {
            if (Locked || !CanUse(skill)) return;
            Cancel();
            Skill = skill;
            var targets = _legal.FindAll(m => m.Kind == (int)ChessMoveKind.Skill && m.PieceId == SelectedId && m.Skill == skill);
            // Chỉ có một chỗ dùng (chiêu lên bản thân, quanh mình) thì chọn sẵn, người chơi chỉ cần bấm Dùng.
            Target = targets.Count == 1 ? targets[0].To : -1;
            // Chiêu đặt vùng thì có sẵn một vùng để vuốt.
            if (AimKind == ChessAimKind.Place) Drag(new Vector2(ChessBoard.Column(Selected.Cell), ChessBoard.Row(Selected.Cell)));
        }

        // ---- Vuốt vùng chiêu (spec Trận cờ 6.1) ----

        private int _dragFrom = -1;

        public void BeginDrag() => _dragFrom = AimKind == ChessAimKind.Place && Skill >= 0 ? Target : -1;

        public void EndDrag() => _dragFrom = -1;

        // Ngón tay ở đâu cũng được: vùng nhảy tới ô dùng được gần nhất, bằng nhau thì ô đứng trước trong danh sách nước.
        public void Drag(Vector2 position)
        {
            if (Skill < 0 || AimKind != ChessAimKind.Place) return;
            var nearest = float.MaxValue;
            foreach (var m in _legal)
            {
                if (m.Kind != (int)ChessMoveKind.Skill || m.PieceId != SelectedId || m.Skill != Skill) continue;
                var distance = (new Vector2(ChessBoard.Column(m.To), ChessBoard.Row(m.To)) - position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                Target = m.To;
            }
        }

        public ChessMove? Confirm() => Locked ? null : _castle ?? Find(ChessMoveKind.Skill, Target);

        public void Cancel()
        {
            Skill = -1;
            Target = -1;
            _dragFrom = -1;
            _castle = null;
        }

        public ChessMove? SkipExtra() => Locked ? null : First(m => m.Kind == (int)ChessMoveKind.SkipExtra);

        // ---- Nhập thành (spec Trận cờ 6.2) ----

        public bool Castling => _castle != null;
        public bool CanCastle => !Locked && CastleMoves().Count > 0;
        // Vua đang chọn có hai Xe nhập thành được: chạm Xe kia để đổi.
        public bool CanSwitchRook => Castling && CastleMoves().Count > 1;
        // Ô Vua và Xe sẽ đứng.
        public int CastleKingCell { get; private set; }
        public int CastleRookCell { get; private set; }
        public int CastleKingId { get; private set; }
        public int CastleRookId { get; private set; }

        public void StartCastle()
        {
            if (!CanCastle) return;
            Cancel();
            // Xe gần hơn trước, bằng nhau thì Xe bên trái.
            SetCastle(CastleMoves().OrderBy(m => Math.Abs(ChessBoard.Column(m.To) - ChessBoard.Column(KingCell(m)))).ThenBy(m => ChessBoard.Column(m.To)).First());
        }

        private int KingCell(ChessMove castle) => _battle.State.Pieces.Find(p => p.Id == castle.PieceId).Cell;

        // Chọn Vua thì mọi nước nhập thành của Vua; chọn Xe thì chỉ nước đi với Xe đó.
        private List<ChessMove> CastleMoves()
        {
            var selected = Selected;
            return selected == null ? new List<ChessMove>()
                : _legal.FindAll(m => m.Kind == (int)ChessMoveKind.Castle && (m.PieceId == selected.Id || m.To == selected.Cell));
        }

        private void SetCastle(ChessMove castle)
        {
            _castle = castle;
            CastleKingId = castle.PieceId;
            CastleRookId = PieceAt(castle.To).Id;
            var after = _battle.State.Clone();
            ChessRules.Apply(_battle.Data, after, castle, null);
            CastleKingCell = after.Pieces.Find(p => p.Id == CastleKingId).Cell;
            CastleRookCell = after.Pieces.Find(p => p.Id == CastleRookId).Cell;
        }

        // ---- Dấu trên bàn ----

        // Dấu trên 36 ô cho lựa chọn hiện tại.
        public ChessCellMark[] Marks()
        {
            var marks = new ChessCellMark[ChessBoard.Cells];
            if (Locked || SelectedId == 0) return marks;
            if (Castling)
            {
                foreach (var m in CastleMoves())
                    if (m.To != _castle.Value.To) marks[m.To] |= ChessCellMark.Move;
                marks[CastleKingCell] |= ChessCellMark.Castle;
                marks[CastleRookCell] |= ChessCellMark.Castle;
                return marks;
            }

            foreach (var m in _legal)
            {
                if (m.PieceId != SelectedId || m.Kind != (int)(Skill < 0 ? ChessMoveKind.Move : ChessMoveKind.Skill) || Skill >= 0 && m.Skill != Skill) continue;
                var target = PieceAt(m.To);
                marks[m.To] |= target != null && target.Side == (int)ChessSide.Enemy ? ChessCellMark.Attack : ChessCellMark.Move;
            }

            if (Skill < 0) return marks;
            foreach (var cell in ChessRules.RangeCells(_battle.Data, _battle.State, SelectedId, Skill)) marks[cell] |= ChessCellMark.Range;
            if (Target < 0) return marks;
            foreach (var cell in ChessRules.AreaCells(SkillData(), Selected.Cell, Target)) marks[cell] |= ChessCellMark.Area;
            if (_dragFrom < 0 || _dragFrom == Target) return marks;
            foreach (var cell in ChessRules.AreaCells(SkillData(), Selected.Cell, _dragFrom)) marks[cell] |= ChessCellMark.Old;
            return marks;
        }

        public ChessPiece Selected => _shown.Pieces.Find(p => p.Id == SelectedId);

        private ChessSkillData SkillData()
        {
            var piece = Selected;
            var character = _battle.Data.Characters.Find(c => c.Id == piece.CharacterId);
            if (Skill < ChessRules.UltimateIndex) return character.Skills[Skill];
            return piece.Promoted ? character.Promotion.Ultimate : character.Ultimate;
        }

        private void Select(int cell) => SelectedId = PieceAt(cell)?.Id ?? 0;

        private ChessPiece PieceAt(int cell) => _shown.Pieces.Find(p => p.Cell == cell);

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
