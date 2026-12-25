using BunDauPeo.Characters;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Dải Ulti chéo màn: mèo, tên mèo, tên chiêu (spec Trận cờ 6, khung E). Hiện hay không do BattleSettings.TakeCutscene.
    public sealed class UltimateStrip : MonoBehaviour
    {
        // Trượt ra trái ở cuối dải.
        private const float OutSeconds = 0.12f, OutPx = 500f;
        // Tên chiêu bật từ to về vừa ngay sau khi trượt vào.
        private const float PopSeconds = 0.18f, PopFrom = 1.35f;

        [SerializeField] private GameObject _root;
        [SerializeField] private RectTransform _content;
        [SerializeField, Tooltip("Nội dung trượt vào từ bên phải bao nhiêu px")] private float _slideFrom = 700f;
        [SerializeField, Tooltip("Tâm nhún ở chân")] private Image _portrait;
        [SerializeField] private FramePlayer _frames;
        [SerializeField] private Text _name;
        [SerializeField] private Text _skill;

        public bool IsOpen => _root.activeSelf;

        // seconds: cả dải, tính theo giây trận; speed chỉ để khung ảnh chạy cùng nhịp.
        public void Show(CharacterDefinition character, bool enemy, string skill, float seconds, float speed)
        {
            var palette = UiPalette.Current.Chess;
            _portrait.sprite = ChessUnitCard.PictureOf(character);
            _portrait.color = enemy ? palette.EnemyCat : palette.PlayerCat;
            _name.text = enemy ? UiText.Format("chess.duel_enemy", character.DisplayName) : character.DisplayName;
            _skill.text = skill.ToUpperInvariant();
            _root.SetActive(true);
            var slide = UiTuning.Current.Chess.UltimateSlideSeconds;
            var squash = UiTuning.Current.ChessFeel.Squash;
            // Trượt vào xong mới tung chiêu: giữ khung đầu của Cast trong lúc trượt.
            if (character.Animations != null) _frames.Play(character.Animations.Cast, speed, null, -slide * speed);
            DOTween.Kill(_content);
            UiTween.Value(_content, seconds, Ease.Linear, k =>
            {
                var t = k * seconds;
                var x = HitFeel.Eased(_slideFrom, 0f, HitFeel.Part(t, 0f, slide), Ease.OutCubic) - HitFeel.Eased(0f, OutPx, HitFeel.Part(t, seconds - OutSeconds, OutSeconds), Ease.InCubic);
                _content.anchoredPosition = new Vector2(x, 0f);
                var pop = HitFeel.Part(t, slide, PopSeconds);
                _skill.transform.localScale = Vector3.one * (t < slide ? 1f : HitFeel.Eased(PopFrom, 1f, pop, Ease.OutBack));
                var land = t < slide ? 0f : squash * (1f - pop);
                _portrait.transform.localScale = new Vector3(1f + land, 1f - land, 1f);
            }, manual: true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
