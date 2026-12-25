using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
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
    // Quán dựng bằng sàn chữ nhật nghiêng (spec Thiết kế lại quán 5.6): thế giới có camera orthographic riêng, HUD vẫn là Canvas.
    public class RestaurantWorldSceneTests
    {
        private const string ConfigPath = "Assets/_Project/Restaurant/Data/new/RestaurantConfig.asset";

        internal static RestaurantConfig Config() => AssetDatabase.LoadAssetAtPath<RestaurantConfig>(ConfigPath);

        // Bố cục mặc định của asset thật: save trống, số bàn tối đa.
        internal static List<PlacedFurniture> DefaultLayout(int tables = 8)
        {
            var config = Config();
            return FurnitureLayout.Resolve(new PlayerSave(), config, config.Furniture, tables);
        }

        private static Sprite Square() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        private static FurnitureWorldView NewFurnitureView()
        {
            var go = new GameObject("FurnitureTest");
            var view = go.AddComponent<FurnitureWorldView>();
            var so = new SerializedObject(view);
            so.FindProperty("_sprite").objectReferenceValue = Square();
            so.FindProperty("_dishSprite").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void WithScene(System.Action<Scene> check) => RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, check);

        // Bốn bông hoa trang trí (Flower8..11_PH) mọc trên luống ở sân dưới (r ≥ Size), không lẫn vào phòng bếp hay phòng chính.
        [Test]
        public void RestaurantScene_GardenFlowers_SitOnTheYard() =>
            WithScene(scene =>
            {
                var flowers = RestaurantSceneTests.All<Transform>(scene).Where(t => t.name.StartsWith("Flower") && !t.name.StartsWith("FlowerShadow")).ToArray();
                Assert.AreEqual(8, flowers.Length, "four on the lower yard beds + four on the left garden, named Flower<i>_PH_<w>x<h>");
                foreach (var flower in flowers)
                {
                    var cell = GridMath.WorldToCell(flower.position);
                    Assert.That(cell.y, Is.InRange(FurnitureLayout.KitchenRows, FurnitureLayout.Size + FurnitureLayout.YardDepth), $"{flower.name} at {flower.position} row");
                    Assert.That(cell.x, Is.InRange(-FurnitureLayout.KitchenCols, FurnitureLayout.Size + FurnitureLayout.YardDepth), $"{flower.name} at {flower.position} col");
                }
            });

        // Mọi điểm đứng của khách và nhân viên (bàn, đi dạo) nằm trong sàn, đo theo toạ độ thế giới; điểm xuất hiện của khách nằm ngoài cổng (r < 0).
        [Test]
        public void RestaurantSpots_AllWorldPoints_InsideFloor()
        {
            var layout = DefaultLayout();
            var spots = new RestaurantSpots();
            spots.Rebuild(layout);
            var spawn = GridMath.WorldToCell(RestaurantSpots.DoorSpot);
            Assert.Less(spawn.y, 0f, "customers appear above the back wall");
            Assert.That(spawn.x, Is.InRange(3f, 5f), "in line with the gate");
            var points = new List<Vector2>();
            for (var i = 0; i < spots.TableCount; i++) points.Add(spots.Table(i));
            for (var i = 0; i < spots.WanderCount; i++) points.Add(spots.Wander(i));
            foreach (var p in points)
            {
                var cell = GridMath.WorldToCell(p);
                Assert.That(cell.x, Is.InRange(-0.001f, FurnitureLayout.Size + FurnitureLayout.YardDepth + 0.001f), $"{p} c");
                Assert.That(cell.y, Is.InRange(-0.001f, FurnitureLayout.Size + FurnitureLayout.YardDepth + 0.001f), $"{p} r");
            }
        }

        // Lưới ô của chế độ Xây dựng: gốc chứa mọi ô lưới tới cỡ tối đa (16×16 + sân 6), lưu sẵn trong scene và tắt lúc đầu; không còn Grid/Tilemap isometric.
        [Test]
        public void RestaurantScene_BuildGridLayer_CoversTheLargestFloor_StartsOff() =>
            WithScene(scene =>
            {
                var layer = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("BuildGrid_PH_"));
                Assert.IsFalse(layer.gameObject.activeSelf);
                var tiles = layer.GetComponentsInChildren<SpriteRenderer>(true);
                var bounds = tiles[0].bounds;
                foreach (var tile in tiles) bounds.Encapsulate(tile.bounds);
                var floor = GridMath.RestaurantBoundsFor(16, 6);
                Assert.AreEqual(floor.xMin, bounds.min.x, 0.05f);
                Assert.AreEqual(floor.xMax, bounds.max.x, 0.05f);
                Assert.AreEqual(floor.yMin, bounds.min.y, 0.05f);
                Assert.AreEqual(floor.yMax, bounds.max.y, 0.05f);
            });

        // Đọc ảnh gốc của sprite (không bật isReadable cho game): alpha tại điểm thế giới `world` trong sprite đặt ở `center`.
        private static float AlphaAt(Sprite sprite, Vector2 center, Vector2 world)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
                var local = (world - center) * sprite.pixelsPerUnit + new Vector2(texture.width, texture.height) / 2f;
                return texture.GetPixel(Mathf.Clamp(Mathf.RoundToInt(local.x), 0, texture.width - 1), Mathf.Clamp(Mathf.RoundToInt(local.y), 0, texture.height - 1)).a;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void RestaurantScene_NoIsometricGridOrTilemap_FloorIsTilesCoveringTheLargestFloor() =>
            WithScene(scene =>
            {
                Assert.IsEmpty(RestaurantSceneTests.All<Grid>(scene), "the Isometric Grid is gone");
                var names = RestaurantSceneTests.All<Transform>(scene).Select(t => t.name).ToArray();
                CollectionAssert.DoesNotContain(names, "Floor");
                Assert.IsFalse(names.Any(n => n.StartsWith("Tile_")));
                var surface = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("FloorSurface_PH_"));
                var tiles = surface.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.IsTrue(tiles.All(t => t.sortingOrder <= -999), "an Inspector-swappable SpriteRenderer per cell, under everything");
                // Cỡ tối đa 16×16 + sân sâu 6 = ô (c, r) ∈ [0, 22)²; mỗi ô một tile, bật theo cấp (RestaurantFloorView), lúc đầu tắt.
                Assert.GreaterOrEqual(tiles.Count(t => t.GetComponent<FloorPart>().Kind == FloorPartKind.Floor), 22 * 22);
                Assert.IsNotNull(RestaurantSceneTests.All<RestaurantFloorView>(scene).Single(), "one view toggles the tiles");
                foreach (var edge in new[] { "KitchenFloor_PH_" })
                    Assert.IsNotNull(RestaurantSceneTests.All<Transform>(scene).SingleOrDefault(t => t.name.StartsWith(edge)), edge);
                Assert.IsFalse(RestaurantSceneTests.All<Transform>(scene).Any(t => t.name.StartsWith("FloorEdge")), "the yard opens straight onto the floor: no slab edges");
                // Vệt bẩn và robot là object _PH tắt sẵn, không bấm được.
                Assert.AreEqual(3, RestaurantSceneTests.All<Transform>(scene).Count(t => t.name.StartsWith("Dirt") && t.name.Contains("_PH_64x32")));
                Assert.IsNotNull(RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("VacuumRobot_PH_")));
            });

        // Tường sau hở cổng c ∈ [3, 5), tường trái cao; phòng bếp có hai tường ngăn thấp (hở cửa r ∈ [2, 4)) và khung cửa; cửa hông cảnh trên tường trái; không còn cửa/thảm cũ.
        [Test]
        public void RestaurantScene_HasGappedBackWall_LeftWalls_KitchenWalls_AndSideDoor() =>
            WithScene(scene =>
            {
                var all = RestaurantSceneTests.All<Transform>(scene).Where(t => t.root.name != "CafeWorld").ToList(); // quán mới có cửa và thảm riêng
                var names = all.Select(t => t.name).ToArray();
                foreach (var name in new[] { "WallBackLeft", "WallBackSeg5", "WallBackCap10", "WallLeftSeg9", "WallLeftCap10", "WallLeftTop", "WallLeftLintel", "WallKitchenLeft", "Gate", "SideDoor", "KitchenDoor", "WallKitchenRight0", "WallKitchenRight1", "WallKitchenRight4", "WallKitchenRight5", "WallKitchenBottom" })
                    CollectionAssert.Contains(names, name);
                foreach (var name in new[] { "WallBack", "Door", "DoorMat" }) CollectionAssert.DoesNotContain(names, name);
                Assert.IsFalse(names.Any(n => n.StartsWith("WallGlass_PH_")), "plain planks like the reference, no window");
                Rect B(string name) => (Rect)Rect.MinMaxRect(all.Single(t => t.name == name).GetComponentInChildren<SpriteRenderer>().bounds.min.x, all.Single(t => t.name == name).GetComponentInChildren<SpriteRenderer>().bounds.min.y,
                    all.Single(t => t.name == name).GetComponentInChildren<SpriteRenderer>().bounds.max.x, all.Single(t => t.name == name).GetComponentInChildren<SpriteRenderer>().bounds.max.y);
                var backLeft = B("WallBackLeft");
                var backRight = B("WallBackSeg5");
                var left = B("WallLeftSeg9");
                var gate = B("Gate");
                Assert.AreEqual(GridMath.CellToWorld(-FurnitureLayout.KitchenCols, 0).x, backLeft.xMin, 0.02f, "back wall runs over the kitchen too");
                Assert.AreEqual(GridMath.CellToWorld(3, 0).x, backLeft.xMax - GridMath.RowShearX * 0.12f, 0.02f, "left piece stops at the gate");
                Assert.AreEqual(GridMath.CellToWorld(5, 0).x, backRight.xMin, 0.02f, "right piece starts after the gate");
                Assert.Less(gate.xMin, backLeft.xMax, "the gate frame overlaps the wall ends");
                Assert.Greater(gate.xMax, backRight.xMin, "the gate frame overlaps the wall ends");
                Assert.Less(B("WallKitchenBottom").height, backLeft.height, "the partition is lower than the outer wall");
                var door = GridMath.WorldToCell(new Vector2(B("SideDoor").xMin, B("SideDoor").yMin));
                Assert.AreEqual(0f, door.x, 0.05f, "side door foot is on the left edge (c = 0)");
                Assert.AreEqual(9f, door.y, 0.05f, "ending at r = 9");
                var lintel = B("WallLeftLintel");
                Assert.AreEqual(B("SideDoor").yMin + 0.8f, lintel.yMin, 0.03f, "the lintel sits right on top of the door leaf");
                Assert.Less(B("WallLeftTop").height, B("WallLeftSeg9").height, "the piece next to the kitchen continues the low partition, so no tall stub rises over the kitchen corner");
                Assert.AreEqual(B("WallKitchenRight5").height, B("WallLeftTop").height, 0.03f, "same height as the low partition it continues");
                Assert.AreEqual(B("WallKitchenRight5").width, B("WallKitchenRight4").width, 0.01f, "low pieces are identical cells");
            });

        // Tường sau và tường trái phủ đúng chiều dài sàn đã mở ở mọi cỡ: đoạn một ô c < N (sau) / 9 ≤ r < N (trái) bật, đúng một đầu tường ở đích.
        [TestCase(8)]
        [TestCase(10)]
        [TestCase(12)]
        [TestCase(16)]
        public void RestaurantScene_WallsCoverTheOpenedFloorLength(int n) =>
            WithScene(scene =>
            {
                var view = RestaurantSceneTests.All<RestaurantFloorView>(scene).Single();
                FurnitureUiRig.Call(view, "OnEnable");
                view.Apply(n, 2);
                var parts = RestaurantSceneTests.All<FloorPart>(scene);
                var back = parts.Where(p => p.Kind == FloorPartKind.WallBack && p.gameObject.activeSelf).Select(p => p.Col).OrderBy(c => c).ToArray();
                CollectionAssert.AreEqual(Enumerable.Range(5, n - 5).ToArray(), back, "back wall right of the gate runs to column N");
                var left = parts.Where(p => p.Kind == FloorPartKind.WallLeft && p.gameObject.activeSelf).Select(p => p.Col).OrderBy(c => c).ToArray();
                CollectionAssert.AreEqual(Enumerable.Range(9, Mathf.Max(0, n - 9)).ToArray(), left, "left wall under the door runs to row N");
                CollectionAssert.AreEqual(new[] { n }, parts.Where(p => p.Kind == FloorPartKind.WallBackCap && p.gameObject.activeSelf).Select(p => p.Col).ToArray());
                CollectionAssert.AreEqual(new[] { Mathf.Max(n, 9) }, parts.Where(p => p.Kind == FloorPartKind.WallLeftCap && p.gameObject.activeSelf).Select(p => p.Col).ToArray());
            });

        [Test]
        public void RestaurantScene_WorldCameraIsOrthographic_AndHudCanvasIsOverlay() =>
            WithScene(scene =>
            {
                var camera = RestaurantSceneTests.All<Camera>(scene).Single();
                Assert.IsTrue(camera.orthographic);
                Assert.AreEqual("MainCamera", camera.tag);
                Assert.AreEqual(Config().MinCameraSize, camera.orthographicSize, 0.001f);
                Assert.AreEqual(RestaurantCamera.Home.x, camera.transform.position.x, 0.001f);
                Assert.AreEqual(RestaurantCamera.Home.y, camera.transform.position.y, 0.001f);
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting);
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
                // Ngưỡng kéo 12 px (spec 5.2).
                Assert.AreEqual(12, RestaurantSceneTests.All<UnityEngine.EventSystems.EventSystem>(scene).Single().pixelDragThreshold);
            });

        [Test]
        public void Furniture_DefaultLayout_PiecesMatchFootprintsAndNamesKept()
        {
            var view = NewFurnitureView();
            try
            {
                var layout = DefaultLayout();
                view.Sync(layout);
                foreach (var placed in layout)
                {
                    var name = placed.Def.Kind switch
                    {
                        FurnitureKind.Kitchen => "Kitchen",
                        FurnitureKind.Cashier => "Counter",
                        _ => $"Table{placed.Index}",
                    };
                    var piece = view.transform.Find(name);
                    Assert.IsNotNull(piece, name);
                    // Mặt trên là hình bình hành theo dấu chân: tâm AABB khớp tâm dấu chân nâng lên BlockHeight, rộng w·W + h·RowShearX, cao w·TiltY + h·RowDropY (UISprite có góc bo nên dưới một chút).
                    var top = piece.Find("Top").GetComponentInChildren<SpriteRenderer>();
                    var size = placed.Size;
                    var center = GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f) + new Vector2(0f, placed.Def.BlockHeight);
                    Assert.AreEqual(center.x, top.bounds.center.x, 0.02f, name + " x");
                    Assert.AreEqual(center.y, top.bounds.center.y, 0.02f, name + " y");
                    Assert.AreEqual(size.x * GridMath.CellWidth + size.y * GridMath.RowShearX, top.bounds.size.x, 0.1f, name + " width");
                    Assert.AreEqual(size.x * GridMath.TiltY + size.y * GridMath.RowDropY, top.bounds.size.y, 0.1f, name + " height");
                    if (placed.Def.BlockHeight > 0f)
                    {
                        Assert.IsNotNull(piece.Find("Front"), name + " front face");
                        Assert.IsNotNull(piece.Find("SideRight"), name + " right face");
                        Assert.IsNull(piece.Find("SideLeft"), name + " no left face (it faces away)");
                        var front = piece.Find("Front").GetComponentInChildren<SpriteRenderer>().bounds;
                        Assert.AreEqual(size.x * GridMath.CellWidth, front.size.x, 0.1f, name + " front spans the footprint width");
                        Assert.AreEqual(placed.Def.BlockHeight + size.x * GridMath.TiltY, front.size.y, 0.1f, name + " front height (the edge slopes with the c axis)");
                    }
                }

                Assert.AreEqual(2 + 8, layout.Count(p => p.Def.IsFunctional));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void Furniture_DoNotOverlapInCellSpace()
        {
            var taken = new HashSet<Vector2Int>();
            foreach (var placed in DefaultLayout())
            {
                var size = placed.Size;
                for (var c = 0; c < size.x; c++)
                for (var r = 0; r < size.y; r++)
                    Assert.IsTrue(taken.Add(new Vector2Int(placed.Col + c, placed.Row + r)), $"{placed.Def.Id}{placed.Index} overlaps at ({placed.Col + c},{placed.Row + r})");
            }
        }

        [Test]
        public void Tables_HaveDishesInOrder()
        {
            var view = NewFurnitureView();
            try
            {
                view.Sync(DefaultLayout());
                for (var i = 0; i < 8; i++)
                {
                    var dish = view.Dish(i);
                    Assert.IsNotNull(dish, $"Dish({i})");
                    Assert.AreEqual("Dish_PH_40x24", dish.name);
                    Assert.AreSame(view.transform.Find($"Table{i}"), dish.transform.parent, $"Dish({i}) sits on Table{i}");
                    Assert.IsFalse(dish.activeSelf, $"Dish({i}) starts hidden");
                }

                Assert.IsNull(view.Dish(8));
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void RestaurantView_SpotsComeFromLayout_AndAreInsideFloor()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(DefaultLayout());
            Assert.AreEqual(8, spots.TableCount);
            var points = new List<(string Name, Vector2 World)>();
            for (var i = 0; i < 3; i++)
            {
                points.Add(($"Cook{i}", spots.Cook(i)));
                points.Add(($"Server{i}", spots.Server(i)));
                points.Add(($"Cashier{i}", spots.Cashier(i)));
            }

            for (var i = 0; i < 8; i++) points.Add(($"Table{i}", spots.Table(i)));
            foreach (var (name, world) in points)
            {
                var cell = GridMath.WorldToCell(world);
                Assert.That(cell.x, Is.InRange(-FurnitureLayout.KitchenCols - 0.001f, FurnitureLayout.Size + FurnitureLayout.YardDepth + 0.001f), $"{name} c");
                Assert.That(cell.y, Is.InRange(-0.001f, FurnitureLayout.Size + FurnitureLayout.YardDepth + 0.001f), $"{name} r");
            }

            // Phòng bếp (c < 3, r < 6): ô nấu và ô bưng nằm trong; thu ngân và bàn nằm ngoài.
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(InKitchen(spots.Cook(i)), $"Cook{i}");
                Assert.IsTrue(InKitchen(spots.Server(i)), $"Server{i}");
            }

            Assert.IsFalse(InKitchen(spots.Cashier(0)), "cashier is in the main room");
            for (var i = 0; i < 8; i++) Assert.IsFalse(InKitchen(spots.Table(i)), $"Table{i} is outside the kitchen");
        }

        private static bool InKitchen(Vector2 world)
        {
            var cell = GridMath.WorldToCell(world);
            return FurnitureLayout.InKitchen(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
        }

        [Test]
        public void IsoShapes_Face_CoversTheParallelogram()
        {
            var parent = new GameObject("IsoParent").transform;
            try
            {
                var sprite = Square();
                var origin = new Vector2(1f, 2f);
                var e1 = new Vector2(0.5f, -0.25f) * 3f;
                var e2 = new Vector2(0f, -0.6f);
                var renderer = IsoShapes.Face(parent, "F", sprite, origin, e1, e2, Color.white);
                var half = (Vector2)sprite.bounds.extents;
                // Góc (−, −) của sprite là `origin + e1·0 + e2·0`... trong hệ sprite: u = (x/size.x + 0,5), v = (y/size.y + 0,5) → origin + u·e1 + v·e2.
                foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    var local = new Vector3(sx * half.x, sy * half.y, 0f);
                    var expected = origin + (sx * 0.5f + 0.5f) * e1 + (sy * 0.5f + 0.5f) * e2;
                    var actual = renderer.transform.TransformPoint(local);
                    Assert.AreEqual(expected.x, actual.x, 0.001f, $"corner {sx},{sy} x");
                    Assert.AreEqual(expected.y, actual.y, 0.001f, $"corner {sx},{sy} y");
                }
            }
            finally
            {
                Object.DestroyImmediate(parent.gameObject);
            }
        }

        private static RestaurantCamera NewCamera(out GameObject root)
        {
            root = new GameObject("CameraTest");
            var camera = root.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.4f;
            // Cỡ ảnh cố định để pixelHeight không phụ thuộc cửa sổ Editor.
            camera.targetTexture = new RenderTexture(100, 100, 0);
            var view = root.AddComponent<RestaurantCamera>();
            var so = new SerializedObject(view);
            so.FindProperty("_camera").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.position = new Vector3(RestaurantCamera.Home.x, RestaurantCamera.Home.y, -10f);
            return view;
        }

        private static void DestroyCamera(GameObject root)
        {
            var rt = root.GetComponent<Camera>().targetTexture;
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(rt);
        }

        [Test]
        public void RestaurantCamera_Clamp_KeepsCenterInsidePanLimit()
        {
            var home = RestaurantCamera.Home;
            Assert.AreEqual(home, RestaurantCamera.Clamp(home, 3f));
            Assert.AreEqual(new Vector2(home.x + 3f, home.y - 3f), RestaurantCamera.Clamp(new Vector2(100f, -100f), 3f));
            Assert.AreEqual(new Vector2(home.x - 3f, home.y + 3f), RestaurantCamera.Clamp(new Vector2(-100f, 100f), 3f));
            Assert.AreEqual(home, RestaurantCamera.Clamp(new Vector2(100f, 100f), 0f), "limit 0 pins the camera at home");
        }

        [Test]
        public void RestaurantCamera_DragMovesCenter()
        {
            var view = NewCamera(out var root);
            try
            {
                var start = view.Center;
                // 100 px = 6,8 đơn vị; kéo sang trái 20 px thì thế giới đi theo ngón tay nên tâm đi sang phải 1,36.
                view.Pan(new Vector2(-20f, 0f));
                Assert.AreEqual(start.x + 1.36f, view.Center.x, 0.01f);
                Assert.AreEqual(start.y, view.Center.y, 0.001f);
                view.Pan(new Vector2(-5000f, 5000f));
                Assert.AreEqual(RestaurantCamera.Home.x + 3f, view.Center.x, 0.001f, "clamped at the right edge");
                Assert.AreEqual(RestaurantCamera.Home.y - 3f, view.Center.y, 0.001f, "clamped at the bottom edge");
                var focus = RestaurantCamera.Home + new Vector2(0.5f, 1f);
                view.FocusOn(focus);
                Assert.AreEqual(focus.x, view.Center.x, 0.001f);
                Assert.AreEqual(focus.y, view.Center.y, 0.001f);
            }
            finally
            {
                DestroyCamera(root);
            }
        }

        [Test]
        public void Scene_DoesNotDependOnOldFolder()
        {
            foreach (var path in AssetDatabase.GetDependencies(ProjectSetup.RestaurantScenePath, true))
                Assert.IsFalse(path.Contains("/old/"), $"scene depends on {path}");
        }

        // Hình thế giới là ảnh tạm nét trong Art/Restaurant (192 px/đơn vị), không còn UISprite 32 px phóng to (mép mềm, góc bo).
        [Test]
        public void Scene_WorldSpritesAreTheCrispRestaurantArt() =>
            WithScene(scene =>
            {
                var sprites = RestaurantSceneTests.All<SpriteRenderer>(scene).Where(r => r.transform.root.name != "CafeWorld").Select(r => r.sprite).ToList();
                Assert.IsNotEmpty(sprites);
                foreach (var sprite in sprites)
                {
                    Assert.IsNotNull(sprite);
                    Assert.IsTrue(AssetDatabase.GetAssetPath(sprite).StartsWith(RestaurantArtImporter.Folder + "/"), $"{sprite.name} is not restaurant art");
                    Assert.AreEqual(RestaurantArtImporter.PixelsPerUnit, sprite.pixelsPerUnit, $"{sprite.name} ppu");
                }
            });

        // Món có hình vẽ sẵn: ảnh rộng đúng hộp bao dấu chân, đáy ảnh = đáy hộp bao, nên không lệch dù xoay; hai hướng xoay dùng hai ảnh.
        [Test]
        public void Furniture_Art_FitsTheFootprintBox_PerRotation() =>
            WithScene(scene =>
            {
                var view = RestaurantSceneTests.All<FurnitureWorldView>(scene).Single();
                var layout = DefaultLayout();
                var instance = Object.Instantiate(view.gameObject);
                try
                {
                    var built = instance.GetComponent<FurnitureWorldView>();
                    foreach (var rotation in new[] { 0, 1 })
                    {
                        var rotated = layout.Select(p => new PlacedFurniture(p.Def, p.Index, p.Col, p.Row, rotation)).ToList();
                        built.Sync(rotated);
                        foreach (var placed in rotated)
                        {
                            var name = placed.Def.Kind switch { FurnitureKind.Kitchen => "Kitchen", FurnitureKind.Cashier => "Counter", _ => $"Table{placed.Index}" };
                            var art = instance.transform.Find(name).Find("Art").GetComponent<SpriteRenderer>();
                            var size = placed.Size;
                            var box = GridMath.FootprintBounds(placed.Col, placed.Row, size.x, size.y);
                            Assert.AreEqual(box.width, art.bounds.size.x, 0.02f, $"{name} r{rotation} width");
                            Assert.AreEqual(box.xMin, art.bounds.min.x, 0.02f, $"{name} r{rotation} left");
                            Assert.AreEqual(box.yMin, art.bounds.min.y, 0.02f, $"{name} r{rotation} bottom");
                            Assert.GreaterOrEqual(art.bounds.size.y, box.height, $"{name} r{rotation} at least the footprint tall");
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(instance);
                }
            });

        [Test]
        public void Scene_ActorsAndFurnitureSortByGroup_FloorUnderEverything() =>
            WithScene(scene =>
            {
                var floor = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("FloorSurface_PH_")).GetComponentInChildren<SpriteRenderer>(true);
                var gridLayer = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("BuildGrid_PH_")).GetComponentInChildren<SpriteRenderer>(true);
                Assert.Greater(gridLayer.sortingOrder, floor.sortingOrder, "the build grid draws over the floor");
                Assert.Less(gridLayer.sortingOrder, -500, "and still under every piece");
                Assert.Less(floor.sortingOrder, -500);
                foreach (var template in RestaurantSceneTests.All<SortingGroup>(scene)) Assert.IsNotNull(template);
                Assert.AreEqual(0, RestaurantSceneTests.All<RawImage>(scene).Length);
            });
    }
}
