#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Luật trận cờ (spec Trận cờ 4). Người chơi, AI và server đều đi qua LegalMoves + Apply.
    public static class ChessRules
    {
        public const int UltimateIndex = 3;

        // Chỉ xếp quân, chưa phải một trận: màn Đội hình dùng để vẽ đội chưa đủ luật (thiếu Vua, chưa có địch).
        public static ChessState Setup(GameData data, IReadOnlyList<ChessEnemyData> enemies, IReadOnlyList<ChessPlacement> team)
        {
            var s = new ChessState();
            foreach (var t in team) AddPlayerPiece(data, s, t);
            foreach (var e in enemies)
            {
                // Số của địch gõ thẳng ở màn (spec 3.1, user 2026-12-25): dữ liệu cũ chưa có Hp thì từ chối, không đánh với quân 0 máu.
                if (e.Hp < 1) throw new ArgumentException($"enemy {e.CharacterId} has no Hp");
                AddPiece(data, s, ChessSide.Enemy, e.CharacterId, e.Hp, e.Attack, e.CritPercent, ChessBoard.Cell(e.Column, e.Row));
            }
            return s;
        }

        public static ChessState Create(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed)
        {
            var s = Setup(data, stage.Enemies, team);
            s.Random = seed;
            // shortcut: bên đi trước hết nước ngay từ đầu thì qua lượt không có thông báo; cần khi có đội hình không đi được (Vua hiện luôn dùng được Thủ thành).
            PassStuckSides(data, s, null);
            return s;
        }

        // Người chơi: số gốc của nhân vật tăng theo cấp và sao (spec 3.1).
        private static void AddPlayerPiece(GameData data, ChessState s, ChessPlacement t)
        {
            var c = FindCharacter(data, t.CharacterId) ?? throw new ArgumentException($"unknown character: {t.CharacterId}");
            var percent = 100 + data.Chess.PercentPerLevel * (Math.Max(t.Level, 1) - 1) + data.Chess.PercentPerStar * Math.Max(t.StarUps, 0);
            AddPiece(data, s, ChessSide.Player, t.CharacterId, Percent(c.Hp, percent), Percent(c.Attack, percent), c.CritPercent, t.Cell);
        }

        private static void AddPiece(GameData data, ChessState s, ChessSide side, string characterId, int hp, int attack, int crit, int cell)
        {
            var c = FindCharacter(data, characterId) ?? throw new ArgumentException($"unknown character: {characterId}");
            s.Pieces.Add(new ChessPiece
            {
                Id = s.Pieces.Count + 1, Class = c.ChessClass, Side = (int)side, Cell = cell, Hp = hp, MaxHp = hp, Attack = attack,
                Crit = crit, CharacterId = c.Id, Cooldowns = new[] { 0, 0, 0, data.Chess.UltimateStartCooldown },
            });
        }

        // Luật đội hình của người chơi (spec 4.1); quân địch do Validate dữ liệu kiểm.
        public static ChessFormationError CheckFormation(GameData data, IReadOnlyList<ChessPlacement> team)
        {
            if (team == null) return ChessFormationError.NoKing;
            ulong used = 0;
            var ids = new HashSet<string>();
            var counts = new int[data.Chess.Classes.Count];
            var hasKing = false;
            foreach (var t in team)
            {
                var c = t == null ? null : FindCharacter(data, t.CharacterId);
                var classIndex = c == null ? -1 : data.Chess.Classes.FindIndex(k => k.Class == c.ChessClass);
                if (classIndex < 0) return ChessFormationError.UnknownCharacter;
                if (t.Cell < 0 || t.Cell >= 2 * ChessBoard.Size || ChessBoard.Has(used, t.Cell)) return ChessFormationError.BadCell;
                if (!ids.Add(t.CharacterId)) return ChessFormationError.DuplicateCharacter;
                used |= ChessBoard.Bit(t.Cell);
                counts[classIndex]++;
                hasKing |= c.ChessClass == (int)ChessClass.King;
            }
            var slots = 0;
            for (var i = 0; i < counts.Length; i++)
            {
                var k = data.Chess.Classes[i];
                slots += counts[i] * k.Slots;
                if (k.MaxCount == 0 || counts[i] <= k.MaxCount) continue;
                return k.Class == (int)ChessClass.King ? ChessFormationError.TooManyKings
                    : k.Class == (int)ChessClass.Queen ? ChessFormationError.TooManyQueens : ChessFormationError.TooManySlots;
            }
            if (slots > data.Chess.SlotLimit) return ChessFormationError.TooManySlots;
            // Hai lỗi "còn thiếu" đứng sau các lỗi "thừa": màn Đội hình cho xếp dở nhưng không cho xếp thừa.
            if (!hasKing) return ChessFormationError.NoKing;
            return team.Count < 2 ? ChessFormationError.TooFewPieces : ChessFormationError.None;
        }

        // Thứ tự cố định: Id quân, loại nước, chiêu, ô. AI chọn nước đầu tiên khi bằng điểm nên thứ tự này là một phần của luật.
        public static List<ChessMove> LegalMoves(GameData data, ChessState s)
        {
            var moves = new List<ChessMove>();
            if (s.Result != (int)ChessResult.None) return moves;
            foreach (var p in s.Pieces) AddMoves(data, s, p, moves);
            return moves;
        }

        private static void AddMoves(GameData data, ChessState s, ChessPiece p, List<ChessMove> moves)
        {
            if (s.ExtraMovePieceId != 0)
            {
                if (p.Id != s.ExtraMovePieceId) return;
                AddCells(moves, ChessMoveKind.Move, p, 0, StepCells(s, p, p.Class, 0, false));
                moves.Add(new ChessMove { Kind = (int)ChessMoveKind.SkipExtra, PieceId = p.Id, To = p.Cell });
                return;
            }
            if (p.Side != s.Side || IsStunned(p)) return;
            AddCells(moves, ChessMoveKind.Move, p, 0, StepCells(s, p, p.Class, 0, false));
            var c = FindCharacter(data, p.CharacterId);
            for (var i = 0; i <= UltimateIndex; i++)
            {
                if (p.Cooldowns[i] > 0) continue;
                var skill = ChessSkills.Of(c, p, i);
                if (skill != null) AddCells(moves, ChessMoveKind.Skill, p, i, ChessSkills.TargetCells(s, p, skill));
            }
            AddCastles(s, p, moves);
        }

        private static void AddCells(List<ChessMove> moves, ChessMoveKind kind, ChessPiece p, int skill, ulong cells)
        {
            for (var cell = 0; cells >> cell != 0; cell++)
                if (ChessBoard.Has(cells, cell)) moves.Add(new ChessMove { Kind = (int)kind, PieceId = p.Id, Skill = skill, To = cell });
        }

        private static void AddCastles(ChessState s, ChessPiece king, List<ChessMove> moves)
        {
            var row = ChessBoard.HomeRow(king.Side);
            if (king.Class != (int)ChessClass.King || s.Castled[king.Side] || ChessBoard.Row(king.Cell) != row) return;
            var rookCells = ChessBoard.Straight(king.Cell, 0, SideCells(s, 0) | SideCells(s, 1));
            for (var column = 0; column < ChessBoard.Size; column++)
            {
                var cell = ChessBoard.Cell(column, row);
                if (!ChessBoard.Has(rookCells, cell)) continue;
                var rook = PieceAt(s, cell);
                if (rook != null && rook.Side == king.Side && rook.Class == (int)ChessClass.Rook && !IsStunned(rook))
                    moves.Add(new ChessMove { Kind = (int)ChessMoveKind.Castle, PieceId = king.Id, To = cell });
            }
        }

        // Ô mà quân p đi hoặc ăn được nếu đi như moveClass. limit 0 là không giới hạn.
        internal static ulong StepCells(ChessState s, ChessPiece p, int moveClass, int limit, bool ignoreBlockers)
        {
            var own = SideCells(s, p.Side);
            var foe = SideCells(s, 1 - p.Side);
            var blockers = ignoreBlockers ? 0 : own | foe;
            switch ((ChessClass)moveClass)
            {
                case ChessClass.King: return ChessBoard.Square(p.Cell, 1) & ~own;
                case ChessClass.Queen: return (ChessBoard.Straight(p.Cell, limit, blockers) | ChessBoard.Diagonal(p.Cell, limit, blockers)) & ~own;
                case ChessClass.Rook: return ChessBoard.Straight(p.Cell, limit, blockers) & ~own;
                case ChessClass.Bishop: return ChessBoard.Diagonal(p.Cell, limit, blockers) & ~own;
                case ChessClass.Knight: return ChessBoard.KnightJumps(p.Cell) & ~own;
                case ChessClass.Pawn:
                    var column = ChessBoard.Column(p.Cell);
                    var row = ChessBoard.Row(p.Cell) + (p.Side == (int)ChessSide.Player ? 1 : -1);
                    return (ChessBoard.At(column, row) & ~(own | foe)) | ((ChessBoard.At(column - 1, row) | ChessBoard.At(column + 1, row)) & foe);
                default: return 0;
            }
        }

        // Ô bị ảnh hưởng nếu dùng chiêu từ casterCell vào targetCell, để màn hình tô.
        public static List<int> AreaCells(ChessSkillData skill, int casterCell, int targetCell) =>
            ChessBoard.ToList(ChessSkills.Area(skill, casterCell, targetCell));

        // Mọi ô trong tầm chiêu, kể cả ô không chọn được vì không trúng ai; ô chọn được lấy từ LegalMoves.
        public static List<int> RangeCells(GameData data, ChessState s, int pieceId, int skill)
        {
            var p = FindPiece(s, pieceId);
            var k = p == null ? null : ChessSkills.Of(data, p, skill);
            return ChessBoard.ToList(k == null ? 0 : ChessSkills.Reach(s, p, k));
        }

        // events nhận thêm từng việc theo thứ tự xảy ra để màn hình phát lại; null nếu không cần.
        public static void Apply(GameData data, ChessState s, ChessMove m, List<ChessEvent> events)
        {
            if (!IsLegal(data, s, m)) throw new ArgumentException($"illegal move: kind {m.Kind} piece {m.PieceId} skill {m.Skill} to {m.To}");
            ApplyLegal(data, s, m, events);
        }

        internal static bool IsLegal(GameData data, ChessState s, ChessMove m)
        {
            foreach (var legal in LegalMoves(data, s))
                if (legal.Kind == m.Kind && legal.PieceId == m.PieceId && legal.Skill == m.Skill && legal.To == m.To) return true;
            return false;
        }

        // Cho AI: nước lấy từ LegalMoves nên không kiểm lại.
        internal static void ApplyLegal(GameData data, ChessState s, ChessMove m, List<ChessEvent> events)
        {
            var p = FindPiece(s, m.PieceId);
            var extra = false;
            s.ExtraMovePieceId = 0;
            switch ((ChessMoveKind)m.Kind)
            {
                case ChessMoveKind.Move:
                    MoveOrCapture(data, s, p, m.To, events);
                    break;
                case ChessMoveKind.Skill:
                    extra = ChessSkills.Use(data, s, p, m.Skill, m.To, events);
                    break;
                case ChessMoveKind.Castle:
                    Castle(s, p, PieceAt(s, m.To), events);
                    break;
            }
            if (s.Result != (int)ChessResult.None) return;
            if (extra && StepCells(s, p, p.Class, 0, false) != 0)
            {
                s.ExtraMovePieceId = p.Id;
                Emit(events, new ChessEvent { Kind = (int)ChessEventKind.ExtraMoveGranted, PieceId = p.Id, From = p.Cell, To = p.Cell });
                return;
            }
            EndMove(data, s, events);
            PassStuckSides(data, s, events);
        }

        // Trả true nếu đã vào đánh, kể cả khi bên thủ còn sống.
        internal static bool MoveOrCapture(GameData data, ChessState s, ChessPiece p, int to, List<ChessEvent> events)
        {
            var from = p.Cell;
            var defender = PieceAt(s, to);
            if (defender != null)
            {
                Strike(data, s, p, defender, 100, -1, events);
                if (s.Result != (int)ChessResult.None) return true;
                if (defender.Hp > 0)
                {
                    if (!IsStunned(defender)) Strike(data, s, defender, p, 100, -1, events);
                    if (p.Hp > 0) Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Bounced, PieceId = p.Id, OtherId = defender.Id, From = to, To = from });
                    return true;
                }
            }
            p.Cell = to;
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Moved, PieceId = p.Id, From = from, To = to });
            if (p.Class == (int)ChessClass.Pawn && ChessBoard.Row(to) == ChessBoard.HomeRow(1 - p.Side)) Promote(data, p, events);
            return defender != null;
        }

        private static void Promote(GameData data, ChessPiece p, List<ChessEvent> events)
        {
            var promotion = FindCharacter(data, p.CharacterId).Promotion;
            if (promotion.Class == 0) return;
            p.Class = promotion.Class;
            p.Promoted = true;
            p.MaxHp = Percent(p.MaxHp, promotion.HpPercent);
            p.Attack = Percent(p.Attack, promotion.AttackPercent);
            p.Statuses.Clear();
            Array.Clear(p.Cooldowns, 0, p.Cooldowns.Length);
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Promoted, PieceId = p.Id, From = p.Cell, To = p.Cell, Value = p.Class });
            Heal(p, p, promotion.HealPercent, -1, events);
        }

        internal static void Heal(ChessPiece p, ChessPiece healer, int percent, int skill, List<ChessEvent> events)
        {
            var value = Math.Min(p.MaxHp - p.Hp, Percent(p.MaxHp, percent));
            p.Hp += value;
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Healed, PieceId = p.Id, OtherId = healer.Id, From = healer.Cell, To = p.Cell, Value = value, Skill = skill });
        }

        // Vua đi về phía Xe 2 ô (cách nhau 0 hoặc 1 ô trống thì 1 ô), Xe đứng ngay phía bên kia Vua.
        private static void Castle(ChessState s, ChessPiece king, ChessPiece rook, List<ChessEvent> events)
        {
            var from = king.Cell;
            var direction = Math.Sign(rook.Cell - king.Cell);
            king.Cell += direction * (Math.Abs(rook.Cell - king.Cell) > 2 ? 2 : 1);
            rook.Cell = king.Cell - direction;
            s.Castled[king.Side] = true;
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Castled, PieceId = king.Id, OtherId = rook.Id, From = from, To = king.Cell, Value = rook.Cell });
        }

        // Một đòn (spec 4.4): giữ giá trị ×1000, nhân từng % theo thứ tự đã áp, làm tròn một lần ở cuối.
        // Luôn rút đúng một số ngẫu nhiên để dãy số không phụ thuộc chỉ số.
        internal static void Strike(GameData data, ChessState s, ChessPiece from, ChessPiece to, int percent, int skill, List<ChessEvent> events)
        {
            var bonus = 0;
            var damage = from.Attack * 1000L * percent / 100;
            foreach (var status in from.Statuses)
            {
                if (status.Kind == (int)ChessEffectKind.AttackPercent) damage = damage * status.Value / 100;
                if (status.Kind == (int)ChessEffectKind.CritBonus) bonus = Math.Max(bonus, status.Value);
            }
            foreach (var status in to.Statuses)
                if (status.Kind == (int)ChessEffectKind.TakenPercent) damage = damage * status.Value / 100;
            var crit = ChessRandom.Next(ref s.Random, 100) < from.Crit + bonus && !s.NoCrit;
            if (crit) damage = damage * data.Chess.CritPercent / 100;
            var value = (int)Math.Max(1, (damage + 500) / 1000);
            to.Hp = Math.Max(0, to.Hp - value);
            Emit(events, new ChessEvent
            {
                Kind = (int)ChessEventKind.Struck, PieceId = from.Id, OtherId = to.Id, From = from.Cell, To = to.Cell, Value = value, Skill = skill, Crit = crit,
            });
            if (to.Hp > 0) return;
            s.Pieces.Remove(to);
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Died, PieceId = to.Id, OtherId = from.Id, From = to.Cell, To = to.Cell });
            if (to.Class == (int)ChessClass.King) Finish(s, to.Side == (int)ChessSide.Enemy ? ChessResult.Won : ChessResult.Lost, events);
        }

        // Hết nước của bên đang đi: chiêu giảm 1 CD, hiệu ứng do bên đó đặt bớt 1 lượt (trừ cái vừa đặt trong nước này).
        // Đếm theo bên ĐẶT (user 2026-12-24): choáng giữ qua lượt kế của bên gây choáng, Nguyền đủ 2 lượt đánh của bên đặt.
        private static void EndMove(GameData data, ChessState s, List<ChessEvent> events)
        {
            foreach (var p in s.Pieces)
            {
                if (p.Side == s.Side)
                    for (var i = 0; i < p.Cooldowns.Length; i++) p.Cooldowns[i] = Math.Max(0, p.Cooldowns[i] - 1);
                for (var i = p.Statuses.Count - 1; i >= 0; i--)
                {
                    var status = p.Statuses[i];
                    if ((status.FromFoe ? 1 - p.Side : p.Side) != s.Side) continue;
                    if (!status.Fresh) status.TurnsLeft--;
                    status.Fresh = false;
                    if (status.TurnsLeft > 0) p.Statuses[i] = status;
                    else p.Statuses.RemoveAt(i);
                }
            }
            if (s.Side == (int)ChessSide.Enemy && ++s.TurnsUsed >= data.Chess.TurnLimit)
            {
                Finish(s, ChessResult.Lost, events);
                return;
            }
            s.Side = 1 - s.Side;
        }

        // Bên hết nước đi thì tự qua lượt. Mỗi lần qua vẫn tính vào số lượt nên hai bên cùng kẹt thì dừng ở lượt cuối.
        private static void PassStuckSides(GameData data, ChessState s, List<ChessEvent> events)
        {
            while (s.Result == (int)ChessResult.None && !HasMove(data, s))
            {
                Emit(events, new ChessEvent { Kind = (int)ChessEventKind.TurnPassed, Value = s.Side });
                EndMove(data, s, events);
            }
        }

        private static bool HasMove(GameData data, ChessState s)
        {
            // Đa số trường hợp có ngay một quân đi thường được, khỏi liệt kê chiêu.
            foreach (var p in s.Pieces)
                if (p.Side == s.Side && !IsStunned(p) && StepCells(s, p, p.Class, 0, false) != 0) return true;
            var moves = new List<ChessMove>();
            foreach (var p in s.Pieces)
            {
                AddMoves(data, s, p, moves);
                if (moves.Count > 0) return true;
            }
            return false;
        }

        private static void Finish(ChessState s, ChessResult result, List<ChessEvent> events)
        {
            s.Result = (int)result;
            Emit(events, new ChessEvent { Kind = (int)ChessEventKind.Finished, Value = s.Result });
        }

        internal static void Emit(List<ChessEvent> events, ChessEvent e) => events?.Add(e);

        internal static bool IsStunned(ChessPiece p)
        {
            foreach (var status in p.Statuses)
                if (status.Kind == (int)ChessEffectKind.Stun) return true;
            return false;
        }

        internal static ChessPiece FindPiece(ChessState s, int id)
        {
            foreach (var p in s.Pieces)
                if (p.Id == id) return p;
            return null;
        }

        internal static ChessPiece PieceAt(ChessState s, int cell)
        {
            foreach (var p in s.Pieces)
                if (p.Cell == cell) return p;
            return null;
        }

        internal static ulong SideCells(ChessState s, int side)
        {
            ulong cells = 0;
            foreach (var p in s.Pieces)
                if (p.Side == side) cells |= ChessBoard.Bit(p.Cell);
            return cells;
        }

        internal static CharacterData FindCharacter(GameData data, string id)
        {
            foreach (var c in data.Characters)
                if (c.Id == id) return c;
            return null;
        }

        // Làm tròn nửa lên, cùng công thức với GrowthStats.
        internal static int Percent(int value, int percent) => (int)(((long)value * percent + 50) / 100);
    }
}
