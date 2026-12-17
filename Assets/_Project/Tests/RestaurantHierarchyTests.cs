using System.Linq;
using BunDauPeo.EditorTools;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // D-023: Canvas của Restaurant.unity chia 8 nhóm theo lớp vẽ + FxLayer (spec 4.2). Nhóm phủ kín, không hình, không script,
    // nên con của nhóm hiện y như khi nằm thẳng trong Canvas.
    public class RestaurantHierarchyTests
    {
        private static void WithRestaurant(System.Action<Scene, Transform> check) =>
            RestaurantSceneTests.WithScene(RestaurantHierarchy.ScenePath,
                scene => check(scene, RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform));

        internal static void AssertFullStretchEmpty(Transform t)
        {
            var rect = (RectTransform)t;
            Assert.AreEqual(Vector2.zero, rect.anchorMin, $"{t.name} anchorMin");
            Assert.AreEqual(Vector2.one, rect.anchorMax, $"{t.name} anchorMax");
            Assert.AreEqual(Vector2.zero, rect.offsetMin, $"{t.name} offsetMin");
            Assert.AreEqual(Vector2.zero, rect.offsetMax, $"{t.name} offsetMax");
            Assert.AreEqual(Vector3.one, rect.localScale, $"{t.name} scale");
            Assert.AreEqual(Quaternion.identity, rect.localRotation, $"{t.name} rotation");
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.pivot, $"{t.name} pivot");
        }

        [Test]
        public void Canvas_IsEightGroupsThenFxLayer_FullStretchNoGraphic() =>
            WithRestaurant((scene, canvas) =>
            {
                CollectionAssert.AreEqual(RestaurantHierarchy.Groups.Select(g => g.Group).Append(RestaurantHierarchy.FxLayer),
                    canvas.Cast<Transform>().Select(t => t.name), "canvas children");
                foreach (var (name, children) in RestaurantHierarchy.Groups)
                {
                    var group = canvas.Find(name);
                    AssertFullStretchEmpty(group);
                    CollectionAssert.AreEqual(new[] { typeof(RectTransform) }, group.GetComponents<Component>().Select(c => c.GetType()), $"{name} has no graphic, canvas or script");
                    var roots = RestaurantHierarchy.HolderToRoot.Values.ToHashSet();
                    CollectionAssert.AreEqual(children.Where(c => !roots.Contains(c)), group.Cast<Transform>().Select(t => t.name), $"{name} children (XRoot nested in X)");
                }
            });

        // Mỗi màn 1 dòng: X (script, luôn bật) phủ kín, không hình, là cha duy nhất của XRoot (spec 4.1, 6.1 bước 2).
        [Test]
        public void Pairs_ViewIsFullStretchParentOfItsRoot() =>
            WithRestaurant((scene, canvas) =>
            {
                Assert.AreEqual(19, RestaurantHierarchy.HolderToRoot.Count);
                foreach (var (holderName, rootName) in RestaurantHierarchy.HolderToRoot)
                {
                    var group = RestaurantHierarchy.Groups.Single(g => g.Children.Contains(holderName));
                    var holder = canvas.Find($"{group.Group}/{holderName}");
                    Assert.IsNotNull(holder, $"{holderName} sits directly in {group.Group}");
                    Assert.AreEqual(1, holder.childCount, $"{holderName} has only its root");
                    Assert.AreEqual(rootName, holder.GetChild(0).name, $"{holderName} child");
                    AssertFullStretchEmpty(holder);
                    Assert.IsNull(holder.GetComponent<Graphic>(), $"{holderName} has no graphic");
                    Assert.IsNull(holder.GetComponent<Canvas>(), $"{holderName} has no canvas");
                    Assert.IsNull(holder.GetComponent<CanvasGroup>(), $"{holderName} has no canvas group");
                    Assert.IsTrue(holder.gameObject.activeSelf, $"{holderName} stays on to listen for events");
                }
            });
    }
}
