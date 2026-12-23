using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Khách iconic (spec redesign 6.2, tỉ lệ theo lượt khách đến, user chốt 2026-12-10): chỉ mời khi sau khi ngồi còn ≥1 bàn trống cho khách thường,
    // xác suất nhân theo thân thiết; đếm ngược 5 phút chỉ chạy khi người chơi ở màn quán; hết hạn hoặc thua thì khách đi và trừ thân thiết.
    public class IconicDirectorTests
    {
        private PlayerSave _save;
        private Wallet _wallet;
        private FakeSeats _seats;
        private IconicCustomerDefinition _mai;
        private IconicConfig _config;
        private AffinityService _affinity;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            _seats = new FakeSeats();
            _mai = IconicTestData.Def("mai");
            _config = IconicTestData.Config(_mai);
            _affinity = new AffinityService(_save, _wallet, _config, () => true);
        }

        private IconicDirector Director(params IconicCustomerDefinition[] more)
        {
            if (more.Length > 0) _config = IconicTestData.Config(more);
            _affinity = new AffinityService(_save, _wallet, _config, () => true);
            return new IconicDirector(_config, _seats, _affinity, _wallet);
        }

        private static void Run(IconicDirector director, float seconds, bool present = true, float step = 1f)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += step) director.Tick(step, present);
        }

        [Test]
        public void ArrivalRoll_SplitsIntoIconicThenEventThenRegular()
        {
            Assert.AreEqual(ArrivalKind.Iconic, ArrivalRoll.Decide(0.0, 0.10, 0.20));
            Assert.AreEqual(ArrivalKind.Iconic, ArrivalRoll.Decide(0.099, 0.10, 0.20));
            Assert.AreEqual(ArrivalKind.Event, ArrivalRoll.Decide(0.10, 0.10, 0.20));
            Assert.AreEqual(ArrivalKind.Event, ArrivalRoll.Decide(0.299, 0.10, 0.20));
            Assert.AreEqual(ArrivalKind.Regular, ArrivalRoll.Decide(0.31, 0.10, 0.20));
            Assert.AreEqual(ArrivalKind.Regular, ArrivalRoll.Decide(0.999, 0.10, 0.20));
        }

        [Test]
        public void ArrivalRoll_UsesTenAndTwentyPercentByDefault()
        {
            Assert.AreEqual((0.10f, 0.20f), (_config.IconicChance, _config.EventChance));
        }

        [Test]
        public void ArrivalChance_IsTheBaseChanceAtLevelZero()
        {
            Assert.AreEqual(0.10, Director().ArrivalChance(), 1e-6);
        }

        [Test]
        public void ArrivalChance_RisesWithAffinityOfTheGuestsStillToInvite()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 160, HighestLevel = 3 });
            Assert.AreEqual(0.10 * 2.0, Director().ArrivalChance(), 1e-6, "x2,0 at Than thiet");
            var lan = IconicTestData.Def("lan");
            var two = Director(_mai, lan);
            Assert.AreEqual(0.10 * (2.0 + 1.0) / 2, two.ArrivalChance(), 1e-6, "mean of the candidates");
        }

        [Test]
        public void ArrivalChance_IsZeroWithoutTwoFreeTables_OrCandidates()
        {
            _seats.Free = 1;
            Assert.AreEqual(0.0, Director().ArrivalChance());
            _seats.Free = 3;
            _config = IconicTestData.Config();
            Assert.AreEqual(0.0, Director().ArrivalChance());
        }

        [Test]
        public void Spawn_SeatsGuestAtReservedTable()
        {
            var director = Director();
            var guest = director.Spawn(0.0);
            Assert.AreSame(guest, director.Guests[0]);
            Assert.AreEqual((IconicGuestState.Waiting, 0, "mai"), (guest.State, guest.TableIndex, guest.Definition.Id));
            Assert.AreEqual(2, _seats.Free);
        }

        [Test]
        public void Spawn_NeedsTwoFreeTables_SoOneStaysForRegularGuests()
        {
            _seats.Free = 1;
            var director = Director();
            Assert.IsNull(director.Spawn(0.0));
            Assert.AreEqual(1, _seats.Free);
            _seats.Free = 2;
            Assert.IsNotNull(director.Spawn(0.0), "two free tables: one is taken, one remains");
        }

        [Test]
        public void Spawn_PickWeightsHigherAffinityGuestsMoreOften()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 160, HighestLevel = 3 });
            var lan = IconicTestData.Def("lan");
            // Trọng số mai 2,0 và lan 1,0: pick < 2/3 ra mai, còn lại ra lan.
            Assert.AreEqual("mai", Director(_mai, lan).Spawn(0.66).Definition.Id);
            _seats.Free = 3;
            Assert.AreEqual("lan", Director(_mai, lan).Spawn(0.67).Definition.Id);
        }

        [Test]
        public void SecondGuest_IsAnotherCustomer_NotTheOneAlreadySitting()
        {
            _seats.Free = 6;
            var director = Director(_mai);
            Assert.IsNotNull(director.Spawn(0.0));
            Assert.IsNull(director.Spawn(0.0), "single definition: nobody else to bring");
            var lan = IconicTestData.Def("lan");
            director = Director(_mai, lan);
            director.Spawn(0.0);
            director.Spawn(0.0);
            Assert.AreEqual(2, director.Guests.Count);
            Assert.AreNotEqual(director.Guests[0].Definition.Id, director.Guests[1].Definition.Id);
        }

        [Test]
        public void SpawnById_SeatsThatGuest()
        {
            var lan = IconicTestData.Def("lan");
            var director = Director(_mai, lan);
            Assert.AreEqual("lan", director.Spawn("lan").Definition.Id);
            Assert.IsNull(director.Spawn("lan"), "already sitting");
            Assert.IsNull(director.Spawn("nobody"));
        }

        [Test]
        public void Countdown_RunsOnlyWhilePresent()
        {
            var director = Director();
            var guest = director.Spawn(0.0);
            Run(director, 100f);
            Assert.AreEqual(200f, guest.WaitRemaining, 0.01f);
            Run(director, 1000f, present: false);
            Assert.AreEqual(200f, guest.WaitRemaining, 0.01f);
            Assert.AreEqual(1, director.Guests.Count);
            Run(director, 50f);
            Assert.AreEqual(150f, guest.WaitRemaining, 0.01f);
        }

        [Test]
        public void Expiry_ReleasesTable_AndCostsAffinity()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 20 });
            var director = Director();
            director.Spawn(0.0);
            Run(director, 300f);
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
            Assert.AreEqual(12, _affinity.Points("mai"), "-8");
        }

        [Test]
        public void BeginGame_FreezesCountdown_UntilResolved()
        {
            var director = Director();
            var guest = director.Spawn(0.0);
            director.BeginGame(guest);
            Assert.AreEqual(IconicGuestState.Playing, guest.State);
            Run(director, 1000f);
            Assert.AreEqual(1, director.Guests.Count);
        }

        [Test]
        public void Win_PaysScaledReward_ThenGuestEatsPaysAndLeaves()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 80, HighestLevel = 2 });
            var director = Director();
            var guest = director.Spawn(0.0);
            director.BeginGame(guest);
            var reward = director.Resolve(guest, true);
            Assert.AreEqual(150L, reward.Coin, "100 Coin x1.5 at Than");
            Assert.AreEqual(150, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(90, _affinity.Points("mai"));
            Assert.AreEqual(IconicGuestState.Eating, guest.State);
            Assert.AreEqual(1, director.Guests.Count);
            Run(director, _config.EatSeconds - 1f);
            Assert.AreEqual(1, director.Guests.Count, "still eating");
            Run(director, 2f);
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(150 + 90, _wallet.Get(CurrencyType.Coin), "pays 60 Coin x1.5");
            Assert.AreEqual(1, _seats.Released);
        }

        // Thưởng khách quen (thắng, ăn xong, quà lên mức) chỉ là Coin chờ gửi server; không đẻ dòng tiền nào khác trong save.
        [Test]
        public void IconicDirector_NoMaterialNoPotion()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 20, HighestLevel = 0 });
            var director = Director();
            var guest = director.Spawn(0.0);
            director.BeginGame(guest);
            director.Resolve(guest, true);
            Run(director, _config.EatSeconds + 1f);

            Assert.Greater(_wallet.PendingCoin, 0);
            CollectionAssert.IsEmpty(_save.Balances, "chưa có lần trả lời nào của server: ví trong save không đổi");
        }

        [Test]
        public void Lose_SendsGuestAwayAtOnce_NoReward_AffinityDrops()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 50, HighestLevel = 1 });
            var director = Director();
            var guest = director.Spawn(0.0);
            director.BeginGame(guest);
            var reward = director.Resolve(guest, false);
            Assert.AreEqual(0L, reward.Coin);
            Assert.AreEqual(0, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(42, _affinity.Points("mai"));
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
        }

        [Test]
        public void Clear_ReleasesTables_WithoutPenalty()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 50, HighestLevel = 1 });
            var director = Director();
            director.Spawn(0.0);
            director.Clear();
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
            Assert.AreEqual(50, _affinity.Points("mai"));
        }

        [Test]
        public void Spawn_RaisesEvent()
        {
            var director = Director();
            IconicGuest seen = null;
            director.GuestArrived += g => seen = g;
            var guest = director.Spawn(0.0);
            Assert.AreSame(guest, seen);
        }
    }
}
