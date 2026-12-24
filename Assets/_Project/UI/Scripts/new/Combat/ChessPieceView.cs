using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một quân trên bàn. Máu và ô ở đây là thứ đang vẽ; giữa hoạt cảnh chúng đi sau ChessState, hết hoạt cảnh thì Bind lại cho khớp.
    public sealed class ChessPieceView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _base;
        [SerializeField] private Image _picture;
        [SerializeField] private FramePlayer _frames;
        [SerializeField] private Image _hpFill;
        [SerializeField, Tooltip("Tên class dưới chân; tắt ở UiTuning.Chess.ShowClassText")] private GameObject _label;
        [SerializeField] private Text _labelText;
        [SerializeField, Tooltip("Một trạng thái đáng chú ý nhất, còn nữa thì +N")] private GameObject _status;
        [SerializeField] private Image _statusPicture;
        [SerializeField] private Text _statusMore;

        private CharacterDefinition _character;
        private bool _enemy;
        private bool _promoted;

        public RectTransform Rect => (RectTransform)transform;
        public int Cell { get; private set; } = -1;
        public int Hp { get; private set; }
        public int MaxHp { get; private set; }
        public CharacterDefinition Character => _character;
        public bool Enemy => _enemy;

        public void Bind(ChessPiece p, CharacterDefinition c, bool enemy)
        {
            var isNew = _character == null;
            _character = c;
            _enemy = enemy;
            _promoted = p.Promoted;
            Cell = p.Cell;
            _group.alpha = 1f;
            _picture.color = enemy ? UiPalette.Current.Chess.EnemyCat : UiPalette.Current.Chess.PlayerCat;
            _hpFill.color = enemy ? UiPalette.Current.Chess.EnemyHp : UiPalette.Current.Chess.PlayerHp;
            SetHp(p.Hp, p.MaxHp);
            SetSelected(false);
            _label.SetActive(UiTuning.Current.Chess.ShowClassText);
            _labelText.text = ChessViewText.ClassName(p.Class);
            _labelText.color = UiPalette.Current.Chess.ClassText((ChessClass)p.Class);
            ShowStatus(p);
            if (!isNew) return;
            FaceRight(StartsFacingRight(enemy));
            Idle();
        }

        private void ShowStatus(ChessPiece p)
        {
            _status.SetActive(p.Statuses.Count > 0);
            if (p.Statuses.Count == 0) return;
            var top = ChessEffectText.Top(p.Statuses);
            _statusPicture.sprite = UiPalette.Current.Chess.Effect((ChessEffectKind)top.Kind, top.Value).Icon;
            _statusMore.gameObject.SetActive(p.Statuses.Count > 1);
            _statusMore.text = $"+{p.Statuses.Count - 1}";
        }

        public void SetSelected(bool selected) => _base.color = selected ? UiPalette.Current.Chess.SelectedBase
            : _enemy ? UiPalette.Current.Chess.EnemyBase : UiPalette.Current.Chess.PlayerBase;

        public void SetHp(int hp, int max)
        {
            MaxHp = max;
            Hp = Mathf.Clamp(hp, 0, max);
            _hpFill.fillAmount = max > 0 ? (float)Hp / max : 0f;
        }

        public void SetCell(int cell) => Cell = cell;

        public ChessSkillDefinition SkillAt(int index) => ChessViewText.SkillAt(_character, _promoted, index);

        // ---- Quay mặt: hình vẽ nhìn sang phải, quay trái là lật riêng hình (thanh máu và huy hiệu không lật) ----

        public static bool StartsFacingRight(bool enemy) => !enemy;

        // 1: sang phải, -1: sang trái, 0: cùng cột nên giữ hướng cũ.
        public static int Direction(int fromCell, int toCell) => System.Math.Sign(ChessBoard.Column(toCell) - ChessBoard.Column(fromCell));

        public bool FacingRight => _picture.rectTransform.localScale.x > 0f;

        public void Face(int fromCell, int toCell)
        {
            var direction = Direction(fromCell, toCell);
            if (direction != 0) FaceRight(direction > 0);
        }

        private void FaceRight(bool right) => _picture.rectTransform.localScale = new Vector3(right ? 1f : -1f, 1f, 1f);

        // ---- Hoạt ảnh ----

        public void Idle() => _frames.Play(Clip(s => s.Idle), 1f);

        public void Walk(float speed) => _frames.Play(Clip(s => s.Walk), speed);

        public void Attack(float speed) => Once(Clip(s => s.Attack), speed);

        public void Cast(float speed) => Once(Clip(s => s.Cast), speed);

        public void Hurt(float speed) => Once(Clip(s => s.Hurt), speed);

        public void Promote(float speed) => Once(Clip(s => s.Promote), speed);

        // Nằm luôn ở khung cuối rồi mờ dần, không quay lại đứng.
        public void Die(float speed, float seconds)
        {
            _frames.Play(Clip(s => s.Down), speed);
            UiTween.Fade(_group, 0f, seconds, Ease.InQuad, manual: true);
        }

        // Thiếu bộ hoạt ảnh thì FramePlayer giữ hình cũ, trận vẫn chạy.
        private FrameClip Clip(System.Func<CharacterAnimationSet, FrameClip> pick) =>
            _character != null && _character.Animations != null ? pick(_character.Animations) : null;

        private void Once(FrameClip clip, float speed) => _frames.Play(clip, speed, Idle);
    }
}
