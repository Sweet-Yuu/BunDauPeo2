#nullable disable
using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Tests
{
    // Số liệu quán đúng spec Quán mục 3. Không dùng Unity hay NUnit: BunDauPeoServer.Tests biên dịch chung file này.
    public static class CafeTestData
    {
        public const string Kitchen = "building_kitchen", Pond = CafeRules.FishPondId, MilkFarm = "building_milk_farm", TeaGarden = "building_tea_garden";
        public const string Fish = "item_fish", Milk = "item_milk", Tea = "item_tea", Matcha = "item_rare_01", Caviar = "item_rare_02";
        public const string Blueprint2 = "item_blueprint_2", Blueprint3 = "item_blueprint_3", Ticket = "item_sweep_ticket";
        public const string Silver = "item_catch_silver", Perch = "item_catch_perch", Koi = "item_catch_koi", Puffer = "item_catch_puffer", Gold = "item_catch_gold";
        public const string MilkTea = "dish_milk_tea", FishSoup = "dish_fish_soup", TeaFish = "dish_tea_fish";
        public const string MatchaLatte = "dish_matcha_latte", CaviarSushi = "dish_caviar_sushi", MatchaCream = "dish_matcha_cream";
        public const string Guest = "guest_01";

        public static GameData Data()
        {
            var data = new GameData
            {
                IngredientCap = 300,
                Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
                Leveling = new LevelingData { MaxPlayerLevel = 20, LevelUpRewardCoinPerLevel = 200 },
                Items =
                {
                    Item(Fish, ItemGroup.FarmIngredient), Item(Milk, ItemGroup.FarmIngredient), Item(Tea, ItemGroup.FarmIngredient),
                    Item(Matcha, ItemGroup.RareIngredient, ItemRarity.Rare), Item(Caviar, ItemGroup.RareIngredient, ItemRarity.Rare),
                    Item(Blueprint2, ItemGroup.Blueprint), Item(Blueprint3, ItemGroup.Blueprint), Item(Ticket, ItemGroup.SweepTicket),
                    Item(Silver, ItemGroup.Fish), Item(Perch, ItemGroup.Fish), Item(Koi, ItemGroup.Fish, ItemRarity.Rare),
                    Item(Puffer, ItemGroup.Fish, ItemRarity.Rare), Item(Gold, ItemGroup.Fish, ItemRarity.Legendary),
                },
            };
            for (var level = 1; level < data.Leveling.MaxPlayerLevel; level++) data.Leveling.ExpToNext.Add(100 + 20 * level);
            // FirstCookSeconds bằng mẻ thường: test nấu nướng không phụ thuộc mẻ đầu; CafeFirstTimeTests tự đặt 10.
            data.Cafe = new CafeData
            {
                SecondsPerGem = 180, LeftoverPercent = 70, CookSlots = 3, CookSeconds = 1800, FirstCookSeconds = 1800, HotCommons = 2, HotTrends = 1,
                FishTurnsPerDay = 5, HotFishMultiplier = 3, FishWeights = new[] { 65, 28, 7 }, FloorCoinCosts = { 10_000 },
                Buildings =
                {
                    new BuildingData
                    {
                        Id = Kitchen, Kind = (int)BuildingKind.Kitchen,
                        Levels =
                        {
                            new BuildingLevelData { PlayerLevel = 1, Seconds = 30, Portions = 10, CounterCap = 40 },
                            new BuildingLevelData { PlayerLevel = 12, Coin = 3000, BlueprintId = Blueprint2, BlueprintCount = 1, Seconds = 14_400, Portions = 15, CounterCap = 60 },
                            new BuildingLevelData { PlayerLevel = 17, Coin = 6000, BlueprintId = Blueprint3, BlueprintCount = 2, Seconds = 28_800, Portions = 20, CounterCap = 80 },
                        },
                    },
                    Farm(Pond, Fish, 1, 0, 60, 9, 14), Farm(MilkFarm, Milk, 1, 0, 60, 10, 15), Farm(TeaGarden, Tea, 2, 200, 300, 11, 16),
                },
                Dishes =
                {
                    Dish(MilkTea, false, Milk, Tea), Dish(FishSoup, false, Fish, Milk), Dish(TeaFish, false, Fish, Tea),
                    Dish(MatchaLatte, true, Milk, Matcha), Dish(CaviarSushi, true, Fish, Caviar), Dish(MatchaCream, true, Tea, Matcha),
                },
                Fish =
                {
                    new FishData { ItemId = Silver, SellCoin = 20 }, new FishData { ItemId = Perch, SellCoin = 20 },
                    new FishData { ItemId = Koi, SellCoin = 60 }, new FishData { ItemId = Puffer, SellCoin = 60 }, new FishData { ItemId = Gold },
                },
                Guests = { new GuestData { Id = Guest, PlayerLevel = 5, Hidden = DeliverQuest(Gold, 1) } },
            };
            for (var i = 0; i < 5; i++) data.Cafe.Guests[0].Quests.Add(DeliverQuest(Milk, 10));
            return data;
        }

        public static QuestData DeliverQuest(string itemId, long count) => new QuestData
        {
            Kind = (int)QuestKind.Deliver, Needs = { new ItemCount(itemId, count) }, RewardGem = 100, RewardItems = { new ItemCount(Ticket, 3) },
        };

        public static QuestData BattleQuest(string stageId) => new QuestData { Kind = (int)QuestKind.Battle, StageId = stageId, RewardGem = 100 };

        static ItemData Item(string id, ItemGroup group, ItemRarity rarity = ItemRarity.Common) =>
            new ItemData { Id = id, Group = (int)group, Rarity = (int)rarity };

        static DishData Dish(string id, bool trend, string a, string b) =>
            new DishData { Id = id, Trend = trend, Price = trend ? 60 : 30, Ingredients = { new ItemCount(a, 1), new ItemCount(b, 1) } };

        static BuildingData Farm(string id, string item, int playerLevel, long coin, int seconds, int level2, int level3) => new BuildingData
        {
            Id = id, Kind = (int)BuildingKind.Farm, ItemId = item,
            Levels =
            {
                new BuildingLevelData { PlayerLevel = playerLevel, Coin = coin, Seconds = seconds, SecondsPerUnit = 720, Capacity = 20 },
                new BuildingLevelData { PlayerLevel = level2, Coin = 2000, BlueprintId = Blueprint2, BlueprintCount = 1, Seconds = 14_400, SecondsPerUnit = 480, Capacity = 30 },
                new BuildingLevelData { PlayerLevel = level3, Coin = 4000, BlueprintId = Blueprint3, BlueprintCount = 2, Seconds = 28_800, SecondsPerUnit = 360, Capacity = 40 },
            },
        };

        public static ServerState State(int playerLevel = 1, long coin = 0)
        {
            var leveling = Data().Leveling;
            var s = new ServerState { ActiveSessionId = "sess", Coin = coin };
            for (var level = 1; level < playerLevel; level++) s.PlayerExp += leveling.ExpToNext[level - 1];
            return s;
        }

        // Mẫu JSON của CafeState: JsonUtility (game) và Newtonsoft (Cloud Code) đều phải cho đúng chuỗi này.
        public static CafeState SampleCafe() => new CafeState
        {
            Buildings = { new BuildingState { Id = Pond, Level = 1, AnchorUtcTicks = 638_700_000_000_000_123, Stored = 3, JobTargetLevel = 2, JobEndUtcTicks = 13 } },
            CookSlots = { new CookSlot { DishId = MilkTea, Count = 10, EndUtcTicks = 14 } },
            Counter = { new ItemCount(MatchaLatte, 5) },
            DishDay = 740_001, FishDay = 740_002, FishUsed = 2, FishTicket = "f", FishItemId = Koi,
            Guests = { new GuestProgress { GuestId = Guest, QuestsDone = 5, HiddenDone = true } },
            UnlockedFloors = 1, CookedEver = true, FishedEver = true,
        };

        public const string SampleCafeJson =
            "{\"Buildings\":[{\"Id\":\"building_fish_pond\",\"Level\":1,\"AnchorUtcTicks\":638700000000000123,\"Stored\":3,\"JobTargetLevel\":2,\"JobEndUtcTicks\":13}],"
            + "\"CookSlots\":[{\"DishId\":\"dish_milk_tea\",\"Count\":10,\"EndUtcTicks\":14}],\"Counter\":[{\"Id\":\"dish_matcha_latte\",\"Count\":5}],"
            + "\"DishDay\":740001,\"FishDay\":740002,\"FishUsed\":2,\"FishTicket\":\"f\",\"FishItemId\":\"item_catch_koi\","
            + "\"Guests\":[{\"GuestId\":\"guest_01\",\"QuestsDone\":5,\"HiddenDone\":true}],\"UnlockedFloors\":1,\"CookedEver\":true,\"FishedEver\":true}";

        // Giờ Việt Nam; ngày 0 = 2026-12-24.
        public static DateTime At(int day, int hour, int minute) =>
            new DateTime(2026, 12, 24, 0, 0, 0, DateTimeKind.Utc).AddDays(day).AddHours(hour - MissionRules.DayOffsetHours).AddMinutes(minute);

        // Ngày đầu tiên (từ ngày 0) mà mọi món nêu ra đều hot.
        public static int DayWithHot(GameData data, params string[] dishes)
        {
            for (var day = 0; day < 100; day++)
            {
                var hot = MenuRules.HotDishes(data.Cafe, MissionRules.DayIndex(At(day, 12, 0)));
                if (Array.TrueForAll(dishes, hot.Contains)) return day;
            }

            throw new InvalidOperationException("no day has these dishes together");
        }

        // Công trình đã xong ở một cấp, bắt đầu cho sản lượng từ lúc since.
        public static BuildingState AddBuilding(ServerState s, string id, int level, DateTime since)
        {
            var b = new BuildingState { Id = id, Level = level, AnchorUtcTicks = since.Ticks };
            s.Cafe.Buildings.Add(b);
            return b;
        }

        public static void Give(ServerState s, string itemId, long count)
        {
            count += InventoryRules.Count(s, itemId);
            s.Items.RemoveAll(e => e.Id == itemId);
            s.Items.Add(new ItemCount(itemId, count));
        }
    }
}
