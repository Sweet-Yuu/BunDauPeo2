using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class FurnitureShopPanelTests
    {
        private FurnitureUiRig _rig;
        private PlaceController _place;
        private FurnitureShopPanel _panel;
        private GameObject _root;
        private Button _open;
        private FurnitureCard[] _cards;

        private void Make(long coin = 10000)
        {
            _rig = new FurnitureUiRig(coin);
            _place = _rig.MakePlace();
            _panel = _rig.MakePopup<FurnitureShopPanel>(_place, 4, shop: true, out _root, out _open, out _cards);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Open_ShowsTwoCards_WithPointsPriceAndOwned()
        {
            Make();
            _open.onClick.Invoke();

            Assert.IsTrue(_panel.IsOpen);
            Assert.IsTrue(_cards[0].Root.activeSelf);
            Assert.IsTrue(_cards[1].Root.activeSelf);
            Assert.IsFalse(_cards[2].Root.activeSelf, "unused slots stay hidden");
            Assert.AreEqual(UiText.Format("furniture.shop_card", 3, 0, 5), _cards[0].Info.text);
            Assert.AreEqual(UiText.Format("furniture.coin", 200), _cards[0].Cost.text);
            Assert.AreEqual(UiText.Format("furniture.shop_card", 5, 0, 5), _cards[1].Info.text);
            Assert.AreEqual(UiText.Format("furniture.coin", 450), _cards[1].Cost.text);
        }

        [Test]
        public void BuyToStorage_Disabled_WhenNotEnoughCoin_OrMaxOwned()
        {
            Make(coin: 199);
            _panel.Open();
            Assert.IsFalse(_cards[0].Primary.interactable, "199 < 200");
            Assert.IsFalse(_cards[0].Secondary.interactable);

            _rig.Wallet.Grant(CurrencyType.Coin, 5000);
            Assert.IsTrue(_cards[0].Primary.interactable, "Refresh follows the wallet");

            for (var i = 0; i < 5; i++) _panel.Buy(0, place: false);
            Assert.AreEqual(5, _rig.Furniture.OwnedCount("plant"));
            Assert.IsFalse(_cards[0].Primary.interactable, "5 owned is the maximum");
            Assert.AreEqual(UiText.Format("furniture.shop_card", 3, 5, 5), _cards[0].Info.text);
        }

        [Test]
        public void BuyToStorage_SpendsCoin_AndKeepsPopupOpen()
        {
            Make(coin: 1000);
            _panel.Open();

            _cards[0].Primary.onClick.Invoke();

            Assert.AreEqual(800, _rig.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, _rig.Furniture.StorageCount("plant"));
            Assert.IsTrue(_panel.IsOpen);
            Assert.IsFalse(_place.Active);
        }

        [Test]
        public void BuyAndPlace_ClosesPopupAndEntersPlaceMode()
        {
            Make();
            _panel.Open();

            _cards[0].Secondary.onClick.Invoke();

            Assert.IsFalse(_panel.IsOpen);
            Assert.IsTrue(_place.Active);
            Assert.IsTrue(_place.Mode.TryGetSelected(out var piece, out _));
            Assert.AreEqual("plant", piece.Def.Id);
            Assert.AreEqual(1, _rig.Furniture.PlacedCount("plant"));
        }

        [Test]
        public void BuyAndPlace_NoRoom_ShowsNoRoomMessage_AndGoesToStorage()
        {
            Make(coin: 1000000);
            TestData.Edit(_rig.Furniture.Catalog.Items[3], so => so.FindProperty("_maxOwned").intValue = 200);
            _panel.Open();
            // Lấp kín sàn bằng chậu 1×1.
            for (var i = 0; i < 150 && _rig.Furniture.BuyAsync("plant", place: true).Sync().Status != FurnitureStatus.NoRoom; i++) { }
            var owned = _rig.Furniture.OwnedCount("plant");
            var placed = _rig.Furniture.PlacedCount("plant");
            _place.Exit();
            Assert.Greater(owned, placed, "the last purchase has no room");

            _panel.Buy(0, place: true);

            Assert.IsTrue(_panel.IsOpen, "popup stays open to show the message");
            Assert.IsFalse(_place.Active, "no place mode without room");
            Assert.AreEqual(owned + 1 - placed, _rig.Furniture.StorageCount("plant"), "bought and kept in storage");
        }

        [Test]
        public void Footer_ShowsPlacedCount_AndDecorOutOfMax()
        {
            Make();
            _panel.Open();
            Assert.AreEqual(FurnitureViewText.Footer(0, 0f, 100), _footer());

            _panel.Buy(0, place: true);
            _panel.Open();

            Assert.AreEqual(FurnitureViewText.Footer(1, 3f, 100), _footer());
            Assert.AreEqual(UiText.Format("furniture.coin", _rig.Wallet.Get(CurrencyType.Coin)), _coin());
        }

        [Test]
        public void NotEnoughCoin_ShowsMessage_AndChangesNothing()
        {
            Make(coin: 199);
            _panel.Open();

            _panel.Buy(0, place: false);

            Assert.AreEqual(UiText.Get("furniture.msg_not_enough"), _message());
            Assert.AreEqual(199, _rig.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(0, _rig.Furniture.OwnedCount("plant"));
        }

        [Test]
        public void Disabled_UnsubscribesFromWallet()
        {
            Make();
            _panel.Open();
            FurnitureUiRig.Call(_panel, "OnDisable");

            Assert.DoesNotThrow(() => _rig.Wallet.Grant(CurrencyType.Coin, 10));
        }

        private string _footer() => ((Text)new UnityEditor.SerializedObject(_panel).FindProperty("_footerText").objectReferenceValue).text;
        private string _coin() => ((Text)new UnityEditor.SerializedObject(_panel).FindProperty("_coinText").objectReferenceValue).text;
        private string _message() => ((Text)new UnityEditor.SerializedObject(_panel).FindProperty("_messageText").objectReferenceValue).text;
    

        // Review S3: lưu lỗi thì hộp phải ở lại để người chơi đọc báo lỗi, không đóng ngay.
        [Test]
        public void BuyAndPlace_WhenSaveFails_KeepsBoxOpenWithMessage()
        {
            Make();
            _open.onClick.Invoke();
            _rig.PersistOk = false;

            _panel.Buy(0, place: true);

            Assert.IsTrue(_panel.IsOpen, "the box stays so the save error is seen");
            Assert.IsFalse(string.IsNullOrEmpty(_rig.Root.transform.Find("Message").GetComponent<Text>().text));
            Assert.IsFalse(_place.Active, "not in place mode while the box is open");
        }
    }
}
