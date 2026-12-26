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
        public long Exp;
        public long CoinSpent;
    }

    [Serializable]
    public class AscendCharacterPayload
    {
        public string CharacterId = "";
        public int Ascension;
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

        // Dùng lọ EXP (spec hành trình 5.2): mọi tính toán ở CharacterLevelRules.Plan, máy gọi cùng hàm để xem trước.
        public static HandlerOutcome LevelUpCharacter(ServerState s, GameData data, string characterId, List<ItemCount> potions)
        {
            var refusal = CheckOwned(s, data, characterId);
            if (refusal != CommandCode.Ok) return HandlerOutcome.Reject(refusal);
            var entry = CharacterLevelRules.EntryOf(s.CharacterLevels, characterId);
            var plan = CharacterLevelRules.Plan(data, entry, potions);
            if (plan.Code != CommandCode.Ok) return HandlerOutcome.Reject(plan.Code);
            foreach (var line in potions)
                if (InventoryRules.Count(s, line.Id) < line.Count) return HandlerOutcome.Reject(CommandCode.NotEnoughItems);
            if (s.Coin < plan.Coin) return HandlerOutcome.Reject(CommandCode.NotEnoughCoin);

            foreach (var line in potions) InventoryRules.TryRemove(s, line.Id, line.Count);
            s.Coin -= plan.Coin;
            entry.Level = plan.Level;
            entry.Exp = plan.Exp;
            SetEntry(s, entry);
            return HandlerOutcome.Ok(s, new LevelUpCharacterPayload { CharacterId = characterId, Level = plan.Level, Exp = plan.Exp, CoinSpent = plan.Coin });
        }

        // Mở trần cấp kế (spec hành trình 5.3): chỉ khi mèo đang ở trần hiện tại.
        public static HandlerOutcome AscendCharacter(ServerState s, GameData data, string characterId)
        {
            var refusal = CheckOwned(s, data, characterId);
            if (refusal != CommandCode.Ok) return HandlerOutcome.Reject(refusal);
            if (!FeatureRules.IsOpen(data, s, FeatureRules.Ascend)) return HandlerOutcome.Reject(CommandCode.Locked);
            var entry = CharacterLevelRules.EntryOf(s.CharacterLevels, characterId);
            if (entry.Ascension >= data.Leveling.Ascensions.Count) return HandlerOutcome.Reject(CommandCode.MaxLevel);
            if (entry.Level < CharacterLevelRules.Cap(data.Leveling, entry.Ascension)) return HandlerOutcome.Reject(CommandCode.Locked);
            var cost = data.Leveling.Ascensions[entry.Ascension];
            if (InventoryRules.Count(s, cost.ItemId) < cost.Count) return HandlerOutcome.Reject(CommandCode.NotEnoughItems);
            if (s.Coin < cost.Coin) return HandlerOutcome.Reject(CommandCode.NotEnoughCoin);

            InventoryRules.TryRemove(s, cost.ItemId, cost.Count);
            s.Coin -= cost.Coin;
            entry.Ascension++;
            SetEntry(s, entry);
            return HandlerOutcome.Ok(s, new AscendCharacterPayload { CharacterId = characterId, Ascension = entry.Ascension, CoinSpent = cost.Coin });
        }

        static CommandCode CheckOwned(ServerState s, GameData data, string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || data.Characters.Find(c => c.Id == characterId) == null) return CommandCode.Invalid;
            return s.OwnedCharacterIds.Contains(characterId) ? CommandCode.Ok : CommandCode.NotOwned;
        }

        static void SetEntry(ServerState s, CharacterLevelEntry entry)
        {
            var at = s.CharacterLevels.FindIndex(e => e.CharacterId == entry.CharacterId);
            if (at < 0) s.CharacterLevels.Add(entry);
            else s.CharacterLevels[at] = entry;
        }

        // Trừ Coin và ghi món đã mua trong một lần ghi state; máy nhận phần còn thiếu khi áp state (spec Item 7.3).
        // Không chặn MaxOwned: máy chặn trước khi gửi, còn mua dư chỉ tốn Coin của chính người chơi.
        public static HandlerOutcome BuyFurniture(ServerState s, GameData data, string furnitureId)
        {
            var price = string.IsNullOrEmpty(furnitureId) ? null : data.FurniturePrices.Find(f => f.Id == furnitureId);
            if (price == null || price.CoinCost < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!FeatureRules.IsOpen(data, s, FeatureRules.Decor)) return HandlerOutcome.Reject(CommandCode.Locked);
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
