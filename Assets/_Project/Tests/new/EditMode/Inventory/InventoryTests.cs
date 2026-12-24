using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Items;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Màn Kho đồ (spec Item 9): prefab thẻ + panel Resources/new/InventoryPanel, lọc tab, thẻ Id lạ, icon ở cột nút phải quán, Menu hub không còn nút Kho đồ.
    // View tách hàm tĩnh (InventoryListing) và Render nhận dữ liệu; OnEnable thật phủ ở PlayMode (L-029).
    public class InventoryTests
    {
        private PlayerSave _save;
        private ItemLookup _lookup;
        private Inventory _inventory;
        private GameObject _panel;

        // Mục thử có khoá chữ có thật (UiText báo lỗi khi thiếu khoá); mọi mục cùng tên "Kho đồ".
        internal static ItemDefinition Item(string id, ItemGroup group, string characterId = "")
        {
            var item = ItemCatalogTests.Item(id, group, characterId);
            TestData.Edit(item, so =>
            {
                so.FindProperty("_nameKey").stringValue = "inventory.title";
                so.FindProperty("_descKey").stringValue = "inventory.empty";
                so.FindProperty("_sourceKey").stringValue = "inventory.have";
            });
            return item;
        }

        private static ItemLookup Lookup() => new(ItemCatalogTests.Catalog(3,
            Item("farm_a", ItemGroup.FarmIngredient),
            Item("rare_a", ItemGroup.RareIngredient),
            Item("bp_a", ItemGroup.Blueprint),
            Item("asc_a", ItemGroup.AscensionMaterial),
            Item("frag_a", ItemGroup.Fragment, "a"),
            Item("ticket_a", ItemGroup.SweepTicket)));

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _lookup = Lookup();
            _inventory = new Inventory(_save, id => _lookup.Find(id) is { } d ? d.Group : (ItemGroup?)null, 3);
        }

        [TearDown]
        public void TearDown()
        {
            if (_panel != null) Object.DestroyImmediate(_panel);
            ServiceLocator.Clear();
        }

        private void Give(params (string id, long count)[] lines) =>
            _save.Items = lines.Select(l => new ItemCount(l.id, l.count)).ToList();

        private InventoryPanelView Panel()
        {
            var prefab = Resources.Load<GameObject>(InventoryOverlay.ResourcePath);
            Assert.IsNotNull(prefab, "Resources/" + InventoryOverlay.ResourcePath);
            _panel = Object.Instantiate(prefab);
            return _panel.GetComponent<InventoryPanelView>();
        }

        private static string[] Ids(List<InventoryEntry> entries) => entries.Select(e => e.Id).ToArray();

        [Test]
        public void InventoryPrefab_HasNamedPlaceholders()
        {
            var view = Panel();
            var names = _panel.GetComponentsInChildren<RectTransform>(true).ToLookup(r => r.name);
            foreach (var (name, size, count) in new[]
                     {
                         ("InventoryPopup_PH_1500x860", new Vector2(1500, 860), 1), ("InventoryTab_PH_180x56", new Vector2(180, 56), 5),
                         ("ItemInfo_PH_420x640", new Vector2(420, 640), 1), ("ItemInfoIcon_PH_200x200", new Vector2(200, 200), 1),
                         ("CapCounter_PH_420x56", new Vector2(420, 56), 1), ("CloseButton_PH_300x80", new Vector2(300, 80), 1),
                     })
            {
                Assert.AreEqual(count, names[name].Count(), name);
                Assert.AreEqual(size, names[name].First().sizeDelta, name);
            }

            var card = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabBuilder.CardPath);
            Assert.IsNotNull(card);
            Assert.AreEqual(new Vector2(150, 170), ((RectTransform)card.transform).sizeDelta);
            Assert.AreEqual(new Vector2(84, 84), ((RectTransform)card.transform.Find("ItemIcon_PH_84x84")).sizeDelta);
            Assert.IsFalse(view.IsShown, "starts closed");
            // Mọi ô [SerializeField] đã nối (view tự báo lỗi ở OnEnable nếu thiếu).
            var property = new SerializedObject(view).GetIterator();
            property.NextVisible(true);
            while (property.NextVisible(false))
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsNotNull(property.objectReferenceValue, property.name);
            StringAssert.DoesNotContain("!u!115", File.ReadAllText(InventoryPrefabBuilder.PanelPath), "script nhúng");
        }

        [Test]
        public void InventoryView_Tabs_FilterByGroup()
        {
            Give(("farm_a", 2), ("rare_a", 1), ("bp_a", 1), ("asc_a", 4), ("frag_a", 9), ("ticket_a", 7), ("from_newer_server", 3));

            Assert.AreEqual(new[] { "farm_a", "rare_a" }, Ids(InventoryListing.Build(_inventory.All, _lookup, InventoryTab.Ingredient)));
            Assert.AreEqual(new[] { "bp_a", "asc_a" }, Ids(InventoryListing.Build(_inventory.All, _lookup, InventoryTab.Upgrade)));
            Assert.AreEqual(new[] { "frag_a" }, Ids(InventoryListing.Build(_inventory.All, _lookup, InventoryTab.Fragment)));
            Assert.AreEqual(new[] { "ticket_a", "from_newer_server" }, Ids(InventoryListing.Build(_inventory.All, _lookup, InventoryTab.Other)), "tickets and unknown ids");
            Assert.AreEqual(7, InventoryListing.Build(_inventory.All, _lookup, InventoryTab.All).Count);
        }

        [Test]
        public void InventoryView_HidesZeroCount_OrderByGroupThenCatalog()
        {
            // Lưu theo thứ tự lộn xộn: thẻ xếp theo nhóm (enum) rồi thứ tự danh mục; Id lạ cuối; Count 0 không hiện.
            Give(("frag_a", 1), ("rare_a", 1), ("unknown_z", 1), ("farm_a", 0), ("bp_a", 5), ("ticket_a", 2));

            Assert.AreEqual(new[] { "rare_a", "bp_a", "ticket_a", "frag_a", "unknown_z" }, Ids(InventoryListing.Build(_inventory.All, _lookup, InventoryTab.All)));
        }

        [Test]
        public void InventoryView_EmptyTab_ShowsEmptyText_HidesInfo()
        {
            Give(("farm_a", 2));
            var view = Panel();
            view.Render(_inventory, _lookup);
            Assert.IsTrue(view.InfoVisible);
            Assert.IsFalse(view.EmptyVisible);

            view.SelectTab(InventoryTab.Fragment);

            Assert.IsTrue(view.EmptyVisible);
            Assert.IsFalse(view.InfoVisible);
            Assert.AreEqual(0, view.Cards.Count(c => c.gameObject.activeSelf));
        }

        [Test]
        public void InventoryView_Full_CounterRed_ShowsFullLine()
        {
            Give(("farm_a", 2), ("rare_a", 0));
            var view = Panel();
            view.Render(_inventory, _lookup);
            Assert.IsFalse(view.FullLineVisible);
            var normal = view.CapText.color;

            Give(("farm_a", 2), ("rare_a", 1));
            view.Render(_inventory, _lookup);

            Assert.IsTrue(_inventory.IsFull);
            Assert.IsTrue(view.FullLineVisible);
            Assert.AreNotEqual(normal, view.CapText.color);
            Assert.Greater(view.CapText.color.r, view.CapText.color.g, "red");
            Give(("farm_a", 1), ("frag_a", 99));
            view.Render(_inventory, _lookup);
            Assert.IsFalse(view.FullLineVisible, "fragments take no room");
        }

        [Test]
        public void InventoryView_FirstCardSelected_ClickSelectsAnother()
        {
            Give(("farm_a", 2), ("frag_a", 9));
            var view = Panel();
            view.Render(_inventory, _lookup);
            Assert.AreEqual("farm_a", view.SelectedId, "the first card is selected by default");

            var second = view.Cards.Single(c => c.gameObject.activeSelf && c.Entry.Id == "frag_a");
            second.Button.onClick.Invoke();

            Assert.AreEqual("frag_a", view.SelectedId);
            Assert.AreEqual(second.Name.text, view.InfoName.text);
        }

        // Review Focus 5: Id Item lạ (server mới hơn máy) hiện thẻ Id, icon xám, ở tab Khác, không ném lỗi.
        [Test]
        public void InventoryView_UnknownId_GreyIconIdName()
        {
            Give(("from_newer_server", 4));
            var view = Panel();

            view.Render(_inventory, _lookup);
            view.SelectTab(InventoryTab.Other);

            var card = view.Cards.Single(c => c.gameObject.activeSelf);
            Assert.AreEqual("from_newer_server", card.Name.text);
            Assert.AreEqual(ItemCardView.Palette.UnknownIcon, card.Icon.color);
            Assert.AreEqual("from_newer_server", view.InfoName.text);
            Assert.AreEqual(ItemCardView.Palette.UnknownIcon, view.InfoIcon.color);
            Assert.AreEqual(0, _inventory.IngredientsUsed, "unknown ids take no room");
        }

        [Test]
        public void RestaurantColumn_Slot1_IsInventoryButton_NoAfkButton() =>
            LobbySceneTests.WithLobby(scene =>
            {
                var button = LobbySceneTests.Named(scene, InventoryPrefabBuilder.EntryButtonName);
                Assert.AreEqual(new Vector2(110, 110), button.sizeDelta);
                Assert.AreEqual(Vector2.one, button.anchorMin, "top-right column");
                // Cột phải, thẳng hàng với Menu và nằm dưới nó; không chồng nút mắt (LobbySceneTests.HudToggle_TopRight_NoOverlap...).
                var menu = LobbySceneTests.Named(scene, "MenuButton");
                Assert.AreEqual(menu.anchoredPosition.x, button.anchoredPosition.x, 0.01f);
                Assert.Less(button.anchoredPosition.y, menu.anchoredPosition.y - menu.sizeDelta.y);
                var entry = button.GetComponent<InventoryEntryButton>();
                Assert.IsNotNull(entry);
                var so = new SerializedObject(entry);
                Assert.AreSame(button.GetComponent<Button>(), so.FindProperty("_button").objectReferenceValue);
                var dot = (GameObject)so.FindProperty("_fullDot").objectReferenceValue;
                Assert.AreEqual("InventoryFullDot_PH_24x24", dot.name);
                Assert.IsFalse(dot.activeSelf, "the dot starts off");
                Assert.IsFalse(dot.GetComponent<Image>().raycastTarget);
                Assert.IsFalse(RestaurantSceneTests.All<Button>(scene).Any(b => b.name.Contains("Afk")), "no AFK button");
            });

        [Test]
        public void MenuHub_NoInventoryButton()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabBuilder.MenuPanelPath);
            Assert.IsNotNull(prefab);
            Assert.IsFalse(prefab.GetComponentsInChildren<Transform>(true).Any(t => t.name.Contains("Inventory")));
            Assert.IsNull(typeof(MenuView).GetField("_inventoryButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance));
            var menuSo = new SerializedObject(prefab.GetComponent<MenuView>());
            var property = menuSo.GetIterator();
            property.NextVisible(true);
            while (property.NextVisible(false))
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "_hub")
                    Assert.IsNotNull(property.objectReferenceValue, $"MenuView.{property.name}");
        }

        [Test]
        public void Localization_KeysHaveViAndEn()
        {
            var language = GameLanguage.Current;
            try
            {
                foreach (var key in new[]
                         {
                             "inventory.title", "inventory.tab_all", "inventory.tab_ingredient", "inventory.tab_upgrade", "inventory.tab_fragment", "inventory.tab_other",
                             "inventory.tag_ingredient", "inventory.tag_key", "inventory.group_0", "inventory.group_6", "inventory.group_unknown",
                             "inventory.rule_cap", "inventory.rule_nocap", "inventory.have", "inventory.empty", "inventory.cap", "inventory.full_line",
                         })
                {
                    GameLanguage.Current = Language.Vi;
                    var vi = UiText.Get(key);
                    GameLanguage.Current = Language.En;
                    var en = UiText.Get(key);
                    Assert.AreNotEqual("#" + key, vi, key + " (vi)");
                    Assert.AreNotEqual("#" + key, en, key + " (en)");
                    Assert.AreNotEqual(vi, en, key);
                }
            }
            finally
            {
                GameLanguage.Current = language;
            }
        }
    }
}
