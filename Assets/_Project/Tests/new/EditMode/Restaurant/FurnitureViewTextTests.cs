using System.Collections.Generic;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Kho chỉ liệt kê món đã sở hữu (spec UI đợt 2, Việc 2).
    public class FurnitureViewTextTests
    {
        private FurnitureUiRig _rig;

        [SetUp]
        public void SetUp() => _rig = new FurnitureUiRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private static List<string> Ids(List<BunDauPeo.Restaurant.FurnitureDefinition> items) => items.ConvertAll(d => d.Id);

        [Test]
        public void StorageItems_NothingOwned_IsEmpty() =>
            Assert.IsEmpty(FurnitureViewText.StorageItems(_rig.Furniture.Catalog, _rig.Furniture.OwnedCount));

        [Test]
        public void StorageItems_OwnsOne_ListsOnlyThat()
        {
            _rig.Furniture.BuyAsync("shelf", place: false).Sync();
            CollectionAssert.AreEqual(new[] { "shelf" }, Ids(FurnitureViewText.StorageItems(_rig.Furniture.Catalog, _rig.Furniture.OwnedCount)));
        }

        [Test]
        public void StorageItems_FullyPlaced_StillListed()
        {
            _rig.Furniture.BuyAsync("plant", place: true).Sync();
            CollectionAssert.AreEqual(new[] { "plant" }, Ids(FurnitureViewText.StorageItems(_rig.Furniture.Catalog, _rig.Furniture.OwnedCount)));
        }

        [Test]
        public void StorageItems_KeepsCatalogOrder()
        {
            _rig.Furniture.BuyAsync("shelf", place: false).Sync();
            _rig.Furniture.BuyAsync("plant", place: false).Sync();
            CollectionAssert.AreEqual(new[] { "plant", "shelf" }, Ids(FurnitureViewText.StorageItems(_rig.Furniture.Catalog, _rig.Furniture.OwnedCount)));
        }
    }
}
