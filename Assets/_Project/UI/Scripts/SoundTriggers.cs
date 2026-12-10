using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // MỘT chỗ nối sự kiện service → cue (spec mục 2). Service không biết audio; thêm/bỏ âm chỉ sửa file này.
    // Chưa nối (không có sự kiện riêng, 🔨 kiểm): customer_arrive, quality_star, furniture_* (Changed gộp mua/đặt/nhấc),
    // reward_claim (Changed của Mission/Mail/Gift bắn cả lúc không nhận), affinity_up bắt ở MiniGameFrame, tab_switch/popup_*.
    public static class SoundTriggers
    {
        public static void Attach(ISoundPlayer sound, RestaurantService restaurant, PlayerLevelService level)
        {
            restaurant.Simulation.CustomerPaid += (_, _) => sound.Play(SoundCue.CoinPay);
            // Tỉ lệ chờ/kiên nhẫn: dưới 1 là khách ăn kịp (khen), từ 1 là bỏ đi (chê).
            restaurant.Simulation.ServeRated += ratio => sound.Play(ratio < 1.0 ? SoundCue.ServeGood : SoundCue.ServeBad);
            if (restaurant.Iconic != null)
            {
                restaurant.Iconic.GuestArrived += _ => sound.Play(SoundCue.IconicArrive);
                restaurant.Iconic.GuestLeft += _ => sound.Play(SoundCue.IconicLeave);
            }

            if (restaurant.Events != null) restaurant.Events.Opened += () => sound.Play(SoundCue.EventGuest);
            if (restaurant.Affinity != null) restaurant.Affinity.StoryOpened += _ => sound.Play(SoundCue.StoryUnlock);
            restaurant.Upgrades.Changed += () => sound.Play(SoundCue.UpgradeBuy);
            if (restaurant.Weather != null)
            {
                var raining = false;
                restaurant.Weather.Changed += () =>
                {
                    var now = restaurant.Weather.IsRaining;
                    if (now == raining) return;
                    raining = now;
                    if (now) sound.Play(SoundCue.RainLoop); else sound.StopLoop(SoundCue.RainLoop);
                };
            }

            if (level != null)
            {
                var last = level.Level;
                level.Changed += () =>
                {
                    var now = level.Level;
                    if (now > last) sound.Play(SoundCue.LevelUp);
                    last = now;
                };
            }
        }
    }
}
