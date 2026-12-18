using System.Linq;
using BunDauPeo.EditorTools;
using NUnit.Framework;
using UnityEditor;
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

        // Nhóm đã tách prefab (kế hoạch D-023: Task 5 Panels, Build; Task 6 Pages, TopBar; Task 7 Popups, MiniGames, Alerts).
        private static readonly string[] PrefabGroupsDone = { "Panels", "Build", "Pages", "TopBar", "Popups", "MiniGames", "Alerts" };
        private static readonly string[] Summons = { "CommonSummon", "LegendarySummon" };

        // L-076: prefab màn không giữ script nhúng (!u!115); không kéo theo hình cũ trong _Old/.
        [Test]
        public void ScreenPrefabs_NoEmbeddedScript_NoOldRefs()
        {
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { RestaurantHierarchy.PrefabRoot }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            CollectionAssert.AreEquivalent(RestaurantHierarchy.Prefabs.Where(p => PrefabGroupsDone.Contains(p.Group)).SelectMany(p => p.Names.Select(n => RestaurantHierarchy.PrefabPath(p.Group, n))),
                paths, "one prefab file per finished screen");
            foreach (var path in paths)
            {
                StringAssert.DoesNotContain("!u!115", System.IO.File.ReadAllText(path), $"{path} embeds a script");
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(path, true).Where(d => d.Contains("/_Old/")), $"{path} depends on _Old/");
            }
        }

        // Spec 4.3: mỗi màn là gốc một prefab instance ở UI/Prefabs/Restaurant/<Nhóm>/<Tên>.prefab; ngoài 25 màn không gì dưới Canvas là prefab,
        // trừ 2 cảnh triệu hồi có sẵn, và khi Gacha đã là prefab thì chúng lồng trong nó.
        [Test]
        public void Screens_ArePrefabInstancesInTheirFolder() =>
            WithRestaurant((scene, canvas) =>
            {
                Assert.AreEqual(25, RestaurantHierarchy.Prefabs.Sum(p => p.Names.Length), "spec 4.3 lists 25 screens");
                var done = RestaurantHierarchy.Prefabs.Where(p => PrefabGroupsDone.Contains(p.Group)).ToList();
                foreach (var (group, names) in done)
                    foreach (var name in names)
                    {
                        var go = canvas.Find($"{group}/{name}")?.gameObject;
                        Assert.IsNotNull(go, $"{name} sits directly in {group}");
                        Assert.IsTrue(PrefabUtility.IsOutermostPrefabInstanceRoot(go), $"{name} is a prefab instance root");
                        Assert.AreEqual(RestaurantHierarchy.PrefabPath(group, name), PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go), $"{name} asset");
                    }

                var allowed = done.SelectMany(p => p.Names).Concat(Summons).ToHashSet();
                var stray = canvas.GetComponentsInChildren<Transform>(true)
                    .Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && !allowed.Contains(t.name)).Select(t => t.name);
                CollectionAssert.IsEmpty(stray, "only the 25 screens are prefab instances");

                if (!PrefabGroupsDone.Contains("Pages")) return;
                foreach (var summon in canvas.GetComponentsInChildren<Transform>(true).Where(t => Summons.Contains(t.name)))
                    Assert.AreEqual("GachaPanel_PH_1920x1080", PrefabUtility.GetOutermostPrefabInstanceRoot(summon.gameObject).name, $"{summon.name} nested in Gacha prefab");
            });
    }
}
