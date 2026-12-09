using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Khách iconic (spec redesign 6.2): sinh theo xác suất + mốc tối thiểu, chỉ khi còn ≥1 bàn trống cho khách thường sau khi ngồi;
    // đếm ngược 5 phút chỉ chạy khi người chơi ở màn quán; hết hạn hoặc thua thì khách đi và trừ thân thiết.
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
            _script = new double[0];
            _wallet = new Wallet(_save);
            _seats = new FakeSeats();
            _mai = IconicTestData.Def("mai");
            _config = IconicTestData.Config(_mai);
            _affinity = new AffinityService(_save, _wallet, _config, () => true);
        }

        private IconicDirector Director(double fallbackRoll, params IconicCustomerDefinition[] more)
        {
            if (more.Length > 0) _config = IconicTestData.Config(more);
            _affinity = new AffinityService(_save, _wallet, _config, () => true);
            return new IconicDirector(_config, _seats, _affinity, _wallet, new ScriptedRandom(fallbackRoll, _script));
        }

        // Giá trị RNG đặt trước (roll sinh, rồi roll chọn khách) trước khi rơi về fallback.
        private double[] _script = new double[0];

        private static void Run(IconicDirector director, float seconds, bool present = true, float step = 1f)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += step) director.Tick(step, present);
        }

        [Test]
        public void SuccessfulRoll_SpawnsGuestAtReservedTable()
        {
            var director = Director(0.0);
            director.Tick(15f, true);
            Assert.AreEqual(1, director.Guests.Count);
            Assert.AreEqual((IconicGuestState.Waiting, 0, "mai"), (director.Guests[0].State, director.Guests[0].TableIndex, director.Guests[0].Definition.Id));
            Assert.AreEqual(2, _seats.Free);
        }

        [Test]
        public void FailedRoll_DoesNotSpawn_BeforeTheMinimumInterval()
        {
            var director = Director(0.99);
            Run(director, 299f);
            Assert.AreEqual(0, director.Guests.Count);
            Run(director, 1f);
            Assert.AreEqual(1, director.Guests.Count, "forced spawn at 300 s without an iconic");
        }

        [Test]
        public void NeedsTwoFreeTables_SoOneStaysForRegularGuests()
        {
            _seats.Free = 1;
            var director = Director(0.0);
            Run(director, 600f);
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Free);
            _seats.Free = 2;
            Run(director, 15f);
            Assert.AreEqual(1, director.Guests.Count, "two free tables: one is taken, one remains");
        }

        [Test]
        public void Spawn_NeverStartsWhileAwayFromRestaurant()
        {
            var director = Director(0.0);
            Run(director, 900f, present: false);
            Assert.AreEqual(0, director.Guests.Count);
        }

        [Test]
        public void Countdown_RunsOnlyWhilePresent()
        {
            var director = Director(0.0);
            director.Tick(15f, true);
            var guest = director.Guests[0];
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
            _script = new[] { 0.0, 0.0 };
            var director = Director(0.99);
            director.Tick(15f, true);
            Run(director, 300f);
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
            Assert.AreEqual(12, _affinity.Points("mai"), "-8");
        }

        [Test]
        public void BeginGame_FreezesCountdown_UntilResolved()
        {
            var director = Director(0.0);
            director.Tick(15f, true);
            var guest = director.Guests[0];
            director.BeginGame(guest);
            Assert.AreEqual(IconicGuestState.Playing, guest.State);
            Run(director, 1000f);
            Assert.AreEqual(1, director.Guests.Count);
        }

        [Test]
        public void Win_PaysScaledReward_ThenGuestEatsPaysAndLeaves()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 80, HighestLevel = 2 });
            var director = Director(0.0);
            director.Tick(15f, true);
            var guest = director.Guests[0];
            director.BeginGame(guest);
            var reward = director.Resolve(guest, true);
            Assert.AreEqual((150L, 1), (reward.Coin, reward.Potion), "100 Coin x1.5 at Than; 1 potion");
            Assert.AreEqual(150, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, _wallet.Get(CurrencyType.ExpPotion));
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

        [Test]
        public void Lose_SendsGuestAwayAtOnce_NoReward_AffinityDrops()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 50, HighestLevel = 1 });
            var director = Director(0.0);
            director.Tick(15f, true);
            var guest = director.Guests[0];
            director.BeginGame(guest);
            var reward = director.Resolve(guest, false);
            Assert.AreEqual((0L, 0), (reward.Coin, reward.Potion));
            Assert.AreEqual(0, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(42, _affinity.Points("mai"));
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
        }

        [Test]
        public void SecondGuest_IsAnotherCustomer_NotTheOneAlreadySitting()
        {
            _seats.Free = 6;
            var director = Director(0.0, _mai);
            Run(director, 60f, step: 15f);
            Assert.AreEqual(1, director.Guests.Count, "single definition: nobody else to bring");
            var lan = IconicTestData.Def("lan");
            director = Director(0.0, _mai, lan);
            Run(director, 60f, step: 15f);
            Assert.AreEqual(2, director.Guests.Count);
            Assert.AreNotEqual(director.Guests[0].Definition.Id, director.Guests[1].Definition.Id);
        }

        [Test]
        public void NoDefinitions_NeverSpawns()
        {
            _config = IconicTestData.Config();
            var director = Director(0.0);
            Run(director, 900f);
            Assert.AreEqual(0, director.Guests.Count);
        }

        [Test]
        public void Clear_ReleasesTables_WithoutPenalty()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 50, HighestLevel = 1 });
            var director = Director(0.0);
            director.Tick(15f, true);
            director.Clear();
            Assert.AreEqual(0, director.Guests.Count);
            Assert.AreEqual(1, _seats.Released);
            Assert.AreEqual(50, _affinity.Points("mai"));
        }

        [Test]
        public void ForcedSpawnTimer_RestartsAfterTheGuestLeaves()
        {
            var director = Director(0.99);
            Run(director, 300f);
            var guest = director.Guests[0];
            director.BeginGame(guest);
            director.Resolve(guest, false);
            Run(director, 299f);
            Assert.AreEqual(0, director.Guests.Count);
            Run(director, 1f);
            Assert.AreEqual(1, director.Guests.Count);
        }

        [Test]
        public void Spawn_RaisesEvent()
        {
            var director = Director(0.0);
            IconicGuest seen = null;
            director.GuestArrived += g => seen = g;
            director.Tick(15f, true);
            Assert.AreSame(director.Guests[0], seen);
        }
    }
}
