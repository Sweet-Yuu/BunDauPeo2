using System;

namespace BunDauPeo.Restaurant
{
    // Ảnh chụp 9 điểm mục (0–100) cùng việc có đang mưa không; Total = trung bình các mục đang áp dụng (spec redesign 4.1).
    public readonly struct QualityScore
    {
        public const int CategoryCount = 9;
        public const double Max = 100;

        private readonly double[] _scores;

        public QualityScore(double[] scores, bool raining)
        {
            if (scores == null || scores.Length != CategoryCount) throw new ArgumentException($"Need {CategoryCount} scores.", nameof(scores));
            _scores = (double[])scores.Clone();
            Raining = raining;
        }

        public bool Raining { get; }

        public double Of(QualityCategory category) => _scores == null ? 0 : Math.Clamp(_scores[(int)category], 0, Max);

        // Thời tiết xấu chỉ áp dụng khi đang mưa; mọi mục khác luôn áp dụng.
        public bool Applies(QualityCategory category) => category != QualityCategory.BadWeather || Raining;

        public double Total
        {
            get
            {
                if (_scores == null) return 0;
                double sum = 0;
                var count = 0;
                for (var i = 0; i < CategoryCount; i++)
                {
                    if (!Applies((QualityCategory)i)) continue;
                    sum += Of((QualityCategory)i);
                    count++;
                }

                return sum / count;
            }
        }

        // Sao = floor(điểm / 20), tối đa 5.
        public int Stars => (int)Math.Floor(Total / 20.0);
    }
}
