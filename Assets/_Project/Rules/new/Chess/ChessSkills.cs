#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Tầm, vùng và hiệu ứng của chiêu (spec Trận cờ 3.2, 4.2, 4.3). Chiêu mới ghép từ các loại có sẵn thì không sửa file này.
    internal static class ChessSkills
    {
        // Chiêu của quân ở ô skill, null nếu không có. Đã phong cấp thì chỉ còn Ulti mới.
        internal static ChessSkillData Of(GameData data, ChessPiece p, int skill) => Of(ChessRules.FindCharacter(data, p.CharacterId), p, skill);

        internal static ChessSkillData Of(CharacterData c, ChessPiece p, int skill)
        {
            if (c == null || skill < 0 || skill > ChessRules.UltimateIndex) return null;
            ChessSkillData k;
            if (skill == ChessRules.UltimateIndex) k = p.Promoted ? c.Promotion.Ultimate : c.Ultimate;
            else k = p.Promoted || skill >= c.Skills.Count ? null : c.Skills[skill];
            return k == null || string.IsNullOrEmpty(k.Id) ? null : k;
        }

        // Các ô chọn được: trong tầm và chiêu trúng ít nhất một quân. Chiêu xuất từ chỗ đang đứng thì luôn dùng được (user 2026-12-24).
        internal static ulong TargetCells(ChessState s, ChessPiece p, ChessSkillData k)
        {
            var cells = Reach(s, p, k);
            if (k.Target == (int)ChessTarget.Move || FromCaster(k)) return cells;
            var own = ChessRules.SideCells(s, p.Side);
            var foe = ChessRules.SideCells(s, 1 - p.Side);
            switch ((ChessTarget)k.Target)
            {
                case ChessTarget.Ally: cells &= own; break;
                case ChessTarget.AllyOther: cells &= own & ~ChessBoard.Bit(p.Cell); break;
                case ChessTarget.Enemy: cells &= foe; break;
            }
            for (var cell = 0; cells >> cell != 0; cell++)
                if (ChessBoard.Has(cells, cell) && !Hits(s, p, k, cell)) cells &= ~ChessBoard.Bit(cell);
            return cells;
        }

        private static bool FromCaster(ChessSkillData k) => k.Target == (int)ChessTarget.Self || k.Target == (int)ChessTarget.Around;

        private static bool Hits(ChessState s, ChessPiece p, ChessSkillData k, int cell)
        {
            ulong hittable = 0;
            foreach (var e in k.Effects)
                if (e.Kind <= (int)ChessEffectKind.ReduceCooldown) hittable |= ChessRules.SideCells(s, e.OnAllies ? p.Side : 1 - p.Side);
            return (Area(k, p.Cell, cell) & hittable) != 0;
        }

        // Nước dùng chiêu mà không trúng ai: hợp lệ nhưng phí lượt.
        internal static bool IsWasted(GameData data, ChessState s, ChessMove m)
        {
            if (m.Kind != (int)ChessMoveKind.Skill) return false;
            var p = ChessRules.FindPiece(s, m.PieceId);
            var k = Of(data, p, m.Skill);
            return FromCaster(k) && !Hits(s, p, k, m.To);
        }

        // Mọi ô trong tầm, chưa xét có trúng ai không. Chiêu không cần chọn thì chỉ là ô đang đứng.
        internal static ulong Reach(ChessState s, ChessPiece p, ChessSkillData k)
        {
            if (k.Target == (int)ChessTarget.Self || k.Target == (int)ChessTarget.Around) return ChessBoard.Bit(p.Cell);
            if (k.Target == (int)ChessTarget.Move)
            {
                var step = k.Effects.Find(e => e.Kind == (int)ChessEffectKind.MoveAs || e.Kind == (int)ChessEffectKind.DoubleMove);
                return step == null ? 0 : ChessRules.StepCells(s, p, step.MoveClass == 0 ? p.Class : step.MoveClass, step.MoveLimit, step.IgnoreBlockers);
            }
            var blockers = ChessRules.SideCells(s, 0) | ChessRules.SideCells(s, 1);
            switch ((ChessRange)k.Range)
            {
                case ChessRange.Line: return ChessBoard.Straight(p.Cell, k.RangeCells, blockers) | ChessBoard.Diagonal(p.Cell, k.RangeCells, blockers);
                case ChessRange.Diagonal: return ChessBoard.Diagonal(p.Cell, k.RangeCells, blockers);
                case ChessRange.SameRowColumn: return ChessBoard.Bit(p.Cell) | ChessBoard.Straight(p.Cell, k.RangeCells, 0);
                case ChessRange.KnightJump: return ChessBoard.KnightJumps(p.Cell);
                default: return ChessBoard.Square(p.Cell, k.RangeCells);
            }
        }

        internal static ulong Area(ChessSkillData k, int casterCell, int targetCell)
        {
            var center = k.Target == (int)ChessTarget.Around ? casterCell : targetCell;
            switch ((ChessArea)k.Area)
            {
                case ChessArea.Cross: return ChessBoard.Bit(center) | ChessBoard.Straight(center, 1, 0);
                case ChessArea.Square3: return ChessBoard.Square(center, 1);
                case ChessArea.RowColumn: return ChessBoard.Bit(center) | ChessBoard.Straight(center, 0, 0);
                case ChessArea.RowColumnDiagonals: return ChessBoard.Bit(center) | ChessBoard.Straight(center, 0, 0) | ChessBoard.Diagonal(center, 0, 0);
                default: return ChessBoard.Bit(center);
            }
        }

        // Trả true nếu quân dùng được đi thêm một lần.
        internal static bool Use(GameData data, ChessState s, ChessPiece p, int skill, int to, List<ChessEvent> events)
        {
            var k = Of(data, p, skill);
            ChessRules.Emit(events, new ChessEvent { Kind = (int)ChessEventKind.SkillUsed, PieceId = p.Id, From = p.Cell, To = to, Skill = skill });
            // Cuối nước mọi chiêu của bên mình giảm 1, nên cộng trước 1 để chiêu vừa dùng còn đúng CD đầy.
            p.Cooldowns[skill] = k.Cooldown + 1;
            if (k.Target == (int)ChessTarget.Move)
                return !ChessRules.MoveOrCapture(data, s, p, to, events) && k.Effects.Exists(e => e.Kind == (int)ChessEffectKind.DoubleMove);

            var area = Area(k, p.Cell, to);
            var killed = false;
            foreach (var e in k.Effects)
                for (var i = 0; i < s.Pieces.Count; i++)
                {
                    var q = s.Pieces[i];
                    if (!ChessBoard.Has(area, q.Cell) || (q.Side == p.Side) != e.OnAllies) continue;
                    ApplyEffect(data, s, p, q, e, skill, events);
                    if (s.Result != (int)ChessResult.None) return false;
                    if (q.Hp > 0) continue;
                    killed = true;
                    i--;   // quân chết đã rời danh sách
                }
            return killed && k.Effects.Exists(e => e.Kind == (int)ChessEffectKind.ExtraMoveOnKill);
        }

        private static void ApplyEffect(GameData data, ChessState s, ChessPiece from, ChessPiece to, ChessEffectData e, int skill, List<ChessEvent> events)
        {
            switch ((ChessEffectKind)e.Kind)
            {
                case ChessEffectKind.Damage:
                    ChessRules.Strike(data, s, from, to, e.Value, skill, events);
                    break;
                case ChessEffectKind.Heal:
                    ChessRules.Heal(to, from, e.Value, skill, events);
                    break;
                case ChessEffectKind.AttackPercent:
                case ChessEffectKind.TakenPercent:
                case ChessEffectKind.CritBonus:
                case ChessEffectKind.Stun:
                    to.Statuses.Add(new ChessStatus { Kind = e.Kind, Value = e.Value, TurnsLeft = e.Turns, Fresh = true, FromFoe = to.Side != from.Side });
                    ChessRules.Emit(events, new ChessEvent { Kind = (int)ChessEventKind.StatusAdded, PieceId = to.Id, OtherId = from.Id, From = from.Cell, To = to.Cell, Value = e.Kind, Skill = skill });
                    break;
                case ChessEffectKind.ReduceCooldown:
                    for (var i = 0; i < to.Cooldowns.Length; i++) to.Cooldowns[i] = Math.Max(0, to.Cooldowns[i] - e.Value);
                    ChessRules.Emit(events, new ChessEvent { Kind = (int)ChessEventKind.CooldownReduced, PieceId = to.Id, OtherId = from.Id, From = from.Cell, To = to.Cell, Value = e.Value, Skill = skill });
                    break;
            }
        }
    }
}
