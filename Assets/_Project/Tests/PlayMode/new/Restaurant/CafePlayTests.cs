using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Playtest;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Quán mới (Task 7) chơi được một vòng trên save tạm và LocalGameServer: xây, tua giờ, thu, nấu, khách mua, Coin tăng.
    public class CafePlayTests
    {
        private const float SceneTimeout = 30f, StepTimeout = 15f, SaleTimeout = 60f;
        private const string PerfFile = "D:/bdp_BunDauPeo/perf-cafe.txt";

        private string _dir;
        private LocalGameServer _server;
        private bool _refused;
        private bool _useUgs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-cafe-" + Path.GetRandomFileName());
            yield return null;
            _useUgs = GameBootstrap.UseUgsInEditor;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
            GameBootstrap.AccountFactory = () => new LocalAccountService("local-player");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break;
            CafeView.SetNewCafe(false);
            ChessSteps.RestoreTuning();
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameBootstrap.AccountFactory = null;
            GameBootstrap.UseUgsInEditor = _useUgs;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay", "WaitOverlay", "AccountBoxes", "InventoryPanel" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            var game = SceneManager.GetActiveScene();
            if (game.name == "CafePlayEmpty") yield break; // test trước đã dọn, test này bị bỏ qua
            SceneManager.SetActiveScene(SceneManager.CreateScene("CafePlayEmpty"));
            if (game.isLoaded) yield return SceneManager.UnloadSceneAsync(game);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string what, float timeout = StepTimeout)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail($"{timeout}s chờ {what}. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }

            yield return null;
        }

        private static IEnumerator Click(Func<Button> find, string what)
        {
            yield return WaitUntil(() => find() is { } b && b.isActiveAndEnabled && b.interactable, what);
            var deadline = Time.realtimeSinceStartup + 5f;
            var result = UiDriver.Click(find(), what);
            while (result.Status == ClickStatus.Blocked && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                result = UiDriver.Click(find(), what);
            }

            Assert.AreEqual(ClickStatus.Clicked, result.Status, result.ToString());
            yield return null;
        }

        private static IEnumerator Click(string name) => Click(() => UiDriver.FindButtons(name).FirstOrDefault(), name);

        private static IEnumerator Ok(Task<bool> task)
        {
            yield return new WaitUntil(() => task.IsCompleted);
            Assert.IsTrue(task.Result);
        }

        private static IEnumerator Ok(Task<CommandCode?> task)
        {
            yield return new WaitUntil(() => task.IsCompleted);
            Assert.AreEqual(CommandCode.Ok, task.Result);
        }

        private static BuildingView ViewOf(string id) =>
            Object.FindObjectsByType<BuildingView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(v => v.Id == id);

        private static T Popup<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

        // Vào quán, bật quán mới, đủ cấp và Coin, đã xây Bếp cùng 3 farm và tua 4 giờ.
        private static IEnumerator BootWithBuildings()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == TitleView.TitleScene, "màn tiêu đề", SceneTimeout);
            yield return TitleDriver.TapToEnter(StepTimeout);
            yield return WaitUntil(() => SceneManager.GetActiveScene().name == "Restaurant", "màn quán", SceneTimeout);

            var dev = ServiceLocator.Get<DevCommands>();
            yield return Ok(dev.AddPlayerLevelsAsync(12));
            yield return Ok(dev.AddCoinAsync(50_000));
            Object.FindFirstObjectByType<GameBootstrap>().Session.SetLanguage(Language.Vi);
            var levelUp = Object.FindFirstObjectByType<LevelUpPopupView>();
            yield return WaitUntil(() => levelUp.IsOpen, "hộp lên cấp");
            levelUp.Close();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsNull(GameObject.Find("CafeWorld"), "the old screen is the default");
            CafeView.SetNewCafe(true);
            yield return null;
            Assert.IsNotNull(GameObject.Find("CafeWorld"));
            Assert.IsNull(GameObject.Find("World"), "the old world is hidden");
            Assert.IsNull(GameObject.Find("InfoBar"), "the old income line is hidden");

            var cafe = ServiceLocator.Get<CafeService>();
            foreach (var building in ServiceLocator.Get<CafeConfig>().Buildings) yield return Ok(cafe.BuildBuilding(building.Id));
            yield return Ok(dev.SkipCafeTimeAsync(4 * 3600));
            cafe.Tick();
            yield return null;
        }

        private static IEnumerator Look(string buildingId)
        {
            var camera = Object.FindFirstObjectByType<CafeCamera>();
            camera.FocusOn(ViewOf(buildingId).BubblePoint);
            yield return null;
            yield return null;
        }

        // Nguyên liệu món hot đầu bảng: farm nào có thì thu bằng bong bóng, thiếu thì lệnh DEV tặng.
        private static IEnumerator Collect(CafeService cafe, CafeConfig config, Inventory inventory)
        {
            foreach (var building in config.Buildings.Where(b => b.Kind != BuildingKind.Kitchen))
            {
                var before = inventory.Count(building.ItemId);
                Assert.Greater(cafe.Ready(building.Id), 0, building.Id);
                yield return Look(building.Id);
                yield return Click(() => ViewOf(building.Id).Bubble, "bong bóng " + building.Id);
                yield return WaitUntil(() => inventory.Count(building.ItemId) > before, "thu " + building.Id);
                Assert.Less(cafe.Ready(building.Id), 2, building.Id + " is emptied");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Cafe_BuildCollectCookSell_CoinGoesUp()
        {
            yield return BootWithBuildings();
            var cafe = ServiceLocator.Get<CafeService>();
            var config = ServiceLocator.Get<CafeConfig>();
            var inventory = ServiceLocator.Get<Inventory>();
            var wallet = ServiceLocator.Get<Wallet>();
            var dev = ServiceLocator.Get<DevCommands>();
            yield return Collect(cafe, config, inventory);

            var dish = config.Dish(cafe.HotDishes[0]);
            foreach (var need in dish.ToData().Ingredients) yield return Ok(dev.GrantItemAsync(need.Id, 10 * need.Count));

            yield return Click("TrendBoard_PH_300x240");
            yield return Click(() => UiDriver.FindButtons("DishCookButton_PH_300x92").OrderBy(b => b.transform.position.x).FirstOrDefault(), "Nấu ở thẻ đầu");
            yield return Click("CookButton_PH_480x112");
            yield return WaitUntil(() => cafe.State.CookSlots[0].DishId == dish.Id, "mẻ đầu vào chỗ 1");
            Assert.AreEqual(config.Buildings[0].Levels[0].Portions, cafe.State.CookSlots[0].Count, "a full batch by default");
            Popup<KitchenPopup>().Close();

            // Mẻ đầu 10 giây. Tua 1 giờ thì chạy test sau 23 giờ sẽ qua nửa đêm, món thành thư món thừa.
            yield return Ok(dev.SkipCafeTimeAsync(60));
            cafe.Tick();
            yield return WaitUntil(() => cafe.CounterOf(dish.Id) > 0, "món ra quầy");
            Object.FindFirstObjectByType<CafeCamera>().FocusOn(CafeCamera.Home);

            var coin = wallet.Get(CurrencyType.Coin);
            var serverCoin = _server.State.Coin;
            yield return WaitUntil(() => wallet.Get(CurrencyType.Coin) >= coin + dish.Price, "khách mua món đầu tiên", SaleTimeout);
            yield return WaitUntil(() => _server.State.Coin >= serverCoin + dish.Price, "server cộng Coin", SaleTimeout);

            CafeView.SetNewCafe(false);
            yield return null;
            Assert.IsNotNull(GameObject.Find("World"), "the old screen comes back");
            Assert.IsNull(GameObject.Find("CafeWorld"));
        }

        private static PlayerSave Save => Object.FindFirstObjectByType<GameBootstrap>().Session.Save;

        private static Button CardOf(string id) =>
            Object.FindObjectsByType<BuildCardView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(c => c.Id == id)?.Button;

        // Đặt một chậu cây bằng nút thật, rồi nạp lại màn: cây còn đúng chỗ, trong file save cũng có.
        [UnityTest, Timeout(240000)]
        public IEnumerator BuildMode_PlaceDecor_SurvivesReload()
        {
            yield return BootWithBuildings();
            var cafe = ServiceLocator.Get<CafeService>();
            Save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 1 });

            yield return Click("BuildButton_PH_110x110");
            yield return Click("BuildTabIndoor_PH_252x60");
            yield return Click(() => CardOf("plant"), "thẻ chậu cây");
            yield return Click("BuildOk_PH_72x72");
            var placed = cafe.Home.Placed.Single();
            Assert.AreEqual(("plant", (int)CafeArea.Floor1), (placed.DefId, placed.Area));
            Assert.IsNull(CardOf("plant"), "món cuối đã đặt thì thẻ mất");
            var blocked = (bool[])typeof(CafeView).GetField("_blocked", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Object.FindFirstObjectByType<CafeView>());
            Assert.IsTrue(blocked[placed.Row * CafeLayout.FloorSize + placed.Col], "khách tìm đường vòng qua món vừa đặt");
            yield return Click("BuildDone_PH_260x80");
            Assert.IsNull(GameObject.Find("BuildBarRoot"));

            var old = Object.FindFirstObjectByType<CafeView>();
            SceneManager.LoadScene("Restaurant");
            yield return WaitUntil(() => Object.FindFirstObjectByType<CafeView>() is { } view && view != old, "màn quán nạp lại", SceneTimeout);
            var again = ServiceLocator.Get<CafeService>().Home.Placed.Single();
            Assert.AreEqual((placed.DefId, placed.Col, placed.Row, placed.Rotation), (again.DefId, again.Col, again.Row, again.Rotation));
            Assert.AreEqual(1, new SaveService(Path.Combine(_dir, "save.json")).Load().Home.Placed.Count, "trong file save");
            var piece = GameObject.Find("CafeWorld/Decor").GetComponentsInChildren<SpriteRenderer>().Single();
            Assert.AreEqual(CafeSorting.OrderOf(CafeLayout.FloorToWorld(new Vector2Int(placed.Col, placed.Row))), piece.sortingOrder, "vẽ đúng ô");
        }

        // Mèo khách đầu tiên tới ngay, giao đồ thì truyện chạy, xem xong còn nút xem lại.
        [UnityTest, Timeout(240000)]
        public IEnumerator Guest_DeliverQuest_PlaysStory()
        {
            yield return BootWithBuildings();
            var guest = ServiceLocator.Get<CafeConfig>().Guests[0];
            var visits = ServiceLocator.Get<GuestVisits>();
            Assert.IsTrue(visits.HasMark(guest));
            foreach (var need in guest.Quests[0].Needs) yield return Ok(ServiceLocator.Get<DevCommands>().GrantItemAsync(need.Id, need.Count));

            var popup = Popup<GuestQuestPopup>();
            popup.Open(guest);
            yield return Click("QuestMain_PH_420x100");
            var story = Popup<StoryPlayerPopup>();
            yield return WaitUntil(() => story.IsOpen, "truyện mở sau khi giao");
            Assert.AreEqual(1, visits.Progress(guest).QuestsDone);
            yield return Click("StorySkipButton");
            yield return WaitUntil(() => !story.IsOpen, "bỏ qua truyện");
            Assert.IsTrue(popup.IsOpen, "về lại nhiệm vụ kế");
            yield return Click("ReplayStory_PH_400x100");
            yield return WaitUntil(() => story.IsOpen, "xem lại truyện");
        }

        // Ảnh Task 8-12 ở 16:9 và 20:9. Bật bằng BDP_PERF=1 (ảnh qc-*.png).
        [UnityTest, Timeout(300000)]
        public IEnumerator Cafe_BuildFishGuestMail_Shots()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BDP_PERF"))) Assert.Ignore("đặt BDP_PERF=1 để chụp ảnh Task 8-12");
            yield return BootWithBuildings();
            var cafe = ServiceLocator.Get<CafeService>();
            var config = ServiceLocator.Get<CafeConfig>();
            var dev = ServiceLocator.Get<DevCommands>();
            var guest = config.Guests[0];
            var camera = Object.FindFirstObjectByType<CafeCamera>();
            foreach (var fish in config.Fishing.Fish) yield return Ok(dev.GrantItemAsync(fish.ItemId, 2));
            foreach (var need in guest.Quests[0].Needs) yield return Ok(dev.GrantItemAsync(need.Id, need.Count));
            foreach (var id in new[] { "plant", "shelf", "yard_tree", "yard_lamp" }) Save.Furniture.Owned.Add(new FurnitureOwned { DefId = id, Count = 3 });
            // Kệ và cây đứng trước mèo khách để thấy đồ mờ đi.
            cafe.Home.Placed.Add(new HomePlacement { DefId = "shelf", Area = (int)CafeArea.Floor1, Col = 12, Row = 9 });
            cafe.Home.Placed.Add(new HomePlacement { DefId = "yard_tree", Area = (int)CafeArea.Yard, Col = 18, Row = 30 });
            CafeView.SetNewCafe(false);
            CafeView.SetNewCafe(true);
            yield return Ok(cafe.UnlockFloor(2));

            foreach (var (suffix, width) in new[] { ("16x9", 1920), ("20x9", 2400) })
            {
                IEnumerator Take(string name)
                {
                    yield return new WaitForSecondsRealtime(0.7f);
                    ScreenCapture1080.Capture($"qc-{name}-{suffix}.png", null, width, 1080);
                }

                camera.Camera.aspect = width / 1080f;
                camera.ZoomBy(0.01f);
                camera.FocusOn(CafeCamera.Home);
                yield return Take("b-lam-mo");

                var bar = Popup<BuildBar>();
                bar.Open();
                yield return Take("g-xay-cong-trinh");
                bar.Mode.ShowTab(BuildTab.Yard);
                bar.Mode.Pick("yard_lamp");
                yield return Take("g-xay-san");
                bar.Mode.ShowTab(BuildTab.Indoor);
                bar.Mode.Pick("plant");
                yield return Take("g2-xay-noi-that");
                bar.Mode.ShowArea(CafeArea.Floor2);
                yield return Take("j-tang-2");
                bar.Close();
                Popup<FloorSwitch>().Pick(CafeArea.Floor1);

                var building = Popup<BuildingPopup>();
                building.Open(CafeRules.FishPondId);
                yield return Take("d-ao-ca");
                building.Close();
                var fishing = Popup<FishingScreen>();
                yield return Ok(fishing.CastAsync());
                yield return Take("d3-cau-ca");
                // Thắng ngay: không phụ thuộc tay người chơi.
                typeof(FishingGame).GetProperty("Result").SetValue(fishing.Game, FishingResult.Caught);
                yield return Take("d4-cau-duoc");
                fishing.Close();
                yield return new WaitForSecondsRealtime(0.6f);
                var sell = Popup<FishSellPopup>();
                sell.Open();
                yield return Take("d5-ban-ca");
                sell.Close();

                var quest = Popup<GuestQuestPopup>();
                quest.Open(guest);
                yield return Take("h-meo-khach");
                quest.Close();
                var story = Popup<StoryPlayerPopup>();
                story.Play(guest.Stories[0], null, guest.Portrait);
                yield return Take("i-truyen");
                yield return Click("StorySkipButton");
                yield return new WaitForSecondsRealtime(0.6f);
            }

            // Thư món thừa: đặt sẵn ở server rồi lấy state về.
            _server.State.RewardMails.Add(new RewardMail
            {
                Id = "qc", SourceKey = "mail.source.leftover", Coin = 462, CreatedUtcTicks = DateTime.UtcNow.Ticks,
                Dishes = { new ItemCount("dish_matcha_latte", 6), new ItemCount("dish_milk_tea", 10) },
            });
            Object.FindFirstObjectByType<GameBootstrap>().Session.ApplyServerState(_server.State.Clone());
            foreach (var (suffix, width) in new[] { ("16x9", 1920), ("20x9", 2400) })
            {
                Popup<MailPage>().Open();
                Popup<MailPage>().GetComponentsInChildren<Text>().First(t => t.name == "Sender" && t.text.Contains("Món thừa"))
                    .GetComponentInParent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(0.7f);
                ScreenCapture1080.Capture($"qc-e2-thu-mon-thua-{suffix}.png", null, width, 1080);
                Popup<MailPage>().Close();
                yield return new WaitForSecondsRealtime(0.6f);
            }
        }

        // Đo ms/khung, GC/khung với 12 khách, 100 món trang trí và chụp khung A, C, D, D2, E, F ở 16:9 và 20:9. Bật bằng BDP_PERF=1 (ghi PerfFile, ảnh qb-*.png).
        [UnityTest, Timeout(300000)]
        public IEnumerator Cafe_TwelveCustomers_Perf_AndShots()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BDP_PERF"))) Assert.Ignore("đặt BDP_PERF=1 để đo quán mới và chụp ảnh");
            yield return BootWithBuildings();
            var cafe = ServiceLocator.Get<CafeService>();
            var config = ServiceLocator.Get<CafeConfig>();
            var dev = ServiceLocator.Get<DevCommands>();
            for (var i = 0; i < 2; i++)
            {
                var dish = config.Dish(cafe.HotDishes[i]);
                foreach (var need in dish.ToData().Ingredients) yield return Ok(dev.GrantItemAsync(need.Id, 10 * need.Count));
                yield return Ok(cafe.CookDish(i, dish.Id, 10));
            }

            yield return Ok(dev.SkipCafeTimeAsync(3600));
            foreach (var need in config.Dish(cafe.HotDishes[0]).ToData().Ingredients) yield return Ok(dev.GrantItemAsync(need.Id, 30 * need.Count));
            yield return Ok(cafe.CookDish(0, cafe.HotDishes[0], 10));

            // Khách vào dồn dập để quán đủ 12 người; bản chép nên không đụng asset.
            var view = Object.FindFirstObjectByType<CafeView>();
            // 100 món ngoài sân, chép thẳng vào bố cục.
            for (var i = 0; i < 100; i++)
                cafe.Home.Placed.Add(new HomePlacement { DefId = "yard_flower", Area = (int)CafeArea.Yard, Col = i % 20, Row = 36 + i / 20 });
            CafeView.SetNewCafe(false);
            CafeView.SetNewCafe(true);
            Assert.AreEqual(100, GameObject.Find("CafeWorld/Decor").GetComponentsInChildren<SpriteRenderer>().Length);
            var busy = Object.Instantiate(config);
            typeof(CafeConfig).GetField("_customerIntervalSeconds", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(busy, 0.5f);
            var flow = new CustomerFlow(busy, new System.Random(7));
            var bought = typeof(CafeView).GetMethod("OnBought", BindingFlags.Instance | BindingFlags.NonPublic);
            flow.Bought += (Action<CafeCustomer, string>)Delegate.CreateDelegate(typeof(Action<CafeCustomer, string>), view, bought);
            typeof(CafeView).GetField("_flow", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, flow);
            yield return WaitUntil(() => flow.Customers.Count == config.MaxCustomers, "đủ 12 khách", SaleTimeout);

            using (var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count"))
            {
                yield return null;
                const int frames = 300;
                long total = 0, worst = 0, batch = 0;
                var fewest = int.MaxValue;
                var start = Time.realtimeSinceStartup;
                for (var i = 0; i < frames; i++)
                {
                    yield return null;
                    total += gc.LastValue;
                    worst = Math.Max(worst, gc.LastValue);
                    batch += batches.LastValue;
                    fewest = Math.Min(fewest, flow.Customers.Count);
                }

                var line = $"Cafe {fewest}-{config.MaxCustomers} khách: {(Time.realtimeSinceStartup - start) * 1000f / frames:F2} ms/khung, GC {total / (double)frames:F0} B/khung (cao nhất {worst} B), batches {batch / frames}";
                File.AppendAllText(PerfFile, line + "\n");
                Debug.Log(line);
            }

            // Riêng vòng khung của CafeView, tách khỏi nền Editor. Mỗi giây có một lần Refresh nên đo theo từng khung.
            foreach (var name in new[] { "Update", "LateUpdate" })
            {
                var frame = (Action)Delegate.CreateDelegate(typeof(Action), view, typeof(CafeView).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
                for (var i = 0; i < 20; i++) frame();
                long all = 0;
                var dirty = 0;
                for (var i = 0; i < 300; i++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    frame();
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (bytes > 0) dirty++;
                    all += bytes;
                }

                var line = $"CafeView.{name}, 100 món: {300 - dirty}/300 khung 0 B, tổng {all} B";
                File.AppendAllText(PerfFile, line + "\n");
                Debug.Log(line);
                // Chỉ khung có nhịp mỗi giây hoặc có khách mua mới được cấp phát.
                Assert.Less(dirty, 30, name);
            }

            var camera = Object.FindFirstObjectByType<CafeCamera>();
            var kitchen = config.Buildings.Single(b => b.Kind == BuildingKind.Kitchen).Id;
            var farm = config.Buildings.First(b => b.Kind != BuildingKind.Kitchen).Id;
            foreach (var (suffix, width) in new[] { ("16x9", 1920), ("20x9", 2400) })
            {
                camera.Camera.aspect = width / 1080f;
                camera.ZoomBy(0.01f);
                camera.FocusOn(CafeCamera.Home);
                yield return null;
                yield return null;
                Shot("a-quan", suffix, width);
                camera.FocusOn(new Vector2(-6f, -9f));
                yield return null;
                yield return null;
                Shot("c-san", suffix, width);
                camera.FocusOn(CafeCamera.Home);

                var building = Popup<BuildingPopup>();
                building.Open(farm);
                yield return new WaitForSecondsRealtime(0.6f);
                Shot("d-cong-trinh", suffix, width);
                building.Close();
                var trend = Popup<TrendPopup>();
                yield return new WaitForSecondsRealtime(0.6f);
                trend.Open();
                yield return new WaitForSecondsRealtime(0.6f);
                Shot("e-hot", suffix, width);
                trend.Close();
                yield return new WaitForSecondsRealtime(0.6f);
                var cook = Popup<KitchenPopup>();
                cook.Open(kitchen);
                yield return new WaitForSecondsRealtime(0.6f);
                Shot("f-bep", suffix, width);
                cook.Close();
                yield return new WaitForSecondsRealtime(0.6f);
            }

            yield return Ok(dev.GrantItemAsync(config.Building(farm).Levels[1].BlueprintId is { Length: > 0 } id ? id : "item_blueprint_2", 5));
            yield return Ok(cafe.CollectBuilding(farm));
            yield return Ok(dev.AddPlayerLevelsAsync(Math.Max(1, config.Building(farm).Levels[1].PlayerLevel - 13)));
            var levelUp = Object.FindFirstObjectByType<LevelUpPopupView>();
            yield return WaitUntil(() => levelUp.IsOpen, "hộp lên cấp");
            levelUp.Close();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Ok(cafe.UpgradeBuilding(farm, 2));
            Popup<BuildingPopup>().Open(farm);
            yield return new WaitForSecondsRealtime(0.6f);
            Shot("d2-dang-nang", "16x9", 1920);
            Popup<BuildingPopup>().Close();
            yield return new WaitForSecondsRealtime(0.6f);

            DevOverlay.OpenSettings();
            yield return null;
            Shot("dev-cai-dat", "16x9", 1920);
            UiDriver.FindButtons("CafeDevButton").Single().onClick.Invoke();
            yield return null;
            StringAssert.Contains("ĐANG BẬT", UiDriver.FindButtons("CafeToggleButton").Single().GetComponentInChildren<Text>().text);
            Shot("dev-quan-moi", "16x9", 1920);
        }

        private static void Shot(string name, string suffix, int width) => ScreenCapture1080.Capture($"qb-{name}-{suffix}.png", null, width, 1080);
    }
}
