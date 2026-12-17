using System;
using System.Collections.Generic;
using System.Globalization;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Mọi chọn chữ và số của màn quán nằm ở đây để test được; view chỉ gán kết quả vào Text.
    public static class RestaurantViewText
    {
        // Dấu thập phân theo ngôn ngữ (UiText.Decimal), không theo culture máy.
        public static string IncomeLine(IncomeEstimate estimate) =>
            UiText.Format("restaurant.income_rate", UiText.Decimal(estimate.CoinsPerSecond, "0.0"));


        public static string QualityLine(double total) => UiText.Format("restaurant.quality_line", Points(total));

        public static string InvalidConfigLine() => UiText.Get("restaurant.invalid_config");

        // Chi phí của cấp kế tiếp; null khi đã tối đa.
        public static CurrencyAmount[] NextCost(UpgradeDefinition def, int level) =>
            level >= def.MaxLevel ? null : def.Levels[Math.Max(0, level)].Cost;

        public static string UpgradeLevel(UpgradeDefinition def, int level) => UiText.Format("restaurant.level", level, def.MaxLevel);

        // Giá là của cấp kế tiếp, không phải cấp đang có.
        public static string UpgradeCost(UpgradeDefinition def, int level)
        {
            var cost = NextCost(def, level);
            if (cost == null) return UiText.Get("restaurant.upgrade_max");

            var lines = new List<string>();
            foreach (var line in cost)
                if (line.Amount > 0) lines.Add($"{line.Amount} {CombatViewText.CurrencyName(line.Type)}");
            return string.Join(" + ", lines);
        }

        // Dùng chung cho mọi thao tác đã đổi dữ liệu trong bộ nhớ mà persist thất bại (mua nâng cấp, thu AFK).
        public static string SaveWarning(bool saved) => saved ? "" : UiText.Get("restaurant.save_warning");

        public static string UpgradeStatus(UpgradeBuyStatus status, bool saved) => status switch
        {
            UpgradeBuyStatus.Success => SaveWarning(saved),
            UpgradeBuyStatus.UnknownUpgrade => UiText.Get("restaurant.upgrade_unknown"),
            UpgradeBuyStatus.InvalidUpgrade => UiText.Get("restaurant.upgrade_invalid"),
            UpgradeBuyStatus.MaxLevel => UiText.Get("restaurant.upgrade_max_level"),
            UpgradeBuyStatus.NotEnoughCurrency => UiText.Get("restaurant.upgrade_not_enough"),
            UpgradeBuyStatus.LevelTooLow => UiText.Get("restaurant.upgrade_level_too_low"),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

        // Phần đầy 0..1 của ngôi sao thứ index (0..4) khi có `stars` sao.
        public static float StarFill(double stars, int index) => (float)Math.Clamp(stars - index, 0.0, 1.0);

        // Phút lẻ cắt bỏ, không làm tròn lên.
        public static string AbsenceText(double seconds)
        {
            var minutes = (long)(Math.Max(0.0, seconds) / 60.0);
            return minutes >= 60 ? UiText.Format("restaurant.absence_hours", minutes / 60, minutes % 60) : UiText.Format("restaurant.absence_minutes", minutes);
        }

        public static string FullCapLine(bool capped, double maxHours) => capped ? UiText.Format("restaurant.full_cap", (long)maxHours) : "";

        // Báo cáo AFK (spec redesign 7): vắng bao lâu và đã nhận gì (Coin đã tự cộng ví).
        public static string AfkSummary(AfkReport report) =>
            UiText.Format("restaurant.afk_absent", AbsenceText(report.AbsenceSeconds)) + "\n"
            + UiText.Format("restaurant.afk_report", Whole(report.Coins), Whole(report.Potions));

        public static string AttendanceLine(double points) => UiText.Format("restaurant.attendance", Points(points), Points(100));

        public static string DecorLine(double points) => UiText.Format("restaurant.decor", Points(points), Points(100));

        public static string FastServiceLine(double points) => UiText.Format("restaurant.fast_service", Points(points), Points(100));

        // Điểm các mục còn lại của popup Chất lượng cũ (Phiên 3 thay bằng màn 9 hàng).
        public static string OtherCategoriesLine(RestaurantQuality quality) => UiText.Format("restaurant.quality_others",
            Points(quality.Score(QualityCategory.Hygiene)), Points(quality.Score(QualityCategory.Safety)),
            Points(quality.Score(QualityCategory.Waiting)), Points(quality.Score(QualityCategory.Drinks)),
            Points(quality.Score(QualityCategory.Entertainment)));

        // Tác dụng của điểm chung lên chơi thật (spec 4.3).
        public static string CategoryName(QualityCategory category) => UiText.Get($"quality.cat_{(int)category}");

        public static string EffectBody(QualityEffect effect, double potionPercent) => UiText.Format("quality.effect_body",
            UiText.Decimal(1.0 / effect.ArrivalInterval, "0.##"), UiText.Decimal(effect.Patience, "0.##"),
            UiText.Decimal(effect.CoinBonus * 100.0, "0.#"), UiText.Decimal(potionPercent, "0.##"));

        public static string EffectLine(QualityEffect effect) => UiText.Format("restaurant.quality_effect",
            UiText.Decimal(1.0 / effect.ArrivalInterval, "0.00"), UiText.Decimal(effect.Patience, "0.00"), Points(effect.CoinBonus * 100.0));

        public static string TipLine(double dailyGoalSeconds) =>
            UiText.Format("restaurant.tip", (long)(dailyGoalSeconds / 60.0));

        // Nhãn dưới ô ngày; daysAgo = 1 là hôm qua.
        public static string DayCellLabel(int daysAgo) => daysAgo == 1 ? UiText.Get("restaurant.day_yesterday") : UiText.Format("restaurant.day_ago", daysAgo);

        // Phần đầy 0..1 của ô ngày; `credit` từ RestaurantQuality.DayCredits.
        public static float DayCellFill(float credit) => Math.Clamp(credit, 0f, 1f);

        public static string TodayLine(double seconds, double goalSeconds) =>
            UiText.Format("restaurant.today", (long)(Math.Max(0.0, seconds) / 60.0), (long)(goalSeconds / 60.0));

        private static string Points(double value) => Math.Round(value).ToString(CultureInfo.InvariantCulture);

        private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
