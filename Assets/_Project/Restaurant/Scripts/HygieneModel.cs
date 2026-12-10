using System;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    // Độ bẩn quán (spec redesign 4.4): tăng khi khách rời bàn, giảm đều theo nội thất dọn dẹp, kẹp 0..100.
    // Không giữ trạng thái: đọc/ghi PlayerSave.RestaurantDirt (D-005). Tắt app thì không ai gọi Tick nên D đứng yên.
    public sealed class HygieneModel
    {
        public const double Max = 100;

        private readonly PlayerSave _save;
        private readonly RestaurantConfig _config;

        public HygieneModel(PlayerSave save, RestaurantConfig config)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public double Dirt => Math.Clamp((double)_save.RestaurantDirt, 0.0, Max);
        // Điểm của mục Vệ sinh.
        public double Score => Max - Dirt;

        // badWeatherScore: điểm mục Thời tiết xấu; đủ ngưỡng thì khăn/chậu rửa chân chặn phần bẩn do mưa.
        public void CustomerLeft(bool raining, double badWeatherScore)
        {
            var add = (double)_config.DirtPerCustomer;
            if (raining && badWeatherScore < _config.RainShieldScore) add += _config.DirtPerRainyCustomer;
            Set(Dirt + add);
        }

        // Cộng (+) hoặc trừ (−) độ bẩn ngay, kẹp 0..100 (khách sự kiện).
        public void Add(double amount) => Set(Dirt + amount);

        // cleaningPerSecond: Σ dọn của nội thất đang đặt.
        public void Tick(double seconds, double cleaningPerSecond)
        {
            if (seconds <= 0.0 || cleaningPerSecond <= 0.0) return;
            Set(Dirt - cleaningPerSecond * seconds);
        }

        private void Set(double value) => _save.RestaurantDirt = (float)Math.Clamp(value, 0.0, Max);
    }
}
