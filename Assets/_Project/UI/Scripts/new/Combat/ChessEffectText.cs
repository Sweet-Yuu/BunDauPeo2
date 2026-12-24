using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Icon, màu và chữ ngắn của một hiệu ứng trên nút chiêu.
    public readonly struct ChessEffectChip
    {
        public readonly Sprite Icon;
        public readonly Color Color;
        public readonly string Text;

        public ChessEffectChip(Sprite icon, Color color, string text)
        {
            Icon = icon;
            Color = color;
            Text = text;
        }
    }

    // Một dòng ở bảng khi giữ: tên hiệu ứng kèm số và số lượt, rồi nghĩa.
    public readonly struct ChessEffectLine
    {
        public readonly Sprite Icon;
        public readonly Color Color;
        public readonly string Title;
        public readonly string Text;

        public ChessEffectLine(Sprite icon, Color color, string title, string text)
        {
            Icon = icon;
            Color = color;
            Title = title;
            Text = text;
        }
    }

    // Chữ hiệu ứng suy từ dữ liệu chiêu (spec Trận cờ 6.1), không viết tay cho từng chiêu.
    public static class ChessEffectText
    {
        // Chỉ dùng khi chưa nạp GameData (test, xem trước trong Editor).
        private const int DefaultCritPercent = 150;

        public static List<ChessEffectChip> Chips(ChessSkillDefinition skill) => skill.Effects.Select(e =>
        {
            var style = UiPalette.Current.Chess.Effect(e.Kind, e.Value);
            return new ChessEffectChip(style.Icon, style.Text, ChipText(e));
        }).ToList();

        public static List<ChessEffectLine> Lines(ChessSkillDefinition skill) => skill.Effects.Select(e =>
            Line(e.Kind, e.Value, "chess.tip_turns", e.Turns, e.Kind == ChessEffectKind.MoveAs ? MoveText(e) : Meaning(e.Kind, e.Value))).ToList();

        public static ChessEffectLine Line(ChessStatus status)
        {
            var kind = (ChessEffectKind)status.Kind;
            return Line(kind, status.Value, "chess.tip_turns_left", status.TurnsLeft, Meaning(kind, status.Value));
        }

        // Trạng thái vẽ trên quân cờ: choáng, rồi Nguyền, rồi cái mới nhất. Danh sách không được rỗng.
        public static ChessStatus Top(List<ChessStatus> statuses)
        {
            var i = statuses.FindIndex(s => s.Kind == (int)ChessEffectKind.Stun);
            if (i < 0) i = statuses.FindIndex(s => s.Kind == (int)ChessEffectKind.TakenPercent && s.Value > 100);
            return statuses[i < 0 ? statuses.Count - 1 : i];
        }

        private static ChessEffectLine Line(ChessEffectKind kind, int value, string turnsKey, int turns, string text)
        {
            var style = UiPalette.Current.Chess.Effect(kind, value);
            var title = $"{Name(kind, value)} {Amount(kind, value)}".TrimEnd();
            // Choáng không ghi số lượt: nó kéo qua lượt đối thủ, câu nghĩa đã nói rõ tới lúc nào.
            if (turns > 0 && kind != ChessEffectKind.Stun) title = UiText.Format(turnsKey, title, turns);
            return new ChessEffectLine(style.Icon, style.Text, title, text);
        }

        private static string ChipText(ChessSkillEffect e)
        {
            if (e.Kind == ChessEffectKind.MoveAs)
                return e.MoveLimit > 0 ? UiText.Format("chess.chip_move", e.MoveLimit) : UiText.Format("chess.chip_like", ChessViewText.ClassName((int)e.MoveClass));
            var amount = Amount(e.Kind, e.Value);
            return amount != "" ? amount : Name(e.Kind, e.Value);
        }

        private static string Name(ChessEffectKind kind, int value) => UiText.Get(Key(kind, value));

        private static string Amount(ChessEffectKind kind, int value) => kind switch
        {
            ChessEffectKind.Damage or ChessEffectKind.Heal => $"{value}%",
            ChessEffectKind.CritBonus => $"+{value}%",
            ChessEffectKind.AttackPercent or ChessEffectKind.TakenPercent => value >= 100 ? $"+{value - 100}%" : $"−{100 - value}%",
            ChessEffectKind.ReduceCooldown => UiText.Format("chess.chip_cooldown", value),
            _ => "",
        };

        private static string Meaning(ChessEffectKind kind, int value)
        {
            var times = kind == ChessEffectKind.CritBonus ? CritPercent : value;
            return UiText.Format($"{Key(kind, value)}_desc", value, UiText.Decimal(times / 100f, "0.##"));
        }

        private static string MoveText(ChessSkillEffect e)
        {
            var name = ChessViewText.ClassName((int)e.MoveClass);
            var move = e.MoveLimit > 0 ? UiText.Format("chess.fx_move_limit", name, e.MoveLimit) : UiText.Format("chess.fx_move_desc", name);
            var jumps = e.IgnoreBlockers || e.MoveClass == ChessClass.Knight;
            return $"{move}, {UiText.Get(jumps ? "chess.fx_move_jump" : "chess.fx_move_no_jump")}";
        }

        private static int CritPercent => ServiceLocator.TryGet<GameData>(out var data) ? data.Chess.CritPercent : DefaultCritPercent;

        private static string Key(ChessEffectKind kind, int value) => kind switch
        {
            ChessEffectKind.Damage => "chess.fx_damage",
            ChessEffectKind.Heal => "chess.fx_heal",
            ChessEffectKind.AttackPercent => "chess.fx_attack",
            ChessEffectKind.TakenPercent => value > 100 ? "chess.fx_curse" : "chess.fx_guard",
            ChessEffectKind.CritBonus => "chess.fx_crit",
            ChessEffectKind.Stun => "chess.fx_stun",
            ChessEffectKind.ReduceCooldown => "chess.fx_cooldown",
            ChessEffectKind.MoveAs => "chess.fx_move",
            ChessEffectKind.DoubleMove => "chess.fx_double",
            _ => "chess.fx_extra",
        };
    }
}
