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
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Quán dựng bằng Tilemap hình thoi (spec Nội thất 5): thế giới có camera orthographic riêng, HUD vẫn là Canvas.
    public class RestaurantWorldSceneTests
    {
        private const string ConfigPath = "Assets/_Project/Restaurant/Data/RestaurantConfig.asset";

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

        // Bụi hoa trang trí (Flower8..11_PH) nằm cách sàn ≥ 3 ô: sàn 10×10 chạm tới y −5 nên hoa cũ ở y −4,6..−5 trông như người đứng lệch dưới sàn.
        [Test]
        public void RestaurantScene_GardenFlowers_ClearOfTheFloor() =>
            WithScene(scene =>
            {
                var flowers = RestaurantSceneTests.All<Transform>(scene).Where(t => t.name.StartsWith("Flower") && !t.name.StartsWith("FlowerShadow")).ToArray();
                Assert.AreEqual(4, flowers.Length, "four flowers named Flower<i>_PH_<w>x<h>");
                foreach (var flower in flowers)
                {
                    var name = flower.name;
                    var cell = GridMath.WorldToCell(flower.position);
                    var beyond = Mathf.Max(cell.x, cell.y) - FurnitureLayout.Size;
                    Assert.GreaterOrEqual(beyond, 3f, $"{name} at {flower.position} is only {beyond} cells past the floor");
                }
            });

        // Mọi điểm đứng của khách và nhân viên (bàn, bếp, thu ngân, cửa, đi dạo) nằm trong sàn, đo theo toạ độ thế giới.
        [Test]
        public void RestaurantSpots_AllWorldPoints_InsideFloorDiamond()
        {
            var layout = DefaultLayout();
            var spots = new RestaurantSpots();
            spots.Rebuild(layout);
            var points = new List<Vector2> { RestaurantSpots.DoorSpot };
            for (var i = 0; i < spots.TableCount; i++) points.Add(spots.Table(i));
            for (var i = 0; i < spots.WanderCount; i++) points.Add(spots.Wander(i));
            foreach (var p in points)
            {
                var cell = GridMath.WorldToCell(p);
                Assert.That(cell.x, Is.InRange(-0.001f, FurnitureLayout.Size + 0.001f), $"{p} c");
                Assert.That(cell.y, Is.InRange(-0.001f, FurnitureLayout.Size + 0.001f), $"{p} r");
            }
        }

        // Lưới ô của chế độ Xây dựng: Tilemap trong Grid, đủ 100 ô, tâm ô đúng GridMath, lưu sẵn trong scene và tắt lúc đầu.
        [Test]
        public void RestaurantScene_BuildGridLayer_100CellsOnGridMath_StartsOff() =>
            WithScene(scene =>
            {
                var layer = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == "BuildGrid_PH_10x10");
                Assert.IsFalse(layer.gameObject.activeSelf);
                var tilemap = layer.GetComponent<Tilemap>();
                Assert.AreSame(RestaurantSceneTests.All<Grid>(scene).Single().transform, layer.parent, "inside the Grid");
                var used = 0;
                foreach (var position in tilemap.cellBounds.allPositionsWithin)
                    if (tilemap.GetTile(position) != null) used++;
                Assert.AreEqual(FurnitureLayout.Size * FurnitureLayout.Size, used);
                // Mỗi ô nằm đúng tâm ô GridMath (c đi xuống-phải, r đi xuống-trái): lưới logic không đổi dù sàn đổi hình.
                for (var c = 0; c < FurnitureLayout.Size; c++)
                for (var r = 0; r < FurnitureLayout.Size; r++)
                {
                    var cell = RestaurantSceneBuilder_CellOf(c, r);
                    Assert.IsNotNull(tilemap.GetTile(cell), $"tile at ({c},{r})");
                    Assert.AreEqual(GridMath.CellToWorld(c + 0.5f, r + 0.5f).x, tilemap.GetCellCenterWorld(cell).x, 0.001f, $"x of ({c},{r})");
                    Assert.AreEqual(GridMath.CellToWorld(c + 0.5f, r + 0.5f).y, tilemap.GetCellCenterWorld(cell).y, 0.001f, $"y of ({c},{r})");
                }
            });

        [Test]
        public void RestaurantScene_HasGridIsometric_WithOneSolidFloorSurface() =>
            WithScene(scene =>
            {
                var grid = RestaurantSceneTests.All<Grid>(scene).Single();
                Assert.AreEqual(GridLayout.CellLayout.Isometric, grid.cellLayout);
                Assert.AreEqual(new Vector3(1f, 0.5f, 1f), grid.cellSize);
                var names = RestaurantSceneTests.All<Transform>(scene).Select(t => t.name).ToArray();
                CollectionAssert.DoesNotContain(names, "Floor", "the 100-cell floor tilemap is gone");
                Assert.IsFalse(names.Any(n => n.StartsWith("Tile_Floor")));
                var surface = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == "FloorSurface_PH_1280x640");
                var renderer = surface.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(renderer, "an Inspector-swappable SpriteRenderer");
                Assert.AreEqual(-1000, renderer.sortingOrder);
                // Bốn góc của mặt sàn trùng góc khối 10×10 của GridMath.
                var n = FurnitureLayout.Size;
                var bounds = renderer.bounds;
                Assert.AreEqual(GridMath.CellToWorld(0, n).x, bounds.min.x, 0.02f, "left corner");
                Assert.AreEqual(GridMath.CellToWorld(n, 0).x, bounds.max.x, 0.02f, "right corner");
                Assert.AreEqual(GridMath.CellToWorld(0, 0).y, bounds.max.y, 0.02f, "top corner");
                Assert.AreEqual(GridMath.CellToWorld(n, n).y, bounds.min.y, 0.02f, "bottom corner");
                Assert.AreEqual(n * GridMath.CellWidth, bounds.size.x, 0.02f, "1280 px wide at 128 px/unit");
                Assert.AreEqual(n * GridMath.CellHeight, bounds.size.y, 0.02f, "640 px tall");
                foreach (var edge in new[] { "FloorEdgeLeft_PH", "FloorEdgeRight_PH" })
                    Assert.IsNotNull(RestaurantSceneTests.All<Transform>(scene).SingleOrDefault(t => t.name == edge), edge);
            });

        // CellOf của builder là internal: test cùng assembly Editor? Không, nên lặp công thức ở đây (đổi một nơi thì test này báo đỏ).
        private static Vector3Int RestaurantSceneBuilder_CellOf(int c, int r) => new(-r - 1, -c - 1, 0);

        [Test]
        public void RestaurantScene_HasTwoBackWalls_AndDoor() =>
            WithScene(scene =>
            {
                var names = RestaurantSceneTests.All<Transform>(scene).Select(t => t.name).ToArray();
                foreach (var name in new[] { "WallBackLeft", "WallBackRight", "Door" }) CollectionAssert.Contains(names, name);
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
                    // Mặt trên là hình thoi theo dấu chân: tâm AABB khớp tâm dấu chân nâng lên BlockHeight, rộng (w + h)/2 và cao (w + h)/4 (UISprite có góc bo nên dưới một chút).
                    var top = piece.Find("Top").GetComponentInChildren<SpriteRenderer>();
                    var size = placed.Size;
                    var center = GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f) + new Vector2(0f, placed.Def.BlockHeight);
                    Assert.AreEqual(center.x, top.bounds.center.x, 0.02f, name + " x");
                    Assert.AreEqual(center.y, top.bounds.center.y, 0.02f, name + " y");
                    Assert.AreEqual((size.x + size.y) / 2f, top.bounds.size.x, 0.1f, name + " width");
                    Assert.AreEqual((size.x + size.y) / 4f, top.bounds.size.y, 0.1f, name + " height");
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
            var points = new List<(string Name, Vector2 World)> { ("Door", RestaurantSpots.DoorSpot) };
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
                Assert.That(cell.x, Is.InRange(-0.001f, FurnitureLayout.Size + 0.001f), $"{name} c");
                Assert.That(cell.y, Is.InRange(-0.001f, FurnitureLayout.Size + 0.001f), $"{name} r");
            }

            // Số trong spec Nội thất 3: bếp neo (2,0) ô nấu đầu (0,5; 1,5) → ô (2,5; 1,5); thu ngân neo (0,2) xoay 90°.
            Assert.AreEqual(GridMath.CellToWorld(2.5f, 1.5f), spots.Cook(0));
            Assert.AreEqual(GridMath.CellToWorld(5.5f, 0.5f), spots.Server(0));
            Assert.AreEqual(GridMath.CellToWorld(1.5f, 3.5f), spots.Cashier(0));
            Assert.AreEqual(GridMath.CellToWorld(0.5f, 5.5f), RestaurantSpots.DoorSpot);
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
                view.FocusOn(new Vector2(0.5f, -1f));
                Assert.AreEqual(0.5f, view.Center.x, 0.001f);
                Assert.AreEqual(-1f, view.Center.y, 0.001f);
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
                Assert.IsFalse(path.Contains("/_Old/"), $"scene depends on {path}");
        }

        // Phần thế giới mới chỉ dùng hình có sẵn của Unity: sprite của SpriteRenderer và Tile không nằm trong Assets/ (các panel khác của Lobby có ảnh của user, không xét).
        [Test]
        public void Scene_HasNoSpriteOrImageFilesAdded() =>
            WithScene(scene =>
            {
                var sprites = RestaurantSceneTests.All<SpriteRenderer>(scene).Select(r => r.sprite).ToList();
                foreach (var tilemap in RestaurantSceneTests.All<Tilemap>(scene))
                    foreach (var position in tilemap.cellBounds.allPositionsWithin)
                        if (tilemap.GetSprite(position) != null) sprites.Add(tilemap.GetSprite(position));
                Assert.IsNotEmpty(sprites);
                foreach (var sprite in sprites)
                    Assert.IsFalse(AssetDatabase.GetAssetPath(sprite).StartsWith("Assets/"), $"{sprite.name} is an image file of the project");
                foreach (var guid in AssetDatabase.FindAssets("t:Tile", new[] { "Assets/_Project/Restaurant/Data/Tiles" }))
                    Assert.IsFalse(AssetDatabase.GetAssetPath(AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid)).sprite).StartsWith("Assets/"));
            });

        [Test]
        public void Scene_ActorsAndFurnitureSortByGroup_FloorUnderEverything() =>
            WithScene(scene =>
            {
                var floor = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == "FloorSurface_PH_1280x640").GetComponentInChildren<SpriteRenderer>();
                var gridLayer = RestaurantSceneTests.All<TilemapRenderer>(scene).Single(t => t.name == "BuildGrid_PH_10x10");
                Assert.Greater(gridLayer.sortingOrder, floor.sortingOrder, "the build grid draws over the floor");
                Assert.Less(gridLayer.sortingOrder, -500, "and still under every piece");
                Assert.Less(floor.sortingOrder, -500);
                foreach (var template in RestaurantSceneTests.All<SortingGroup>(scene)) Assert.IsNotNull(template);
                Assert.AreEqual(0, RestaurantSceneTests.All<RawImage>(scene).Length);
            });
    }
}
