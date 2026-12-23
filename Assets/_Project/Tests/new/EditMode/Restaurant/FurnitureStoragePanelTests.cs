using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class FurnitureStoragePanelTests
    {
        private FurnitureUiRig _rig;
        private PlaceController _place;
        private FurnitureStoragePanel _panel;
        private GameObject _root;
        private Button _open;
        private FurnitureCard[] _cards;

        [SetUp]
        public void SetUp()
        {
            _rig = new FurnitureUiRig();
            _place = _rig.MakePlace();
            _panel = _rig.MakePopup<FurnitureStoragePanel>(_place, 4, shop: false, out _root, out _open, out _cards);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Count_IsOwnedMinusPlaced()
        {
            _rig.Furniture.BuyAsync("plant", place: false).Sync();
            _rig.Furniture.BuyAsync("plant", place: true).Sync();
            _rig.Furniture.BuyAsync("plant", place: false).Sync();

            _open.onClick.Invoke();

            Assert.AreEqual(3, _rig.Furniture.OwnedCount("plant"));
            Assert.AreEqual(UiText.Format("furniture.storage_card", 3, 2), _cards[0].Info.text, "3 owned - 1 placed");
            Assert.IsFalse(_cards[1].Root.activeSelf, "shelf not owned: no card");
        }

        [Test]
        public void Empty_ShowsNoticeAndNoCards()
        {
            _panel.Open();

            Assert.IsTrue(_rig.Root.transform.Find("Empty").gameObject.activeSelf);
            foreach (var card in _cards) Assert.IsFalse(card.Root.activeSelf);

            _rig.Furniture.BuyAsync("plant", place: false).Sync();
            Assert.IsFalse(_rig.Root.transform.Find("Empty").gameObject.activeSelf, "Refresh follows the layout events");
            Assert.IsTrue(_cards[0].Root.activeSelf);
        }

        [Test]
        public void Place_Disabled_WhenZeroInStorage()
        {
            _rig.Furniture.BuyAsync("plant", place: true).Sync();
            _panel.Open();

            Assert.IsTrue(_cards[0].Root.activeSelf, "fully placed still listed");
            Assert.IsFalse(_cards[0].Primary.interactable, "the only plant is on the floor");

            _rig.Furniture.BuyAsync("plant", place: false).Sync();
            Assert.IsTrue(_cards[0].Primary.interactable, "Refresh follows the layout and wallet events");
        }

        [Test]
        public void Place_ClosesPopupAndEntersPlaceMode()
        {
            _rig.Furniture.BuyAsync("shelf", place: false).Sync();
            _panel.Open();

            _cards[0].Primary.onClick.Invoke();

            Assert.IsFalse(_panel.IsOpen);
            Assert.IsTrue(_place.Active);
            Assert.IsTrue(_place.Mode.TryGetSelected(out var piece, out _));
            Assert.AreEqual("shelf", piece.Def.Id);
            Assert.AreEqual(1, _rig.Furniture.PlacedCount("shelf"));
        }

        [Test]
        public void Footer_ShowsPlacedAndDecor()
        {
            _rig.Furniture.BuyAsync("shelf", place: true).Sync();
            _panel.Open();

            var footer = (Text)new UnityEditor.SerializedObject(_panel).FindProperty("_footerText").objectReferenceValue;
            Assert.AreEqual(FurnitureViewText.Footer(1, 5f, 100), footer.text);
        }

        [Test]
        public void Open_And_Close_ToggleRoot()
        {
            _panel.Open();
            Assert.IsTrue(_root.activeSelf);
            _panel.Close();
            Assert.IsFalse(_root.activeSelf);
            Assert.IsFalse(_panel.IsOpen);
        }
    

        [Test]
        public void Place_WhenSaveFails_KeepsBoxOpenWithMessage()
        {
            _rig.Furniture.BuyAsync("plant", place: false).Sync();
            _open.onClick.Invoke();
            _rig.PersistOk = false;

            _panel.PlaceFromStorage(0);

            Assert.IsTrue(_panel.IsOpen);
            Assert.IsFalse(string.IsNullOrEmpty(_rig.Root.transform.Find("Message").GetComponent<Text>().text));
        }
    }
}
