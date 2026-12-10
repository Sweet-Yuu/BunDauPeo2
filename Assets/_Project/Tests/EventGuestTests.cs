using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Khách sự kiện (spec redesign 6.4): popup 2–3 lựa chọn, lựa chọn miễn phí mở khi mục ≥ ngưỡng, hết giờ chọn mặc định (xấu nhất),
    // hiệu ứng tạm hết sau 3 phút, tối đa 1 sự kiện, không có thân thiết.
    public class EventGuestTests
    {
        private sealed class FakeWorld : IEventWorld
        {
            public double QualityScore = 50;
            public double IncomePerSecond = 2;
            public long Coin = 10000;
            public double Dirt;
            public double Quality(QualityCategory category) => QualityScore;
            public double CoinsPerSecond => IncomePerSecond;
            public bool TrySpend(long coins)
            {
                if (coins > Coin) return false;
                Coin -= coins;
                return true;
            }
            public void Add(long coins) => Coin += coins;
            public void AddDirt(double amount) => Dirt += amount;
        }

        private FakeWorld _world;
        private IconicConfig _config;

        [SetUp]
        public void SetUp()
        {
            _world = new FakeWorld();
            _config = IconicTestData.Config();
        }

        private EventDirector Director() => new(_config, _world, new System.Random(1));

        private static void Run(EventDirector director, float seconds, bool present = true)
        {
            for (var t = 0f; t < seconds - 1e-4f; t += 1f) director.Tick(1f, present);
        }

        [Test]
        public void Config_HasThreeEventsWithTheirCategories()
        {
            Assert.AreEqual(3, _config.Events.Count);
            Assert.AreEqual((EventKind.Debt, QualityCategory.Safety), (_config.Events[0].Kind, _config.Events[0].Category));
            Assert.AreEqual((EventKind.Complaint, QualityCategory.Hygiene), (_config.Events[1].Kind, _config.Events[1].Category));
            Assert.AreEqual((EventKind.Impostor, QualityCategory.FastService), (_config.Events[2].Kind, _config.Events[2].Category));
            foreach (var e in _config.Events)
            {
                Assert.AreEqual(3, e.Choices.Length);
                Assert.AreEqual(1, System.Linq.Enumerable.Count(e.Choices, c => c.Kind == EventChoiceKind.Free));
                Assert.AreEqual(EventChoiceKind.Ignore, e.Choices[e.Choices.Length - 1].Kind, "last choice is the default");
            }
        }

        [Test]
        public void OnlyOneEventAtATime()
        {
            var director = Director();
            director.Spawn(0.0);
            var first = director.Active;
            Run(director, 60f);
            Assert.AreSame(first, director.Active);
        }

        [Test]
        public void FreeChoice_IsLockedBelowThreshold_AndOpenAtIt()
        {
            var director = Director();
            director.Spawn(0.0);
            _world.QualityScore = 49.9;
            Assert.IsFalse(director.ChoiceAvailable(1));
            Assert.IsFalse(director.Choose(1));
            Assert.IsNotNull(director.Active, "locked choice leaves the event open");
            _world.QualityScore = 50;
            Assert.IsTrue(director.ChoiceAvailable(1));
            Assert.IsTrue(director.Choose(1));
            Assert.IsNull(director.Active);
            Assert.AreEqual(10000, _world.Coin, "free");
        }

        [Test]
        public void PaidChoice_CostsIncomeMinutes_AndNeedsTheCoin()
        {
            var director = Director();
            director.Spawn(0.0);
            _world.Coin = 100;
            Assert.IsFalse(director.Choose(0), "3 min x 2/s = 360 Coin");
            Assert.AreEqual(360, director.CostOf(0));
            _world.Coin = 1000;
            Assert.IsTrue(director.Choose(0));
            Assert.AreEqual(640, _world.Coin);
            Assert.IsNull(director.Active);
            Assert.AreEqual(1f, director.PatienceFactor, "paying has no side effect");
        }

        [Test]
        public void Timeout_PicksTheDefault_WithTemporaryEffectThatExpires()
        {
            var director = Director();
            director.Spawn(0.0);
            Run(director, _config.EventChoiceSeconds - 1f);
            Assert.IsNotNull(director.Active);
            Run(director, 1f);
            Assert.IsNull(director.Active);
            Assert.AreEqual(10.0, _world.Dirt, "Debt ignored: +10 dirt");
            Assert.AreEqual(0.8f, director.PatienceFactor, 1e-5f);
            Run(director, _config.EventEffectSeconds - 1f);
            Assert.AreEqual(0.8f, director.PatienceFactor, 1e-5f);
            Run(director, 1f);
            Assert.AreEqual(1f, director.PatienceFactor);
        }

        [Test]
        public void Effect_TimerPausesWhileAway()
        {
            var director = Director();
            director.Spawn(0.0);
            Assert.IsTrue(director.Choose(2));
            Run(director, 1000f, present: false);
            Assert.AreEqual(0.8f, director.PatienceFactor, 1e-5f);
        }

        [Test]
        public void ComplaintIgnored_SlowsArrivals()
        {
            var director = Director();
            director.Spawn(0.5);
            Assert.IsTrue(director.Choose(2));
            Assert.AreEqual(1.25f, director.ArrivalFactor, 1e-5f);
            Assert.AreEqual(1f, director.PatienceFactor);
        }

        [Test]
        public void ComplaintFreeChoice_CleansTheFloor()
        {
            var director = Director();
            director.Spawn(0.5);
            Assert.IsTrue(director.Choose(1));
            Assert.AreEqual(-20.0, _world.Dirt);
        }

        [Test]
        public void ImpostorFreeChoice_PaysOneMinuteOfIncome()
        {
            var director = Director();
            director.Spawn(0.99);
            Assert.IsTrue(director.Choose(1));
            Assert.AreEqual(10000 + 120, _world.Coin);
        }

        [Test]
        public void ArrivalChance_IsTheConfiguredTwentyPercent_UntilOneIsOpen()
        {
            var director = Director();
            Assert.AreEqual(0.20, director.ArrivalChance(), 1e-6);
            Assert.IsTrue(director.Spawn(0.0));
            Assert.AreEqual(0.0, director.ArrivalChance(), "at most one event at a time");
            Assert.IsFalse(director.Spawn(0.0));
        }

        [Test]
        public void Spawn_PickChoosesTheKind()
        {
            var director = Director();
            director.Spawn(0.5);
            Assert.AreEqual(EventKind.Complaint, director.Active.Definition.Kind);
            director = Director();
            director.Spawn(0.99);
            Assert.AreEqual(EventKind.Impostor, director.Active.Definition.Kind);
        }

        [Test]
        public void ArrivalChance_IsZeroForAMinuteAfterAnIconicSpawn()
        {
            var director = Director();
            director.NotifyIconicSpawned();
            Assert.AreEqual(0.0, director.ArrivalChance());
            Run(director, 59f);
            Assert.AreEqual(0.0, director.ArrivalChance());
            Run(director, 1f);
            Assert.AreEqual(0.20, director.ArrivalChance(), 1e-6);
        }

        [Test]
        public void Tick_AwayFromRestaurant_DoesNotRunTheTimeout()
        {
            var director = Director();
            director.Spawn(0.0);
            Run(director, 10000f, present: false);
            Assert.IsNotNull(director.Active);
        }

        [Test]
        public void PaidChoice_WithoutEnoughCoin_KeepsTheEventOpenAndTakesNothing()
        {
            var director = Director();
            director.Spawn(0.0);
            _world.Coin = 100;
            Assert.IsFalse(director.Choose(0));
            Assert.AreEqual(100, _world.Coin);
            Assert.IsNotNull(director.Active);
        }

        [Test]
        public void Clear_DropsEventAndEffects()
        {
            var director = Director();
            director.Spawn(0.0);
            director.Clear();
            Assert.IsNull(director.Active);
            Assert.AreEqual(1f, director.PatienceFactor);
        }
    }
}
