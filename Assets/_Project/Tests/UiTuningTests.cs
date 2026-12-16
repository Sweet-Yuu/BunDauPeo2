using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunDauPeo.UI;
using DG.Tweening;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // D-022 bước 3+4: asset UiTuning mang đúng số user duyệt (spec 4.1/4.4), và mỗi easing DOTween trùng công thức viết tay cũ.
    public class UiTuningTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void UiTuning_AssetExists_MatchesApprovedValues()
        {
            var t = Resources.Load<UiTuning>(UiTuning.ResourcePath);
            Assert.IsNotNull(t, "thiếu asset Resources/UiTuning");

            var b = t.Battle;
            Near(60f, b.StrikeDistance, "Battle.StrikeDistance");
            Near(0.6f, b.ActionSeconds, "Battle.ActionSeconds");
            Near(0.3f, b.FastActionSeconds, "Battle.FastActionSeconds");
            Assert.AreEqual(Ease.OutSine, b.StrikeEase, "Battle.StrikeEase");
            Near(90f, b.FloatRise, "Battle.FloatRise");
            Near(1.5f, b.FloatLifeFactor, "Battle.FloatLifeFactor");
            Assert.AreEqual(Ease.InQuad, b.FloatFadeEase, "Battle.FloatFadeEase");
            Near(1f, b.WaveBannerSeconds, "Battle.WaveBannerSeconds");
            Near(2.5f, b.HpFillPerSecond, "Battle.HpFillPerSecond");
            Near(0.25f, b.HitFlashSeconds, "Battle.HitFlashSeconds");
            Near(0.4f, b.DeathFadeSeconds, "Battle.DeathFadeSeconds");

            var s = t.Shake;
            Preset(s.Default, 10f, 0.2f, "Shake.Default");
            Preset(s.Deny, 8f, 0.2f, "Shake.Deny");
            Preset(s.BossSkill, 14f, 0.3f, "Shake.BossSkill");
            Preset(s.Lose, 12f, 0.3f, "Shake.Lose");
            Assert.AreEqual(22, s.Vibrato, "Shake.Vibrato");

            var g = t.Gacha;
            Near(1f, g.FlashSeconds, "Gacha.FlashSeconds");
            Near(0.85f, g.FlashPeak, "Gacha.FlashPeak");
            Assert.AreEqual(Ease.OutSine, g.FlashEase, "Gacha.FlashEase");
            Near(0.35f, g.PopSeconds, "Gacha.PopSeconds");
            Near(0.88f, g.PopFromScale, "Gacha.PopFromScale");
            Assert.AreEqual(Ease.OutQuad, g.PopEase, "Gacha.PopEase");
            Near(0.7f, g.TapDelaySeconds, "Gacha.TapDelaySeconds");
            Near(0.08f, g.IconInterval, "Gacha.IconInterval");

            var r = t.Restaurant;
            Near(1f, r.CoinFloatSeconds, "Restaurant.CoinFloatSeconds");
            Near(90f, r.CoinFloatRise, "Restaurant.CoinFloatRise");
            Near(0.15f, r.FurnitureSlideSeconds, "Restaurant.FurnitureSlideSeconds");
            Assert.AreEqual(Ease.InOutSine, r.FurnitureSlideEase, "Restaurant.FurnitureSlideEase");
            Near(1.5f, r.WalkSeconds, "Restaurant.WalkSeconds");
            Near(2f, r.StepsPerSecond, "Restaurant.StepsPerSecond");
            Near(6f, r.LiftPx, "Restaurant.LiftPx");
            Near(6f, r.SwayDegrees, "Restaurant.SwayDegrees");
            Near(0.07f, r.SquashAmount, "Restaurant.SquashAmount");
            Near(0.03f, r.BreatheAmount, "Restaurant.BreatheAmount");
            Near(0.35f, r.BreathePerSecond, "Restaurant.BreathePerSecond");
            Near(3f, r.BounceLiftPx, "Restaurant.BounceLiftPx");
            Near(1.6f, r.BouncePerSecond, "Restaurant.BouncePerSecond");

            Near(0.35f, t.StageMap.MarkerMinAlpha, "StageMap.MarkerMinAlpha");
            Near(0.6667f, t.StageMap.MarkerHalfPeriod, "StageMap.MarkerHalfPeriod");
            Near(2f, t.StageMap.HintSeconds, "StageMap.HintSeconds");

            Near(0.35f, t.Title.PulseMinAlpha, "Title.PulseMinAlpha");
            Near(0.8f, t.Title.PulseHalfPeriod, "Title.PulseHalfPeriod");
            Assert.AreEqual(Ease.InSine, t.Title.PulseEase, "Title.PulseEase");

            Near(0.5f, t.Wait.ShowAfterSeconds, "Wait.ShowAfterSeconds");
            Near(360f, t.Wait.SpinDegreesPerSecond, "Wait.SpinDegreesPerSecond");

            Near(2f, t.Toast.ComingSoonSeconds, "Toast.ComingSoonSeconds");
            Near(2.5f, t.Toast.MailSeconds, "Toast.MailSeconds");
            Near(2f, t.Toast.CopiedSeconds, "Toast.CopiedSeconds");

            var l = t.Layout;
            Near(120f, l.StageNodeSize, "Layout.StageNodeSize");
            Near(14f, l.StageLinkThickness, "Layout.StageLinkThickness");
            Near(176f, l.PlaceHudTopLimit, "Layout.PlaceHudTopLimit");
            Near(230f, l.PlaceBuildRowLimit, "Layout.PlaceBuildRowLimit");
            Near(130f, l.ProfilePitch, "Layout.ProfilePitch");
            Near(120f, l.ProfileCellSize, "Layout.ProfileCellSize");
            Near(8f, l.ProfilePad, "Layout.ProfilePad");
            Near(120f, l.NavBarHeight, "Layout.NavBarHeight");
            Near(175f, l.ResourceSlotWidth, "Layout.ResourceSlotWidth");
            Near(76f, l.ResourceBarHeight, "Layout.ResourceBarHeight");
            Near(20f, l.ResourceMargin, "Layout.ResourceMargin");
            Near(460f, l.ResourceLobbyLeft, "Layout.ResourceLobbyLeft");
        }

        // E1: nhích cũ = sin(πt); mới = Yoyo 2 lượt, mỗi lượt nửa thời gian.
        [Test]
        public void Ease_StrikeNudge_MatchesSine()
        {
            var ease = UiTuning.Current.Battle.StrikeEase;
            for (var i = 0; i <= 10; i++)
            {
                var t = i / 10f;
                var half = t < 0.5f ? 2f * t : 2f * (1f - t);
                Assert.AreEqual(Mathf.Sin(Mathf.PI * t), DOVirtual.EasedValue(0f, 1f, half, ease), Tolerance, $"t = {t}");
            }
        }

        // E3: số bay mờ cũ = 1 − t².
        [Test]
        public void Ease_FloatFade_MatchesOneMinusTSquared()
        {
            var ease = UiTuning.Current.Battle.FloatFadeEase;
            for (var i = 0; i <= 10; i++)
            {
                var t = i / 10f;
                Assert.AreEqual(1f - t * t, DOVirtual.EasedValue(1f, 0f, t, ease), Tolerance, $"t = {t}");
            }
        }

        // E9: lóe cũ = sin(πt)·0,85 (Yoyo như nhích); thẻ cũ = Lerp(0,88, 1, 1 − (1−p)²).
        [Test]
        public void Ease_GachaFlashAndPop_MatchOld()
        {
            var g = UiTuning.Current.Gacha;
            for (var i = 0; i <= 10; i++)
            {
                var t = i / 10f;
                var half = t < 0.5f ? 2f * t : 2f * (1f - t);
                Assert.AreEqual(Mathf.Sin(Mathf.PI * t) * 0.85f, DOVirtual.EasedValue(0f, g.FlashPeak, half, g.FlashEase), Tolerance, $"lóe t = {t}");
                var oldPop = Mathf.Lerp(0.88f, 1f, 1f - (1f - t) * (1f - t));
                Assert.AreEqual(oldPop, DOVirtual.EasedValue(g.PopFromScale, 1f, t, g.PopEase), Tolerance, $"thẻ p = {t}");
            }
        }

        // E13: dấu màn kế cũ = 0,35 + 0,65·PingPong(1,5s, 1); mới = Yoyo Linear 0,35 → 1, mỗi chiều MarkerHalfPeriod.
        [Test]
        public void Ease_StageMarker_MatchesPingPong()
        {
            var m = UiTuning.Current.StageMap;
            for (var i = 0; i <= 20; i++)
            {
                var s = i / 10f;
                var tween = YoyoValue(m.MarkerMinAlpha, 1f, s, m.MarkerHalfPeriod, Ease.Linear);
                var old = 0.35f + 0.65f * Mathf.PingPong(1.5f * s, 1f);
                // MarkerHalfPeriod 0,6667 làm tròn 2/3: lệch tối đa ~1e-4 sau 3 chiều.
                Assert.AreEqual(old, tween, 2e-4f, $"s = {s}");
            }
        }

        // E15: chữ Tiêu đề cũ = 0,35 + 0,65·|cos(πs/1,6)|; mới = Yoyo PulseEase 1 → 0,35, mỗi chiều 0,8 s.
        [Test]
        public void Ease_TitlePulse_MatchesAbsCos()
        {
            var p = UiTuning.Current.Title;
            for (var i = 0; i <= 32; i++)
            {
                var s = i / 10f;
                var tween = YoyoValue(1f, p.PulseMinAlpha, s, p.PulseHalfPeriod, p.PulseEase);
                var old = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(Mathf.PI * s / 1.6f));
                Assert.AreEqual(old, tween, Tolerance, $"s = {s}");
            }
        }

        // Spec 4.1: hiệu ứng UI viết tay (vòng Update/coroutine tự tính sin, lerp, đếm giờ) phải là DOTween.
        private static readonly string[] HandWrittenAnimation =
        {
            "Mathf.PingPong", "Color.Lerp", "WaitForSecondsRealtime", "WaitForSeconds(", "Mathf.Sin(", "Mathf.Cos(", "Mathf.MoveTowards(", "IEnumerator",
        };

        // File giữ code (spec 4.1 "Giữ code" và "Ngoài phạm vi"), mỗi dòng một lý do.
        private static readonly Dictionary<string, string> KeptFiles = new()
        {
            { "WalkPose.cs", "dáng đi/thở chạy liên tục theo mô phỏng quán; số đã vào UiTuning.Restaurant" },
            { "RestaurantView.cs", "dời người theo mô phỏng quán mỗi khung, không phải hiệu ứng bật một lần" },
            { "UiFxBurst.cs", "mô phỏng hạt, số nằm trong prefab Fx*_PH" },
            { "AudioPlayer.cs", "tăng/giảm âm khi đổi nhạc là âm thanh, không phải UI" },
        };

        // Dòng dùng mẫu bị cấm nhưng không phải hoạt hình, kèm lý do.
        private static readonly Dictionary<string, string> KeptLines = new()
        {
            { "Color.Lerp(baseColor, Color.white, 0.6f)", "BattleView: pha màu tĩnh ô lượt đầu (spec 4.3 đưa hệ số vào UiPalette ở Task 8), không đổi theo thời gian" },
        };

        [Test]
        public void UiScripts_HaveNoHandWrittenAnimation()
        {
            var root = Path.Combine(Application.dataPath, "_Project", "UI", "Scripts");
            var found = new List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(file);
                if (KeptFiles.ContainsKey(name)) continue;
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = HardcodedTextTests.CutComment(lines[i]);
                    if (KeptLines.Keys.Any(line.Contains)) continue;
                    foreach (var pattern in HandWrittenAnimation)
                        if (line.Contains(pattern)) found.Add($"{name}:{i + 1}: {pattern}");
                }
            }

            Assert.IsEmpty(found, "Hiệu ứng viết tay còn sót (chuyển sang DOTween + UiTuning):\n" + string.Join("\n", found));
        }

        // Giá trị của tween Yoyo vô hạn tại thời điểm s: lượt chẵn đi from → to, lượt lẻ chạy ngược easing.
        private static float YoyoValue(float from, float to, float s, float halfPeriod, Ease ease)
        {
            var leg = (int)Math.Floor(s / halfPeriod);
            var x = s / halfPeriod - leg;
            return DOVirtual.EasedValue(from, to, leg % 2 == 0 ? x : 1f - x, ease);
        }

        private static void Near(float expected, float actual, string name) => Assert.AreEqual(expected, actual, Tolerance, name);

        private static void Preset(ShakePreset p, float amplitude, float seconds, string name)
        {
            Near(amplitude, p.Amplitude, name + ".Amplitude");
            Near(seconds, p.Seconds, name + ".Seconds");
        }
    }
}
