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
        [SerializeField, Tooltip("Vệt nhạt: phần máu vừa mất")] private Image _hpTrail;
        [SerializeField, Tooltip("Vòng sáng toả dưới chân lúc ra chiêu")] private Image _castRing;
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
        public bool King { get; private set; }

        public void Bind(ChessPiece p, CharacterDefinition c, bool enemy)
        {
            var isNew = _character == null;
            _character = c;
            _enemy = enemy;
            _promoted = p.Promoted;
            King = p.Class == (int)ChessClass.King;
            Cell = p.Cell;
            _group.alpha = 1f;
            _picture.color = CatColor;
            _hpFill.color = enemy ? UiPalette.Current.Chess.EnemyHp : UiPalette.Current.Chess.PlayerHp;
            _hpTrail.color = UiPalette.Current.Chess.HpTrail;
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
            DOTween.Kill(_hpTrail);
            _hpFill.fillAmount = _hpTrail.fillAmount = max > 0 ? (float)Hp / max : 0f;
        }

        // Máu đổi ngay, vệt nhạt của phần vừa mất rút sau một nhịp.
        public void DropHp(int hp)
        {
            var before = _hpFill.fillAmount;
            SetHp(hp, MaxHp);
            var after = _hpFill.fillAmount;
            var trail = UiTuning.Current.ChessFeel.TrailSeconds;
            var seconds = TrailDelay + trail;
            UiTween.Value(_hpTrail, seconds, Ease.Linear, k => _hpTrail.fillAmount = HitFeel.Eased(before, after, HitFeel.Part(k * seconds, TrailDelay, trail), Ease.InOutQuad), manual: true);
        }

        public void SetCell(int cell) => Cell = cell;

        // Cutscene Ulti của riêng con này; không có thì null.
        public UltimateCutscene Cutscene
        {
            get
            {
                var prefab = _promoted ? _character.ChessPromotion.Cutscene : _character.UltimateCutscene;
                return prefab != null ? prefab.GetComponent<UltimateCutscene>() : null;
            }
        }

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

        private void FaceRight(bool right)
        {
            var scale = _picture.rectTransform.localScale;
            scale.x = right ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
            _picture.rectTransform.localScale = scale;
        }

        // ---- Tư thế: chỉ dời, nhún, nhuộm hình mèo quanh chân; ô và thanh máu đứng yên (spec game feel 3.2) ----

        private const float TrailDelay = 0.10f;
        // Bật lùi khi trúng chiêu: giữ rồi về.
        private const float KnockSeconds = 0.12f, KnockReturnSeconds = 0.20f;
        // Đánh cùng cột thì không có bên để lùi, nhấc nhẹ thay vào.
        private const float KnockLift = 10f;
        // Ngả và bật khi ra chiêu so với cảnh phóng to.
        private const float CastBack = 0.25f, CastForth = 0.7f;
        private const float CastLinger = 0.05f, CastReturnSeconds = 0.20f;
        private const float RingAlpha = 0.75f;

        private Color CatColor => _enemy ? UiPalette.Current.Chess.EnemyCat : UiPalette.Current.Chess.PlayerCat;

        private void Pose(float x, float y, float width, float height, float red = 0f)
        {
            var rect = _picture.rectTransform;
            rect.anchoredPosition = new Vector2(x, y);
            rect.localScale = new Vector3(FacingRight ? width : -width, height, 1f);
            _picture.color = CatColor + (UiPalette.Current.Chess.HurtTint - CatColor) * red;
        }

        private void Rest()
        {
            DOTween.Kill(_picture);
            Pose(0f, 0f, 1f, 1f);
            _base.rectTransform.localScale = Vector3.one;
            _castRing.gameObject.SetActive(false);
        }

        // Tư thế mới thay tư thế cũ; pose nhận số giây đã trôi.
        private void Move(float seconds, System.Action<float> pose)
        {
            Rest();
            if (seconds <= 0f) return;
            var tween = UiTween.Value(_picture, seconds, Ease.Linear, k => pose(k * seconds), manual: true);
            tween.OnComplete(Rest);
        }

        // Nhấc theo cung trong lúc đi; đáp thì gọi Land.
        public void Hop(float seconds)
        {
            var feel = UiTuning.Current.ChessFeel;
            Move(seconds, t =>
            {
                var arc = HitFeel.Arc(t / seconds);
                Pose(0f, feel.HopPx * arc, 1f - 0.4f * feel.Squash * arc, 1f + 0.5f * feel.Squash * arc);
            });
        }

        public void Land()
        {
            var feel = UiTuning.Current.ChessFeel;
            Idle();
            Move(feel.LandSeconds, t =>
            {
                var squash = 1.3f * feel.Squash * (1f - t / feel.LandSeconds);
                Pose(0f, 0f, 1f + squash, 1f - squash);
            });
        }

        // Vừa được chọn: nhún xuống, nảy lên, vòng chân thu về.
        public void Select()
        {
            var feel = UiTuning.Current.ChessFeel;
            var seconds = feel.SelectSeconds;
            Move(seconds, t =>
            {
                var k = t / seconds;
                var down = k < 0.25f ? k / 0.25f : 1f - HitFeel.Part(k, 0.25f, 0.18f);
                var up = HitFeel.Arc(HitFeel.Part(k, 0.29f, 0.71f));
                Pose(0f, 0.5f * feel.HopPx * up, 1f + feel.Squash * (down - 0.6f * up), 1f - feel.Squash * (down - 0.8f * up));
                _base.rectTransform.localScale = Vector3.one * HitFeel.Eased(1.35f, 1f, HitFeel.Part(k, 0f, 0.71f), Ease.OutCubic);
            });
        }

        // ---- Hoạt ảnh ----

        // Thở chậm, mỗi ô lệch một nhịp để cả bàn không cùng nhấp nhô.
        public void Idle()
        {
            var clip = Clip(s => s.Idle);
            var speed = clip != null ? UiTuning.Current.ChessFeel.IdleFps / clip.FramesPerSecond : 1f;
            var phase = Cell < 0 ? 0f : ChessBoard.Column(Cell) * 0.13f + ChessBoard.Row(Cell) * 0.21f;
            _frames.Play(clip, speed, null, phase * speed);
        }

        public void Walk(float speed) => _frames.Play(Clip(s => s.Walk), speed);

        // Ngả sau, bật tới đúng lúc trúng; khung Cast trải đều theo thi triển. direction: 1 phải, -1 trái, 0 thì theo hướng mặt.
        public void Cast(float castSeconds, float speed, int direction)
        {
            var feel = UiTuning.Current.ChessFeel;
            var clip = Clip(s => s.Cast);
            Once(clip, clip != null ? speed * clip.Frames.Count / clip.FramesPerSecond / (castSeconds + 0.1f) : speed);
            var side = direction != 0 ? direction : FacingRight ? 1 : -1;
            var release = castSeconds + CastLinger;
            Move(release + CastReturnSeconds, t =>
            {
                var back = HitFeel.Part(t, 0f, castSeconds * 0.55f);
                var forth = HitFeel.Part(t, castSeconds * 0.55f, castSeconds * 0.25f);
                var left = 1f - HitFeel.Part(t, release, CastReturnSeconds);
                var x = forth <= 0f ? HitFeel.Eased(0f, -CastBack * feel.WindUpPx, back, Ease.OutQuad)
                    : HitFeel.Eased(-CastBack * feel.WindUpPx, CastForth * feel.WindUpPx, forth, Ease.InCubic) * HitFeel.Eased(0f, 1f, left, Ease.InCubic);
                var squash = feel.Squash * (forth <= 0f ? back : -left);
                Pose(side * x, 0f, 1f + squash, 1f - squash);
                Ring(HitFeel.Part(t, 0f, release));
            });
        }

        private void Ring(float k)
        {
            _castRing.gameObject.SetActive(k < 1f);
            _castRing.rectTransform.localScale = new Vector3(HitFeel.Eased(0.72f, 1.74f, k, Ease.OutQuad), HitFeel.Eased(0.78f, 2f, k, Ease.OutQuad), 1f);
            var color = _castRing.color;
            color.a = RingAlpha * (1f - k);
            _castRing.color = color;
        }

        public void Hurt(float speed, float knockPx, int direction)
        {
            var feel = UiTuning.Current.ChessFeel;
            Once(Clip(s => s.Hurt), speed);
            Move(KnockSeconds + KnockReturnSeconds, t =>
            {
                var knock = 1f - HitFeel.Eased(0f, 1f, HitFeel.Part(t, KnockSeconds, KnockReturnSeconds), Ease.InOutSine);
                Pose(direction * knockPx * knock, direction == 0 ? KnockLift * knock : 0f, 1f - feel.Squash * knock, 1f + 0.7f * feel.Squash * knock, 1f - HitFeel.Part(t, 0.06f, 0.14f));
            });
        }

        public void Promote(float speed) => Once(Clip(s => s.Promote), speed);

        // Nằm luôn ở khung cuối rồi mờ dần, không quay lại đứng.
        public void Die(float speed, float seconds)
        {
            _frames.Play(Clip(s => s.Down), speed);
            UiTween.Fade(_group, 0f, seconds, Ease.InQuad, manual: true);
        }

        // Đã ngã trong cảnh phóng to nên trên bàn chỉ việc biến mất.
        public void Remove() => _group.alpha = 0f;

        // Thiếu bộ hoạt ảnh thì FramePlayer giữ hình cũ, trận vẫn chạy.
        private FrameClip Clip(System.Func<CharacterAnimationSet, FrameClip> pick) =>
            _character != null && _character.Animations != null ? pick(_character.Animations) : null;

        private void Once(FrameClip clip, float speed) => _frames.Play(clip, speed, Idle);
    }
}
