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

        // allowed = min(amount, trần/phút × phút từ anchor, trần/phút × 10); phần bị chặn bỏ. Anchor chỉ tiến đúng khoảng thời gian đã dùng:
        // đặt thẳng về bây giờ thì khoản thưởng to đến ngay sau một lượt báo nhỏ bị cắt oan dù cả phút vẫn dưới trần.
        public static HandlerOutcome ReportRestaurantCoin(ServerState s, GameData data, ServerContext ctx, long amount)
        {
            if (amount <= 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            var cap = Math.Max(0, data.RestaurantCoinPerMinuteCap);
            var now = ctx.NowUtc.Ticks;
            // Đồng hồ lùi (anchor ở tương lai) thì coi như 0 phút; chưa có anchor (0) thì tới trần 10 phút.
            var start = Math.Clamp(s.RestaurantCoinAnchorUtcTicks, now - RestaurantCoinMaxMinutes * TimeSpan.TicksPerMinute, now);
            var allowed = Math.Min(amount, cap * (now - start) / TimeSpan.TicksPerMinute);

            s.Coin += allowed;
            s.RestaurantCoinAnchorUtcTicks = cap == 0 ? now : start + (allowed * TimeSpan.TicksPerMinute + cap - 1) / cap;
            return HandlerOutcome.Ok(s, new ReportRestaurantCoinPayload { Accepted = allowed });
        }
    }
}
