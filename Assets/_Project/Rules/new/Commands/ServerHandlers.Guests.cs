#nullable disable

namespace BunDauPeo.Rules
{
    // Lệnh mèo khách (spec Quán 3.5, 5.3).
    public static partial class ServerHandlers
    {
        public static HandlerOutcome DeliverQuest(ServerState s, GameData data, ServerContext ctx, string guestId, int questIndex)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, GuestRules.Deliver(s, data, ctx, guestId, questIndex));
        }
    }
}
