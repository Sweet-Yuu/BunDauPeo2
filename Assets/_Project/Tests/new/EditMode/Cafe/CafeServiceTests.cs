using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    public class CafeServiceTests
    {
        private CafeRig _rig;

        [SetUp]
        public void SetUp() => _rig = new CafeRig(DayWithHot(Data(), MilkTea));

        private void SeedKitchen() => _rig.Seed(s =>
        {
            AddBuilding(s, Kitchen, 1, _rig.Now);
            s.Cafe.DishDay = s.Cafe.FishDay = MissionRules.DayIndex(_rig.Now);
        });

        [Test]
        public void BuildCollectCookSell_CoinGoesUp()
        {
            Give(_rig.Server.State, Tea, 10);
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.BuildBuilding(Kitchen).Sync());
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.BuildBuilding(MilkFarm).Sync());
            Assert.AreEqual(1, _rig.Cafe.Building(MilkFarm).JobTargetLevel);

            _rig.Now = _rig.Now.AddMinutes(61);
            _rig.Cafe.Tick();
            Assert.AreEqual(1, _rig.Cafe.Building(MilkFarm).Level, "xây xong không cần hỏi server");
            Assert.AreEqual(5, _rig.Cafe.Ready(MilkFarm));
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.CollectBuilding(MilkFarm).Sync());
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.CookDish(0, MilkTea, 5).Sync());

            _rig.Now = _rig.Now.AddMinutes(30);
            _rig.Cafe.Tick();
            Assert.AreEqual(5, _rig.Cafe.CounterOf(MilkTea), "mẻ xong tự ra quầy");
            CollectionAssert.AreEqual(new[] { MilkTea }, _rig.Cafe.OnCounter);
            Assert.IsTrue(_rig.Cafe.Sales.TrySell(MilkTea));
            _rig.Cafe.Sales.FlushAsync().Sync();

            Assert.AreEqual(30, _rig.Wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void Midnight_WhileOpen_MenuCounterTurnsChange()
        {
            SeedKitchen();
            _rig.Seed(s =>
            {
                s.Cafe.Counter.Add(new ItemCount(MilkTea, 10));
                s.Cafe.FishUsed = 5;
            });
            _rig.Cafe.Tick();
            Assert.AreEqual(0, _rig.Server.CommandCalls, "chưa sang ngày thì không hỏi server");
            var menu = string.Join(",", _rig.Cafe.HotDishes);
            _rig.Cafe.Sales.TrySell(MilkTea);
            _rig.Cafe.Sales.FlushAsync().Sync();
            var calls = _rig.Server.CommandCalls;

            _rig.Now = _rig.Now.AddHours(12).AddSeconds(1);
            _rig.Cafe.Tick();

            Assert.AreNotEqual(menu, string.Join(",", _rig.Cafe.HotDishes));
            Assert.AreEqual(0, _rig.Cafe.CounterOf(MilkTea));
            Assert.AreEqual(0, _rig.Cafe.State.FishUsed);
            Assert.AreEqual(calls + 1, _rig.Server.CommandCalls, "một SellDishes rỗng");
            Assert.AreEqual(1, _rig.Save.RewardMails.Count, "thư món thừa đã về máy");
            Assert.AreEqual(9 * 30 * 70 / 100, _rig.Save.RewardMails[0].Coin);

            _rig.Cafe.Tick();
            Assert.AreEqual(calls + 1, _rig.Server.CommandCalls, "chỉ hỏi một lần");
        }

        [Test]
        public void Midnight_Offline_ChangesLocally_RetriesLater()
        {
            SeedKitchen();
            _rig.Now = _rig.Now.AddHours(12);
            _rig.Server.FailNext(OnlineStatus.NetworkError);

            _rig.Cafe.Tick();
            Assert.AreEqual(MissionRules.DayIndex(_rig.Now), _rig.Cafe.State.DishDay);
            Assert.Less(_rig.Save.Cafe.DishDay, _rig.Cafe.State.DishDay);

            _rig.Now = _rig.Now.AddSeconds(16);
            _rig.Cafe.Tick();
            Assert.AreEqual(MissionRules.DayIndex(_rig.Now), _rig.Save.Cafe.DishDay);
        }

        [Test]
        public void NoCafeData_NeverAsksServer()
        {
            _rig.Data.Cafe = new CafeData();
            _rig.Cafe.Tick();
            Assert.AreEqual(0, _rig.Server.CommandCalls);
        }

        [Test]
        public async Task AlreadyDone_ReloadsState_NoError()
        {
            SeedKitchen();
            _rig.Seed(s => AddBuilding(s, MilkFarm, 1, _rig.Now.AddHours(-1)));
            // Server đã thu, câu trả lời mất, rồi lệnh khác chạy: gửi lại chỉ nhận AlreadyDone.
            Action retry = null;
            _rig.Gate.Lost += r => retry = r;
            _rig.Server.LoseNextReply();
            var collecting = _rig.Cafe.CollectBuilding(MilkFarm);
            Assert.IsNotNull(retry, "mất trả lời thì hiện hộp Thử lại");
            _rig.Server.DevAddCoinAsync("other", 1).Sync();

            retry();

            Assert.AreEqual(CommandCode.AlreadyDone, await collecting);
            Assert.AreEqual(5, InventoryRules.Count(_rig.Server.State, Milk));
            Assert.AreEqual(0, _rig.Cafe.Ready(MilkFarm));
        }

        [Test]
        public void Clock_UsesServerTime()
        {
            SeedKitchen();
            // Giờ của rig là giờ server, cách xa giờ máy chạy test: đồng hồ đếm phải theo nó.
            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.BuildBuilding(Pond).Sync());
            Assert.AreEqual(_rig.Now.AddSeconds(60).Ticks, _rig.Cafe.Building(Pond).JobEndUtcTicks);
            Assert.AreEqual(1, _rig.Cafe.SpeedUpGem(Pond));

            _rig.Now = _rig.Now.AddSeconds(59);
            _rig.Cafe.Tick();
            Assert.AreEqual(0, _rig.Cafe.Building(Pond).Level);
            _rig.Now = _rig.Now.AddSeconds(1);
            _rig.Cafe.Tick();
            Assert.AreEqual(1, _rig.Cafe.Building(Pond).Level);
        }

        [Test]
        public void Rejected_ReturnsCode_StateUnchanged()
        {
            SeedKitchen();
            Assert.AreEqual(CommandCode.NeedPlayerLevel, _rig.Cafe.BuildBuilding(TeaGarden).Sync());
            Assert.IsNull(_rig.Cafe.Building(TeaGarden));
        }

        [Test]
        public void Save_RoundTrip_LocalModeKeepsCafe()
        {
            SeedKitchen();
            _rig.Seed(s =>
            {
                s.Cafe.Counter.Add(new ItemCount(MilkTea, 4));
                s.RewardMails.Add(new RewardMail { Id = "m", Coin = 7 });
            });
            _rig.Save.Home.Buildings.Add(new BuildingSpot { BuildingId = Kitchen, Col = 3, Row = 4 });
            var cached = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_rig.Save));

            var state = ServerStateApplier.FromSave(cached);

            Assert.AreEqual(4, state.Cafe.Counter[0].Count);
            Assert.AreEqual(1, state.Cafe.Buildings[0].Level);
            Assert.AreEqual(7, state.RewardMails[0].Coin);
            Assert.AreEqual(3, cached.Home.Buildings[0].Col);
            StringAssert.DoesNotContain(MilkTea, ServerStateApplier.ToUploadJson(_rig.Save), "phần server giữ không gửi ngược lên");
            StringAssert.Contains("\"Col\":3", ServerStateApplier.ToUploadJson(_rig.Save), "vị trí công trình là của máy");
        }

        [Test]
        public void QuestStage_OpenOnlyWhenCurrentQuest()
        {
            _rig.Data.Cafe.Guests[0].Quests[0] = BattleQuest("st_order_01");
            _rig.Seed(s => s.PlayerExp = State(5).PlayerExp);
            Assert.IsTrue(_rig.Cafe.QuestStageOpen("st_order_01"));
            _rig.Seed(s => s.Cafe.Guests.Add(new GuestProgress { GuestId = Guest, QuestsDone = 1 }));
            Assert.IsFalse(_rig.Cafe.QuestStageOpen("st_order_01"));
        }
    }
}
