using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using System.Text.RegularExpressions;

namespace BunDauPeo.Tests
{
    public class CombatViewTextTests
    {
        private static readonly Regex Accented = new("[À-ỹ]");

        [TearDown]
        public void ResetLanguage() => GameLanguage.Current = Language.Vi;

        [Test]
        public void EnterFailedLine_English_EveryStatus()
        {
            GameLanguage.Current = Language.En;
            foreach (EnterStageStatus status in System.Enum.GetValues(typeof(EnterStageStatus)))
            {
                var line = CombatViewText.EnterFailedLine(status);
                // Offline: hộp Mất kết nối đã báo, không thêm dòng lỗi.
                if (status == EnterStageStatus.Offline)
                {
                    Assert.IsEmpty(line);
                    continue;
                }

                Assert.IsNotEmpty(line, $"status = {status}");
                Assert.IsFalse(line.StartsWith("#"), $"status = {status}: missing key '{line}'");
                Assert.IsFalse(Accented.IsMatch(line), $"status = {status}: '{line}' still Vietnamese");
            }
        }

        [Test]
        public void StaminaCard_English()
        {
            GameLanguage.Current = Language.En;
            var text = CombatViewText.StaminaCard(5, 100, 61);
            StringAssert.Contains("5/100", text);
            StringAssert.Contains("1:01", text);
            Assert.IsFalse(Accented.IsMatch(text), text);
        }

        [Test]
        public void CurrencyName_EveryType_HasText_UnknownThrows()
        {
            GameLanguage.Current = Language.En;
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (CurrencyType type in System.Enum.GetValues(typeof(CurrencyType)))
            {
                var name = CombatViewText.CurrencyName(type);
                Assert.IsFalse(name.StartsWith("#"), $"type = {type}: missing key '{name}'");
                Assert.IsTrue(names.Add(name), $"type = {type}: '{name}' shared with another currency");
            }

            Assert.Throws<System.ArgumentOutOfRangeException>(() => CombatViewText.CurrencyName((CurrencyType)99));
        }

        [Test]
        public void SpeedLabel_PerFlag()
        {
            Assert.AreEqual("x1", CombatViewText.SpeedLabel(false));
            Assert.AreEqual("x2", CombatViewText.SpeedLabel(true));
        }

        [Test]
        public void StaminaCard_ShowsNextTick_RoundsUp()
        {
            Assert.AreEqual("Thể lực 42/100 · +1 sau 4:05", CombatViewText.StaminaCard(42, 100, 244.3));
            Assert.AreEqual("Thể lực 99/100 · +1 sau 0:01", CombatViewText.StaminaCard(99, 100, 0.2));
            Assert.AreEqual("Thể lực 42/100 · +1 sau 4:05", CombatViewText.StaminaCard(42, 100, 245.0), "an exact second is not rounded up again");
            Assert.AreEqual("Thể lực 100/100", CombatViewText.StaminaCard(100, 100, 0), "full bar has no countdown");
        }

        [Test]
        public void StaminaChange_ShowsBeforeAfter()
        {
            Assert.AreEqual("Thể lực 42 → 32", CombatViewText.StaminaChange(42, 10));
            Assert.AreEqual("Thể lực 100 → 75", CombatViewText.StaminaChange(100, 25));
            Assert.AreEqual("Thể lực 10 → 0", CombatViewText.StaminaChange(10, 10));
            Assert.AreEqual("Thể lực 7, cần 10", CombatViewText.StaminaChange(7, 10), "never a negative result");
        }

        [Test]
        public void EnterWarning_SaysSpentUpFrontAndNoRefund()
        {
            var text = CombatViewText.EnterWarning(10);
            StringAssert.Contains("10", text);
            StringAssert.Contains("không hoàn", text);
            StringAssert.Contains("25", CombatViewText.EnterWarning(25), "the cost comes from the argument");
        }

        [Test]
        public void EnterFailedLine_EveryNonEnteredStatus_HasDistinctText()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (EnterStageStatus status in System.Enum.GetValues(typeof(EnterStageStatus)))
            {
                if (status == EnterStageStatus.Entered) continue;
                var line = CombatViewText.EnterFailedLine(status);
                if (status == EnterStageStatus.Offline)
                {
                    Assert.IsEmpty(line, "the network box already told the player");
                    continue;
                }

                Assert.IsNotEmpty(line, $"status = {status}");
                if (status != EnterStageStatus.Unknown && status != EnterStageStatus.Invalid && status != EnterStageStatus.WrongKind)
                    Assert.IsTrue(seen.Add(line), $"status = {status}: text '{line}' is shared");
            }

            StringAssert.Contains("thể lực", CombatViewText.EnterFailedLine(EnterStageStatus.NotEnoughStamina));
            Assert.AreEqual(CombatViewText.LockedHint(), CombatViewText.EnterFailedLine(EnterStageStatus.Locked));
            Assert.AreEqual(CombatViewText.InvalidConfigLine(), CombatViewText.EnterFailedLine(EnterStageStatus.InvalidConfig));
        }

        [Test]
        public void SecondsUntilAffordable_CountsWholeIntervals()
        {
            Assert.AreEqual(720d, CombatViewText.SecondsUntilAffordable(7, 10, 120, 300), 0.001, "120 s for the next point, then 2 more intervals");
            Assert.AreEqual(120d, CombatViewText.SecondsUntilAffordable(9, 10, 120, 300), 0.001);
            Assert.AreEqual(0d, CombatViewText.SecondsUntilAffordable(10, 10, 120, 300));
            Assert.AreEqual(0d, CombatViewText.SecondsUntilAffordable(80, 10, 0, 300));
        }

        [Test]
        public void WaitLine_MinutesAndHours()
        {
            Assert.AreEqual("Đủ thể lực sau 12:00", CombatViewText.WaitLine(720));
            Assert.AreEqual("Đủ thể lực sau 1:15:00", CombatViewText.WaitLine(4500));
            Assert.AreEqual("Đủ thể lực sau 0:01", CombatViewText.WaitLine(0.4));
        }

        [Test]
        public void RewardHeader_FirstClearOrRepeat()
        {
            Assert.AreEqual("Thưởng lần đầu", CombatViewText.RewardHeader(true));
            Assert.AreEqual("Thưởng", CombatViewText.RewardHeader(false));
        }

        [Test]
        public void NodeLabel_BattleAndStory()
        {
            var battle = CombatTestData.Stage("b");
            TestData.Label(battle, "1-1");
            Assert.AreEqual("1-1", CombatViewText.NodeLabel(battle));
            var story = CombatTestData.Story("s");
            TestData.Label(story, "Cốt truyện 1");
            Assert.AreEqual("Truyện", CombatViewText.NodeLabel(story));
        }

        [Test]
        public void StoryEmpty_AndLockedHint_Text()
        {
            Assert.AreEqual("Chưa có nội dung cốt truyện", CombatViewText.StoryEmpty());
            Assert.AreEqual("Clear màn trước để mở", CombatViewText.LockedHint());
            Assert.AreEqual("Cấu hình trận lỗi", CombatViewText.InvalidConfigLine());
        }

        [Test]
        public void CurrencyColor_DistinctPerCurrency()
        {
            var coin = CombatViewText.CurrencyColor(CurrencyType.Coin);
            var gem = CombatViewText.CurrencyColor(CurrencyType.Gem);
            Assert.AreNotEqual(coin, gem);
        }

        [Test]
        public void CurrencyName_ReadsTable()
        {
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                GameLanguage.Current = language;
                Assert.AreEqual(UiText.Get("currency.coin"), CombatViewText.CurrencyName(CurrencyType.Coin), $"{language} coin");
                Assert.AreEqual(UiText.Get("currency.gem"), CombatViewText.CurrencyName(CurrencyType.Gem), $"{language} gem");
                foreach (var key in new[] { "currency.coin", "currency.gem" })
                    Assert.AreNotEqual(key, UiText.Get(key), $"{language}: key {key} không ra chữ");
                Assert.AreEqual("30 " + CombatViewText.CurrencyName(CurrencyType.Coin), CombatViewText.CurrencyCell(new CurrencyAmount(CurrencyType.Coin, 30)), language.ToString());
            }
        }

        [Test]
        public void NoRewardLine_TrialOnlyForNotPaid()
        {
            Assert.AreEqual(CombatViewText.TrialLine(), CombatViewText.NoRewardLine(StageCompleteStatus.NotPaid));
            foreach (StageCompleteStatus status in System.Enum.GetValues(typeof(StageCompleteStatus)))
            {
                if (status == StageCompleteStatus.Success || status == StageCompleteStatus.NotPaid) continue;
                var line = CombatViewText.NoRewardLine(status);
                if (status == StageCompleteStatus.Offline)
                {
                    Assert.IsEmpty(line, "the network box already told the player");
                    continue;
                }

                Assert.IsNotEmpty(line, $"status = {status}");
                Assert.AreNotEqual(CombatViewText.TrialLine(), line, $"status = {status}: a paid battle is not a trial");
            }
        }

        [Test]
        public void EnterFailedLine_ForCanEnterStatus_MatchesEnterStageStatus()
        {
            foreach (StageEnterStatus status in System.Enum.GetValues(typeof(StageEnterStatus)))
            {
                if (status == StageEnterStatus.Ready) continue;
                var expected = (EnterStageStatus)System.Enum.Parse(typeof(EnterStageStatus), status.ToString());
                Assert.AreEqual(CombatViewText.EnterFailedLine(expected), CombatViewText.EnterFailedLine(status), $"status = {status}");
            }
        }

        [Test]
        public void StaminaUsed_Text()
        {
            Assert.AreEqual("Thể lực đã dùng: 10", CombatViewText.StaminaUsed(10));
            Assert.AreEqual("Thể lực đã dùng: 25", CombatViewText.StaminaUsed(25));
        }

        [Test]
        public void TrialAndFailLines_Text()
        {
            Assert.AreEqual("Trận thử, không có thưởng", CombatViewText.TrialLine());
            Assert.AreEqual("Đã trừ 10 thể lực khi vào, không hoàn", CombatViewText.FailStamina(10));
            StringAssert.Contains("10", CombatViewText.FailStamina(10));
            StringAssert.Contains("không hoàn", CombatViewText.FailStamina(10));
            StringAssert.Contains("25", CombatViewText.FailStamina(25));
        }
    }
}
