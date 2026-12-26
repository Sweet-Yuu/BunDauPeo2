using System;
using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Kho đồ và Hộp quà qua UI thật (spec Item 9, 6.3) trên save tạm và LocalGameServer: icon ở cột nút phải quán, thẻ Item, nhận thư vượt trần.
    // Nhận nâng cấp nhân vật bằng Coin đã phủ ở LevelFlowPlayTests.UpgradeCharacter_RaisesStatsAndSpendsCost.
    public class ItemUiPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;
        private const string InventoryButton = "InventoryButton_PH_110x110";
        private const string MailButton = "HubRoundBtnMail_PH_110x110";

        private string _dir;
        private LocalGameServer _server;
        private bool _refused;
        private bool _useUgs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-itemui-" + Path.GetRandomFileName());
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("ItemUiPlayEmpty"));
            if (game.isLoaded) yield return SceneManager.UnloadSceneAsync(game);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"{SceneTimeout}s chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }

            yield return null;
            if (name == "Restaurant") ChessSteps.OpenFeatures();
        }

        private static IEnumerator BootToLobby()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
        }

        private static IEnumerator WaitUntil(Func<bool> condition, string what)
        {
            var deadline = Time.realtimeSinceStartup + ButtonTimeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail($"{ButtonTimeout}s chờ {what}. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }
        }

        private static IEnumerator ClickWhenReady(string name)
        {
            yield return WaitUntil(() => UiDriver.FindButtons(name).Any(), $"nút {name}");
            var deadline = Time.realtimeSinceStartup + 5f;
            var result = UiDriver.Click(name);
            while (result.Status == ClickStatus.Blocked && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                result = UiDriver.Click(name);
            }

            Assert.AreEqual(ClickStatus.Clicked, result.Status, result.ToString());
            yield return null;
        }

        private static IEnumerator Run(System.Threading.Tasks.Task<bool> task)
        {
            yield return new WaitUntil(() => task.IsCompleted);
            Assert.IsTrue(task.Result);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Inventory_OpenFromRestaurantIcon_ShowsItems()
        {
            yield return BootToLobby();
            var lookup = ServiceLocator.Get<ItemLookup>();
            var fragments = lookup.All.Where(i => i.Group == ItemGroup.Fragment).Take(8).ToList();
            Assert.GreaterOrEqual(fragments.Count, 3, "the catalog has character fragments");
            var dev = ServiceLocator.Get<DevCommands>();
            for (var i = 0; i < fragments.Count; i++) yield return Run(dev.GrantItemAsync(fragments[i].Id, i + 1));
            Assert.IsNull(Object.FindFirstObjectByType<InventoryPanelView>(), "closed until the icon is pressed");

            yield return ClickWhenReady(InventoryButton);
            yield return null;

            var view = Object.FindFirstObjectByType<InventoryPanelView>();
            Assert.IsNotNull(view);
            Assert.IsTrue(view.IsShown);
            var cards = view.Cards.Where(c => c.gameObject.activeSelf).ToList();
            // Người mới có sẵn nguyên liệu khởi đầu, đứng trước mảnh.
            var inventory = ServiceLocator.Get<Inventory>();
            var expected = lookup.All.Where(i => inventory.Count(i.Id) > 0).OrderBy(i => i.Group).ToList();
            Assert.Greater(expected.Count, fragments.Count, "starting ingredients too");
            Assert.AreEqual(expected.Count, cards.Count);
            Assert.AreEqual(UiText.Get(expected[0].NameKey), cards[0].Name.text);
            Assert.AreEqual("×" + inventory.Count(expected[0].Id), cards[0].Count.text);
            Assert.AreEqual(expected[0].Id, view.SelectedId, "the first card is selected by default");
            Assert.IsTrue(view.InfoVisible);

            var other = view.Tabs[(int)InventoryTab.Other];
            var otherClick = UiDriver.Click(other);
            Assert.AreEqual(ClickStatus.Clicked, otherClick.Status, otherClick.ToString());
            yield return null;
            Assert.IsTrue(view.EmptyVisible, "no tickets or unknown ids: the Other tab is empty");
            Assert.IsFalse(view.InfoVisible);

            view.CloseButton.onClick.Invoke();
            Assert.IsFalse(view.IsShown);

            // Chụp ở cuối vì Capture đổi Canvas (không click được nữa).
            InventoryOverlay.Show();
            yield return null;
            ScreenCapture1080.Capture("i-c-inventory-all.png");
            view.SelectTab(InventoryTab.Other);
            yield return null;
            ScreenCapture1080.Capture("i-c-inventory-empty.png");
        }

        // Kho đầy: chấm đỏ ở icon quán, số đếm đỏ + dòng "kho đầy"; phần thừa vào Hộp quà, nhận khi còn đầy thì báo và thư giữ nguyên.
        [UnityTest, Timeout(180000)]
        public IEnumerator Inventory_Full_DotRed_OverflowMailStaysUntilRoom()
        {
            // Dữ liệu Item thật nằm ở server Local của Editor: bỏ ServerFactory, ép Local.
            GameBootstrap.ServerFactory = null;
            GameBootstrap.UseUgsInEditor = false;
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var farm = ServiceLocator.Get<ItemLookup>().All.First(i => ItemGroups.CountsTowardCap(i.Group));
            var cap = session.Inventory.IngredientCap;
            // Người mới đã có sẵn nguyên liệu khởi đầu trong Kho.
            var room = cap - session.Inventory.IngredientsUsed;
            var before = session.Inventory.Count(farm.Id);
            yield return Run(ServiceLocator.Get<DevCommands>().GrantItemAsync(farm.Id, room + 10));

            Assert.IsTrue(session.Inventory.IsFull);
            Assert.AreEqual(1, session.Inventory.Mails.Count, "the 10 that did not fit went to the Gift box");
            Assert.AreEqual(10, session.Inventory.Mails[0].Items.Sum(i => i.Count));
            var dot = GameObject.Find(InventoryButton).transform.Find("InventoryFullDot_PH_24x24").gameObject;
            Assert.IsTrue(dot.activeSelf, "full: red dot on the restaurant icon");

            yield return ClickWhenReady(InventoryButton);
            yield return null;
            var view = Object.FindFirstObjectByType<InventoryPanelView>();
            Assert.IsTrue(view.FullLineVisible);
            StringAssert.Contains($"{cap}", view.CapText.text);
            Assert.Greater(view.CapText.color.r, view.CapText.color.g, "counter is red");
            view.CloseButton.onClick.Invoke();

            yield return ClickWhenReady(MailButton);
            string Title(Button b) => b.transform.Find("Title").GetComponent<Text>().text;
            yield return WaitUntil(() => UiDriver.FindButtons("MailItem_PH_600x120").Any(b => Title(b) == UiText.Get("mail.overflow_title")), "thư Kho đầy");
            var row = UiDriver.FindButtons("MailItem_PH_600x120").First(b => Title(b) == UiText.Get("mail.overflow_title"));
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(row).Status);
            yield return null;
            yield return ClickWhenReady("MailBtn_PH_300x90");
            yield return WaitUntil(() => GameObject.Find("MailToast_PH_760x80") != null, "toast");
            Assert.AreEqual(UiText.Get("mail.reward_full"), GameObject.Find("MailToast_PH_760x80").GetComponentInChildren<Text>().text);
            Assert.AreEqual(1, session.Inventory.Mails.Count, "still full: the mail stays");
            Assert.AreEqual(before + room, session.Inventory.Count(farm.Id));
            ScreenCapture1080.Capture("i-c-mail-full-claim.png");
        }

        // Màn kết quả trận có Item và dòng vượt trần (dữ liệu test: không màn thật nào thưởng Item). Đưa thưởng Item vào dữ liệu server Local trong bộ nhớ, không ghi asset.
        [UnityTest, Timeout(240000)]
        public IEnumerator BattleResult_ShowsItemsAndOverflowLine()
        {
            GameBootstrap.ServerFactory = null;
            GameBootstrap.UseUgsInEditor = false;
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var stages = combat.Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            var farm = ServiceLocator.Get<ItemLookup>().All.First(i => ItemGroups.CountsTowardCap(i.Group));
            var before = session.Inventory.Count(farm.Id);
            var room = session.Inventory.IngredientCap - session.Inventory.IngredientsUsed;
            var data = (GameData)typeof(LocalGameServer).GetField("_data", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .GetValue(ServiceLocator.Get<IGameServer>());
            data.Stages.Single(st => st.Id == stages[battleIndex].Id).FirstClear.Items.Add(new ItemCount(farm.Id, room + 7));

            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                yield return ClickWhenReady("ContinueButton");
            }

            yield return ClickWhenReady("Node" + battleIndex);
            ChessSteps.LiftTeam();
            ChessSteps.SaveTeam();
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return ClickWhenReady(ChessSteps.StartButton);
            yield return WaitForScene(ChessBattleView.SceneName);
            yield return ChessSteps.WinOnScreen(60f);
            yield return WaitUntil(() => session.Inventory.Count(farm.Id) > before, "thưởng về Kho");
            yield return null;

            Assert.AreEqual(before + room, session.Inventory.Count(farm.Id), "stored up to the cap");
            Assert.AreEqual(7, session.Inventory.Mails.Sum(m => m.Items.Sum(i => i.Count)), "the rest went to the Gift box");
            var texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(t => t.text).ToList();
            Assert.IsTrue(texts.Any(t => t.Contains(UiText.Get(farm.NameKey)) && t.Contains("×" + (room + 7))), "Item line: the whole reward, the part that did not fit has its own line");
            Assert.IsTrue(texts.Any(t => t.Contains(UiText.Format("combat.items_overflow", "7"))), "overflow line");
            ScreenCapture1080.Capture("i-c-battle-result-items.png");
        }

        // Bản tiếng Việt của Hộp quà: nhãn "Đính kèm" và nguồn thư không gãy chữ.
        [UnityTest, Timeout(180000)]
        public IEnumerator Mailbox_OverflowMail_Vietnamese_Screenshot()
        {
            yield return BootToLobby();
            GameLanguage.Current = Language.Vi;
            yield return null;
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var fragment = ServiceLocator.Get<ItemLookup>().All.First(i => i.Group == ItemGroup.Fragment);
            _server.State.RewardMails.Add(new RewardMail
            {
                Id = "m1", SourceKey = "mail.source.stage", SourceArg = "st_1_3", Items = new System.Collections.Generic.List<ItemCount> { new(fragment.Id, 3) },
            });
            session.ApplyServerState(_server.State);

            yield return ClickWhenReady(MailButton);
            string Title(Button b) => b.transform.Find("Title").GetComponent<Text>().text;
            yield return WaitUntil(() => UiDriver.FindButtons("MailItem_PH_600x120").Any(b => Title(b) == UiText.Get("mail.overflow_title")), "thư Kho đầy");
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(UiDriver.FindButtons("MailItem_PH_600x120").First(b => Title(b) == UiText.Get("mail.overflow_title"))).Status);
            yield return null;
            ScreenCapture1080.Capture("i-c-mail-overflow-vi.png");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Mailbox_ClaimOverflowMail()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var lookup = ServiceLocator.Get<ItemLookup>();
            var fragment = lookup.All.First(i => i.Group == ItemGroup.Fragment);
            _server.State.RewardMails.Add(new RewardMail
            {
                Id = "m1", SourceKey = "mail.source.stage", SourceArg = "st_1_3", Items = new System.Collections.Generic.List<ItemCount> { new(fragment.Id, 3) },
            });
            session.ApplyServerState(_server.State);
            Assert.AreEqual(1, session.Inventory.Mails.Count, "setup: the server mail reached the device");

            yield return ClickWhenReady(MailButton);
            string Title(Button b) => b.transform.Find("Title").GetComponent<Text>().text;
            yield return WaitUntil(() => UiDriver.FindButtons("MailItem_PH_600x120").Any(b => Title(b) == UiText.Get("mail.overflow_title")), "thư Kho đầy trong danh sách");
            var row = UiDriver.FindButtons("MailItem_PH_600x120").First(b => Title(b) == UiText.Get("mail.overflow_title"));
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(row).Status);
            yield return null;
            var action = GameObject.Find("MailBtn_PH_300x90").GetComponent<Button>();
            Assert.AreEqual(UiText.Get("mail.overflow_claim"), action.GetComponentInChildren<Text>().text);
            var chips = GameObject.Find("AttachChips").GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy && t.text != "").ToList();
            Assert.AreEqual(1, chips.Count);
            StringAssert.Contains(UiText.Get(fragment.NameKey) + " ×3", chips[0].text);
            ScreenCapture1080.Capture("i-c-mail-overflow.png");

            yield return ClickWhenReady("MailBtn_PH_300x90");
            yield return WaitUntil(() => session.Inventory.Count(fragment.Id) == 3, "Item vào kho");

            Assert.AreEqual(0, session.Inventory.Mails.Count, "the mail is gone once everything fits");
            Assert.AreEqual(0, _server.State.RewardMails.Count);
            yield return null;
            Assert.IsNotNull(GameObject.Find("MailToast_PH_760x80"));
        }
    }
}
