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

        // Ulti ghi thêm "Ulti"; dòng này ở bảng khi giữ và bảng đang dùng chiêu.
        public static string SkillMeta(ChessSkillDefinition skill, bool ultimate) =>
            UiText.Format(ultimate ? "chess.skill_wait_ulti" : "chess.skill_wait", skill.Cooldown);

        // Vì sao quân mình chưa dùng được một chiêu không phải chờ.
        public static string BlockedReason(ChessPiece piece) =>
            UiText.Get(piece.Statuses.Exists(s => s.Kind == (int)ChessEffectKind.Stun) ? "chess.stunned_now" : "chess.no_target");

        public static string AimBanner(ChessAimKind kind) => UiText.Get(kind switch
        {
            ChessAimKind.Place => "chess.aim_place",
            ChessAimKind.FromSelf => "chess.aim_from_self",
            _ => "chess.aim_target",
        });

        public static string Result(int result) => UiText.Get(result == (int)ChessResult.Won ? "chess.won" : "chess.lost");

        // Quân đã phong cấp chỉ còn Ulti mới; ô trống trả null.
        public static ChessSkillDefinition SkillAt(CharacterDefinition character, bool promoted, int index)
        {
            if (index == ChessRules.UltimateIndex) return promoted ? character.ChessPromotion.Ultimate : character.ChessUltimate;
            return promoted || index >= character.ChessSkills.Count ? null : character.ChessSkills[index];
        }
    }
}
