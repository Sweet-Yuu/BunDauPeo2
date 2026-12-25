#nullable disable

namespace BunDauPeo.Rules
{
    // Lệnh câu cá (spec Quán 3.4, 5.3).
    public static partial class ServerHandlers
    {
        public static HandlerOutcome FishStart(ServerState s, GameData data, ServerContext ctx)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, FishingRules.Start(s, data, ctx, out var ticket, out var itemId), new FishStartPayload { Ticket = ticket, ItemId = itemId });
        }

        public static HandlerOutcome FishFinish(ServerState s, GameData data, ServerContext ctx, string ticket, bool caught)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, FishingRules.Finish(s, data, ticket, caught));
        }

        public static HandlerOutcome SellFish(ServerState s, GameData data, ServerContext ctx, string itemId, long count)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, FishingRules.SellFish(s, data, ctx.NowUtc, itemId, count, out var coin), new SellFishPayload { Coin = coin });
        }
    }
}
