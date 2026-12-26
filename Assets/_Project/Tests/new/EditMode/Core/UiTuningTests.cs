using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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

            var c = t.Chess;
            Near(0.4f, c.EnemyDelay, "Chess.EnemyDelay");
            Near(0.3f, c.MoveSeconds, "Chess.MoveSeconds");
            Near(0.45f, c.StrikeSeconds, "Chess.StrikeSeconds");
            Near(0.5f, c.DeathSeconds, "Chess.DeathSeconds");
            Near(1f, c.NoticeSeconds, "Chess.NoticeSeconds");
            Near(0.5f, c.HoldSeconds, "Chess.HoldSeconds");
            Near(70f, c.FloatRise, "Chess.FloatRise");
            Near(0.8f, c.FloatSeconds, "Chess.FloatSeconds");
            Near(2f, c.FastSpeed, "Chess.FastSpeed");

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
            { "CoverFade.cs", "đổi độ mờ của cả trăm món đồ theo vị trí mèo mỗi khung, không được cấp phát (spec Quán 5.4)" },
            { "UiFxBurst.cs", "mô phỏng hạt, số nằm trong prefab Fx*_PH" },
            { "DuelTimeline.cs", "dòng thời gian thuần C# của cảnh phóng to: đưa giây vào, trả tư thế ra, số ở UiTuning.ChessFeel" },
            { "AudioPlayer.cs", "tăng/giảm âm khi đổi nhạc là âm thanh, không phải UI" },
        };

        // Dòng dùng mẫu bị cấm nhưng không phải hoạt hình, kèm lý do.
        private static readonly Dictionary<string, string> KeptLines = new();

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

        // Bảng màu còn lại (chép từ code trước Task 8, D-022 bước 3+4): tên ô → RGBA. Ô UiPalette phải mặc định = số này.
        // Đã bỏ các ô chỉ dùng để tô màu lên hình ảnh (user chốt 2026-12-20: hình tự có màu gốc).
        private static readonly Dictionary<string, float[]> OldColors = new()
        {
            { "Battle.CurrencyCoin", new[] { 0.95f, 0.8f, 0.25f, 1f } },
            { "Battle.CurrencyOther", new[] { 0.35f, 0.65f, 0.95f, 1f } },
            { "Battle.DamageOnAlly", new[] { 1f, 0.55f, 0.45f, 1f } },
            { "Battle.DamageOnEnemy", new[] { 1f, 1f, 1f, 1f } },
            { "Battle.Heal", new[] { 0.55f, 0.95f, 0.55f, 1f } },
            { "Chess.KingText", new[] { 0.6f, 0.38f, 0f, 1f } },
            { "Chess.QueenText", new[] { 0.63f, 0.14f, 0.56f, 1f } },
            { "Chess.RookText", new[] { 0.12f, 0.37f, 0.75f, 1f } },
            { "Chess.BishopText", new[] { 0.09f, 0.48f, 0.26f, 1f } },
            { "Chess.KnightText", new[] { 0.76f, 0.25f, 0.05f, 1f } },
            { "Chess.PawnText", new[] { 0.35f, 0.39f, 0.44f, 1f } },
            { "Chess.PlayerCat", new[] { 1f, 1f, 1f, 1f } },
            { "Chess.EnemyCat", new[] { 1f, 0.68f, 0.76f, 1f } },
            { "Chess.PlayerBase", new[] { 0.184f, 0.435f, 0.816f, 0.667f } },
            { "Chess.EnemyBase", new[] { 0.776f, 0.227f, 0.227f, 0.667f } },
            { "Chess.SelectedBase", new[] { 1f, 0.882f, 0.29f, 1f } },
            { "Chess.PlayerHp", new[] { 0.263f, 0.769f, 0.388f, 1f } },
            { "Chess.EnemyHp", new[] { 0.941f, 0.518f, 0.235f, 1f } },
            { "Chess.PlayerFrame", new[] { 0.788f, 0.541f, 0.227f, 1f } },
            { "Chess.EnemyFrame", new[] { 0.776f, 0.227f, 0.227f, 1f } },
            { "Chess.PlayerBanner", new[] { 0.184f, 0.435f, 0.816f, 1f } },
            { "Chess.EnemyBanner", new[] { 0.549f, 0.184f, 0.184f, 1f } },
            { "Chess.UltimateFrame", new[] { 0.851f, 0.635f, 0.102f, 1f } },
            { "Chess.SweepReady", new[] { 0.851f, 0.451f, 0.102f, 1f } },
            { "Chess.SweepReadyText", new[] { 1f, 1f, 1f, 1f } },
            { "Chess.SweepLocked", new[] { 0.725f, 0.725f, 0.725f, 1f } },
            { "Chess.SweepLockedText", new[] { 0.29f, 0.29f, 0.29f, 1f } },
            { "Chess.OptionOn", new[] { 0.851f, 0.451f, 0.102f, 1f } },
            { "Chess.OptionOnText", new[] { 1f, 1f, 1f, 1f } },
            { "Chess.OptionOff", new[] { 1f, 1f, 1f, 1f } },
            { "Chess.OptionOffText", new[] { 0.62f, 0.365f, 0.067f, 1f } },
            { "Chess.AutoOn", new[] { 0.851f, 0.451f, 0.102f, 1f } },
            { "Chess.AutoOff", new[] { 0.357f, 0.4f, 0.471f, 1f } },
            { "Chess.TurnsNormal", new[] { 1f, 1f, 1f, 1f } },
            { "Chess.TurnsLate", new[] { 1f, 0.478f, 0.416f, 1f } },
            { "Chess.SkillReady", new[] { 0.957f, 0.937f, 0.894f, 1f } },
            { "Chess.SkillUltimate", new[] { 1f, 0.965f, 0.847f, 1f } },
            { "Chess.SkillWait", new[] { 0.788f, 0.788f, 0.788f, 1f } },
            { "Chess.CardSelected", new[] { 1f, 0.882f, 0.29f, 1f } },
            { "Chess.CardOwned", new[] { 0.957f, 0.937f, 0.894f, 1f } },
            { "Chess.CardMissing", new[] { 0.42f, 0.44f, 0.48f, 1f } },
            { "Chess.CatMissing", new[] { 0.12f, 0.12f, 0.14f, 0.8f } },
            { "Chess.FilterOn", new[] { 0.788f, 0.541f, 0.227f, 1f } },
            { "Chess.FilterOff", new[] { 0.176f, 0.227f, 0.302f, 1f } },
            { "Chess.Damage", new[] { 1f, 0.45f, 0.4f, 1f } },
            { "Chess.LightNumber", new[] { 1f, 0.882f, 0.29f, 1f } },
            { "Chess.HeavyNumber", new[] { 1f, 0.541f, 0.235f, 1f } },
            { "Chess.HpTrail", new[] { 1f, 0.953f, 0.69f, 1f } },
            { "Chess.HurtTint", new[] { 1f, 0.416f, 0.353f, 1f } },
            { "Chess.UltiDim", new[] { 0.173f, 0.086f, 0.361f, 0.74f } },
            { "Cafe.Bubble", new[] { 1f, 1f, 1f, 0.94f } },
            { "Cafe.BubbleFull", new[] { 1f, 0.84f, 0.24f, 1f } },
            { "Cafe.NeedMet", new[] { 0.16f, 0.52f, 0.2f, 1f } },
            { "Cafe.NeedMissing", new[] { 0.79f, 0.16f, 0.16f, 1f } },
            { "Cafe.Selected", new[] { 0.85f, 0.45f, 0.1f, 1f } },
            { "Cafe.Unselected", new[] { 0.85f, 0.8f, 0.72f, 1f } },
            { "Cafe.Gain", new[] { 1f, 0.88f, 0.29f, 1f } },
            { "Cafe.PlaceValid", new[] { 0.22f, 0.82f, 0.42f, 0.6f } },
            { "Cafe.PlaceInvalid", new[] { 0.88f, 0.22f, 0.22f, 0.65f } },
            { "Cafe.HotRow", new[] { 1f, 0.945f, 0.81f, 1f } },
            { "Cafe.PlainRow", new[] { 1f, 1f, 1f, 1f } },
            { "Cafe.QuestFrame", new[] { 0.996f, 0.969f, 0.914f, 1f } },
            { "Cafe.QuestPortrait", new[] { 0.984f, 0.89f, 0.918f, 1f } },
            { "Cafe.HiddenQuest", new[] { 0.94f, 0.63f, 0.125f, 1f } },
            { "Cafe.StoryButton", new[] { 0.2f, 0.16f, 0.14f, 0.8f } },
            { "Dev.Accent", new[] { 0.3921569f, 0.5843138f, 0.9294118f, 1f } }, // từ Common.Accent, user chỉnh trong f04d3f9 (2026-12-18)
            { "Dev.Box", new[] { 0.12f, 0.12f, 0.16f, 1f } },
            { "Dev.Confirm", new[] { 0.35f, 0.1f, 0.1f, 1f } },
            { "Dev.Dim", new[] { 0f, 0f, 0f, 0.7f } },
            { "Dev.Prompt", new[] { 1f, 0.9f, 0.3f, 1f } },
            { "Dev.Text", new[] { 1f, 1f, 1f, 1f } },
            { "Dev.Yes", new[] { 0.85f, 0.2f, 0.2f, 1f } },
            { "Gacha.RarityR", new[] { 0.62f, 0.62f, 0.66f, 1f } },
            { "Gacha.RaritySR", new[] { 0.35f, 0.62f, 1f, 1f } },
            { "Gacha.RaritySSR", new[] { 1f, 0.82f, 0.25f, 1f } },
            { "Hub.LockedTint", new[] { 0.42f, 0.42f, 0.42f, 1f } },
            { "Hub.MissionButtonText", new[] { 1f, 1f, 1f, 1f } },
            { "Inventory.TabOn", new[] { 0.79f, 0.54f, 0.23f, 1f } },
            { "Inventory.TabOff", new[] { 1f, 1f, 1f, 1f } },
            { "Inventory.TabLabelOn", new[] { 1f, 1f, 1f, 1f } },
            { "Inventory.CapNormal", new[] { 0.2f, 0.2f, 0.2f, 1f } },
            { "Inventory.CapFull", new[] { 0.85f, 0.2f, 0.2f, 1f } },
            { "Inventory.UnknownIcon", new[] { 0.55f, 0.55f, 0.55f, 1f } },
            { "Inventory.KnownIcon", new[] { 1f, 1f, 1f, 1f } },
            { "Inventory.IngredientTag", new[] { 0.40f, 0.65f, 0.35f, 1f } },
            { "Inventory.RarityCommon", new[] { 0.49f, 0.55f, 0.6f, 1f } },
            { "Inventory.RarityRare", new[] { 0.25f, 0.55f, 1f, 1f } },
            { "Inventory.RarityLegendary", new[] { 0.94f, 0.63f, 0.13f, 1f } },
            { "Inventory.KeyTag", new[] { 0.35f, 0.55f, 0.75f, 1f } },
            { "Hub.MissionGotoText", new[] { 0.2f, 0.22f, 0.3f, 1f } },
            { "MiniGames.WordleDarkText", new[] { 0.13f, 0.13f, 0.2f, 1f } },
            { "MiniGames.WordleTileLetter", new[] { 1f, 1f, 1f, 1f } },
            { "Restaurant.HudBonus", new[] { 0.92f, 0.5f, 0.05f, 1f } },
            { "Restaurant.QualityDim", new[] { 1f, 1f, 1f, 0.35f } },
        };

        [Test]
        public void UiPalette_AssetExists_MatchesOldColors()
        {
            var palette = Resources.Load<UiPalette>(UiPalette.ResourcePath);
            Assert.IsNotNull(palette, "thiếu asset Resources/UiPalette");

            var actual = new Dictionary<string, Color>();
            foreach (var section in typeof(UiPalette).GetProperties().Where(p => p.PropertyType.Namespace == typeof(UiPalette).Namespace && p.PropertyType != typeof(UiPalette)))
            {
                var value = section.GetValue(palette);
                foreach (var field in section.PropertyType.GetFields().Where(f => f.FieldType == typeof(Color)))
                    actual[$"{section.Name}.{field.Name}"] = (Color)field.GetValue(value);
            }

            CollectionAssert.AreEquivalent(OldColors.Keys, actual.Keys, "ô UiPalette lệch bảng màu cũ trong test");
            foreach (var pair in OldColors)
            {
                var c = actual[pair.Key];
                var o = pair.Value;
                Near(o[0], c.r, pair.Key + ".r");
                Near(o[1], c.g, pair.Key + ".g");
                Near(o[2], c.b, pair.Key + ".b");
                Near(o[3], c.a, pair.Key + ".a");
            }
        }

        // Dòng dùng Color.white/black/... làm giá trị trung tính (không tô gì lên hình), mỗi dòng một lý do.
        private static readonly Dictionary<string, string> NeutralColorLines = new()
        {
            { "cAxis * (size.x + pad * 2f), rAxis * (size.y + pad * 2f), Color.white, OutlineOrder);", "PlaceController: viền ô đặt trung tính, hình tự có màu" },
            { "_icons[i].color = Color.white;", "RewardPanel: hình Item giữ màu gốc" },
            { "var tint = open ? Color.white : ", "GateButton: nút đã mở nhân trắng, hình giữ màu gốc" },
            { "cAxis * size.x, rAxis * size.y, Color.white, FillOrder);", "PlaceController: ô đặt trung tính, hình tự có màu" },
            { "UiPalette.Current.Cafe.HiddenQuest : Color.white;", "CustomerView: bong bóng thường giữ màu gốc của hình" },
            { "piece.color = Color.white;", "DecorLayer: trả món đồ về màu gốc của hình" },
        };

        private static readonly Regex ColorLiteral = new(
            @"new\s+Color\s*\(|Color32\s*\(|\bColor\s+\w+\s*=\s*new\s*\(|\bColor\.(white|black|red|green|blue|yellow|gray|grey|clear|cyan|magenta)\b");

        // Spec 4.3: màu hiển thị nằm ở UiPalette. Ngoại lệ: UiPalette.cs, ô [SerializeField] (chỉnh trong Inspector), dòng trung tính ở trên.
        [Test]
        public void UiScripts_HaveNoColorLiterals()
        {
            var root = Path.Combine(Application.dataPath, "_Project", "UI", "Scripts");
            var found = new List<string>();
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(file);
                if (name == "UiPalette.cs") continue;
                var lines = File.ReadAllLines(file);
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = HardcodedTextTests.CutComment(lines[i]);
                    if (!ColorLiteral.IsMatch(line) || line.Contains("[SerializeField]")) continue;
                    if (NeutralColorLines.Keys.Any(line.Contains)) continue;
                    found.Add($"{name}:{i + 1}: {line.Trim()}");
                }
            }

            Assert.IsEmpty(found, "Màu viết cứng còn sót (chuyển vào UiPalette):\n" + string.Join("\n", found));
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
