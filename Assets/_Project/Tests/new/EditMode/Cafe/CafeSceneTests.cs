using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Quán mới trong Restaurant.unity (CafeBuilder): tắt sẵn cạnh màn cũ, nối đủ ô, hình đúng chỗ.
    public class CafeSceneTests
    {
        private static void WithScene(System.Action<Scene> check) => RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, check);

        private static void AssertWired(Object target)
        {
            var it = new SerializedObject(target).GetIterator();
            while (it.NextVisible(true))
                if (it.propertyType == SerializedPropertyType.ObjectReference)
                    Assert.IsNotNull(it.objectReferenceValue, $"{target.GetType().Name}.{it.propertyPath}");
        }

        [Test]
        public void Scene_NewCafeIsOffByDefault_AndFullyWired() =>
            WithScene(scene =>
            {
                foreach (var name in new[] { "CafeWorld", "CafeDrag", "CafeHud" })
                    Assert.IsFalse(RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == name).gameObject.activeSelf, name);
                Assert.IsTrue(scene.GetRootGameObjects().Single(g => g.name == "World").activeSelf, "the old world stays the default");
                AssertWired(RestaurantSceneTests.All<CafeView>(scene).Single());
                AssertWired(RestaurantSceneTests.All<CafeCamera>(scene).Single());
                AssertWired(RestaurantSceneTests.All<TrendBoard>(scene).Single());
                AssertWired(RestaurantSceneTests.All<BuildingPopup>(scene).Single());
                AssertWired(RestaurantSceneTests.All<KitchenPopup>(scene).Single());
                AssertWired(RestaurantSceneTests.All<TrendPopup>(scene).Single());
                var config = AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath);
                var buildings = RestaurantSceneTests.All<BuildingView>(scene).ToArray();
                CollectionAssert.AreEquivalent(config.Buildings.Select(b => b.Id), buildings.Select(b => b.Id));
                foreach (var building in buildings) AssertWired(building);
                Assert.AreEqual(config.MaxCustomers, new SerializedObject(RestaurantSceneTests.All<CafeView>(scene).Single()).FindProperty("_customers").arraySize);
                var pages = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_pages");
                var wired = Enumerable.Range(0, pages.arraySize).Select(i => pages.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
                CollectionAssert.AllItemsAreNotNull(wired);
                CollectionAssert.AllItemsAreUnique(wired);
                Assert.AreEqual(3, wired.Count(p => p is BuildingPopup or KitchenPopup or TrendPopup), "the hub closes the cafe popups");
            });

        [Test]
        public void Scene_CafeSprites_AreCafeArt_SittingOnTheirCells() =>
            WithScene(scene =>
            {
                var world = scene.GetRootGameObjects().Single(g => g.name == "CafeWorld").transform;
                Assert.AreEqual(Vector3.zero, world.position);
                foreach (var part in new[] { "Ground", "Fixtures", "Buildings" })
                    foreach (var renderer in world.Find(part).GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        StringAssert.StartsWith(RestaurantArtImporter.CafeFolder + "/", AssetDatabase.GetAssetPath(renderer.sprite), renderer.name);
                        Assert.AreEqual(RestaurantArtImporter.CafePixelsPerUnit, renderer.sprite.pixelsPerUnit, renderer.name);
                        Assert.AreEqual(part == "Ground", renderer.sortingOrder < CafeSorting.Ground + 100, $"{renderer.name} order {renderer.sortingOrder}");
                    }

                // Bộ bàn: ghế sau < khách sau < bàn < ghế trước < khách trước.
                int Order(string name) => world.Find("Fixtures/" + name).GetComponent<SpriteRenderer>().sortingOrder;
                for (var i = 0; i < CafeLayout.Tables.Count; i++)
                {
                    int Sitting(int seat) => CafeSorting.OrderOf(CafeLayout.FloorToWorld(CafeLayout.SeatCell(i, seat)));
                    var orders = new[] { Order($"Table{i}Back"), Sitting(0), Order($"Table{i}"), Order($"Table{i}Front"), Sitting(1) };
                    CollectionAssert.IsOrdered(orders, $"table {i}: {string.Join(", ", orders)}");
                    CollectionAssert.AllItemsAreUnique(orders);
                }

                foreach (var building in world.Find("Buildings").GetComponentsInChildren<BuildingView>(true))
                {
                    var body = building.transform.Find("Body").GetComponent<SpriteRenderer>();
                    Assert.AreEqual(2f / 96f, building.transform.position.y - (body.transform.position.y - body.sprite.bounds.extents.y), 1e-3f, $"{building.Id}: bottom of the picture is the front corner");
                }

                Assert.AreEqual(world.Find("Actors").childCount, world.Find("Actors").GetComponentsInChildren<SortingGroup>(true).Length);
            });
    }
}
