using System;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    // Cấu hình mẫu như RestaurantSimulationTests: món 20 Coin nấu 5 giây, khách đầu trả tiền ở t = 27,5 khi nhân viên chỉ số 0.
    public class RestaurantServiceTests
    {
        private sealed class Fixture
        {
            public RestaurantService Service;
            public PlayerSave Save;
            public Wallet Wallet;
            public Roster Roster;
            public FakeClock Clock;
            public Func<bool> Persist;
            public int Persists;
        }

        // Một chỗ dựng duy nhất: Task 10, 11, 13 chỉ phải sửa ở đây.
        private static Fixture Make(System.Random random = null, RestaurantConfig config = null, bool staffed = true, Func<bool> persist = null, Action<PlayerSave> seed = null, int potionPercent = 0, int extraCharacters = 0)
        {
            var save = new PlayerSave();
            seed?.Invoke(save);
            var workers = new System.Collections.Generic.List<CharacterDefinition>
            {
                RestaurantTestData.Worker("cook0", 0, 0, 0),
                RestaurantTestData.Worker("serve0", 0, 0, 0),
                RestaurantTestData.Worker("cashier0", 0, 0, 0),
            };
            // Người thêm (extra0…) cho test save cũ nhiều nhân viên: có trong catalog và đã sở hữu.
            for (var i = 0; i < extraCharacters; i++) workers.Add(RestaurantTestData.Worker("extra" + i, 0, 0, 0));
            var catalog = TestData.Catalog(workers.ToArray());
            var roster = new Roster(save, catalog);
            foreach (var worker in workers) roster.Add(worker.Id);
            if (staffed)
            {
                roster.AssignStaff("cook0", StaffRole.Cook);
                roster.AssignStaff("serve0", StaffRole.Server);
                roster.AssignStaff("cashier0", StaffRole.Cashier);
            }

            var fixture = new Fixture { Save = save, Wallet = new Wallet(save), Roster = roster, Clock = new FakeClock() };
            fixture.Persist = persist ?? (() => { fixture.Persists++; return true; });
            fixture.Service = new RestaurantService(config ?? RestaurantTestData.Config(), save, fixture.Wallet, roster,
                random ?? new ScriptedRandom(0.99, 0.0, 0.0, 0.0), fixture.Clock, LevelConfigWithPotion(potionPercent), fixture.Persist);
            return fixture;
        }

        // Khách trả tiền gọi Random.Next(100) cho thuốc EXP, mà ScriptedRandom chỉ giả NextDouble: để mặc định 3% thì test đỏ ngẫu nhiên (ví đổi 2 lần). Đặt 0% cho mọi test không nói về thuốc.
        private static LevelConfig LevelConfigWithPotion(int percent)
        {
            var level = ScriptableObject.CreateInstance<LevelConfig>();
            TestData.Edit(level, so => so.FindProperty("_restaurantPotionChancePercent").intValue = percent);
            return level;
        }

        private static void Run(RestaurantService service, float seconds, float dt = 0.1f)
        {
            var steps = Mathf.RoundToInt(seconds / dt);
            for (var i = 0; i < steps; i++) service.Update(dt);
        }

        // Sự cố sinh đúng lúc 66 giây (bếp rảnh: khách ở t = 60 nấu xong lúc 65, khách kế đến lúc 67,5); chọn Cook vì RNG luôn trả 0.
        private static Fixture MakeWithIncidentAt66(Func<bool> persist = null)
        {
            var config = RestaurantTestData.Config(null, RestaurantTestData.Incident(StaffRole.Cook));
            TestData.Edit(config, so =>
            {
                so.FindProperty("_incidentSpawnMin").floatValue = 66f;
                so.FindProperty("_incidentSpawnMax").floatValue = 66f;
            });
            // Không nhân viên: sự cố không tự xử lý, các test dưới đây tự điều khiển.
            return Make(new ScriptedRandom(0.0), config, staffed: false, persist: persist);
        }

        [Test]
        public void OnAppPause_HeartbeatsBeforeAnyPersist()
        {
            var ticksAtPersist = new System.Collections.Generic.List<long>();
            Fixture f = null;
            f = MakeWithIncidentAt66(() => { ticksAtPersist.Add(f.Save.Afk.LastActiveUtcTicks); return true; });
            f.Service.SetPresent(true);
            Run(f.Service, 70f);
            Assert.IsTrue(f.Service.Incidents.Active.HasValue);
            // Lần lưu định kỳ lúc 60 giây đã chạy; chỉ xét lần persist sau OnAppPause.
            ticksAtPersist.Clear();
            var before = f.Save.Afk.LastActiveUtcTicks;
            f.Clock.Advance(TimeSpan.FromMinutes(10));

            // Thứ tự của GameBootstrap: OnAppPause rồi mới Persist.
            f.Service.OnAppPause();
            f.Persist();

            Assert.IsFalse(f.Service.Incidents.Active.HasValue, "vào nền huỷ sự cố");
            Assert.AreEqual(0, f.Save.IncidentScores.Count);
            Assert.AreEqual(1, ticksAtPersist.Count);
            Assert.AreEqual(f.Clock.UtcNow.Ticks, ticksAtPersist[0]);
            Assert.AreNotEqual(before, ticksAtPersist[0]);
            Assert.AreEqual(f.Service.Estimate.CoinsPerSecond, f.Save.Afk.RatePerSecond, 1e-9);
            Assert.Greater(f.Save.Afk.RatePerSecond, 0);
        }

        [Test]
        public void OnAppResume_CatchesUp()
        {
            var f = Make();
            f.Service.OnAppPause();
            f.Clock.Advance(TimeSpan.FromHours(1));

            f.Service.OnAppResume();

            Assert.AreEqual(f.Service.Estimate.CoinsPerSecond * 3600, f.Service.Afk.PendingTheoretical, 1e-6);
            Assert.AreEqual(3600, f.Service.Afk.AccumulatedSeconds, 1e-6);
            // Hai lần mở liên tiếp không cộng đôi.
            f.Service.OnAppResume();
            Assert.AreEqual(3600, f.Service.Afk.AccumulatedSeconds, 1e-6);
        }

        [Test]
        public void ResetRuntime_ClearsPendingAbsence()
        {
            var f = Make();
            f.Service.OnAppPause();
            f.Clock.Advance(TimeSpan.FromHours(1));
            f.Service.OnAppResume();

            f.Service.ResetRuntime();

            Assert.AreEqual(0, f.Service.Afk.TakePendingAbsence());
        }

        [Test]
        public void Autosave_AlsoHeartbeats()
        {
            var ticksAtPersist = new System.Collections.Generic.List<long>();
            Fixture f = null;
            f = Make(persist: () => { ticksAtPersist.Add(f.Save.Afk.LastActiveUtcTicks); return true; });
            f.Clock.Advance(TimeSpan.FromMinutes(1));

            Run(f.Service, 60f);

            Assert.AreEqual(1, ticksAtPersist.Count);
            Assert.AreEqual(f.Clock.UtcNow.Ticks, ticksAtPersist[0], "Heartbeat phải chạy trước persist");
            Assert.AreEqual(f.Service.Estimate.CoinsPerSecond, f.Save.Afk.RatePerSecond, 1e-9);
        }

        [Test]
        public void InvalidConfig_AfkDoesNotAccumulate_AndKeepsExistingPending()
        {
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, "_dishes");
            var clock = new FakeClock();
            LogAssert.Expect(LogType.Error, new Regex("RestaurantService: invalid config"));
            var f = Make(config: config, seed: save => save.Afk = new AfkState
            {
                LastActiveUtcTicks = clock.UtcNow.Ticks - TimeSpan.FromHours(1).Ticks,
                RatePerSecond = 2,
                AccumulatedSeconds = 3600,
                PendingTheoretical = 7200,
            });
            var anchor = f.Save.Afk.LastActiveUtcTicks;

            f.Service.OnAppPause();
            f.Clock.Advance(TimeSpan.FromHours(5));
            f.Service.OnAppResume();
            Run(f.Service, 120f);

            Assert.AreEqual(7200, f.Service.Afk.PendingTheoretical);
            Assert.AreEqual(3600, f.Service.Afk.AccumulatedSeconds);
            Assert.AreEqual(2, f.Save.Afk.RatePerSecond);
            Assert.AreEqual(anchor, f.Save.Afk.LastActiveUtcTicks);
            Assert.AreEqual(0, f.Service.Afk.TakePendingAbsence());
        }

        [Test]
        public void Presence_SpawnsIncidentAndBlocksStation_ThroughService()
        {
            var f = MakeWithIncidentAt66();
            f.Service.SetPresent(true);

            Run(f.Service, 65f);
            Assert.IsFalse(f.Service.Incidents.Active.HasValue, "chưa tới 66 giây");
            Run(f.Service, 5f);

            Assert.AreEqual(StaffRole.Cook, f.Service.Incidents.Active.Value.Role);
            var customers = f.Service.Simulation.Customers;
            Assert.IsTrue(customers.Any(c => c.State == CustomerState.WaitingForCook), "khách đến sau 66 giây không được nấu");
            Assert.IsFalse(customers.Any(c => c.State == CustomerState.Cooking));
        }

        [Test]
        public void ResetRuntime_CancelsIncidentAndUnblocks()
        {
            var f = MakeWithIncidentAt66();
            f.Service.SetPresent(true);
            Run(f.Service, 70f);
            Assert.IsTrue(f.Service.Incidents.Active.HasValue);

            f.Service.ResetRuntime();

            Assert.IsFalse(f.Service.Incidents.Active.HasValue);
            Assert.AreEqual(0, f.Save.IncidentScores.Count, "huỷ không tính điểm");
            // Khách đầu sau Reset đến lúc 7,5 giây và nấu xong lúc 12,5: tới 14 giây phải đã qua bước nấu.
            Run(f.Service, 14f);
            Assert.IsTrue(f.Service.Simulation.Customers.Any(c => c.State != CustomerState.WaitingForCook && c.State != CustomerState.WaitingForTable),
                "bếp phải mở lại sau Reset");
        }

        [Test]
        public void RecordPresence_OnlyWhenPresent()
        {
            var f = Make();

            f.Service.Update(10f);
            Assert.AreEqual(0, f.Service.Quality.TodaySeconds, 1e-9);

            f.Service.SetPresent(true);
            f.Service.Update(10f);
            Assert.AreEqual(10, f.Service.Quality.TodaySeconds, 1e-9);

            f.Service.SetPresent(false);
            f.Service.Update(10f);
            Assert.AreEqual(10, f.Service.Quality.TodaySeconds, 1e-9);
        }

        [Test]
        public void CustomerPaid_AddsCoinToWallet_ExactlyOnce()
        {
            var f = Make();
            var changes = 0;
            f.Wallet.Changed += () => changes++;

            Run(f.Service, 30f);

            Assert.AreEqual(1, f.Service.Simulation.Served);
            Assert.AreEqual(20, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, changes);
        }

        // Thuốc rơi (100%) không được làm khách trả tiền hai lần: Coin đúng một lần giá món, thuốc đúng 1, ví báo đổi hai lần hợp lệ (Coin rồi thuốc).
        [Test]
        public void CustomerPaid_WithPotionDrop_PaysCoinOnce_AndAddsOnePotion()
        {
            var f = Make(potionPercent: 100);
            var changes = 0;
            f.Wallet.Changed += () => changes++;

            Run(f.Service, 30f);

            Assert.AreEqual(1, f.Service.Simulation.Served);
            Assert.AreEqual(20, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, f.Wallet.Get(CurrencyType.ExpPotion));
            Assert.AreEqual(2, changes);
        }

        // Save cũ có tới 9 nhân viên (ô nâng cấp 3 mỗi vai): nạp xong chỉ còn MaxStaff người đầu, nhân vật không mất, và lưu lại.
        [Test]
        public void OldSave_WithNineStaff_IsTrimmedToMaxStaff_AndPersisted()
        {
            var ids = new[] { "cook0", "serve0", "cashier0", "extra0", "extra1", "extra2", "extra3", "extra4", "extra5" };
            var f = Make(staffed: false, extraCharacters: 6, seed: save =>
            {
                foreach (var id in ids) save.Staff.Add(new StaffAssignment { CharacterId = id, Role = StaffRole.Cook });
            });

            Assert.AreEqual(5, f.Save.Staff.Count);
            CollectionAssert.AreEqual(ids.Take(5).ToArray(), f.Save.Staff.Select(s => s.CharacterId).ToArray());
            Assert.AreEqual(9, f.Roster.GetOwned().Count, "không mất nhân vật nào");
            Assert.AreEqual(5, f.Service.Staffing.Count);
            Assert.Greater(f.Persists, 0, "đã lưu lại");
        }

        // Id lạ (server có nhân vật mới hơn client) không phải nhân viên: không tính vào Count, không chiếm ô, không bị gỡ khỏi save.
        [Test]
        public void StaffWithUnknownIds_AreNotCounted_NorTrimmed()
        {
            var ids = new[] { "cook0", "serve0", "cashier0", "x3", "x4", "x5", "x6", "x7", "x8" };
            var f = Make(staffed: false, seed: save =>
            {
                foreach (var id in ids) save.Staff.Add(new StaffAssignment { CharacterId = id, Role = StaffRole.Cook });
            });

            Assert.AreEqual(3, f.Service.Staffing.Count, "chỉ ba người có trong catalog");
            Assert.AreEqual(9, f.Save.Staff.Count, "id lạ giữ nguyên trong save");
            Assert.AreEqual(0, f.Persists, "không có gì bị cắt nên không lưu");
        }

        [Test]
        public void TrimStaff_KeepsUnknownIds_DropsOnlyRealStaffBeyondMax()
        {
            var f = Make(staffed: false, extraCharacters: 3, seed: save =>
            {
                foreach (var id in new[] { "ghost1", "cook0", "serve0", "ghost2", "cashier0", "extra0", "extra1", "extra2" })
                    save.Staff.Add(new StaffAssignment { CharacterId = id, Role = StaffRole.Cook });
            });

            CollectionAssert.AreEqual(new[] { "ghost1", "cook0", "serve0", "ghost2", "cashier0", "extra0", "extra1" },
                f.Save.Staff.Select(s => s.CharacterId).ToArray(), "đủ 5 người thật (đầu danh sách); extra2 bị gỡ, id lạ ở nguyên chỗ");
            Assert.AreEqual(5, f.Service.Staffing.Count);
        }

        // L-003: lưu lỗi (trả false hoặc ném) lúc cắt nhân viên không được làm constructor ném; bộ nhớ vẫn cắt, lần lưu sau sẽ mang theo.
        [TestCase(false)]
        [TestCase(true)]
        public void TrimStaff_PersistFails_DoesNotThrow_StillTrimsInMemory(bool throws)
        {
            if (throws) LogAssert.Expect(LogType.Warning, new Regex("save after trimming staff failed"));
            else LogAssert.Expect(LogType.Warning, new Regex("save after trimming staff did not complete"));
            Func<bool> persist = throws ? () => throw new InvalidOperationException("disk full") : () => false;

            var f = Make(staffed: false, extraCharacters: 6, persist: persist, seed: save =>
            {
                foreach (var id in new[] { "cook0", "serve0", "cashier0", "extra0", "extra1", "extra2", "extra3", "extra4", "extra5" })
                    save.Staff.Add(new StaffAssignment { CharacterId = id, Role = StaffRole.Cook });
            });

            Assert.AreEqual(5, f.Save.Staff.Count);
        }

        [Test]
        public void StaffInBattleTeam_KeepsWorkingAndEarning()
        {
            var f = Make();
            var estimate = f.Service.Estimate.CoinsPerSecond;
            Assert.Greater(estimate, 0);

            // Khách đầu đang được nấu thì người nấu được thêm vào đội chiến đấu: vẫn ở quán (user 2026-12-03).
            Run(f.Service, 10f);
            Assert.AreEqual(CustomerState.Cooking, f.Service.Simulation.Customers[0].State);
            var before = f.Wallet.Get(CurrencyType.Coin);
            Assert.IsTrue(f.Roster.AddToTeam("cook0"));

            Assert.AreEqual(estimate, f.Service.Estimate.CoinsPerSecond, 1e-9);
            Assert.AreEqual(CustomerState.Cooking, f.Service.Simulation.Customers[0].State);

            Run(f.Service, 60f);
            Assert.Greater(f.Service.Simulation.Served, 0);
            Assert.Greater(f.Wallet.Get(CurrencyType.Coin), before);
        }

        [Test]
        public void NoStaff_RestaurantStillServesAtBaseSpeed()
        {
            var f = Make(staffed: false);
            Assert.AreEqual(0, f.Service.Staffing.Count);

            Run(f.Service, 60f);

            Assert.Greater(f.Service.Simulation.Served, 0);
            Assert.Greater(f.Wallet.Get(CurrencyType.Coin), 0);
        }

        [Test]
        public void IncidentWithStaff_ResolvesItselfAndCountsAsOnTime()
        {
            var config = RestaurantTestData.Config(null, RestaurantTestData.Incident(StaffRole.Cook));
            TestData.Edit(config, so =>
            {
                so.FindProperty("_incidentSpawnMin").floatValue = 66f;
                so.FindProperty("_incidentSpawnMax").floatValue = 66f;
            });
            var f = Make(new ScriptedRandom(0.0), config, staffed: true);
            f.Service.SetPresent(true);

            Run(f.Service, 66.5f);
            Assert.IsTrue(f.Service.Incidents.Active.HasValue, "vừa sinh");
            Assert.AreEqual(3, f.Service.Staffing.Count);

            // Ba người: 6 ÷ 3 = 2 giây.
            Run(f.Service, 2.5f);

            Assert.IsFalse(f.Service.Incidents.Active.HasValue);
            CollectionAssert.AreEqual(new[] { 2 }, f.Save.IncidentScores);
        }

        [Test]
        public void RosterChanged_RebuildsProfile_AndRaisesProfileChanged()
        {
            var f = Make(staffed: false);
            var raised = 0;
            f.Service.ProfileChanged += () => raised++;
            Assert.IsNull(f.Service.Profile.Workers(StaffRole.Cook)[0].CharacterId, "trạm trống: người tốc độ gốc");

            f.Roster.AssignStaff("cook0", StaffRole.Cook);

            Assert.AreEqual(1, raised);
            Assert.AreEqual("cook0", f.Service.Profile.Workers(StaffRole.Cook)[0].CharacterId);
            // Mô phỏng cũng nhận hồ sơ mới, không chỉ service: một người phụ cả ba trạm.
            Assert.AreEqual("cook0", f.Service.Simulation.Workers[0].CharacterId);
        }

        // Review: cấu hình lỗi không được làm Awake của Boot ném lỗi (game kẹt ở Boot, Gacha cũng không vào được).
        [Test]
        public void InvalidConfig_NegativeBaseTables_DoesNotThrow_AndIsNotRunning()
        {
            var config = RestaurantTestData.Config();
            TestData.Edit(config, so => so.FindProperty("_baseTables").intValue = -1);

            LogAssert.Expect(LogType.Error, new Regex("RestaurantService: invalid config"));
            Fixture f = null;
            Assert.DoesNotThrow(() => f = Make(config: config));

            Assert.IsFalse(f.Service.IsRunning);
            Assert.DoesNotThrow(() => Run(f.Service, 5f));
        }

        [Test]
        public void ResetRuntime_RaisesRuntimeResetOnce_EvenWhenAHandlerThrows()
        {
            var f = Make();
            var calls = 0;
            f.Service.RuntimeReset += () => throw new InvalidOperationException("boom");
            f.Service.RuntimeReset += () => calls++;

            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            f.Service.ResetRuntime();

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void InvalidConfig_IsNotRunning_UpdateDoesNotThrow_EstimateZero()
        {
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, "_dishes");

            LogAssert.Expect(LogType.Error, new Regex("RestaurantService: invalid config"));
            var f = Make(config: config);

            Assert.IsFalse(f.Service.IsRunning);
            Assert.DoesNotThrow(() => Run(f.Service, 120f));
            Assert.AreEqual(0, f.Service.Estimate.CoinsPerSecond);
            Assert.AreEqual(0, f.Service.Simulation.Customers.Count);
            Assert.AreEqual(0, f.Persists);
        }

        [Test]
        public void ResetRuntime_ClearsSimulationAndCounters()
        {
            var f = Make();
            Run(f.Service, 30f);
            Assert.AreEqual(1, f.Service.Simulation.Served);

            f.Service.ResetRuntime();

            Assert.AreEqual(0, f.Service.Simulation.Served);
            Assert.AreEqual(0, f.Service.Simulation.Abandoned);
            Assert.AreEqual(0, f.Service.Simulation.Customers.Count);
            // Đồng hồ lưu định kỳ cũng về 0: 30 + 59,9 giây mà không xoá sẽ đã lưu một lần.
            Run(f.Service, 59.9f);
            Assert.AreEqual(0, f.Persists);
        }

        [Test]
        public void Update_Autosaves_EveryAutosaveSeconds()
        {
            var f = Make();

            Run(f.Service, 59.9f);
            Assert.AreEqual(0, f.Persists);

            f.Service.Update(0.1f);
            Assert.AreEqual(1, f.Persists);

            // Lần kế tiếp cũng phải cách đủ 60 giây, không lưu mỗi khung sau lần đầu.
            Run(f.Service, 59.9f);
            Assert.AreEqual(1, f.Persists);
            f.Service.Update(0.1f);
            Assert.AreEqual(2, f.Persists);
        }

        [Test]
        public void Autosave_PersistFailure_DoesNotThrow_AndRetriesNextInterval()
        {
            var calls = 0;
            var f = Make(persist: () => { calls++; return calls > 1 ? true : throw new System.IO.IOException("disk locked"); });

            LogAssert.Expect(LogType.Warning, new Regex("RestaurantService: autosave"));
            Assert.DoesNotThrow(() => Run(f.Service, 60f));
            Assert.AreEqual(1, calls);

            Run(f.Service, 60f);
            Assert.AreEqual(2, calls);
        }

        [Test]
        public void Estimate_WithoutStaff_StillPositive_AndSameAfterStaffing()
        {
            var f = Make(staffed: false);
            var empty = f.Service.Estimate.CoinsPerSecond;
            Assert.Greater(empty, 0);

            f.Roster.AssignStaff("cook0", StaffRole.Cook);
            f.Roster.AssignStaff("serve0", StaffRole.Server);
            f.Roster.AssignStaff("cashier0", StaffRole.Cashier);

            Assert.GreaterOrEqual(f.Service.Estimate.CoinsPerSecond, empty);
        }

        [Test]
        public void BuyUpgrade_TakesEffectInSimulation_Immediately()
        {
            var tables = RestaurantTestData.Upgrade("up_tables", UpgradeEffect.Tables, RestaurantTestData.Level(4, 300, 5));
            var f = Make(config: RestaurantTestData.Config(RestaurantTestData.UpgradeCatalog(tables)));
            f.Wallet.Add(CurrencyType.Coin, 300);
            f.Wallet.Add(CurrencyType.Material, 5);
            var raised = 0;
            f.Service.ProfileChanged += () => raised++;
            Assert.AreEqual(3, f.Service.Profile.Tables);

            var result = f.Service.Upgrades.TryBuy("up_tables");

            // Không Update: hồ sơ phải đổi ngay khi mua, không đợi khung kế tiếp.
            Assert.AreEqual(UpgradeBuyStatus.Success, result.Status);
            Assert.AreEqual(4, f.Service.Profile.Tables);
            Assert.AreEqual(1, raised);
            Assert.AreEqual(1, f.Persists);
        }

        [Test]
        public void RestaurantService_UpgradeTables_ResolvesNewTableCell()
        {
            var tables = RestaurantTestData.Upgrade("up_tables", UpgradeEffect.Tables, RestaurantTestData.Level(4, 300, 5));
            var f = Make(config: RestaurantTestData.Config(RestaurantTestData.UpgradeCatalog(tables)));
            f.Wallet.Add(CurrencyType.Coin, 300);
            f.Wallet.Add(CurrencyType.Material, 5);
            var changed = 0;
            f.Service.Furniture.Changed += () => changed++;
            Assert.AreEqual(3, f.Service.Furniture.Layout().FindAll(p => p.Def.Kind == FurnitureKind.Table).Count);

            f.Service.Upgrades.TryBuy("up_tables");

            var layout = f.Service.Furniture.Layout();
            var fourth = layout.Find(p => p.Def.Kind == FurnitureKind.Table && p.Index == 3);
            Assert.AreEqual(4, layout.FindAll(p => p.Def.Kind == FurnitureKind.Table).Count);
            Assert.AreEqual((6, 5), (fourth.Col, fourth.Row));
            Assert.AreEqual(1, changed, "view is told to redraw");
        }

        [Test]
        public void RestaurantService_Quality_UsesDecorFromFurniture()
        {
            var f = Make();
            f.Wallet.Add(CurrencyType.Coin, 1000);
            Assert.AreEqual(0, f.Service.Quality.Decor, 1e-9);

            f.Service.Furniture.Buy("shelf", place: true);

            Assert.AreEqual(5, f.Service.Quality.Decor, 1e-9);
            Assert.AreEqual(5, f.Service.Quality.Total, 1e-9);
        }

        [Test]
        public void RestaurantService_WithMigratedConfig_IsRunning() => Assert.IsTrue(Make().Service.IsRunning);

        [Test]
        public void Clamp_CapsAtHalfSecond()
        {
            Assert.AreEqual(0.1f, RestaurantRunner.Clamp(0.1f));
            Assert.AreEqual(0.5f, RestaurantRunner.Clamp(5f));
        }

        [Test]
        public void ResetRuntime_AfterSaveOverwritten_WeatherIsClear()
        {
            var f = Make();
            f.Service.Weather.ForceRain();
            var changes = 0;
            f.Service.Weather.Changed += () => changes++;

            // Như GameSession.ResetToDefaults: ghi đè PlayerSave tại chỗ.
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), f.Save);
            f.Service.ResetRuntime();

            Assert.IsFalse(f.Service.Weather.IsRaining);
            Assert.AreEqual(1, f.Service.Weather.ArrivalSlowdown);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void Rain_DoesNotChangeAfkOrIncomeEstimate()
        {
            double Afk(bool rain)
            {
                var f = Make();
                var before = f.Service.Estimate.CoinsPerSecond;
                if (rain) f.Service.Weather.ForceRain();
                Assert.AreEqual(before, f.Service.Estimate.CoinsPerSecond);
                f.Service.OnAppPause();
                f.Clock.Advance(TimeSpan.FromHours(1));
                f.Service.OnAppResume();
                return f.Service.Afk.PendingTheoretical;
            }

            Assert.AreEqual(Afk(false), Afk(true), 1e-9);
        }

        [Test]
        public void Update_RainChangesArrivalSlowdown()
        {
            var f = Make();
            f.Service.Update(0.1f);
            Assert.AreEqual(1, f.Service.Simulation.ArrivalSlowdown);

            f.Service.Weather.ForceRain();
            f.Service.Update(0.1f);
            Assert.AreEqual(2, f.Service.Simulation.ArrivalSlowdown);

            f.Service.Weather.ForceClear();
            f.Service.Update(0.1f);
            Assert.AreEqual(1, f.Service.Simulation.ArrivalSlowdown);
        }

        [Test]
        public void OnAppResume_AfterTenMinutesAway_ResetsWeatherCounters()
        {
            var f = Make();
            f.Save.Weather.ContinuousSeconds = 3000;
            f.Save.Weather.SecondsSinceRoll = 100;

            f.Service.OnAppPause();
            f.Clock.Advance(TimeSpan.FromMinutes(10));
            f.Service.OnAppResume();

            Assert.AreEqual(0, f.Save.Weather.ContinuousSeconds);
            Assert.AreEqual(0, f.Save.Weather.SecondsSinceRoll);
        }

        [Test]
        public void OnAppPause_StampsWeatherHeartbeat()
        {
            var f = Make();
            f.Save.Weather.ContinuousSeconds = 3000;
            f.Clock.Advance(TimeSpan.FromMinutes(9));

            f.Service.OnAppPause();
            f.Clock.Advance(TimeSpan.FromMinutes(9));
            f.Service.OnAppResume();

            Assert.AreEqual(3000, f.Save.Weather.ContinuousSeconds, "vắng 9 phút kể từ mốc nền, chưa đủ để xoá");
        }

        // L-016: cấu hình hỏng thì CatchUp thời tiết không chạy (AwayResetMinutes = 0 sẽ xoá bộ đếm và ghi mốc).
        [Test]
        public void InvalidConfig_DoesNotTouchWeatherSave()
        {
            var config = RestaurantTestData.Config();
            TestData.Edit(config, so => so.FindProperty("_awayResetMinutes").floatValue = 0f);

            LogAssert.Expect(LogType.Error, new Regex("RestaurantService: invalid config"));
            var f = Make(config: config, seed: save => save.Weather.ContinuousSeconds = 3000);

            Assert.IsFalse(f.Service.IsRunning);
            Assert.AreEqual(3000, f.Save.Weather.ContinuousSeconds);
            Assert.AreEqual(0, f.Save.Weather.LastActiveUtcTicks);
        }
    }
}
