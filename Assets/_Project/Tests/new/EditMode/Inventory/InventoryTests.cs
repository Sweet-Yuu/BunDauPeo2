using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Kho đồ: năm prefab Item_* để user thay ảnh icon, panel Resources/InventoryPanel ghép prefab lồng, nút trong Menu và số lượng lúc chạy.
    public class InventoryTests
    {
        private static readonly (InventoryItemKind Kind, string Prefab, string Icon, string Key)[] Items =
        {
            (InventoryItemKind.Coin, "Item_Coin", "Coin_PH_128x128", "currency.coin"),
            (InventoryItemKind.Gem, "Item_Gem", "Gem_PH_128x128", "currency.gem"),
            (InventoryItemKind.Material, "Item_Material", "Material_PH_128x128", "currency.material"),
            (InventoryItemKind.ExpPotion, "Item_ExpPotion", "ExpPotion_PH_128x128", "level.potion"),
            (InventoryItemKind.Stamina, "Item_Stamina", "Stamina_PH_128x128", "inventory.stamina"),
        };

        private static readonly BindingFlags AnyInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [TearDown]
        public void TearDown()
        {
            var view = UnityEngine.Object.FindFirstObjectByType<InventoryPanelView>();
            while (view != null)
            {
                UnityEngine.Object.DestroyImmediate(view.gameObject);
                view = UnityEngine.Object.FindFirstObjectByType<InventoryPanelView>();
            }

            ServiceLocator.Clear();
        }

        [Test]
        public void ItemPrefabs_ExistWithEditableIconAndAssignedView()
        {
            foreach (var def in Items)
            {
                var path = InventoryPrefabBuilder.ItemPath(def.Kind);
                Assert.AreEqual($"{InventoryPrefabBuilder.ItemsFolder}/{def.Prefab}.prefab", path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                var rect = prefab.GetComponent<RectTransform>();
                Assert.AreEqual(new Vector2(200, 230), rect.sizeDelta, path);

                var view = prefab.GetComponent<InventoryItemView>();
                Assert.IsNotNull(view, path);
                Assert.IsNotNull(view.Icon, $"{path}: _icon");
                Assert.IsNotNull(view.Name, $"{path}: _name");
                Assert.IsNotNull(view.Amount, $"{path}: _amount");
                Assert.AreEqual(def.Kind, view.Kind, path);

                var icon = prefab.GetComponentsInChildren<Image>(true).Single(i => i.name == def.Icon);
                Assert.AreEqual(def.Icon, icon.name, path);
                Assert.IsNotNull(icon.sprite, $"{path}: icon must keep a starter sprite until the user swaps art");
                Assert.AreEqual(Color.white, icon.color, $"{path}: icon stays white so the user's art keeps its own colours");
                Assert.IsTrue(icon.preserveAspect, path);
                Assert.AreSame(icon, view.Icon, path);

                var name = prefab.GetComponentsInChildren<Text>(true).Single(t => t.name == "Name");
                Assert.AreEqual(def.Key, name.GetComponent<LocalizedText>().Key, path);
                Assert.AreSame(name, view.Name, path);
                var amount = prefab.GetComponentsInChildren<Text>(true).Single(t => t.name == "Amount");
                Assert.AreSame(amount, view.Amount, path);
                foreach (var text in prefab.GetComponentsInChildren<Text>(true))
                    Assert.AreEqual(UiFont.Load(), text.font, $"{path}/{text.name} không dùng UiFont");

                AssertNoEmbeddedScript(path);
            }
        }

        [Test]
        public void PanelPrefab_ContainsNestedItemPrefabs_AndWiresView()
        {
            var prefab = Resources.Load<GameObject>(InventoryOverlay.ResourcePath);
            Assert.IsNotNull(prefab, "thiếu Resources/InventoryPanel.prefab");
            var canvas = prefab.GetComponent<Canvas>();
            Assert.IsNotNull(canvas);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
            Assert.AreEqual(InventoryOverlay.SortingOrder, canvas.sortingOrder);
            var scaler = prefab.GetComponent<CanvasScaler>();
            Assert.AreEqual(new Vector2(1920, 1080), scaler.referenceResolution);
            Assert.AreEqual(1f, scaler.matchWidthOrHeight);

            var view = prefab.GetComponent<InventoryPanelView>();
            Assert.IsNotNull(view);
            RestaurantSceneTests.AssertAllReferencesAssigned(view);
            Assert.IsTrue(prefab.activeSelf, "root panel active; only the content layer starts hidden");
            Assert.IsNotNull(view.Content);
            Assert.IsFalse(view.Content.activeSelf, "Kho đồ đóng lúc nạp");
            Assert.IsFalse(view.IsShown);

            var nested = prefab.GetComponentsInChildren<InventoryItemView>(true);
            Assert.AreEqual(Items.Length, nested.Length);
            for (var i = 0; i < Items.Length; i++)
            {
                var item = nested.Single(v => v.Kind == Items[i].Kind);
                Assert.AreSame(item, view.Items.Single(v => v.Kind == Items[i].Kind));
                Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(item.gameObject), Items[i].Kind.ToString());
                Assert.AreSame(item.gameObject, PrefabUtility.GetNearestPrefabInstanceRoot(item.gameObject), Items[i].Kind.ToString());
                var source = PrefabUtility.GetCorrespondingObjectFromSource(item.gameObject);
                Assert.IsNotNull(source, Items[i].Kind.ToString());
                Assert.AreEqual(InventoryPrefabBuilder.ItemPath(Items[i].Kind), AssetDatabase.GetAssetPath(source),
                    "mỗi ô là prefab Item_* lồng để user sửa ảnh ở đúng một chỗ");
                var rect = (RectTransform)item.transform;
                Assert.AreEqual(new Vector2(-440 + i * 220, -35), rect.anchoredPosition, Items[i].Kind.ToString());
            }

            var title = prefab.GetComponentsInChildren<LocalizedText>(true).Single(t => t.name == "InventoryTitle");
            Assert.AreEqual("inventory.title", title.Key);
            var close = prefab.GetComponentsInChildren<Button>(true).Single(b => b.name == "InventoryCloseBtn_PH_240x80");
            Assert.AreSame(close, view.CloseButton);
            Assert.AreEqual("common.close", close.GetComponentInChildren<LocalizedText>(true).Key);
            var dim = prefab.GetComponentsInChildren<Button>(true).Single(b => b.name == "InventoryDim");
            Assert.AreSame(dim, view.DimButton);
            Assert.IsTrue(dim.targetGraphic.raycastTarget, "lớp mờ phải chặn bấm phía sau");
            Assert.AreEqual(new Vector2(1160, 560), ((RectTransform)prefab.GetComponentsInChildren<Transform>(true).Single(t => t.name == "InventoryBox_PH_1160x560")).sizeDelta);
            foreach (var text in prefab.GetComponentsInChildren<Text>(true))
                Assert.AreEqual(UiFont.Load(), text.font, $"{text.name} không dùng UiFont");

            AssertNoEmbeddedScript(InventoryPrefabBuilder.PanelPath);
        }

        [Test]
        public void Localization_KeysHaveViAndEn()
        {
            var language = GameLanguage.Current;
            try
            {
                foreach (var (key, vi, en) in new[]
                         {
                             ("inventory.title", "Kho đồ", "Inventory"),
                             ("inventory.stamina", "Thể lực", "Stamina"),
                             ("hub.inventory", "Kho đồ", "Inventory"),
                         })
                {
                    GameLanguage.Current = Language.Vi;
                    Assert.AreEqual(vi, UiText.Get(key), key);
                    GameLanguage.Current = Language.En;
                    Assert.AreEqual(en, UiText.Get(key), key);
                }
            }
            finally
            {
                GameLanguage.Current = language;
            }
        }

        [Test]
        public void MenuPrefab_HasInventoryButtonWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabBuilder.MenuPanelPath);
            Assert.IsNotNull(prefab);
            var menu = prefab.GetComponent<MenuView>();
            Assert.IsNotNull(menu);
            var menuSo = new SerializedObject(menu);
            var property = menuSo.GetIterator();
            property.NextVisible(true);
            while (property.NextVisible(false))
            {
                // _hub được scene Restaurant nối qua override; các tham chiếu còn lại phải có sẵn trong prefab.
                if (property.name == "_hub") continue;
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsNotNull(property.objectReferenceValue, $"MenuView.{property.name}");
            }
            var button = (Button)menuSo.FindProperty("_inventoryButton").objectReferenceValue;
            Assert.IsNotNull(button);
            Assert.AreEqual("MenuInventoryBtn_PH_700x100", button.name);
            var localized = button.GetComponentInChildren<LocalizedText>(true);
            Assert.IsNotNull(localized);
            Assert.AreEqual("hub.inventory", localized.Key);
            var color = ((Image)button.targetGraphic).color;
            Assert.AreEqual(0.30f, color.r, 0.01f);
            Assert.AreEqual(0.50f, color.g, 0.01f);
            Assert.AreEqual(0.90f, color.b, 0.01f);
            Assert.AreEqual(new Vector2(700, 100), ((RectTransform)button.transform).sizeDelta);
        }

        [Test]
        public void Overlay_ShowsWalletAndStamina_RefreshesAndCloses()
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var save = new PlayerSave();
            save.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 321));
            save.Balances.Add(new CurrencyAmount(CurrencyType.Material, 55));
            save.Balances.Add(new CurrencyAmount(CurrencyType.ExpPotion, 9));
            ServerStateApplier.Apply(save, new ServerState
            {
                Gem = 1234,
                Stamina = new StaminaState { Current = 42, AnchorUtcTicks = now.Ticks },
            });
            var wallet = new Wallet(save);
            var config = CombatTestData.Config();
            var stamina = new StaminaService(save, config, () => now);
            ServiceLocator.Clear();
            ServiceLocator.Register(wallet);
            ServiceLocator.Register(CombatTestData.Service(config, stamina: stamina));

            Assert.IsFalse(InventoryOverlay.IsShown);
            InventoryOverlay.Show();
            var view = UnityEngine.Object.FindFirstObjectByType<InventoryPanelView>();
            Assert.IsNotNull(view);
            // EditMode không tự gọi OnEnable khi Instantiate prefab; gọi tay để nối Wallet/CombatService như lúc chạy.
            typeof(InventoryPanelView).GetMethod("OnEnable", AnyInstance).Invoke(view, null);
            view.Show();
            Assert.IsTrue(InventoryOverlay.IsShown);
            Assert.IsTrue(view.IsShown);
            AssertAmounts(view, "321", "1234", "55", "9", "42/100");

            wallet.Add(CurrencyType.Coin, 100);
            Assert.AreEqual("421", Amount(view, InventoryItemKind.Coin));

            save.Stamina = new StaminaState { Current = 50, AnchorUtcTicks = now.Ticks };
            typeof(InventoryPanelView).GetMethod("Update", AnyInstance).Invoke(view, null);
            Assert.AreEqual("50/100", Amount(view, InventoryItemKind.Stamina));

            view.CloseButton.onClick.Invoke();
            Assert.IsFalse(InventoryOverlay.IsShown);
            Assert.IsFalse(view.Content.activeSelf);

            InventoryOverlay.Show();
            Assert.IsTrue(view.IsShown);
            view.DimButton.onClick.Invoke();
            Assert.IsFalse(view.IsShown);
        }

        private static string Amount(InventoryPanelView view, InventoryItemKind kind) =>
            view.Items.Single(i => i.Kind == kind).Amount.text;

        private static void AssertAmounts(InventoryPanelView view, string coin, string gem, string material, string potion, string stamina)
        {
            Assert.AreEqual(coin, Amount(view, InventoryItemKind.Coin), "Coin");
            Assert.AreEqual(gem, Amount(view, InventoryItemKind.Gem), "Gem");
            Assert.AreEqual(material, Amount(view, InventoryItemKind.Material), "Material");
            Assert.AreEqual(potion, Amount(view, InventoryItemKind.ExpPotion), "ExpPotion");
            Assert.AreEqual(stamina, Amount(view, InventoryItemKind.Stamina), "Stamina");
        }

        private static void AssertNoEmbeddedScript(string path) =>
            StringAssert.DoesNotContain("!u!115", File.ReadAllText(path), $"{path} có script nhúng");
    }
}
