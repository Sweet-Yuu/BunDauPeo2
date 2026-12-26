using System.Linq;
using System.Reflection;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Panel Nhân vật nằm trong Restaurant.unity; việc nối view và vị trí panel do LobbySceneTests kiểm.
    // Các ca hành vi dựng panel bằng builder trong một canvas tạm; EditMode không tự gọi OnEnable nên gọi qua reflection.
    public class CharactersSceneTests
    {
        private static readonly BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Instance;

        private GameObject _canvas;
        private RectTransform _panel;
        private CharactersView _view;
        private LevelConfig _levelConfig;
        private StarConfig _starConfig;
        private PlayerSave _save;
        private Wallet _wallet;
        private bool _persistOk;
        private CharacterListSettings _settings;

        [SetUp]
        public void SetUp()
        {
            var catalog = TestData.Catalog(CombatTestData.Hero("a"), CombatTestData.Hero("b"), CombatTestData.Hero("c"));
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            var save = _save;
            var wallet = _wallet;
            _persistOk = true;
            var roster = new Roster(save, catalog);
            foreach (var id in new[] { "a", "b", "c" }) roster.Add(id);
            _levelConfig = ScriptableObject.CreateInstance<LevelConfig>();
            _starConfig = ScriptableObject.CreateInstance<StarConfig>();
            var player = new PlayerLevelService(save, _levelConfig, () => _persistOk);
            ServiceLocator.Clear();
            ServiceLocator.Register(roster);
            ServiceLocator.Register(wallet);
            ServiceLocator.Register(ServerRig.IdleStars(save, roster, catalog, _starConfig));
            ServiceLocator.Register(_starConfig);
            ServiceLocator.Register(_levelConfig);
            ServiceLocator.Register(player);
            _settings = new CharacterListSettings(save, () => true);
            ServiceLocator.Register(_settings);
            ServiceLocator.Register(MakeLevels(roster, catalog));

            _canvas = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _panel = CharactersSceneBuilder.BuildPanel((RectTransform)_canvas.transform, null, font);
            _panel.gameObject.SetActive(true);
            _view = _panel.GetComponentInChildren<CharactersView>(true);
            typeof(CharactersView).GetMethod("OnEnable", Any).Invoke(_view, null);
        }

        // Server giữ đúng đội và đủ Coin; ví hiện 0 cho tới khi test nạp. Lưu bản đệm hỏng khi _persistOk = false.
        private CharacterLevelService MakeLevels(Roster roster, CharacterCatalog catalog)
        {
            var data = CharacterLevelRulesTests.Data();
            data.Characters.Clear();
            _save.Items.Add(new ItemCount("item_exp_s", 10));
            foreach (var id in _save.OwnedCharacterIds) data.Characters.Add(new CharacterData { Id = id, BaseStars = 1 });
            var rig = ServerRig.CreateAsync(data, s =>
            {
                s.OwnedCharacterIds.AddRange(_save.OwnedCharacterIds);
                s.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 1000));
                s.Items.AddRange(_save.Items);
            }).Sync();
            return new CharacterLevelService(_save, roster, _wallet, catalog, data, rig.Server, rig.Gate, state =>
            {
                ServerStateApplier.Apply(_save, state);
                _wallet.NotifyChanged();
                roster.NotifyChanged();
                return _persistOk;
            });
        }

        [TearDown]
        public void TearDown()
        {
            typeof(CharactersView).GetMethod("OnDisable", Any).Invoke(_view, null);
            Object.DestroyImmediate(_canvas);
            Object.DestroyImmediate(_levelConfig);
            Object.DestroyImmediate(_starConfig);
            ServiceLocator.Clear();
        }

        private T Find<T>(string name) where T : Component =>
            _panel.GetComponentsInChildren<T>(true).Single(c => c.name == name);

        private GameObject DetailRoot => Find<RectTransform>("DetailRoot_PH_1920x1080").gameObject;
        // Hai Text cùng tên "NameText" (thẻ và panel chi tiết): lấy cái nằm dưới DetailRoot.
        private string DetailNameText() =>
            DetailRoot.GetComponentsInChildren<Text>(true).Single(t => t.name == "NameText").text;

        private void Click(string name) => Find<Button>(name).onClick.Invoke();

        private void ClickCard(int i) => Find<Button>("CharacterCard" + i).onClick.Invoke();

        [Test]
        public void Scene_LocalizedTexts_KeysExistAndNotWrittenByViews() =>
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, SceneTextAsserts.AssertLocalizedTexts);

        [Test]
        public void Scene_ClickingCard_OpensDetailPanelOfThatCharacter()
        {
            Assert.IsFalse(DetailRoot.activeSelf, "starts on the list");

            ClickCard(1);

            Assert.IsTrue(DetailRoot.activeSelf);
            Assert.AreEqual("b", DetailNameText());
        }

        private bool Dot(int card) => Find<Button>("CharacterCard" + card).transform.Find("UpgradeDot_PH_22x22").gameObject.activeSelf;

        // Chấm đỏ nâng cấp (spec 2026-12-04 Việc 2): góc trên-phải thẻ, chỉ bật khi đủ mảnh nâng sao (spec 2026-12-04 đợt 2 Việc 5: bỏ chấm nâng level).
        [Test]
        public void Card_UpgradeDot_TopRightOfCard_FollowsCanStarUp()
        {
            var rect = (RectTransform)Find<Button>("CharacterCard0").transform.Find("UpgradeDot_PH_22x22");
            Assert.AreEqual(new Vector2(22, 22), rect.sizeDelta);
            Assert.AreEqual(Vector2.one, rect.anchorMin, "top-right anchor");
            Assert.AreEqual(Vector2.one, rect.anchorMax);
            Assert.IsFalse(rect.GetComponent<Image>().raycastTarget, "the dot never eats the card tap");
            Assert.IsFalse(Dot(0) || Dot(1) || Dot(2), "nothing to upgrade at the start");

            var roster = ServiceLocator.Get<Roster>();
            roster.AddFragments("b", 50);
            Assert.IsTrue(Dot(1), "enough fragments for a star");
            Assert.IsFalse(Dot(0) || Dot(2));

            var levels = ServiceLocator.Get<CharacterLevelService>();
            _wallet.Grant(CurrencyType.Coin, levels.GetNextCost("c"));
            Assert.IsFalse(Dot(2), "coin and level room but no fragments: no dot");
            Assert.IsFalse(Dot(0), "same wallet affords the first character too: still no dot");
            Assert.IsTrue(Dot(1), "the star-up dot stays");
        }

        // Chấm tab Nhân vật trên thanh nav: bật theo Roster.Changed khi có ít nhất một nhân vật đủ mảnh nâng sao.
        [Test]
        public void TabDot_FollowsAnyCanStarUp_OnRosterChanged()
        {
            var host = new GameObject("TabDotHost", typeof(RectTransform), typeof(CharactersTabDot));
            var dot = new GameObject("TabDot_PH_22x22");
            dot.transform.SetParent(host.transform);
            var so = new SerializedObject(host.GetComponent<CharactersTabDot>());
            so.FindProperty("_dot").objectReferenceValue = dot;
            so.ApplyModifiedPropertiesWithoutUndo();
            var onEnable = typeof(CharactersTabDot).GetMethod("OnEnable", Any);
            var onDisable = typeof(CharactersTabDot).GetMethod("OnDisable", Any);
            try
            {
                onEnable.Invoke(host.GetComponent<CharactersTabDot>(), null);
                Assert.IsFalse(dot.activeSelf, "nothing to star up at the start");
                var roster = ServiceLocator.Get<Roster>();
                roster.AddFragments("b", 50);
                Assert.IsTrue(dot.activeSelf, "enough fragments for a star");
                _save.SetFragments("b", 0); roster.NotifyChanged();
                Assert.IsFalse(dot.activeSelf, "no fragments left");
            }
            finally
            {
                onDisable.Invoke(host.GetComponent<CharactersTabDot>(), null);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(dot);
            }
        }

        private string CardText(int i) => Find<Button>("CharacterCard" + i).transform.Find("NameText").GetComponent<Text>().text;

        private bool CardShown(int i) => Find<Button>("CharacterCard" + i).gameObject.activeSelf;

        private GameObject Popup => Find<RectTransform>("FilterPopupRoot").gameObject;

        // Spec 2026-12-04 Việc 3: thẻ chỉ có một dòng chữ, mặc định là tên.
        [Test]
        public void Card_DefaultShowsOnlyTheName()
        {
            Assert.AreEqual("a", CardText(0));
            Assert.AreEqual("c", CardText(2));
            Assert.AreEqual(0, Find<Button>("CharacterCard0").GetComponentsInChildren<Text>(true).Count(t => t.name != "NameText"), "no sub-text left on the card");
        }

        [Test]
        public void FilterButton_OpensPopup_DoneAndBackdropClose()
        {
            Assert.IsFalse(Popup.activeSelf);
            Click("FilterButton_PH_160x60");
            Assert.IsTrue(Popup.activeSelf);
            Click("FilterDoneBtn_PH_260x80");
            Assert.IsFalse(Popup.activeSelf);
            Click("FilterButton_PH_160x60");
            // Chạm vào chỗ trống trong hộp (không phải nút) bị bắt ở hộp, không nổi bọt lên nền.
            var es = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current ?? new GameObject("es", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>());
            UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(Find<RectTransform>("FilterBox_PH_900x640").gameObject, es, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Assert.IsTrue(Popup.activeSelf, "tap on empty space inside the box keeps it open");
            Click("FilterCloseBtn_PH_70x70");
            Assert.IsFalse(Popup.activeSelf, "the X in the corner closes the box");
            Click("FilterButton_PH_160x60");
            UnityEngine.EventSystems.ExecuteEvents.Execute(Find<RectTransform>("Backdrop").gameObject, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current ?? new GameObject("es", typeof(UnityEngine.EventSystems.EventSystem)).GetComponent<UnityEngine.EventSystems.EventSystem>()), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Assert.IsFalse(Popup.activeSelf, "tap on the backdrop closes the box");
        }

        [Test]
        public void SortChip_ReordersCards_AndSavesThePreference()
        {
            ServiceLocator.Get<Roster>().AddFragments("b", 50);
            Click("FilterButton_PH_160x60");

            Click("SortChip4_PH_160x56"); // Nâng cấp được
            Click("OrderDescChip_PH_200x56");

            Assert.AreEqual("b", CardText(0), "red-dot character first");
            Assert.IsTrue(Dot(0), "the red dot follows the card after sorting");
            Assert.AreEqual(CharacterSortKey.Upgradable, _save.CharacterListPrefs.SortKey);
            Assert.IsTrue(_save.CharacterListPrefs.Descending);

            Click("SortChip2_PH_160x56"); // Tên
            Click("OrderAscChip_PH_200x56");
            Assert.AreEqual("a", CardText(0));
        }

        [Test]
        public void IconTab_ChoosesWhatTheCardShows_PreviewFollows()
        {
            Click("FilterButton_PH_160x60");
            Click("FilterTabIconBtn_PH_400x70");
            Assert.IsTrue(Find<RectTransform>("IconGroup").gameObject.activeSelf);
            Assert.IsFalse(Find<RectTransform>("SortGroup").gameObject.activeSelf);

            Click("IconChip1_PH_160x56");
            StringAssert.Contains("1", CardText(0));
            StringAssert.StartsWith("Lv", CardText(0));

            Click("IconChip2_PH_160x56");
            Assert.AreEqual("★", CardText(0).Substring(0, 1));
            Click("IconChip0_PH_160x56");
            Assert.AreEqual("a", CardText(0));
        }

        [Test]
        public void Filter_NothingMatches_ShowsEmptyLineAndResetBringsBack()
        {
            var empty = Find<RectTransform>("EmptyRoot").gameObject;
            Assert.IsFalse(empty.activeSelf);

            Click("FilterButton_PH_160x60");
            Click("UpgradableChip_PH_300x56"); // nobody can upgrade at the start
            Assert.IsFalse(CardShown(0));
            Assert.IsTrue(empty.activeSelf);

            Click("EmptyResetBtn_PH_320x90");
            Assert.IsFalse(empty.activeSelf);
            Assert.IsTrue(CardShown(2));
            Assert.IsFalse(_save.CharacterListPrefs.UpgradableOnly);
        }

        [Test]
        public void ResetChip_RestoresDefaults()
        {
            Click("FilterButton_PH_160x60");
            Click("SortChip3_PH_160x56");
            Click("RarityChip0_PH_160x56");
            Click("FilterResetBtn_PH_260x80");

            Assert.AreEqual(CharacterSortKey.Acquired, _save.CharacterListPrefs.SortKey);
            Assert.AreEqual(CharacterListPrefs.AllRarities, _save.CharacterListPrefs.RarityMask);
        }

        // Nâng sao xong mà nhân vật rời khỏi danh sách đang lọc thì chi tiết vẫn mở (không văng ra danh sách).
        [Test]
        public void Detail_StaysOpen_WhenFilterWouldHideTheCharacter()
        {
            ServiceLocator.Get<Roster>().AddFragments("b", 50);
            _settings.Set(new CharacterListPrefs { UpgradableOnly = true });
            Assert.AreEqual("b", CardText(0));
            ClickCard(0);
            Assert.AreEqual("b", DetailNameText());

            _save.SetFragments("b", 0); ServiceLocator.Get<Roster>().NotifyChanged(); // red dot gone: list becomes empty
            Assert.IsTrue(DetailRoot.activeSelf);
            Assert.AreEqual("b", DetailNameText());
        }

        [Test]
        public void Detail_Arrows_FollowTheSortedOrder()
        {
            _settings.Set(new CharacterListPrefs { SortKey = CharacterSortKey.Name, Descending = true });
            ClickCard(0);
            Assert.AreEqual("c", DetailNameText());
            Click("CharNextBtn_PH_90x140");
            Assert.AreEqual("b", DetailNameText());
        }

        // Hộp nằm giữa một FitFrame (co theo cả bề ngang lẫn chiều cao, đứng trên thanh dưới) nên ở mọi tỉ lệ nó nằm trong vùng an toàn
        // nếu nó nhỏ hơn khung và đúng giữa khung; ảnh chụp 4 tỉ lệ kiểm lại bằng mắt.
        [Test]
        public void FilterBox_CenteredInsideFitFrame()
        {
            var box = Find<RectTransform>("FilterBox_PH_900x640");
            var frame = Find<RectTransform>("FilterFrame");
            Assert.IsNotNull(frame.parent.GetComponent<FitWidthScale>());
            Assert.AreEqual(new Vector2(900, 640), box.sizeDelta);
            Assert.AreEqual(Vector2.zero, box.anchoredPosition);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), box.anchorMin);
            Assert.LessOrEqual(box.sizeDelta.x, frame.sizeDelta.x);
            Assert.LessOrEqual(box.sizeDelta.y, frame.sizeDelta.y);
        }

        [Test]
        public void Detail_BackButton_ReturnsToList()
        {
            ClickCard(0);
            Click("CharBackBtn_PH_260x90");

            Assert.IsFalse(DetailRoot.activeSelf);
        }

        [Test]
        public void Detail_HasLevelAndStarTabs_StarUpButtonOnlyInStarTab()
        {
            ClickCard(0);
            Assert.IsTrue(Find<RectTransform>("LevelGroup").gameObject.activeSelf);
            Assert.IsFalse(Find<Button>("StarUpButton").gameObject.activeInHierarchy, "star up lives in the Star tab");

            Click("StarTabBtn_PH_320x90");

            Assert.IsFalse(Find<RectTransform>("LevelGroup").gameObject.activeSelf);
            Assert.IsTrue(Find<Button>("StarUpButton").gameObject.activeInHierarchy);
            Assert.IsFalse(Find<Button>("LevelUpBtn_PH_760x110").gameObject.activeInHierarchy);
        }

        // Review 2: ví đổi (Coin từ quán) không được xoá "chưa lưu được dữ liệu".
        [Test]
        public void Detail_StatusLine_SurvivesWalletChange()
        {
            _wallet.Grant(CurrencyType.Coin, 1000);
            _persistOk = false;
            ClickCard(0);

            Click("LevelUpBtn_PH_760x110");
            var expected = UiText.Get("characters.not_saved");
            Assert.AreEqual(expected, Find<Text>("StarUpStatus").text);

            _wallet.Grant(CurrencyType.Coin, 1);
            _wallet.NotifyChanged();

            Assert.AreEqual(expected, Find<Text>("StarUpStatus").text, "wallet change keeps the last result");
        }

        [Test]
        public void Detail_ArrowsSwitchToNeighborCharacter()
        {
            ClickCard(0);

            Click("CharNextBtn_PH_90x140");
            Assert.AreEqual("b", DetailNameText());

            Click("CharPrevBtn_PH_90x140");
            Click("CharPrevBtn_PH_90x140");
            Assert.AreEqual("c", DetailNameText(), "wraps around");
        }
    }
}
