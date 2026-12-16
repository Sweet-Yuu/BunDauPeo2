using BunDauPeo.Characters;
using BunDauPeo.Combat;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Hình của một người trong trận. HP hiển thị đi theo từng đòn (ApplyDelta lúc đòn chạm), không đọc BattleUnit.Hp,
    // vì trận chạy đồng bộ nên Hp thật đã là giá trị cuối trước khi hoạt hình phát tới.
    // Thanh máu, chớp, mờ khi chết, nhích là tween Manual: BattleView tua bằng đồng hồ trận (tạm dừng thì đứng).
    [RequireComponent(typeof(CanvasGroup))]
    public class BattleUnitView : MonoBehaviour
    {
        private static readonly Color EnemyColor = new(0.55f, 0.12f, 0.15f);
        private static readonly Color BossColor = new(0.40f, 0.06f, 0.10f);

        [SerializeField] private Image _body;
        [SerializeField] private Text _name;
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private Image _targetMarker;
        [SerializeField] private Button _button;

        private static readonly Color SpriteFlash = new(1f, 0.45f, 0.45f);

        private CanvasGroup _group;
        private bool _defaultKept;
        private Sprite _defaultSprite;
        private Image.Type _defaultType;
        private Color _flashColor = Color.white;
        private Color _baseColor;

        public BattleUnit Unit { get; private set; }
        public int ShownHp { get; private set; }
        // Vị trí nghỉ (toạ độ neo); đòn nhích khỏi đây rồi về.
        public Vector2 Home { get; private set; }
        public Button Button => _button;

        private CanvasGroup Group => _group != null ? _group : _group = GetComponent<CanvasGroup>();

        public static Color ClassColor(CharacterClass cls) => cls switch
        {
            CharacterClass.Tank => new Color(0.45f, 0.55f, 0.68f),
            CharacterClass.Fighter => new Color(0.92f, 0.42f, 0.27f),
            CharacterClass.Support => new Color(0.47f, 0.78f, 0.47f),
            CharacterClass.Marksman => new Color(0.95f, 0.80f, 0.25f),
            CharacterClass.Mage => new Color(0.66f, 0.46f, 0.86f),
            _ => new Color(0.7f, 0.7f, 0.7f),
        };

        // box: hộp theo BattleLayout (gốc trái trên).
        public void Bind(BattleUnit unit, Rect box)
        {
            gameObject.SetActive(true);
            KillTweens();
            Unit = unit;
            ShownHp = unit.Hp;

            var rect = (RectTransform)transform;
            rect.anchoredPosition = Home = BattleLayout.ToAnchored(box.center);
            rect.sizeDelta = box.size;

            if (!_defaultKept)
            {
                _defaultKept = true;
                _defaultSprite = _body.sprite;
                _defaultType = _body.type;
            }

            var art = unit.Enemy != null ? unit.Enemy.Sprite : null;
            _body.sprite = art != null ? art : _defaultSprite;
            _body.type = art != null ? Image.Type.Simple : _defaultType;
            _body.preserveAspect = art != null;
            _flashColor = art != null ? SpriteFlash : Color.white;
            _baseColor = art != null ? Color.white : unit.IsAlly ? ClassColor(unit.Character.Class) : unit.IsBoss ? BossColor : EnemyColor;
            _body.color = _baseColor;
            _name.text = unit.DisplayName;
            _hpFill.fillAmount = unit.HpRatio;
            ShowHpText();
            _targetMarker.enabled = false;
            Group.alpha = unit.IsAlive ? 1f : 0f;
            Group.blocksRaycasts = unit.IsAlive;
        }

        public void Hide()
        {
            KillTweens();
            Unit = null;
            gameObject.SetActive(false);
        }

        public void SetTargeted(bool on) => _targetMarker.enabled = on;

        // Âm là sát thương, dương là hồi máu.
        public void ApplyDelta(int delta)
        {
            ShownHp = Mathf.Clamp(ShownHp + delta, 0, Unit.MaxHp);
            ShowHpText();
            var b = UiTuning.Current.Battle;

            // Đòn mới tới giữa chừng: thanh chạy tiếp từ chỗ đang đứng, cùng tốc độ.
            DOTween.Kill(_hpFill);
            var target = (float)ShownHp / Unit.MaxHp;
            UiTween.Fill(_hpFill, target, Mathf.Abs(target - _hpFill.fillAmount) / b.HpFillPerSecond, Ease.Linear, manual: true);

            if (delta < 0)
            {
                DOTween.Kill(_body);
                _body.color = _flashColor;
                UiTween.Color(_body, _baseColor, b.HitFlashSeconds, Ease.Linear, manual: true);
            }

            // Chết thì mờ dần rồi thôi nhận chạm; hồi máu không hồi sinh nên không cần chiều ngược lại.
            if (ShownHp > 0) return;
            var group = Group;
            DOTween.Kill(group);
            var fade = UiTween.Fade(group, 0f, group.alpha * b.DeathFadeSeconds, Ease.Linear, manual: true);
            if (fade == null) group.blocksRaycasts = false;
            else fade.OnComplete(() => group.blocksRaycasts = false);
        }

        private void ShowHpText()
        {
            if (_hpText != null) _hpText.text = CombatViewText.UnitHp(ShownHp, Unit.MaxHp);
        }

        // Nhích về phía mục tiêu rồi về chỗ trong seconds: Yoyo 2 lượt, mỗi lượt một nửa (StrikeEase OutSine = sin(πt) cũ).
        public void Strike(Vector2 offset, float seconds)
        {
            var rect = (RectTransform)transform;
            DOTween.Kill(rect);
            rect.anchoredPosition = Home;
            UiTween.AnchorPos(rect, Home + offset, seconds / 2f, UiTuning.Current.Battle.StrikeEase, manual: true)
                ?.SetLoops(2, LoopType.Yoyo);
        }

        public void Rest()
        {
            DOTween.Kill(transform);
            ((RectTransform)transform).anchoredPosition = Home;
        }

        // View dùng lại giữa các trận/đợt (L-070): tween của người cũ không được chạy tiếp trên người mới.
        private void KillTweens()
        {
            DOTween.Kill(_hpFill);
            DOTween.Kill(_body);
            DOTween.Kill(Group);
            DOTween.Kill(transform);
        }
    }
}
