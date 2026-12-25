using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Tween UI dùng chung (spec 5.4). Chỉ API lõi DOTween.To: hàm module (DOFade, DOColor…) nằm ở
    // Assembly-CSharp-firstpass nên asmdef không gọi được. Target = chính đối tượng để DOTween.Kill(x) dừng được.
    // manual = tween trận, chạy theo DOTween.ManualUpdate của BattleView (tạm dừng thì đứng, x2 thì nhanh gấp đôi).
    // seconds ≤ 0: đặt giá trị cuối ngay và trả null (test, ảnh chụp).
    public static class UiTween
    {
        public static Tween Fade(CanvasGroup g, float to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                g.alpha = to;
                return null;
            }
            return Setup(DOTween.To(() => g.alpha, a => g.alpha = a, to, seconds), g, g.gameObject, ease, manual);
        }

        public static Tween Alpha(Graphic g, float to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                var c = g.color;
                c.a = to;
                g.color = c;
                return null;
            }
            return Setup(DOTween.ToAlpha(() => g.color, c => g.color = c, to, seconds), g, g.gameObject, ease, manual);
        }

        public static Tween Color(Graphic g, UnityEngine.Color to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                g.color = to;
                return null;
            }
            return Setup(DOTween.To(() => g.color, c => g.color = c, to, seconds), g, g.gameObject, ease, manual);
        }

        public static Tween Fill(Image i, float to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                i.fillAmount = to;
                return null;
            }
            return Setup(DOTween.To(() => i.fillAmount, f => i.fillAmount = f, to, seconds), i, i.gameObject, ease, manual);
        }

        public static Tween AnchorPos(RectTransform r, Vector2 to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                r.anchoredPosition = to;
                return null;
            }
            return Setup(DOTween.To(() => r.anchoredPosition, p => r.anchoredPosition = p, to, seconds), r, r.gameObject, ease, manual);
        }

        // Phóng đều hai chiều.
        public static Tween Scale(RectTransform r, float to, float seconds, Ease ease, bool manual = false)
        {
            if (seconds <= 0f)
            {
                r.localScale = Vector3.one * to;
                return null;
            }
            return Setup(DOTween.To(() => r.localScale.x, s => r.localScale = Vector3.one * s, to, seconds), r, r.gameObject, ease, manual);
        }

        // Tư thế ghép nhiều thứ (dời, nhún, màu) theo một số k từ 0 tới 1. Đặt tư thế đầu ngay, không đợi khung kế.
        public static Tween Value(Component target, float seconds, Ease ease, Action<float> pose, bool manual = false)
        {
            if (seconds <= 0f)
            {
                pose(1f);
                return null;
            }
            pose(0f);
            var k = 0f;
            return Setup(DOTween.To(() => k, x => pose(k = x), 1f, seconds), target, target.gameObject, ease, manual);
        }

        private static Tween Setup(Tween t, object target, GameObject link, Ease ease, bool manual) =>
            t.SetEase(ease).SetTarget(target).SetLink(link).SetUpdate(manual ? UpdateType.Manual : UpdateType.Normal, true);
    }
}
