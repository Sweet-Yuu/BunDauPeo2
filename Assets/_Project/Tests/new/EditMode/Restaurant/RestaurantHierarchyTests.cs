using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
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
                    var spots = RestaurantHierarchy.FxSpots.Where(d => d.Prefab == null && d.Parent == name && FxSpotsDone.Contains(d.Name)).Select(d => d.Name);
                    CollectionAssert.AreEqual(children.Where(c => !roots.Contains(c)).Concat(spots), group.Cast<Transform>().Select(t => t.name), $"{name} children (XRoot nested in X, fx spots last)");
                }
            });

        // Mỗi màn 1 dòng: X (script, luôn bật) phủ kín, không hình, là cha duy nhất của XRoot (spec 4.1, 6.1 bước 2).
        [Test]
        public void Pairs_ViewIsFullStretchParentOfItsRoot() =>
            WithRestaurant((scene, canvas) =>
            {
                Assert.AreEqual(24, RestaurantHierarchy.HolderToRoot.Count);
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

        // Điểm hiệu ứng đã tới lượt (kế hoạch D-023: Task 10 = 4 điểm HUD, Task 11 = 9 điểm còn lại; FxWinSpot ×3 cùng tên, khác prefab).
        private static readonly string[] FxSpotsDone =
        {
            "FxRainSpot", "FxCoinSpot", "FxIconicArriveSpot", "FxPlacePuffSpot",
            "FxUpgradeSpot", "FxLevelUpSpot", "FxStoryUnlockSpot", "FxWinSpot", "FxRevealLowSpot", "FxRevealMidSpot", "FxRevealTopSpot",
        };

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
                CollectionAssert.IsEmpty(AssetDatabase.GetDependencies(path, true).Where(d => d.Contains("/old/")), $"{path} depends on _Old/");
            }
        }

        // Spec 4.3: mỗi màn là gốc một prefab instance ở UI/Prefabs/new/Restaurant/<Nhóm>/<Tên>.prefab; ngoài 31 màn không gì dưới Canvas là prefab,
        // trừ 2 cảnh triệu hồi có sẵn, và khi Gacha đã là prefab thì chúng lồng trong nó.
        [Test]
        public void Screens_ArePrefabInstancesInTheirFolder() =>
            WithRestaurant((scene, canvas) =>
            {
                Assert.AreEqual(31, RestaurantHierarchy.Prefabs.Sum(p => p.Names.Length), "spec 4.3 lists 25 screens; Kattery v2 dropped AfkPopup, added FormationPage and the 6 cafe popups");
                var done = RestaurantHierarchy.Prefabs.Where(p => PrefabGroupsDone.Contains(p.Group)).ToList();
                foreach (var (group, names) in done)
                    foreach (var name in names)
                    {
                        var go = canvas.Find($"{group}/{name}")?.gameObject;
                        Assert.IsNotNull(go, $"{name} sits directly in {group}");
                        Assert.IsTrue(PrefabUtility.IsOutermostPrefabInstanceRoot(go), $"{name} is a prefab instance root");
                        Assert.AreEqual(RestaurantHierarchy.PrefabPath(group, name), PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go), $"{name} asset");
                    }

                var allowed = done.SelectMany(p => p.Names).Concat(Summons).Concat(RestaurantHierarchy.FxSpots.Select(d => d.Fx)).ToHashSet();
                var stray = canvas.GetComponentsInChildren<Transform>(true)
                    .Where(t => PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject) && !allowed.Contains(t.name)).Select(t => t.name);
                CollectionAssert.IsEmpty(stray, "only the 28 screens are prefab instances");

                if (!PrefabGroupsDone.Contains("Pages")) return;
                foreach (var summon in canvas.GetComponentsInChildren<Transform>(true).Where(t => Summons.Contains(t.name)))
                    Assert.AreEqual("GachaPanel_PH_1920x1080", PrefabUtility.GetOutermostPrefabInstanceRoot(summon.gameObject).name, $"{summon.name} nested in Gacha prefab");
            });

        // Spec 8.3: mỗi điểm có trong scene/prefab đúng cha, có FxSpot + ≥1 hiệu ứng con (prefab Fx*_PH), bật sẵn đúng bảng, ô của view trỏ đúng
        // điểm; điểm trong popup nằm trong hộp, không làm con trực tiếp của gốc có PopupMotion (spec 7.2).
        [Test]
        public void FxSpots_InPlace_WithEffect_AndWired() =>
            WithRestaurant((scene, canvas) =>
            {
                var defs = RestaurantHierarchy.FxSpots.Where(d => FxSpotsDone.Contains(d.Name)).ToList();
                Assert.AreEqual(13, defs.Count, "spec 8.3 lists 13 spots");
                CollectionAssert.AreEquivalent(FxSpotsDone, defs.Select(d => d.Name).Distinct(), "every finished spot is in the table");
                foreach (var def in defs)
                {
                    var root = def.Prefab == null ? canvas : canvas.Find(def.Prefab);
                    Assert.IsNotNull(root, $"{def.Name}: root {def.Prefab}");
                    var parent = root.Find(def.Parent);
                    Assert.IsNotNull(parent, $"{def.Name}: parent {def.Parent}");
                    var spot = parent.Find(def.Name);
                    Assert.IsNotNull(spot, $"{def.Name} sits under {def.Parent}");
                    var fxSpot = spot.GetComponent<FxSpot>();
                    Assert.IsNotNull(fxSpot, $"{def.Name} has FxSpot");
                    var motion = parent.GetComponent<PopupMotion>();
                    Assert.IsTrue(motion == null || new SerializedObject(motion).FindProperty("_box").objectReferenceValue == null, $"{def.Name} sits in the box, not directly under a PopupMotion root that has one");
                    Assert.IsTrue(spot.GetComponentsInChildren<IFxPlayable>(true).Length + spot.GetComponentsInChildren<ParticleSystem>(true).Length >= 1, $"{def.Name} has an effect child");
                    var fx = spot.Find(def.Fx);
                    Assert.IsNotNull(fx, $"{def.Name} holds {def.Fx}");
                    Assert.AreEqual(RestaurantHierarchy.FxPath(def.Fx), AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromOriginalSource(fx.gameObject)), $"{def.Name} effect prefab");
                    Assert.AreEqual(def.On, spot.gameObject.activeSelf, $"{def.Name} on by default");
                    Assert.AreEqual(def.On, new SerializedObject(fxSpot).FindProperty("_playOnEnable").boolValue, $"{def.Name} _playOnEnable");
                    if (def.Field == null) continue;
                    var host = string.IsNullOrEmpty(def.Host) ? root : root.Find(def.Host);
                    Assert.IsNotNull(host, $"{def.Name}: host {def.Host}");
                    var view = host.GetComponent(def.HostType);
                    Assert.IsNotNull(view, $"{def.Name}: {def.HostType.Name} on {def.Host}");
                    Assert.AreEqual(fxSpot, new SerializedObject(view).FindProperty(def.Field).objectReferenceValue, $"{def.HostType.Name}.{def.Field}");
                }
            });
    }
}
