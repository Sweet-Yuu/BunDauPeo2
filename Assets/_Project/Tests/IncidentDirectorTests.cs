using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Cấu hình mẫu: sự cố sinh sau 60–120 giây, kịp ≤ 8, trễ ≤ 20; ba sự cố trọng số 1 theo thứ tự Cook, Server, Cashier.
    // Bộ RNG của director tách khỏi bộ RNG của mô phỏng để đếm đúng số lần gọi của riêng nó.
    public class IncidentDirectorTests
    {
        private sealed class Fixture
        {
            public IncidentDirector Director;
            public RestaurantSimulation Simulation;
            public RestaurantQuality Quality;
            public PlayerSave Save;
            public ScriptedRandom Random;
            // Mặc định 0: sự cố chỉ xử lý tay; test tự động đặt số nhân viên.
            public int StaffCount;
        }

        // Mô phỏng cho khách đầu đến lúc 7,5 giây và nấu 5 giây; chặn bếp thì khách ngồi bàn mà không được nấu.
        private static Fixture Make(ScriptedRandom random = null, RestaurantConfig config = null)
        {
            var f = new Fixture { Save = new PlayerSave(), Random = random ?? new ScriptedRandom(0.0) };
            config ??= RestaurantTestData.Config();
            f.Quality = new RestaurantQuality(f.Save, config, new FakeClock());
            f.Simulation = new RestaurantSimulation(config, new ScriptedRandom(0.99, 0.0, 0.0, 0.0));
            f.Simulation.SetProfile(RestaurantTestData.Profile(config, new[] { 0 }, new[] { 0 }, new[] { 0 }));
            f.Director = new IncidentDirector(config, f.Random, f.Simulation, f.Quality, () => f.StaffCount);
            return f;
        }

        // Có mặt, đồng hồ u = 0 (60 giây) rồi sinh sự cố đầu tiên (mặc định chọn Cook).
        private static Fixture Spawned(ScriptedRandom random = null)
        {
            var f = Make(random);
            f.Director.SetPresent(true);
            f.Director.Update(60f);
            Assert.IsTrue(f.Director.Active.HasValue, "sự cố phải sinh sau 60 giây");
            return f;
        }

        private static CustomerState Customer(Fixture f) => f.Simulation.Customers.Single().State;

        [Test]
        public void NoSpawn_WhenNotPresent()
        {
            var f = Make();

            f.Director.Update(300f);

            Assert.IsFalse(f.Director.Active.HasValue);
            Assert.AreEqual(0, f.Random.Calls);
        }

        [Test]
        public void Spawns_AfterRandomInterval()
        {
            foreach (var (u, seconds) in new[] { (0.0, 60f), (0.5, 90f), (1.0, 120f) })
            {
                var f = Make(new ScriptedRandom(0.0, u));
                f.Director.SetPresent(true);

                f.Director.Update(seconds - 0.5f);
                Assert.IsFalse(f.Director.Active.HasValue, $"u = {u}: chưa tới hạn");

                f.Director.Update(0.5f);
                Assert.IsTrue(f.Director.Active.HasValue, $"u = {u}: đúng {seconds} giây");
            }
        }

        [Test]
        public void NoStaff_StillSpawns()
        {
            // u = 0 cho đồng hồ, 0,4 chọn sự cố thứ hai (Server): 0,4 × 3 = 1,2.
            var f = Make(new ScriptedRandom(0.0, 0.0, 0.4));
            f.Director.SetPresent(true);

            f.Director.Update(60f);

            Assert.AreEqual(StationRole.Server, f.Director.Active.Value.Role);
        }

        [Test]
        public void OnlyOneIncidentAtATime()
        {
            var f = Spawned();
            var first = f.Director.Active.Value.Definition;
            Assert.AreEqual(2, f.Random.Calls);

            f.Director.Update(10f);
            f.Director.Update(9f);

            Assert.AreSame(first, f.Director.Active.Value.Definition);
            Assert.AreEqual(19f, f.Director.Active.Value.Elapsed, 1e-4f);
            // Đang có sự cố thì không đặt đồng hồ mới và không chọn thêm.
            Assert.AreEqual(2, f.Random.Calls);
        }

        private static readonly object Panel = new object();
        private static readonly object Popup = new object();

        // Review: panel Nhân viên mở, popup AFK chồng lên rồi đóng thì sự cố không được sinh khi panel còn che màn.
        [Test]
        public void SpawnBlocked_StaysBlockedUntilEveryOwnerReleases()
        {
            var f = Make();
            f.Director.SetPresent(true);
            f.Director.SetSpawnBlocked(Panel, true);
            f.Director.SetSpawnBlocked(Popup, true);
            f.Director.Update(200f);
            Assert.IsFalse(f.Director.Active.HasValue);

            f.Director.SetSpawnBlocked(Popup, false);
            f.Director.Update(0.1f);
            Assert.IsFalse(f.Director.Active.HasValue, "the panel still covers the bubble");

            f.Director.SetSpawnBlocked(Panel, false);
            f.Director.Update(0.1f);
            Assert.IsTrue(f.Director.Active.HasValue);
        }

        [Test]
        public void SpawnBlocked_SameOwnerTwice_OneReleaseIsEnough_AndNullOwnerThrows()
        {
            var f = Make();
            f.Director.SetPresent(true);
            f.Director.SetSpawnBlocked(Panel, true);
            f.Director.SetSpawnBlocked(Panel, true);
            f.Director.Update(200f);
            Assert.IsFalse(f.Director.Active.HasValue);

            // Gỡ một lần là hết (OnDisable gọi gỡ vô điều kiện, không được làm lệch bộ đếm).
            f.Director.SetSpawnBlocked(Panel, false);
            f.Director.SetSpawnBlocked(Popup, false);
            f.Director.Update(0.1f);
            Assert.IsTrue(f.Director.Active.HasValue);

            Assert.Throws<System.ArgumentNullException>(() => f.Director.SetSpawnBlocked(null, true));
        }

        [Test]
        public void SpawnNotAllowed_NoSpawn_ThenSpawnsImmediatelyWhenReallowed()
        {
            var f = Make();
            f.Director.SetPresent(true);
            f.Director.SetSpawnBlocked(Panel, true);

            f.Director.Update(200f);
            Assert.IsFalse(f.Director.Active.HasValue);

            f.Director.SetSpawnBlocked(Panel, false);
            f.Director.Update(0.1f);
            Assert.IsTrue(f.Director.Active.HasValue);
        }

        [Test]
        public void ActiveIncident_KeepsCounting_WhenSpawnNotAllowed()
        {
            var f = Spawned();
            f.Director.SetSpawnBlocked(Panel, true);

            f.Director.Update(5f);
            Assert.AreEqual(5f, f.Director.Active.Value.Elapsed, 1e-4f);

            f.Director.Update(16f);
            Assert.IsFalse(f.Director.Active.HasValue);
            CollectionAssert.AreEqual(new[] { 0 }, f.Save.IncidentScores);
        }

        [Test]
        public void Resolve_FastBoundary()
        {
            foreach (var (elapsed, expectedScore) in new[] { (7.99f, 2), (8f, 2), (8.01f, 1) })
            {
                var f = Spawned();
                f.Director.Update(elapsed);

                Assert.IsTrue(f.Director.Resolve(), $"{elapsed} giây");

                CollectionAssert.AreEqual(new[] { expectedScore }, f.Save.IncidentScores, $"{elapsed} giây");
                Assert.IsFalse(f.Director.Active.HasValue, $"{elapsed} giây");
            }
        }

        [Test]
        public void Resolve_LateBoundary()
        {
            var atLimit = Spawned();
            atLimit.Director.Update(20f);
            Assert.IsTrue(atLimit.Director.Active.HasValue, "đúng 20,0 giây vẫn còn xử lý được");
            Assert.IsTrue(atLimit.Director.Resolve());
            CollectionAssert.AreEqual(new[] { 1 }, atLimit.Save.IncidentScores);

            var pastLimit = Spawned();
            pastLimit.Director.Update(20.01f);
            Assert.IsFalse(pastLimit.Director.Active.HasValue, "quá 20 giây tự bỏ lỡ trước khi Resolve");
            Assert.IsFalse(pastLimit.Director.Resolve());
            CollectionAssert.AreEqual(new[] { 0 }, pastLimit.Save.IncidentScores);
        }

        [Test]
        public void Missed_AutoAtLateSeconds_RecordsZero()
        {
            var f = Spawned();

            f.Director.Update(21f);

            Assert.IsFalse(f.Director.Active.HasValue);
            CollectionAssert.AreEqual(new[] { 0 }, f.Save.IncidentScores);
        }

        [Test]
        public void Resolve_WithoutStaff_WorksByHand()
        {
            var f = Make();
            f.Director.SetPresent(true);
            f.Director.Update(60f);
            f.Director.Update(3f);

            Assert.IsTrue(f.Director.Resolve());

            Assert.IsFalse(f.Director.Active.HasValue);
            CollectionAssert.AreEqual(new[] { 2 }, f.Save.IncidentScores);
        }

        [Test]
        public void AutoResolve_OneStaff_AfterAutoSeconds_CountsAsFast()
        {
            var f = Spawned();
            f.StaffCount = 1;
            var auto = 0;
            f.Director.AutoResolved += () => auto++;

            f.Director.Update(5.9f);
            Assert.IsTrue(f.Director.Active.HasValue, "chưa tới 6 giây");
            Assert.AreEqual(0, auto);

            f.Director.Update(0.2f);
            Assert.IsFalse(f.Director.Active.HasValue);
            Assert.AreEqual(1, auto);
            CollectionAssert.AreEqual(new[] { 2 }, f.Save.IncidentScores);
        }

        [Test]
        public void AutoResolve_MoreStaff_IsFaster()
        {
            var f = Spawned();
            f.StaffCount = 3;

            f.Director.Update(1.9f);
            Assert.IsTrue(f.Director.Active.HasValue, "ba người: 6 ÷ 3 = 2 giây");
            f.Director.Update(0.2f);
            Assert.IsFalse(f.Director.Active.HasValue);
        }

        [Test]
        public void AutoResolve_EveryStaffCount_IsFastAndUnderFastSeconds()
        {
            var config = RestaurantTestData.Config();
            for (var staff = 1; staff <= 5; staff++)
            {
                var f = Spawned();
                f.StaffCount = staff;
                f.Director.Update(config.IncidentFastSeconds - 0.01f);
                Assert.IsFalse(f.Director.Active.HasValue, $"{staff} nhân viên phải tự xử lý trước {config.IncidentFastSeconds} giây");
                CollectionAssert.AreEqual(new[] { 2 }, f.Save.IncidentScores);
            }
        }

        [Test]
        public void AutoResolve_StaffAddedMidIncident_ResolvesByNewDelay()
        {
            var f = Spawned();
            f.Director.Update(5f);
            Assert.IsTrue(f.Director.Active.HasValue, "không nhân viên: không tự xử lý");

            f.StaffCount = 2;
            f.Director.Update(0.1f);

            Assert.IsFalse(f.Director.Active.HasValue, "đã quá 3 giây của hai người");
        }

        [Test]
        public void AutoResolve_ByHandBeforeDelay_StillWorksAndSkipsAutoEvent()
        {
            var f = Spawned();
            f.StaffCount = 1;
            var auto = 0;
            f.Director.AutoResolved += () => auto++;
            f.Director.Update(2f);

            Assert.IsTrue(f.Director.Resolve());

            Assert.AreEqual(0, auto);
            CollectionAssert.AreEqual(new[] { 2 }, f.Save.IncidentScores);
        }

        [Test]
        public void AutoResolve_ClockPaused_DoesNotAdvance()
        {
            var f = Spawned();
            f.StaffCount = 1;
            var owner = new object();
            f.Director.SetClockPaused(owner, true);

            f.Director.Update(30f);
            Assert.IsTrue(f.Director.Active.HasValue);

            f.Director.SetClockPaused(owner, false);
            f.Director.Update(6.1f);
            Assert.IsFalse(f.Director.Active.HasValue);
        }

        [Test]
        public void AutoResolve_UnblocksStation()
        {
            var f = Spawned();
            f.StaffCount = 1;

            f.Simulation.Tick(10f);
            Assert.AreEqual(CustomerState.WaitingForCook, Customer(f), "bếp đóng nên khách chưa được nấu");

            f.Director.Update(6.1f);
            f.Simulation.Tick(0.2f);

            Assert.AreEqual(CustomerState.Cooking, Customer(f));
        }

        [Test]
        public void StationBlocked_WhileActive_UnblockedAfterEnd()
        {
            var f = Spawned();

            f.Simulation.Tick(10f);
            Assert.AreEqual(CustomerState.WaitingForCook, Customer(f), "bếp đóng nên khách chưa được nấu");

            Assert.IsTrue(f.Director.Resolve());
            f.Simulation.Tick(0.2f);

            Assert.AreEqual(CustomerState.Cooking, Customer(f));
        }

        [Test]
        public void Cancel_OnLeavingOrBackground_NoScore_Unblocks()
        {
            var left = Spawned();
            left.Director.Update(3f);
            left.Director.SetPresent(false);
            Assert.IsFalse(left.Director.Active.HasValue);
            Assert.AreEqual(0, left.Save.IncidentScores.Count);
            left.Simulation.Tick(10f);
            Assert.AreEqual(CustomerState.Cooking, Customer(left), "rời màn thì mở lại trạm");

            var cancelled = Spawned();
            cancelled.Director.Cancel();
            Assert.IsFalse(cancelled.Director.Active.HasValue);
            Assert.AreEqual(0, cancelled.Save.IncidentScores.Count);
            cancelled.Simulation.Tick(10f);
            Assert.AreEqual(CustomerState.Cooking, Customer(cancelled));
        }

        // Tổng trọng số 5 (1, 3, 1): u × 5 rơi vào [0,1) Cook, [1,4) Server, [4,5) Cashier.
        [Test]
        public void Pick_IsWeighted()
        {
            var config = RestaurantTestData.Config(null,
                RestaurantTestData.Incident(StationRole.Cook, 1), RestaurantTestData.Incident(StationRole.Server, 3), RestaurantTestData.Incident(StationRole.Cashier, 1));
            foreach (var (u, expected) in new[]
                     {
                         (0.1, StationRole.Cook), (0.3, StationRole.Server), (0.79, StationRole.Server), (0.8, StationRole.Cashier),
                     })
            {
                var f = Make(new ScriptedRandom(0.0, 0.0, u), config);
                f.Director.SetPresent(true);

                f.Director.Update(60f);

                Assert.AreEqual(expected, f.Director.Active.Value.Role, $"u = {u}");
            }
        }

        [Test]
        public void RngCallContract_OnePerTimerOnePerPick()
        {
            var f = Make();
            Assert.AreEqual(0, f.Random.Calls, "constructor không gọi RNG");

            f.Director.SetPresent(true);
            f.Director.Update(10f);
            Assert.AreEqual(1, f.Random.Calls, "một lần cho đồng hồ");

            f.Director.Update(50f);
            Assert.AreEqual(2, f.Random.Calls, "một lần chọn sự cố");

            f.Director.Update(3f);
            f.Director.Resolve();
            Assert.AreEqual(2, f.Random.Calls, "xử lý không gọi RNG");

            f.Director.Update(1f);
            Assert.AreEqual(3, f.Random.Calls, "sự cố xong thì đặt đồng hồ mới");
        }

        // Panel của hub che quán: đồng hồ kịp/trễ đứng yên, nhưng không phải bị bỏ lỡ oan.
        [Test]
        public void ClockPaused_ActiveIncident_ElapsedStopsAndNotMissed()
        {
            var f = Spawned();
            var owner = new object();
            f.Director.Update(3f);

            f.Director.SetClockPaused(owner, true);
            f.Director.Update(25f);

            Assert.IsTrue(f.Director.Active.HasValue, "đồng hồ dừng thì không bỏ lỡ");
            Assert.AreEqual(3f, f.Director.Active.Value.Elapsed, 1e-4f);
            Assert.AreEqual(0, f.Save.IncidentScores.Count);

            f.Director.SetClockPaused(owner, false);
            f.Director.Update(21f);

            Assert.IsFalse(f.Director.Active.HasValue, "mở lại đồng hồ thì chạy tiếp tới bỏ lỡ");
            CollectionAssert.AreEqual(new[] { 0 }, f.Save.IncidentScores);
        }

        [Test]
        public void ClockPaused_NoIncident_StillSpawns()
        {
            var f = Make();
            f.Director.SetPresent(true);
            f.Director.SetClockPaused(new object(), true);

            f.Director.Update(60f);

            Assert.IsTrue(f.Director.Active.HasValue, "chủ dừng không chặn sinh");
        }

        // Review Focus 4: hai chủ; vào trận (Cancel) huỷ sự cố không tính điểm dù đồng hồ đang dừng.
        [Test]
        public void ClockPaused_TwoOwners_AndCancel()
        {
            var f = Spawned();
            var a = new object();
            var b = new object();
            f.Director.Update(2f);
            f.Director.SetClockPaused(a, true);
            f.Director.SetClockPaused(b, true);

            f.Director.SetClockPaused(a, false);
            f.Director.Update(5f);
            Assert.AreEqual(2f, f.Director.Active.Value.Elapsed, 1e-4f, "còn chủ b nên đồng hồ vẫn đứng");

            f.Director.SetClockPaused(b, false);
            f.Director.Update(1f);
            Assert.AreEqual(3f, f.Director.Active.Value.Elapsed, 1e-4f, "hết chủ thì chạy");

            f.Director.SetClockPaused(a, true);
            f.Director.Cancel();
            Assert.IsFalse(f.Director.Active.HasValue);
            Assert.AreEqual(0, f.Save.IncidentScores.Count);

            Assert.Throws<System.ArgumentNullException>(() => f.Director.SetClockPaused(null, true));
        }

        [Test]
        public void Outcome_IsRecordedInQuality()
        {
            var f = Make();
            f.Director.SetPresent(true);

            f.Director.Update(60f);
            f.Director.Resolve();
            f.Director.Update(60f);
            f.Director.Update(10f);
            f.Director.Resolve();
            f.Director.Update(60f);
            f.Director.Update(21f);

            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, f.Save.IncidentScores);
            Assert.AreEqual(40.0 * (2 + 1 + 0) / 2 / 10, f.Quality.IncidentPoints, 1e-9);
        }
    }
}
