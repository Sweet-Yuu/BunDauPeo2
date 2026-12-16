using System;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Hiện/ẩn hộp bằng DOTween (spec 5.6). box = null: chỉ mờ nền (hộp kín màn, spec bước 3+4 mục 5.2). Chỉ API lõi (DOScale, DOTween.To): module .cs của DOTween nằm ở
    // Assembly-CSharp-firstpass nên asmdef không gọi được. Thời gian 0 thì đặt giá trị cuối ngay (test, ảnh chụp).
    public static class PopupTween
    {
        public static void Show(RectTransform box, CanvasGroup dim, PopupTweenSettings s)
        {
            Kill(box, dim);
            dim.gameObject.SetActive(true);
            dim.alpha = 0f;
            dim.blocksRaycasts = true;
            UiTween.Fade(dim, 1f, s.DimFadeIn, s.DimEase);
            if (box == null) return;
            box.gameObject.SetActive(true);
            box.localScale = Vector3.one * s.ShowFromScale;
            Scale(box, 1f, s.ShowDuration, s.ShowEase);
        }

        // Xong mới tắt object; trong lúc mờ dần đã thả chạm cho lớp dưới. Lượt ẩn mang callback trên tween của nền,
        // nên Show sau đó (kill theo nền) huỷ luôn callback, kể cả khi hộp hiện lại là hộp khác.
        public static void Hide(RectTransform box, CanvasGroup dim, PopupTweenSettings s, Action done)
        {
            Kill(box, dim);
            dim.blocksRaycasts = false;
            if (box != null) Scale(box, s.HideToScale, s.HideDuration, s.HideEase);
            var fade = UiTween.Fade(dim, 0f, s.HideDuration, s.HideEase);
            if (fade == null) Finish();
            else fade.OnComplete(Finish);

            void Finish()
            {
                if (box != null) box.gameObject.SetActive(false);
                dim.gameObject.SetActive(false);
                done?.Invoke();
            }
        }

        // Đổi sang hộp khác khi nền đang hiện: hộp mới đứng yên ở cỡ thật (có thể còn cỡ của lượt ẩn trước).
        public static void Snap(RectTransform box)
        {
            DOTween.Kill(box);
            box.localScale = Vector3.one;
        }

        // Nhún nút: xuống PressScale rồi về 1.
        public static void Press(RectTransform button, PopupTweenSettings s)
        {
            DOTween.Kill(button);
            button.localScale = Vector3.one;
            if (s.PressDuration <= 0f) return;
            button.DOScale(s.PressScale, s.PressDuration).SetLoops(2, LoopType.Yoyo)
                .SetUpdate(true).SetLink(button.gameObject);
        }

        private static void Kill(RectTransform box, CanvasGroup dim)
        {
            if (box != null) DOTween.Kill(box);
            DOTween.Kill(dim);
        }

        private static void Scale(RectTransform box, float to, float duration, Ease ease)
        {
            if (duration <= 0f)
            {
                box.localScale = Vector3.one * to;
                return;
            }
            box.DOScale(to, duration).SetEase(ease).SetUpdate(true).SetLink(box.gameObject);
        }
    }
}
