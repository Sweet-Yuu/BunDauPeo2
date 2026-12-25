#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Thực đơn và cá được giá suy từ số ngày (MissionRules.DayIndex) nên không lưu và mọi người giống nhau (spec Quán 3.2, 3.4).
    public static class MenuRules
    {
        // Món thường trước, trend cuối.
        public static List<string> HotDishes(CafeData d, long day)
        {
            var hot = new List<string>();
            // Bỏ xoay vòng món thứ day % số món, lấy các món ngay sau nó.
            var commons = d.Dishes.FindAll(x => !x.Trend);
            for (var i = 0; i < Math.Min(d.HotCommons, commons.Count); i++) hot.Add(commons[(int)((day + 1 + i) % commons.Count)].Id);

            // day / số món làm lệch thêm một bước sau mỗi vòng để không ngày nào ghép mãi với cùng cặp món thường; 2 món thì bước đó gây trùng.
            var trends = d.Dishes.FindAll(x => x.Trend);
            var t = trends.Count;
            for (var i = 0; i < Math.Min(d.HotTrends, t); i++) hot.Add(trends[(int)(((t == 2 ? day : day + day / t) + i) % t)].Id);
            return hot;
        }

        // "" khi không có con nào bán được.
        public static string HotFish(CafeData d, long day)
        {
            var sellable = d.Fish.FindAll(f => f.SellCoin > 0);
            return sellable.Count == 0 ? "" : sellable[(int)(day % sellable.Count)].ItemId;
        }
    }
}
