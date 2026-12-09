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
        private const float WallHeight = 1.1f;
        private const string TilesFolder = "Assets/_Project/Restaurant/Data/Tiles";

        private static readonly Color WeatherTintColor = new(0.25f, 0.45f, 0.80f, 0.28f);
        private static readonly Color WeatherBadgeBorder = new(0.60f, 0.80f, 1f);
        private static readonly Color WeatherBadgeFill = new(0.12f, 0.25f, 0.50f);
        private static readonly Color Background = new(0.74f, 0.89f, 0.66f);
        private static readonly Color FloorColor = new(1f, 0.93f, 0.78f);
        private static readonly Color FloorEdgeLeftColor = new(0.72f, 0.55f, 0.38f);
        private static readonly Color FloorEdgeRightColor = new(0.62f, 0.46f, 0.31f);
        private static readonly Color PersonSkin = new(1f, 0.87f, 0.72f);
        private static readonly Color WallTop = new(0.68f, 0.84f, 0.74f);
        private static readonly Color Wood = new(0.66f, 0.46f, 0.30f);
        private static readonly Color WoodDark = new(0.52f, 0.34f, 0.22f);
        private static readonly Color TableWood = new(0.83f, 0.66f, 0.42f);
        private static readonly Color Carpet = new(0.78f, 0.35f, 0.33f);
        private static readonly Color CardColor = new(1f, 1f, 1f, 0.95f);
        private static readonly Color BarColor = new(1f, 1f, 1f, 0.78f);
        private static readonly Color DarkText = new(0.20f, 0.22f, 0.30f);
        private static readonly Color StarOn = new(1f, 0.74f, 0.15f);
        private static readonly Color StarOff = new(0.78f, 0.79f, 0.84f);
        private static readonly Color FloatText = new(0.92f, 0.50f, 0.05f);
        private static readonly Color IncidentRed = new(0.90f, 0.25f, 0.25f);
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
        internal static readonly Vector2 AfkPopupSize = new(1100, 700);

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
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
            BuildFloor(world, solid);
            BuildWalls(world, solid);
            BuildGarden(world, solid, knob);
            var furnitureObject = new GameObject("Furniture");
            furnitureObject.transform.SetParent(world, false);
            var furniture = furnitureObject.AddComponent<FurnitureWorldView>();
            var furnitureSo = new SerializedObject(furniture);
            furnitureSo.FindProperty("_sprite").objectReferenceValue = solid;
            furnitureSo.FindProperty("_dishSprite").objectReferenceValue = knob;
            furnitureSo.ApplyModifiedPropertiesWithoutUndo();

            // Mẫu để RestaurantView nhân bản; nằm dưới object tắt nên không hiện. Người đứng thẳng, gốc ở chân.
            var templates = new GameObject("Templates").transform;
            templates.SetParent(world, false);
            var customerTemplate = BuildPerson("CustomerTemplate", templates, 0.42f, sprite, knob);
            BuildStatusBubble(customerTemplate, font, sprite, knob);
            var workerTemplate = BuildPerson("CastWalker_PH_69x119", templates, 0.5f, sprite, knob);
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

            // Bong bóng sự cố nằm trong WorldDrag (kéo từ "!" vẫn dời camera); RestaurantView đặt nó lên trạm của sự cố và bật/tắt.
            var bubble = NewButton("IncidentBubble", drag, knob, font, "!", IncidentRed, Center, Vector2.zero, new Vector2(90, 90));
            ((Image)bubble.targetGraphic).type = Image.Type.Simple;
            var bubbleMark = bubble.GetComponentInChildren<Text>();
            bubbleMark.fontSize = 64;
            bubbleMark.fontStyle = FontStyle.Bold;
            // Chữ nằm bên phải bong bóng: phía trên là thanh HUD, vẽ sau nên che chữ.
            var incidentLabel = NewText("IncidentLabel", (RectTransform)bubble.transform, font, "", 28, TextAnchor.MiddleLeft, DarkText);
            Place(incidentLabel.rectTransform, Center, new Vector2(0f, 0.5f), new Vector2(56, 20), new Vector2(460, 34));
            var incidentHint = NewText("IncidentHint", (RectTransform)bubble.transform, font, "", 26, TextAnchor.MiddleLeft, IncidentHintText);
            Place(incidentHint.rectTransform, Center, new Vector2(0f, 0.5f), new Vector2(56, -18), new Vector2(460, 34));
            // Dấu "nhân vật đang xử lý" phía trên "!" (_PH, thay ảnh qua Inspector); RestaurantView bật khi có nhân vật trong quán.
            var autoMark = NewRect("IncidentAutoBubble_PH_48x48", (RectTransform)bubble.transform);
            Place(autoMark, Center, Center, new Vector2(0f, 66f), new Vector2(48f, 48f));
            var autoImage = autoMark.gameObject.AddComponent<Image>();
            autoImage.sprite = knob;
            autoImage.color = AfkGreen;
            autoImage.raycastTarget = false;
            autoMark.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);

            // Hiệu ứng tạm khi nhân vật trong quán tự xử lý xong sự cố: ParticleSystem dựng sẵn trong scene (_PH), không sinh lúc chạy.
            var autoEffect = new GameObject("IncidentAutoResolve_PH", typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            autoEffect.transform.SetParent(world, false);
            var effectMain = autoEffect.main;
            effectMain.playOnAwake = false;
            effectMain.loop = false;
            effectMain.duration = 0.6f;
            effectMain.startLifetime = 0.6f;
            effectMain.startSpeed = 1.2f;
            effectMain.startSize = 0.15f;
            effectMain.startColor = AfkGreen;
            var effectEmission = autoEffect.emission;
            effectEmission.rateOverTime = 0f;
            effectEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });
            var effectShape = autoEffect.shape;
            effectShape.shapeType = ParticleSystemShapeType.Circle;
            effectShape.radius = 0.2f;
            var effectRenderer = autoEffect.GetComponent<ParticleSystemRenderer>();
            effectRenderer.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Particle.mat");
            effectRenderer.sortingOrder = 50;

            var viewObject = NewRect("RestaurantView", canvas);
            var view = viewObject.gameObject.AddComponent<RestaurantView>();
            var viewSo = new SerializedObject(view);
            viewSo.FindProperty("_actors").objectReferenceValue = actors;
            viewSo.FindProperty("_furniture").objectReferenceValue = furniture;
            viewSo.FindProperty("_camera").objectReferenceValue = camera;
            viewSo.FindProperty("_customerTemplate").objectReferenceValue = customerTemplate;
            viewSo.FindProperty("_workerTemplate").objectReferenceValue = workerTemplate;
            viewSo.FindProperty("_incidentButton").objectReferenceValue = bubble;
            viewSo.FindProperty("_incidentLabel").objectReferenceValue = incidentLabel;
            viewSo.FindProperty("_incidentHint").objectReferenceValue = incidentHint;
            viewSo.FindProperty("_autoMark").objectReferenceValue = autoMark.gameObject;
            viewSo.FindProperty("_autoEffect").objectReferenceValue = autoEffect;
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
            var castPanel = BuildCastPanel(canvas, menu.Cast, font, sprite, knob);
            var upgradePanel = BuildUpgradePanel(canvas, menu.Upgrade, font, sprite, knob);
            var (missionsButton, mailButton) = MissionsPageBuilder.BuildLobbyButtons(lobbyHud, font, knob);
            var missionsPage = MissionsPageBuilder.BuildPage(canvas, missionsButton, font, sprite, knob);
            var mailPage = MailPageBuilder.BuildPage(canvas, mailButton, mailButton.transform.Find("MailDot_PH_28x28").gameObject, font, sprite, knob);
            BuildAfkButton(lobbyHud, font, knob, hud);
            var qualityPopup = BuildQualityPopup(canvas, font, sprite, statsButton);
            var placeController = BuildPlaceController(canvas, lobbyHud, buildRow, menu.Build, world, worldCamera, view, sprite, font, knob);
            BuildHudToggle(canvas, placeController, knob);
            var shopPanel = BuildFurnitureShop(canvas, buildRow, placeController, font, sprite, knob);
            var storagePanel = BuildFurnitureStorage(canvas, buildRow, placeController, font, sprite, knob);

            // Lớp vẽ của Lobby (spec UI hub 5.1), từ dưới lên: quán, HUD Lobby, trang của quán (ở trên), ba panel của thanh, thanh tài nguyên, Menu, thanh dưới, rồi hộp phần thưởng.
            var charactersPanel = CharactersSceneBuilder.BuildPanel(canvas, sprite, font);
            var stagesPanel = StageSelectSceneBuilder.BuildModePanel(canvas, sprite, font);
            var stageMapPanel = StageSelectSceneBuilder.BuildPanel(canvas, sprite, knob, font);
            var gachaPanel = GachaSceneBuilder.BuildPanel(canvas, sprite, font);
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
                upgradePanel, shopPanel, storagePanel, missionsPage, mailPage, qualityPopup, notifyPopup, profilePopup, stageMapPanel.GetComponentInChildren<StageMapView>(true),
                stageMapPanel.GetComponentInChildren<StageInfoPopup>(true), stageMapPanel.GetComponentInChildren<StoryPlaceholderPopup>(true),
                stageMapPanel.GetComponentInChildren<TeamSelectPopup>(true), gachaPanel.GetComponentInChildren<GachaHistoryPopup>(true),
            });
            var stageMap = stageMapPanel.GetComponentInChildren<StageMapView>(true);
            StageSelectSceneBuilder.WireModePanel(stagesPanel, hub, stageMap);
            var hubSo = new SerializedObject(hub);
            hubSo.FindProperty("_stageMap").objectReferenceValue = stageMap;
            hubSo.ApplyModifiedPropertiesWithoutUndo();

            // Hộp Thu AFK dựng sau thanh và có Canvas con (OverBar) nên vẽ đè lên thanh.
            var afkPopup = BuildAfkPopup(canvas, font, sprite);
            CharactersSceneBuilder.BuildLevelUpPopup(canvas, sprite, font);
            viewSo.FindProperty("_afkPopup").objectReferenceValue = afkPopup;
            viewSo.ApplyModifiedPropertiesWithoutUndo();
            MissionsPageBuilder.WireTargets(missionsPage, hub, upgradePanel, afkPopup, profilePopup);
            NavBarBuilder.WireNotify(notifyView, hub, notifyPopup, missionsPage, mailPage);

            // Danh sách Menu và lớp chặn chạm ngoài phải nằm trên mọi nút khác của LobbyHud.
            menu.Root.SetAsLastSibling();
            WireBuildHud(canvas, lobbyHud, placeController);

            EditorSceneManager.SaveScene(scene, scenePath);
            if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
        }

        // Sàn hình bình hành đáy ngang (spec Thiết kế lại quán 5.5): một mặt liền `FloorSurface_PH_<w>x<h>` phủ Size×Size cùng hai mép dày FloorEdge (trước, trái),
        // dựng từ UISprite (hình có sẵn) bằng IsoShapes.Face trục (W,0) và (−Shear,−H); lưu trong scene, thay Sprite ở Inspector được. Tên px tính 128 px/đơn vị.
        private const float FloorEdge = 0.17f;
        private const float LeftWallHeight = 0.8f;
        private const float PxPerUnit = 128f;

        // Mặt phẳng trong thế giới dùng UISprite (hình có sẵn của Unity, không thêm file ảnh). shortcut: texture 32 px nên mép mềm/góc bo khi phóng to; thay Sprite ở Inspector bằng hình thật khi có art.
        internal static Sprite SolidSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        private static int Px(float units) => Mathf.RoundToInt(units * PxPerUnit);

        private static void BuildFloor(Transform world, Sprite sprite)
        {
            var cAxis = GridMath.CAxis;
            var rAxis = GridMath.RAxis;
            var size = FurnitureLayout.Size;
            var top = GridMath.CellToWorld(0f, 0f);
            IsoShapes.Face(world, $"FloorSurface_PH_{Px(size * (GridMath.CellWidth + GridMath.Shear))}x{Px(size * GridMath.CellHeight)}", sprite, top, cAxis * size, rAxis * size, FloorColor, -1000);
            // Mép: mặt đứng dưới cạnh trước (chữ nhật) và cạnh trái (xiên), tối hơn sàn.
            var down = new Vector2(0f, -FloorEdge);
            IsoShapes.Face(world, "FloorEdgeFront_PH", sprite, GridMath.CellToWorld(0f, size) + down, cAxis * size, -down, FloorEdgeRightColor, -1001);
            IsoShapes.Face(world, "FloorEdgeLeft_PH", sprite, top + down, rAxis * size, -down, FloorEdgeLeftColor, -1001);
            // Tile_BuildGrid của lưới Tilemap cũ: cất vào _Old (luật designer 2026-11-21); scene không còn Grid/Tilemap isometric.
            ArchiveOldTiles();

            // Lưới ô của chế độ Xây dựng (_PH): mỗi ô là một IsoShapes.Face nhỏ hơn ô 8% nên chừa khe sáng thành đường lưới; lưu trong scene, PlaceController bật/tắt.
            var gridRoot = new GameObject($"BuildGrid_PH_{size}x{size}").transform;
            gridRoot.SetParent(world, false);
            var gridColor = new Color(0.35f, 0.22f, 0.08f, 0.32f);
            for (var c = 0; c < size; c++)
            for (var r = 0; r < size; r++)
                IsoShapes.Face(gridRoot, "BuildCell_PH", sprite, GridMath.CellToWorld(c + 0.04f, r + 0.04f), cAxis * 0.92f, rAxis * 0.92f, gridColor, -999);
            gridRoot.gameObject.SetActive(false);
        }

        private static void ArchiveOldTiles()
        {
            if (!AssetDatabase.IsValidFolder($"{TilesFolder}/_Old")) AssetDatabase.CreateFolder(TilesFolder, "_Old");
            foreach (var name in new[] { "Tile_BuildGrid", "Tile_FloorA", "Tile_FloorB" })
                if (AssetDatabase.LoadMainAssetAtPath($"{TilesFolder}/{name}.asset") != null)
                    AssetDatabase.MoveAsset($"{TilesFolder}/{name}.asset", $"{TilesFolder}/_Old/{name}.asset");
        }

        // Tường sau (chữ nhật dọc cạnh trên, có cửa kính), tường trái thấp (bình hành dọc cạnh trái) và cửa trên tường trái; vẽ sau sàn, trước món.
        private static void BuildWalls(Transform world, Sprite sprite)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(world, false);
            var cAxis = GridMath.CAxis;
            var rAxis = GridMath.RAxis;
            var size = FurnitureLayout.Size;
            var top = GridMath.CellToWorld(0f, 0f);
            IsoShapes.Face(walls, "WallBack", sprite, top, cAxis * size, new Vector2(0f, WallHeight), WallTop, -5);
            IsoShapes.Face(walls, "WallLeft", sprite, top, rAxis * size, new Vector2(0f, LeftWallHeight), new Color(WallTop.r * 0.78f, WallTop.g * 0.78f, WallTop.b * 0.78f), -5);
            // Cửa kính trên tường sau: ô cửa rộng 3,5 cao 0,8, nâng 0,18 khỏi chân tường.
            IsoShapes.Face(walls, $"WallGlass_PH_{Px(3.5f)}x{Px(0.8f)}", sprite, GridMath.CellToWorld(3.5f, 0f) + new Vector2(0f, 0.18f), cAxis * 3.5f, new Vector2(0f, 0.8f), new Color(0.72f, 0.90f, 0.96f), -4);
            // Cửa nằm trên tường trái, r từ 5 đến 6,5; thảm trước cửa trên sàn.
            IsoShapes.Face(walls, "Door", sprite, GridMath.CellToWorld(0f, 5f), rAxis * 1.5f, new Vector2(0f, 0.7f), WoodDark, -4);
            IsoShapes.Face(walls, "DoorMat", sprite, GridMath.CellToWorld(0f, 5f), cAxis * 1.2f, rAxis * 1.5f, Carpet, -900);
        }

        // Khu ngoài trời kiểu ảnh garden, chỉ để nhìn: nền xanh (camera), cây, bụi, hàng rào, luống vườn, lối đi. Mọi thứ là object `<Tên>_PH_<w>x<h>` (px tính 128 px/đơn vị),
        // thay Sprite/màu ở Inspector được; chỉ hình có sẵn của Unity (Knob tròn, UISprite chữ nhật). Toạ độ thế giới; số thứ tự vẽ theo y như người.
        private static void BuildGarden(Transform world, Sprite sprite, Sprite knob)
        {
            var garden = new GameObject("Garden").transform;
            garden.SetParent(world, false);
            var dark = new Color(0.30f, 0.55f, 0.35f);
            var light = new Color(0.40f, 0.66f, 0.42f);
            // 8 cây: hàng sau tường, hai bên trái, một bên phải; sau đó 4 bông hoa trên luống phía trước.
            var trees = new (float X, float Y, float Size, Color Color)[]
            {
                (-2.6f, 1.5f, 1.5f, dark), (0.6f, 1.6f, 1.3f, light), (3.4f, 1.5f, 1.6f, dark), (6.2f, 1.6f, 1.3f, light), (9.0f, 1.5f, 1.5f, dark),
                (-3.5f, -0.8f, 1.4f, light), (-3.9f, -3.5f, 1.3f, dark), (11.0f, -1.2f, 1.5f, dark),
                (-0.1f, -5.85f, 0.6f, new Color(0.95f, 0.65f, 0.80f)), (1.2f, -5.85f, 0.6f, new Color(0.75f, 0.60f, 0.90f)),
                (5.0f, -5.85f, 0.6f, new Color(0.55f, 0.65f, 0.95f)), (6.4f, -5.85f, 0.6f, new Color(0.95f, 0.65f, 0.80f)),
            };
            for (var i = 0; i < trees.Length; i++)
            {
                var (x, y, size, color) = trees[i];
                var order = Mathf.RoundToInt(-y * 40f);
                var kind = i < 8 ? "Tree" : "Flower";
                Piece(garden, $"{kind}Shadow{i}_PH_{Px(size)}x{Px(size / 3f)}", knob, new Color(0f, 0f, 0f, 0.18f), new Vector3(x + 0.08f, y - size * 0.45f), new Vector2(size, size / 3f), -900);
                if (size >= 1f) Piece(garden, $"Trunk{i}_PH_{Px(size * 0.14f)}x{Px(size * 0.45f)}", sprite, WoodDark, new Vector3(x, y - size * 0.3f), new Vector2(size * 0.14f, size * 0.45f), order);
                Piece(garden, $"{kind}{i}_PH_{Px(size)}x{Px(size)}", knob, color, new Vector3(x, y), new Vector2(size, size), order + 1);
            }

            void Rect(string name, Sprite shape, Color color, float x, float y, float w, float h, int order) =>
                Piece(garden, $"{name}_PH_{Px(w)}x{Px(h)}", shape, color, new Vector3(x, y), new Vector2(w, h), order);

            // Bụi cẩm tú cầu bên phải sàn, luống đất và lối đi phía trước, lối nhỏ trước cửa.
            var bushColors = new[] { new Color(0.55f, 0.65f, 0.95f), new Color(0.80f, 0.62f, 0.92f), new Color(0.95f, 0.65f, 0.80f) };
            var bushes = new[] { (10.2f, -1.9f), (9.7f, -3.5f), (9.4f, -5.0f) };
            for (var i = 0; i < bushes.Length; i++)
                Rect($"Bush{i}", knob, bushColors[i], bushes[i].Item1, bushes[i].Item2, 0.9f, 0.9f, Mathf.RoundToInt(-bushes[i].Item2 * 40f));
            Rect("GardenBedLeft", sprite, new Color(0.80f, 0.58f, 0.38f), 0.55f, -5.95f, 2.4f, 0.6f, -950);
            Rect("GardenBedRight", sprite, new Color(0.80f, 0.58f, 0.38f), 5.7f, -5.95f, 2.4f, 0.6f, -950);
            Rect("Path", sprite, new Color(0.93f, 0.85f, 0.62f), 3.2f, -6.0f, 1.3f, 1.8f, -950);
            Rect("DoorPath", sprite, new Color(0.93f, 0.85f, 0.62f), -2.3f, -3.3f, 1.6f, 0.7f, -950);
            // Hàng rào trắng phía trước: hai thanh ngang và cột đều nhau.
            Rect("FenceRailTop", sprite, Color.white, 3.4f, -7.15f, 11.5f, 0.09f, -940);
            Rect("FenceRailBottom", sprite, Color.white, 3.4f, -7.4f, 11.5f, 0.09f, -940);
            for (var i = 0; i < 8; i++) Rect($"FencePost{i}", sprite, Color.white, -2.2f + i * 1.6f, -7.3f, 0.1f, 0.5f, -939);
        }

        // SpriteRenderer có kích thước theo đơn vị thế giới (hình có sẵn, co bằng localScale).
        private static SpriteRenderer Piece(Transform parent, string name, Sprite sprite, Color color, Vector3 position, Vector2 size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var bounds = sprite.bounds.size;
            go.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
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

        // Người (spec 5.6): gốc ở chân; Shadow cố định, Figure (thân + đầu) nhún và nghiêng quanh chân khi đi. `size` = bề rộng (đơn vị thế giới).
        private static Transform BuildPerson(string name, Transform parent, float size, Sprite sprite, Sprite knob)
        {
            var root = new GameObject(name, typeof(SortingGroup)).transform;
            root.SetParent(parent, false);
            Piece(root, "Shadow", knob, new Color(0f, 0f, 0f, 0.25f), new Vector3(0f, 0.02f), new Vector2(size, size / 3f), 0);
            var figure = new GameObject("Figure").transform;
            figure.SetParent(root, false);
            Piece(figure, "Body", sprite, Color.white, new Vector3(0f, size * 0.55f), new Vector2(size * 0.8f, size), 1);
            Piece(figure, "Head", knob, PersonSkin, new Vector3(0f, size * 1.35f), new Vector2(size * 0.75f, size * 0.75f), 2);
            return root;
        }

        // Bóng trạng thái trên đầu khách: "..." khi chờ món, đồng xu khi chờ trả tiền; RestaurantView bật đúng một trong hai.
        private static void BuildStatusBubble(Transform customer, Font font, Sprite sprite, Sprite knob)
        {
            var bubble = Piece(customer, "StatusBubble_PH_64x44", sprite, new Color(1f, 1f, 1f, 0.95f), new Vector3(0f, 0.95f), new Vector2(0.5f, 0.34f), 5).transform;
            // Chữ/xu là con của bóng nên co theo bóng: đặt kích thước thật bằng cách bù lại tỉ lệ.
            var dots = NewWorldText("FoodDots", bubble, font, TextAnchor.MiddleCenter, 0.02f, DarkText, Vector3.zero, 6);
            dots.text = "...";
            dots.fontStyle = FontStyle.Bold;
            dots.transform.localScale = new Vector3(1f / bubble.localScale.x, 1f / bubble.localScale.y, 1f);
            dots.gameObject.SetActive(false);
            var coin = Piece(bubble, "PayCoin", knob, Gold, Vector3.zero, new Vector2(0.2f, 0.2f), 6);
            coin.transform.localScale = new Vector3(0.2f / knob.bounds.size.x / bubble.localScale.x, 0.2f / knob.bounds.size.y / bubble.localScale.y, 1f);
            coin.gameObject.SetActive(false);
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

            // Thanh báo lỗi lưu khi thu AFK, ngay dưới thanh chất lượng; RestaurantHud bật 6 giây rồi tắt.
            var messageRoot = NewRect("AfkMessage", lobbyHud);
            Place(messageRoot, TopLeft, TopLeft, new Vector2(180, -186), new Vector2(460, 56));
            AddImage(messageRoot, sprite, BarColor, raycast: false);
            var messageText = NewText("AfkMessageText", messageRoot, font, "", 30, TextAnchor.MiddleCenter, IncidentHintText);
            Stretch(messageText.rectTransform);
            messageRoot.gameObject.SetActive(false);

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
            so.FindProperty("_afkMessageRoot").objectReferenceValue = messageRoot.gameObject;
            so.FindProperty("_afkMessageText").objectReferenceValue = messageText;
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

        // Nút thứ hai của cột phải; RestaurantHud ẩn/hiện theo Coin AFK đang chờ.
        private static void BuildAfkButton(RectTransform column, Font font, Sprite knob, RestaurantHud hud)
        {
            var button = NewButton("AfkButton", column, knob, font, "Thu AFK", AfkGreen, TopRightAnchor, ColumnPos(1), ColumnSize);
            ((Image)button.targetGraphic).type = Image.Type.Simple;
            var text = button.GetComponentInChildren<Text>();
            text.fontSize = 22;
            // Số Coin dài (5 chữ số trở lên) phải co lại cho vừa vòng tròn.
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 12;
            text.resizeTextMaxSize = 22;
            // Chừa lề trong vòng tròn để chữ co lại thay vì tràn ra ngoài.
            text.rectTransform.offsetMin = new Vector2(16, 0);
            text.rectTransform.offsetMax = new Vector2(-16, 0);

            var so = new SerializedObject(hud);
            so.FindProperty("_afkButton").objectReferenceValue = button;
            so.FindProperty("_afkText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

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

        // Popup Thu AFK (spec 5.4): vắng bao lâu, Coin chờ, chất lượng, hệ số, Coin nhận, mẹo, Thu thập / Để sau.
        private static AfkPopup BuildAfkPopup(RectTransform canvas, Font font, Sprite sprite)
        {
            var (root, box) = PopupFrame(canvas, sprite, "AfkPopupRoot", "AfkPopupBox", AfkPopupSize);
            var title = PopupLabel(box, font, "TitleText", "restaurant.afk_title", 54, DarkText, -30, 800, 70);
            title.fontStyle = FontStyle.Bold;
            var summary = PopupLine(box, font, "SummaryText", "", 36, DarkText, -125, 960, 260);
            summary.alignment = TextAnchor.UpperLeft;
            var tip = PopupLine(box, font, "TipText", "", 30, SoftText, -395, 1000, 50);
            var full = PopupLine(box, font, "FullText", "", 34, FullText, -450, 1000, 48);
            var message = PopupLine(box, font, "MessageText", "", 30, IncidentHintText, -505, 1000, 48);
            var collect = LabelButton("CollectButton", box, sprite, font, "restaurant.collect", AfkGreen, BottomCenter, new Vector2(-200, 40), new Vector2(340, 100));
            var later = NewButton("LaterButton", box, sprite, font, UiText.Get("restaurant.later"), GreyButton, BottomCenter, new Vector2(200, 40), new Vector2(340, 100));
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var popup = NewRect("AfkPopup", canvas).gameObject.AddComponent<AfkPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_summaryText").objectReferenceValue = summary;
            so.FindProperty("_tipText").objectReferenceValue = tip;
            so.FindProperty("_fullText").objectReferenceValue = full;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.FindProperty("_collectButton").objectReferenceValue = collect;
            so.FindProperty("_laterButton").objectReferenceValue = later;
            so.FindProperty("_laterLabel").objectReferenceValue = later.GetComponentInChildren<Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        // Trang Chất lượng (spec 5.4), mở bằng thanh sao ở HUD: Chuyên cần với 7 ô ngày, dòng hôm nay, Xử lý sự cố, hệ số AFK. Giữ nền sáng của màn quán.
        private static QualityPopup BuildQualityPopup(RectTransform canvas, Font font, Sprite sprite, Button open)
        {
            const int days = 7;
            var (root, box) = PageFrame(canvas, "QualityPopupRoot", "QualityPopupBox", Color.white);
            var title = PopupLabel(box, font, "TitleText", "restaurant.quality_title", 54, DarkText, -28, 800, 70);
            title.fontStyle = FontStyle.Bold;
            var headline = PopupLine(box, font, "HeadlineText", "", 40, DarkText, -100, 1100, 56);
            var attendance = PopupLine(box, font, "AttendanceText", "", 38, DarkText, -170, 1100, 56);

            // Ô ngày: nền xám và lớp vàng Filled ngang chồng lên, như sao ở HUD.
            var fills = new Image[days];
            var labels = new Text[days];
            for (var i = 0; i < days; i++)
            {
                var cell = NewRect($"DayCell{i}", box);
                Place(cell, TopCenter, TopCenter, new Vector2((i - 3) * 160, -240), new Vector2(140, 44));
                AddImage(cell, sprite, StarOff, raycast: false);
                var fillRect = NewRect("Fill", cell);
                Stretch(fillRect);
                fills[i] = AddImage(fillRect, sprite, StarOn, raycast: false);
                fills[i].type = Image.Type.Filled;
                fills[i].fillMethod = Image.FillMethod.Horizontal;
                fills[i].fillAmount = 0f;
                labels[i] = NewText($"DayLabel{i}", box, font, "", 24, TextAnchor.MiddleCenter, SoftText);
                Place(labels[i].rectTransform, TopCenter, TopCenter, new Vector2((i - 3) * 160, -290), new Vector2(150, 34));
            }

            var today = PopupLine(box, font, "TodayText", "", 30, SoftText, -335, 1100, 44);
            var incident = PopupLine(box, font, "IncidentText", "", 38, DarkText, -405, 1100, 56);
            var breakdown = PopupLine(box, font, "BreakdownText", "", 32, SoftText, -465, 1100, 44);
            var decor = PopupLine(box, font, "DecorText", "", 38, DarkText, -540, 1100, 56);
            var factor = PopupLine(box, font, "FactorText", "", 38, DarkText, -610, 1100, 56);
            var close = BackButton(box, font, sprite);
            root.gameObject.SetActive(false);

            var popup = NewRect("QualityPopup", canvas).gameObject.AddComponent<QualityPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_headlineText").objectReferenceValue = headline;
            so.FindProperty("_attendanceText").objectReferenceValue = attendance;
            SetRefs(so.FindProperty("_dayFills"), fills);
            SetRefs(so.FindProperty("_dayLabels"), labels);
            so.FindProperty("_todayText").objectReferenceValue = today;
            so.FindProperty("_incidentText").objectReferenceValue = incident;
            so.FindProperty("_decorText").objectReferenceValue = decor;
            so.FindProperty("_breakdownText").objectReferenceValue = breakdown;
            so.FindProperty("_factorText").objectReferenceValue = factor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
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
            so.FindProperty("_grid").objectReferenceValue = world.Find("BuildGrid_PH_10x10").gameObject;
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

        private static (RectTransform Root, Button Build, Button Cast, Button Upgrade) BuildMenu(RectTransform lobbyHud, RectTransform world, Font font, Sprite sprite, Sprite knob)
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

            var listHeight = MenuItemSize.y * 3 + MenuItemGap * 2;
            var list = NewRect("MenuList_PH_300x312", world);
            list.SetSiblingIndex(1);
            Place(list, TopRightAnchor, TopRightAnchor, new Vector2(-(ColumnEdge + ColumnSize.x + ColumnGap), -(ColumnEdge + AlertsSize.y + ColumnGap)), new Vector2(MenuItemSize.x, listHeight));
            var items = new Button[3];
            var specs = new[] { ("BuildButton", "furniture.build"), ("CastButton", "cast.button"), ("UpgradeButton", "restaurant.upgrade") };
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = LabelButton(specs[i].Item1, list, sprite, font, specs[i].Item2, ButtonColor, TopRightAnchor, new Vector2(0, -i * (MenuItemSize.y + MenuItemGap)), MenuItemSize);
                var text = items[i].GetComponentInChildren<Text>();
                text.fontSize = 36;
                FitText(text, 20, 36);
            }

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
            return (root, items[0], items[1], items[2]);
        }

        // Nút Ẩn/Hiện HUD (spec 1e, UI đợt 2): trên-phải, ngay trái Alerts cách ColumnGap. Nằm ngoài LobbyHud và các root bị ẩn; PlaceController bật/tắt cả HUD bằng cơ chế _hud của Xây dựng.
        private static void BuildHudToggle(RectTransform canvas, PlaceController place, Sprite knob)
        {
            var rect = NewRect("HudToggleButton_PH_90x90", canvas);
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
            var roots = new[] { lobbyHud, canvas.Find("ResourceBar_PH_700x76"), canvas.Find("NavBar_PH_1920x120"), canvas.Find("NotifyBtn_PH_110x100") };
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
            Place(footer.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 30), new Vector2(520, 60));
            FitText(footer, 16, 30);
            var coin = NewText("CoinText", box, font, "", 34, TextAnchor.MiddleCenter, DarkText);
            Place(coin.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(600, 30), new Vector2(300, 60));
            FitText(coin, 16, 34);
            var close = LabelButton("CloseButton", box, sprite, font, "furniture.close", GreyButton, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(220, 70));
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
