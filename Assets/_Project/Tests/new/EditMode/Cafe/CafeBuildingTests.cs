using System;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Xây, nâng, tăng tốc, thu (spec Quán 3.1). Luật chạy trên state đã Settle như ServerHandlers.Cafe.
    public class CafeBuildingTests
    {
        private GameData _data;
        private ServerState _s;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State();
        }

        private void Settle(DateTime now) => CafeRules.Settle(_s, _data, now, () => "mail");

        private BuildingState Get(string id) => _s.Cafe.Buildings.Find(b => b.Id == id);

        private long Ready(string id, DateTime now) => CafeRules.Ready(Get(id), _data.Cafe.Buildings.Find(b => b.Id == id), now);

        private CommandCode Build(string id, DateTime now)
        {
            Settle(now);
            return CafeRules.Build(_s, _data, now, id);
        }

        private CommandCode Upgrade(string id, int target, DateTime now)
        {
            Settle(now);
            return CafeRules.Upgrade(_s, _data, now, id, target);
        }

        private CommandCode Collect(string id, DateTime now, out long taken)
        {
            Settle(now);
            return CafeRules.Collect(_s, _data, now, id, out taken);
        }

        private CommandCode SpeedUp(string id, long confirmed, DateTime now)
        {
            Settle(now);
            return CafeRules.SpeedUp(_s, _data, now, id, confirmed);
        }

        // Từ chối thì state y nguyên.
        private void AssertRejected(CommandCode expected, Func<CommandCode> run, DateTime now, string label = "")
        {
            Settle(now);
            var before = JsonUtility.ToJson(_s);
            Assert.AreEqual(expected, run(), label);
            Assert.AreEqual(before, JsonUtility.ToJson(_s), label + ": the state is untouched");
        }

        // ---- Xây ----

        [Test]
        public void Build_Kitchen_Free_ReadyAfter30s()
        {
            var start = At(0, 9, 0);
            Assert.AreEqual(CommandCode.Ok, Build(Kitchen, start));
            Assert.AreEqual((0L, 0, 1), (_s.Coin, Get(Kitchen).Level, Get(Kitchen).JobTargetLevel));

            Settle(start.AddSeconds(29));
            Assert.AreEqual(0, Get(Kitchen).Level, "one second early");
            Settle(start.AddSeconds(30));
            Assert.AreEqual((1, 0, 0L), (Get(Kitchen).Level, Get(Kitchen).JobTargetLevel, Get(Kitchen).JobEndUtcTicks));
        }

        [Test]
        public void Build_TeaGarden_NeedsLevel2_Costs200()
        {
            var now = At(0, 9, 0);
            _s = State(1, 1000);
            AssertRejected(CommandCode.NeedPlayerLevel, () => CafeRules.Build(_s, _data, now, TeaGarden), now);
            _s = State(2, 199);
            AssertRejected(CommandCode.NotEnoughCoin, () => CafeRules.Build(_s, _data, now, TeaGarden), now);
            _s = State(2, 200);
            Assert.AreEqual(CommandCode.Ok, Build(TeaGarden, now));
            Assert.AreEqual(0, _s.Coin);
            Settle(now.AddMinutes(5));
            Assert.AreEqual(1, Get(TeaGarden).Level);
        }

        [Test]
        public void Build_Twice_Rejected()
        {
            var now = At(0, 9, 0);
            Build(Pond, now);
            AssertRejected(CommandCode.Invalid, () => CafeRules.Build(_s, _data, now, Pond), now, "still building");
            AssertRejected(CommandCode.Invalid, () => CafeRules.Build(_s, _data, now.AddHours(1), Pond), now.AddHours(1), "built");
            foreach (var id in new[] { null, "", "nope" })
                AssertRejected(CommandCode.Invalid, () => CafeRules.Build(_s, _data, now, id), now, "id " + id);
        }

        // ---- Sản lượng và thu ----

        [Test]
        public void Farm_Level1_4Hours_20Units_ThenStops()
        {
            var start = At(0, 8, 0);
            AddBuilding(_s, Pond, 1, start);
            foreach (var (minutes, units) in new[] { (0, 0), (11, 0), (12, 1), (239, 19), (240, 20), (241, 20), (60 * 24 * 30, 20) })
                Assert.AreEqual(units, Ready(Pond, start.AddMinutes(minutes)), minutes + " minutes");
            Get(Pond).Level = 2;
            Assert.AreEqual((29L, 30L), (Ready(Pond, start.AddMinutes(239)), Ready(Pond, start.AddMinutes(240))));
            Get(Pond).Level = 3;
            Assert.AreEqual((39L, 40L), (Ready(Pond, start.AddMinutes(239)), Ready(Pond, start.AddMinutes(240))));
        }

        [Test]
        public void Farm_ProducesFromJobEnd_NotFromOpen()
        {
            var start = At(0, 8, 0);
            Build(MilkFarm, start);
            var open = start.AddMinutes(1 + 239);
            Settle(open);
            Assert.AreEqual(19, Ready(MilkFarm, open));
            Assert.AreEqual(20, Ready(MilkFarm, start.AddMinutes(1 + 240)));
        }

        [Test]
        public void Collect_KeepsRemainderTime()
        {
            var start = At(0, 8, 0);
            AddBuilding(_s, Pond, 1, start);
            Assert.AreEqual(CommandCode.Ok, Collect(Pond, start.AddMinutes(13), out var taken));
            Assert.AreEqual((1L, 1L), (taken, InventoryRules.Count(_s, Fish)));
            Assert.AreEqual((0L, 1L), (Ready(Pond, start.AddMinutes(23)), Ready(Pond, start.AddMinutes(24))));

            // Kho công trình đầy thì đã ngừng: thu xong đếm lại từ lúc thu, không cộng bù giờ đã ngừng.
            var late = start.AddHours(10).AddMinutes(5);
            Collect(Pond, late, out taken);
            Assert.AreEqual(20, taken);
            Assert.AreEqual((0L, 1L), (Ready(Pond, late.AddMinutes(11)), Ready(Pond, late.AddMinutes(12))));
        }

        [Test]
        public void Collect_FullInventory_LeavesRestInBuilding()
        {
            var start = At(0, 8, 0);
            AddBuilding(_s, Pond, 1, start);
            Give(_s, Tea, 295);
            var now = start.AddHours(2).AddMinutes(6);
            Assert.AreEqual(CommandCode.Ok, Collect(Pond, now, out var taken));
            Assert.AreEqual((5L, 5L, 5L), (taken, Ready(Pond, now), Get(Pond).Stored), "10 ready, room for 5");
            Assert.AreEqual((5L, 6L), (Ready(Pond, now.AddMinutes(5)), Ready(Pond, now.AddMinutes(6))), "the half unit is kept too");
            AssertRejected(CommandCode.InventoryFull, () => CafeRules.Collect(_s, _data, now, Pond, out _), now);

            // Phần ở lại vẫn chiếm chỗ: đầy 20 thì ngừng, không mất gì.
            Assert.AreEqual(20, Ready(Pond, now.AddDays(1)));
            _s.Items.Clear();
            Collect(Pond, now.AddDays(1), out taken);
            Assert.AreEqual((20L, 0L), (taken, Ready(Pond, now.AddDays(1))));
        }

        [Test]
        public void Collect_Empty_NothingToClaim()
        {
            var start = At(0, 8, 0);
            AddBuilding(_s, Pond, 1, start);
            AddBuilding(_s, Kitchen, 1, start);
            AssertRejected(CommandCode.NothingToClaim, () => CafeRules.Collect(_s, _data, start.AddMinutes(11), Pond, out _), start.AddMinutes(11));
            AssertRejected(CommandCode.Invalid, () => CafeRules.Collect(_s, _data, start, MilkFarm, out _), start, "not built");
            AssertRejected(CommandCode.Invalid, () => CafeRules.Collect(_s, _data, start, Kitchen, out _), start, "the kitchen makes no item");
        }

        // ---- Nâng ----

        // Đủ mọi thứ để nâng Ao cá cấp 1 lên 2, trừ phần từng test bớt đi.
        private DateTime ReadyToUpgrade(int playerLevel = 9, long coin = 2000, long blueprints = 1)
        {
            var now = At(0, 12, 0);
            _s = State(playerLevel, coin);
            AddBuilding(_s, Pond, 1, now);
            if (blueprints > 0) Give(_s, Blueprint2, blueprints);
            return now;
        }

        [Test]
        public void Upgrade_NeedsPlayerLevel()
        {
            var now = ReadyToUpgrade(playerLevel: 8);
            AssertRejected(CommandCode.NeedPlayerLevel, () => CafeRules.Upgrade(_s, _data, now, Pond, 2), now);
        }

        [Test]
        public void Upgrade_NeedsCoin()
        {
            var now = ReadyToUpgrade(coin: 1999);
            AssertRejected(CommandCode.NotEnoughCoin, () => CafeRules.Upgrade(_s, _data, now, Pond, 2), now);
        }

        [Test]
        public void Upgrade_NeedsBlueprint_Level3NeedsTwo()
        {
            var now = ReadyToUpgrade(blueprints: 0);
            Give(_s, Blueprint3, 5);
            AssertRejected(CommandCode.NotEnoughItems, () => CafeRules.Upgrade(_s, _data, now, Pond, 2), now, "level 3 blueprints do not count");

            now = ReadyToUpgrade(playerLevel: 14, coin: 4000);
            Get(Pond).Level = 2;
            Give(_s, Blueprint3, 1);
            AssertRejected(CommandCode.NotEnoughItems, () => CafeRules.Upgrade(_s, _data, now, Pond, 3), now, "one of two");
            Give(_s, Blueprint3, 1);
            Assert.AreEqual(CommandCode.Ok, Upgrade(Pond, 3, now));
            Assert.AreEqual((0L, 1L), (InventoryRules.Count(_s, Blueprint3), InventoryRules.Count(_s, Blueprint2)));
        }

        [Test]
        public void Upgrade_SpendsAll_Takes4Hours()
        {
            var now = ReadyToUpgrade();
            Assert.AreEqual(CommandCode.Ok, Upgrade(Pond, 2, now));
            Assert.AreEqual((0L, 0L), (_s.Coin, InventoryRules.Count(_s, Blueprint2)));
            Settle(now.AddHours(4).AddSeconds(-1));
            Assert.AreEqual(1, Get(Pond).Level);
            Settle(now.AddHours(4));
            Assert.AreEqual(2, Get(Pond).Level);
        }

        [Test]
        public void Upgrade_WrongTarget_Rejected()
        {
            var now = ReadyToUpgrade();
            foreach (var target in new[] { -1, 0, 1, 3, 4 })
                AssertRejected(CommandCode.Invalid, () => CafeRules.Upgrade(_s, _data, now, Pond, target), now, "target " + target);
            AssertRejected(CommandCode.Invalid, () => CafeRules.Upgrade(_s, _data, now, MilkFarm, 2), now, "not built");
            Get(Pond).Level = 3;
            AssertRejected(CommandCode.MaxLevel, () => CafeRules.Upgrade(_s, _data, now, Pond, 4), now);
        }

        [Test]
        public void Upgrade_CollectsFirst()
        {
            var now = ReadyToUpgrade().AddHours(2);
            Get(Pond).Stored = 3;
            Assert.AreEqual(CommandCode.Ok, Upgrade(Pond, 2, now));
            Assert.AreEqual((13L, 0L), (InventoryRules.Count(_s, Fish), Ready(Pond, now)));
            Settle(now.AddHours(4));
            Assert.AreEqual(0, Ready(Pond, now.AddHours(4)), "what was collected is not in the building any more");
        }

        [Test]
        public void Upgrade_NoRoom_InventoryFull_NothingSpent()
        {
            var now = ReadyToUpgrade().AddHours(2);
            Give(_s, Tea, 291);
            AssertRejected(CommandCode.InventoryFull, () => CafeRules.Upgrade(_s, _data, now, Pond, 2), now, "10 ready, room for 9");
            InventoryRules.TryRemove(_s, Tea, 1);
            Assert.AreEqual(CommandCode.Ok, Upgrade(Pond, 2, now));
        }

        [Test]
        public void Upgrade_WhileUpgrading_NoProduction()
        {
            var now = ReadyToUpgrade();
            Upgrade(Pond, 2, now);
            AssertRejected(CommandCode.Busy, () => CafeRules.Upgrade(_s, _data, now, Pond, 2), now, "again");
            var mid = now.AddHours(3);
            Assert.AreEqual(0, Ready(Pond, mid));
            AssertRejected(CommandCode.NothingToClaim, () => CafeRules.Collect(_s, _data, mid, Pond, out _), mid);

            var done = now.AddHours(4).AddMinutes(8);
            Settle(done);
            Assert.AreEqual(1, Ready(Pond, done), "level 2 makes one per 8 minutes, counted from the end of the job");
        }

        [Test]
        public void Upgrade_TwoBuildingsAtOnce()
        {
            var now = ReadyToUpgrade(playerLevel: 10, coin: 4000, blueprints: 2);
            AddBuilding(_s, MilkFarm, 1, now);
            Assert.AreEqual((CommandCode.Ok, CommandCode.Ok), (Upgrade(Pond, 2, now), Upgrade(MilkFarm, 2, now)));
            Settle(now.AddHours(4));
            Assert.AreEqual((2, 2), (Get(Pond).Level, Get(MilkFarm).Level));
        }

        // ---- Tăng tốc ----

        [Test]
        public void SpeedUp_4Hours_80Gem()
        {
            var now = ReadyToUpgrade();
            Upgrade(Pond, 2, now);
            Assert.AreEqual(80, CafeRules.SpeedUpGem(Get(Pond), _data.Cafe, now));
            _s.Gem = 79;
            AssertRejected(CommandCode.NotEnoughGem, () => CafeRules.SpeedUp(_s, _data, now, Pond, 80), now);
            _s.Gem = 100;
            Assert.AreEqual(CommandCode.Ok, SpeedUp(Pond, 80, now));
            Assert.AreEqual((20L, 2, 0), (_s.Gem, Get(Pond).Level, Get(Pond).JobTargetLevel));
            Assert.AreEqual(1, Ready(Pond, now.AddMinutes(8)), "production starts at the speed-up");
        }

        [Test]
        public void SpeedUp_1SecondLeft_1Gem()
        {
            var now = ReadyToUpgrade();
            Upgrade(Pond, 2, now);
            _s.Gem = 10;
            foreach (var (left, gem) in new[] { (1, 1), (180, 1), (181, 2), (360, 2) })
                Assert.AreEqual(gem, CafeRules.SpeedUpGem(Get(Pond), _data.Cafe, now.AddHours(4).AddSeconds(-left)), left + " seconds left");
            Assert.AreEqual(CommandCode.Ok, SpeedUp(Pond, 5, now.AddHours(4).AddSeconds(-1)));
            Assert.AreEqual(9, _s.Gem, "charged the real price, not the confirmed one");
        }

        [Test]
        public void SpeedUp_PriceRoseAboveConfirmed_Rejected()
        {
            var now = ReadyToUpgrade();
            Upgrade(Pond, 2, now);
            _s.Gem = 100;
            AssertRejected(CommandCode.Invalid, () => CafeRules.SpeedUp(_s, _data, now, Pond, 79), now);
            AssertRejected(CommandCode.Invalid, () => CafeRules.SpeedUp(_s, _data, now, MilkFarm, 99), now, "not built");
        }

        // ---- Settle ----

        // Đủ loại việc dở để Settle có gì mà làm: đang nâng, đang xây, đang nấu, món trên quầy, kho còn dư.
        private DateTime BusyCafe()
        {
            var now = ReadyToUpgrade().AddHours(1);
            Upgrade(Pond, 2, now);
            Build(MilkFarm, now);
            AddBuilding(_s, Kitchen, 1, now);
            AddBuilding(_s, TeaGarden, 1, now).Stored = 3;
            _s.Cafe.CookSlots[1].DishId = MilkTea;
            _s.Cafe.CookSlots[1].Count = 10;
            _s.Cafe.CookSlots[1].EndUtcTicks = now.AddMinutes(30).Ticks;
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 35));
            return now;
        }

        [Test]
        public void Settle_Twice_SameResult()
        {
            var now = BusyCafe();
            foreach (var hours in new[] { 0.0, 0.01, 5, 30 })
            {
                Settle(now.AddHours(hours));
                var once = JsonUtility.ToJson(_s);
                Settle(now.AddHours(hours));
                Assert.AreEqual(once, JsonUtility.ToJson(_s), hours + " hours");
            }
        }

        [Test]
        public void Settle_ClockBackwards_ChangesNothing()
        {
            var now = BusyCafe().AddHours(2);
            Settle(now);
            var before = JsonUtility.ToJson(_s);
            foreach (var hours in new[] { 1, 3, 48 })
            {
                Settle(now.AddHours(-hours));
                Assert.AreEqual(before, JsonUtility.ToJson(_s), hours + " hours back");
            }

            // Mốc nằm ở tương lai: chưa trôi giờ nào, không âm; thu lúc đó cũng không được thêm giờ.
            Assert.AreEqual(3, Ready(TeaGarden, now.AddDays(-2)));
            Assert.AreEqual(CommandCode.Ok, CafeRules.Collect(_s, _data, now.AddDays(-2), TeaGarden, out var taken));
            Assert.AreEqual((3L, 10L), (taken, Ready(TeaGarden, now)), "2 hours since the garden was built, as if the clock never moved");
        }
    }
}
