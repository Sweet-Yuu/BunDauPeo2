using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Màn Chất lượng 9 hàng và Cửa hàng lọc theo mục (spec redesign 4.6, Task 5).
    public class QualityScreenTests
    {
        private FurnitureUiRig _rig;

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private QualityPopup MakeQuality(out Button open, out Button upgradeOpen, FurnitureShopPanel shop = null)
        {
            var popup = _rig.Child("QualityPopup").AddComponent<QualityPopup>();
            var root = _rig.Child("Root", active: false);
            open = _rig.NewButton("Open");
            upgradeOpen = _rig.NewButton("UpgradeOpen");
            var so = new UnityEditor.SerializedObject(popup);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = _rig.NewButton("Close");
            so.FindProperty("_root").objectReferenceValue = root;
            so.FindProperty("_headlineText").objectReferenceValue = _rig.NewText("Headline");
            so.FindProperty("_effectTitleText").objectReferenceValue = _rig.NewText("EffectTitle");
            so.FindProperty("_effectText").objectReferenceValue = _rig.NewText("Effect");
            so.FindProperty("_upgradeOpenButton").objectReferenceValue = upgradeOpen;
            so.FindProperty("_shop").objectReferenceValue = shop;
            var rows = so.FindProperty("_rows");
            rows.arraySize = QualityScore.CategoryCount;
            for (var i = 0; i < rows.arraySize; i++)
            {
                var rowRoot = _rig.Child($"Row{i}", root);
                var item = rows.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Root").objectReferenceValue = rowRoot;
                item.FindPropertyRelative("Group").objectReferenceValue = rowRoot.AddComponent<CanvasGroup>();
                item.FindPropertyRelative("Name").objectReferenceValue = _rig.NewText("Name", rowRoot);
                item.FindPropertyRelative("Bar").objectReferenceValue = _rig.Child("Bar", rowRoot).AddComponent<Image>();
                item.FindPropertyRelative("Score").objectReferenceValue = _rig.NewText("Score", rowRoot);
                item.FindPropertyRelative("Hint").objectReferenceValue = _rig.NewText("Hint", rowRoot);
                var button = _rig.NewButton("Button", rowRoot);
                item.FindPropertyRelative("Button").objectReferenceValue = button;
                item.FindPropertyRelative("ButtonLabel").objectReferenceValue = _rig.NewText("Label", button.gameObject);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            FurnitureUiRig.Call(popup, "OnEnable");
            return popup;
        }

        [Test]
        public void Open_ShowsNineRows_NamesAndBars_AttendanceHasNoButton_WeatherDimmedWhenSunny()
        {
            _rig = new FurnitureUiRig();
            var popup = MakeQuality(out var open, out _);
            open.onClick.Invoke();

            Assert.IsTrue(popup.IsOpen);
            for (var i = 0; i < QualityScore.CategoryCount; i++)
                Assert.AreEqual(RestaurantViewText.CategoryName((QualityCategory)i), popup.Row((QualityCategory)i).Name.text);

            Assert.IsFalse(popup.Row(QualityCategory.Attendance).Button.gameObject.activeSelf, "Attendance has no Buy button");
            Assert.IsTrue(popup.Row(QualityCategory.FastService).Button.gameObject.activeSelf);
            Assert.AreEqual(UiText.Get("quality.upgrade"), popup.Row(QualityCategory.FastService).ButtonLabel.text);
            Assert.AreEqual(UiText.Get("quality.buy"), popup.Row(QualityCategory.Hygiene).ButtonLabel.text);

            var weather = popup.Row(QualityCategory.BadWeather);
            Assert.Less(weather.Group.alpha, 1f, "sunny: Weather row is dimmed");
            Assert.AreEqual(UiText.Get("quality.no_score"), weather.Score.text);
            Assert.AreEqual(1f, popup.Row(QualityCategory.Hygiene).Group.alpha);
        }

        [Test]
        public void FastServiceButton_OpensUpgradePage()
        {
            _rig = new FurnitureUiRig();
            var popup = MakeQuality(out var open, out var upgradeOpen);
            var clicked = 0;
            upgradeOpen.onClick.AddListener(() => clicked++);
            open.onClick.Invoke();
            popup.Row(QualityCategory.FastService).Button.onClick.Invoke();

            Assert.AreEqual(1, clicked);
            Assert.IsFalse(popup.IsOpen);
        }

        [Test]
        public void Buy_OpensShopFilteredByCategory_AndChipClearsFilter()
        {
            _rig = new FurnitureUiRig(10000,
                RestaurantTestData.Furniture("broom", FurnitureKind.Decor, 1, 1, cost: 200, max: 1, category: QualityCategory.Hygiene, qualityPoints: 40),
                RestaurantTestData.Furniture("bell", FurnitureKind.Decor, 1, 1, cost: 300, max: 1, category: QualityCategory.Safety, qualityPoints: 40));
            var place = _rig.MakePlace();
            var shop = _rig.MakePopup<FurnitureShopPanel>(place, 4, shop: true, out _, out _, out var cards);
            var popup = MakeQuality(out var open, out _, shop);
            open.onClick.Invoke();
            popup.Row(QualityCategory.Hygiene).Button.onClick.Invoke();

            Assert.IsTrue(shop.IsOpen);
            Assert.AreEqual(QualityCategory.Hygiene, shop.Filter);
            Assert.IsTrue(cards[0].Root.activeSelf);
            Assert.IsFalse(cards[1].Root.activeSelf, "only the Hygiene item is listed");

            shop.ClearFilter();
            Assert.IsNull(shop.Filter);
            Assert.IsTrue(cards[3].Root.activeSelf, "all decor items listed again (plant, shelf, broom, bell)");
        }

        [Test]
        public void Shop_ItemBelowRequiredLevel_ShowsNeedLevel_AndCannotBeBought()
        {
            _rig = new FurnitureUiRig(10000,
                RestaurantTestData.Furniture("robot", FurnitureKind.Decor, 1, 1, cost: 3000, max: 1, category: QualityCategory.Hygiene, qualityPoints: 60, requiredLevel: 10));
            var place = _rig.MakePlace();
            var shop = _rig.MakePopup<FurnitureShopPanel>(place, 4, shop: true, out _, out _, out var cards);
            shop.OpenFiltered(QualityCategory.Hygiene);

            Assert.AreEqual(UiText.Format("furniture.need_level", 10), cards[0].Cost.text);
            Assert.IsFalse(cards[0].Primary.interactable);
            Assert.IsFalse(cards[0].Secondary.interactable);
        }

        [Test]
        public void Shop_Paginates_WhenMoreItemsThanCards()
        {
            _rig = new FurnitureUiRig(10000,
                RestaurantTestData.Furniture("a", FurnitureKind.Decor, 1, 1, cost: 1, max: 1),
                RestaurantTestData.Furniture("b", FurnitureKind.Decor, 1, 1, cost: 1, max: 1),
                RestaurantTestData.Furniture("c", FurnitureKind.Decor, 1, 1, cost: 1, max: 1));
            var place = _rig.MakePlace();
            var shop = _rig.MakePopup<FurnitureShopPanel>(place, 4, shop: true, out _, out _, out var cards);
            shop.Open();
            Assert.IsTrue(cards[3].Root.activeSelf);

            shop.NextPage();
            Assert.AreEqual(1, shop.Page);
            Assert.IsTrue(cards[0].Root.activeSelf);
            Assert.IsFalse(cards[1].Root.activeSelf, "5 items: page 2 holds one");
        }
    }
}
