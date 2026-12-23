#nullable disable
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Quà từ Dashboard (spec đợt 4 mục 4.3, spec Item 7.1). `gifts` là danh sách thô từ nguồn; handler tự Validate theo data.
    // Từ chối luôn đứng trước bước đổi đầu tiên: Gem, Coin, Item và ClaimedGiftIds chỉ ghi sau khi đã tính xong.
    public static partial class ServerHandlers
    {
        public static HandlerOutcome ListGifts(ServerState s, GameData data, IReadOnlyList<GiftData> gifts, ServerContext ctx, string lang)
        {
            var rows = GiftRules.View(s, GiftRules.Validate(gifts, data), ctx.NowUtc.Ticks, lang);
            return HandlerOutcome.Ok(s, new GiftListPayload { Gifts = rows });
        }

        public static HandlerOutcome ClaimGift(ServerState s, GameData data, IReadOnlyList<GiftData> gifts, ServerContext ctx, string giftId)
        {
            if (string.IsNullOrEmpty(giftId)) return HandlerOutcome.Reject(CommandCode.Invalid);
            var gift = GiftRules.Validate(gifts, data).Find(g => g.Id == giftId);
            if (gift == null) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!GiftRules.InWindow(gift, ctx.NowUtc.Ticks)) return HandlerOutcome.Reject(CommandCode.NotInWindow);
            if (s.ClaimedGiftIds.Contains(gift.Id)) return HandlerOutcome.Reject(CommandCode.AlreadyClaimed);
            return ApplyGifts(s, data, ctx, new List<GiftData> { gift });
        }

        public static HandlerOutcome ClaimAllGifts(ServerState s, GameData data, IReadOnlyList<GiftData> gifts, ServerContext ctx)
        {
            var pending = new List<GiftData>();
            foreach (var g in GiftRules.Validate(gifts, data))
                if (GiftRules.InWindow(g, ctx.NowUtc.Ticks) && !s.ClaimedGiftIds.Contains(g.Id)) pending.Add(g);
            if (pending.Count == 0) return HandlerOutcome.Reject(CommandCode.NothingToClaim);
            return ApplyGifts(s, data, ctx, pending);
        }

        static HandlerOutcome ApplyGifts(ServerState s, GameData data, ServerContext ctx, List<GiftData> claims)
        {
            var payload = new GiftClaimPayload();
            var items = new List<ItemCount>();
            foreach (var g in claims)
                foreach (var r in g.Rewards)
                {
                    if (r.Type == GiftRules.Gem) payload.Gem += r.Amount;
                    else if (r.Type == GiftRules.Coin) payload.Coin += r.Amount;
                    else items.Add(new ItemCount(r.Type, r.Amount));
                }
            // Tổng tối đa 200 quà x 10 dòng x 1.000.000 nên payload không tràn; Gem/Coin của state thì kiểm.
            if (payload.Gem > long.MaxValue - s.Gem || payload.Coin > long.MaxValue - s.Coin) return HandlerOutcome.Reject(CommandCode.Invalid);

            // Validate đã bỏ dòng Id lạ, nên Grant không gặp UnknownItem; phần vượt trần gom vào một thư.
            var grant = InventoryRules.Grant(s, data, items, MailSourceGift, claims.Count == 1 ? claims[0].Id : "", ctx);
            if (grant.UnknownItem) return HandlerOutcome.Reject(CommandCode.UnknownItem);
            payload.Items = grant.Stored;
            payload.Mailed = grant.Mailed;
            s.Gem += payload.Gem;
            s.Coin += payload.Coin;
            foreach (var g in claims) s.ClaimedGiftIds.Add(g.Id);
            return HandlerOutcome.Ok(s, payload);
        }
    }
}
