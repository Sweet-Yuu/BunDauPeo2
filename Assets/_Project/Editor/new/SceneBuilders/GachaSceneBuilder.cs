using System;
using BunDauPeo.Characters;
using BunDauPeo.Gacha;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng scene Gacha bằng code. Mọi hình là Image với sprite dựng sẵn (cộng bộ cutscene user cung cấp), chữ là Text của uGUI
    // (docs dự án thắng skill ui-ugui, vốn khuyên TextMeshPro: font TMP mặc định có thể thiếu dấu tiếng Việt).
    internal static class GachaSceneBuilder
    {
        private const string CutsceneDir = "Assets/_Project/Gacha/Prefabs/new/Cutscenes/";
        private const string CharacterCatalogPath = "Assets/_Project/Characters/Data/new/CharacterCatalog.asset";

        private static readonly Color Background = new(0.10f, 0.11f, 0.15f);
        private static readonly Color Panel = new(0.18f, 0.20f, 0.27f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color GreyButton = new(0.45f, 0.47f, 0.55f);
        private static readonly Color Warning = new(1f, 0.55f, 0.45f);
        private static readonly Color BannerColor = new(0.28f, 0.31f, 0.43f);

        internal static readonly Vector2 HistoryBoxSize = new(1200, 800);
        internal static readonly Vector2 RevealPanelSize = new(1200, 1000);
        internal const float TotalFrameHeight = 960f;
        internal const float TotalButtonMargin = 24f;
        internal const float TotalButtonHeight = 90f;
        internal const float HistoryRowHeight = 48f;

        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 BottomCenter = new(0.5f, 0);
        private static readonly Vector2 BottomRight = new(1, 0);
        private static readonly Vector2 TopCenter = new(0.5f, 1);

        // Panel Gacha của Lobby (spec UI hub 5.4): kín màn, nền đặc chặn bấm, lúc đầu tắt. Gọi sau NewScene của RestaurantSceneBuilder (L-002).
        public static RectTransform BuildPanel(RectTransform canvas, Sprite sprite, Font font)
        {
            var banner = AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(ProjectSetup.BannerPath);
            var characters = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(CharacterCatalogPath);
            var commonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CutsceneDir + "CommonSummon.prefab");
            var legendaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CutsceneDir + "LegendarySummon.prefab");
            if (banner == null || characters == null || commonPrefab == null || legendaryPrefab == null)
                throw new InvalidOperationException("Gacha scene inputs are missing (banner, character catalog or cutscene prefabs); run ProjectSetup after copying the cutscene assets.");

            var panel = NewRect("GachaPanel_PH_1920x1080", canvas);
            Stretch(panel);
            AddImage(panel, sprite, Background, raycast: true);

            // Trang roll (G1): banner kín panel (kể cả phần dưới thanh, spec UI hub 5.4); khối tên/Gem ở hai góc trên và nút quay
            // ở góc dưới phải (trên vạch 120 px của thanh dưới) nằm trên banner. Banner là ô giữ chỗ cho tới khi có ảnh.
            var art = NewRect("GachaBanner_PH_1920x1080", panel);
            Stretch(art);
            AddImage(art, sprite, BannerColor, raycast: false);
            var bannerPanel = NewRect("BannerPanel", panel);
            Place(bannerPanel, TopLeft, TopLeft, new Vector2(40, -30), new Vector2(760, 150));
            AddImage(bannerPanel, sprite, Panel, raycast: false);
            var bannerName = NewText("BannerNameText", bannerPanel, font, banner.DisplayName, 48, TextAnchor.MiddleLeft, Color.white);
            Place(bannerName.rectTransform, TopLeft, TopLeft, new Vector2(30, -10), new Vector2(700, 70));
            var pity = NewText("PityText", bannerPanel, font, "", 32, TextAnchor.MiddleLeft, Color.white);
            Place(pity.rectTransform, TopLeft, TopLeft, new Vector2(30, -85), new Vector2(700, 50));
            var message = NewText("MessageText", panel, font, "", 32, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.4f));
            Place(message.rectTransform, BottomRight, BottomRight, new Vector2(-40, 420), new Vector2(560, 50));

            var single = NewButton("SingleButton", panel, sprite, font, GachaViewText.PullLabel(1, banner.SingleCost), ButtonColor,
                BottomRight, new Vector2(-360, 140), new Vector2(300, 160));
            // "Còn 1 lượt miễn phí hôm nay" ngay trên nút Quay ×1; GachaView bật khi còn lượt (spec đợt 3 8.4).
            var freeLeft = NewText("FreeLeftText_PH_300x50", panel, font, "", 24, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            Place(freeLeft.rectTransform, BottomRight, BottomRight, new Vector2(-360, 310), new Vector2(300, 50));
            freeLeft.gameObject.SetActive(false);
            var ten = NewButton("TenButton", panel, sprite, font, GachaViewText.PullLabel(10, banner.TenCost), ButtonColor,
                BottomRight, new Vector2(-40, 140), new Vector2(300, 160));
            var history = NewButton("HistoryButton", panel, sprite, font, UiText.Get("gacha.history"), GreyButton,
                BottomRight, new Vector2(-40, 320), new Vector2(300, 80));
            Localize(history.GetComponentInChildren<Text>(), "gacha.history");

            // Reveal: hai cutscene (prefab của user) và thẻ nhân vật. Ẩn mặc định; GachaRevealView bật khi quay.
            var revealRoot = NewRect("RevealRoot", panel);
            Stretch(revealRoot);
            AddImage(revealRoot, sprite, Background, raycast: true);
            var common = InstantiateCutscene(commonPrefab, revealRoot);
            var legendary = InstantiateCutscene(legendaryPrefab, revealRoot);
            var revealPanel = NewRect("RevealPanel", revealRoot);
            Place(revealPanel, Center, Center, Vector2.zero, RevealPanelSize);
            AddImage(revealPanel, sprite, Panel, raycast: false);
            // Thẻ xếp dọc, mọi thứ canh giữa panel: ảnh trên, tên, sao dưới (lề trên = lề dưới = 80).
            var portrait = NewRect("Portrait", revealPanel);
            Place(portrait, TopCenter, TopCenter, new Vector2(0, -80), new Vector2(660, 660));
            var portraitImage = AddImage(portrait, sprite, Color.white, raycast: false);
            var revealName = NewText("NameText", revealPanel, font, "", 64, TextAnchor.MiddleCenter, Color.white);
            Place(revealName.rectTransform, TopCenter, TopCenter, new Vector2(0, -755), new Vector2(1000, 90));
            var revealStars = NewText("StarsText", revealPanel, font, "", 48, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.4f));
            Place(revealStars.rectTransform, TopCenter, TopCenter, new Vector2(0, -850), new Vector2(1000, 70));
            var flash = NewRect("Flash", revealRoot);
            Stretch(flash);
            var flashImage = AddImage(flash, sprite, new Color(1f, 1f, 1f, 0f), raycast: false);
            var revealView = revealRoot.gameObject.AddComponent<GachaRevealView>();
            var revealSo = new SerializedObject(revealView);
            revealSo.FindProperty("_root").objectReferenceValue = revealRoot.gameObject;
            revealSo.FindProperty("_commonAnimator").objectReferenceValue = common.GetComponent<Animator>();
            revealSo.FindProperty("_legendaryAnimator").objectReferenceValue = legendary.GetComponent<Animator>();
            revealSo.FindProperty("_revealPanel").objectReferenceValue = revealPanel.gameObject;
            revealSo.FindProperty("_flash").objectReferenceValue = flashImage;
            revealSo.FindProperty("_portrait").objectReferenceValue = portraitImage;
            revealSo.FindProperty("_nameText").objectReferenceValue = revealName;
            revealSo.FindProperty("_starsText").objectReferenceValue = revealStars;
            revealSo.ApplyModifiedPropertiesWithoutUndo();
            common.SetActive(false);
            legendary.SetActive(false);
            revealRoot.gameObject.SetActive(false);

            // Trang tổng: lưới 5 cột (10 icon thành 5 trên + 5 dưới), icon mẫu ẩn để GachaTotalView nhân bản.
            // Mọi thứ nằm trong khung 1920×TotalFrameHeight, canh giữa toàn màn vì thanh dưới ẩn lúc quay (FitWidthScale co khung theo cả bề ngang lẫn chiều cao): khung kết quả neo trên,
            // cảnh báo và hai nút neo đáy khung, nên không chồng nhau và không tràn xuống thanh ở mọi tỉ lệ.
            var totalRoot = NewRect("TotalRoot", panel);
            Stretch(totalRoot);
            AddImage(totalRoot, sprite, Background, raycast: true);
            var totalFrame = CharactersSceneBuilder.FitFrame(totalRoot, "TotalFrame", TotalFrameHeight, centerVertically: true, reserveBar: false);
            var totalPanel = NewRect("TotalPanel", totalFrame);
            Place(totalPanel, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(1500, 740));
            AddImage(totalPanel, sprite, Panel, raycast: false);
            var totalTitle = NewLabel("TitleText", totalPanel, font, "gacha.total_title", 54, TextAnchor.MiddleLeft, Color.white);
            Place(totalTitle.rectTransform, TopLeft, TopLeft, new Vector2(60, -22), new Vector2(900, 80));
            var grid = NewRect("Grid", totalPanel);
            Place(grid, TopCenter, TopCenter, new Vector2(0, -115), new Vector2(1286, 534));
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(230, 250);
            layout.spacing = new Vector2(34, 34);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.UpperCenter;
            var icon = NewRect("IconTemplate", grid);
            AddImage(icon, sprite, Color.white, raycast: false);
            var iconPortrait = NewRect("Portrait", icon);
            Place(iconPortrait, TopCenter, TopCenter, new Vector2(0, -14), new Vector2(184, 162));
            AddImage(iconPortrait, sprite, Color.white, raycast: false);
            var iconLabel = NewRect("Label", icon);
            Place(iconLabel, BottomCenter, BottomCenter, new Vector2(0, 8), new Vector2(220, 62));
            AddText(iconLabel, font, "", 28, TextAnchor.MiddleCenter, Color.white);
            icon.gameObject.SetActive(false);
            // Cảnh báo thiếu Gem ngay trên hàng nút; hai nút neo đáy khung, cách đáy TotalButtonMargin (Huỷ trái, Quay tiếp phải: user chốt 2026-12-04).
            var totalWarning = NewText("TotalWarningText", totalFrame, font, "", 34, TextAnchor.MiddleCenter, Warning);
            Place(totalWarning.rectTransform, BottomCenter, BottomCenter, new Vector2(0, TotalButtonMargin + TotalButtonHeight + 14), new Vector2(900, 50));
            var cancel = NewButton("TotalCancelButton", totalFrame, sprite, font, UiText.Get("common.cancel"), GreyButton, BottomCenter, new Vector2(-250, TotalButtonMargin), new Vector2(420, TotalButtonHeight));
            Localize(cancel.GetComponentInChildren<Text>(), "common.cancel");
            var pullAgain = NewButton("TotalPullAgainButton", totalFrame, sprite, font, UiText.Get("gacha.roll_again"), ButtonColor, BottomCenter, new Vector2(250, TotalButtonMargin), new Vector2(420, TotalButtonHeight));
            var totalView = totalRoot.gameObject.AddComponent<GachaTotalView>();
            var totalSo = new SerializedObject(totalView);
            totalSo.FindProperty("_root").objectReferenceValue = totalRoot.gameObject;
            totalSo.FindProperty("_grid").objectReferenceValue = grid;
            totalSo.FindProperty("_iconTemplate").objectReferenceValue = icon.gameObject;
            totalSo.FindProperty("_cancelButton").objectReferenceValue = cancel;
            totalSo.FindProperty("_pullAgainButton").objectReferenceValue = pullAgain;
            totalSo.FindProperty("_pullAgainLabel").objectReferenceValue = pullAgain.GetComponentInChildren<Text>();
            totalSo.FindProperty("_warningText").objectReferenceValue = totalWarning;
            totalSo.ApplyModifiedPropertiesWithoutUndo();
            totalRoot.gameObject.SetActive(false);

            // Nút Bỏ qua: đặt trên reveal để bấm được; GachaView bật tắt theo luật của GachaRevealSequence.
            // Góc trên phải, xa hai nút quay ở góc dưới phải (G4).
            var skip = NewButton("SkipButton", panel, sprite, font, UiText.Get("gacha.skip"), GreyButton, TopRight, new Vector2(-40, -40), new Vector2(300, 90));
            Localize(skip.GetComponentInChildren<Text>(), "gacha.skip");
            skip.gameObject.SetActive(false);

            // Hộp lịch sử (spec UI hub B 5.7): nền mờ kín màn vẽ trên thanh, hộp giữa màn; 10 dòng/trang, nút trang ◀ ▶.
            var historyRoot = NewRect("HistoryPopup", panel);
            Stretch(historyRoot);
            AddImage(historyRoot, sprite, new Color(0f, 0f, 0f, 0.55f), raycast: true);
            NavBarBuilder.OverBar(historyRoot);
            var historyBox = NewRect("GachaHistoryBox_PH_1200x800", historyRoot);
            Place(historyBox, Center, Center, Vector2.zero, HistoryBoxSize);
            AddImage(historyBox, sprite, Panel, raycast: false);
            // Viền sáng để hộp tối thấy rõ trên nền mờ (user chốt 2026-11-12).
            var historyBorder = historyBox.gameObject.AddComponent<Outline>();
            historyBorder.effectColor = new Color(0.85f, 0.88f, 1f, 0.95f);
            historyBorder.effectDistance = new Vector2(4f, -4f);
            var historyTitle = NewLabel("TitleText", historyBox, font, "gacha.history_title", 48, TextAnchor.MiddleCenter, Color.white);
            Place(historyTitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -25), new Vector2(1000, 70));
            // Mười dòng cố định (HistoryRow_PH_1100x48): giờ | rarity (màu rarity) | tên; GachaHistoryPopup đổ trang vào.
            var rowViews = new (GameObject Root, Text Time, Text Rarity, Text Name)[GachaHistoryPages.PageSize];
            for (var i = 0; i < rowViews.Length; i++)
            {
                var row = NewRect("HistoryRow_PH_1100x48", historyBox);
                Place(row, TopCenter, TopCenter, new Vector2(0, -100 - i * HistoryRowHeight), new Vector2(1100, HistoryRowHeight));
                AddImage(row, sprite, i % 2 == 0 ? new Color(1f, 1f, 1f, 0.06f) : new Color(1f, 1f, 1f, 0f), raycast: false);
                var time = NewText("TimeText", row, font, "", 28, TextAnchor.MiddleLeft, Color.white);
                Place(time.rectTransform, TopLeft, TopLeft, new Vector2(30, 0), new Vector2(380, HistoryRowHeight));
                var rarity = NewText("RarityText", row, font, "", 28, TextAnchor.MiddleCenter, Color.white);
                Place(rarity.rectTransform, TopLeft, TopLeft, new Vector2(430, 0), new Vector2(120, HistoryRowHeight));
                var name = NewText("NameText", row, font, "", 28, TextAnchor.MiddleLeft, Color.white);
                Place(name.rectTransform, TopLeft, TopLeft, new Vector2(580, 0), new Vector2(500, HistoryRowHeight));
                rowViews[i] = (row.gameObject, time, rarity, name);
            }

            var historyEmpty = NewText("EmptyText", historyBox, font, "", 32, TextAnchor.MiddleCenter, Color.white);
            Place(historyEmpty.rectTransform, TopCenter, TopCenter, new Vector2(0, -300), new Vector2(1000, 80));
            var prev = NewButton("HistoryPrevButton_PH_90x60", historyBox, sprite, font, "<", GreyButton, BottomCenter, new Vector2(-200, 140), new Vector2(90, 60));
            var next = NewButton("HistoryNextButton_PH_90x60", historyBox, sprite, font, ">", GreyButton, BottomCenter, new Vector2(200, 140), new Vector2(90, 60));
            var pageText = NewText("PageText", historyBox, font, "", 32, TextAnchor.MiddleCenter, Color.white);
            Place(pageText.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 140), new Vector2(260, 60));
            var close = GachaSceneBuilder.LabelButton("CloseButton", historyBox, sprite, font, "common.close", GreyButton, BottomCenter, new Vector2(0, 25), new Vector2(300, 100));
            var historyPopup = historyRoot.gameObject.AddComponent<GachaHistoryPopup>();
            var historySo = new SerializedObject(historyPopup);
            historySo.FindProperty("_root").objectReferenceValue = historyRoot.gameObject;
            var rowsProp = historySo.FindProperty("_rows");
            rowsProp.arraySize = rowViews.Length;
            for (var i = 0; i < rowViews.Length; i++)
            {
                var element = rowsProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Root").objectReferenceValue = rowViews[i].Root;
                element.FindPropertyRelative("Time").objectReferenceValue = rowViews[i].Time;
                element.FindPropertyRelative("Rarity").objectReferenceValue = rowViews[i].Rarity;
                element.FindPropertyRelative("Name").objectReferenceValue = rowViews[i].Name;
            }

            historySo.FindProperty("_emptyText").objectReferenceValue = historyEmpty;
            historySo.FindProperty("_pageText").objectReferenceValue = pageText;
            historySo.FindProperty("_prevButton").objectReferenceValue = prev;
            historySo.FindProperty("_nextButton").objectReferenceValue = next;
            historySo.FindProperty("_closeButton").objectReferenceValue = close;
            historySo.ApplyModifiedPropertiesWithoutUndo();
            historyRoot.gameObject.SetActive(false);

            var viewObject = NewRect("GachaView", panel);
            var view = viewObject.gameObject.AddComponent<GachaView>();
            var so = new SerializedObject(view);
            so.FindProperty("_banner").objectReferenceValue = banner;
            so.FindProperty("_characters").objectReferenceValue = characters;
            so.FindProperty("_bannerNameText").objectReferenceValue = bannerName;
            so.FindProperty("_pityText").objectReferenceValue = pity;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.FindProperty("_singleButton").objectReferenceValue = single;
            so.FindProperty("_freeLeftText").objectReferenceValue = freeLeft;
            so.FindProperty("_tenButton").objectReferenceValue = ten;
            so.FindProperty("_skipButton").objectReferenceValue = skip;
            so.FindProperty("_historyButton").objectReferenceValue = history;
            so.FindProperty("_revealView").objectReferenceValue = revealView;
            so.FindProperty("_totalView").objectReferenceValue = totalView;
            so.FindProperty("_historyPopup").objectReferenceValue = historyPopup;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
            return panel;
        }

        // Trang kín màn (spec UI hub 5.5): root nền đặc phủ 1920×1080 do người gọi dựng; hộp nội dung chỉ phủ phần trên thanh
        // (offsetMin.y = BarHeight), nên con neo theo mép trên/dưới của hộp không lọt xuống dải 0–120.
        internal static RectTransform PageBox(RectTransform root, string name)
        {
            var box = NewRect(name, root);
            Stretch(box);
            box.offsetMin = new Vector2(0, HubNav.BarHeight);
            return box;
        }

        // Nút Quay lại của trang: góc trên-trái, nhãn hub.back, giữ tên cũ (CloseButton, CancelButton).
        internal static Button BackButton(string name, RectTransform box, Sprite sprite, Font font) =>
            GachaSceneBuilder.LabelButton(name, box, sprite, font, "hub.back", GreyButton, TopLeft, new Vector2(30, -25), new Vector2(200, 80));

        internal static void CreateCamera(Scene scene)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            SceneManager.MoveGameObjectToScene(go, scene);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            // Thiếu AudioListener thì Play báo cảnh báo mỗi lần nạp scene.
            go.AddComponent<AudioListener>();
        }

        internal static void CreateEventSystem(Scene scene)
        {
            // Project chỉ dùng Input System (activeInputHandler: 1); StandaloneInputModule sẽ không nhận chuột/chạm.
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            SceneManager.MoveGameObjectToScene(go, scene);
        }

        internal static RectTransform CreateCanvas(Scene scene)
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(go, scene);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        // Prefab của user trải đầy reveal; Animator nằm ở object gốc của prefab.
        private static GameObject InstantiateCutscene(GameObject prefab, RectTransform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Stretch((RectTransform)go.transform);
            return go;
        }

        // Danh sách cuộn dùng chung (L-045): chạm/kéo bất kỳ đâu trong khung đều cuộn được, và lăn chuột cuộn (bản itch.io chạy trên máy tính).
        // ScrollRect chỉ nhận kéo và lăn khi điểm chạm trúng một Graphic bên dưới nó; hàng nền không raycast thì chỉ nút trong hàng mới "bắt" được kéo.
        // Nên khung có một Image gần trong suốt raycast; alpha 0 hẳn thì Canvas bỏ qua nó khi raycast, và tick lăn của Input System rất nhỏ nên nâng độ nhạy.
        internal const float ScrollSensitivity = 40f;

        internal static void ConfigureScroll(ScrollRect scroll)
        {
            var image = scroll.GetComponent<Image>();
            if (image == null) image = scroll.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.004f);
            image.raycastTarget = true;
            image.canvasRenderer.cullTransparentMesh = false;
            scroll.scrollSensitivity = ScrollSensitivity;
        }

        // Nút có nhãn đa ngữ: nhãn con "Label" mang LocalizedText. Nút mà view ghi chữ lúc chạy thì dùng NewButton.
        internal static Button LabelButton(string name, RectTransform parent, Sprite sprite, Font font, string key, Color color,
            Vector2 anchor, Vector2 position, Vector2 size) =>
            Localized(NewButton(name, parent, sprite, font, UiText.Get(key), color, anchor, position, size), key);

        internal static Button Localized(Button button, string key)
        {
            button.GetComponentInChildren<Text>().gameObject.AddComponent<LocalizedText>().SetKey(key);
            return button;
        }

        internal static Button NewButton(string name, RectTransform parent, Sprite sprite, Font font, string text, Color color,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent);
            Place(rect, anchor, anchor, position, size);
            var image = AddImage(rect, sprite, color, raycast: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var labelRect = NewRect("Label", rect);
            Stretch(labelRect);
            AddText(labelRect, font, text, 36, TextAnchor.MiddleCenter, Color.white);
            return button;
        }

        // Hàng ô thưởng: nhãn 200 px bên trái, ô 96×96 cách RewardGap, số 28 px dưới ô. Vị trí là góc trên trái của hàng.
        internal static RewardRow BuildRewardRow(RectTransform parent, string name, Font font, Vector2 anchor, Vector2 position)
        {
            var root = NewRect(name, parent);
            Place(root, anchor, TopLeft, position, Vector2.zero);
            var label = NewText("Label", root, font, "", 32, TextAnchor.MiddleLeft, Color.white);
            Place(label.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(RewardLabelWidth, RewardCell));
            var cells = new Image[RewardRow.MaxCells];
            var amounts = new Text[RewardRow.MaxCells];
            for (var i = 0; i < RewardRow.MaxCells; i++)
            {
                var rect = NewRect($"Cell{i}", root);
                Place(rect, TopLeft, TopLeft, Vector2.zero, new Vector2(RewardCell, RewardCell));
                cells[i] = AddImage(rect, null, Color.white, raycast: false);
                amounts[i] = NewText("Amount", rect, font, "", 24, TextAnchor.UpperCenter, Color.white);
                // Một dòng: ô chỉ cao 40 cho chữ, ngắt dòng thì mất nửa sau ("Material").
                amounts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                Place(amounts[i].rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(RewardCell, 40));
            }
            LayoutRewardRow(root);
            var row = root.gameObject.AddComponent<RewardRow>();
            var so = new SerializedObject(row);
            so.FindProperty("_label").objectReferenceValue = label;
            Fill(so.FindProperty("_cells"), cells);
            Fill(so.FindProperty("_amounts"), amounts);
            so.ApplyModifiedPropertiesWithoutUndo();
            return row;
        }

        private const float RewardCell = 96, RewardLabelWidth = 200;
        // Khoảng giữa hai ô: đủ cho hai số dài nhất cạnh nhau ("1000 Material", "10 EXP Potion", VI "10 Thuốc EXP") không đè (user chốt 2026-12-17: giãn ô).
        internal const float RewardGap = 64;

        // Đặt ô theo RewardGap; chạy lại được trên hàng đã có trong scene.
        internal static void LayoutRewardRow(RectTransform root)
        {
            var pitch = RewardCell + RewardGap;
            root.sizeDelta = new Vector2(RewardLabelWidth + RewardRow.MaxCells * pitch, RewardCell + 44);
            for (var i = 0; i < RewardRow.MaxCells; i++)
            {
                var cell = (RectTransform)root.Find($"Cell{i}");
                cell.anchoredPosition = new Vector2(RewardLabelWidth + i * pitch, 0);
                var amount = (RectTransform)cell.Find("Amount");
                amount.sizeDelta = new Vector2(pitch, amount.sizeDelta.y);
            }
        }

        private static void Fill(SerializedProperty array, UnityEngine.Object[] items)
        {
            array.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        internal static Text NewText(string name, RectTransform parent, Font font, string text, int size, TextAnchor align, Color color) =>
            AddText(NewRect(name, parent), font, text, size, align, color);

        internal static Text AddText(RectTransform rect, Font font, string text, int size, TextAnchor align, Color color)
        {
            var t = rect.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        // Nhãn cố định: chữ lấy từ UiText và gắn LocalizedText để scene đổi chữ theo ngôn ngữ. Chữ view ghi lúc chạy dùng NewText.
        internal static Text NewLabel(string name, RectTransform parent, Font font, string key, int size, TextAnchor align, Color color) =>
            Localize(NewText(name, parent, font, UiText.Get(key), size, align, color), key);

        internal static Text AddLabel(RectTransform rect, Font font, string key, int size, TextAnchor align, Color color) =>
            Localize(AddText(rect, font, UiText.Get(key), size, align, color), key);

        private static Text Localize(Text text, string key)
        {
            text.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return text;
        }

        internal static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        internal static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        // Đặt anchor và pivot trùng nhau trước, rồi mới đặt vị trí và kích thước.
        internal static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // Cột cao theo cha: neo ngang tại anchorX, kéo giãn dọc, chừa `top` ở trên và `bottom` ở dưới (pivot trên, nên x/top là vị trí mép trên).
        internal static void PlaceTall(RectTransform rect, float anchorX, float x, float width, float top, float bottom)
        {
            rect.anchorMin = new Vector2(anchorX, 0);
            rect.anchorMax = new Vector2(anchorX, 1);
            rect.pivot = new Vector2(anchorX, 1);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, -(top + bottom));
        }

        internal static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
