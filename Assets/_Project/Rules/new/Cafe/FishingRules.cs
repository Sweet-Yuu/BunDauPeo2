#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Câu cá và bán cá (spec Quán 3.4). Gọi CafeRules.Settle trước, để FishUsed là của hôm nay.
    public static class FishingRules
    {
        // Mất lượt ngay khi quăng, trừ lượt đầu tiên trong đời (bài hướng dẫn). Phiếu mới đè phiếu chơi dở.
        public static CommandCode Start(ServerState s, GameData d, ServerContext c, out string ticket, out string itemId)
        {
            ticket = "";
            itemId = "";
            var pond = CafeRules.State(s, CafeRules.FishPondId);
            if (pond == null || pond.Level < 1 || !FeatureRules.IsOpen(d, s, FeatureRules.Fishing)) return CommandCode.Locked;
            if (s.Cafe.FishedEver && s.Cafe.FishUsed >= d.Cafe.FishTurnsPerDay) return CommandCode.NoTurns;
            var fish = Roll(d, c.Random);
            if (fish == "") return CommandCode.Invalid;

            if (s.Cafe.FishedEver) s.Cafe.FishUsed++;
            s.Cafe.FishedEver = true;
            s.Cafe.FishTicket = ticket = c.NewId();
            s.Cafe.FishItemId = itemId = fish;
            return CommandCode.Ok;
        }

        // Độ hiếm theo trọng số, rồi chia đều trong nhóm. Độ hiếm không có con nào thì bỏ khỏi tổng.
        static string Roll(GameData d, Random random)
        {
            var weights = d.Cafe.FishWeights;
            var groups = new List<string>[weights.Length];
            var total = 0;
            for (var r = 0; r < weights.Length; r++)
            {
                groups[r] = new List<string>();
                foreach (var f in d.Cafe.Fish)
                    if (InventoryRules.Find(d, f.ItemId)?.Rarity == r) groups[r].Add(f.ItemId);
                if (groups[r].Count > 0) total += weights[r];
            }

            if (total <= 0) return "";
            var at = random.Next(total);
            for (var r = 0; r < weights.Length; r++)
            {
                if (groups[r].Count == 0) continue;
                if (at < weights[r]) return groups[r][random.Next(groups[r].Count)];
                at -= weights[r];
            }

            return "";
        }

        // Phiếu dùng một lần; phiếu của hôm qua vẫn kết thúc được.
        public static CommandCode Finish(ServerState s, GameData d, string ticket, bool caught)
        {
            if (string.IsNullOrEmpty(ticket) || ticket != s.Cafe.FishTicket) return CommandCode.TicketMismatch;
            if (caught) InventoryRules.Add(s, s.Cafe.FishItemId, 1);
            s.Cafe.FishTicket = "";
            s.Cafe.FishItemId = "";
            return CommandCode.Ok;
        }

        public static CommandCode SellFish(ServerState s, GameData d, DateTime nowUtc, string itemId, long count, out long coin)
        {
            coin = 0;
            var fish = d.Cafe.Fish.Find(f => f.ItemId == itemId);
            if (fish == null || fish.SellCoin <= 0 || count < 1) return CommandCode.Invalid;
            if (!InventoryRules.TryRemove(s, itemId, count)) return CommandCode.NotEnoughItems;

            var hot = MenuRules.HotFish(d.Cafe, MissionRules.DayIndex(nowUtc)) == itemId;
            coin = count * fish.SellCoin * (hot ? d.Cafe.HotFishMultiplier : 1);
            s.Coin += coin;
            return CommandCode.Ok;
        }
    }
}
