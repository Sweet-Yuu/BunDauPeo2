using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Chữ của màn trận cờ. Thuần, để test không cần scene.
    public static class ChessViewText
    {
        public static string Turns(int used, int limit) => UiText.Format("chess.turns", used.ToString("00"), limit.ToString("00"));

        public static string ClassName(int chessClass) => UiText.Get($"chess.class_{((ChessClass)chessClass).ToString().ToLowerInvariant()}");

        public static string ClassLine(ChessPiece piece) => UiText.Format("chess.class_hp",
            $"<color=#{ColorUtility.ToHtmlStringRGB(UiPalette.Current.Chess.ClassText((ChessClass)piece.Class))}>{ClassName(piece.Class)}</color>", piece.Hp, piece.MaxHp);

        public static string StatLine(ChessPiece piece) => UiText.Format("chess.stats", piece.Attack, piece.Crit);

        public static string StatusLine(ChessPiece piece)
        {
            if (piece.Statuses.Count == 0) return UiText.Get("chess.no_status");
            var lines = new List<string>();
            foreach (var s in piece.Statuses)
            {
                var key = (ChessEffectKind)s.Kind switch
                {
                    ChessEffectKind.AttackPercent => "chess.status_attack",
                    ChessEffectKind.TakenPercent => "chess.status_taken",
                    ChessEffectKind.CritBonus => "chess.status_crit",
                    _ => "chess.status_stun",
                };
                lines.Add(UiText.Format(key, s.Value, s.TurnsLeft));
            }

            return string.Join("\n", lines);
        }

        // Dòng dưới tên chiêu: đang chờ thì ghi còn mấy nước, không thì ghi mô tả.
        public static string SkillLine(ChessSkillDefinition skill, int cooldown) =>
            cooldown > 0 ? UiText.Format("chess.cooldown", cooldown) : skill.Description;

        public static string Result(int result) => UiText.Get(result == (int)ChessResult.Won ? "chess.won" : "chess.lost");

        // Quân đã phong cấp chỉ còn Ulti mới; ô trống trả null.
        public static ChessSkillDefinition SkillAt(CharacterDefinition character, bool promoted, int index)
        {
            if (index == ChessRules.UltimateIndex) return promoted ? character.ChessPromotion.Ultimate : character.ChessUltimate;
            return promoted || index >= character.ChessSkills.Count ? null : character.ChessSkills[index];
        }
    }
}
