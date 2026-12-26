#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Luật quán + farm (spec Quán 3.1, 3.2). Settle là chỗ duy nhất tính thời gian đã trôi: gọi nó trước mọi hàm khác ở đây với cùng nowUtc.
    // Từ chối luôn đứng trước bước đổi đầu tiên.
    public static class CafeRules
    {
        public const string FishPondId = "building_fish_pond";
        // Khoá chữ nguồn của thư món thừa (máy dựng tiêu đề).
        public const string MailSourceLeftover = "mail.source.leftover";

        // Thứ tự cố định: việc xây/nâng → sang ngày → mẻ xong ra quầy. Gọi lại cùng giờ, hoặc giờ lùi, thì không đổi gì.
        public static void Settle(ServerState s, GameData d, DateTime nowUtc, Func<string> newId)
        {
            var cafe = s.Cafe;
            foreach (var b in cafe.Buildings)
                if (b.JobTargetLevel > 0 && nowUtc.Ticks >= b.JobEndUtcTicks) FinishJob(b, b.JobEndUtcTicks);

            while (cafe.CookSlots.Count < d.Cafe.CookSlots) cafe.CookSlots.Add(new CookSlot());
            var today = MissionRules.DayIndex(nowUtc);
            if (today > cafe.DishDay)
            {
                MailLeftovers(s, d, nowUtc, newId);
                cafe.DishDay = today;
            }

            if (today > cafe.FishDay)
            {
                cafe.FishDay = today;
                cafe.FishUsed = 0;
            }

            ServeFinished(s, d, nowUtc);
        }

        static void FinishJob(BuildingState b, long endTicks)
        {
            b.Level = b.JobTargetLevel;
            b.JobTargetLevel = 0;
            b.JobEndUtcTicks = 0;
            // Sản lượng tính từ lúc xong việc, không phải lúc mở game.
            b.AnchorUtcTicks = endTicks;
        }

        // Món thuộc đúng một ngày: quầy, mẻ chờ và mẻ đang nấu của ngày cũ thành một thư.
        static void MailLeftovers(ServerState s, GameData d, DateTime nowUtc, Func<string> newId)
        {
            var dishes = new List<ItemCount>(s.Cafe.Counter);
            foreach (var slot in s.Cafe.CookSlots)
            {
                if (slot.DishId != "") InventoryRules.Merge(dishes, slot.DishId, slot.Count);
                Clear(slot);
            }

            s.Cafe.Counter.Clear();
            long coin = 0;
            foreach (var line in dishes) coin += line.Count * PriceOf(d, line.Id);
            coin = coin * d.Cafe.LeftoverPercent / 100;
            if (coin <= 0) return;
            s.RewardMails.Add(new RewardMail
            {
                Id = newId(), SourceKey = MailSourceLeftover, CreatedUtcTicks = nowUtc.Ticks, Coin = coin, Dishes = dishes,
            });
        }

        // Mẻ xong ra quầy, xong trước ra trước; quầy đầy thì phần còn lại giữ chỗ nấu.
        static void ServeFinished(ServerState s, GameData d, DateTime nowUtc)
        {
            var kitchen = KitchenLevel(s, d);
            if (kitchen == null) return;
            long free = kitchen.CounterCap;
            foreach (var line in s.Cafe.Counter) free -= line.Count;

            while (free > 0)
            {
                CookSlot next = null;
                foreach (var slot in s.Cafe.CookSlots)
                    if (slot.DishId != "" && slot.EndUtcTicks <= nowUtc.Ticks && (next == null || slot.EndUtcTicks < next.EndUtcTicks)) next = slot;
                if (next == null) return;

                var moved = (int)Math.Min(next.Count, free);
                InventoryRules.Merge(s.Cafe.Counter, next.DishId, moved);
                free -= moved;
                next.Count -= moved;
                if (next.Count <= 0) Clear(next);
            }
        }

        static void Clear(CookSlot slot)
        {
            slot.DishId = "";
            slot.Count = 0;
            slot.EndUtcTicks = 0;
        }

        // ---- Công trình ----

        // Số nguyên liệu đang chờ thu. Đang xây hoặc nâng thì không cho sản lượng.
        public static long Ready(BuildingState b, BuildingData d, DateTime nowUtc)
        {
            var level = LevelData(d, b.Level);
            if (level == null || level.SecondsPerUnit <= 0) return 0;
            return Math.Min(level.Capacity, b.Stored + UnitsSince(b, level, nowUtc));
        }

        // Giờ lùi thì coi như chưa trôi.
        static long UnitsSince(BuildingState b, BuildingLevelData level, DateTime nowUtc) =>
            b.JobTargetLevel > 0 ? 0 : Math.Max(0, nowUtc.Ticks - b.AnchorUtcTicks) / (level.SecondsPerUnit * TimeSpan.TicksPerSecond);

        public static CommandCode Build(ServerState s, GameData d, DateTime nowUtc, string id)
        {
            var data = Data(d, id);
            if (data == null || data.Levels.Count == 0 || State(s, id) != null) return CommandCode.Invalid;
            var code = CheckCost(s, d, data.Levels[0]);
            if (code != CommandCode.Ok) return code;

            var b = new BuildingState { Id = id };
            s.Cafe.Buildings.Add(b);
            StartJob(s, b, data.Levels[0], 1, nowUtc);
            return CommandCode.Ok;
        }

        // Thu phần đang có trước; kho không đủ chỗ cho cả phần đó thì không nâng (spec 3.1).
        public static CommandCode Upgrade(ServerState s, GameData d, DateTime nowUtc, string id, int targetLevel)
        {
            var code = CheckUpgrade(s, d, nowUtc, id, targetLevel);
            if (code != CommandCode.Ok) return code;

            var data = Data(d, id);
            var b = State(s, id);
            InventoryRules.Add(s, data.ItemId, Ready(b, data, nowUtc));
            b.Stored = 0;
            StartJob(s, b, LevelData(data, targetLevel), targetLevel, nowUtc);
            return CommandCode.Ok;
        }

        static CommandCode CheckUpgrade(ServerState s, GameData d, DateTime nowUtc, string id, int targetLevel)
        {
            var data = Data(d, id);
            var b = State(s, id);
            if (data == null || b == null) return CommandCode.Invalid;
            if (b.JobTargetLevel > 0) return CommandCode.Busy;
            if (targetLevel != b.Level + 1) return CommandCode.Invalid;
            var level = LevelData(data, targetLevel);
            if (level == null) return CommandCode.MaxLevel;
            if (data.Kind == (int)BuildingKind.Kitchen && s.Cafe.CookSlots.Exists(k => k.DishId != "")) return CommandCode.Busy;
            var code = CheckCost(s, d, level);
            if (code != CommandCode.Ok) return code;
            return Ready(b, data, nowUtc) > InventoryRules.RoomFor(s, d, data.ItemId) ? CommandCode.InventoryFull : CommandCode.Ok;
        }

        // Có công trình nào xây hoặc nâng được ngay không; chỉ hỏi, không đổi gì (chấm đỏ nút Xây).
        public static bool CanStartAny(ServerState s, GameData d, DateTime nowUtc)
        {
            foreach (var data in d.Cafe.Buildings)
            {
                var b = State(s, data.Id);
                var code = b != null ? CheckUpgrade(s, d, nowUtc, data.Id, b.Level + 1)
                    : data.Levels.Count > 0 ? CheckCost(s, d, data.Levels[0]) : CommandCode.Invalid;
                if (code == CommandCode.Ok) return true;
            }

            return false;
        }

        // Trả đúng giá thật; giá thật cao hơn giá người chơi đã xác nhận thì từ chối.
        public static CommandCode SpeedUp(ServerState s, GameData d, DateTime nowUtc, string id, long confirmedGem)
        {
            var b = State(s, id);
            if (b == null) return CommandCode.Invalid;
            if (b.JobTargetLevel == 0) return CommandCode.NothingToClaim;
            var gem = SpeedUpGem(b, d.Cafe, nowUtc);
            if (gem > confirmedGem) return CommandCode.Invalid;
            if (s.Gem < gem) return CommandCode.NotEnoughGem;

            s.Gem -= gem;
            FinishJob(b, nowUtc.Ticks);
            return CommandCode.Ok;
        }

        // Làm tròn lên; 0 khi không có việc.
        public static long SpeedUpGem(BuildingState b, CafeData d, DateTime nowUtc)
        {
            if (b.JobTargetLevel == 0) return 0;
            var step = Math.Max(1, d.SecondsPerGem) * TimeSpan.TicksPerSecond;
            return (Math.Max(0, b.JobEndUtcTicks - nowUtc.Ticks) + step - 1) / step;
        }

        public static CommandCode Collect(ServerState s, GameData d, DateTime nowUtc, string id, out long taken)
        {
            taken = 0;
            var data = Data(d, id);
            var b = State(s, id);
            if (data == null || b == null || data.Kind != (int)BuildingKind.Farm) return CommandCode.Invalid;
            var ready = Ready(b, data, nowUtc);
            if (ready == 0) return CommandCode.NothingToClaim;
            var room = InventoryRules.RoomFor(s, d, data.ItemId);
            if (room == 0) return CommandCode.InventoryFull;

            taken = Math.Min(ready, room);
            InventoryRules.Add(s, data.ItemId, taken);
            var level = LevelData(data, b.Level);
            // Kho đầy là đã ngừng: đếm lại từ bây giờ. Chưa đầy thì giữ phần lẻ của nguyên liệu đang làm dở.
            b.AnchorUtcTicks = ready >= level.Capacity
                ? Math.Max(b.AnchorUtcTicks, nowUtc.Ticks)
                : b.AnchorUtcTicks + UnitsSince(b, level, nowUtc) * level.SecondsPerUnit * TimeSpan.TicksPerSecond;
            b.Stored = ready - taken;
            return CommandCode.Ok;
        }

        static CommandCode CheckCost(ServerState s, GameData d, BuildingLevelData level)
        {
            if (PlayerLevelRules.LevelOf(s.PlayerExp, d.Leveling) < level.PlayerLevel) return CommandCode.NeedPlayerLevel;
            if (s.Coin < level.Coin) return CommandCode.NotEnoughCoin;
            return InventoryRules.Count(s, level.BlueprintId) < level.BlueprintCount ? CommandCode.NotEnoughItems : CommandCode.Ok;
        }

        static void StartJob(ServerState s, BuildingState b, BuildingLevelData level, int targetLevel, DateTime nowUtc)
        {
            s.Coin -= level.Coin;
            InventoryRules.TryRemove(s, level.BlueprintId, level.BlueprintCount);
            b.JobTargetLevel = targetLevel;
            b.JobEndUtcTicks = nowUtc.Ticks + level.Seconds * TimeSpan.TicksPerSecond;
        }

        // ---- Bếp và quầy ----

        public static CommandCode Cook(ServerState s, GameData d, DateTime nowUtc, int slot, string dishId, int count)
        {
            var dish = string.IsNullOrEmpty(dishId) ? null : d.Cafe.Dishes.Find(x => x.Id == dishId);
            if (dish == null || slot < 0 || slot >= d.Cafe.CookSlots || count < 1) return CommandCode.Invalid;
            if (dish.Trend && !FeatureRules.IsOpen(d, s, FeatureRules.Trend)) return CommandCode.Locked;
            var kitchen = d.Cafe.Buildings.Find(b => b.Kind == (int)BuildingKind.Kitchen);
            var state = kitchen == null ? null : State(s, kitchen.Id);
            if (state == null) return CommandCode.Locked;
            if (state.JobTargetLevel > 0 || s.Cafe.CookSlots[slot].DishId != "") return CommandCode.Busy;
            if (count > LevelData(kitchen, state.Level).Portions) return CommandCode.Invalid;
            if (!MenuRules.HotDishes(d.Cafe, s.Cafe.DishDay).Contains(dishId)) return CommandCode.NotInWindow;
            foreach (var line in dish.Ingredients)
                if (InventoryRules.Count(s, line.Id) < line.Count * count) return CommandCode.NotEnoughItems;

            foreach (var line in dish.Ingredients) InventoryRules.TryRemove(s, line.Id, line.Count * count);
            var target = s.Cafe.CookSlots[slot];
            target.DishId = dishId;
            target.Count = count;
            target.EndUtcTicks = nowUtc.Ticks + (s.Cafe.CookedEver ? d.Cafe.CookSeconds : d.Cafe.FirstCookSeconds) * TimeSpan.TicksPerSecond;
            s.Cafe.CookedEver = true;
            return CommandCode.Ok;
        }

        // Trả Coin đã cộng: chỉ cho món có thật, giá server. Bán ra chỗ trống thì mẻ chờ ra quầy, nên lặp tới khi không bán thêm được.
        public static long Sell(ServerState s, GameData d, DateTime nowUtc, IReadOnlyList<ItemCount> sold)
        {
            if (sold == null) return 0;
            var left = new List<ItemCount>();
            foreach (var line in sold)
                if (s.Cafe.Counter.Exists(x => x.Id == line.Id) || s.Cafe.CookSlots.Exists(k => k.DishId != "" && k.DishId == line.Id))
                    InventoryRules.Merge(left, line.Id, Math.Min(line.Count, int.MaxValue)); // cộng dồn không tràn số

            long coin = 0;
            bool again;
            do
            {
                again = false;
                for (var i = 0; i < left.Count; i++)
                {
                    var at = s.Cafe.Counter.FindIndex(x => x.Id == left[i].Id);
                    if (at < 0 || left[i].Count <= 0) continue;
                    var stock = s.Cafe.Counter[at];
                    var n = Math.Min(left[i].Count, stock.Count);
                    if (n == stock.Count) s.Cafe.Counter.RemoveAt(at);
                    else s.Cafe.Counter[at] = new ItemCount(stock.Id, stock.Count - n);
                    left[i] = new ItemCount(stock.Id, left[i].Count - n);
                    coin += n * PriceOf(d, stock.Id);
                    again = true;
                }

                ServeFinished(s, d, nowUtc);
            }
            while (again);

            s.Coin += coin;
            return coin;
        }

        // ---- Tầng ----

        // floor tính từ 1 (tầng 1 có sẵn); mở lần lượt.
        public static CommandCode UnlockFloor(ServerState s, GameData d, int floor)
        {
            var index = floor - 2;
            if (index < 0 || index >= d.Cafe.FloorCoinCosts.Count || index > s.Cafe.UnlockedFloors) return CommandCode.Invalid;
            if (!FeatureRules.IsOpen(d, s, FeatureRules.Floor2)) return CommandCode.Locked;
            if (index < s.Cafe.UnlockedFloors) return CommandCode.AlreadyClaimed;
            if (s.Coin < d.Cafe.FloorCoinCosts[index]) return CommandCode.NotEnoughCoin;

            s.Coin -= d.Cafe.FloorCoinCosts[index];
            s.Cafe.UnlockedFloors++;
            return CommandCode.Ok;
        }

        // ---- Dev ----

        // Như đã trôi thêm bấy nhiêu giây: lùi mọi mốc thay vì đẩy giờ server. Gọi Settle sau đó.
        internal static void SkipTime(ServerState s, DateTime nowUtc, int seconds)
        {
            var ticks = seconds * TimeSpan.TicksPerSecond;
            foreach (var b in s.Cafe.Buildings)
            {
                b.AnchorUtcTicks -= ticks;
                if (b.JobTargetLevel > 0) b.JobEndUtcTicks -= ticks;
            }

            foreach (var slot in s.Cafe.CookSlots)
                if (slot.DishId != "") slot.EndUtcTicks -= ticks;
            var days = MissionRules.DayIndex(nowUtc.AddTicks(ticks)) - MissionRules.DayIndex(nowUtc);
            s.Cafe.DishDay -= days;
            s.Cafe.FishDay -= days;
        }

        // ---- Tra cứu ----

        static BuildingData Data(GameData d, string id) => string.IsNullOrEmpty(id) ? null : d.Cafe.Buildings.Find(b => b.Id == id);

        internal static BuildingState State(ServerState s, string id) => s.Cafe.Buildings.Find(b => b.Id == id);

        static BuildingLevelData LevelData(BuildingData d, int level) => level < 1 || level > d.Levels.Count ? null : d.Levels[level - 1];

        // Cấp Bếp đang dùng (đang nâng vẫn là cấp cũ); null khi chưa có Bếp.
        static BuildingLevelData KitchenLevel(ServerState s, GameData d)
        {
            var kitchen = d.Cafe.Buildings.Find(b => b.Kind == (int)BuildingKind.Kitchen);
            var state = kitchen == null ? null : State(s, kitchen.Id);
            return state == null ? null : LevelData(kitchen, state.Level);
        }

        static long PriceOf(GameData d, string dishId) => d.Cafe.Dishes.Find(x => x.Id == dishId)?.Price ?? 0;
    }
}
