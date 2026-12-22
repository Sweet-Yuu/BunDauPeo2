using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Bảng tác dụng spec redesign 4.3: nội suy tuyến tính từng đoạn qua ba mốc 0 / 50 / 100.
    public class QualityEffectTests
    {
        private static readonly QualityTier[] Spec = RestaurantTestData.SpecTiers();

        private static QualityEffect At(double score) => QualityEffect.At(Spec, score);

        [TestCase(0, 1.4, 0.7, 0.0, 1.0)]
        [TestCase(50, 1.0, 1.0, 0.10, 1.1)]
        [TestCase(100, 0.7, 1.3, 0.25, 1.25)]
        public void AtTheThreeAnchors_MatchesTheSpecTable(double score, double arrival, double patience, double bonus, double potion)
        {
            var effect = At(score);

            Assert.AreEqual(arrival, effect.ArrivalInterval, 1e-6, "khách đến");
            Assert.AreEqual(patience, effect.Patience, 1e-6, "kiên nhẫn");
            Assert.AreEqual(bonus, effect.CoinBonus, 1e-6, "bonus Coin");
            Assert.AreEqual(potion, effect.PotionChance, 1e-6, "thuốc EXP");
        }

        [Test]
        public void BetweenAnchors_InterpolatesEachSegmentSeparately()
        {
            // Đoạn 0–50 và 50–100 có độ dốc khác nhau: 25 và 75 là trung điểm của từng đoạn.
            var low = At(25);
            Assert.AreEqual(1.2, low.ArrivalInterval, 1e-6);
            Assert.AreEqual(0.85, low.Patience, 1e-6);
            Assert.AreEqual(0.05, low.CoinBonus, 1e-6);
            Assert.AreEqual(1.05, low.PotionChance, 1e-6);

            var high = At(75);
            Assert.AreEqual(0.85, high.ArrivalInterval, 1e-6);
            Assert.AreEqual(1.15, high.Patience, 1e-6);
            Assert.AreEqual(0.175, high.CoinBonus, 1e-6);
            Assert.AreEqual(1.175, high.PotionChance, 1e-6);
        }

        [Test]
        public void OutsideTheRange_IsClamped()
        {
            Assert.AreEqual(At(0).ArrivalInterval, At(-30).ArrivalInterval, 1e-9);
            Assert.AreEqual(At(100).Patience, At(250).Patience, 1e-9);
            Assert.AreEqual(At(100).CoinBonus, At(100.0001).CoinBonus, 1e-9);
        }

        [Test]
        public void NoTiers_IsNeutral()
        {
            var effect = QualityEffect.At(new QualityTier[0], 80);

            Assert.AreEqual(1, effect.ArrivalInterval);
            Assert.AreEqual(1, effect.Patience);
            Assert.AreEqual(0, effect.CoinBonus);
            Assert.AreEqual(1, effect.PotionChance);
        }

        [Test]
        public void MoreThanThreeTiers_AreSupported()
        {
            var tiers = new[] { RestaurantTestData.Tier(0, 2f), RestaurantTestData.Tier(20, 1f), RestaurantTestData.Tier(100, 0.5f) };

            Assert.AreEqual(1.5, QualityEffect.At(tiers, 10).ArrivalInterval, 1e-6);
            Assert.AreEqual(0.75, QualityEffect.At(tiers, 60).ArrivalInterval, 1e-6);
        }
    }
}
