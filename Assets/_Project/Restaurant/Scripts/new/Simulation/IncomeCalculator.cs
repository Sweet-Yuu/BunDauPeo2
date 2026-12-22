using System;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    public readonly struct IncomeEstimate
    {
        public IncomeEstimate(double coinsPerSecond)
        {
            CoinsPerSecond = coinsPerSecond;
        }

        public double CoinsPerSecond { get; }
    }

    // Cận trên của mô phỏng (spec 4.2): người nhanh nhất mỗi vai, không tính khách hết kiên nhẫn hay ngẫu nhiên.
    public static class IncomeCalculator
    {
        // effect: hệ số khách đến theo điểm chất lượng (null = trung tính). Bonus Coin và kiên nhẫn không tính: AFK là cận dưới của chơi thật.
        public static IncomeEstimate Estimate(RestaurantConfig config, RestaurantProfile profile, QualityEffect? effect = null)
        {
            var roles = new[] { StationRole.Cook, StationRole.Server, StationRole.Cashier };
            // Trạm trống đã có "người" tốc độ gốc trong profile.Workers, nên không còn nhánh dừng.
            var totalPrice = 0.0;
            var totalCook = 0.0;
            var menu = Math.Clamp(profile.MenuDishes, 1, config.Dishes.Count);
            for (var d = 0; d < menu; d++)
            {
                totalPrice += config.Dishes[d].BasePrice;
                totalCook += config.Dishes[d].CookSeconds;
            }

            var baseTimes = new[]
            {
                totalCook / menu * profile.TimeMultiplier(StationRole.Cook),
                config.ServeSeconds * profile.TimeMultiplier(StationRole.Server),
                config.CashierSeconds * profile.TimeMultiplier(StationRole.Cashier),
            };

            var throughput = 1.0 / (config.BaseArrivalInterval * profile.ArrivalIntervalMultiplier * (effect ?? QualityEffect.Neutral).ArrivalInterval);
            var tableCycle = (double)config.EatSeconds;
            for (var i = 0; i < roles.Length; i++)
            {
                var capacity = 0.0;
                var fastest = int.MinValue;
                foreach (var worker in profile.Workers(roles[i]))
                {
                    capacity += (100.0 + worker.Stat) / (100.0 * baseTimes[i]);
                    fastest = Math.Max(fastest, worker.Stat);
                }

                throughput = Math.Min(throughput, capacity);
                tableCycle += baseTimes[i] * 100.0 / (100.0 + fastest);
            }

            throughput = Math.Min(throughput, profile.Tables / tableCycle);

            var weights = 0.0;
            var weightedPay = 0.0;
            foreach (var customer in config.Customers)
            {
                weights += customer.SpawnWeight;
                weightedPay += customer.SpawnWeight * customer.PayMultiplier;
            }

            var moneyPerCustomer = totalPrice / menu * (weightedPay / weights) * profile.PriceMultiplier;
            return new IncomeEstimate(throughput * moneyPerCustomer);
        }
    }
}
