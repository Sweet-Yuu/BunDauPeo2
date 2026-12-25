#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    public class GrantResult
    {
        // true: có Id không có trong GameData.Items, state không đổi gì (người gọi từ chối UnknownItem).
        public bool UnknownItem;
        public List<ItemCount> Stored = new();
        public List<ItemCount> Mailed = new();
        // "" khi không có phần dư vào thư.
        public string MailId = "";
    }

    public class ClaimResult
    {
        public bool Found;
        public List<ItemCount> Stored = new();
        public long Coin;
        public bool MailEmptied;
    }

    // Luật Inventory (spec Item 6.2), dùng chung module Cloud Code và LocalGameServer. Chỉ đổi state khi thành công.
    public static class InventoryRules
    {
        // Trần mỗi dòng: chặn tràn số; vượt thì cắt ở trần.
        public const long MaxCount = 1_000_000_000;

        public static long Count(ServerState s, string id)
        {
            foreach (var line in s.Items)
                if (line.Id == id) return line.Count;
            return 0;
        }

        public static long IngredientsUsed(ServerState s, GameData d)
        {
            long used = 0;
            foreach (var line in s.Items)
            {
                var item = Find(d, line.Id);
                if (item != null && ItemGroups.CountsTowardCap((ItemGroup)item.Group)) used += line.Count;
            }

            return used;
        }

        // Còn vào kho được bao nhiêu cái này; Item không tính trần thì coi như không giới hạn.
        public static long RoomFor(ServerState s, GameData d, string id)
        {
            var item = Find(d, id);
            if (item == null || !ItemGroups.CountsTowardCap((ItemGroup)item.Group)) return MaxCount;
            return Math.Max(0, d.IngredientCap - IngredientsUsed(s, d));
        }

        // Item tính trần vào kho tới trần, phần dư gom vào MỘT thư mới; Item không tính trần vào hết. Dòng Count <= 0 bỏ qua.
        public static GrantResult Grant(ServerState s, GameData d, IReadOnlyList<ItemCount> items, string sourceKey, string sourceArg, ServerContext c)
        {
            var result = new GrantResult();
            if (items == null) return result;
            foreach (var line in items)
            {
                if (line.Count > 0 && Find(d, line.Id) != null) continue;
                if (line.Count > 0)
                {
                    result.UnknownItem = true;
                    return result;
                }
            }

            var free = Math.Max(0, d.IngredientCap - IngredientsUsed(s, d));
            foreach (var line in items)
            {
                if (line.Count <= 0) continue;
                var put = line.Count;
                if (ItemGroups.CountsTowardCap((ItemGroup)Find(d, line.Id).Group))
                {
                    put = Math.Min(put, free);
                    free -= put;
                    Merge(result.Mailed, line.Id, line.Count - put);
                }

                Merge(result.Stored, line.Id, Add(s, line.Id, put));
            }

            if (result.Mailed.Count == 0) return result;
            result.MailId = c.NewId();
            s.RewardMails.Add(new RewardMail
            {
                Id = result.MailId,
                SourceKey = sourceKey ?? "",
                SourceArg = sourceArg ?? "",
                CreatedUtcTicks = c.NowUtc.Ticks,
                Items = new List<ItemCount>(result.Mailed),
            });
            return result;
        }

        // Đủ thì trừ (mục về 0 thì xoá); thiếu hoặc n <= 0 thì false, không đổi gì.
        public static bool TryRemove(ServerState s, string id, long n)
        {
            if (n <= 0) return false;
            var at = s.Items.FindIndex(e => e.Id == id);
            if (at < 0 || s.Items[at].Count < n) return false;
            var left = s.Items[at].Count - n;
            if (left == 0) s.Items.RemoveAt(at);
            else s.Items[at] = new ItemCount(id, left);
            return true;
        }

        // Nhận Coin và Item tới trần; phần chưa vào ở lại thư, thư hết Item thì xoá. Coin 0 và Stored rỗng = không nhận được gì (thư giữ nguyên).
        public static ClaimResult ClaimMail(ServerState s, GameData d, string mailId)
        {
            var result = new ClaimResult();
            var at = string.IsNullOrEmpty(mailId) ? -1 : s.RewardMails.FindIndex(m => m.Id == mailId);
            if (at < 0) return result;
            result.Found = true;

            var mail = s.RewardMails[at];
            var free = Math.Max(0, d.IngredientCap - IngredientsUsed(s, d));
            var left = new List<ItemCount>();
            foreach (var line in mail.Items)
            {
                var item = Find(d, line.Id);
                // Item đã bỏ khỏi dữ liệu: để nguyên trong thư, không làm hỏng các dòng khác.
                var put = item == null || line.Count <= 0 ? 0
                    : ItemGroups.CountsTowardCap((ItemGroup)item.Group) ? Math.Min(line.Count, free) : line.Count;
                if (item != null && ItemGroups.CountsTowardCap((ItemGroup)item.Group)) free -= put;
                if (put > 0) Merge(result.Stored, line.Id, Add(s, line.Id, put));
                if (line.Count - put > 0) left.Add(new ItemCount(line.Id, line.Count - put));
            }

            result.Coin = Math.Max(0, mail.Coin);
            if (result.Stored.Count == 0 && result.Coin == 0) return result;
            s.Coin += result.Coin;
            mail.Coin = 0;
            if (left.Count == 0)
            {
                s.RewardMails.RemoveAt(at);
                result.MailEmptied = true;
            }
            else
            {
                mail.Items = left;
            }

            return result;
        }

        // Cộng có cắt ở MaxCount; trả số thực cộng.
        internal static long Add(ServerState s, string id, long n)
        {
            if (n <= 0) return 0;
            var at = s.Items.FindIndex(e => e.Id == id);
            var current = at < 0 ? 0 : s.Items[at].Count;
            var updated = Math.Min(MaxCount, current + Math.Min(n, MaxCount));
            if (at < 0) s.Items.Add(new ItemCount(id, updated));
            else s.Items[at] = new ItemCount(id, updated);
            return updated - current;
        }

        internal static void Merge(List<ItemCount> list, string id, long n)
        {
            if (n <= 0) return;
            var at = list.FindIndex(e => e.Id == id);
            if (at < 0) list.Add(new ItemCount(id, Math.Min(n, MaxCount)));
            else list[at] = new ItemCount(id, Math.Min(MaxCount, list[at].Count + n));
        }

        public static ItemData Find(GameData d, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var item in d.Items)
                if (item.Id == id) return item;
            return null;
        }
    }
}
