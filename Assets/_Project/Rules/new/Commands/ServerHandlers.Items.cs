#nullable disable
using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Rules
{
    [Serializable]
    public class LevelUpCharacterPayload
    {
        public string CharacterId = "";
        public int Level;
        public long CoinSpent;
    }

    [Serializable]
    public class BuyFurniturePayload
    {
        public string FurnitureId = "";
        public long CoinSpent;
    }

    [Serializable]
    public class RewardMailClaimPayload
    {
        public List<ItemCount> Stored = new();
        public int MailsLeft;
        // Coin của thư món thừa (spec Quán 3.2).
        public long Coin;
    }

    [Serializable]
    public class ItemGrantPayload
    {
        public List<ItemCount> Stored = new();
        public List<ItemCount> Mailed = new();
    }

    // Lệnh Coin + Item (spec Item 7.2–7.4, 7.7). Từ chối luôn đứng trước bước đổi đầu tiên.
    public static partial class ServerHandlers
    {
        public const long MaxDevCoin = 1_000_000;

        // Một lần một cấp: trừ CoinPerTargetLevel × cấp đích. Cấp chưa có mục = 1.
        public static HandlerOutcome LevelUpCharacter(ServerState s, GameData data, string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || data.Characters.Find(c => c.Id == characterId) == null)
                return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!s.OwnedCharacterIds.Contains(characterId)) return HandlerOutcome.Reject(CommandCode.NotOwned);

            var at = s.CharacterLevels.FindIndex(e => e.CharacterId == characterId);
            var level = at < 0 ? 1 : Math.Max(1, s.CharacterLevels[at].Level);
            if (level >= data.Leveling.CharacterLevelCap) return HandlerOutcome.Reject(CommandCode.MaxLevel);
            var target = level + 1;
            var cost = data.Leveling.CoinPerTargetLevel * target;
            if (cost < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (s.Coin < cost) return HandlerOutcome.Reject(CommandCode.NotEnoughCoin);

            s.Coin -= cost;
            var entry = new CharacterLevelEntry { CharacterId = characterId, Level = target };
            if (at < 0) s.CharacterLevels.Add(entry);
            else s.CharacterLevels[at] = entry;
            return HandlerOutcome.Ok(s, new LevelUpCharacterPayload { CharacterId = characterId, Level = target, CoinSpent = cost });
        }

        // Trừ Coin và ghi món đã mua trong một lần ghi state; máy nhận phần còn thiếu khi áp state (spec Item 7.3).
        // Không chặn MaxOwned: máy chặn trước khi gửi, còn mua dư chỉ tốn Coin của chính người chơi.
        public static HandlerOutcome BuyFurniture(ServerState s, GameData data, string furnitureId)
        {
            var price = string.IsNullOrEmpty(furnitureId) ? null : data.FurniturePrices.Find(f => f.Id == furnitureId);
            if (price == null || price.CoinCost < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (s.Coin < price.CoinCost) return HandlerOutcome.Reject(CommandCode.NotEnoughCoin);

            s.Coin -= price.CoinCost;
            InventoryRules.Merge(s.FurnitureBought, furnitureId, 1);
            return HandlerOutcome.Ok(s, new BuyFurniturePayload { FurnitureId = furnitureId, CoinSpent = price.CoinCost });
        }

        public static HandlerOutcome ClaimRewardMail(ServerState s, GameData data, string mailId)
        {
            var claim = InventoryRules.ClaimMail(s, data, mailId);
            if (!claim.Found) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (claim.Stored.Count == 0 && claim.Coin == 0) return HandlerOutcome.Reject(CommandCode.InventoryFull);
            return HandlerOutcome.Ok(s, new RewardMailClaimPayload { Stored = claim.Stored, MailsLeft = s.RewardMails.Count, Coin = claim.Coin });
        }

        // Cũ trước, mới sau: thư cũ lấy chỗ trống trước; thư sau chỉ còn nhận Item không tính trần khi kho đã đầy.
        public static HandlerOutcome ClaimAllRewardMails(ServerState s, GameData data)
        {
            if (s.RewardMails.Count == 0) return HandlerOutcome.Reject(CommandCode.NothingToClaim);
            var payload = new RewardMailClaimPayload();
            foreach (var id in s.RewardMails.ConvertAll(m => m.Id))
            {
                var claim = InventoryRules.ClaimMail(s, data, id);
                payload.Coin += claim.Coin;
                foreach (var line in claim.Stored)
                {
                    var at = payload.Stored.FindIndex(e => e.Id == line.Id);
                    if (at < 0) payload.Stored.Add(line);
                    else payload.Stored[at] = new ItemCount(line.Id, payload.Stored[at].Count + line.Count);
                }
            }

            if (payload.Stored.Count == 0 && payload.Coin == 0) return HandlerOutcome.Reject(CommandCode.InventoryFull);
            payload.MailsLeft = s.RewardMails.Count;
            return HandlerOutcome.Ok(s, payload);
        }

        public static HandlerOutcome DevAddCoin(ServerState s, long amount)
        {
            if (amount < 1 || amount > MaxDevCoin) return HandlerOutcome.Reject(CommandCode.Invalid);
            s.Coin += amount;
            return HandlerOutcome.Ok(s);
        }

        // Như phần thưởng thật: vượt trần vào thư.
        public static HandlerOutcome DevGrantItem(ServerState s, GameData data, ServerContext ctx, string itemId, long count)
        {
            if (count < 1 || count > InventoryRules.MaxCount) return HandlerOutcome.Reject(CommandCode.Invalid);
            var grant = InventoryRules.Grant(s, data, new[] { new ItemCount(itemId, count) }, MailSourceDev, "", ctx);
            if (grant.UnknownItem) return HandlerOutcome.Reject(CommandCode.UnknownItem);
            return HandlerOutcome.Ok(s, new ItemGrantPayload { Stored = grant.Stored, Mailed = grant.Mailed });
        }
    }
}
