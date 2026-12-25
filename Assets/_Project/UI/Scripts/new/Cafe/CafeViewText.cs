using System;
using System.Collections.Generic;
using System.Globalization;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    // Một điều kiện nâng công trình: dòng đỏ và nút xám khi Ok = false (khung D).
    public readonly struct UpgradeNeed
    {
        public readonly string Label, Value;
        public readonly bool Ok;

        public UpgradeNeed(string label, string value, bool ok)
        {
            Label = label;
            Value = value;
            Ok = ok;
        }
    }

    // Chữ và phép tính của màn quán mới. Server vẫn kiểm lại mọi điều kiện.
    public static class CafeViewText
    {
        // Ngắn, cho bong bóng: 12:40, từ 1 giờ thì "1g 52p".
        public static string Clock(double seconds)
        {
            var s = Seconds(seconds);
            return s < 3600 ? $"{s / 60}:{s % 60:00}" : UiText.Format("cafe.clock_h", s / 3600, s % 3600 / 60);
        }

        public static string Duration(double seconds)
        {
            var s = Seconds(seconds);
            if (s < 60) return UiText.Format("cafe.time_s", s);
            // Dưới 1 giờ mà lẻ giây thì làm tròn lên phút, để "còn 1 phút" không thành "0 phút".
            var minutes = (s + 59) / 60;
            if (minutes < 60) return UiText.Format("cafe.time_m", minutes);
            return minutes % 60 == 0 ? UiText.Format("cafe.time_h", minutes / 60) : UiText.Format("cafe.time_hm", minutes / 60, minutes % 60);
        }

        private static long Seconds(double seconds) => (long)Math.Ceiling(Math.Max(0, seconds));

        public static string Number(long value)
        {
            var text = value.ToString("#,0", CultureInfo.InvariantCulture);
            return GameLanguage.Current == Language.Vi ? text.Replace(',', '.') : text;
        }

        public static string PerHour(BuildingLevelData level) =>
            level.SecondsPerUnit <= 0 ? "0" : UiText.Decimal(3600.0 / level.SecondsPerUnit, "0.#");

        // blueprintName null = cấp này không cần bản thiết kế. blockedLabel: điều kiện riêng của loại công trình (kho còn chỗ, Bếp rảnh).
        public static List<UpgradeNeed> Needs(BuildingLevelData next, int playerLevel, long blueprints, string blueprintName, long coin,
            string blockedLabel, string blockedValue, bool blocked)
        {
            var needs = new List<UpgradeNeed>
            {
                new(UiText.Format("cafe.need_level", next.PlayerLevel), $"{playerLevel}/{next.PlayerLevel}", playerLevel >= next.PlayerLevel),
            };
            if (next.BlueprintCount > 0)
                needs.Add(new UpgradeNeed(blueprintName ?? next.BlueprintId, $"{blueprints}/{next.BlueprintCount}", blueprints >= next.BlueprintCount));
            needs.Add(new UpgradeNeed(UiText.Get("cafe.need_coin"), $"{Number(coin)}/{Number(next.Coin)}", coin >= next.Coin));
            needs.Add(new UpgradeNeed(blockedLabel, blockedValue, !blocked));
            return needs;
        }

        public static bool AllMet(List<UpgradeNeed> needs) => needs.TrueForAll(n => n.Ok);

        // Số phần nấu được nhiều nhất trong một mẻ: theo cấp Bếp và nguyên liệu đang có.
        public static int MaxPortions(DishData dish, int portions, Func<string, long> have)
        {
            long max = portions;
            foreach (var line in dish.Ingredients)
                if (line.Count > 0) max = Math.Min(max, have(line.Id) / line.Count);
            return (int)Math.Max(0, max);
        }

        // Lệnh bị từ chối mà nút vẫn bấm được (giờ hai bên lệch, kho vừa đầy…).
        public static string ErrorLine(CommandCode code) => UiText.Get(code switch
        {
            CommandCode.NotEnoughGem => "cafe.error_gem",
            CommandCode.InventoryFull => "cafe.error_full",
            CommandCode.NothingToClaim => "cafe.collect_none",
            _ => "cafe.error_other",
        });
    }
}
