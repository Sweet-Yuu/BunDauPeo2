using System;
using System.Collections.Generic;

namespace BunDauPeo.Restaurant
{
    // Một mốc của bảng tác dụng (spec 4.3). CoinBonus: 0,10 = +10% Coin mỗi khách; PotionChanceMultiplier nhân tỉ lệ rơi thuốc EXP gốc của LevelConfig.
    [Serializable]
    public struct QualityTier
    {
        public float Score;
        public float ArrivalIntervalMultiplier;
        public float PatienceMultiplier;
        public float CoinBonus;
        public float PotionChanceMultiplier;
    }

    // Tác dụng của điểm chung lên chơi thật: nội suy tuyến tính từng đoạn giữa các mốc, điểm ngoài khoảng bị kẹp.
    public readonly struct QualityEffect
    {
        public static readonly QualityEffect Neutral = new(1, 1, 0, 1);

        public QualityEffect(double arrivalInterval, double patience, double coinBonus, double potionChance)
        {
            ArrivalInterval = arrivalInterval;
            Patience = patience;
            CoinBonus = coinBonus;
            PotionChance = potionChance;
        }

        // Nhân khoảng cách giữa hai khách đến (>1 = thưa).
        public double ArrivalInterval { get; }
        public double Patience { get; }
        public double CoinBonus { get; }
        public double PotionChance { get; }

        public static QualityEffect At(IReadOnlyList<QualityTier> tiers, double score)
        {
            if (tiers == null || tiers.Count == 0) return Neutral;
            if (!(score > tiers[0].Score)) return Of(tiers[0]);
            for (var i = 1; i < tiers.Count; i++)
            {
                if (score > tiers[i].Score && i < tiers.Count - 1) continue;
                var a = tiers[i - 1];
                var b = tiers[i];
                var t = Math.Min(1.0, (score - a.Score) / (b.Score - a.Score));
                return new QualityEffect(
                    Lerp(a.ArrivalIntervalMultiplier, b.ArrivalIntervalMultiplier, t),
                    Lerp(a.PatienceMultiplier, b.PatienceMultiplier, t),
                    Lerp(a.CoinBonus, b.CoinBonus, t),
                    Lerp(a.PotionChanceMultiplier, b.PotionChanceMultiplier, t));
            }

            return Of(tiers[tiers.Count - 1]);
        }

        private static QualityEffect Of(QualityTier tier) =>
            new(tier.ArrivalIntervalMultiplier, tier.PatienceMultiplier, tier.CoinBonus, tier.PotionChanceMultiplier);

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
