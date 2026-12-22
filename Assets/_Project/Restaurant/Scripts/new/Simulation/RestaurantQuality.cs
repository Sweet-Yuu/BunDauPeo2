using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    // Chất lượng quán theo 9 mục (spec redesign 4). Chỉ đọc và ghi PlayerSave; không giữ trạng thái riêng.
    public sealed class RestaurantQuality
    {
        // Độ bẩn khởi đầu (spec 4.4) cho tới khi Phiên 2 thêm mô hình độ bẩn thật.
        public const double DefaultDirt = 20;

        private const int WindowDays = 7;
        private const int MaxRows = 8;
        private static readonly DateTime Epoch = new DateTime(2000, 1, 1);

        private readonly PlayerSave _save;
        private readonly RestaurantConfig _config;
        private readonly IClock _clock;
        private readonly Func<QualityCategory, double> _placedPoints;
        private readonly Func<bool> _isRaining;
        private readonly Func<double> _dirt;

        // placedPoints: điểm nội thất đang đặt theo mục (FurnitureService); isRaining: WeatherService; dirt: độ bẩn D (Phiên 2). Không truyền = 0 / nắng / DefaultDirt.
        public RestaurantQuality(PlayerSave save, RestaurantConfig config, IClock clock, Func<QualityCategory, double> placedPoints = null,
            Func<bool> isRaining = null, Func<double> dirt = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _placedPoints = placedPoints;
            _isRaining = isRaining;
            _dirt = dirt;
        }

        // 100 × trung bình 7 ngày trọn vẹn gần nhất của min(1, giây ở màn quán / mục tiêu); hôm nay không tính.
        public double Attendance
        {
            get
            {
                var sum = 0.0;
                var today = DayIndex(_clock.LocalNow);
                for (var i = 0; i < WindowDays; i++) sum += CreditOf(today, i); // không tạo mảng: đọc mỗi khung
                return 100.0 * sum / WindowDays;
            }
        }

        // 100 × tỉ lệ khách (trong N gần nhất) chờ món < ngưỡng kiên nhẫn gốc; chưa có khách = 100.
        public double FastService
        {
            get
            {
                var list = _save.RecentServe;
                var first = Math.Max(0, list.Count - _config.FastServeWindow);
                var total = list.Count - first;
                if (total <= 0) return 100.0;
                var fast = 0;
                for (var i = first; i < list.Count; i++)
                    if (list[i] < _config.FastServeRatio) fast++;
                return 100.0 * fast / total;
            }
        }

        public double Hygiene => Math.Clamp(100.0 - (_dirt?.Invoke() ?? DefaultDirt), 0.0, 100.0);

        public bool IsRaining => _isRaining?.Invoke() ?? false;

        public double Score(QualityCategory category) => category switch
        {
            QualityCategory.Attendance => Attendance,
            QualityCategory.FastService => FastService,
            QualityCategory.Hygiene => Hygiene,
            _ => _placedPoints == null ? 0.0 : Math.Clamp(_placedPoints(category), 0.0, 100.0),
        };

        public bool Applies(QualityCategory category) => category != QualityCategory.BadWeather || IsRaining;

        public QualityScore Snapshot()
        {
            var scores = new double[QualityScore.CategoryCount];
            for (var i = 0; i < scores.Length; i++) scores[i] = Score((QualityCategory)i);
            return new QualityScore(scores, IsRaining);
        }

        // Không cấp phát: HUD và mô phỏng hỏi mỗi khung. Phải khớp QualityScore.Total.
        public double Total
        {
            get
            {
                double sum = 0;
                var count = 0;
                for (var i = 0; i < QualityScore.CategoryCount; i++)
                {
                    var category = (QualityCategory)i;
                    if (!Applies(category)) continue;
                    sum += Score(category);
                    count++;
                }

                return sum / count;
            }
        }

        public int Stars => (int)Math.Floor(Total / 20.0);

        // Tác dụng lên chơi thật theo điểm chung hiện tại (spec 4.3).
        public QualityEffect Effect => QualityEffect.At(_config.QualityTiers, Total);

        // [0] = hôm qua … [6] = 7 ngày trước. Hôm nay không bao giờ nằm trong cửa sổ.
        public IReadOnlyList<float> DayCredits
        {
            get
            {
                var today = DayIndex(_clock.LocalNow);
                var credits = new float[WindowDays];
                for (var i = 0; i < WindowDays; i++)
                    credits[i] = CreditOf(today, i);
                return credits;
            }
        }

        private float CreditOf(int today, int daysAgo) => (float)Math.Min(1.0, SecondsOf(today - 1 - daysAgo) / _config.DailyGoalSeconds);

        public double TodaySeconds => SecondsOf(DayIndex(_clock.LocalNow));

        public void RecordPresence(double seconds)
        {
            if (!(seconds > 0)) return;

            var today = DayIndex(_clock.LocalNow);
            var index = _save.DailyPresence.FindIndex(e => e.DayIndex == today);
            if (index < 0)
            {
                _save.DailyPresence.Add(new DailyPresenceEntry { DayIndex = today, Seconds = seconds });
            }
            else
            {
                var row = _save.DailyPresence[index];
                row.Seconds += seconds;
                _save.DailyPresence[index] = row;
            }

            // Dòng tương lai (đồng hồ lùi) chỉ bị bỏ khi quá 8 dòng, như dòng cũ.
            while (_save.DailyPresence.Count > MaxRows)
            {
                var oldest = 0;
                for (var i = 1; i < _save.DailyPresence.Count; i++)
                    if (_save.DailyPresence[i].DayIndex < _save.DailyPresence[oldest].DayIndex) oldest = i;
                _save.DailyPresence.RemoveAt(oldest);
            }
        }

        // ratio = chờ món / kiên nhẫn gốc của một khách (bỏ đi giữa chừng = 1). Giữ N số gần nhất.
        public void RecordServe(double ratio)
        {
            _save.RecentServe.Add((float)Math.Max(0.0, ratio));
            var extra = _save.RecentServe.Count - Math.Max(1, _config.FastServeWindow);
            if (extra > 0) _save.RecentServe.RemoveRange(0, extra);
        }

        private double SecondsOf(int dayIndex)
        {
            var sum = 0.0;
            foreach (var row in _save.DailyPresence)
                if (row.DayIndex == dayIndex) sum += row.Seconds;
            return sum;
        }

        private static int DayIndex(DateTime local) => (int)(local.Date - Epoch).TotalDays;
    }
}
