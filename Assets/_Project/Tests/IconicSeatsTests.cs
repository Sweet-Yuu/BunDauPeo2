using System.Linq;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Bàn giữ cho khách iconic nằm trong RestaurantSimulation: khách thường không được xếp vào bàn đó.
    public class IconicSeatsTests
    {
        private static RestaurantSimulation Make(RestaurantConfig config, System.Random random)
        {
            var sim = new RestaurantSimulation(config, random);
            sim.SetProfile(RestaurantTestData.Profile(config, new[] { 0 }, new[] { 0 }, new[] { 0 }));
            return sim;
        }

        [Test]
        public void ReserveAndRelease_ChangeFreeTables()
        {
            var sim = Make(RestaurantTestData.Config(), new ScriptedRandom(0.99));
            var free = sim.FreeTables;
            Assert.Greater(free, 1);
            var first = sim.ReserveTable();
            var second = sim.ReserveTable();
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(free - 2, sim.FreeTables);
            sim.ReleaseTable(first);
            Assert.AreEqual(free - 1, sim.FreeTables);
            sim.ReleaseTable(first);
            Assert.AreEqual(free - 1, sim.FreeTables, "releasing twice changes nothing");
        }

        [Test]
        public void RegularCustomers_NeverSitAtAReservedTable()
        {
            var sim = Make(RestaurantTestData.Config(), new ScriptedRandom(0.0));
            var reserved = new[] { sim.ReserveTable(), sim.ReserveTable() };
            for (var i = 0; i < 600; i++) sim.Tick(0.1f);
            var seated = sim.Customers.Where(c => c.TableIndex >= 0).ToList();
            Assert.IsNotEmpty(seated);
            foreach (var customer in seated) CollectionAssert.DoesNotContain(reserved, customer.TableIndex);
        }

        [Test]
        public void ReserveTable_WithoutProfile_ReturnsMinusOne()
        {
            var sim = new RestaurantSimulation(RestaurantTestData.Config(), new ScriptedRandom(0.99));
            Assert.AreEqual(-1, sim.ReserveTable());
            Assert.AreEqual(0, sim.FreeTables);
        }

        // Mỗi khách đến gọi ArrivalHook một lần; hook nhận lượt (true) thì không sinh khách thường.
        [Test]
        public void ArrivalHook_RunsPerArrival_AndConsumedArrivalsSpawnNoRegularCustomer()
        {
            var sim = Make(RestaurantTestData.Config(), new ScriptedRandom(0.0));
            var calls = 0;
            sim.ArrivalHook = () => { calls++; return true; };
            for (var i = 0; i < 600; i++) sim.Tick(0.1f);
            Assert.Greater(calls, 0);
            Assert.IsEmpty(sim.Customers, "every arrival went to the hook");
        }

        [Test]
        public void ArrivalHook_ReturningFalse_StillSpawnsRegularCustomers()
        {
            var sim = Make(RestaurantTestData.Config(), new ScriptedRandom(0.0));
            sim.ArrivalHook = () => false;
            for (var i = 0; i < 600; i++) sim.Tick(0.1f);
            Assert.IsNotEmpty(sim.Customers);
        }
    }
}
