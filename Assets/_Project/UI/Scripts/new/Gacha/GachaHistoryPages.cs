using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    // Một dòng lịch sử = một lượt quay (một nhân vật). Rarity null = id không còn trong catalog.
    public readonly struct GachaHistoryRow
    {
        public readonly long Utc;
        public readonly string Name;
        public readonly Rarity? Rarity;

        public GachaHistoryRow(long utc, string name, Rarity? rarity)
        {
            Utc = utc;
            Name = name;
            Rarity = rarity;
        }
    }

    // Hàm thuần: làm phẳng lịch sử (mỗi mục nhiều id) thành dòng mới → cũ rồi chia trang 10 dòng, tối đa 10 trang.
    public static class GachaHistoryPages
    {
        public const int PageSize = 10;
        public const int MaxPages = 10;

        // Lượt rút sau cùng của mục mới nhất lên đầu. nameOf trả null cho id lạ: dòng vẫn giữ, tên "?".
        public static IReadOnlyList<GachaHistoryRow> Build(IReadOnlyList<GachaHistoryEntry> history, Func<string, string> nameOf, Func<string, Rarity?> rarityOf)
        {
            var rows = new List<GachaHistoryRow>();
            for (var i = history.Count - 1; i >= 0 && rows.Count < PageSize * MaxPages; i--)
            {
                var ids = history[i].CharacterIds;
                if (ids == null) continue;
                for (var k = ids.Length - 1; k >= 0 && rows.Count < PageSize * MaxPages; k--)
                    rows.Add(new GachaHistoryRow(history[i].Utc, nameOf(ids[k]) ?? "?", rarityOf(ids[k])));
            }

            return rows;
        }

        public static int PageCount(int rowCount) => Math.Max(1, (rowCount + PageSize - 1) / PageSize);

        // page ngoài khoảng thì kẹp vào trang đầu/cuối.
        public static IReadOnlyList<GachaHistoryRow> Page(IReadOnlyList<GachaHistoryRow> rows, int page)
        {
            page = Math.Min(Math.Max(page, 0), PageCount(rows.Count) - 1);
            var count = Math.Min(PageSize, rows.Count - page * PageSize);
            var result = new List<GachaHistoryRow>(Math.Max(count, 0));
            for (var i = 0; i < count; i++) result.Add(rows[page * PageSize + i]);
            return result;
        }
    }
}
