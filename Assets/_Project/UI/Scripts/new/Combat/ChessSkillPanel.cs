using System;
using BunDauPeo.Characters;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Cột phải, ba trạng thái: danh sách 4 chiêu, đang dùng một chiêu (Dùng, Huỷ), và đang được đi thêm (Không đi).
    public sealed class ChessSkillPanel : MonoBehaviour
    {
        [SerializeField, Tooltip("3 Kĩ năng rồi Ulti")] private ChessSkillButton[] _skills;
        [SerializeField] private GameObject _viewOnly;
        [SerializeField] private GameObject _detail;
        [SerializeField] private Text _detailName;
        [SerializeField] private Text _detailText;
        [SerializeField] private Button _useButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Text _cancelLabel;

        public void Init(Action<int> pickSkill, Action use, Action cancel)
        {
            for (var i = 0; i < _skills.Length; i++)
            {
                var index = i;
                _skills[i].Init(() => pickSkill(index));
            }

            _useButton.onClick.AddListener(() => use());
            _cancelButton.onClick.AddListener(() => cancel());
        }

        public void Show(ChessPiece piece, CharacterDefinition character, ChessBoardInput input)
        {
            var usingSkill = piece != null && input.Skill >= 0;
            var extra = input.ExtraMove;
            var enemy = piece != null && piece.Side == (int)ChessSide.Enemy;
            for (var i = 0; i < _skills.Length; i++)
            {
                var skill = piece == null || usingSkill || extra ? null : ChessViewText.SkillAt(character, piece.Promoted, i);
                _skills[i].Show(skill, piece != null ? piece.Cooldowns[i] : 0, !enemy && input.CanUse(i), enemy || input.Locked, i == ChessRules.UltimateIndex);
            }

            _viewOnly.SetActive(enemy && !extra);
            _detail.SetActive(usingSkill || extra);
            if (!usingSkill && !extra) return;
            _useButton.gameObject.SetActive(usingSkill);
            _useButton.interactable = input.CanConfirm;
            _cancelLabel.text = UiText.Get(extra ? "chess.skip_extra" : "chess.cancel");
            var current = usingSkill ? ChessViewText.SkillAt(character, piece.Promoted, input.Skill) : null;
            _detailName.text = extra ? UiText.Get("chess.extra_title") : current.DisplayName;
            _detailText.text = extra ? UiText.Get("chess.extra_hint") : current.Description + "\n" + UiText.Get("chess.use_hint");
        }
    }
}
