using System;

namespace BunDauPeo.Core
{
    public enum RenameResult { Ok, Locked, Empty, SaveFailed }

    // Luật đổi tên: lần đầu (mốc 0) miễn phí, sau đó phải cách 30 ngày. Chỉ chặn ở máy (tên không nằm trên server).
    public static class NameChangeRule
    {
        public const int Days = 30;

        // 0 = được đổi ngay; còn lại làm tròn lên. Mốc ở tương lai (giờ máy lùi) khoá đủ 30 ngày.
        public static int DaysLeft(long lastTicks, long nowTicks)
        {
            if (lastTicks == 0) return 0;
            var elapsed = Math.Max(0, nowTicks - lastTicks);
            var left = Days * TimeSpan.TicksPerDay - elapsed;
            return left <= 0 ? 0 : (int)((left + TimeSpan.TicksPerDay - 1) / TimeSpan.TicksPerDay);
        }

        public static bool CanChange(long lastTicks, long nowTicks) => DaysLeft(lastTicks, nowTicks) == 0;
    }
}
