// shortcut: lệnh tạm Coin quán cũ, xoá khi Quán v2 chạy (spec Item 7.6)
#nullable disable
using System;

namespace BunDauPeo.Rules
{
    [Serializable]
    public class ReportRestaurantCoinPayload
    {
        public long Accepted;
    }

    public static partial class ServerHandlers
    {
        const int RestaurantCoinMaxMinutes = 10;

        // allowed = min(amount, trần/phút × phút từ anchor, trần/phút × 10); cộng allowed, anchor = bây giờ. Phần bị chặn bỏ.
        public static HandlerOutcome ReportRestaurantCoin(ServerState s, GameData data, ServerContext ctx, long amount)
        {
            if (amount <= 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            var cap = Math.Max(0, data.RestaurantCoinPerMinuteCap);
            var now = ctx.NowUtc.Ticks;
            // Đồng hồ lùi (anchor ở tương lai) thì coi như 0 phút; chưa có anchor (0) thì tới trần 10 phút.
            var seconds = Math.Clamp((now - s.RestaurantCoinAnchorUtcTicks) / TimeSpan.TicksPerSecond, 0, RestaurantCoinMaxMinutes * 60L);
            var allowed = Math.Min(amount, cap * seconds / 60);

            s.Coin += allowed;
            s.RestaurantCoinAnchorUtcTicks = now;
            return HandlerOutcome.Ok(s, new ReportRestaurantCoinPayload { Accepted = allowed });
        }
    }
}
