using System;

namespace BunDauPeo.Core
{
    [Serializable]
    public class AfkState
    {
        // 0 = chưa có mốc.
        public long LastActiveUtcTicks;
        // Coin lý thuyết/giây tại lần Heartbeat gần nhất (đã gồm điểm chất lượng lúc đó).
        public double RatePerSecond;
        // Chỉ còn cho save cũ: Coin lý thuyết chưa thu từ bản có nút Thu AFK; gộp vào báo cáo đầu tiên rồi về 0.
        public double PendingTheoretical;
    }
}
