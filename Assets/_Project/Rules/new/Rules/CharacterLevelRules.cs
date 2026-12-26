#nullable disable
using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Rules
{
    // Kết quả bỏ một nhóm lọ vào mèo; Code khác Ok thì các số còn lại là 0.
    public struct PotionPlan
    {
        public CommandCode Code;
        public int Level;
        public long Exp;
        public long ExpUsed;
        public long Coin;
    }

    // Lên cấp mèo bằng lọ EXP + Coin (spec hành trình 5.2). Không đổi state: server và màn Nhân vật cùng gọi nên luôn ra cùng số.
    public static class CharacterLevelRules
    {
        public static long ExpToNext(LevelingData l, int level) => (long)l.ExpPerTargetLevel * (level + 1);

        public static int Cap(LevelingData l, int ascension) =>
            l.CharacterLevelCaps.Count == 0 ? 1 : l.CharacterLevelCaps[Math.Clamp(ascension, 0, l.CharacterLevelCaps.Count - 1)];

        // Mèo chưa có mục thì ở cấp 1.
        public static CharacterLevelEntry EntryOf(List<CharacterLevelEntry> levels, string characterId)
        {
            var entry = levels.Find(e => e.CharacterId == characterId);
            entry.CharacterId = characterId;
            entry.Level = Math.Max(1, entry.Level);
            return entry;
        }

        // Không kiểm người chơi có đủ lọ và Coin hay không: người gọi tự so với kho.
        public static PotionPlan Plan(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> potions)
        {
            var invalid = new PotionPlan { Code = CommandCode.Invalid };
            if (potions == null || potions.Count == 0) return invalid;
            long total = 0, smallest = long.MaxValue;
            for (var i = 0; i < potions.Count; i++)
            {
                var value = PotionValue(d, potions[i].Id);
                if (value < 1 || potions[i].Count < 1 || potions[i].Count > InventoryRules.MaxCount) return invalid;
                // Một cỡ lọ ghi hai dòng thì phép kiểm "đủ lọ" từng dòng sẽ lọt.
                for (var j = 0; j < i; j++)
                    if (potions[j].Id == potions[i].Id) return invalid;
                total += value * potions[i].Count;
                smallest = Math.Min(smallest, value);
            }

            var room = ExpToCap(d.Leveling, e);
            if (room <= 0) return new PotionPlan { Code = CommandCode.MaxLevel };
            // Bớt lọ nhỏ nhất mà vẫn tới trần là bỏ thừa.
            if (total - smallest >= room) return invalid;

            var used = Math.Min(total, room);
            var cap = Cap(d.Leveling, e.Ascension);
            var level = Math.Max(1, e.Level);
            var exp = Math.Max(0, e.Exp) + used;
            while (level < cap && exp >= ExpToNext(d.Leveling, level))
            {
                exp -= ExpToNext(d.Leveling, level);
                level++;
            }

            return new PotionPlan { Code = CommandCode.Ok, Level = level, Exp = exp, ExpUsed = used, Coin = used * d.Leveling.CoinPerExp };
        }

        // Vừa đủ lên một cấp; thiếu lọ hoặc thiếu Coin thì lấy tới mức có thể.
        public static List<ItemCount> PickOneLevel(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> owned, long coin) =>
            Pick(d, e, owned, coin, Math.Min(ExpToCap(d.Leveling, e), ExpToNext(d.Leveling, Math.Max(1, e.Level)) - Math.Max(0, e.Exp)));

        public static List<ItemCount> PickMax(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> owned, long coin) =>
            Pick(d, e, owned, coin, ExpToCap(d.Leveling, e));

        // EXP còn bỏ vào được trước khi chạm trần hiện tại; 0 khi đã ở trần.
        static long ExpToCap(LevelingData l, CharacterLevelEntry e)
        {
            var cap = Cap(l, e.Ascension);
            long room = 0;
            for (var level = Math.Max(1, e.Level); level < cap; level++) room += ExpToNext(l, level);
            return Math.Max(0, room - Math.Max(0, e.Exp));
        }

        // Lọ nhỏ trước, thêm từng lọ tới khi đủ target. Lọ bớt được mà vẫn đủ thì bớt, nên Plan không bao giờ coi kết quả là bỏ thừa.
        static List<ItemCount> Pick(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> owned, long coin, long target)
        {
            var room = ExpToCap(d.Leveling, e);
            var potions = new List<ItemCount>();
            foreach (var line in owned)
                if (line.Count > 0 && PotionValue(d, line.Id) > 0) potions.Add(line);
            potions.Sort((a, b) => PotionValue(d, a.Id).CompareTo(PotionValue(d, b.Id)));

            var picked = new List<ItemCount>();
            long total = 0;
            foreach (var line in potions)
            {
                for (long n = 0; n < line.Count && total < target; n++)
                {
                    var next = new List<ItemCount>(picked);
                    InventoryRules.Merge(next, line.Id, 1);
                    var sum = Trim(d, next, total + PotionValue(d, line.Id), target);
                    if (Math.Min(sum, room) * d.Leveling.CoinPerExp > coin) return picked;
                    picked = next;
                    total = sum;
                }
            }

            return picked;
        }

        // Bỏ các lọ thừa khỏi list, trả tổng EXP còn lại.
        static long Trim(GameData d, List<ItemCount> list, long total, long target)
        {
            for (var i = list.Count - 1; i >= 0; i--)
            {
                var value = PotionValue(d, list[i].Id);
                var spare = Math.Min(list[i].Count, Math.Max(0, total - target) / value);
                total -= spare * value;
                if (spare == list[i].Count) list.RemoveAt(i);
                else list[i] = new ItemCount(list[i].Id, list[i].Count - spare);
            }

            return total;
        }

        static long PotionValue(GameData d, string id)
        {
            var item = InventoryRules.Find(d, id);
            return item != null && item.Group == (int)ItemGroup.ExpPotion ? item.ExpValue : 0;
        }
    }
}
