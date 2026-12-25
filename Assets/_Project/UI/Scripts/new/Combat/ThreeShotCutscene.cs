using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Mẫu cutscene ba cảnh: lấy đà, cận mặt, tung chiêu kèm tên. Ảnh, màu, góc máy chỉnh ở prefab của từng mèo.
    public sealed class ThreeShotCutscene : UltimateCutscene
    {
        [Serializable]
        public struct Shot
        {
            public Sprite Picture;
            [Tooltip("Chỗ bàn chân so với giữa màn, lúc vào cảnh")] public Vector2 From;
            [Tooltip("Chỗ bàn chân so với giữa màn, lúc hết cảnh")] public Vector2 To;
            [Tooltip("Phóng to bao nhiêu lần lúc vào cảnh")] public float ScaleFrom;
            [Tooltip("Phóng to bao nhiêu lần lúc hết cảnh")] public float ScaleTo;
        }

        private const float FadeIn = 0.12f, CutFlash = 0.14f, OutFlash = 0.12f, FlashPeak = 0.85f;
        private const float RaySpin = 24f, LineSpeed = 5200f, Drift = 100f, LeapPx = 150f, LeapAngle = 14f;
        private const float StarNear = 160f, StarFar = 1150f;
        private const float NamePop = 0.18f, NameFrom = 1.7f;

        [Header("Ba cảnh")]
        [SerializeField] private Shot _charge;
        [SerializeField] private Shot _face;
        [SerializeField] private Shot _release;
        [SerializeField, Range(0f, 1f), Tooltip("Cắt sang cận mặt ở phần nào của cutscene")] private float _faceAt = 0.36f;
        [SerializeField, Range(0f, 1f), Tooltip("Cắt sang tung chiêu ở phần nào của cutscene")] private float _releaseAt = 0.66f;
        [SerializeField, Tooltip("Hoạt ảnh chiêu ở cảnh tung chiêu, bao nhiêu khung cũng được")] private Sprite[] _effectFrames = Array.Empty<Sprite>();
        [SerializeField, Tooltip("Màu nền cảnh lấy đà")] private Color _chargeBack;
        [SerializeField, Tooltip("Màu nền cảnh cận mặt và tung chiêu")] private Color _mainBack;

        [Header("Các lớp trong prefab")]
        [SerializeField] private Image _back;
        [SerializeField] private Image _rays;
        [SerializeField, Tooltip("Hai tấm vệt tốc độ nối đuôi")] private RectTransform _lines;
        [SerializeField, Tooltip("Tâm phóng ở chân")] private Image _portrait;
        [SerializeField] private Image _effect;
        [SerializeField] private RectTransform _stars;
        [SerializeField] private CanvasGroup _nameBand;
        [SerializeField] private Image _flash;

        public float FaceAt => _faceAt;
        public float ReleaseAt => _releaseAt;

        public override void Draw(float time)
        {
            float face = _faceAt * Seconds, release = _releaseAt * Seconds;
            var shot = time < face ? 0 : time < release ? 1 : 2;
            var part = shot == 0 ? HitFeel.Part(time, 0f, face) : shot == 1 ? HitFeel.Part(time, face, release - face) : HitFeel.Part(time, release, Seconds - release);
            Background(shot, time);
            Cat(shot, shot == 0 ? _charge : shot == 1 ? _face : _release, part);
            Stars(shot, part);

            _effect.enabled = shot == 2 && _effectFrames.Length > 0;
            if (_effect.enabled) _effect.sprite = _effectFrames[Mathf.Min(Mathf.FloorToInt(part * _effectFrames.Length), _effectFrames.Length - 1)];

            _nameBand.alpha = shot == 2 ? HitFeel.Part(part, 0f, 0.12f) : 0f;
            if (SkillText != null) SkillText.transform.localScale = Vector3.one * HitFeel.Eased(NameFrom, 1f, HitFeel.Part(time, release, NamePop), Ease.OutBack);

            var cut = shot == 0 ? 0f : 1f - HitFeel.Part(time, shot == 1 ? face : release, CutFlash);
            SetAlpha(_flash, Flash ? FlashPeak * Mathf.Max(cut, HitFeel.Part(time, Seconds - OutFlash, OutFlash)) : 0f);
        }

        private void Background(int shot, float time)
        {
            var color = shot == 0 ? _chargeBack : _mainBack;
            color.a = HitFeel.Part(time, 0f, FadeIn);
            _back.color = color;
            SetAlpha(_rays, shot == 1 ? 0f : shot == 0 ? 0.22f * color.a : 0.45f);
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, time * RaySpin);
            _lines.gameObject.SetActive(shot > 0);
            // Hai tấm rộng bằng nhau: đi hết một tấm thì quay lại đầu.
            _lines.anchoredPosition = new Vector2(-Mathf.Repeat(time * LineSpeed, _lines.rect.width), 0f);
        }

        private void Cat(int shot, in Shot move, float part)
        {
            _portrait.sprite = move.Picture;
            _portrait.enabled = move.Picture != null;
            var zoom = shot == 0 ? Ease.InOutQuad : shot == 1 ? Ease.OutQuad : Ease.OutCubic;
            // Cận mặt lao vào nhanh rồi trôi chậm; tung chiêu nhảy vào theo cung.
            var enter = shot == 0 ? part : HitFeel.Part(part, 0f, shot == 1 ? 0.22f : 0.4f);
            var leap = shot == 2 ? HitFeel.Part(part, 0f, 0.6f) : 1f;
            var x = HitFeel.Eased(move.From.x, move.To.x, enter, Ease.OutCubic) - (shot == 1 ? Drift * part : 0f);
            var y = HitFeel.Eased(move.From.y, move.To.y, part, zoom) + (shot == 2 ? LeapPx * HitFeel.Arc(leap) : 0f);
            // Cuối cảnh lấy đà thu mình, đầu cảnh tung chiêu rướn dài.
            var squash = shot == 0 ? 0.16f * HitFeel.Eased(0f, 1f, HitFeel.Part(part, 0.7f, 0.3f), Ease.OutQuad) : shot == 2 ? -0.10f * (1f - part) : 0f;
            var scale = HitFeel.Eased(move.ScaleFrom, move.ScaleTo, part, zoom);
            var rect = _portrait.rectTransform;
            rect.anchoredPosition = new Vector2(x, y);
            rect.localRotation = Quaternion.Euler(0f, 0f, HitFeel.Eased(-LeapAngle, 0f, leap, Ease.OutQuad));
            rect.localScale = new Vector3(scale * (1f + squash), scale * (1f - squash), 1f);
        }

        // Lấy đà thì sao hút vào mèo, tung chiêu thì bắn ra.
        private void Stars(int shot, float part)
        {
            _stars.gameObject.SetActive(shot != 1);
            if (shot == 1) return;
            var count = _stars.childCount;
            for (var i = 0; i < count; i++)
            {
                // Mỗi sao lệch nhịp và lệch cỡ để không thành vòng tròn đều.
                var late = i % 3 * 0.12f;
                var own = HitFeel.Part(part, late, 0.7f);
                var reach = shot == 0 ? HitFeel.Eased(StarFar, StarNear, own, Ease.InQuad) : HitFeel.Eased(StarNear, StarFar, own, Ease.OutCubic);
                var star = (RectTransform)_stars.GetChild(i);
                star.anchoredPosition = Quaternion.Euler(0f, 0f, i * 360f / count + i % 2 * 11f) * Vector3.right * reach;
                star.localRotation = Quaternion.Euler(0f, 0f, part * 200f + i * 40f);
                star.localScale = Vector3.one * ((0.6f + i % 3 * 0.35f) * HitFeel.Arc(own));
            }
        }

        private static void SetAlpha(Image image, float alpha)
        {
            var color = image.color;
            color.a = alpha;
            image.color = color;
            image.enabled = alpha > 0f;
        }
    }
}
