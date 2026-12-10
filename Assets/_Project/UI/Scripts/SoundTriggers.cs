using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // MỘT chỗ nối sự kiện service → cue (spec mục 2). Service không biết audio; thêm/bỏ âm chỉ sửa file này.
    // Cue không qua đây: affinity_up (MiniGameFrame), mini game (MiniGameCues ở từng màn), ui_*/tab_switch (SoundRoute), popup_* (PopupSound),
    // afk_report (AfkPopup), notify_new (NotifyView), hit_heavy/boss_roar (BattleView).
    public static class SoundTriggers
    {
        public static void Attach(ISoundPlayer sound, RestaurantService restaurant, PlayerLevelService level)
        {
            restaurant.Simulation.CustomerPaid += (_, _) => sound.Play(SoundCue.CoinPay);
            restaurant.Simulation.CustomerArrived += () => sound.Play(SoundCue.CustomerArrive);
            // Sao chất lượng: chỉ khi số sao thật sự tăng (ProfileChanged và Changed của nội thất bắn cả khi không đổi).
            var stars = restaurant.Quality.Stars;
            void CheckStars()
            {
                var now = restaurant.Quality.Stars;
                if (now > stars) sound.Play(SoundCue.QualityStar);
                stars = now;
            }

            restaurant.ProfileChanged += CheckStars;
            restaurant.Upgrades.Changed += CheckStars;
            if (restaurant.Furniture != null)
            {
                restaurant.Furniture.Changed += CheckStars;
                restaurant.Furniture.Acted += action => sound.Play(action switch
                {
                    FurnitureAction.Bought => SoundCue.FurnitureBuy,
                    FurnitureAction.Placed => SoundCue.FurniturePlace,
                    _ => SoundCue.FurniturePickup,
                });
            }

            if (ServiceLocator.TryGet<MissionService>(out var missions)) missions.Claimed += () => sound.Play(SoundCue.RewardClaim);
            if (ServiceLocator.TryGet<GiftService>(out var gifts)) gifts.Claimed += () => sound.Play(SoundCue.RewardClaim);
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
