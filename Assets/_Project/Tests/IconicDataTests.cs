using System.Linq;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Dữ liệu thật của khách quen (Phiên 5, Phụ lục A): 3 khách đủ cốt truyện song ngữ, mỗi khách một trò, bộ từ Wordle 30 đáp án.
    public class IconicDataTests
    {
        private static readonly string[] SpecAnswers =
        {
            "SAUCE", "SPICE", "CHILI", "LEMON", "MANGO", "PEACH", "GRAPE", "BREAD", "TABLE", "PLATE", "SPOON", "KNIFE", "CHAIR", "STOVE", "BASIL",
            "PASTE", "FRIED", "SALTY", "SWEET", "TASTY", "SPICY", "CRISP", "FRESH", "BROTH", "SNACK", "DRINK", "WATER", "TOAST", "STEAK", "BACON",
        };

        private static IconicConfig Config()
        {
            var guid = AssetDatabase.FindAssets("t:IconicConfig", new[] { "Assets/_Project" }).Single();
            return AssetDatabase.LoadAssetAtPath<IconicConfig>(AssetDatabase.GUIDToAssetPath(guid));
        }

        [Test]
        public void Config_Validates()
        {
            CollectionAssert.IsEmpty(Config().Validate());
        }

        [Test]
        public void Three_Customers_One_Mini_Game_Each()
        {
            var customers = Config().Customers.ToArray();
            CollectionAssert.AreEquivalent(new[] { "co_mai", "chu_tu", "thay_khoa" }, customers.Select(c => c.Id));
            CollectionAssert.AreEquivalent(new[] { "memory", "connect", "wordle" }, customers.Select(c => c.MiniGameId));
        }

        [Test]
        public void Every_Customer_Has_Four_Stories_In_Both_Languages()
        {
            foreach (var customer in Config().Customers)
            {
                for (var i = 0; i < IconicCustomerDefinition.StoryCount; i++)
                {
                    var script = customer.Story(i);
                    Assert.IsNotNull(script, $"{customer.Id}.story[{i}]");
                    Assert.That(script.Count, Is.InRange(1, 3), $"{customer.Id}.story[{i}] lines");
                    var titles = new SerializedObject(script);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(titles.FindProperty("_titleVi").stringValue), $"{customer.Id}.story[{i}] title vi");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(titles.FindProperty("_titleEn").stringValue), $"{customer.Id}.story[{i}] title en");
                    for (var j = 0; j < script.Count; j++)
                    {
                        Assert.IsFalse(string.IsNullOrWhiteSpace(script[j].TextVi), $"{customer.Id}[{i}][{j}] vi");
                        Assert.IsFalse(string.IsNullOrWhiteSpace(script[j].TextEn), $"{customer.Id}[{i}][{j}] en");
                    }
                }
            }
        }

        [Test]
        public void Every_Customer_Has_A_Level4_Story_Gift_In_The_Furniture_Catalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>("Assets/_Project/Restaurant/Data/FurnitureCatalog.asset");
            Assert.IsNotNull(catalog);
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var customer in Config().Customers)
            {
                Assert.IsFalse(string.IsNullOrEmpty(customer.GiftFurnitureId), customer.Id + " gift id");
                Assert.IsTrue(ids.Add(customer.GiftFurnitureId), customer.Id + " gift id is unique");
                Assert.IsTrue(catalog.TryGet(customer.GiftFurnitureId, out var gift), customer.Id + " gift in catalog");
                Assert.IsTrue(gift.StoryGift && gift.MaxOwned == 1 && gift.CoinCost == 0 && !gift.IsFunctional);
                Assert.IsEmpty(gift.Validate(), customer.Id + " gift valid");
            }
        }

        [Test]
        public void Wordle_Answers_Are_The_Thirty_Approved_Words()
        {
            var asset = Config().WordleAnswers;
            Assert.IsNotNull(asset);
            CollectionAssert.AreEquivalent(SpecAnswers, WordleWords.Parse(asset.text));
        }

        [Test]
        public void Wordle_Valid_List_Contains_Every_Answer_And_Hundreds_Of_Words()
        {
            var valid = WordleWords.Parse(Config().WordleValid.text);
            Assert.GreaterOrEqual(valid.Count, 500);
            foreach (var answer in SpecAnswers) Assert.IsTrue(valid.Contains(answer), answer);
        }
    }
}
