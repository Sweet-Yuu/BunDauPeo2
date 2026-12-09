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
    // Quán dựng bằng sàn hình bình hành đáy ngang (spec Thiết kế lại quán 5.5): thế giới có camera orthographic riêng, HUD vẫn là Canvas.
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

        // Bụi hoa trang trí (Flower8..11_PH) nằm ngoài sàn, cách mép trước ≥ 1 hàng (hoặc cách mép trái/phải ≥ 1 ô): không trông như người đứng lệch trên sàn.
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
                    var beyond = Mathf.Max(cell.y - FurnitureLayout.Size, cell.x - FurnitureLayout.Size, -cell.x);
                    Assert.GreaterOrEqual(beyond, 1f, $"{name} at {flower.position} is only {beyond} cells past the floor");
                }
            });

        // Mọi điểm đứng của khách và nhân viên (bàn, bếp, thu ngân, cửa, đi dạo) nằm trong sàn, đo theo toạ độ thế giới.
        [Test]
        public void RestaurantSpots_AllWorldPoints_InsideFloor()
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

        // Lưới ô của chế độ Xây dựng: một ảnh phủ đúng hộp bao sàn (khung mảnh cho từng ô, vẽ sẵn trong ảnh), lưu sẵn trong scene và tắt lúc đầu; không còn Grid/Tilemap isometric.
        [Test]
        public void RestaurantScene_BuildGridLayer_CoversTheFloor_StartsOff() =>
            WithScene(scene =>
            {
                var layer = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == "BuildGrid_PH_10x10");
                Assert.IsFalse(layer.gameObject.activeSelf);
                var bounds = layer.GetComponent<SpriteRenderer>().bounds;
                var floor = GridMath.FloorBounds;
                Assert.AreEqual(floor.xMin, bounds.min.x, 0.02f);
                Assert.AreEqual(floor.xMax, bounds.max.x, 0.02f);
                Assert.AreEqual(floor.yMin, bounds.min.y, 0.02f);
                Assert.AreEqual(floor.yMax, bounds.max.y, 0.02f);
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
        public void RestaurantScene_NoIsometricGridOrTilemap_OneSolidParallelogramFloor() =>
            WithScene(scene =>
            {
                Assert.IsEmpty(RestaurantSceneTests.All<Grid>(scene), "the Isometric Grid is gone");
                var names = RestaurantSceneTests.All<Transform>(scene).Select(t => t.name).ToArray();
                CollectionAssert.DoesNotContain(names, "Floor");
                Assert.IsFalse(names.Any(n => n.StartsWith("Tile_")));
                var n = FurnitureLayout.Size;
                var surface = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("FloorSurface_PH_"));
                StringAssert.EndsWith($"_{Mathf.RoundToInt(n * (GridMath.CellWidth + GridMath.Shear) * RestaurantArtImporter.PixelsPerUnit)}x{Mathf.RoundToInt(n * GridMath.CellHeight * RestaurantArtImporter.PixelsPerUnit)}", surface.name);
                var renderer = surface.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(renderer, "an Inspector-swappable SpriteRenderer");
                Assert.AreEqual(-1000, renderer.sortingOrder);
                // Hộp bao của mặt sàn trùng FloorBounds; bốn góc của hình là bốn góc ô của GridMath (vẽ bình hành, không phải thoi).
                var bounds = renderer.bounds;
                var floor = GridMath.FloorBounds;
                Assert.AreEqual(floor.xMin, bounds.min.x, 0.02f, "left");
                Assert.AreEqual(floor.xMax, bounds.max.x, 0.02f, "right");
                Assert.AreEqual(floor.yMin, bounds.min.y, 0.02f, "bottom");
                Assert.AreEqual(floor.yMax, bounds.max.y, 0.02f, "top");
                // Ảnh vẽ đúng hình bình hành: bốn góc ô của GridMath (lùi vào 3 px) có màu, hai góc thừa của hộp bao (trái-trên, phải-dưới) trong suốt.
                var step = 3f / renderer.sprite.pixelsPerUnit;
                var centre = (Vector2)bounds.center;
                foreach (var (corner, inward) in new[]
                {
                    (GridMath.CellToWorld(0, 0), new Vector2(step, -step)), (GridMath.CellToWorld(n, 0), new Vector2(-step, -step)),
                    (GridMath.CellToWorld(0, n), new Vector2(step, step)), (GridMath.CellToWorld(n, n), new Vector2(-step, step)),
                })
                    Assert.Greater(AlphaAt(renderer.sprite, centre, corner + inward), 0.9f, $"corner {corner} is floor");
                Assert.Less(AlphaAt(renderer.sprite, centre, new Vector2(floor.xMin + step, floor.yMax - step)), 0.1f, "top-left of the box is outside the parallelogram");
                Assert.Less(AlphaAt(renderer.sprite, centre, new Vector2(floor.xMax - step, floor.yMin + step)), 0.1f, "bottom-right of the box is outside the parallelogram");
                foreach (var edge in new[] { "FloorEdgeLeft_PH", "FloorEdgeFront_PH" })
                    Assert.IsNotNull(RestaurantSceneTests.All<Transform>(scene).SingleOrDefault(t => t.name == edge), edge);
            });

        [Test]
        public void RestaurantScene_HasBackWall_LeftWallOfSameHeight_AndDoorOnLeftWall() =>
            WithScene(scene =>
            {
                var all = RestaurantSceneTests.All<Transform>(scene);
                var names = all.Select(t => t.name).ToArray();
                foreach (var name in new[] { "WallBack", "WallLeft", "Door" }) CollectionAssert.Contains(names, name);
                Assert.IsFalse(names.Any(n => n.StartsWith("WallGlass_PH_")), "plain planks like the reference, no window");
                CollectionAssert.DoesNotContain(names, "WallBackRight");
                var back = all.Single(t => t.name == "WallBack").GetComponentInChildren<SpriteRenderer>().bounds;
                var left = all.Single(t => t.name == "WallLeft").GetComponentInChildren<SpriteRenderer>().bounds;
                var door = all.Single(t => t.name == "Door").GetComponentInChildren<SpriteRenderer>().bounds;
                Assert.AreEqual(0f, back.min.x, 0.02f, "back wall starts at the top-left corner");
                Assert.GreaterOrEqual(back.max.x, GridMath.CellToWorld(FurnitureLayout.Size, 0).x, "and runs along the whole top edge (plus the end face)");
                Assert.AreEqual(0f, back.min.y, 0.02f, "standing on the top edge");
                Assert.AreEqual(back.max.y, left.max.y, 0.02f, "both walls are the same height");
                Assert.LessOrEqual(left.min.x, GridMath.CellToWorld(0, FurnitureLayout.Size).x, "left wall runs along the whole left edge (plus the cap)");
                var doorCell = GridMath.WorldToCell(new Vector2(door.min.x, door.min.y));
                Assert.AreEqual(0f, doorCell.x, 0.05f, "door foot is on the left edge (c = 0)");
                Assert.That(doorCell.y, Is.InRange(RestaurantSpots.DoorCell.y - 1.5f, RestaurantSpots.DoorCell.y + 1.5f), "near the door spot");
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
                    // Mặt trên là hình bình hành theo dấu chân: tâm AABB khớp tâm dấu chân nâng lên BlockHeight, rộng w·W + h·Shear, cao h·H (UISprite có góc bo nên dưới một chút).
                    var top = piece.Find("Top").GetComponentInChildren<SpriteRenderer>();
                    var size = placed.Size;
                    var center = GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f) + new Vector2(0f, placed.Def.BlockHeight);
                    Assert.AreEqual(center.x, top.bounds.center.x, 0.02f, name + " x");
                    Assert.AreEqual(center.y, top.bounds.center.y, 0.02f, name + " y");
                    Assert.AreEqual(size.x * GridMath.CellWidth + size.y * GridMath.Shear, top.bounds.size.x, 0.1f, name + " width");
                    Assert.AreEqual(size.y * GridMath.CellHeight, top.bounds.size.y, 0.1f, name + " height");
                    if (placed.Def.BlockHeight > 0f)
                    {
                        Assert.IsNotNull(piece.Find("Front"), name + " front face");
                        Assert.IsNotNull(piece.Find("SideLeft"), name + " left face");
                        Assert.IsNull(piece.Find("SideRight"), name + " no right face");
                        var front = piece.Find("Front").GetComponentInChildren<SpriteRenderer>().bounds;
                        Assert.AreEqual(size.x * GridMath.CellWidth, front.size.x, 0.1f, name + " front is an upright rectangle");
                        Assert.AreEqual(placed.Def.BlockHeight, front.size.y, 0.1f, name + " front height");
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
                Assert.IsFalse(path.Contains("/_Old/"), $"scene depends on {path}");
        }

        // Hình thế giới là ảnh tạm nét trong Art/Restaurant (192 px/đơn vị), không còn UISprite 32 px phóng to (mép mềm, góc bo).
        [Test]
        public void Scene_WorldSpritesAreTheCrispRestaurantArt() =>
            WithScene(scene =>
            {
                var sprites = RestaurantSceneTests.All<SpriteRenderer>(scene).Select(r => r.sprite).ToList();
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
                            var bottomLeft = GridMath.CellToWorld(placed.Col, placed.Row + size.y);
                            Assert.AreEqual(size.x * GridMath.CellWidth + size.y * GridMath.Shear, art.bounds.size.x, 0.02f, $"{name} r{rotation} width");
                            Assert.AreEqual(bottomLeft.x, art.bounds.min.x, 0.02f, $"{name} r{rotation} left");
                            Assert.AreEqual(bottomLeft.y, art.bounds.min.y, 0.02f, $"{name} r{rotation} bottom");
                            Assert.GreaterOrEqual(art.bounds.size.y, size.y * GridMath.CellHeight, $"{name} r{rotation} at least the footprint tall");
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
                var floor = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name.StartsWith("FloorSurface_PH_")).GetComponentInChildren<SpriteRenderer>();
                var gridLayer = RestaurantSceneTests.All<Transform>(scene).Single(t => t.name == "BuildGrid_PH_10x10").GetComponentInChildren<SpriteRenderer>(true);
                Assert.Greater(gridLayer.sortingOrder, floor.sortingOrder, "the build grid draws over the floor");
                Assert.Less(gridLayer.sortingOrder, -500, "and still under every piece");
                Assert.Less(floor.sortingOrder, -500);
                foreach (var template in RestaurantSceneTests.All<SortingGroup>(scene)) Assert.IsNotNull(template);
                Assert.AreEqual(0, RestaurantSceneTests.All<RawImage>(scene).Length);
            });
    }
}
