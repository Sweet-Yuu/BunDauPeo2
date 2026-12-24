using System;
using System.Collections.Generic;
using System.IO;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Dựng scene Restaurant bằng code theo spec Restaurant 5.1 (bố cục từ ba ảnh ReferenceImages/restaurant-layout-*), cùng khuôn GachaSceneBuilder.
    // Hình trong Canvas đều là Image: sàn, tường, đồ vật là hình vuông đặc (không gán sprite) cùng một góc xoay; người và cây là Knob;
    // thẻ và nút là UISprite/Knob. Chữ là Text của uGUI (docs dự án thắng skill ui-ugui, xem GachaSceneBuilder).
    internal static class RestaurantSceneBuilder
    {
        private const float ReferenceWidth = 1920f;
        // Cỡ camera (đơn vị thế giới, nửa chiều cao); RestaurantCamera đọc lại từ RestaurantConfig lúc chạy.
        private const float CameraSize = 3.3f; // = RestaurantConfig.MinCameraSize; OnEnable của RestaurantCamera đặt lại theo tỉ lệ màn
        private const string TilesFolder = "Assets/_Project/Restaurant/Data/new/Tiles";
        private const string OldTilesFolder = "Assets/_Project/Restaurant/Data/old/Tiles";

        private static readonly Color WeatherTintColor = new(0.25f, 0.45f, 0.80f, 0.28f);
        private static readonly Color WeatherBadgeBorder = new(0.60f, 0.80f, 1f);
        private static readonly Color WeatherBadgeFill = new(0.12f, 0.25f, 0.50f);
        private static readonly Color Background = new(0.83f, 0.88f, 0.58f);
        private static readonly Color Wood = new(0.66f, 0.46f, 0.30f);
        private static readonly Color TableWood = new(0.83f, 0.66f, 0.42f);
        private static readonly Color CardColor = new(1f, 1f, 1f, 0.95f);
        private static readonly Color BarColor = new(1f, 1f, 1f, 0.78f);
        private static readonly Color DarkText = new(0.20f, 0.22f, 0.30f);
        private static readonly Color StarOn = new(1f, 0.74f, 0.15f);
        private static readonly Color StarOff = new(0.78f, 0.79f, 0.84f);
        private static readonly Color FloatText = new(0.92f, 0.50f, 0.05f);
        private static readonly Color IncidentHintText = new(0.75f, 0.10f, 0.10f);
        private static readonly Color TextColor = Color.white;
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color PanelColor = new(0.18f, 0.20f, 0.27f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color AfkGreen = new(0.20f, 0.60f, 0.35f);
        private static readonly Color GreyButton = new(0.45f, 0.47f, 0.55f);
        private static readonly Color Warning = new(1f, 0.55f, 0.45f);
        private static readonly Color AvatarColor = new(0.45f, 0.55f, 0.85f);
        private static readonly Color AvatarFace = new(0.78f, 0.84f, 0.97f);
        private static readonly Color BannerColor = new(0.55f, 0.38f, 0.82f);
        // Popup sáng theo màn quán: thẻ trắng, chữ tối; hai màu này đủ tối để đọc trên thẻ (RestaurantSceneTests kiểm độ tương phản).
        private static readonly Color SoftText = new(0.36f, 0.38f, 0.46f);
        private static readonly Color FullText = new(0.78f, 0.35f, 0f);

        // Hộp vẽ trên thanh giữ cỡ cũ (spec UI hub 5.5); test đọc lại hai hằng này.

        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 TopCenter = new(0.5f, 1);
        private static readonly Vector2 BottomCenter = new(0.5f, 0);

        public static void Create(string scenePath)
        {
            // Giống CreateBootScene: batch mode chỉ có scene Untitled chưa lưu nên phải dùng Single.
            var mode = Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);

            // Nạp sau NewScene (L-002): Single dỡ asset không được scene nào dùng.
            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var solid = SolidSprite();
            var font = UiFont.Load();

            CreateCamera(scene);
            var camera = scene.GetRootGameObjects()[0].GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraSize;
            camera.transform.position = new Vector3(RestaurantCamera.Home.x, RestaurantCamera.Home.y, -10f);
            CreateEventSystem(scene);
            // Ngưỡng kéo 12 px: bấm có rung nhẹ vẫn là bấm (spec Nội thất 5.2).
            scene.GetRootGameObjects()[1].GetComponent<UnityEngine.EventSystems.EventSystem>().pixelDragThreshold = 12;
            var canvas = CreateCanvas(scene);
            // Bố cục cao đúng 1080 nên khớp theo chiều cao: Game view rộng (vd. 2658×960) không cắt phía dưới như match 0,5.
            canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
            // Màn dài (điện thoại) phóng HUD lên ~1,2 lần lúc chạy; bố cục trong scene vẫn là 1920×1080.
            canvas.gameObject.AddComponent<HudScale>();

            // Lớp dưới cùng của HUD: Image trong suốt nhận kéo; "!" của sự cố là con nên uGUI chuyển kéo lên đây.
            var drag = NewRect("WorldDrag", canvas);
            Stretch(drag);
            AddImage(drag, null, new Color(0f, 0f, 0f, 0f), raycast: true);
            // Mặc định Unity bỏ qua mesh trong suốt cả khi raycast: tắt để Image alpha 0 vẫn nhận kéo.
            drag.GetComponent<CanvasRenderer>().cullTransparentMesh = false;
            var worldCamera = drag.gameObject.AddComponent<RestaurantCamera>();
            var cameraSo = new SerializedObject(worldCamera);
            cameraSo.FindProperty("_camera").objectReferenceValue = camera;
            cameraSo.ApplyModifiedPropertiesWithoutUndo();

            var world = new GameObject("World").transform;
            SceneManager.MoveGameObjectToScene(world.gameObject, scene);
            BuildFloor(world);
            BuildWalls(world);
            BuildGarden(world);
            var furnitureObject = new GameObject("Furniture");
            furnitureObject.transform.SetParent(world, false);
            var furniture = furnitureObject.AddComponent<FurnitureWorldView>();
            var furnitureSo = new SerializedObject(furniture);
            furnitureSo.FindProperty("_sprite").objectReferenceValue = solid;
            furnitureSo.FindProperty("_dishSprite").objectReferenceValue = Art("Dish");
            var artList = furnitureSo.FindProperty("_art");
            // 5 món có hình tạm bắt buộc; 15 món còn lại có ô hình tuỳ chọn: thả `Furniture_<id>_r0.png` / `_r1.png` vào Art/Restaurant, không có thì vẫn là khối màu.
            var required = new[] { "table", "kitchen", "cashier", "plant", "shelf" };
            var entries = new List<(string id, Sprite r0, Sprite r1)>();
            foreach (var id in required) entries.Add((id, Art($"Furniture_{id}_r0"), Art($"Furniture_{id}_r1")));
            foreach (var guid in AssetDatabase.FindAssets("t:FurnitureDefinition"))
            {
                var id = AssetDatabase.LoadAssetAtPath<FurnitureDefinition>(AssetDatabase.GUIDToAssetPath(guid)).Id;
                if (Array.IndexOf(required, id) >= 0) continue;
                var r0 = ArtOrNull($"Furniture_{id}_r0");
                var r1 = ArtOrNull($"Furniture_{id}_r1");
                if (r0 != null || r1 != null) entries.Add((id, r0, r1));
            }

            artList.arraySize = entries.Count;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = artList.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Id").stringValue = entries[i].id;
                entry.FindPropertyRelative("Rot0").objectReferenceValue = entries[i].r0;
                entry.FindPropertyRelative("Rot1").objectReferenceValue = entries[i].r1;
            }
            furnitureSo.ApplyModifiedPropertiesWithoutUndo();

            // Mẫu để RestaurantView nhân bản; nằm dưới object tắt nên không hiện. Người đứng thẳng, gốc ở chân.
            var templates = new GameObject("Templates").transform;
            templates.SetParent(world, false);
            var customerTemplate = BuildPerson("CustomerTemplate", templates, 0.42f);
            BuildStatusBubble(customerTemplate, font);
            var workerTemplate = BuildPerson("CastWalker_PH_69x119", templates, 0.5f);
            // Tên nhân vật nằm dưới chân.
            var workerLabel = NewWorldText("NameText", workerTemplate, font, TextAnchor.UpperCenter, 0.022f, DarkText, new Vector3(0f, -0.04f, 0f), 8);
            workerLabel.gameObject.SetActive(true);
            templates.gameObject.SetActive(false);

            var actors = new GameObject("Actors").transform;
            actors.SetParent(world, false);

            // Chữ tiền bay nằm trên HUD, xuất phát từ quầy thu ngân (WorldAnchor theo camera).
            var floatLayer = NewRect("FloatLayer", canvas);
            Stretch(floatLayer);
            var floatOrigin = NewRect("FloatOrigin", floatLayer);
            Place(floatOrigin, BottomCenter, Center, Vector2.zero, Vector2.zero);
            var anchor = floatOrigin.gameObject.AddComponent<WorldAnchor>();
            var anchorSo = new SerializedObject(anchor);
            anchorSo.FindProperty("_camera").objectReferenceValue = camera;
            anchorSo.FindProperty("_furniture").objectReferenceValue = furniture;
            anchorSo.ApplyModifiedPropertiesWithoutUndo();

            var viewObject = NewRect("RestaurantView", canvas);
            var view = viewObject.gameObject.AddComponent<RestaurantView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("_actors").objectReferenceValue = actors;
            viewSo.FindProperty("_furniture").objectReferenceValue = furniture;
            viewSo.FindProperty("_camera").objectReferenceValue = camera;
            viewSo.FindProperty("_customerTemplate").objectReferenceValue = customerTemplate;
            viewSo.FindProperty("_workerTemplate").objectReferenceValue = workerTemplate;
            var catNames = new[] { "Cat_Mush", "Cat_Bunny", "Cat_Cow", "Cat_Siamese" };
            var cats = viewSo.FindProperty("_cats");
            cats.arraySize = catNames.Length;
            for (var i = 0; i < catNames.Length; i++) cats.GetArrayElementAtIndex(i).objectReferenceValue = Art(catNames[i]);
            viewSo.ApplyModifiedPropertiesWithoutUndo();

            // HUD Lobby (spec UI hub B 5.1, 5.4): gom trong LobbyHud để HubNav bật/tắt cả nhóm. RestaurantView và RestaurantHud nằm ngoài nhóm nên quán vẫn chạy.
            // Lớp phủ mưa vẽ ngay trên quán, dưới mọi HUD (spec Thời tiết 5).
            var tint = NewRect("WeatherTint_PH", canvas);
            Stretch(tint);
            AddImage(tint, null, WeatherTintColor, raycast: false);
            tint.gameObject.SetActive(false);

            var lobbyHud = NewRect("LobbyHud", canvas);
            Stretch(lobbyHud);
            BuildWeatherBadge(canvas, lobbyHud, tint, font, knob);
            var hud = BuildHud(floatLayer, lobbyHud, font, sprite, knob, floatOrigin, out var statsButton);
            var (avatar, banner, shop) = BuildLobbyButtons(lobbyHud, font, sprite, knob);
            // Hàng nút dưới màn của chế độ Xây dựng (ngoài LobbyHud để còn hiện khi HUD ẩn); PlaceController bật/tắt nó.
            var buildRow = NewRect("BuildRow_PH_660x110", canvas);
            Place(buildRow, BottomCenter, BottomCenter, new Vector2(0, 20), new Vector2(660, 110));
            buildRow.gameObject.SetActive(false);
            // Menu quán (spec Menu quán 2.1): Xếp nhân vật và Nâng cấp mở từ đây, không còn ở hàng Build.
            var menu = BuildMenu(lobbyHud, drag, font, sprite, knob);
            BuildInventoryButton(lobbyHud, font, sprite, knob);
            FormationPrefabBuilder.BuildEntryButton(lobbyHud);
            var castPanel = BuildCastPanel(canvas, menu.Cast, font, sprite, knob);
            var upgradePanel = BuildUpgradePanel(canvas, menu.Upgrade, font, sprite, knob);
            var storyPlayer = IconicSceneBuilder.BuildStoryPlayer(canvas, font, sprite);
            var (profilePage, _) = IconicSceneBuilder.BuildProfile(canvas, menu.Regulars, font, sprite, storyPlayer);
            var (missionsButton, mailButton) = MissionsPageBuilder.BuildLobbyButtons(lobbyHud, font, knob);
            var missionsPage = MissionsPageBuilder.BuildPage(canvas, missionsButton, font, sprite, knob);
            var mailPage = MailPageBuilder.BuildPage(canvas, mailButton, mailButton.transform.Find("MailDot_PH_28x28").gameObject, font, sprite, knob);
            var qualityPopup = BuildQualityPopup(canvas, font, sprite, statsButton);
            var placeController = BuildPlaceController(canvas, lobbyHud, buildRow, menu.Build, world, worldCamera, view, sprite, font, knob);
            BuildHudToggle(canvas, placeController, knob);
            var shopPanel = BuildFurnitureShop(canvas, buildRow, placeController, font, sprite, knob);
            var storagePanel = BuildFurnitureStorage(canvas, buildRow, placeController, font, sprite, knob);
            WireQualityPopup(qualityPopup, placeController, shopPanel, menu.Upgrade);

            // Lớp vẽ của Lobby (spec UI hub 5.1), từ dưới lên: quán, HUD Lobby, trang của quán (ở trên), ba panel của thanh, thanh tài nguyên, Menu, thanh dưới, rồi hộp phần thưởng.
            var charactersPanel = CharactersSceneBuilder.BuildPanel(canvas, sprite, font);
            var stagesPanel = StageSelectSceneBuilder.BuildModePanel(canvas, sprite, font);
            var stageMapPanel = StageSelectSceneBuilder.BuildPanel(canvas, sprite, knob, font);
            var gachaPanel = GachaSceneBuilder.BuildPanel(canvas, sprite, font);
            var (storyPanel, storyView) = StorySceneBuilder.BuildHub(canvas, font, sprite, knob, storyPlayer);
            var resourceBar = NavBarBuilder.BuildResourceBar(canvas, font, sprite, knob);
            var menuPanel = NavBarBuilder.BuildMenu(canvas, font, sprite, out var menuView);
            var notifyView = NavBarBuilder.BuildNotifyButton(canvas, font, sprite, knob);
            var hub = NavBarBuilder.Build(canvas, font, sprite);
            var notifyPopup = NavBarBuilder.BuildNotifyPopup(canvas, font, sprite);
            var profilePopup = NavBarBuilder.BuildProfilePopup(canvas, font, sprite, knob);
            NavBarBuilder.WireLobby(hub, resourceBar, lobbyHud.gameObject, new[] { shop }, banner, avatar);
            // Trang kín màn: bấm ô khác thì HubNav đóng từng trang đang mở qua IHubPage.Close() (Chọn đội trả đội như lúc mở).
            NavBarBuilder.Wire(hub, menuView, charactersPanel, stagesPanel, gachaPanel, menuPanel, new Object[]
            {
                upgradePanel, profilePage, shopPanel, storagePanel, missionsPage, mailPage, qualityPopup, notifyPopup, profilePopup, stageMapPanel.GetComponentInChildren<StageMapView>(true),
                stageMapPanel.GetComponentInChildren<StageInfoPopup>(true), stageMapPanel.GetComponentInChildren<StoryPlaceholderPopup>(true),
                stageMapPanel.GetComponentInChildren<TeamSelectPopup>(true), gachaPanel.GetComponentInChildren<GachaHistoryPopup>(true),
            });
            var stageMap = stageMapPanel.GetComponentInChildren<StageMapView>(true);
            StageSelectSceneBuilder.WireModePanel(stagesPanel, hub, stageMap);
            var hubSo = new SerializedObject(hub);
            hubSo.FindProperty("_stageMap").objectReferenceValue = stageMap;
            hubSo.FindProperty("_storyPanel").objectReferenceValue = storyPanel.gameObject;
            var storySo = new SerializedObject(storyView);
            storySo.FindProperty("_hub").objectReferenceValue = hub;
            storySo.ApplyModifiedPropertiesWithoutUndo();
            hubSo.ApplyModifiedPropertiesWithoutUndo();

            FormationPrefabBuilder.PlacePage(canvas, hub, stageMap, lobbyHud.GetComponentInChildren<FormationEntryButton>(true));
            CharactersSceneBuilder.BuildLevelUpPopup(canvas, sprite, font);
            // Khách quen, popup giới thiệu, màn Lật hình, popup sự kiện (Phiên 4): chip nổi nằm trong FloatLayer, dưới HUD.
            IconicSceneBuilder.BuildPlay(canvas, floatLayer, camera, furniture, actors, customerTemplate, font, sprite, knob);
            StorySceneBuilder.BuildUnlockPopup(canvas, font, sprite, knob, storyPlayer, canvas.GetComponentInChildren<IconicIntroPopup>(true));
            viewSo.ApplyModifiedPropertiesWithoutUndo();
            MissionsPageBuilder.WireTargets(missionsPage, hub, upgradePanel, profilePopup);
            NavBarBuilder.WireNotify(notifyView, hub, notifyPopup, missionsPage, mailPage, storyView);

            FxBuilder.AddLayer(canvas, withHooks: true);
            // Danh sách Menu và lớp chặn chạm ngoài phải nằm trên mọi nút khác của LobbyHud.
            menu.Root.SetAsLastSibling();
            WireBuildHud(canvas, lobbyHud, placeController);

            ProjectSetup.WirePopupMotion(scene);
            UiArt.Apply(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
        }

        // Hình thế giới của quán là ảnh tạm trong Assets/_Project/Art/new/Restaurant (tools/gen_restaurant_art.py vẽ, 192 px/đơn vị): mỗi hình là một SpriteRenderer
        // tên `<Tên>_PH_<w>x<h>` (px thật của ảnh), thay Sprite ở Inspector bằng ảnh thật được. Ảnh vẽ thẳng đúng hình học của GridMath nên không bóp méo sprite vuông (mờ, bo góc) nữa.
        private const float FloorEdge = 0.10f;   // = EDGE_E của tools/gen_restaurant_art.py
        private const float WallThickness = 0.12f; // = WALL_T của tools/gen_restaurant_art.py: nắp tường trái lùi ra ngoài sàn
        private const float PxPerUnit = RestaurantArtImporter.PixelsPerUnit;

        // Hình vuông trắng cho mặt phẳng tạm (bóng ô đặt nội thất, món chưa có hình riêng).
        internal static Sprite SolidSprite() => Art("Square");

        // Tìm ảnh trong Art/Restaurant: `<prefix>.png` (hình thật) được ưu tiên hơn `<prefix>_PH_<w>x<h>.png` (hình tạm); thiếu cả hai thì báo lỗi.
        internal static Sprite Art(string prefix) => ArtOrNull(prefix) ??
            throw new InvalidOperationException($"Missing art {prefix}.png or {prefix}_PH_*.png in {RestaurantArtImporter.Folder}: run python tools/gen_restaurant_art.py and reimport.");

        internal static Sprite ArtOrNull(string prefix) => ArtLookup.Load(RestaurantArtImporter.Folder, prefix);

        private static int Px(float units) => Mathf.RoundToInt(units * PxPerUnit);

        private static string SizedName(string name, Sprite sprite) => $"{name}_PH_{Mathf.RoundToInt(sprite.rect.width)}x{Mathf.RoundToInt(sprite.rect.height)}";

        // Ảnh theo kích thước thật (pivot giữa), đặt sao cho tâm ảnh ở `center`.
        private static SpriteRenderer PlaceArt(Transform parent, string name, Sprite sprite, Vector2 center, int order, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        // Đặt ảnh theo góc trái-dưới của hộp bao (đơn vị thế giới).
        private static SpriteRenderer PlaceFromBottomLeft(Transform parent, string name, Sprite sprite, Vector2 bottomLeft, int order) =>
            PlaceArt(parent, name, sprite, bottomLeft + (Vector2)sprite.bounds.extents, order);

        // Cỡ tối đa của sàn (cấp 40: 16×16) và sân (cấp 40: sâu 6); scene có sẵn mọi ô, RestaurantFloorView bật phần đã mở theo cấp người chơi (user chốt 2026-12-09: không che mờ).
        private const int MaxFloor = 16;
        private const int MaxYard = 6;

        // Quán (spec Thiết kế lại quán 5.6.1): ô sàn/cỏ `FloorTile_PH` từng ô tới cỡ tối đa, phòng bếp ngoài sàn ở cột âm (`KitchenFloor_PH`), mảng vườn trái bằng ô cỏ, lưới Build bằng ô; không mép dày.
        private static void BuildFloor(Transform world)
        {
            var edge = MaxFloor + MaxYard;
            var floorRoot = new GameObject("FloorSurface_PH_tiles").transform;
            floorRoot.SetParent(world, false);
            var floorSprite = Art("FloorTile");
            var grassSprite = Art("GrassTile");
            var gridSprite = Art("GridMain");
            void Tile(Transform parent, string name, Sprite sprite, int c, int r, int order, FloorPartKind kind)
            {
                var renderer = PlaceArt(parent, name, sprite, GridMath.FootprintBounds(c, r, 1, 1).center, order);
                var part = renderer.gameObject.AddComponent<FloorPart>();
                part.Kind = kind;
                part.Col = c;
                part.Row = r;
                renderer.gameObject.SetActive(false);
            }

            for (var c = 0; c < edge; c++)
                for (var r = 0; r < edge; r++) Tile(floorRoot, $"FloorTile{c}_{r}", floorSprite, c, r, -1000, FloorPartKind.Floor);
            for (var c = -FurnitureLayout.KitchenCols; c < 0; c++)
                for (var r = FurnitureLayout.KitchenRows; r < edge; r++) Tile(floorRoot, $"YardLeftTile{c}_{r}", grassSprite, c, r, -999, FloorPartKind.LeftYard);
            var kitchen = Art("KitchenFloor");
            PlaceArt(world, SizedName("KitchenFloor", kitchen), kitchen, GridMath.FootprintBounds(-FurnitureLayout.KitchenCols, 0, FurnitureLayout.KitchenCols, FurnitureLayout.KitchenRows).center, -999);
            // Tile_BuildGrid của lưới Tilemap cũ: cất vào Data/old/Tiles (quy ước old/); scene không còn Grid/Tilemap isometric.
            ArchiveOldTiles();

            // Lưới ô của chế độ Xây dựng (_PH): mỗi ô một khung mảnh theo vùng (bếp cam, sân xanh, lối vào đỏ); PlaceController bật/tắt gốc, RestaurantFloorView đổi vùng theo cấp.
            var grid = new GameObject("BuildGrid_PH_tiles").transform;
            grid.SetParent(world, false);
            for (var c = -FurnitureLayout.KitchenCols; c < edge; c++)
                for (var r = 0; r < (c < 0 ? FurnitureLayout.KitchenRows : edge); r++) Tile(grid, $"GridTile{c}_{r}", gridSprite, c, r, -990, FloorPartKind.Grid);
            grid.gameObject.SetActive(false);

            var view = world.gameObject.AddComponent<RestaurantFloorView>();
            var so = new SerializedObject(view);
            so.FindProperty("_floor").objectReferenceValue = floorSprite;
            so.FindProperty("_floorBack").objectReferenceValue = Art("FloorTileBack");
            so.FindProperty("_floorLeft").objectReferenceValue = Art("FloorTileLeft");
            so.FindProperty("_floorCorner").objectReferenceValue = Art("FloorTileCorner");
            so.FindProperty("_grass").objectReferenceValue = Art("GrassTile");
            so.FindProperty("_gridMain").objectReferenceValue = Art("GridMain");
            so.FindProperty("_gridYard").objectReferenceValue = Art("GridYard");
            so.FindProperty("_gridKitchen").objectReferenceValue = Art("GridKitchen");
            so.FindProperty("_gridEntrance").objectReferenceValue = Art("GridEntrance");
            so.ApplyModifiedPropertiesWithoutUndo();

            // Vệt bẩn (hiện khi độ bẩn > 40/60/80) và robot hút bụi (hiện khi đặt món robot): _PH, không bấm được.
            var dirt = Art("Dirt");
            var stains = new[] { new Vector2(2.5f, 5.5f), new Vector2(5.5f, 3.5f), new Vector2(4.5f, 6.5f) };
            for (var i = 0; i < stains.Length; i++)
            {
                var stain = PlaceArt(world, SizedName($"Dirt{i}", dirt), dirt, GridMath.CellToWorld(stains[i].x, stains[i].y), -980, 3f);
                var part = stain.gameObject.AddComponent<FloorPart>();
                part.Kind = FloorPartKind.Dirt;
                part.Col = i;
                stain.gameObject.SetActive(false);
            }

            var robotSprite = Art("VacuumRobot");
            var robot = PlaceArt(world, SizedName("VacuumRobot", robotSprite), robotSprite, GridMath.CellToWorld(1.5f, 1.5f), 0, 1.5f);
            robot.enabled = false;
            var robotView = robot.gameObject.AddComponent<VacuumRobotView>();
            var robotSo = new SerializedObject(robotView);
            robotSo.FindProperty("_renderer").objectReferenceValue = robot;
            robotSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ArchiveOldTiles()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Restaurant/Data/old")) AssetDatabase.CreateFolder("Assets/_Project/Restaurant/Data", "old");
            if (!AssetDatabase.IsValidFolder(OldTilesFolder)) AssetDatabase.CreateFolder("Assets/_Project/Restaurant/Data/old", "Tiles");
            if (!AssetDatabase.IsValidFolder(TilesFolder)) AssetDatabase.CreateFolder("Assets/_Project/Restaurant/Data/new", "Tiles");
            foreach (var name in new[] { "Tile_BuildGrid", "Tile_FloorA", "Tile_FloorB" })
                if (AssetDatabase.LoadMainAssetAtPath($"{TilesFolder}/{name}.asset") != null)
                    AssetDatabase.MoveAsset($"{TilesFolder}/{name}.asset", $"{OldTilesFolder}/{name}.asset");
        }

        // Phía sau tường sau là −RAxis, phía sau tường trái là −CAxis: nắp và đầu tường lùi theo đó một độ dày (khớp wall() của tools/gen_restaurant_art.py).
        private static readonly Vector2 BackBehind = new(GridMath.RowShearX, GridMath.RowDropY);
        private static readonly Vector2 LeftBehind = new(-GridMath.CellWidth, GridMath.TiltY);
        private const float DoorHeight = 0.8f;             // = DOOR_H của script: lỗ cửa hông cao bấy nhiêu, thanh ngang phía trên
        private const int GateStart = 3, GateEnd = 5;      // cổng ở tường sau: c ∈ [3, 5) (= GATE của script, = hai cột đầu của DoorLobby)
        private const int SideDoorStart = 7, SideDoorEnd = 9;

        // Một đoạn tường đứng dọc đáy p0→p1; ảnh có hộp bao gồm cả phần dày, đáy ảnh = đáy thấp nhất của p0/p1.
        private static SpriteRenderer Wall(Transform parent, string name, Vector2 p0, Vector2 p1, Vector2 behind, float thickness, int order)
        {
            var off = behind * thickness;
            var bottomLeft = new Vector2(Mathf.Min(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.x + off.x, p1.x + off.x)), Mathf.Min(p0.y, p1.y));
            return PlaceFromBottomLeft(parent, name, Art(name), bottomLeft, order);
        }

        // Đoạn tường phụ bật theo N (RestaurantFloorView): `Col` là chỉ số ô mà đoạn áp dụng.
        private static void WallPart(Transform parent, string art, string name, Vector2 p0, Vector2 p1, Vector2 behind, FloorPartKind kind, int col)
        {
            var renderer = Wall(parent, art, p0, p1, behind, WallThickness, -5);
            renderer.name = name;
            var part = renderer.gameObject.AddComponent<FloorPart>();
            part.Kind = kind;
            part.Col = col;
            renderer.gameObject.SetActive(false);
        }

        // Người đứng ở y thế giới nào thì vẽ ở thứ tự −40·y (như RestaurantView/FurnitureWorldView); tường ngăn thấp đi theo thang đó để người đi trước/sau được.
        private static int DepthOrder(Vector2 point) => Mathf.RoundToInt(point.y * -40f);

        // Tường sau (kéo qua phòng bếp, hở cổng) và tường trái cao (phòng bếp, và sàn chính dưới phòng bếp), vẽ sau sàn, trước món; tường thấp của phòng bếp (đáy, và tường trái sàn chính hở cửa),
        // khung cổng, cửa bếp, cửa hông cảnh.
        private static void BuildWalls(Transform world)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(world, false);
            var size = FurnitureLayout.Size;
            var kc = FurnitureLayout.KitchenCols;
            var kr = FurnitureLayout.KitchenRows;
            var d0 = FurnitureLayout.KitchenDoorRow;
            Wall(walls, "WallBackLeft", GridMath.CellToWorld(-kc, 0f), GridMath.CellToWorld(GateStart, 0f), BackBehind, WallThickness, -5);
            // Phần tường sau bên phải cổng: đoạn một ô c ∈ [5, 16) và đầu tường ở c = N ∈ [8, 16]; tường trái dưới cửa hông: đoạn r ∈ [9, 16), đầu tường ở r ∈ [9, 16].
            for (var c = GateEnd; c < MaxFloor; c++)
                WallPart(walls, "WallBackSeg", $"WallBackSeg{c}", GridMath.CellToWorld(c, 0f), GridMath.CellToWorld(c + 1, 0f), BackBehind, FloorPartKind.WallBack, c);
            for (var n = 8; n <= MaxFloor; n++)
                WallPart(walls, "WallBackCap", $"WallBackCap{n}", GridMath.CellToWorld(n - 0.06f, 0f), GridMath.CellToWorld(n, 0f), BackBehind, FloorPartKind.WallBackCap, n);
            for (var r = SideDoorEnd; r < MaxFloor; r++)
                WallPart(walls, "WallLeftSeg", $"WallLeftSeg{r}", GridMath.CellToWorld(0f, r), GridMath.CellToWorld(0f, r + 1), LeftBehind, FloorPartKind.WallLeft, r);
            for (var r = SideDoorEnd; r <= MaxFloor; r++)
                WallPart(walls, "WallLeftCap", $"WallLeftCap{r}", GridMath.CellToWorld(0f, r - 0.06f), GridMath.CellToWorld(0f, r), LeftBehind, FloorPartKind.WallLeftCap, r);
            // Tường trái dưới phòng bếp: đoạn nối góc bếp, đoạn dưới, thanh ngang trên lỗ cửa hông (hạ vào lỗ cùng độ dày); cửa hông lấp lỗ ở lớp -4 (sau tường cao, trước sàn).
            var up = new Vector2(0f, DoorHeight);
            Wall(walls, "WallLeftTop", GridMath.CellToWorld(0f, kr), GridMath.CellToWorld(0f, SideDoorStart), LeftBehind, WallThickness, DepthOrder(GridMath.CellToWorld(0f, kr + 0.5f))); // thấp, nối tiếp tường ngăn bếp
            Wall(walls, "WallLeftLintel", GridMath.CellToWorld(0f, SideDoorStart) + up, GridMath.CellToWorld(0f, SideDoorEnd) + up, LeftBehind, WallThickness, -5);
            Wall(walls, "WallKitchenLeft", GridMath.CellToWorld(-kc, 0f), GridMath.CellToWorld(-kc, kr), LeftBehind, WallThickness, -5);

            // Tường ngăn thấp: chia từng ô, mỗi ô vẽ theo y giữa ô như người (người trong bếp ở sau tường, người trong sảnh ở trước), chừa lỗ cửa bếp r ∈ [d0, d0 + 2).
            foreach (var r in new[] { 0, 1, d0 + 2, d0 + 3 })
                Wall(walls, $"WallKitchenRight{r}", GridMath.CellToWorld(0f, r), GridMath.CellToWorld(0f, r + 1), LeftBehind, WallThickness, DepthOrder(GridMath.CellToWorld(0f, r + 0.5f)));
            Wall(walls, "WallKitchenBottom", GridMath.CellToWorld(-kc, kr), GridMath.CellToWorld(0f, kr), BackBehind, WallThickness, DepthOrder(GridMath.CellToWorld(-kc / 2f, kr)));

            // Khung cổng: bottom-left = (trái của trụ trái, đáy của trụ phải vì tường dốc xuống phải).
            var gateLeft = GridMath.CellToWorld(GateStart - 0.15f, 0f);
            var gateRight = GridMath.CellToWorld(GateEnd + 0.15f, 0f);
            PlaceFromBottomLeft(walls, "Gate", Art("Gate"), new Vector2(gateLeft.x, gateRight.y), -4);
            // Ngưỡng cửa bếp: tấm phẳng trên sàn (không có trụ đứng nên không che người đi qua).
            PlaceFromBottomLeft(walls, "KitchenDoor", Art("KitchenDoor"), new Vector2(GridMath.CellToWorld(-WallThickness, d0 + 2f).x, GridMath.CellToWorld(WallThickness, d0 + 2f).y), -985);
            PlaceFromBottomLeft(walls, "SideDoor", Art("SideDoor"), GridMath.CellToWorld(0f, SideDoorEnd), -4);
        }

        // Khu ngoài trời kiểu ảnh garden, chỉ để nhìn: nền xanh (camera), cây, bụi, hàng rào (chỉ trụ) ở mép ngoài sân, luống vườn trên sân, lối trước cổng. Mọi thứ là object `<Tên>_PH_<w>x<h>` (px thật của ảnh),
        // thay Sprite ở Inspector được. Toạ độ thế giới; số thứ tự vẽ theo y như người (đứng sau thì vẽ trước).
        private static void BuildGarden(Transform world)
        {
            var garden = new GameObject("Garden").transform;
            garden.SetParent(world, false);
            var edge = FurnitureLayout.Size + FurnitureLayout.YardDepth;
            var edge0 = MaxFloor + MaxYard;
            // Ảnh cây/hoa/bụi đứng trên mặt đất: `ground` là điểm chân; scale = cỡ mong muốn / bề rộng ảnh.
            SpriteRenderer Stand(string name, Sprite sprite, float x, float ground, float width)
            {
                var scale = width / sprite.bounds.size.x;
                return PlaceArt(garden, SizedName(name, sprite), sprite, new Vector2(x, ground + sprite.bounds.extents.y * scale), Mathf.RoundToInt(-ground * 40f), scale);
            }

            SpriteRenderer Flat(string name, Sprite sprite, Vector2 center, int order) => PlaceArt(garden, SizedName(name, sprite), sprite, center, order);

            // Đồ sân theo mép ngoài (sân sâu D = 2 khi dựng): mỗi ô sân thêm, đồ dời theo trục ô tương ứng (RestaurantFloorView).
            var rowStep = GridMath.CellToWorld(0f, 1f) - GridMath.CellToWorld(0f, 0f);
            var colStep = GridMath.CellToWorld(1f, 0f) - GridMath.CellToWorld(0f, 0f);
            void Anchor(SpriteRenderer renderer, Vector2 step)
            {
                var alongRows = step == rowStep;
                var part = renderer.gameObject.AddComponent<FloorPart>();
                part.Kind = FloorPartKind.Decor;
                part.BasePos = renderer.transform.localPosition;
                part.ShiftPerEdge = step;
                part.AlongRows = alongRows;
                part.BaseOrder = renderer.sortingOrder;
            }

            var dark = Art("TreeDark");
            var light = Art("TreeLight");
            // 8 cây: dải trên tường sau (chừa chỗ cho hàng chờ trên cổng), bên trái phòng bếp và góc trống dưới phòng bếp, bên phải; chân cây thấp hơn tâm tán nửa cỡ.
            var trees = new (float X, float Y, float Size, Sprite Art)[]
            {
                (-3.4f, 2.4f, 1.5f, dark), (0.0f, 2.2f, 1.3f, light), (7.2f, 1.2f, 1.6f, dark), (10.6f, 0.9f, 1.3f, light),
                (-6.0f, -1.0f, 1.4f, light), (-7.4f, -3.4f, 1.3f, dark), (-7.6f, -6.6f, 1.4f, light), (13.4f, -0.4f, 1.5f, dark),
            };
            for (var i = 0; i < trees.Length; i++)
            {
                var tree = Stand($"Tree{i}", trees[i].Art, trees[i].X, trees[i].Y - trees[i].Size * 0.5f, trees[i].Size);
                if (i == 7) Anchor(tree, colStep); // cây ngoài sân phải đi theo mép phải
            }

            // Luống đất trên sân dưới kèm hoa; bụi cẩm tú cầu ngoài hàng rào bên phải; lối nhỏ trước cổng (nơi khách xuất hiện).
            var bedLeft = GridMath.CellToWorld(2.5f, edge - 1f);
            var bedRight = GridMath.CellToWorld(8.5f, edge - 1f);
            Anchor(Flat("GardenBedLeft", Art("GardenBed"), bedLeft, -980), rowStep);
            Anchor(Flat("GardenBedRight", Art("GardenBed"), bedRight, -980), rowStep);
            var flowers = new (Vector2 At, string Color)[] { (bedLeft + new Vector2(-0.4f, 0f), "Pink"), (bedLeft + new Vector2(0.5f, 0f), "Violet"), (bedRight + new Vector2(-0.4f, 0f), "Blue"), (bedRight + new Vector2(0.5f, 0f), "Pink") };
            for (var i = 0; i < flowers.Length; i++) Anchor(Stand($"Flower{8 + i}", Art("Flower" + flowers[i].Color), flowers[i].At.x, flowers[i].At.y - 0.1f, 0.6f), rowStep);
            var bushColors = new[] { "Blue", "Violet", "Pink" };
            var bushes = new[] { GridMath.CellToWorld(edge + 1.2f, 1.5f), GridMath.CellToWorld(edge + 1.2f, 4.5f), GridMath.CellToWorld(edge + 1.2f, 7.5f) };
            for (var i = 0; i < bushes.Length; i++) Anchor(Stand($"Bush{i}", Art("Bush" + bushColors[i]), bushes[i].x, bushes[i].y - 0.4f, 0.95f), colStep);
            // Mảng vườn ngoài tường trái (dưới phòng bếp, cạnh cửa hông): lối từ cửa, hai luống, hoa, bụi; không thuộc lưới đặt đồ.
            var path = Art("SidePath");
            var pathCenter = (new Vector2(GridMath.CellToWorld(-2f, 9f).x, GridMath.CellToWorld(0f, 9f).y) + new Vector2(GridMath.CellToWorld(0f, 7f).x, GridMath.CellToWorld(-2f, 7f).y)) / 2f; // hộp bao 4 góc: x thấp nhất ở (−2, 9), y thấp nhất ở (0, 9)
            Flat("SidePath", path, pathCenter, -985);
            var leftBeds = new[] { GridMath.CellToWorld(-1.8f, 6.9f), GridMath.CellToWorld(-1.8f, 10.4f) };
            foreach (var bed in leftBeds) Flat($"GardenBedLeft{(bed == leftBeds[0] ? 0 : 1)}", Art("GardenBed"), bed, -980);
            var leftFlowers = new (Vector2 At, string Color)[] { (leftBeds[0] + new Vector2(-0.4f, 0f), "Violet"), (leftBeds[0] + new Vector2(0.5f, 0f), "Pink"), (leftBeds[1] + new Vector2(-0.4f, 0f), "Blue"), (leftBeds[1] + new Vector2(0.5f, 0f), "Violet") };
            for (var i = 0; i < leftFlowers.Length; i++) Stand($"Flower{12 + i}", Art("Flower" + leftFlowers[i].Color), leftFlowers[i].At.x, leftFlowers[i].At.y - 0.1f, 0.6f);
            var leftBush = GridMath.CellToWorld(-2.4f, 8.8f);
            Stand("BushLeft", Art("BushPink"), leftBush.x, leftBush.y - 0.4f, 0.95f);
            Flat("GatePath", Art("DoorPath"), GridMath.CellToWorld((GateStart + GateEnd) / 2f, -0.9f), -950);

            // Hàng rào chỉ có trụ ngoài mép ngoài của sân (dưới, trái dưới bếp, phải), mỗi ô một trụ; RestaurantFloorView đặt trụ theo mép hiện tại và ẩn trụ thừa.
            var post = Art("FencePost");
            void Posts(string line, FloorPartKind kind, int count)
            {
                for (var i = 0; i < count; i++)
                {
                    var renderer = PlaceArt(garden, SizedName($"FencePost{line}{i}", post), post, Vector2.zero, 0);
                    var part = renderer.gameObject.AddComponent<FloorPart>();
                    part.Kind = kind;
                    part.Col = i;
                    renderer.gameObject.SetActive(false);
                }
            }

            Posts("Front", FloorPartKind.PostFront, edge0 + 5);
            Posts("Left", FloorPartKind.PostLeft, edge0 - FurnitureLayout.KitchenRows + 2);
            Posts("Right", FloorPartKind.PostRight, edge0 + 2);
        }

        private static TextMesh NewWorldText(string name, Transform parent, Font font, TextAnchor anchor, float characterSize, Color color, Vector3 position, int order)
        {
            var go = new GameObject(name, typeof(TextMesh));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var mesh = go.GetComponent<TextMesh>();
            mesh.font = font;
            mesh.fontSize = 64;
            mesh.characterSize = characterSize;
            mesh.anchor = anchor;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            var meshRenderer = go.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = font.material;
            meshRenderer.sortingOrder = order;
            return mesh;
        }

        // Người (spec 5.6): gốc ở chân; Shadow cố định, Figure (hình mèo `Cat_*_PH`) nhún, co giãn và quay mặt khi đi. `size` = bề rộng danh định (đơn vị thế giới); ảnh mèo cao ~0,78.
        // Hình mèo thật của từng người do RestaurantView gán lúc chạy từ `_cats`; hình trong template chỉ là mặc định.
        private static Transform BuildPerson(string name, Transform parent, float size)
        {
            var k = size / 0.5f;
            var root = new GameObject(name, typeof(SortingGroup)).transform;
            root.SetParent(parent, false);
            PlaceArt(root, "Shadow", Art("Shadow"), new Vector2(0f, 0.02f * k), 0, k);
            var figure = new GameObject("Figure").transform;
            figure.SetParent(root, false);
            var body = Art("Cat_Mush");
            PlaceArt(figure, "Body", body, new Vector2(0f, (0.03f + body.bounds.extents.y) * k), 1, k);
            return root;
        }

        // Bóng trạng thái trên đầu khách: "..." khi chờ món, đồng xu khi chờ trả tiền; RestaurantView bật đúng một trong hai.
        private static void BuildStatusBubble(Transform customer, Font font)
        {
            var bubbleSprite = Art("StatusBubble");
            // Đuôi bóng nằm dưới, nên thân bóng lệch lên 0,035 so với tâm ảnh.
            var bubble = PlaceArt(customer, "StatusBubble_PH_64x44", bubbleSprite, new Vector2(0f, 0.97f), 5).transform;
            var dots = NewWorldText("FoodDots", bubble, font, TextAnchor.MiddleCenter, 0.02f, DarkText, new Vector3(0f, 0.035f, 0f), 6);
            dots.text = "...";
            dots.fontStyle = FontStyle.Bold;
            dots.gameObject.SetActive(false);
            PlaceArt(bubble, "PayCoin", Art("Coin"), new Vector2(0f, 0.035f), 6).gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);
        }

        // Ô hẹp: chữ co lại thay vì tràn ra ngoài ô.
        private static void FitText(Text text, int min, int max)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // Thẻ mưa một hàng riêng dưới thông báo AFK (y 252..320), thẳng cột InfoBar: cột nút phải chiếm mép phải nên ở 4:3 không còn chỗ cùng hàng InfoBar. WeatherView nằm ngoài thẻ và LobbyHud để còn chạy khi chúng tắt.
        private static void BuildWeatherBadge(RectTransform canvas, RectTransform lobbyHud, RectTransform tint, Font font, Sprite knob)
        {
            var badge = NewRect("WeatherBadge_PH_380x68", lobbyHud);
            Place(badge, TopLeft, TopLeft, new Vector2(180, -252), new Vector2(380, 68));
            AddImage(badge, null, WeatherBadgeBorder, raycast: false);
            var fill = NewRect("Fill", badge);
            Stretch(fill, 3);
            AddImage(fill, null, WeatherBadgeFill, raycast: false);
            var dot = NewRect("Dot", badge);
            Place(dot, TopLeft, TopLeft, new Vector2(20, -22), new Vector2(24, 24));
            AddImage(dot, knob, Color.white, raycast: false).type = Image.Type.Simple;
            var text = NewText("BadgeText", badge, font, "", 30, TextAnchor.MiddleLeft, Color.white);
            Place(text.rectTransform, TopLeft, TopLeft, new Vector2(56, -10), new Vector2(310, 48));
            FitText(text, 16, 30);
            badge.gameObject.SetActive(false);

            var view = NewRect("WeatherView", canvas).gameObject.AddComponent<WeatherView>();
            var so = new SerializedObject(view);
            so.FindProperty("_badge").objectReferenceValue = badge.gameObject;
            so.FindProperty("_badgeText").objectReferenceValue = text;
            so.FindProperty("_tint").objectReferenceValue = tint.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Thanh chất lượng một hàng 460×68 dưới thanh Lv, neo trên-trái trong LobbyHud: sao, cảnh báo + nhãn thu nhập (số Phục vụ/Bỏ về/Chất lượng chỉ còn ở QualityPopup). `lobbyHud` giữ HUD cố định; chữ bay nằm trong `world` để bay đúng chỗ khi quán đã kéo.
        private static RestaurantHud BuildHud(RectTransform world, RectTransform lobbyHud, Font font, Sprite sprite, Sprite knob, RectTransform counter, out Button statsButton)
        {
            // Thanh Lv người chơi cạnh avatar, trong LobbyHud nên ẩn cùng HUD (UI đợt 2 Việc 1).
            CharactersSceneBuilder.NewLevelBar("PlayerLevelBar_PH_260x76", lobbyHud, sprite, font, new Vector2(180, -20), new Vector2(260, 76));
            var bar = NewRect("InfoBar", lobbyHud);
            Place(bar, TopLeft, TopLeft, new Vector2(180, -108), new Vector2(460, 68));
            // Cả thanh là nút mở QualityPopup (spec 5.4: bấm thẻ sao); con của nó đều tắt raycast nên bấm đâu cũng trúng thanh.
            var barImage = AddImage(bar, sprite, BarColor, raycast: true);
            statsButton = bar.gameObject.AddComponent<Button>();
            statsButton.targetGraphic = barImage;

            // Sao chất lượng: nền xám và lớp vàng Filled ngang chồng lên, vì font dựng sẵn có thể thiếu ký tự sao.
            var stars = new RectTransform[5];
            for (var i = 0; i < stars.Length; i++)
            {
                var slot = NewRect($"Star{i}", bar);
                Place(slot, TopLeft, TopLeft, new Vector2(14 + i * 38, -16), new Vector2(36, 36));
                AddImage(slot, knob, StarOff, raycast: false).type = Image.Type.Simple;
                var fill = NewRect("Fill", slot);
                Stretch(fill);
                var fillImage = AddImage(fill, knob, StarOn, raycast: false);
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillAmount = 0f;
                stars[i] = fill;
            }

            var warning = NewRect("WarningIcon", bar);
            Place(warning, TopLeft, TopLeft, new Vector2(212, -19), new Vector2(30, 30));
            var warningImage = AddImage(warning, null, new Color(0.95f, 0.40f, 0.30f), raycast: false);
            var income = NewText("IncomeText", bar, font, "", 30, TextAnchor.MiddleLeft, DarkText);
            Place(income.rectTransform, TopLeft, TopLeft, new Vector2(250, -10), new Vector2(200, 48));
            FitText(income, 16, 30);

            var floats = new Text[8];
            for (var i = 0; i < floats.Length; i++)
            {
                floats[i] = NewText($"FloatText{i}", world, font, "", 48, TextAnchor.MiddleCenter, FloatText);
                Place(floats[i].rectTransform, Center, Center, Vector2.zero, new Vector2(200, 60));
                floats[i].gameObject.SetActive(false);
            }

            var hudObject = NewRect("RestaurantHud", (RectTransform)lobbyHud.parent);
            var hud = hudObject.gameObject.AddComponent<RestaurantHud>();
            var so = new SerializedObject(hud);
            so.FindProperty("_incomeText").objectReferenceValue = income;
            so.FindProperty("_warningIcon").objectReferenceValue = warningImage;
            so.FindProperty("_floatOrigin").objectReferenceValue = counter;
            var starProperty = so.FindProperty("_stars");
            starProperty.arraySize = stars.Length;
            for (var i = 0; i < stars.Length; i++) starProperty.GetArrayElementAtIndex(i).objectReferenceValue = stars[i].GetComponent<Image>();
            SetRefs(so.FindProperty("_floatTexts"), floats);
            so.ApplyModifiedPropertiesWithoutUndo();
            return hud;
        }

        // Avatar, banner Gacha và nút tròn Shop khoá (spec UI hub B 5.4). Chỉ dựng nút; HubNav nối cú bấm ở NavBarBuilder.WireLobby.
        private static (Button Avatar, Button Banner, Button Shop) BuildLobbyButtons(RectTransform hud, Font font, Sprite sprite, Sprite knob)
        {
            // Avatar (spec UI hub C 5.4): vòng ngoài, mặt tròn bên trong đổi màu và chữ cái đầu theo nhân vật đã chọn (xám khi chưa chọn); bấm mở Hồ sơ.
            var avatar = NewButton("Avatar_PH_140x140", hud, knob, font, "", AvatarColor, TopLeft, new Vector2(20, -20), new Vector2(140, 140));
            ((Image)avatar.targetGraphic).type = Image.Type.Simple;
            var face = NewRect("AvatarFace_PH_100x100", (RectTransform)avatar.transform);
            Place(face, Center, Center, Vector2.zero, new Vector2(100, 100));
            var faceImage = AddImage(face, knob, AvatarFace, raycast: false);
            faceImage.type = Image.Type.Simple;
            NavBarBuilder.AddAvatarView(avatar.gameObject, faceImage, face, font, 64, followProfile: true);

            var banner = LabelButton("BannerGacha_PH_360x200", hud, sprite, font, "hub.banner_gacha", BannerColor, TopLeft, new Vector2(20, -340), new Vector2(360, 200));
            var bannerText = banner.GetComponentInChildren<Text>();
            bannerText.fontSize = 44;
            bannerText.fontStyle = FontStyle.Bold;
            FitText(bannerText, 24, 44);

            // Shop khoá: nút tròn xám, ổ khoá ở nửa trên, chữ ở nửa dưới.
            var shop = LabelButton("HubRoundBtnShop_PH_110x110", hud, knob, font, "hub.shop", GreyButton, new Vector2(1, 0), new Vector2(-20, 140), new Vector2(110, 110));
            ((Image)shop.targetGraphic).type = Image.Type.Simple;
            var shopText = shop.GetComponentInChildren<Text>();
            shopText.fontSize = 28;
            shopText.rectTransform.offsetMax = new Vector2(0, -60);
            NavBarBuilder.BuildLock((RectTransform)shop.transform, "ShopLock_PH_40x48", new Vector2(0, 20));
            return (avatar, banner, shop);
        }

        // Một cột nút bên phải (spec Nhân viên-bỏ 1a): Alerts (NavBarBuilder), Xây dựng, Thu AFK, từ trên xuống, cùng neo trên-phải.
        // Mỗi nút đặt ở đáy nút trước + ColumnGap; không có toạ độ riêng từng nút. Cột phải thấp ≤ 380 px để không chạm Nhiệm vụ (neo đáy, đỉnh 490 từ đáy) ở canvas 900 cao (20:9).
        internal const float ColumnGap = 20f;
        internal const float ColumnEdge = 20f;
        internal static readonly Vector2 AlertsSize = new(110, 100);
        private static readonly Vector2 TopRightAnchor = new(1, 1);
        private static readonly Vector2 ColumnSize = new(110, 110);
        // slot 0 = Xây dựng, 1 = Thu AFK (Alerts nằm trên slot 0).
        private static Vector2 ColumnPos(int slot) => new(-ColumnEdge, -(ColumnEdge + AlertsSize.y + ColumnGap + slot * (ColumnSize.y + ColumnGap)));

        // Hàng nút dưới màn lúc xây dựng (660×110): ba ô 200×90 cách 220: Cửa hàng, Kho, Xong.
        private static Button RowButton(string name, RectTransform row, Sprite sprite, Font font, string key, Color color, int slot)
        {
            var button = LabelButton(name, row, sprite, font, key, color, Center, new Vector2((slot - 1) * 220, 0), new Vector2(200, 90));
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 30;
            FitText(text, 18, 30);
            return button;
        }

        // Trang kín màn (spec UI hub 5.5): root phủ 1920×1080 với nền đặc chặn bấm, dưới thanh dưới; hộp nội dung chỉ phủ phần trên thanh
        // (offsetMin.y = BarHeight) nên con của nó neo theo mép trên/dưới không lọt xuống dải 0–120.
        internal static (RectTransform Root, RectTransform Box) PageFrame(RectTransform parent, string rootName, string boxName, Color color, bool coverBar = false)
        {
            var root = NewRect(rootName, parent);
            Stretch(root);
            AddImage(root, null, color, raycast: true);
            var box = NewRect(boxName, root);
            Stretch(box);
            // coverBar: trang IHubFullScreen, HubNav ẩn thanh dưới nên hộp phủ tới mép dưới.
            box.offsetMin = new Vector2(0, coverBar ? 0f : HubNav.BarHeight);
            AddImage(box, null, color, raycast: false);
            return (root, box);
        }

        // Nút Quay lại của trang: góc trên-trái, nhãn hub.back, giữ tên cũ (CloseButton).
        internal static Button BackButton(RectTransform box, Font font, Sprite sprite) =>
            LabelButton("CloseButton", box, sprite, font, "hub.back", GreyButton, TopLeft, new Vector2(30, -25), new Vector2(200, 80));

        // Popup Xếp nhân vật (spec 1c, ảnh B): mở từ Menu quán; lưới thẻ 130×150 cuộn được, dòng "Đang ở quán (n/5)", Cancel và Done.
        private static CastPanel BuildCastPanel(RectTransform canvas, Button open, Font font, Sprite sprite, Sprite knob)
        {
            var (root, box) = PopupFrame(canvas, sprite, "CastPanelRoot", "CastBox_PH_1200x760", new Vector2(1200, 760));
            var title = NewText("TitleText", box, font, "", 52, TextAnchor.MiddleCenter, DarkText);
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -24), new Vector2(1000, 70));
            var scrollRoot = NewRect("ScrollView", box);
            Place(scrollRoot, TopCenter, TopCenter, new Vector2(0, -110), new Vector2(1120, 440));
            var viewport = NewRect("Viewport", scrollRoot);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(130, 150);
            grid.spacing = new Vector2(16, 16);
            grid.childAlignment = TextAnchor.UpperCenter;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            ConfigureScroll(scroll);

            var count = NewText("CountText", box, font, "", 34, TextAnchor.MiddleCenter, DarkText);
            Place(count.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 164), new Vector2(900, 40));
            var message = NewText("MessageText", box, font, "", 28, TextAnchor.MiddleCenter, IncidentHintText);
            Place(message.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 120), new Vector2(900, 36));
            var cancel = LabelButton("CastCancelButton", box, sprite, font, "common.cancel", GreyButton, BottomCenter, new Vector2(-220, 24), new Vector2(300, 80));
            var done = LabelButton("CastDoneButton", box, sprite, font, "cast.done", AfkGreen, BottomCenter, new Vector2(220, 24), new Vector2(300, 80));

            // Thẻ mẫu nằm ngoài Content và tắt; dấu chọn là hình tròn tạm.
            var card = NewButton("CastCard_PH_130x150", box, sprite, font, "", ButtonColor, Center, Vector2.zero, new Vector2(130, 150));
            var cardText = card.GetComponentInChildren<Text>();
            cardText.fontSize = 22;
            FitText(cardText, 14, 22);
            cardText.rectTransform.offsetMin = new Vector2(6, 6);
            cardText.rectTransform.offsetMax = new Vector2(-6, -6);
            var tick = NewRect("CastTick_PH_36x36", card.transform);
            Place(tick, TopRight, TopRight, new Vector2(-6, -6), new Vector2(36, 36));
            AddImage(tick, knob, Gold, raycast: false).type = Image.Type.Simple;
            tick.gameObject.SetActive(false);
            card.gameObject.SetActive(false);
            root.gameObject.SetActive(false);

            var panelObject = NewRect("CastPanel", canvas);
            var panel = panelObject.gameObject.AddComponent<CastPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_cancelButton").objectReferenceValue = cancel;
            so.FindProperty("_doneButton").objectReferenceValue = done;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_countText").objectReferenceValue = count;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.FindProperty("_content").objectReferenceValue = content;
            so.FindProperty("_cardTemplate").objectReferenceValue = card;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // Trang Nâng cấp (spec UI hub B 5.7): mỗi nâng cấp một thẻ do UpgradeTestPanel dựng từ thẻ mẫu vào lưới 3×2.
        private static UpgradeTestPanel BuildUpgradePanel(RectTransform canvas, Button open, Font font, Sprite sprite, Sprite knob)
        {
            var (root, box) = PageFrame(canvas, "UpgradePanelRoot", "Box", PanelColor);
            var title = NewLabel("TitleText", box, font, "restaurant.upgrade_title", 52, TextAnchor.MiddleCenter, TextColor);
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -25), new Vector2(700, 70));
            var close = BackButton(box, font, sprite);
            // Cạnh dưới lưới là y 910 (từ trên), còn 50 px tới vạch cho dòng báo.
            var message = NewText("MessageText", box, font, "", 30, TextAnchor.MiddleCenter, Warning);
            Place(message.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 5), new Vector2(1400, 40));

            // Spec UI hub B 5.7: lưới 3 cột × 2 hàng thẻ 540×360 (cột trái x 120 / 690 / 1260, hàng y 150 / 550 từ trên).
            // shortcut: lưới 3×2 cố định cho 6 nâng cấp, thêm cái thứ 7 thì làm cuộn.
            var cardSlots = new RectTransform[6];
            for (var i = 0; i < cardSlots.Length; i++)
            {
                cardSlots[i] = NewRect($"CardSlot{i}", box);
                Place(cardSlots[i], TopLeft, TopLeft, new Vector2(120 + i % 3 * 570, -(150 + i / 3 * 400)), new Vector2(540, 360));
            }

            // Thẻ mẫu nằm ngoài lưới và tắt; UpgradeTestPanel nhân bản vào từng chỗ. Thẻ không phải Button, chỉ nút Mua bấm được.
            var template = NewRect("UpgradeCard", box);
            Place(template, Center, Center, Vector2.zero, new Vector2(540, 360));
            AddImage(template, sprite, new Color(0.22f, 0.36f, 0.62f), raycast: false);
            var nameText = NewText("NameText", template, font, "", 42, TextAnchor.MiddleLeft, Color.white);
            Place(nameText.rectTransform, TopLeft, TopLeft, new Vector2(20, -20), new Vector2(500, 60));
            var levelText = NewText("LevelText", template, font, "", 32, TextAnchor.MiddleLeft, Gold);
            Place(levelText.rectTransform, TopLeft, TopLeft, new Vector2(20, -90), new Vector2(500, 44));
            var costText = NewText("CostText", template, font, "", 30, TextAnchor.UpperLeft, Color.white);
            Place(costText.rectTransform, TopLeft, TopLeft, new Vector2(20, -145), new Vector2(500, 100));
            var buy = LabelButton("BuyButton_PH_210x80", template, sprite, font, "restaurant.buy", AfkGreen, new Vector2(1, 0), new Vector2(-20, 20), new Vector2(210, 80));
            var templateView = template.gameObject.AddComponent<UpgradeCardView>();
            var cardSo = new SerializedObject(templateView);
            cardSo.FindProperty("_nameText").objectReferenceValue = nameText;
            cardSo.FindProperty("_levelText").objectReferenceValue = levelText;
            cardSo.FindProperty("_costText").objectReferenceValue = costText;
            cardSo.FindProperty("_buyButton").objectReferenceValue = buy;
            cardSo.ApplyModifiedPropertiesWithoutUndo();
            template.gameObject.SetActive(false);

            root.gameObject.SetActive(false);

            var panelObject = NewRect("UpgradeTestPanel", canvas);
            var panel = panelObject.gameObject.AddComponent<UpgradeTestPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_messageText").objectReferenceValue = message;
            SetRefs(so.FindProperty("_cardSlots"), cardSlots);
            so.FindProperty("_cardTemplate").objectReferenceValue = templateView;
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // Nút có nhãn cố định theo key: gắn LocalizedText vào Text con của nút.
        internal static Button LabelButton(string name, RectTransform parent, Sprite sprite, Font font, string key, Color color,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var button = NewButton(name, parent, sprite, font, UiText.Get(key), color, anchor, position, size);
            button.GetComponentInChildren<Text>().gameObject.AddComponent<LocalizedText>().SetKey(key);
            return button;
        }

        // Một dòng chữ căn giữa của popup, đặt theo mép trên của hộp.
        private static Text PopupLine(RectTransform box, Font font, string name, string text, int size, Color color, float y, float width, float height) =>
            PlaceLine(NewText(name, box, font, text, size, TextAnchor.MiddleCenter, color), y, width, height);

        // Như PopupLine nhưng là nhãn cố định: chữ theo key và đổi theo ngôn ngữ.
        private static Text PopupLabel(RectTransform box, Font font, string name, string key, int size, Color color, float y, float width, float height) =>
            PlaceLine(NewLabel(name, box, font, key, size, TextAnchor.MiddleCenter, color), y, width, height);

        private static Text PlaceLine(Text line, float y, float width, float height)
        {
            Place(line.rectTransform, TopCenter, TopCenter, new Vector2(0, y), new Vector2(width, height));
            return line;
        }

        // Thẻ trắng giữa màn trên nền tối mờ, chữ tối (bố cục sáng của màn quán); trả về gốc và hộp.
        private static (RectTransform Root, RectTransform Box) PopupFrame(RectTransform canvas, Sprite sprite, string rootName, string boxName, Vector2 size)
        {
            var root = NewRect(rootName, canvas);
            Stretch(root);
            AddImage(root, null, Dim, raycast: true);
            var box = NewRect(boxName, root);
            Place(box, Center, Center, Vector2.zero, size);
            AddImage(box, sprite, CardColor, raycast: false);
            return (root, box);
        }

        // Màn Chất lượng (spec redesign 4.6), mở bằng thẻ sao ở HUD: 9 hàng theo QualityCategory (tên, thanh 0-100, điểm, gợi ý, nút) và hộp "Tác dụng hiện tại" bên phải.
        // Nút Mua mở Xây dựng + Cửa hàng lọc; nút Nâng cấp (Phục vụ nhanh) mở trang Nâng cấp. Giữ nền sáng của màn quán.
        private static QualityPopup BuildQualityPopup(RectTransform canvas, Font font, Sprite sprite, Button open)
        {
            var (root, box) = PageFrame(canvas, "QualityPopupRoot", "QualityPopupBox", Color.white);
            var title = PopupLabel(box, font, "TitleText", "restaurant.quality_title", 54, DarkText, -28, 800, 70);
            title.fontStyle = FontStyle.Bold;
            var headline = PopupLine(box, font, "HeadlineText", "", 38, DarkText, -100, 1500, 56);
            var close = BackButton(box, font, sprite);

            var rows = new QualityRow[QualityScore.CategoryCount];
            for (var i = 0; i < rows.Length; i++)
            {
                var y = -175f - i * 82f;
                var rowRoot = NewRect($"QualityRow{i}", box);
                Place(rowRoot, TopLeft, TopLeft, new Vector2(60, y), new Vector2(1280, 72));
                AddImage(rowRoot, sprite, new Color(0.93f, 0.95f, 0.98f), raycast: false);
                var group = rowRoot.gameObject.AddComponent<CanvasGroup>();
                var name = NewText("NameText", rowRoot, font, "", 34, TextAnchor.MiddleLeft, DarkText);
                Place(name.rectTransform, TopLeft, TopLeft, new Vector2(20, -10), new Vector2(300, 52));
                FitText(name, 18, 34);
                var track = NewRect("BarTrack_PH_480x24", rowRoot);
                Place(track, TopLeft, TopLeft, new Vector2(330, -24), new Vector2(480, 24));
                AddImage(track, sprite, StarOff, raycast: false);
                var fill = NewRect("Fill", track);
                Stretch(fill);
                var bar = AddImage(fill, sprite, StarOn, raycast: false);
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                bar.fillAmount = 0f;
                var score = NewText("ScoreText", rowRoot, font, "", 34, TextAnchor.MiddleCenter, DarkText);
                Place(score.rectTransform, TopLeft, TopLeft, new Vector2(820, -10), new Vector2(90, 52));
                var hint = NewText("HintText", rowRoot, font, "", 24, TextAnchor.MiddleLeft, SoftText);
                Place(hint.rectTransform, TopLeft, TopLeft, new Vector2(920, -10), new Vector2(190, 52));
                FitText(hint, 14, 24);
                var button = NewButton("RowButton", rowRoot, sprite, font, "", ButtonColor, TopLeft, new Vector2(1120, -10), new Vector2(145, 52));
                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 26;
                FitText(label, 14, 26);
                rows[i] = new QualityRow { Root = rowRoot.gameObject, Group = group, Name = name, Bar = bar, Score = score, Hint = hint, Button = button, ButtonLabel = label };
            }

            var effectBox = NewRect("EffectBox", box);
            Place(effectBox, TopLeft, TopLeft, new Vector2(1380, -175), new Vector2(480, 440));
            AddImage(effectBox, sprite, new Color(0.93f, 0.95f, 0.98f), raycast: false);
            var effectTitle = NewText("EffectTitleText", effectBox, font, "", 34, TextAnchor.MiddleCenter, DarkText);
            effectTitle.fontStyle = FontStyle.Bold;
            Place(effectTitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -16), new Vector2(440, 56));
            var effectText = NewText("EffectText", effectBox, font, "", 30, TextAnchor.UpperLeft, DarkText);
            Place(effectText.rectTransform, TopCenter, TopCenter, new Vector2(0, -90), new Vector2(430, 320));
            root.gameObject.SetActive(false);

            var popup = NewRect("QualityPopup", canvas).gameObject.AddComponent<QualityPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_headlineText").objectReferenceValue = headline;
            so.FindProperty("_effectTitleText").objectReferenceValue = effectTitle;
            so.FindProperty("_effectText").objectReferenceValue = effectText;
            var rowsProperty = so.FindProperty("_rows");
            rowsProperty.arraySize = rows.Length;
            for (var i = 0; i < rows.Length; i++)
            {
                var item = rowsProperty.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Root").objectReferenceValue = rows[i].Root;
                item.FindPropertyRelative("Group").objectReferenceValue = rows[i].Group;
                item.FindPropertyRelative("Name").objectReferenceValue = rows[i].Name;
                item.FindPropertyRelative("Bar").objectReferenceValue = rows[i].Bar;
                item.FindPropertyRelative("Score").objectReferenceValue = rows[i].Score;
                item.FindPropertyRelative("Hint").objectReferenceValue = rows[i].Hint;
                item.FindPropertyRelative("Button").objectReferenceValue = rows[i].Button;
                item.FindPropertyRelative("ButtonLabel").objectReferenceValue = rows[i].ButtonLabel;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        // Nối phần phụ thuộc dựng sau Quality: nút Mua cần PlaceController + Cửa hàng, nút Nâng cấp cần nút mở trang Nâng cấp.
        private static void WireQualityPopup(QualityPopup popup, PlaceController place, FurnitureShopPanel shop, Button upgradeOpen)
        {
            var so = new SerializedObject(popup);
            so.FindProperty("_place").objectReferenceValue = place;
            so.FindProperty("_shop").objectReferenceValue = shop;
            so.FindProperty("_upgradeOpenButton").objectReferenceValue = upgradeOpen;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Chế độ đặt (spec Nội thất mục 6): thanh "Trang trí" cùng chỗ InfoBar, ba nút nổi neo trên món chọn, ô xanh/đỏ dựng lúc chạy dưới World.
        private static PlaceController BuildPlaceController(RectTransform canvas, RectTransform lobbyHud, RectTransform buildRow, Button build, Transform world, RestaurantCamera worldCamera, RestaurantView view,
            Sprite sprite, Font font, Sprite knob)
        {
            // Khung thông tin món đang chọn ở mép phải (ngoài LobbyHud để còn hiện khi HUD mờ đi lúc xây dựng).
            var info = NewRect("PlaceInfoPanel_PH_380x240", canvas);
            Place(info, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(380, 240));
            AddImage(info, sprite, BarColor, raycast: false);
            var infoText = NewText("PlaceInfoText", info, font, "", 32, TextAnchor.MiddleCenter, DarkText);
            Stretch(infoText.rectTransform);
            infoText.rectTransform.offsetMin = new Vector2(12, 8);
            infoText.rectTransform.offsetMax = new Vector2(-12, -8);
            FitText(infoText, 18, 32);
            info.gameObject.SetActive(false);

            // Ngoài LobbyHud: ba nút ở giữa màn lúc đặt, còn các test bố cục quét mọi nút của LobbyHud (kể cả nút tắt) để tránh dấu "!" và nút Thông báo.
            var controls = NewRect("PlaceControls_PH", canvas);
            // Thanh nổi bốn nút 120×90 cách 12 (rộng 516): Xoay · Cất kho · Huỷ · Xong. Xong nổi chỉ lưu nháp, Xong hàng dưới (PlaceDoneButton) mới thoát Build.
            Place(controls, Center, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(516, 90));
            var floatSize = new Vector2(120, 90);
            var rotate = LabelButton("PlaceRotateButton", controls, sprite, font, "furniture.rotate", ButtonColor, Center, new Vector2(-198, 45), floatSize);
            var store = LabelButton("PlaceStoreButton", controls, sprite, font, "furniture.store", GreyButton, Center, new Vector2(-66, 45), floatSize);
            var cancel = LabelButton("PlaceCancelButton_PH_120x90", controls, sprite, font, "common.cancel", GreyButton, Center, new Vector2(66, 45), floatSize);
            var floatDone = LabelButton("PlaceFloatDoneButton_PH_120x90", controls, sprite, font, "furniture.done", AfkGreen, Center, new Vector2(198, 45), floatSize);
            var done = RowButton("PlaceDoneButton", buildRow, sprite, font, "furniture.done", AfkGreen, 2);
            foreach (var button in new[] { rotate, store, cancel, floatDone })
            {
                var text = button.GetComponentInChildren<Text>();
                text.fontSize = 30;
                FitText(text, 18, 30);
            }

            controls.gameObject.SetActive(false);

            var ghost = new GameObject("PlaceGhost").transform;
            ghost.SetParent(world, false);

            var controller = NewRect("PlaceController", lobbyHud).gameObject.AddComponent<PlaceController>();
            var so = new SerializedObject(controller);
            so.FindProperty("_buildButton").objectReferenceValue = build;
            so.FindProperty("_camera").objectReferenceValue = worldCamera;
            so.FindProperty("_view").objectReferenceValue = view;
            so.FindProperty("_buildRow").objectReferenceValue = buildRow.gameObject;
            foreach (Transform child in world)
                if (child.name.StartsWith("BuildGrid_PH_", StringComparison.Ordinal)) so.FindProperty("_grid").objectReferenceValue = child.gameObject; // tên có kích thước ảnh
            so.FindProperty("_hudInfoBar").objectReferenceValue = lobbyHud.Find("InfoBar").gameObject;
            so.FindProperty("_infoRoot").objectReferenceValue = info.gameObject;
            so.FindProperty("_infoText").objectReferenceValue = infoText;
            so.FindProperty("_controls").objectReferenceValue = controls;
            so.FindProperty("_rotateButton").objectReferenceValue = rotate;
            so.FindProperty("_storeButton").objectReferenceValue = store;
            so.FindProperty("_doneButton").objectReferenceValue = done;
            so.FindProperty("_cancelButton").objectReferenceValue = cancel;
            so.FindProperty("_floatDoneButton").objectReferenceValue = floatDone;
            so.FindProperty("_ghostRoot").objectReferenceValue = ghost;
            so.FindProperty("_sprite").objectReferenceValue = SolidSprite();
            so.ApplyModifiedPropertiesWithoutUndo();
            return controller;
        }

        // Menu quán (spec Menu quán 2.1): nút Menu tròn ở ô 0 của cột phải (icon ba vạch, user chốt 2026-12-05), danh sách dọc 3 mục ngay bên trái cột (đỉnh ngang đỉnh nút, dưới nút mắt),
        // lớp chặn chạm ngoài (trong suốt, chỉ bật khi mở). Nút nằm trong LobbyHud (Build/HubNav ẩn theo HUD); danh sách và lớp chặn nằm trong WorldDrag, dưới dấu "!" (con sau của nó)
        // nên "!" luôn nổi trên danh sách và bấm được. Danh sách ẩn sẵn.
        private static readonly Vector2 MenuItemSize = new(300, 96);
        private const float MenuItemGap = 12f;

        private static (RectTransform Root, Button Build, Button Cast, Button Upgrade, Button Regulars) BuildMenu(RectTransform lobbyHud, RectTransform world, Font font, Sprite sprite, Sprite knob)
        {
            var root = NewRect("RestaurantMenu", lobbyHud);
            Stretch(root);
            var blocker = NewRect("MenuBlocker", world);
            Stretch(blocker);
            blocker.SetSiblingIndex(0);
            AddImage(blocker, null, new Color(0f, 0f, 0f, 0f), raycast: true);
            var blockerView = blocker.gameObject.AddComponent<MenuBlocker>();
            blocker.gameObject.SetActive(false);

            var menuButton = LabelButton("MenuButton", root, knob, font, "restaurant.menu", ButtonColor, TopRightAnchor, ColumnPos(0), ColumnSize);
            ((Image)menuButton.targetGraphic).type = Image.Type.Simple;
            // Nhãn giữ cho test/truy cập nhưng không vẽ; icon ba vạch dựng từ hình vuông có sẵn (thay được qua Inspector).
            menuButton.GetComponentInChildren<Text>().enabled = false;
            var icon = NewRect("MenuIcon_PH_44x36", menuButton.transform);
            Place(icon, Center, Center, Vector2.zero, new Vector2(44, 36));
            for (var i = 0; i < 3; i++)
            {
                var bar = NewRect("MenuIconBar_PH_44x6", icon);
                Place(bar, Center, Center, new Vector2(0, 15 - i * 15), new Vector2(44, 6));
                AddImage(bar, sprite, Color.white, raycast: false).type = Image.Type.Simple;
            }

            var listHeight = MenuItemSize.y * 4 + MenuItemGap * 3;
            var list = NewRect("MenuList_PH_300x420", world);
            list.SetSiblingIndex(1);
            Place(list, TopRightAnchor, TopRightAnchor, new Vector2(-(ColumnEdge + ColumnSize.x + ColumnGap), -(ColumnEdge + AlertsSize.y + ColumnGap)), new Vector2(MenuItemSize.x, listHeight));
            var items = new Button[4];
            var specs = new[] { ("BuildButton", "furniture.build"), ("CastButton", "cast.button"), ("UpgradeButton", "restaurant.upgrade"), ("RegularsButton", "iconic.menu") };
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = LabelButton(specs[i].Item1, list, sprite, font, specs[i].Item2, ButtonColor, TopRightAnchor, new Vector2(0, -i * (MenuItemSize.y + MenuItemGap)), MenuItemSize);
                var text = items[i].GetComponentInChildren<Text>();
                text.fontSize = 36;
                FitText(text, 20, 36);
            }

            HideUpgradeItem(list);
            list.gameObject.SetActive(false);

            var menu = root.gameObject.AddComponent<RestaurantMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("_menuButton").objectReferenceValue = menuButton;
            so.FindProperty("_list").objectReferenceValue = list.gameObject;
            so.FindProperty("_blocker").objectReferenceValue = blocker.gameObject;
            var blockerSo = new SerializedObject(blockerView);
            blockerSo.FindProperty("_menu").objectReferenceValue = menu;
            blockerSo.ApplyModifiedPropertiesWithoutUndo();
            SetRefs(so.FindProperty("_items"), items);
            so.ApplyModifiedPropertiesWithoutUndo();
            return (root, items[0], items[1], items[2], items[3]);
        }

        // Nút tròn ở cột phải Lobby: icon trên, nhãn dưới.
        internal static Button BuildColumnButton(RectTransform lobbyHud, string name, string iconName, string key, int slot, Font font, Sprite sprite, Sprite knob)
        {
            var button = LabelButton(name, lobbyHud, knob, font, key, ButtonColor, TopRightAnchor, ColumnPos(slot), ColumnSize);
            ((Image)button.targetGraphic).type = Image.Type.Simple;
            var text = button.GetComponentInChildren<Text>();
            // Nhãn nằm gọn trong vòng tròn, dưới icon (không tràn ra ngoài nút).
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 18;
            FitText(text, 11, 18);
            var label = text.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = new Vector2(1f, 0f);
            label.pivot = new Vector2(0.5f, 0f);
            label.anchoredPosition = new Vector2(0f, 16f);
            label.sizeDelta = new Vector2(-30f, 28f);
            var icon = NewRect(iconName, button.transform);
            Place(icon, Center, Center, new Vector2(0, 16), new Vector2(44, 44));
            AddImage(icon, sprite, Color.white, raycast: false).type = Image.Type.Simple;
            return button;
        }

        // Icon Kho đồ ở slot 1 của cột phải (spec Item 9.1, chỗ cũ của Thu AFK): bấm mở Kho đồ; chấm đỏ khi kho đầy (InventoryEntryButton).
        internal static Button BuildInventoryButton(RectTransform lobbyHud, Font font, Sprite sprite, Sprite knob)
        {
            var button = BuildColumnButton(lobbyHud, "InventoryButton_PH_110x110", "InventoryIcon_PH_44x44", "inventory.title", 1, font, sprite, knob);
            var dot = NewRect("InventoryFullDot_PH_24x24", button.transform);
            Place(dot, TopRightAnchor, Center, new Vector2(-6, -6), new Vector2(24, 24));
            AddImage(dot, knob, new Color(0.9f, 0.2f, 0.2f), raycast: false).type = Image.Type.Simple;
            dot.gameObject.SetActive(false);

            var entry = button.gameObject.AddComponent<InventoryEntryButton>();
            var so = new SerializedObject(entry);
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_fullDot").objectReferenceValue = dot.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        // 6 nâng cấp quán không bán nữa (Kattery v2, spec Item 8.3): ẩn mục Nâng cấp, dồn Khách quen lên chỗ trống. KatteryCleanup vá scene đang có bằng hàm này.
        internal static void HideUpgradeItem(RectTransform list)
        {
            list.Find("UpgradeButton").gameObject.SetActive(false);
            ((RectTransform)list.Find("RegularsButton")).anchoredPosition = new Vector2(0, -2 * (MenuItemSize.y + MenuItemGap));
        }

        // Nút Ẩn/Hiện HUD (spec 1e, UI đợt 2): trên-phải, ngay trái Alerts cách ColumnGap. Nằm ngoài LobbyHud và các root bị ẩn; PlaceController bật/tắt cả HUD bằng cơ chế _hud của Xây dựng.
        private static void BuildHudToggle(RectTransform canvas, PlaceController place, Sprite knob)
        {
            var rect = NewRect("HudEyeToggleBtn_PH_90x90", canvas);
            Place(rect, TopRightAnchor, TopRightAnchor, new Vector2(-(ColumnEdge + AlertsSize.x + ColumnGap), -ColumnEdge), new Vector2(90, 90));
            var image = AddImage(rect, knob, new Color(0.18f, 0.20f, 0.27f, 0.85f), raycast: true);
            image.type = Image.Type.Simple;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // Con mắt tạm: tròng trắng và đồng tử tối.
            var white = NewRect("EyeWhite_PH_56x56", rect);
            Place(white, Center, Center, Vector2.zero, new Vector2(56, 56));
            AddImage(white, knob, Color.white, raycast: false).type = Image.Type.Simple;
            var iris = NewRect("EyeIris_PH_26x26", rect);
            Place(iris, Center, Center, Vector2.zero, new Vector2(26, 26));
            AddImage(iris, knob, DarkText, raycast: false).type = Image.Type.Simple;
            var so = new SerializedObject(place);
            so.FindProperty("_hudToggle").objectReferenceValue = button;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Lúc xây dựng cả HUD mờ đi: mỗi gốc HUD có một CanvasGroup (không bật/tắt object nên view bên trong vẫn chạy).
        private static void WireBuildHud(RectTransform canvas, RectTransform lobbyHud, PlaceController place)
        {
            var roots = new[] { lobbyHud, canvas.Find("ResourceBar_PH_700x76"), canvas.Find("NavBar_PH_1920x120"), canvas.Find("AlertBtn_PH_110x100") };
            var groups = new List<Object>();
            foreach (var root in roots)
            {
                if (root == null) throw new System.InvalidOperationException("A HUD root for the build mode is missing from the scene.");
                var group = root.GetComponent<CanvasGroup>();
                groups.Add(group != null ? group : root.gameObject.AddComponent<CanvasGroup>());
            }

            var so = new SerializedObject(place);
            SetRefs(so.FindProperty("_hud"), groups.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static FurnitureShopPanel BuildFurnitureShop(RectTransform canvas, RectTransform row, PlaceController place, Font font, Sprite sprite, Sprite knob) =>
            BuildFurniturePopup<FurnitureShopPanel>(canvas, row, 0, "FurnitureShopButton", "furniture.shop", "FurnitureShopRoot", "furniture.shop_title",
                place, font, sprite, knob, shop: true);

        private static FurnitureStoragePanel BuildFurnitureStorage(RectTransform canvas, RectTransform row, PlaceController place, Font font, Sprite sprite, Sprite knob) =>
            BuildFurniturePopup<FurnitureStoragePanel>(canvas, row, 1, "FurnitureStorageButton", "furniture.storage", "FurnitureStorageRoot", "furniture.storage_title",
                place, font, sprite, knob, shop: false);

        // Hộp giữa 1200×800 (theo restaurant-furniture-shop/storage.jpg): tiêu đề, lưới thẻ 2×2, dòng báo, chân hộp (đã đặt · Trang trí, Coin, Đóng).
        private static T BuildFurniturePopup<T>(RectTransform canvas, RectTransform row, int rowSlot, string openName, string openKey, string rootName, string titleKey,
            PlaceController place, Font font, Sprite sprite, Sprite knob, bool shop) where T : FurniturePopupBase
        {
            var open = RowButton(openName, row, sprite, font, openKey, ButtonColor, rowSlot);

            var (root, box) = PopupFrame(canvas, sprite, rootName, "Box", new Vector2(1200, 800));
            var title = PopupLabel(box, font, "TitleText", titleKey, 54, DarkText, -28, 800, 70);
            title.fontStyle = FontStyle.Bold;

            var cards = new FurnitureCard[4];
            for (var i = 0; i < cards.Length; i++) cards[i] = BuildFurnitureCard(box, i, font, sprite, shop);

            var message = NewText("MessageText", box, font, "", 28, TextAnchor.MiddleCenter, IncidentHintText);
            Place(message.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 100), new Vector2(1100, 60));
            FitText(message, 16, 28);
            var footer = NewText("FooterText", box, font, "", 30, TextAnchor.MiddleLeft, DarkText);
            Place(footer.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(400, 60));
            FitText(footer, 16, 30);
            var coin = NewText("CoinText", box, font, "", 34, TextAnchor.MiddleCenter, DarkText);
            Place(coin.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(765, 30), new Vector2(180, 60));
            FitText(coin, 16, 34);
            var close = LabelButton("CloseButton", box, sprite, font, "furniture.close", GreyButton, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(220, 70));
            // Chia trang (4 thẻ/trang) và chip lọc theo mục chất lượng (ẩn khi không lọc).
            var prev = NewButton("PrevButton", box, sprite, font, "<", ButtonColor, new Vector2(0, 0), new Vector2(450, 30), new Vector2(70, 60));
            var next = NewButton("NextButton", box, sprite, font, ">", ButtonColor, new Vector2(0, 0), new Vector2(685, 30), new Vector2(70, 60));
            var page = NewText("PageText", box, font, "", 32, TextAnchor.MiddleCenter, DarkText);
            Place(page.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(525, 30), new Vector2(150, 60));
            var chip = NewButton("FilterChip", box, sprite, font, "", new Color(0.45f, 0.30f, 0.80f), TopLeft, new Vector2(40, -36), new Vector2(340, 56));
            var chipText = chip.GetComponentInChildren<Text>();
            chipText.fontSize = 28;
            FitText(chipText, 14, 28);
            chip.gameObject.SetActive(false);
            var empty = shop ? null : PopupLabel(box, font, "EmptyText", "furniture.storage_empty", 40, DarkText, -380, 1000, 80);
            root.gameObject.SetActive(false);

            var panel = NewRect(typeof(T).Name, canvas).gameObject.AddComponent<T>();
            var so = new SerializedObject(panel);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.FindProperty("_footerText").objectReferenceValue = footer;
            so.FindProperty("_coinText").objectReferenceValue = coin;
            so.FindProperty("_place").objectReferenceValue = place;
            so.FindProperty("_prevButton").objectReferenceValue = prev;
            so.FindProperty("_nextButton").objectReferenceValue = next;
            so.FindProperty("_pageText").objectReferenceValue = page;
            so.FindProperty("_filterChip").objectReferenceValue = chip;
            so.FindProperty("_filterText").objectReferenceValue = chipText;
            so.FindProperty("_emptyNotice").objectReferenceValue = empty != null ? empty.gameObject : null;
            var cardsProperty = so.FindProperty("_cards");
            cardsProperty.arraySize = cards.Length;
            for (var i = 0; i < cards.Length; i++)
            {
                var item = cardsProperty.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("Root").objectReferenceValue = cards[i].Root;
                item.FindPropertyRelative("Icon").objectReferenceValue = cards[i].Icon;
                item.FindPropertyRelative("Name").objectReferenceValue = cards[i].Name;
                item.FindPropertyRelative("Info").objectReferenceValue = cards[i].Info;
                item.FindPropertyRelative("Cost").objectReferenceValue = cards[i].Cost;
                item.FindPropertyRelative("Primary").objectReferenceValue = cards[i].Primary;
                item.FindPropertyRelative("Secondary").objectReferenceValue = cards[i].Secondary;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        // Thẻ 540×230: hình tạm 120×120 bên trái, tên / "+N điểm · …" / giá, nút ở hàng dưới. Cửa hàng hai nút, Kho một nút.
        private static FurnitureCard BuildFurnitureCard(RectTransform box, int index, Font font, Sprite sprite, bool shop)
        {
            var root = NewRect($"FurnitureCard{index}", box);
            Place(root, TopCenter, TopCenter, new Vector2(index % 2 == 0 ? -285 : 285, -130 - index / 2 * 250), new Vector2(540, 230));
            AddImage(root, sprite, new Color(0.92f, 0.94f, 0.98f), raycast: false);
            var icon = NewRect("Icon_PH_120x120", root);
            Place(icon, TopLeft, TopLeft, new Vector2(20, -20), new Vector2(120, 120));
            var card = new FurnitureCard { Root = root.gameObject, Icon = AddImage(icon, sprite, Color.white, raycast: false) };
            card.Name = NewText("NameText", root, font, "", 38, TextAnchor.MiddleLeft, DarkText);
            Place(card.Name.rectTransform, TopLeft, TopLeft, new Vector2(160, -18), new Vector2(360, 50));
            FitText(card.Name, 20, 38);
            card.Info = NewText("InfoText", root, font, "", 28, TextAnchor.MiddleLeft, SoftText);
            Place(card.Info.rectTransform, TopLeft, TopLeft, new Vector2(160, -70), new Vector2(360, 40));
            FitText(card.Info, 16, 28);
            if (shop)
            {
                card.Cost = NewText("CostText", root, font, "", 32, TextAnchor.MiddleLeft, DarkText);
                Place(card.Cost.rectTransform, TopLeft, TopLeft, new Vector2(160, -112), new Vector2(360, 44));
                FitText(card.Cost, 16, 32);
            }

            card.Primary = LabelButton("PrimaryButton", root, sprite, font, shop ? "furniture.buy_store" : "furniture.place", ButtonColor, TopLeft,
                new Vector2(160, -168), new Vector2(shop ? 170 : 260, 50));
            if (shop)
                card.Secondary = LabelButton("SecondaryButton", root, sprite, font, "furniture.buy_place", AfkGreen, TopLeft, new Vector2(340, -168), new Vector2(170, 50));
            foreach (var button in new[] { card.Primary, card.Secondary })
            {
                if (button == null) continue;
                var text = button.GetComponentInChildren<Text>();
                text.fontSize = 24;
                FitText(text, 14, 24);
            }

            return card;
        }

        private static void SetRefs(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void CreateCamera(Scene scene)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            go.AddComponent<AudioListener>();
        }
    }
}
