using System;
using System.Globalization;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Tách nguyên văn từ RestaurantViewText khi bỏ AFK (Kattery v2); không biên dịch (D-025).
    public static class AfkViewText
    {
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

        public static string TipLine(double dailyGoalSeconds) =>
            UiText.Format("restaurant.tip", (long)(dailyGoalSeconds / 60.0));

        private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
