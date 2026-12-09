using System.Globalization;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class RestaurantViewTextTests
    {
        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        [Test]
        public void IncomeLine_English_UsesDotAndPerSecond()
        {
            GameLanguage.Current = Language.En;

            Assert.AreEqual("≈ 1.5 Coin/s", RestaurantViewText.IncomeLine(new IncomeEstimate(1.5)));
        }

        [Test]
        public void IncomeLine_FormatsRateWithCommaDecimal()
        {
            var saved = CultureInfo.CurrentCulture;
            try
            {
                // Culture dùng dấu chấm (en-US) sẽ cho "1.6" nếu cài đặt không cố định dấu phẩy.
                foreach (var name in new[] { "en-US", "de-DE", "vi-VN" })
                {
                    CultureInfo.CurrentCulture = new CultureInfo(name);
                    var line = RestaurantViewText.IncomeLine(new IncomeEstimate(1.56));
                    StringAssert.Contains("1,6", line, name);
                    StringAssert.Contains("Coin/giây", line, name);
                    StringAssert.DoesNotContain("1.6", line, name);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Test]
        public void IncomeLine_NoStaff_ShowsRateNotMissing() =>
            StringAssert.Contains("Coin/giây", RestaurantViewText.IncomeLine(new IncomeEstimate(1.5)));

        [Test]
        public void InvalidConfigLine_NotEmpty() =>
            Assert.IsNotEmpty(RestaurantViewText.InvalidConfigLine());

        private static UpgradeDefinition TablesUpgrade()
        {
            var upgrade = RestaurantTestData.Upgrade("up_tables", UpgradeEffect.Tables,
                RestaurantTestData.Level(4, 300, 5), RestaurantTestData.Level(5, 600, 10));
            TestData.Edit(upgrade, so => so.FindProperty("_displayName").stringValue = "Bàn");
            return upgrade;
        }

        // Thẻ nâng cấp: tên, cấp và giá ở ba Text riêng (spec UI hub B 5.7).
        [Test]
        public void UpgradeLevel_AndCost()
        {
            var upgrade = TablesUpgrade();

            Assert.AreEqual("Cấp 0/2", RestaurantViewText.UpgradeLevel(upgrade, 0));
            Assert.AreEqual("Cấp 2/2", RestaurantViewText.UpgradeLevel(upgrade, 2));
            Assert.AreEqual("300 Coin + 5 Material", RestaurantViewText.UpgradeCost(upgrade, 0));
            GameLanguage.Current = Language.En;
            Assert.AreEqual("Level 1/2", RestaurantViewText.UpgradeLevel(upgrade, 1));
            Assert.AreEqual("Max", RestaurantViewText.UpgradeCost(upgrade, 2));
            Assert.AreEqual(UiText.Get("restaurant.upgrade_max"), RestaurantViewText.UpgradeCost(upgrade, 2));
        }

        [Test]
        public void UpgradeCost_ShowsNextLevelPrice()
        {
            var upgrade = TablesUpgrade();

            // Giá là của cấp kế tiếp: cấp 0 thấy 300 + 5, cấp 1 thấy 600 + 10.
            var fresh = RestaurantViewText.UpgradeCost(upgrade, 0);
            StringAssert.Contains("300 Coin", fresh);
            StringAssert.Contains("5 Material", fresh);

            var next = RestaurantViewText.UpgradeCost(upgrade, 1);
            StringAssert.Contains("600 Coin", next);
            StringAssert.Contains("10 Material", next);
            StringAssert.DoesNotContain("300", next);
        }

        [Test]
        public void UpgradeCost_AtMax_ShowsMax()
        {
            var text = RestaurantViewText.UpgradeCost(TablesUpgrade(), 2);

            Assert.AreEqual("Tối đa", text);
            StringAssert.DoesNotContain("Coin", text);
            StringAssert.DoesNotContain("Material", text);
        }

        [Test]
        public void UpgradeStatus_EveryFailureHasDistinctText_SuccessSavedIsEmpty_SuccessUnsavedWarns()
        {
            Assert.AreEqual("", RestaurantViewText.UpgradeStatus(UpgradeBuyStatus.Success, true));
            Assert.IsNotEmpty(RestaurantViewText.UpgradeStatus(UpgradeBuyStatus.Success, false));

            var texts = new System.Collections.Generic.HashSet<string>
            {
                RestaurantViewText.UpgradeStatus(UpgradeBuyStatus.Success, false),
            };
            foreach (var status in new[] { UpgradeBuyStatus.UnknownUpgrade, UpgradeBuyStatus.InvalidUpgrade, UpgradeBuyStatus.MaxLevel, UpgradeBuyStatus.NotEnoughCurrency })
            {
                var text = RestaurantViewText.UpgradeStatus(status, false);
                Assert.IsNotEmpty(text, status.ToString());
                Assert.IsTrue(texts.Add(text), $"{status} shares its text with another status");
                // Thất bại không lưu gì nên cờ Saved không được đổi chữ.
                Assert.AreEqual(text, RestaurantViewText.UpgradeStatus(status, true), status.ToString());
            }
        }

        [Test]
        public void AbsenceText_HoursAndMinutes()
        {
            Assert.AreEqual("5 giờ 12 phút", RestaurantViewText.AbsenceText(18720));
            // Phút lẻ không làm tròn lên: 3 giờ 7 phút 59 giây vẫn là 7 phút.
            Assert.AreEqual("3 giờ 7 phút", RestaurantViewText.AbsenceText(3 * 3600 + 7 * 60 + 59));
            Assert.AreEqual("12 giờ 0 phút", RestaurantViewText.AbsenceText(12 * 3600));
        }

        [Test]
        public void AbsenceText_UnderAnHour_MinutesOnly()
        {
            Assert.AreEqual("25 phút", RestaurantViewText.AbsenceText(25 * 60 + 40));
            StringAssert.DoesNotContain("giờ", RestaurantViewText.AbsenceText(59 * 60 + 59));
        }

        [Test]
        public void DayCellFill_IsCredit()
        {
            Assert.AreEqual(0.4f, RestaurantViewText.DayCellFill(0.4f), 1e-5f);
            Assert.AreEqual(0f, RestaurantViewText.DayCellFill(0f), 1e-5f);
            // Ngoài 0..1 thì kẹp lại, để Image.Filled không nhận số lạ.
            Assert.AreEqual(1f, RestaurantViewText.DayCellFill(1.7f), 1e-5f);
            Assert.AreEqual(0f, RestaurantViewText.DayCellFill(-0.3f), 1e-5f);
        }

        [Test]
        public void TodayLine_ShowsProgressAndNextDayNote()
        {
            // 170 giây là 2 phút 50 giây: phút đã đủ là 2, làm tròn sẽ ra 3.
            var line = RestaurantViewText.TodayLine(170, 300);
            StringAssert.Contains("Hôm nay", line);
            StringAssert.Contains("2/5 phút", line);
            StringAssert.Contains("tính vào ngày mai", line);
            StringAssert.Contains("0/10 phút", RestaurantViewText.TodayLine(0, 600));
        }

        [Test]
        public void SaveWarning_OnlyWhenNotSaved()
        {
            Assert.AreEqual("", RestaurantViewText.SaveWarning(true));
            Assert.IsNotEmpty(RestaurantViewText.SaveWarning(false));
            // Mua nâng cấp không lưu được dùng cùng một câu.
            Assert.AreEqual(RestaurantViewText.SaveWarning(false), RestaurantViewText.UpgradeStatus(UpgradeBuyStatus.Success, false));
        }

        [Test]
        public void AfkSummary_ShowsAbsenceCoinsAndPotions()
        {
            var report = new AfkReport(18720, 10221, 20, false, true);
            var text = RestaurantViewText.AfkSummary(report);
            StringAssert.Contains("5 giờ 12 phút", text);
            StringAssert.Contains("10221 Coin", text);
            StringAssert.Contains("+20 thuốc EXP", text);
        }

        [Test]
        public void FullCapLine_OnlyWhenCapped()
        {
            Assert.AreEqual("", RestaurantViewText.FullCapLine(false, 12));
            StringAssert.Contains("12 giờ", RestaurantViewText.FullCapLine(true, 12));
        }

        [Test]
        public void TipLine_UsesDailyGoalMinutes()
        {
            StringAssert.Contains("5 phút", RestaurantViewText.TipLine(300));
            StringAssert.Contains("10 phút", RestaurantViewText.TipLine(600));
        }

        [Test]
        public void QualityPopupLines_RoundPointsAndNameDays()
        {
            // 31,6 làm tròn lên 32; cắt bỏ phần lẻ sẽ ra 31.
            Assert.AreEqual("Chuyên cần 32/100", RestaurantViewText.AttendanceLine(31.6));
            Assert.AreEqual("Trang trí 12/100", RestaurantViewText.DecorLine(11.6));
            Assert.AreEqual("Phục vụ nhanh 80/100", RestaurantViewText.FastServiceLine(80));
            Assert.AreEqual("Khách đến ×1,25 · Kiên nhẫn ×1,00 · Coin +10%", RestaurantViewText.EffectLine(new QualityEffect(0.8, 1, 0.1, 1.1)));
            Assert.AreEqual("Hôm qua", RestaurantViewText.DayCellLabel(1));
            Assert.AreEqual("7 ngày", RestaurantViewText.DayCellLabel(7));
        }

        [Test]
        public void StarFill_PartialStar()
        {
            // 3,1 sao: ba ngôi đầy, ngôi thứ tư đầy một phần mười, ngôi cuối trống.
            var expected = new[] { 1f, 1f, 1f, 0.1f, 0f };
            for (var i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], RestaurantViewText.StarFill(3.1, i), 1e-5f, $"star {i}");
        }
    }
}
