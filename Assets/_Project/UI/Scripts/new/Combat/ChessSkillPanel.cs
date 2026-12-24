using System;
using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Cột phải, ba trạng thái: danh sách 4 chiêu kèm nút Nhập thành, đang dùng chiêu hoặc nhập thành (Dùng, Huỷ), và đang được đi thêm (Không đi).
    public sealed class ChessSkillPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("3 Kĩ năng rồi Ulti")] private ChessSkillButton[] _skills;
        [SerializeField] private Button _castleButton;
        [SerializeField] private GameObject _viewOnly;
        [SerializeField] private GameObject _detail;
        [SerializeField] private Text _detailName;
        [SerializeField] private Text _detailMeta;
        [SerializeField] private Text _detailText;
        [SerializeField] private Button _useButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Text _cancelLabel;

        public void Init(Action<int> pickSkill, Action<int, RectTransform> holdSkill, Action release, Action castle, Action use, Action cancel)
        {
            for (var i = 0; i < _skills.Length; i++)
            {
                var index = i;
                _skills[i].Init(() => pickSkill(index), rect => holdSkill(index, rect), release);
            }

            _castleButton.onClick.AddListener(() => castle());
            _useButton.onClick.AddListener(() => use());
            _cancelButton.onClick.AddListener(() => cancel());
        }

        public void Show(ChessPiece piece, CharacterDefinition character, ChessBoardInput input)
        {
            var usingSkill = piece != null && input.Skill >= 0;
            var extra = input.ExtraMove;
            var aiming = usingSkill || input.Castling;
            var enemy = piece != null && piece.Side == (int)ChessSide.Enemy;
            for (var i = 0; i < _skills.Length; i++)
            {
                var skill = piece == null || aiming || extra ? null : ChessViewText.SkillAt(character, piece.Promoted, i);
                var cooldown = piece != null ? piece.Cooldowns[i] : 0;
                var ready = !enemy && input.CanUse(i);
                // Chiêu của địch, hoặc đang lượt địch: chỉ để xem nên không ghi lý do.
                var reason = ready || enemy || input.Locked || cooldown > 0 || piece == null ? "" : ChessViewText.BlockedReason(piece);
                _skills[i].Show(skill, cooldown, ready, reason, enemy, i == ChessRules.UltimateIndex);
            }

            _castleButton.gameObject.SetActive(input.CanCastle && !aiming && !extra);
            _viewOnly.SetActive(enemy && !extra);
            _detail.SetActive(aiming || extra);
            if (!aiming && !extra) return;
            _useButton.gameObject.SetActive(aiming);
            _useButton.interactable = input.CanConfirm;
            _cancelLabel.text = UiText.Get(extra ? "chess.skip_extra" : "chess.cancel");
            var current = usingSkill ? ChessViewText.SkillAt(character, piece.Promoted, input.Skill) : null;
            _detailName.text = extra ? UiText.Get("chess.extra_title") : usingSkill ? current.DisplayName : UiText.Get("chess.castle");
            _detailMeta.text = usingSkill ? ChessViewText.SkillMeta(current, input.Skill == ChessRules.UltimateIndex) : "";
            _detailText.text = extra ? UiText.Get("chess.extra_hint") : usingSkill ? current.Description
                : UiText.Get(input.CanSwitchRook ? "chess.castle_hint_two" : "chess.castle_hint");
        }
    }
}
