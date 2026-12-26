using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Items;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Bán cá và viền độ hiếm của thẻ Item (khung D5).
    public class FishSellTests
    {
        private static FishSellPopup.Row[] Rows(string hot, params string[] have) =>
            FishSellPopup.Rows(Data().Cafe, hot, id => have.Contains(id) ? 2 : 0).ToArray();

        [Test]
        public void SellPopup_HotFishFirstPriceTimes3()
        {
            var rows = Rows(Koi);
            Assert.AreEqual((Koi, true, 60L, 180L), (rows[0].Id, rows[0].Hot, rows[0].BasePrice, rows[0].Price));
            Assert.AreEqual(1, rows.Count(r => r.Hot));
            Assert.AreEqual((Silver, 20L), (rows[1].Id, rows[1].Price), "còn lại theo danh mục, giá thường");
        }

        [Test]
        public void SellPopup_LegendaryShowsHint_NoButton()
        {
            Assert.IsFalse(Rows(Koi).Any(r => r.Id == Gold), "chưa có thì không lộ");
            var gold = Rows(Koi, Gold).Single(r => r.Id == Gold);
            Assert.IsFalse(gold.CanSell);

            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RestaurantHierarchy.PrefabPath("Panels", "FishSellPopup")));
            try
            {
                var row = go.GetComponentInChildren<FishSellRowView>(true);
                row.Show(gold, null, true);
                Assert.IsFalse(row.SellButton.gameObject.activeSelf);
                Assert.AreEqual(UiText.Get("cafe.fish_hint"), row.Price.text);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ItemSlot_BorderByRarity()
        {
            var card = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(InventoryPrefabBuilder.CardPath)).GetComponent<ItemCardView>();
            try
            {
                foreach (var rarity in new[] { ItemRarity.Common, ItemRarity.Rare, ItemRarity.Legendary })
                {
                    var item = ScriptableObject.CreateInstance<ItemDefinition>();
                    TestData.Edit(item, so => so.FindProperty("_rarity").intValue = (int)rarity);
                    card.Bind(new InventoryEntry { Id = "fish", Count = 1, Definition = item }, null);
                    Assert.AreEqual(ItemCardView.Palette.RarityOf(rarity), card.Border.color, rarity.ToString());
                    Object.DestroyImmediate(item);
                }
            }
            finally
            {
                Object.DestroyImmediate(card.gameObject);
            }
        }
    }
}
