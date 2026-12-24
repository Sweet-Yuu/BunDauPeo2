using BunDauPeo.Characters;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Dải Ulti chéo màn: mèo, tên mèo, tên chiêu (spec Trận cờ 6, khung E). Hiện hay không do BattleSettings.TakeCutscene.
    public sealed class UltimateStrip : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _content;
        [SerializeField, Tooltip("Nội dung trượt vào từ bên phải bao nhiêu px")] private float _slideFrom = 700f;
        [SerializeField] private Image _portrait;
        [SerializeField] private Text _name;
        [SerializeField] private Text _skill;

        public bool IsOpen => _root.activeSelf;

        public void Show(CharacterDefinition character, bool enemy, string skill)
        {
            var palette = UiPalette.Current.Chess;
            _portrait.sprite = ChessUnitCard.PictureOf(character);
            _portrait.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            _name.text = enemy ? UiText.Format("chess.duel_enemy", character.DisplayName) : character.DisplayName;
            _skill.text = skill.ToUpperInvariant();
            _root.SetActive(true);
            DOTween.Kill(_content);
            _content.anchoredPosition = new Vector2(_slideFrom, 0f);
            UiTween.AnchorPos(_content, Vector2.zero, UiTuning.Current.Chess.UltimateSlideSeconds, Ease.OutCubic, manual: true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
