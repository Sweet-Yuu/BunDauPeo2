using System;
using System.Collections.Generic;
using System.Globalization;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    // Chữ của thư quà: giờ hạn theo UTC+7 (tính từ giờ server, không dùng giờ máy), dòng thưởng gộp theo loại.
    public static class GiftFormat
    {
        private const int VietnamHours = 7;

        public static string Short(long utcTicks) => Local(utcTicks).ToString("dd/MM HH:mm", CultureInfo.InvariantCulture);

        public static string Long(long utcTicks) => Local(utcTicks).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        // Kẹp để endUtc sát năm 9999 (hoặc ticks ngoài khoảng) không làm ném lỗi khi vẽ thư.
        private static DateTime Local(long utcTicks)
        {
            var max = DateTime.MaxValue.Ticks - TimeSpan.TicksPerHour * VietnamHours;
            return new DateTime(Math.Clamp(utcTicks, 0, max), DateTimeKind.Utc).AddHours(VietnamHours);
        }

        // Số có dấu phân cách nghìn theo ngôn ngữ: "5.000" (Vi) hoặc "5,000" (En).
        public static string Amount(long amount)
        {
            var text = amount.ToString("N0", CultureInfo.InvariantCulture);
            return GameLanguage.Current == Language.Vi ? text.Replace(',', '.') : text;
        }

        // Gộp theo loại, thứ tự Gem, Coin, rồi Item (Type = Id Item, spec Item 7.1) theo thứ tự quà; bỏ loại tổng 0 và loại không phải Gem/Coin/Item đã biết (Id lạ của server mới hơn).
        public static List<string> Lines(IEnumerable<GiftReward> rewards)
        {
            long gem = 0, coin = 0;
            ServiceLocator.TryGet(out ItemLookup lookup);
            var items = new List<ItemCount>();
            foreach (var r in rewards)
            {
                if (r == null) continue;
                if (r.Type == GiftRules.Gem) gem += r.Amount;
                else if (r.Type == GiftRules.Coin) coin += r.Amount;
                else if (r.Amount > 0 && lookup?.Find(r.Type) != null) items.Add(new ItemCount(r.Type, r.Amount));
            }

            var lines = Lines(gem, coin);
            lines.AddRange(ItemLines(items));
            return lines;
        }

        public static List<string> Lines(long gem, long coin)
        {
            var lines = new List<string>(2);
            if (gem > 0) lines.Add(CombatViewText.CurrencyName(CurrencyType.Gem) + " " + Amount(gem));
            if (coin > 0) lines.Add(CombatViewText.CurrencyName(CurrencyType.Coin) + " " + Amount(coin));
            return lines;
        }

        // "Cá khô ×6": mỗi Item một dòng, tên theo ItemLookup (Id lạ hiện Id), gộp Id trùng.
        public static List<string> ItemLines(IEnumerable<ItemCount> items)
        {
            ServiceLocator.TryGet(out ItemLookup lookup);
            var merged = new List<ItemCount>();
            if (items != null)
                foreach (var item in items)
                {
                    if (item.Count <= 0) continue;
                    var at = merged.FindIndex(m => m.Id == item.Id);
                    if (at < 0) merged.Add(item);
                    else merged[at] = new ItemCount(item.Id, merged[at].Count + item.Count);
                }

            return merged.ConvertAll(m => InventoryText.Line(lookup?.Find(m.Id), m.Id, m.Count));
        }

        public static long Total(IEnumerable<ItemCount> items)
        {
            long total = 0;
            if (items != null)
                foreach (var item in items) total += item.Count;
            return total;
        }

        // Khoá nguồn của server → khoá chữ UI (bảng UI chỉ cho khoá một dấu chấm).
        private static readonly Dictionary<string, string> SourceKeys = new()
        {
            { "mail.source.stage", "mail.source_stage" }, { "mail.source.mission", "mail.source_mission" }, { "mail.source.gift", "mail.source_gift" },
            { "mail.source.gacha", "mail.source_gacha" }, { "mail.source.dev", "mail.source_dev" }, { "mail.source.build", "mail.source_build" },
            { "mail.source.leftover", "mail.source_leftover" }, { "mail.source.guest", "mail.source_guest" },
        };

        // Nguồn thư thưởng: khoá của server + tham số (stage "st_1_3" → "Ải 1-3"). Khoá lạ (server mới hơn) hiện nguyên khoá.
        public static string SourceLine(string key, string arg)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (!SourceKeys.TryGetValue(key, out var uiKey)) return key;
            arg ??= "";
            var at = arg.IndexOf('_');
            if (key == "mail.source.stage" && at >= 0) arg = arg.Substring(at + 1).Replace('_', '-');
            return string.Format(CultureInfo.InvariantCulture, UiText.Get(uiKey), arg);
        }
    }
}
