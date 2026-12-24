using System;
using System.Linq;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng màn Kho đồ (spec Item 9): prefab thẻ UI/Prefabs/new/Inventory/ItemCard_PH_150x170, prefab Resources/new/InventoryPanel (popup 1500x860, 5 tab,
    // lưới cuộn, khung thông tin, đếm trần), bỏ nút Kho đồ khỏi Menu hub, thêm icon Kho đồ vào cột nút phải màn quán, chuyển prefab Kho đồ cũ vào old/.
    // Chạy lại được; ghi đè chỉnh tay trong hai prefab của Kho đồ. Gọi: unity run . -- -executeMethod BunDauPeo.EditorTools.InventoryPrefabBuilder.Build
    public static class InventoryPrefabBuilder
    {
        public const string CardFolder = "Assets/_Project/UI/Prefabs/new/Inventory";
        public const string CardPath = CardFolder + "/ItemCard_PH_150x170.prefab";
        public const string PanelPath = "Assets/_Project/UI/Resources/new/InventoryPanel.prefab";
        public const string MenuPanelPath = "Assets/_Project/UI/Prefabs/new/Restaurant/TopBar/MenuPanel_PH_1920x1080.prefab";
        public const string EntryButtonName = "InventoryButton_PH_110x110";
        public const string EyeToggleName = "HudEyeToggleBtn_PH_90x90";
        private const float ColumnGap = 20f;

        private static readonly Color Dim = new(0f, 0f, 0f, 0.6f);
        private static readonly Color Cream = new(0.957f, 0.937f, 0.894f, 1f);
        private static readonly Color Orange = new(0.79f, 0.54f, 0.23f, 1f);
        private static readonly Color Line = new(0.847f, 0.804f, 0.722f, 1f);
        private static readonly Color Ink = new(0.2f, 0.2f, 0.2f, 1f);
        private static readonly Color White = Color.white;
        private static readonly Color Selected = new(0.88f, 0.48f, 0f, 1f);
        private static readonly Color Warning = new(0.85f, 0.2f, 0.2f, 1f);

        private static readonly Vector2 TopLeft = new(0f, 1f);
        private static readonly Vector2 TopRight = new(1f, 1f);
        private static readonly Vector2 Center = new(0.5f, 0.5f);

        // Gốc của popup trong canvas 1920x1080 (toạ độ ảnh mô phỏng): 210,110.
        private static readonly Vector2 PopupOrigin = new(210f, 110f);

        private static readonly string[] TabKeys =
        {
            "inventory.tab_all", "inventory.tab_ingredient", "inventory.tab_upgrade", "inventory.tab_fragment", "inventory.tab_other",
        };

        public static void Build()
        {
            EnsureLocalization();
            ProjectSetup.EnsureFolderPath(CardFolder);
            var font = UiFont.Load();
            var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            BuildCard(font, uiSprite, knob);
            AssetDatabase.SaveAssets();
            BuildPanel(font, uiSprite, knob);
            RemoveMenuButton();
            PatchRestaurantScene();
            PatchBattleResultLayout();
            PatchMailPagePrefab();
            MoveOldToOldFolder();
            AssetDatabase.SaveAssets();
        }

        private static void EnsureLocalization()
        {
            // Chữ Kho đồ (spec Item 9.3), Hộp quà (6.3) và màn kết quả (8.3). Chỉ thêm khi chưa có: chữ user đã sửa được giữ (L-047).
            var rows = new (string Key, string Vi, string En)[]
            {
                ("inventory.title", "Kho đồ", "Inventory"),
                ("inventory.tab_all", "Tất cả", "All"),
                ("inventory.tab_ingredient", "Nguyên liệu", "Ingredients"),
                ("inventory.tab_upgrade", "Nâng cấp", "Upgrade"),
                ("inventory.tab_fragment", "Mảnh", "Fragments"),
                ("inventory.tab_other", "Khác", "Other"),
                ("inventory.tag_ingredient", "nguyên liệu", "ingredient"),
                ("inventory.tag_key", "quan trọng", "key item"),
                ("inventory.group_0", "Nguyên liệu farm", "Farm ingredient"),
                ("inventory.group_1", "Nguyên liệu hiếm", "Rare ingredient"),
                ("inventory.group_2", "Món ăn", "Dish"),
                ("inventory.group_3", "Bản thiết kế", "Blueprint"),
                ("inventory.group_4", "NL thăng cấp", "Ascension material"),
                ("inventory.group_5", "Vé quét", "Sweep ticket"),
                ("inventory.group_6", "Mảnh nhân vật", "Character fragment"),
                ("inventory.group_unknown", "Chưa rõ", "Unknown"),
                ("inventory.rule_cap", "tính trần kho", "counts toward the cap"),
                ("inventory.rule_nocap", "không tính trần kho", "not counted in the cap"),
                ("inventory.have", "Có:", "Owned:"),
                ("inventory.empty", "Chưa có vật phẩm", "No items yet"),
                ("inventory.cap", "Nguyên liệu {0}/{1}", "Ingredients {0}/{1}"),
                ("inventory.full_line", "Kho đầy: farm ngừng thu, thưởng mới vào Hộp quà", "Inventory full: farms stop collecting, new rewards go to the Gift box"),
                ("mail.overflow_title", "Kho đầy: thưởng còn giữ", "Inventory full: rewards held"),
                ("mail.overflow_body", "Phần thưởng vượt trần kho được giữ ở đây. Nhận khi kho còn chỗ; phần chưa vào được ở lại thư.",
                    "Rewards over the inventory cap are held here. Claim when there is room; what does not fit stays in the mail."),
                ("mail.overflow_source", "Nguồn: {0}", "From: {0}"),
                ("mail.overflow_claim", "Nhận", "Claim"),
                ("mail.source_stage", "Ải {0}", "Stage {0}"),
                ("mail.source_mission", "Nhiệm vụ", "Mission"),
                ("mail.source_gift", "Quà sự kiện", "Event gift"),
                ("mail.source_gacha", "Quay thưởng", "Summon"),
                ("mail.source_dev", "Nút DEV", "DEV button"),
                ("mail.reward_got", "Đã nhận: {0}", "Got: {0}"),
                ("mail.reward_left", "Còn {0} vật phẩm trong thư", "{0} items still in the mail"),
                ("mail.reward_full", "Kho đầy: chưa nhận được vật phẩm nào", "Inventory full: nothing could be claimed"),
                ("mail.gift_overflow", "{0} vật phẩm vào Hộp quà vì kho đầy", "{0} items went to the Gift box because the inventory is full"),
                ("combat.items_line", "Vật phẩm: {0}", "Items: {0}"),
                ("combat.items_overflow", "{0} vật phẩm vào Hộp quà vì kho đầy", "{0} items went to the Gift box because the inventory is full"),
            };
            foreach (var (key, vi, en) in rows) ProjectSetup.AddTextRow("UI", key, vi, en);
            RemoveDottedKeys();
        }

        // Khoá UI chỉ có một dấu chấm (LocalizationTablesTests.UiKeys_FollowFormat): bản dựng đầu dùng khoá ba đoạn, xoá để bảng sạch.
        private static void RemoveDottedKeys()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            var stale = collection.SharedData.Entries
                .Select(e => e.Key)
                .Where(k => System.Text.RegularExpressions.Regex.IsMatch(k, @"^(inventory\.(tab|tag|group|rule)|mail\.overflow|mail\.source)\.")).ToList();
            foreach (var key in stale)
                collection.RemoveEntry(key);
        }

        // Thẻ Item (spec 9.2): ItemCard_PH_150x170. Hộp chọn nằm sau nền thẻ nên thẻ chọn có viền cam.
        private static void BuildCard(Font font, Sprite uiSprite, Sprite knob)
        {
            var root = new GameObject("ItemCard_PH_150x170", typeof(RectTransform));
            try
            {
                ((RectTransform)root.transform).sizeDelta = new Vector2(150, 170);
                var selected = Img("ItemCardSelected_PH_156x176", root.transform, uiSprite, Selected, Center, Center, Vector2.zero, new Vector2(156, 176), false);
                var back = Img("ItemCardBack_PH_150x170", root.transform, uiSprite, White, Center, Center, Vector2.zero, new Vector2(150, 170), true);
                var tagBack = Img("ItemTag_PH_84x24", root.transform, uiSprite, Color.gray, TopLeft, TopLeft, new Vector2(4, -4), new Vector2(84, 24), false);
                var tag = Txt("TagText", tagBack.transform, font, 13, White, Center, Vector2.zero, new Vector2(84, 24), TextAnchor.MiddleCenter);
                var icon = Img("ItemIcon_PH_84x84", root.transform, knob, White, Center, Center, new Vector2(0, 14), new Vector2(84, 84), false);
                icon.preserveAspect = true;
                var name = Txt("Name", root.transform, font, 17, Ink, Center, new Vector2(0, -44), new Vector2(142, 34), TextAnchor.MiddleCenter);
                name.resizeTextForBestFit = true;
                name.resizeTextMinSize = 12;
                name.resizeTextMaxSize = 17;
                var count = Txt("Count", root.transform, font, 20, Ink, Center, new Vector2(-6, -72), new Vector2(138, 22), TextAnchor.MiddleRight);
                count.fontStyle = FontStyle.Bold;

                var button = root.AddComponent<Button>();
                button.targetGraphic = back;
                button.transition = Selectable.Transition.None;
                var view = root.AddComponent<ItemCardView>();
                var so = new SerializedObject(view);
                Set(so, "_button", button);
                Set(so, "_icon", icon);
                Set(so, "_name", name);
                Set(so, "_count", count);
                Set(so, "_tagBack", tagBack);
                Set(so, "_tag", tag);
                Set(so, "_selected", selected.gameObject);
                so.ApplyModifiedPropertiesWithoutUndo();

                UiArt.Apply(root.GetComponentsInChildren<Image>(true));
                PrefabUtility.SaveAsPrefabAsset(root, CardPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildPanel(Font font, Sprite uiSprite, Sprite knob)
        {
            var root = new GameObject("InventoryPanel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = InventoryOverlay.SortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1f;

                var view = root.AddComponent<InventoryPanelView>();
                var content = Rect("InventoryContent", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var dimRect = Rect("InventoryDim", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var dimImage = dimRect.gameObject.AddComponent<Image>();
                dimImage.color = Dim;
                dimImage.raycastTarget = true;
                var dimButton = dimRect.gameObject.AddComponent<Button>();
                dimButton.targetGraphic = dimImage;

                // Popup: viền cam + nền kem; mọi con đặt theo toạ độ ảnh mô phỏng (canvas 1920x1080) trừ gốc popup.
                var popup = Img("InventoryPopup_PH_1500x860", content, uiSprite, Cream, Center, Center, Vector2.zero, new Vector2(1500, 860), true);
                popup.type = Image.Type.Sliced;
                var head = Img("InventoryHead_PH_1494x70", popup.transform, uiSprite, Orange, TopLeft, TopLeft, At(213, 113), new Vector2(1494, 70), false);
                var title = Txt("InventoryTitle", head.transform, font, 44, White, Center, Vector2.zero, new Vector2(1494, 70), TextAnchor.MiddleCenter);
                title.fontStyle = FontStyle.Bold;
                Localize(title, "inventory.title");

                var tabs = new Button[5];
                var tabLabels = new Text[5];
                var tabBacks = new Image[5];
                for (var i = 0; i < 5; i++)
                {
                    var back = Img("InventoryTab_PH_180x56", popup.transform, uiSprite, White, TopLeft, TopLeft, At(250 + i * 196, 205), new Vector2(180, 56), true);
                    var label = Txt("Label", back.transform, font, 28, Orange, Center, Vector2.zero, new Vector2(180, 56), TextAnchor.MiddleCenter);
                    label.fontStyle = FontStyle.Bold;
                    Localize(label, TabKeys[i]);
                    var button = back.gameObject.AddComponent<Button>();
                    button.targetGraphic = back;
                    button.transition = Selectable.Transition.None;
                    tabs[i] = button;
                    tabLabels[i] = label;
                    tabBacks[i] = back;
                }

                // Lưới cuộn 6 cột: nền viewport phải bắt chạm (L-045) để vuốt ở khe giữa các thẻ vẫn cuộn.
                var viewport = Rect("GridViewport", popup.transform, TopLeft, TopLeft, At(250, 290), new Vector2(980, 570));
                viewport.pivot = TopLeft;
                var viewportImage = viewport.gameObject.AddComponent<Image>();
                viewportImage.color = new Color(1f, 1f, 1f, 0f);
                viewportImage.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                var grid = Rect("GridContent", viewport, TopLeft, TopRight, Vector2.zero, Vector2.zero);
                grid.pivot = new Vector2(0.5f, 1f);
                var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
                layout.cellSize = new Vector2(150, 170);
                layout.spacing = new Vector2(16, 16);
                layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                layout.constraintCount = InventoryListing.GridColumns;
                layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
                layout.childAlignment = TextAnchor.UpperLeft;
                var fitter = grid.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = grid;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 40f;

                var empty = Txt("EmptyText", popup.transform, font, 30, new Color(0.53f, 0.53f, 0.53f, 1f), TopLeft, At(250, 420), new Vector2(1000, 60), TextAnchor.MiddleCenter);
                Localize(empty, "inventory.empty");

                var info = Img("ItemInfo_PH_420x640", popup.transform, uiSprite, White, TopLeft, TopLeft, At(1260, 205), new Vector2(420, 640), true);
                info.color = White;
                var infoIcon = Img("ItemInfoIcon_PH_200x200", info.transform, knob, White, TopLeft, TopLeft, new Vector2(110, -20), new Vector2(200, 200), false);
                infoIcon.preserveAspect = true;
                var infoName = Txt("InfoName", info.transform, font, 32, Ink, TopLeft, new Vector2(20, -230), new Vector2(380, 50), TextAnchor.MiddleCenter);
                infoName.fontStyle = FontStyle.Bold;
                var infoGroup = Txt("InfoGroup", info.transform, font, 22, new Color(0.35f, 0.55f, 0.3f, 1f), TopLeft, new Vector2(20, -282), new Vector2(380, 34), TextAnchor.MiddleCenter);
                infoGroup.resizeTextForBestFit = true;
                infoGroup.resizeTextMinSize = 12;
                infoGroup.resizeTextMaxSize = 22;
                var infoDesc = Txt("InfoDesc", info.transform, font, 24, Ink, TopLeft, new Vector2(20, -330), new Vector2(380, 150), TextAnchor.UpperLeft);
                var infoHave = Txt("InfoHave", info.transform, font, 26, Ink, TopLeft, new Vector2(20, -500), new Vector2(380, 40), TextAnchor.MiddleLeft);
                infoHave.fontStyle = FontStyle.Bold;
                var infoSource = Txt("InfoSource", info.transform, font, 24, Ink, TopLeft, new Vector2(20, -548), new Vector2(380, 80), TextAnchor.UpperLeft);

                var cap = Img("CapCounter_PH_420x56", popup.transform, uiSprite, White, TopLeft, TopLeft, At(250, 880), new Vector2(420, 56), false);
                var capText = Txt("CapText", cap.transform, font, 26, Ink, Center, Vector2.zero, new Vector2(400, 56), TextAnchor.MiddleLeft);
                capText.fontStyle = FontStyle.Bold;
                var full = Txt("FullLine", popup.transform, font, 22, Warning, TopLeft, At(690, 880), new Vector2(560, 56), TextAnchor.MiddleLeft);
                Localize(full, "inventory.full_line");

                var closeBack = Img("CloseButton_PH_300x80", popup.transform, uiSprite, White, TopLeft, TopLeft, At(1380, 870), new Vector2(300, 80), true);
                var closeLabel = Txt("Label", closeBack.transform, font, 32, Orange, Center, Vector2.zero, new Vector2(300, 80), TextAnchor.MiddleCenter);
                closeLabel.fontStyle = FontStyle.Bold;
                Localize(closeLabel, "common.close");
                var close = closeBack.gameObject.AddComponent<Button>();
                close.targetGraphic = closeBack;

                var card = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath)?.GetComponent<ItemCardView>()
                           ?? throw new InvalidOperationException($"Missing {CardPath}.");

                var so = new SerializedObject(view);
                Set(so, "_content", content.gameObject);
                Set(so, "_dimButton", dimButton);
                Set(so, "_closeButton", close);
                SetArray(so, "_tabs", tabs);
                SetArray(so, "_tabLabels", tabLabels);
                SetArray(so, "_tabBacks", tabBacks);
                Set(so, "_scroll", scroll);
                Set(so, "_grid", grid);
                Set(so, "_cardTemplate", card);
                Set(so, "_emptyText", empty.gameObject);
                Set(so, "_info", info.gameObject);
                Set(so, "_infoIcon", infoIcon);
                Set(so, "_infoName", infoName);
                Set(so, "_infoGroup", infoGroup);
                Set(so, "_infoDesc", infoDesc);
                Set(so, "_infoHave", infoHave);
                Set(so, "_infoSource", infoSource);
                Set(so, "_capText", capText);
                Set(so, "_fullLine", full.gameObject);
                so.ApplyModifiedPropertiesWithoutUndo();

                content.gameObject.SetActive(false);
                UiArt.Apply(root.GetComponentsInChildren<Image>(true));
                PrefabUtility.SaveAsPrefabAsset(root, PanelPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Toạ độ ảnh mô phỏng (gốc trên-trái canvas) → vị trí trong popup (gốc trên-trái popup).
        private static Vector2 At(float x, float y) => new(x - PopupOrigin.x, -(y - PopupOrigin.y));

        // Menu hub không còn nút Kho đồ (user chốt 2026-12-23): gỡ nút khỏi prefab, dồn Ngôn ngữ xuống chỗ trống.
        private static void RemoveMenuButton()
        {
            var contents = PrefabUtility.LoadPrefabContents(MenuPanelPath);
            try
            {
                var frame = contents.transform.Find("MenuFrameOuter/MenuFrame") ?? contents.transform.Find("MenuFrame")
                            ?? throw new InvalidOperationException("MenuFrame not found.");
                var inventory = frame.Find("MenuInventoryBtn_PH_700x100");
                if (inventory == null) return;
                UnityEngine.Object.DestroyImmediate(inventory.gameObject);
                ((RectTransform)frame.Find("MenuLanguageBtn_PH_700x100")).anchoredPosition = new Vector2(0, 260);
                PrefabUtility.SaveAsPrefabAsset(contents, MenuPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // Hàm vá scene chạy lại được (L-079): thêm icon Kho đồ vào LobbyHud nếu chưa có, rồi xếp chỗ; không dựng lại scene.
        public static void PatchRestaurantScene()
        {
            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var hud = (RectTransform)all.Single(t => t.name == "LobbyHud");
            var dirty = false;
            // Nút do builder này dựng: dựng lại mỗi lần để nhãn/kích thước theo bản mới nhất.
            var existing = all.FirstOrDefault(t => t.name == EntryButtonName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
                all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            }

            {
                var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                RestaurantSceneBuilder.BuildInventoryButton(hud, UiFont.Load(), sprite, knob);
                all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                dirty = true;
            }

            dirty |= PlaceInColumn((RectTransform)all.Single(t => t.name == EntryButtonName),
                all.FirstOrDefault(t => t.name == "MenuButton") as RectTransform, all.FirstOrDefault(t => t.name == EyeToggleName) as RectTransform);
            if (!dirty) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Scene đã chỉnh tay: nút mắt Ẩn/Hiện HUD nằm ngay dưới Menu (đúng chỗ slot 1 của spec). Icon thẳng hàng với Menu và xuống dưới nút mắt một khoảng cách cột, không chồng nhau.
        private static bool PlaceInColumn(RectTransform button, RectTransform menu, RectTransform eye)
        {
            var target = button.anchoredPosition;
            if (menu != null) target.x = menu.anchoredPosition.x;
            if (eye != null && eye.anchorMax == button.anchorMax)
            {
                var eyeTop = eye.anchoredPosition.y + eye.rect.height * (1f - eye.pivot.y);
                var eyeBottom = eye.anchoredPosition.y - eye.rect.height * eye.pivot.y;
                var buttonTop = target.y + button.rect.height * (1f - button.pivot.y);
                var buttonBottom = target.y - button.rect.height * button.pivot.y;
                var overlapsEye = buttonBottom < eyeTop && buttonTop > eyeBottom && Mathf.Abs(target.x - eye.anchoredPosition.x) < button.rect.width;
                if (overlapsEye) target.y = eyeBottom - ColumnGap - button.rect.height * (1f - button.pivot.y);
            }

            if (target == button.anchoredPosition) return false;
            button.anchoredPosition = target;
            return true;
        }

        // Hộp quà là prefab riêng (tách khỏi scene bằng RestaurantHierarchy): nhãn "Attachments" cỡ vừa khung. Chạy lại được.
        private static void PatchMailPagePrefab()
        {
            const string path = "Assets/_Project/UI/Prefabs/new/Restaurant/Panels/MailPage.prefab";
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var label = contents.GetComponentsInChildren<Text>(true).First(t => t.name == "AttachText");
                if (!label.resizeTextForBestFit && label.fontSize == MailPageBuilder.AttachLabelSize) return;
                MailPageBuilder.FitAttachLabel(label);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // Màn kết quả thắng thêm dòng Item (RewardText) và dòng vượt trần (MessageText): dời hàng ô thưởng lên, canh giữa dòng thông báo. Vá tại chỗ, chạy lại được (L-079).
        private static void PatchBattleResultLayout()
        {
            var scene = EditorSceneManager.OpenScene(ProjectSetup.BattleScenePath, OpenSceneMode.Single);
            var box = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == "ResultBox");
            var changed = false;
            void Move(string name, Vector2 position, Vector2? size = null)
            {
                var rect = (RectTransform)box.Find(name);
                if (rect.anchoredPosition == position && (size == null || rect.sizeDelta == size)) return;
                rect.anchoredPosition = position;
                if (size != null) rect.sizeDelta = size.Value;
                changed = true;
            }

            Move("Banner", new Vector2(0, 290));
            Move("RewardRow", new Vector2(-340, 170));
            Move("RewardText", new Vector2(0, 22), new Vector2(1280, 44));
            Move("MessageText", new Vector2(0, -195), new Vector2(1280, 50));
            var message = box.Find("MessageText").GetComponent<Text>();
            if (message.alignment != TextAnchor.MiddleCenter)
            {
                message.alignment = TextAnchor.MiddleCenter;
                changed = true;
            }

            if (!changed) return;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // Panel cũ (Coin/Gem/Thể lực) và ba prefab Item_* không dùng nữa (D-025): vào old/ kèm .meta.
        private static void MoveOldToOldFolder()
        {
            Move("Assets/_Project/UI/Scripts/new/Inventory/InventoryItemView.cs", "Assets/_Project/UI/Scripts/old/Inventory");
            Move("Assets/_Project/UI/Scripts/new/Inventory/InventoryItemKind.cs", "Assets/_Project/UI/Scripts/old/Inventory");
            foreach (var name in new[] { "Item_Coin", "Item_Gem", "Item_Stamina" })
                Move($"Assets/_Project/UI/Prefabs/new/Items/{name}.prefab", "Assets/_Project/UI/Prefabs/old/Items");
        }

        private static void Move(string path, string folder)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) == null) return;
            ProjectSetup.EnsureFolderPath(folder);
            var error = AssetDatabase.MoveAsset(path, $"{folder}/{System.IO.Path.GetFileName(path)}");
            if (error != "") throw new InvalidOperationException(error);
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin == anchorMax ? anchorMin : Center;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool raycast)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            rect.pivot = pivot;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static Text Txt(string name, Transform parent, Font font, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align)
        {
            var rect = Rect(name, parent, anchor, anchor, position, box);
            rect.pivot = anchor == Center ? Center : TopLeft;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        private static void Localize(Text text, string key)
        {
            text.gameObject.AddComponent<LocalizedText>().SetKey(key);
            text.text = UiText.Get(key);
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            var p = so.FindProperty(property) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no {property}");
            p.objectReferenceValue = value;
        }

        private static void SetArray<T>(SerializedObject so, string property, T[] values) where T : UnityEngine.Object
        {
            var p = so.FindProperty(property) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no {property}");
            p.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
