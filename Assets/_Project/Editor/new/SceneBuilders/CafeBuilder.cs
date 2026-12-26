using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Dựng màn quán mới vào Restaurant.unity, cạnh màn cũ (kế hoạch Quán Task 7): CafeWorld (sàn, tường, đồ cố định, công trình, mèo), lớp kéo CafeDrag,
    // CafeHud trong LobbyHud, CafeBuildLayer (chế độ Xây, nút tầng), CafeView và 6 popup ở Panels. Mọi thứ của quán mới tắt sẵn; bật bằng công tắc DEV.
    // Chạy lại được: dựng lại các object đó, ghi đè chỉnh tay trong chúng, không đụng phần khác. Chạy CafeDataSetup.Run trước.
    // Gọi: unity run . -- -executeMethod BunDauPeo.EditorTools.CafeBuilder.Build
    public static partial class CafeBuilder
    {
        private const string WorldName = "CafeWorld", DragName = "CafeDrag", HudName = "CafeHud", ViewName = "CafeView";
        // Sân 1024 px phủ cả 48 ô.
        private const float YardScale = 4.5f;
        private const float ActorSize = 0.5f;
        private const int GainTexts = 8;
        private const float ColumnStep = 130f;

        private static readonly Color Dim = new(0f, 0f, 0f, 0.6f);
        private static readonly Color Cream = new(0.996f, 0.969f, 0.914f, 1f);
        private static readonly Color Card = new(1f, 1f, 1f, 1f);
        private static readonly Color Ink = new(0.24f, 0.17f, 0.12f, 1f);
        private static readonly Color Soft = new(0.45f, 0.36f, 0.28f, 1f);
        private static readonly Color Orange = new(0.85f, 0.45f, 0.1f, 1f);
        private static readonly Color Green = new(0.3f, 0.62f, 0.28f, 1f);
        private static readonly Color Grey = new(0.55f, 0.52f, 0.5f, 1f);
        private static readonly Color BarBack = new(0.87f, 0.82f, 0.74f, 1f);
        private static readonly Color Red = new(0.79f, 0.16f, 0.16f, 1f);
        private static readonly Color Clear = new(1f, 1f, 1f, 0f);

        private static readonly Vector2 TopLeft = new(0f, 1f), Center = new(0.5f, 0.5f), BottomCenter = new(0.5f, 0f);

        // Màn cũ ẩn khi quán mới bật. PlaceController đứng đầu: lúc tắt nó bật lại InfoBar.
        private static readonly string[] OldScreen =
        {
            "PlaceController", "WorldDrag", "FloatLayer", "RestaurantView", "WeatherTint_PH", "WeatherView", "RestaurantHud", "WeatherBadge_PH_380x68", "InfoBar",
            "BannerGacha_PH_360x200", "RestaurantMenu", "MiniGameLauncher", "IconicWorldView", "HudEyeToggleBtn_PH_90x90",
        };

        private static Font _font;
        private static Sprite _sprite, _knob;

        public static void Build()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException($"Scene '{SceneManager.GetSceneAt(i).path}' has unsaved changes; save or discard them first.");
            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            // Nạp sau khi mở scene: mở scene bỏ asset chưa ai giữ khỏi bộ nhớ.
            var config = AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath) ??
                         throw new InvalidOperationException($"{CafeDataSetup.ConfigPath} is missing: run CafeDataSetup.Run first.");
            _font = UiFont.Load();
            _sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            EditStoryPlayer();
            GateBuilder.EditPrefab(InventoryPrefabBuilder.CardPath, AddRarityBorder);
            var canvas = RestaurantHierarchy.CanvasOf(scene);
            var hud = (RectTransform)canvas.Find("Hud");
            var lobby = (RectTransform)hud.Find("LobbyHud");
            var panels = (RectTransform)canvas.Find("Panels");
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == WorldName);
            if (old != null) Remove(old);
            foreach (var part in new[] { hud.Find(DragName), hud.Find(ViewName), hud.Find(BuildLayerName), lobby.Find(HudName) })
                if (part != null) Remove(part.gameObject);

            var parts = new Parts
            {
                Fishing = PlacePopup<FishingScreen>(panels, BuildFishingScreen()), FishSell = PlacePopup<FishSellPopup>(panels, BuildFishSellPopup()),
                Guest = PlacePopup<GuestQuestPopup>(panels, BuildGuestPopup()),
            };
            var building = PlacePopup<BuildingPopup>(panels, BuildBuildingPopup());
            var kitchen = PlacePopup<KitchenPopup>(panels, BuildKitchenPopup());
            var trend = PlacePopup<TrendPopup>(panels, BuildTrendPopup());

            // Chạm Ao cá mở popup công trình, Câu và Bán mở đè lên nó.
            parts.Guest.transform.SetAsLastSibling();
            parts.FishSell.transform.SetAsLastSibling();
            parts.Fishing.transform.SetAsLastSibling();
            var hub = canvas.GetComponentInChildren<HubNav>(true);
            Set(building, ("_fishing", parts.Fishing), ("_fishSell", parts.FishSell));
            Set(parts.Guest, ("_story", canvas.GetComponentInChildren<StoryPlayerPopup>(true)), ("_stageMap", canvas.GetComponentInChildren<StageMapView>(true)), ("_hub", hub));

            var world = BuildWorld(config, out var bodies, parts);
            var camera = BuildDrag(hud, scene);
            var cafeHud = BuildHud(lobby, config, bodies, out var board, out var hot, out var gains, parts);
            parts.BuildLayer = BuildBuildLayer(hud, canvas, camera, out parts.Floors, out parts.BuildBar);
            var view = BuildView(hud, scene, world, cafeHud, camera, bodies, board, hot, gains, building, kitchen, trend, parts);
            Set(canvas.GetComponentInChildren<NotifyView>(true), ("_cafe", view));
            WireHub(hub, building, kitchen, trend, parts.Fishing, parts.FishSell, parts.Guest);
            GateBuilder.Attach(canvas);
            UiArt.Apply(cafeHud.GetComponentsInChildren<Image>(true));
            UiArt.Apply(parts.BuildLayer.GetComponentsInChildren<Image>(true));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        // Các phần Task 8-11 mà CafeView nối vào.
        private sealed class Parts
        {
            public FishingScreen Fishing;
            public FishSellPopup FishSell;
            public GuestQuestPopup Guest;
            public CafeCrowd Crowd;
            public DecorLayer Decor;
            public BuildOverlay Overlay;
            public GameObject SecondFloor, Lane, Mat, YardArea, Fixtures, Buildings, Bubbles;
            public RectTransform BuildLayer;
            public FloorSwitch Floors;
            public BuildBar BuildBar;
            public Button BuildButton, SoldOut;
            public CafeDots Dots;
        }

        private static void Remove(GameObject go) => UnityEngine.Object.DestroyImmediate(go);

        // ---------- thế giới ----------

        private static Sprite Art(string prefix) => ArtLookup.Load(RestaurantArtImporter.CafeFolder, prefix) ??
            throw new InvalidOperationException($"Missing {prefix} in {RestaurantArtImporter.CafeFolder}: run python tools/gen_cafe_art.py.");

        private static GameObject BuildWorld(CafeConfig config, out BuildingView[] buildings, Parts parts)
        {
            var world = new GameObject(WorldName);
            var ground = Group(world.transform, "Ground");
            var fixtures = Group(world.transform, "Fixtures");
            BuildGround(ground, config.Skin, parts);
            BuildFixtures(fixtures);
            parts.Fixtures = fixtures.gameObject;

            var yard = Group(world.transform, "Buildings");
            buildings = config.Buildings.Select(b => BuildBuilding(yard, b)).ToArray();
            parts.Buildings = yard.gameObject;
            parts.SecondFloor = BuildSecondFloor(world.transform);
            parts.Decor = BuildDecor(world.transform);
            parts.Overlay = BuildGrid(world.transform, config.Skin);
            parts.Crowd = BuildCrowd(world.transform, config, fixtures);
            world.SetActive(false);
            return world;
        }

        private static Transform Group(Transform parent, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static SpriteRenderer Put(Transform parent, string name, Sprite sprite, Vector2 center, int order, float scale = 1f) =>
            RestaurantSceneBuilder.PlaceArt(parent, name, sprite, center, order, scale);

        private static void BuildGround(Transform parent, CafeSkin skin, Parts parts)
        {
            const int size = CafeLayout.YardSize;
            var order = CafeSorting.Ground;
            var yardCenter = CafeLayout.ToWorld(size * 0.5f, size * 0.5f);
            // 49 ô ngang (lẻ) để vạch thoi của gạch cỏ khớp ô lưới.
            var grass = Put(parent, "GrassGround", Art("GrassGround"), yardCenter, order);
            grass.drawMode = SpriteDrawMode.Tiled;
            grass.size = new Vector2(size + 1, size * 0.5f);
            parts.YardArea = Put(parent, "YardArea", Art("YardArea"), yardCenter, order + 1, YardScale).gameObject;
            var lane = CafeLayout.GuestLane;
            parts.Lane = Put(parent, "GuestLane", Art("GuestLane"), CenterOf(lane), order + 2).gameObject;

            var o = CafeLayout.FloorOrigin;
            const int floor = CafeLayout.FloorSize;
            var top = CafeLayout.ToWorld(o.x, o.y);
            Put(parent, "FloorSkin", skin.Floor, CenterOf(new RectInt(o.x, o.y, floor, floor)), order + 3);
            // Ảnh tường 768×576: chân tường bắt đầu cách mép trên ảnh 192 px, ngay góc trên của sàn.
            Put(parent, "WallLeftSkin", skin.WallLeft, top + new Vector2(-4f, -1f), order + 4);
            Put(parent, "WallRightSkin", skin.WallRight, top + new Vector2(4f, -1f), order + 4);
            foreach (var x in new[] { 7, 11 })
                Put(parent, "Window" + x, skin.Window, top + new Vector2(x * 0.5f + 0.5f, 55f / RestaurantArtImporter.CafePixelsPerUnit - x * 0.25f), order + 5);
            var door = CafeLayout.Door;
            var mat = Art("DoorMat");
            parts.Mat = Put(parent, "DoorMat", mat, CafeSorting.SpriteCenter(new RectInt(o.x + door.x, o.y + door.y, door.width, door.height), mat), order + 5).gameObject;
        }

        private static Vector2 CenterOf(RectInt cells) => CafeSorting.CenterOf(cells);

        private static void Piece(Transform parent, string name, string art, RectInt cells, Vector2 foot)
        {
            var sprite = Art(art);
            Put(parent, name, sprite, CafeSorting.SpriteCenter(cells, sprite), CafeSorting.OrderOf(CafeLayout.ToWorld(foot.x, foot.y)));
        }

        private static void BuildFixtures(Transform parent)
        {
            var o = CafeLayout.FloorOrigin;
            BuildStairs(parent, "Stairs");
            var counter = CafeLayout.Counter;
            for (var i = 0; i < counter.height; i++)
                Piece(parent, $"Counter{i}", "Counter", new RectInt(o.x + counter.x, o.y + counter.y + i, 1, 1), new Vector2(o.x + counter.x + 0.5f, o.y + counter.y + i + 0.5f));

            for (var i = 0; i < CafeLayout.Tables.Count; i++)
            {
                var cell = o + CafeLayout.Tables[i];
                var cells = new RectInt(cell.x, cell.y, CafeLayout.SeatsPerTable, 1);
                // Khách ngồi ở cột +0,5 và +1,5: ghế sau < khách sau < bàn < ghế trước < khách trước.
                Piece(parent, $"Table{i}Back", "ChairBack", cells, new Vector2(cell.x + 0.45f, cell.y + 0.5f));
                Piece(parent, $"Table{i}", "Table", cells, new Vector2(cell.x + 1f, cell.y + 0.5f));
                Piece(parent, $"Table{i}Front", "ChairFront", cells, new Vector2(cell.x + 1.4f, cell.y + 0.5f));
            }
        }

        private static BuildingView BuildBuilding(Transform parent, BuildingDefinition definition)
        {
            var root = new GameObject(definition.name);
            root.transform.SetParent(parent, false);
            var image = definition.ImageOf(1);
            var body = Put(root.transform, "Body", image, Raised(image), 0);
            var scaffold = Put(root.transform, "Scaffold", definition.Scaffold, Raised(definition.Scaffold), 0);
            var view = root.AddComponent<BuildingView>();
            Set(view, ("_definition", definition), ("_body", body), ("_scaffold", scaffold));
            view.PlaceAt(definition.DefaultCell);
            root.SetActive(false);
            return view;
        }

        // Gốc của công trình là góc trước của dấu chân.
        private static Vector2 Raised(Sprite sprite) => new(0f, sprite.bounds.extents.y - CafeSorting.FootMargin);

        // ---------- HUD ----------

        private static CafeCamera BuildDrag(RectTransform hud, Scene scene)
        {
            var rect = NewRect(DragName, hud);
            Stretch(rect);
            AddImage(rect, null, Clear, raycast: true);
            rect.SetSiblingIndex(hud.Find("WorldDrag").GetSiblingIndex() + 1);
            var camera = rect.gameObject.AddComponent<CafeCamera>();
            Set(camera, ("_camera", scene.GetRootGameObjects().Select(g => g.GetComponent<Camera>()).First(c => c != null)));
            rect.gameObject.SetActive(false);
            return camera;
        }

        private static RectTransform BuildHud(RectTransform lobby, CafeConfig config, BuildingView[] buildings, out TrendBoard board, out Button hot, out Text[] gains, Parts parts)
        {
            var root = NewRect(HudName, lobby);
            Stretch(root);
            // Dưới mọi nút của HUD: bong bóng trôi theo sân không che nút.
            root.SetAsFirstSibling();

            var bubbles = NewRect("CafeBubbles", root);
            Stretch(bubbles);
            parts.Bubbles = bubbles.gameObject;
            for (var i = 0; i < buildings.Length; i++)
            {
                var holder = NewRect("Bubble_" + config.Buildings[i].Id, bubbles);
                Stretch(holder);
                BuildBubble(holder, buildings[i]);
            }

            // Biển đỏ trên quầy khi hết món; vùng bấm cao hơn hình như bong bóng.
            var (soldOut, soldOutLabel) = Action(bubbles, "SoldOutSign_PH_160x48", Red, 0, 0, 160, 48);
            Localized(soldOut, "cafe.sold_out");
            Fit(soldOutLabel, 12);
            Place((RectTransform)soldOut.transform, Center, BottomCenter, Vector2.zero, new Vector2(160, 48));
            soldOut.GetComponent<Image>().raycastPadding = new Vector4(-10f, -22f, -10f, -22f);
            soldOut.gameObject.SetActive(false);
            parts.SoldOut = soldOut;

            gains = new Text[GainTexts];
            for (var i = 0; i < gains.Length; i++)
            {
                var text = NewText($"GainText{i}", root, _font, "", 34, TextAnchor.MiddleCenter, Color.white);
                Place(text.rectTransform, Center, Center, Vector2.zero, new Vector2(260, 48));
                text.gameObject.AddComponent<Outline>().effectColor = Ink;
                text.gameObject.SetActive(false);
                gains[i] = text;
            }

            board = BuildBoard(root);
            hot = RestaurantSceneBuilder.BuildColumnButton(root, "HotButton_PH_110x110", "HotIcon_PH_44x44", "cafe.hot_button", 0, _font, _sprite, _knob);
            var formation = (RectTransform)lobby.Find("FormationButton_PH_110x110");
            ((RectTransform)hot.transform).anchoredPosition = formation.anchoredPosition - new Vector2(0f, ColumnStep);
            parts.BuildButton = RestaurantSceneBuilder.BuildColumnButton(root, "BuildButton_PH_110x110", "BuildIcon_PH_44x44", "cafe.build_button", 0, _font, _sprite, _knob);
            ((RectTransform)parts.BuildButton.transform).anchoredPosition = formation.anchoredPosition - new Vector2(0f, ColumnStep * 2f);
            parts.Dots = root.gameObject.AddComponent<CafeDots>();
            Set(parts.Dots, ("_build", Dot(parts.BuildButton, "BuildReadyDot")), ("_hot", Dot(hot, "HotNewDot")));
            root.gameObject.SetActive(false);
            return root;
        }

        private static void BuildBubble(RectTransform parent, BuildingView view)
        {
            var rect = NewRect("BuildingBubble_PH_120x44", parent);
            Place(rect, Center, BottomCenter, Vector2.zero, new Vector2(120, 44));
            var back = AddImage(rect, _sprite, Card, raycast: true);
            rect.gameObject.AddComponent<UiArtKeepTint>();
            // Hình cao 44 px, vùng bấm cao 92 px cho ngón tay.
            back.raycastPadding = new Vector4(-20f, -24f, -20f, -24f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            var iconRect = NewRect("Icon", rect);
            Place(iconRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6, 0), new Vector2(38, 38));
            var icon = AddImage(iconRect, null, Color.white, raycast: false);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            var text = NewText("Text", rect, _font, "", 26, TextAnchor.MiddleCenter, Ink);
            Stretch(text.rectTransform);
            Fit(text, 12);
            rect.gameObject.SetActive(false);
            Set(view, ("_bubble", button), ("_bubbleBack", back), ("_bubbleIcon", icon), ("_bubbleText", text));
        }

        private static TrendBoard BuildBoard(RectTransform root)
        {
            var back = Box(root, "TrendBoard_PH_300x240", Cream, 16, 284, 300, 240, true);
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back.GetComponent<Image>();
            Label(back, "BoardTitle", "cafe.hot_title", 28, TextAnchor.MiddleLeft, Orange, 14, 6, 272, 42);
            var board = back.gameObject.AddComponent<TrendBoard>();
            ProjectSetup.Apply(board, so =>
            {
                so.FindProperty("_button").objectReferenceValue = button;
                var rows = so.FindProperty("_rows");
                rows.arraySize = 3;
                for (var i = 0; i < 3; i++)
                {
                    var row = Box(back, "TrendRow_PH_276x56", Card, 12, 52 + i * 60, 276, 56, false);
                    var name = Line(row, "DishName", 20, TextAnchor.MiddleLeft, Ink, 10, 0, 170, 56);
                    var trend = Label(row, "TrendShort", "cafe.trend_short", 24, TextAnchor.MiddleCenter, Orange, 178, 0, 44, 56);
                    var count = Line(row, "Count", 26, TextAnchor.MiddleRight, Ink, 222, 0, 46, 56);
                    var data = rows.GetArrayElementAtIndex(i);
                    data.FindPropertyRelative("Name").objectReferenceValue = name;
                    data.FindPropertyRelative("Trend").objectReferenceValue = trend.gameObject;
                    data.FindPropertyRelative("Count").objectReferenceValue = count;
                }
            });
            return board;
        }

        private static CafeView BuildView(RectTransform hud, Scene scene, GameObject world, RectTransform cafeHud, CafeCamera camera, BuildingView[] buildings,
            TrendBoard board, Button hot, Text[] gains, BuildingPopup building, KitchenPopup kitchen, TrendPopup trend, Parts parts)
        {
            var rect = NewRect(ViewName, hud);
            rect.SetSiblingIndex(hud.Find(DragName).GetSiblingIndex() + 1);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var oldParts = new List<UnityEngine.Object> { scene.GetRootGameObjects().Single(g => g.name == "World") };
            oldParts.AddRange(OldScreen.Select(name => all.Single(t => t.name == name).gameObject));
            var view = rect.gameObject.AddComponent<CafeView>();
            Set(view, ("_world", world), ("_hud", cafeHud.gameObject), ("_camera", camera), ("_hotButton", hot), ("_board", board),
                ("_buildingPopup", building), ("_kitchenPopup", kitchen), ("_trendPopup", trend), ("_buildLayer", parts.BuildLayer.gameObject), ("_crowd", parts.Crowd),
                ("_decor", parts.Decor), ("_overlay", parts.Overlay), ("_soldOut", parts.SoldOut), ("_buildButton", parts.BuildButton), ("_dots", parts.Dots), ("_floors", parts.Floors),
                ("_build", parts.BuildBar), ("_fishing", parts.Fishing), ("_fishSell", parts.FishSell), ("_guestPopup", parts.Guest));
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_oldScreen"), oldParts.ToArray());
                ProjectSetup.SetObjects(so.FindProperty("_buildings"), buildings);
                ProjectSetup.SetObjects(so.FindProperty("_gainTexts"), gains);
                ProjectSetup.SetObjects(so.FindProperty("_firstFloorOnly"),
                    new[] { parts.Lane, parts.Mat, parts.YardArea, parts.Fixtures, parts.Buildings, parts.Crowd.gameObject, parts.Bubbles });
                ProjectSetup.SetObjects(so.FindProperty("_secondFloorOnly"), new[] { parts.SecondFloor });
            });
            return view;
        }

        private static void WireHub(HubNav hub, params MonoBehaviour[] popups) =>
            ProjectSetup.Apply(hub, so =>
            {
                var pages = so.FindProperty("_pages");
                var kept = new List<UnityEngine.Object>();
                for (var i = 0; i < pages.arraySize; i++)
                {
                    // Bản popup của lần dựng trước đã bị xoá thì ô thành null.
                    var page = pages.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (page != null) kept.Add(page);
                }

                kept.AddRange(popups);
                ProjectSetup.SetObjects(pages, kept.ToArray());
            });

        // ---------- popup ----------

        private static T PlacePopup<T>(RectTransform panels, GameObject built) where T : MonoBehaviour
        {
            var name = built.name;
            var path = RestaurantHierarchy.PrefabPath("Panels", name);
            UiArt.Apply(built.GetComponentsInChildren<Image>(true));
            PrefabUtility.SaveAsPrefabAsset(built, path);
            Remove(built);
            var old = panels.Find(name);
            if (old != null) Remove(old.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), panels);
            instance.transform.SetAsLastSibling();
            return instance.GetComponent<T>();
        }

        // Script nằm ở object luôn bật, hình ở gốc con tắt được. Bấm nền tối cũng đóng.
        private static (T View, RectTransform Root, RectTransform Box, Button Dim) Popup<T>(string boxName, float width, float height, bool visibleBox = true) where T : MonoBehaviour
        {
            var holder = (RectTransform)new GameObject(typeof(T).Name, typeof(RectTransform)).transform;
            Stretch(holder);
            var root = NewRect(typeof(T).Name + "Root", holder);
            Stretch(root);
            AddImage(root, null, Dim, raycast: true);
            // Vùng bấm để đóng dừng trên thanh dưới (0–120 là chỗ của HubNav).
            var tap = NewRect("DimTap", root);
            Stretch(tap);
            tap.offsetMin = new Vector2(0f, HubNav.BarHeight);
            var tapImage = AddImage(tap, null, Color.clear, raycast: true);
            var dim = tap.gameObject.AddComponent<Button>();
            dim.targetGraphic = tapImage;
            dim.transition = Selectable.Transition.None;
            var box = NewRect(boxName, root);
            // Tâm hộp theo ảnh mô phỏng: cao hơn giữa màn 10 px để không chạm thanh dưới.
            Place(box, Center, Center, new Vector2(0f, 10f), new Vector2(width, height));
            if (visibleBox) AddImage(box, _sprite, Cream, raycast: true);
            root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.AddComponent<PopupSound>();
            var motion = root.gameObject.AddComponent<PopupMotion>();
            Set(motion, ("_box", box));
            root.gameObject.SetActive(false);
            return (holder.gameObject.AddComponent<T>(), root, box, dim);
        }

        private static GameObject BuildBuildingPopup()
        {
            var (view, root, box, dim) = Popup<BuildingPopup>("BuildingPopupBox", 1520, 780, visibleBox: false);

            // Khung D.
            var idle = Box(box, "BuildingPopup_PH_1520x780", Cream, 0, 0, 1520, 780, true);
            var title = Line(idle, "TitleText", 48, TextAnchor.MiddleLeft, Ink, 44, 24, 1200, 72);
            var closeIdle = Close(idle, 1520);
            var picture = Box(idle, "BuildingImage_PH_660x300", Color.white, 44, 116, 660, 300, false).GetComponent<Image>();
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            var stock = Line(idle, "StockLine", 30, TextAnchor.MiddleCenter, Ink, 44, 428, 660, 70);
            var stockBar = Bar(idle, "StockBar", Green, 44, 502, 660, 30);
            var row = ButtonRow(idle, 44, 545, 660, 100);
            var (collect, collectLabel) = Action(row, "CollectButton_PH_460x100", Orange, 0, 0, 460, 100);
            Width(collect, 212, 460);
            var (fish, fishLabel, sell) = BuildPondButtons(row);
            var newDot = Dot(fish, "FishNewDot");
            var pondNote = Label(idle, "PondNote", "cafe.pond_note", 22, TextAnchor.MiddleCenter, Soft, 44, 652, 660, 56);

            var upgradeTitle = Line(idle, "UpgradeTitle", 40, TextAnchor.MiddleLeft, Orange, 780, 112, 660, 56);
            var group = NewRect("UpgradeGroup", idle);
            Stretch(group);
            var firstGain = Line(group, "FirstGain", 28, TextAnchor.MiddleLeft, Ink, 780, 170, 660, 38);
            var secondGain = Line(group, "SecondGain", 28, TextAnchor.MiddleLeft, Ink, 780, 208, 660, 38);
            var needs = new (GameObject Root, Image Mark, Text Label, Text Value)[4];
            for (var i = 0; i < needs.Length; i++)
            {
                var need = Box(group, "RequirementRow_PH_660x52", Card, 780, 252 + i * 54, 660, 52, false);
                var mark = Box(need, "Mark", Green, 14, 14, 24, 24, false).GetComponent<Image>();
                mark.sprite = _knob;
                mark.type = Image.Type.Simple;
                needs[i] = (need.gameObject, mark, Line(need, "Label", 26, TextAnchor.MiddleLeft, Ink, 52, 0, 370, 52),
                    Line(need, "Value", 26, TextAnchor.MiddleRight, Ink, 424, 0, 220, 52));
            }

            var note = Line(group, "UpgradeNote", 22, TextAnchor.MiddleLeft, Soft, 780, 472, 660, 66);
            var (upgrade, upgradeLabel) = Action(group, "UpgradeButton_PH_460x100", Orange, 880, 545, 460, 100);

            // Khung D2.
            var busy = Box(box, "BusyPanel_PH_920x600", Cream, 300, 100, 920, 600, true);
            var busyTitle = Line(busy, "BusyTitle", 42, TextAnchor.MiddleLeft, Ink, 44, 24, 740, 72);
            var closeBusy = Close(busy, 920);
            var busyBar = Bar(busy, "BusyBar", Green, 60, 190, 800, 40);
            var busyLeft = Line(busy, "BusyLeft", 36, TextAnchor.MiddleCenter, Ink, 60, 250, 800, 60);
            var (speedUp, speedUpLabel) = Action(busy, "SpeedUpButton_PH_360x112", Orange, 280, 370, 360, 112);
            speedUpLabel.fontSize = speedUpLabel.resizeTextMaxSize = 28;
            var (busyFish, busyFishLabel, busySell) = BuildPondButtons(ButtonRow(busy, 160, 490, 600, 90));
            var confirm = Box(busy, "ConfirmPanel_PH_800x360", Card, 60, 150, 800, 360, true);
            var confirmText = Line(confirm, "ConfirmText", 36, TextAnchor.MiddleCenter, Ink, 40, 40, 720, 120);
            var yes = Localized(Action(confirm, "ConfirmYes_PH_300x100", Orange, 80, 210, 300, 100).Button, "cafe.yes");
            var no = Localized(Action(confirm, "ConfirmNo_PH_300x100", Grey, 420, 210, 300, 100).Button, "cafe.no");
            confirm.gameObject.SetActive(false);

            var message = Line(box, "MessageText", 28, TextAnchor.MiddleCenter, Red, 340, 648, 840, 48);

            Set(view, ("_root", root.gameObject), ("_message", message), ("_idlePanel", idle.gameObject), ("_title", title), ("_picture", picture), ("_stockLine", stock),
                ("_stockBar", stockBar), ("_collectButton", collect), ("_collectLabel", collectLabel), ("_upgradeTitle", upgradeTitle), ("_upgradeGroup", group.gameObject),
                ("_firstGain", firstGain), ("_secondGain", secondGain), ("_upgradeNote", note), ("_upgradeButton", upgrade), ("_upgradeLabel", upgradeLabel),
                ("_busyPanel", busy.gameObject), ("_busyTitle", busyTitle), ("_busyBar", busyBar), ("_busyLeft", busyLeft), ("_speedUpButton", speedUp),
                ("_speedUpLabel", speedUpLabel), ("_confirmPanel", confirm.gameObject), ("_confirmText", confirmText), ("_confirmYes", yes), ("_confirmNo", no),
                ("_pondNote", pondNote.gameObject), ("_fishNewDot", newDot));
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, closeIdle, closeBusy });
                ProjectSetup.SetObjects(so.FindProperty("_fishButtons"), new[] { fish, busyFish });
                ProjectSetup.SetObjects(so.FindProperty("_fishLabels"), new[] { fishLabel, busyFishLabel });
                ProjectSetup.SetObjects(so.FindProperty("_sellButtons"), new[] { sell, busySell });
                var rows = so.FindProperty("_needs");
                rows.arraySize = needs.Length;
                for (var i = 0; i < needs.Length; i++)
                {
                    Fill(rows.GetArrayElementAtIndex(i), ("Root", needs[i].Root), ("Mark", needs[i].Mark), ("Label", needs[i].Label), ("Value", needs[i].Value));
                }
            });
            return view.gameObject;
        }

        private static GameObject BuildKitchenPopup()
        {
            var (view, root, box, dim) = Popup<KitchenPopup>("KitchenPopup_PH_1640x860", 1640, 860);
            var title = Line(box, "TitleText", 48, TextAnchor.MiddleLeft, Ink, 50, 20, 900, 72);
            var close = Close(box, 1640);
            var upgrade = Localized(Action(box, "KitchenUpgradeButton_PH_280x72", Orange, 1230, 24, 280, 72).Button, "cafe.upgrade_go");
            var counterLine = Line(box, "CounterLine", 28, TextAnchor.MiddleLeft, Ink, 50, 640, 500, 110);
            var pickTitle = Line(box, "PickTitle", 34, TextAnchor.MiddleLeft, Orange, 600, 106, 1000, 48);
            var needLine = Line(box, "NeedLine", 28, TextAnchor.MiddleLeft, Ink, 600, 396, 1000, 56);
            var (minus, minusLabel) = Action(box, "CountMinus_PH_96x96", Grey, 600, 470, 96, 96);
            minusLabel.text = "-";
            var (plus, plusLabel) = Action(box, "CountPlus_PH_96x96", Grey, 1396, 470, 96, 96);
            plusLabel.text = "+";
            var slider = Count(box, 716, 502, 660, 32);
            var countText = Line(box, "CountText", 36, TextAnchor.MiddleCenter, Ink, 1500, 470, 110, 96);
            var sum = Line(box, "SumLine", 30, TextAnchor.MiddleCenter, Ink, 600, 584, 1000, 56);
            var (cook, cookLabel) = Action(box, "CookButton_PH_480x112", Orange, 860, 656, 480, 112);
            var message = Line(box, "MessageText", 28, TextAnchor.MiddleCenter, Red, 600, 782, 1000, 50);
            Set(view, ("_root", root.gameObject), ("_title", title), ("_upgradeButton", upgrade), ("_counterLine", counterLine), ("_pickTitle", pickTitle),
                ("_needLine", needLine), ("_minus", minus), ("_plus", plus), ("_slider", slider), ("_countText", countText), ("_sumLine", sum),
                ("_cookButton", cook), ("_cookLabel", cookLabel), ("_message", message));
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, close });
                var slots = so.FindProperty("_slots");
                slots.arraySize = 3;
                for (var i = 0; i < 3; i++)
                {
                    var (button, frame, card) = Tile(box, "CookSlot_PH_500x160", 50, 104 + i * 176, 500, 160);
                    var picture = Picture(card, 12, 32, 146, 96);
                    var name = Line(card, "DishName", 28, TextAnchor.MiddleLeft, Ink, 174, 14, 306, 54);
                    var status = Line(card, "Status", 26, TextAnchor.MiddleLeft, Soft, 174, 66, 306, 42);
                    var bar = Bar(card, "Bar", Green, 174, 114, 306, 22);
                    Fill(slots.GetArrayElementAtIndex(i), ("Button", button), ("Frame", frame), ("Picture", picture), ("Name", name), ("Status", status),
                        ("BarRoot", bar.transform.parent.gameObject), ("Bar", bar));
                }

                var picks = so.FindProperty("_picks");
                picks.arraySize = 3;
                for (var i = 0; i < 3; i++)
                {
                    var (button, frame, card) = Tile(box, "DishPick_PH_310x220", 600 + i * 345, 162, 310, 220);
                    Fill(picks.GetArrayElementAtIndex(i), ("Button", button), ("Frame", frame), ("Picture", Picture(card, 60, 10, 178, 116)),
                        ("Name", Line(card, "DishName", 26, TextAnchor.MiddleCenter, Ink, 6, 130, 286, 40)),
                        ("Price", Line(card, "Price", 24, TextAnchor.MiddleCenter, Orange, 6, 168, 286, 34)));
                }
            });
            return view.gameObject;
        }

        private static GameObject BuildTrendPopup()
        {
            var (view, root, box, dim) = Popup<TrendPopup>("MenuPopup_PH_1480x860", 1480, 860);
            Label(box, "TitleText", "cafe.hot_page", 46, TextAnchor.MiddleLeft, Orange, 50, 20, 1200, 68);
            var close = Close(box, 1480);
            var next = Line(box, "NextLine", 28, TextAnchor.MiddleLeft, Soft, 50, 88, 1200, 44);
            Set(view, ("_root", root.gameObject), ("_nextLine", next));
            ProjectSetup.Apply(view, so =>
            {
                ProjectSetup.SetObjects(so.FindProperty("_closeButtons"), new UnityEngine.Object[] { dim, close });
                var cards = so.FindProperty("_cards");
                cards.arraySize = 3;
                for (var i = 0; i < 3; i++)
                {
                    var card = Box(box, "DishCard_PH_440x670", Card, 50 + i * 470, 150, 440, 670, false);
                    var picture = Box(card, "DishImage_PH_400x260", Color.white, 20, 20, 400, 260, false).GetComponent<Image>();
                    picture.type = Image.Type.Simple;
                    picture.preserveAspect = true;
                    var tag = Box(card, "TrendTag_PH_192x48", Orange, 28, 28, 192, 48, false);
                    Label(tag, "TagText", "cafe.trend", 26, TextAnchor.MiddleCenter, Color.white, 0, 0, 192, 48);
                    var (cook, cookLabel) = Action(card, "DishCookButton_PH_300x92", Orange, 70, 562, 300, 92);
                    Fill(cards.GetArrayElementAtIndex(i), ("Root", card.gameObject), ("Picture", picture), ("Trend", tag.gameObject),
                        ("Name", Line(card, "DishName", 32, TextAnchor.MiddleLeft, Ink, 20, 288, 400, 48)),
                        ("Post", Line(card, "Post", 22, TextAnchor.UpperLeft, Soft, 20, 338, 400, 74)),
                        ("Price", Line(card, "Price", 28, TextAnchor.MiddleLeft, Orange, 20, 416, 400, 40)),
                        ("Ingredients", Line(card, "Ingredients", 24, TextAnchor.MiddleLeft, Ink, 20, 458, 400, 52)),
                        ("OnCounter", Line(card, "OnCounter", 24, TextAnchor.MiddleLeft, Soft, 20, 514, 400, 38)),
                        ("Cook", cook), ("CookLabel", cookLabel));
                }
            });
            return view.gameObject;
        }

        // ---------- mảnh dùng chung: toạ độ tính từ góc trên-trái của cha, như ảnh mô phỏng ----------

        private static RectTransform Box(RectTransform parent, string name, Color color, float x, float y, float width, float height, bool raycast)
        {
            var rect = NewRect(name, parent);
            Place(rect, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
            AddImage(rect, _sprite, color, raycast);
            return rect;
        }

        private static Text Line(RectTransform parent, string name, int size, TextAnchor align, Color color, float x, float y, float width, float height)
        {
            var text = NewText(name, parent, _font, "", size, align, color);
            Place(text.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
            Fit(text, 14);
            return text;
        }

        private static Text Label(RectTransform parent, string name, string key, int size, TextAnchor align, Color color, float x, float y, float width, float height)
        {
            var text = NewLabel(name, parent, _font, key, size, align, color);
            Place(text.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(width, height));
            Fit(text, 14);
            return text;
        }

        // Chữ dài (tên món, tiếng Anh) co lại thay vì tràn.
        private static void Fit(Text text, int min)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = text.fontSize;
        }

        private static (Button Button, Text Label) Action(RectTransform parent, string name, Color color, float x, float y, float width, float height)
        {
            var button = NewButton(name, parent, _sprite, _font, "", color, TopLeft, new Vector2(x, -y), new Vector2(width, height));
            var label = button.GetComponentInChildren<Text>();
            Stretch(label.rectTransform, 10f);
            Fit(label, 14);
            return (button, label);
        }

        private static Button Close(RectTransform parent, float width)
        {
            var (button, label) = Action(parent, "CloseBtn_PH_80x80", Grey, width - 104, 20, 80, 80);
            label.text = "X";
            return button;
        }

        // Nút có viền đổi màu (đang chọn): viền là chính nút, thẻ trắng nằm trong.
        private static (Button Button, Image Frame, RectTransform Card) Tile(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var rect = Box(parent, name, Color.white, x, y, width, height, true);
            rect.gameObject.AddComponent<UiArtKeepTint>();
            var frame = rect.GetComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            var card = Box(rect, "Card", Card, 6, 6, width - 12, height - 12, false);
            return (button, frame, card);
        }

        private static Image Picture(RectTransform parent, float x, float y, float width, float height)
        {
            var image = Box(parent, "DishImage", Color.white, x, y, width, height, false).GetComponent<Image>();
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return image;
        }

        private static Image Bar(RectTransform parent, string name, Color color, float x, float y, float width, float height)
        {
            var back = Box(parent, name, BarBack, x, y, width, height, false);
            var rect = NewRect("Fill", back);
            Stretch(rect);
            var fill = AddImage(rect, Art("BarFill"), color, raycast: false);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0.5f;
            return fill;
        }

        private static Slider Count(RectTransform parent, float x, float y, float width, float height)
        {
            var back = Box(parent, "CountSlider_PH_660x32", BarBack, x, y, width, height, true);
            // Vạch cao 32 px, vùng kéo cao 96 px.
            back.GetComponent<Image>().raycastPadding = new Vector4(0f, -height, 0f, -height);
            var area = NewRect("FillArea", back);
            Stretch(area);
            var fill = NewRect("Fill", area);
            AddImage(fill, _sprite, Green, raycast: false);
            fill.sizeDelta = Vector2.zero;
            var slide = NewRect("HandleArea", back);
            Stretch(slide);
            slide.offsetMin = new Vector2(28f, 0f);
            slide.offsetMax = new Vector2(-28f, 0f);
            var handle = NewRect("CountHandle_PH_56x56", slide);
            handle.sizeDelta = new Vector2(56f, 56f - height);
            var knob = AddImage(handle, _knob, Orange, raycast: true);
            knob.type = Image.Type.Simple;
            var slider = back.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.wholeNumbers = true;
            slider.minValue = 1f;
            slider.maxValue = 10f;
            slider.value = 10f;
            return slider;
        }

        private static void Set(Component target, params (string Field, UnityEngine.Object Value)[] fields) =>
            ProjectSetup.Apply(target, so =>
            {
                foreach (var (field, value) in fields)
                    (so.FindProperty(field) ?? throw new InvalidOperationException($"{target.GetType().Name} has no {field}")).objectReferenceValue = value;
            });

        private static void Fill(SerializedProperty row, params (string Field, UnityEngine.Object Value)[] fields)
        {
            foreach (var (field, value) in fields)
                (row.FindPropertyRelative(field) ?? throw new InvalidOperationException($"{row.propertyPath} has no {field}")).objectReferenceValue = value;
        }
    }
}
