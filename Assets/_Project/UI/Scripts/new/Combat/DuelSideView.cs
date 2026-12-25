using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một con mèo trong cảnh phóng to: tên ở trên, máu ở dưới, số sát thương ở bên ngoài. Tư thế do DuelTimeline đưa vào.
    public sealed class DuelSideView : MonoBehaviour
    {
        // "CHÍ MẠNG!" bật cả chữ một lần, lâu hơn một chữ số chút.
        private const float CritPopSeconds = 0.16f;
        // Hiệu ứng nổ to và khói chạy chậm hơn, nhanh hơn clip gốc 12 khung/giây.
        private const float BlastFps = 10f;
        private const float SmokeFps = 14f;

        [SerializeField, Tooltip("Hình lật bằng tỉ lệ ngang âm khi nhìn sang trái; tâm xoay ở chân")] private Image _cat;
        [SerializeField, Tooltip("Chỗ đứng của mèo; con đang đánh được đưa lên trên con kia")] private Transform _catHome;
        [SerializeField] private Text _name;
        [SerializeField] private Image _hpFill;
        [SerializeField, Tooltip("Vệt nhạt: phần máu vừa mất")] private Image _hpTrail;
        [SerializeField] private Text _hpText;
        [SerializeField] private FramePlayer _fx;
        [SerializeField, Tooltip("Vụ nổ to khi Vua bị hạ")] private FramePlayer _blast;
        [SerializeField, Tooltip("Khói lúc rơi xuống đất")] private FramePlayer _smoke;
        [SerializeField] private HitNumber _damage;
        [SerializeField] private RectTransform _crit;

        private ChessPieceView _piece;
        private int _hp;
        private float _hpBefore;
        private Color _color;

        public void Show(ChessPieceView piece)
        {
            var palette = UiPalette.Current.Chess;
            _piece = piece;
            _hp = piece.Hp;
            _cat.sprite = ChessUnitCard.PictureOf(piece.Character);
            _color = piece.Enemy ? palette.EnemyCat : palette.PlayerCat;
            _name.text = piece.Enemy ? UiText.Format("chess.duel_enemy", piece.Character.DisplayName) : piece.Character.DisplayName;
            _hpFill.color = piece.Enemy ? palette.EnemyHp : palette.PlayerHp;
            _hpTrail.color = palette.HpTrail;
            ShowHp();
            _hpBefore = _hpTrail.fillAmount = _hpFill.fillAmount;
            _fx.gameObject.SetActive(false);
            _blast.gameObject.SetActive(false);
            _smoke.gameObject.SetActive(false);
            _damage.gameObject.SetActive(false);
            _crit.gameObject.SetActive(false);
        }

        public void ToFront() => _catHome.SetAsLastSibling();

        public void Apply(in DuelPose pose)
        {
            var rect = _cat.rectTransform;
            var side = Mathf.Sign(rect.localScale.x);
            rect.anchoredPosition = new Vector2(pose.Offset.x * side, pose.Offset.y);
            rect.localScale = new Vector3(pose.Scale.x * side, pose.Scale.y, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, -pose.Angle * side);
            var color = _color + (UiPalette.Current.Chess.HurtTint - _color) * pose.Red;
            color.a = _color.a * pose.Alpha;
            _cat.color = color;

            // Thiếu bộ hoạt ảnh thì giữ hình cũ; bộ ảnh khác số khung thì lấy khung gần nhất.
            var frames = Frames(pose.Clip);
            if (frames == null || frames.Count == 0) return;
            var sprite = frames[pose.Clip == DuelClip.Idle ? pose.Frame % frames.Count : Mathf.Min(pose.Frame, frames.Count - 1)];
            if (sprite != null) _cat.sprite = sprite;
        }

        private IReadOnlyList<Sprite> Frames(DuelClip clip)
        {
            var clips = _piece.Character.Animations;
            if (clips == null) return null;
            var picked = clip switch
            {
                DuelClip.Attack => clips.Attack,
                DuelClip.Hurt => clips.Hurt,
                DuelClip.Down => clips.Down,
                _ => clips.Idle,
            };
            return picked != null ? picked.Frames : null;
        }

        public void Hit(ChessEvent hit, HitStyle style, bool heavy, FrameClip fx, float speed)
        {
            var palette = UiPalette.Current.Chess;
            _hp = Mathf.Max(0, _hp - hit.Value);
            ShowHp();
            _damage.Show($"−{hit.Value}", heavy ? palette.HeavyNumber : palette.LightNumber, style.NumberSize, whiteFirst: heavy);
            DOTween.Kill(_crit);
            _crit.gameObject.SetActive(hit.Crit);
            if (hit.Crit)
                UiTween.Value(_crit, CritPopSeconds, Ease.Linear, k => _crit.localScale = Vector3.one * HitFeel.Eased(UiTuning.Current.ChessFeel.NumberPop, 1f, k, Ease.OutBack), manual: true);
            _fx.transform.localScale = Vector3.one * style.FxScale;
            Play(_fx, fx, speed, HitFeel.SecondFrame(fx));
        }

        public void Blast(FrameClip fx, float speed) => PlayAt(_blast, fx, BlastFps, speed, HitFeel.SecondFrame(fx));

        public void Smoke(FrameClip fx, float speed) => PlayAt(_smoke, fx, SmokeFps, speed, 0f);

        // k: 0 vệt còn nguyên phần vừa mất, 1 đã rút hết.
        public void SetTrail(float k) => _hpTrail.fillAmount = _hpBefore + (_hpFill.fillAmount - _hpBefore) * k;

        private static void PlayAt(FramePlayer player, FrameClip clip, float fps, float speed, float startAt)
        {
            if (clip != null) Play(player, clip, speed * fps / clip.FramesPerSecond, startAt);
        }

        private static void Play(FramePlayer player, FrameClip clip, float speed, float startAt)
        {
            player.gameObject.SetActive(true);
            player.Play(clip, speed, () => player.gameObject.SetActive(false), startAt);
        }

        private void ShowHp()
        {
            _hpFill.fillAmount = (float)_hp / _piece.MaxHp;
            _hpText.text = $"{_hp}/{_piece.MaxHp}";
        }
    }
}
