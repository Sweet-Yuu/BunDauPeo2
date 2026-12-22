using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Thanh dưới 6 ô, Menu và dòng "Sắp có" của Lobby (spec UI hub 5.3, 5.6). Dựng vào canvas của Restaurant.unity;
    // hình đều là Image với sprite có sẵn, chữ là Text uGUI gắn LocalizedText (D-012).
    internal static class NavBarBuilder
    {
        private static readonly string[] TabNames =
        {
            "NavTabRestaurant_PH_320x120", "NavTabCharacters_PH_320x120", "NavTabStory_PH_320x120",
            "NavTabStages_PH_320x120", "NavTabGacha_PH_320x120", "NavTabMenu_PH_320x120",
        };

        private static readonly string[] TabKeys =
        {
            "hub.tab_restaurant", "hub.tab_characters", "hub.tab_story", "hub.tab_stages", "hub.tab_gacha", "hub.tab_menu",
        };

        private static readonly Color Background = new(0.10f, 0.11f, 0.15f);
        private static readonly Color BarColor = new(0.07f, 0.08f, 0.11f);
        private static readonly Color TabColor = new(0.20f, 0.23f, 0.31f);
        private static readonly Color LockedTabColor = new(0.15f, 0.17f, 0.23f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color GreyButton = new(0.45f, 0.47f, 0.55f);
        private static readonly Color DangerColor = new(0.85f, 0.20f, 0.20f);
        private static readonly Color DangerPanel = new(0.35f, 0.10f, 0.10f);
        // Chữ đỏ của nút Xoá tài khoản (ảnh mô phỏng Online bản 1).
        private static readonly Color DeleteText = new(1f, 0.35f, 0.35f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);
        private static readonly Color Warning = new(1f, 0.65f, 0.45f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color Dark = new(0.10f, 0.10f, 0.14f);
        private static readonly Color Muted = new(0.35f, 0.36f, 0.42f);
        private static readonly Color AvatarEmpty = new(0.55f, 0.57f, 0.62f);

        private static readonly Color ResourceBarColor = new(1f, 1f, 1f, 0.92f);
        private static readonly Color ResourceTextColor = new(0.20f, 0.22f, 0.30f);
        private static readonly Color ResourceSubTextColor = new(0.36f, 0.38f, 0.46f);
        private const float ResourceSlotWidth = 175f;
        // Tâm dọc chung của icon, số và nút + ở mọi ô: 30 px dưới đỉnh thanh (ô Thể lực còn chỗ dòng đếm ngược 26 px bên dưới).
        private const float ResourceRowCenter = 30f, ResourceBarHeight = 76f;

        // Khớp tên ResetConfirm_PH_800x420; test đọc lại hằng này.
        internal static readonly Vector2 ResetConfirmSize = new(800, 420);

        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopCenter = new(0.5f, 1);
        private static readonly Vector2 BottomCenter = new(0.5f, 0);
        private static readonly Vector2 BottomLeft = new(0, 0);

        // Thanh, 6 ô, dòng "Sắp có" và HubNav (chưa nối panel: Wire làm sau khi panel đã dựng).
        public static HubNav Build(RectTransform canvas, Font font, Sprite sprite)
        {
            var hubObject = NewRect("HubNav", canvas);
            var hub = hubObject.gameObject.AddComponent<HubNav>();

            var bar = NewRect("NavBar_PH_1920x120", canvas);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0, HubNav.BarHeight);
            AddImage(bar, null, BarColor, raycast: true);

            var buttons = new Button[TabNames.Length];
            for (var i = 0; i < buttons.Length; i++) buttons[i] = BuildTab(bar, font, sprite, i);

            // Dòng báo nằm trên thanh, sau thanh trong thứ tự anh em nên vẽ đè lên panel.
            var toast = NewRect("ComingSoonToast", canvas);
            Place(toast, BottomCenter, BottomCenter, new Vector2(0, 150), new Vector2(420, 70));
            AddImage(toast, sprite, new Color(0f, 0f, 0f, 0.85f), raycast: false);
            var toastLabel = NewLabel("Label", toast, font, "hub.coming_soon", 36, TextAnchor.MiddleCenter, Color.white);
            Stretch(toastLabel.rectTransform);
            toast.gameObject.SetActive(false);

            var so = new SerializedObject(hub);
            SetRefs(so.FindProperty("_tabButtons"), buttons);
            so.FindProperty("_bar").objectReferenceValue = bar.gameObject;
            so.FindProperty("_comingSoonToast").objectReferenceValue = toast.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return hub;
        }

        // Nối HubNav và MenuView với các panel đã dựng. pages: các view cài IHubPage (Task 5, 6 điền).
        public static void Wire(HubNav hub, MenuView menu, RectTransform characters, RectTransform stages, RectTransform gacha, RectTransform menuPanel,
            Object[] pages)
        {
            var so = new SerializedObject(hub);
            so.FindProperty("_charactersPanel").objectReferenceValue = characters.gameObject;
            so.FindProperty("_stagesPanel").objectReferenceValue = stages.gameObject;
            so.FindProperty("_gachaPanel").objectReferenceValue = gacha.gameObject;
            so.FindProperty("_menuPanel").objectReferenceValue = menuPanel.gameObject;
            SetRefs(so.FindProperty("_pages"), pages);
            so.ApplyModifiedPropertiesWithoutUndo();

            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("_hub").objectReferenceValue = hub;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            // Gacha ẩn thanh lúc cutscene, lộ, tổng (spec 5.3): GachaView cần HubNav, mà thanh dựng sau panel.
            var gachaSo = new SerializedObject(gacha.GetComponentInChildren<GachaView>(true));
            gachaSo.FindProperty("_hub").objectReferenceValue = hub;
            gachaSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Thanh tài nguyên chung (UI đợt 2): 4 ô 175×76 liền nhau (icon tạm + số + nút +), bố cục Lobby (neo trái, sau thanh Lv); ResourceBarView đổi bố cục
        // và bật/tắt ô lúc chạy. Dựng sau ba panel, trước Menu. View nằm ngoài thanh để còn chạy khi thanh tắt; HubNav nối ở WireLobby.
        public static ResourceBarView BuildResourceBar(RectTransform canvas, Font font, Sprite sprite, Sprite knob)
        {
            var viewRect = NewRect("ResourceBarView", canvas);
            var view = viewRect.gameObject.AddComponent<ResourceBarView>();

            var bar = NewRect("ResourceBar_PH_700x76", canvas);
            Place(bar, TopLeft, TopLeft, new Vector2(460, -20), new Vector2(4 * ResourceSlotWidth, 76));
            AddImage(bar, sprite, ResourceBarColor, raycast: false);

            var slotNames = new[] { "ResStamina_PH_175x76", "ResCoin_PH_175x76", "ResMaterial_PH_175x76", "ResGem_PH_175x76" };
            // Icon tạm (hình có sẵn: tròn/vuông), thay qua Inspector: Thể lực tròn xanh lá, Coin tròn vàng, Vật liệu vuông nâu, Gem vuông xoay xanh dương.
            var iconNames = new[] { "ResIcon_Stamina_PH_36x36", "ResIcon_Coin_PH_36x36", "ResIcon_Material_PH_36x36", "ResIcon_Gem_PH_36x36" };
            var iconColors = new[] { new Color(0.35f, 0.75f, 0.35f), new Color(0.95f, 0.78f, 0.15f), new Color(0.55f, 0.37f, 0.20f), new Color(0.25f, 0.55f, 0.95f) };
            var slots = new GameObject[slotNames.Length];
            var texts = new Text[slotNames.Length];
            var plus = new System.Collections.Generic.List<Button>();
            Text next = null;
            for (var i = 0; i < slotNames.Length; i++)
            {
                var slot = NewRect(slotNames[i], bar);
                Place(slot, TopLeft, TopLeft, new Vector2(i * ResourceSlotWidth, 0), new Vector2(ResourceSlotWidth, 76));
                slots[i] = slot.gameObject;
                var hasPlus = i != 2;
                // Thể lực: icon + số ở dòng trên, "+1 sau m:ss" nhỏ ở dòng dưới (chỉ rộng tới trước nút +).
                var icon = NewRect(iconNames[i], slot);
                Place(icon, TopLeft, TopLeft, new Vector2(10, -(ResourceRowCenter - 18)), new Vector2(36, 36));
                AddImage(icon, i < 2 ? knob : sprite, iconColors[i], raycast: false).type = Image.Type.Simple;
                if (i == 3)
                {
                    // Xoay quanh tâm (pivot mặc định ở góc trên-trái làm kim cương trôi lên trên thanh) và co 1/√2 để khung bao 36×36 bằng các icon khác.
                    icon.pivot = new Vector2(0.5f, 0.5f);
                    icon.anchoredPosition += new Vector2(18, -18);
                    icon.localRotation = Quaternion.Euler(0, 0, 45);
                    icon.localScale = new Vector3(0.7071f, 0.7071f, 1f);
                }
                var value = NewText("ValueText", slot, font, "", 32, TextAnchor.MiddleLeft, ResourceTextColor);
                var valueWidth = hasPlus ? 69f : 115f;
                if (i == 0)
                {
                    Place(value.rectTransform, TopLeft, TopLeft, new Vector2(52, -(ResourceRowCenter - 21)), new Vector2(valueWidth, 42));
                    next = NewText("NextText", slot, font, "", 22, TextAnchor.MiddleLeft, ResourceSubTextColor);
                    Place(next.rectTransform, TopLeft, TopLeft, new Vector2(10, -49), new Vector2(110, 26));
                    next.resizeTextForBestFit = true;
                    next.resizeTextMinSize = 12;
                    next.resizeTextMaxSize = 22;
                    next.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                else
                {
                    Place(value.rectTransform, TopLeft, TopLeft, new Vector2(52, -(ResourceRowCenter - 21)), new Vector2(valueWidth, 42));
                }

                value.resizeTextForBestFit = true;
                value.resizeTextMinSize = 14;
                value.resizeTextMaxSize = 32;
                value.horizontalOverflow = HorizontalWrapMode.Wrap;
                texts[i] = value;

                if (!hasPlus) continue;
                var button = NewButton("ResPlus_PH_44x44", slot, knob, font, "+", ButtonColor, new Vector2(1, 0.5f), new Vector2(-6, ResourceBarHeight / 2 - ResourceRowCenter), new Vector2(44, 44));
                ((Image)button.targetGraphic).type = Image.Type.Simple;
                var label = button.GetComponentInChildren<Text>();
                label.fontSize = 36;
                label.fontStyle = FontStyle.Bold;
                plus.Add(button);
            }

            var so = new SerializedObject(view);
            so.FindProperty("_bar").objectReferenceValue = bar;
            SetRefs(so.FindProperty("_slots"), slots);
            SetRefs(so.FindProperty("_slotTexts"), texts);
            so.FindProperty("_staminaNextText").objectReferenceValue = next;
            SetRefs(so.FindProperty("_plusButtons"), plus.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Nối phần HUD Lobby vào HubNav và ResourceBarView vào HubNav (HubNav dựng sau cả hai).
        public static void WireLobby(HubNav hub, ResourceBarView resources, GameObject lobbyHud, Button[] comingSoon, Button banner, Button profile)
        {
            var so = new SerializedObject(hub);
            so.FindProperty("_lobbyHud").objectReferenceValue = lobbyHud;
            SetRefs(so.FindProperty("_comingSoonButtons"), comingSoon);
            so.FindProperty("_bannerButton").objectReferenceValue = banner;
            so.FindProperty("_profileButton").objectReferenceValue = profile;
            so.ApplyModifiedPropertiesWithoutUndo();

            var resourcesSo = new SerializedObject(resources);
            resourcesSo.FindProperty("_hub").objectReferenceValue = hub;
            resourcesSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly Color NotifyColor = new(1f, 0.78f, 0.50f);
        private static readonly Color NotifyDotColor = new(0.92f, 0.20f, 0.20f);
        private static readonly Color NotifyBoxColor = new(0.14f, 0.16f, 0.22f);
        private static readonly Color NotifyRowColor = new(0.24f, 0.28f, 0.38f);
        private static readonly Vector2 TopRight = Vector2.one;

        // Nút Thông báo (spec UI hub C 5.3): trên-phải (1790, 20), dựng sau Menu và trước thanh dưới để Menu cũng thấy nút. Chấm đỏ lúc đầu tắt.
        public static NotifyView BuildNotifyButton(RectTransform canvas, Font font, Sprite sprite, Sprite knob)
        {
            var rect = NewRect("NotifyBtn_PH_110x100", canvas);
            Place(rect, TopRight, TopRight, new Vector2(-RestaurantSceneBuilder.ColumnEdge, -RestaurantSceneBuilder.ColumnEdge), RestaurantSceneBuilder.AlertsSize);
            var image = AddImage(rect, sprite, NotifyColor, raycast: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = NewLabel("Label", rect, font, "hub.notify", 36, TextAnchor.MiddleCenter, Dark);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 20;
            label.resizeTextMaxSize = 36;

            var dot = NewRect("NotifyDot_PH_28x28", rect);
            Place(dot, TopRight, Center, new Vector2(-8, -8), new Vector2(28, 28));
            AddImage(dot, knob, NotifyDotColor, raycast: false).type = Image.Type.Simple;
            dot.gameObject.SetActive(false);

            var view = rect.gameObject.AddComponent<NotifyView>();
            var so = new SerializedObject(view);
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_dot").objectReferenceValue = dot.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Hộp thả xuống (spec 5.3): nền mờ bấm đóng, hộp 640×450 dưới nút, 4 dòng 600×100 (thưởng nhiệm vụ, quà, khách quen, cốt truyện mới). Vẽ trên thanh qua OverBar; lúc đầu tắt.
        public static NotifyPopup BuildNotifyPopup(RectTransform canvas, Font font, Sprite sprite)
        {
            var root = NewRect("NotifyPopup", canvas);
            Stretch(root);
            OverBar(root);

            var dimRect = NewRect("NotifyDim", root);
            Stretch(dimRect);
            var dimImage = AddImage(dimRect, null, new Color(0f, 0f, 0f, 0.45f), raycast: true);
            var dim = dimRect.gameObject.AddComponent<Button>();
            dim.targetGraphic = dimImage;
            dim.transition = Selectable.Transition.None;

            var box = NewRect("NotifyBox_PH_640x560", root);
            Place(box, TopRight, TopRight, new Vector2(-20, -180), new Vector2(640, 560));
            AddImage(box, sprite, NotifyBoxColor, raycast: true);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.78f, 0.88f, 0.9f);
            outline.effectDistance = new Vector2(3, -3);
            var title = NewLabel("NotifyTitle", box, font, "notify.title", 42, TextAnchor.MiddleCenter, Gold);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -15), new Vector2(600, 60));

            var rows = new Button[System.Enum.GetValues(typeof(NotifyKind)).Length];
            var texts = new Text[rows.Length];
            for (var i = 0; i < rows.Length; i++)
            {
                var row = NewRect("NotifyRow_PH_600x100", box);
                Place(row, TopLeft, TopLeft, new Vector2(20, -(90 + 110 * i)), new Vector2(600, 100));
                var image = AddImage(row, sprite, NotifyRowColor, raycast: true);
                rows[i] = row.gameObject.AddComponent<Button>();
                rows[i].targetGraphic = image;
                texts[i] = NewText("Label", row, font, "", 34, TextAnchor.MiddleLeft, Color.white);
                Stretch(texts[i].rectTransform);
                texts[i].rectTransform.offsetMin = new Vector2(20, 0);
                texts[i].rectTransform.offsetMax = new Vector2(-70, 0);
                texts[i].resizeTextForBestFit = true;
                texts[i].resizeTextMinSize = 20;
                texts[i].resizeTextMaxSize = 34;
                // Ký hiệu › viết cứng như < > của thanh quán (spec 5.6).
                var chevron = NewText("Chevron", row, font, "›", 56, TextAnchor.MiddleCenter, Gold);
                Place(chevron.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(50, 90));
            }

            var empty = NewLabel("NotifyEmpty", box, font, "notify.empty", 34, TextAnchor.MiddleCenter, new Color(0.80f, 0.82f, 0.88f));
            Place(empty.rectTransform, TopLeft, TopLeft, new Vector2(20, -90), new Vector2(600, 100));

            var popup = root.gameObject.AddComponent<NotifyPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_dim").objectReferenceValue = dim;
            SetRefs(so.FindProperty("_rows"), rows);
            SetRefs(so.FindProperty("_rowTexts"), texts);
            so.FindProperty("_emptyText").objectReferenceValue = empty.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return popup;
        }

        // Nối nút Thông báo với HubNav, hộp và các trang nhận thưởng.
        public static void WireNotify(NotifyView view, HubNav hub, NotifyPopup popup, MissionsPage missionsPage, MailPage mailPage, StoryHubView storyHub = null)
        {
            var so = new SerializedObject(view);
            so.FindProperty("_hub").objectReferenceValue = hub;
            so.FindProperty("_popup").objectReferenceValue = popup;
            so.FindProperty("_missionsPage").objectReferenceValue = missionsPage;
            so.FindProperty("_mailPage").objectReferenceValue = mailPage;
            so.FindProperty("_storyHub").objectReferenceValue = storyHub;
            so.ApplyModifiedPropertiesWithoutUndo();

            var hubSo = new SerializedObject(hub);
            hubSo.FindProperty("_notifyButton").objectReferenceValue = view.gameObject;
            hubSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly Color InputColor = new(0.92f, 0.93f, 0.96f);
        private static readonly Color InputPlaceholder = new(0.50f, 0.52f, 0.60f);
        private static readonly Color HintColor = new(0.80f, 0.82f, 0.88f);
        private const float CellRing = 136f;

        // AvatarView lên host: chữ cái đầu là con của initialParent (trắng, viền tối để đọc được trên mọi màu độ hiếm).
        internal static AvatarView AddAvatarView(GameObject host, Image circle, RectTransform initialParent, Font font, int fontSize, bool followProfile)
        {
            var initial = NewText("AvatarInitial", initialParent, font, "", fontSize, TextAnchor.MiddleCenter, Color.white);
            Stretch(initial.rectTransform);
            initial.fontStyle = FontStyle.Bold;
            var outline = initial.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.7f);
            outline.effectDistance = new Vector2(2, -2);

            circle.color = AvatarEmpty;
            var view = host.AddComponent<AvatarView>();
            var so = new SerializedObject(view);
            so.FindProperty("_circle").objectReferenceValue = circle;
            so.FindProperty("_initial").objectReferenceValue = initial;
            so.FindProperty("_followProfile").boolValue = followProfile;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Hộp Hồ sơ giữa màn (spec UI hub C 5.4, gacha-total-profile Việc 9, ảnh mô phỏng bản 2): nền tối alpha 0,85 chặn bấm nhưng KHÔNG đóng hộp,
        // hộp cao 800, rộng 78% ở 16:9, 84% ở 16:10, 92% ở 4:3 (neo kéo giãn: rộng = 0,36 × bề ngang canvas + 806,4, ra 1497,6 ở 1920 và 1324,8 ở 1440).
        // Cột trái 480 px: avatar, tên + bút, dòng Tài khoản, báo lỗi, ID + icon sao chép ở đáy. Cột phải kéo giãn: lưới avatar cuộn, hàng Link account + Gift code.
        // Hộp con đổi tên (RenameBox) nằm trong root. Vẽ trên thanh qua OverBar; lúc đầu tắt.
        public static ProfilePopup BuildProfilePopup(RectTransform canvas, Font font, Sprite sprite, Sprite knob)
        {
            var root = NewRect("ProfilePopup", canvas);
            Stretch(root);
            AddImage(root, null, new Color(0f, 0f, 0f, 0.85f), raycast: true);
            OverBar(root);

            var box = NewRect("ProfileBox_PH_1500x800", root);
            box.anchorMin = new Vector2(0.32f, 0.5f);
            box.anchorMax = new Vector2(0.68f, 0.5f);
            box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(806.4f, 800);
            AddImage(box, sprite, NotifyBoxColor, raycast: true);
            var outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.75f, 0.78f, 0.88f, 0.9f);
            outline.effectDistance = new Vector2(3, -3);

            var title = NewLabel("ProfileTitle", box, font, "profile.title", 48, TextAnchor.MiddleCenter, Gold);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(800, 80));

            // Cột trái.
            var bigRect = NewRect("ProfileAvatar_PH_240x240", box);
            Place(bigRect, TopLeft, TopLeft, new Vector2(120, -130), new Vector2(240, 240));
            var bigImage = AddImage(bigRect, knob, AvatarEmpty, raycast: false);
            bigImage.type = Image.Type.Simple;
            var bigAvatar = AddAvatarView(bigRect.gameObject, bigImage, bigRect, font, 110, followProfile: false);

            // Tên là chữ (ProfilePopup ghi lúc mở, nên không LocalizedText); bút ngay bên phải. Chữ dài co lại nhưng không dưới 24.
            var nameText = NewText("ProfileNameText", box, font, "", 40, TextAnchor.MiddleLeft, Color.white);
            Place(nameText.rectTransform, TopLeft, TopLeft, new Vector2(40, -390), new Vector2(340, 70));
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 24;
            nameText.resizeTextMaxSize = 40;
            var pen = IconButton("NameEditBtn_PH_70x70", box, sprite, GreyButton, TopLeft, new Vector2(390, -390), new Vector2(70, 70));
            // Bút: thân nghiêng 45° + mũi vuông nhỏ, chỉ hình vuông có sẵn.
            var body = NewRect("PenBody", pen.transform);
            Place(body, Center, Center, new Vector2(4, 4), new Vector2(14, 44));
            body.localRotation = Quaternion.Euler(0, 0, -45);
            AddImage(body, sprite, Color.white, raycast: false);
            var tip = NewRect("PenTip", pen.transform);
            Place(tip, Center, Center, new Vector2(-14, -14), new Vector2(10, 10));
            tip.localRotation = Quaternion.Euler(0, 0, 45);
            AddImage(tip, sprite, Gold, raycast: false);

            var accountText = NewText("ProfileAccountText", box, font, "", 24, TextAnchor.MiddleLeft, Color.white);
            Place(accountText.rectTransform, TopLeft, TopLeft, new Vector2(40, -470), new Vector2(430, 50));
            accountText.resizeTextForBestFit = true;
            accountText.resizeTextMinSize = 14;
            accountText.resizeTextMaxSize = 24;
            var status = NewText("ProfileStatus", box, font, "", 28, TextAnchor.UpperLeft, Warning);
            Place(status.rectTransform, TopLeft, TopLeft, new Vector2(40, -525), new Vector2(430, 80));

            // Góc dưới trái: ID rồi icon sao chép cùng hàng (chữ ID co 20–26, L-039); "Đã chép" ngay trên hàng.
            var idText = NewText("ProfileIdText", box, font, "", 26, TextAnchor.MiddleLeft, Color.white);
            Place(idText.rectTransform, BottomLeft, BottomLeft, new Vector2(40, 40), new Vector2(370, 56));
            idText.resizeTextForBestFit = true;
            idText.resizeTextMinSize = 20;
            idText.resizeTextMaxSize = 26;
            var copy = IconButton("ProfileIdCopyBtn_PH_56x56", box, sprite, GreyButton, BottomLeft, new Vector2(420, 40), new Vector2(56, 56));
            // Icon sao chép: hai ô vuông chồng lệch.
            var back = NewRect("CopyBack", copy.transform);
            Place(back, Center, Center, new Vector2(5, 5), new Vector2(22, 22));
            AddImage(back, sprite, new Color(1f, 1f, 1f, 0.55f), raycast: false);
            var front = NewRect("CopyFront", copy.transform);
            Place(front, Center, Center, new Vector2(-5, -5), new Vector2(22, 22));
            AddImage(front, sprite, Color.white, raycast: false);
            var copied = NewLabel("CopiedText", box, font, "profile.copied", 24, TextAnchor.MiddleLeft, Gold);
            Place(copied.rectTransform, BottomLeft, BottomLeft, new Vector2(40, 100), new Vector2(300, 36));
            copied.gameObject.SetActive(false);

            // Cột phải kéo giãn: lề trái 500, lề phải 40.
            var label = NewLabel("AvatarLabel", box, font, "profile.change_avatar", 38, TextAnchor.MiddleLeft, Gold);
            StretchRight(label.rectTransform, -110, 60);

            // Khung cuộn; khung nhìn nới 8 px mỗi cạnh để viền vàng 136 của ô sát mép không bị RectMask2D cắt. Số cột do ProfilePopup chia theo bề rộng.
            var grid = NewRect("AvatarGrid", box);
            StretchRight(grid, -175, 380);
            AddImage(grid, null, new Color(0f, 0f, 0f, 0.25f), raycast: true);
            var viewport = NewRect("Viewport", grid);
            Stretch(viewport);
            viewport.offsetMin = new Vector2(-8, -8);
            viewport.offsetMax = new Vector2(8, 8);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = NewRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var scroll = grid.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            ConfigureScroll(scroll);
            scroll.viewport = viewport;
            scroll.content = content;

            // Ô mẫu: gốc chỉ mang Button; viền vàng vẽ trước (dưới) hình tròn, chữ cái đầu vẽ sau (trên).
            var cell = NewRect("AvatarCell_PH_120x120", content);
            Place(cell, TopLeft, TopLeft, new Vector2(8, -8), new Vector2(120, 120));
            var ring = NewRect("AvatarSelected_PH_136x136", cell);
            Place(ring, Center, Center, Vector2.zero, new Vector2(CellRing, CellRing));
            AddImage(ring, knob, Gold, raycast: false).type = Image.Type.Simple;
            ring.gameObject.SetActive(false);
            var circleRect = NewRect("AvatarCircle_PH_120x120", cell);
            Stretch(circleRect);
            var circle = AddImage(circleRect, knob, AvatarEmpty, raycast: true);
            circle.type = Image.Type.Simple;
            var cellButton = cell.gameObject.AddComponent<Button>();
            cellButton.targetGraphic = circle;
            AddAvatarView(cell.gameObject, circle, cell, font, 56, followProfile: false);
            cell.gameObject.SetActive(false);

            // Hàng dưới khung: Link account (nối luồng liên kết thật, ProfilePopup.OpenLink) và Gift code (chỉ báo "Sắp có"), mỗi nút gần nửa bề rộng.
            var row = NewRect("ProfileActionRow", box);
            StretchRight(row, -570, 80);
            var linkButton = HalfButton("ProfileLinkBtn_PH_460x80", row, sprite, font, "account.link_btn", 0f, 0.48f);
            var giftButton = HalfButton("ProfileGiftBtn_PH_460x80", row, sprite, font, "profile.gift_btn", 0.52f, 1f);

            var close = BattleSceneBuilder.LabelButton("CloseButton", box, sprite, font, "common.close", GreyButton, BottomCenter, new Vector2(0, 30), new Vector2(300, 100));

            // Hộp con đổi tên: phủ cả hộp bằng nền mờ chặn bấm, bảng giữa màn. Nằm trong root nên vẽ trên thanh cùng root.
            var renameBox = NewRect("RenameBox", root);
            Stretch(renameBox);
            AddImage(renameBox, null, new Color(0f, 0f, 0f, 0.6f), raycast: true);
            var panel = NewRect("RenamePanel_PH_760x460", renameBox);
            Place(panel, Center, Center, Vector2.zero, new Vector2(760, 460));
            AddImage(panel, sprite, NotifyBoxColor, raycast: true);
            var panelOutline = panel.gameObject.AddComponent<Outline>();
            panelOutline.effectColor = new Color(0.75f, 0.78f, 0.88f, 0.9f);
            panelOutline.effectDistance = new Vector2(3, -3);
            var renameTitle = NewLabel("RenameTitle", panel, font, "profile.rename_title", 44, TextAnchor.MiddleCenter, Gold);
            Place(renameTitle.rectTransform, Center, Center, new Vector2(0, 160), new Vector2(600, 70));
            var inputRect = NewRect("NameInput_PH_560x90", panel);
            Place(inputRect, Center, Center, new Vector2(0, 60), new Vector2(560, 90));
            var inputImage = AddImage(inputRect, sprite, InputColor, raycast: true);
            var inputText = NewText("Text", inputRect, font, "", 38, TextAnchor.MiddleLeft, Dark);
            Stretch(inputText.rectTransform);
            inputText.rectTransform.offsetMin = new Vector2(16, 6);
            inputText.rectTransform.offsetMax = new Vector2(-16, -6);
            inputText.supportRichText = false;
            // Chữ mờ do ProfilePopup ghi lúc mở (InputField.placeholder là trường view ghi, nên không gắn LocalizedText).
            var placeholder = NewText("Placeholder", inputRect, font, UiText.Get("profile.default_name"), 38, TextAnchor.MiddleLeft, InputPlaceholder);
            Stretch(placeholder.rectTransform);
            placeholder.rectTransform.offsetMin = new Vector2(16, 6);
            placeholder.rectTransform.offsetMax = new Vector2(-16, -6);
            placeholder.fontStyle = FontStyle.Italic;
            var input = inputRect.gameObject.AddComponent<InputField>();
            input.targetGraphic = inputImage;
            input.textComponent = inputText;
            input.placeholder = placeholder;
            input.characterLimit = PlayerNameRule.MaxLength;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            // Dòng báo do ProfilePopup ghi (luật, còn N ngày, tên rỗng).
            var info = NewText("RenameInfo", panel, font, "", 28, TextAnchor.MiddleCenter, HintColor);
            Place(info.rectTransform, Center, Center, new Vector2(0, -30), new Vector2(700, 60));
            info.resizeTextForBestFit = true;
            info.resizeTextMinSize = 18;
            info.resizeTextMaxSize = 28;
            var confirm = BattleSceneBuilder.LabelButton("RenameConfirmBtn", panel, sprite, font, "profile.rename_ok", ButtonColor, Center, new Vector2(-150, -130), new Vector2(260, 90));
            var cancel = BattleSceneBuilder.LabelButton("RenameCancelBtn", panel, sprite, font, "common.cancel", GreyButton, Center, new Vector2(150, -130), new Vector2(260, 90));
            renameBox.gameObject.SetActive(false);

            var popup = root.gameObject.AddComponent<ProfilePopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_nameText").objectReferenceValue = nameText;
            so.FindProperty("_nameEditButton").objectReferenceValue = pen;
            so.FindProperty("_renameBox").objectReferenceValue = renameBox.gameObject;
            so.FindProperty("_renameInput").objectReferenceValue = input;
            so.FindProperty("_renameInfo").objectReferenceValue = info;
            so.FindProperty("_renameConfirm").objectReferenceValue = confirm;
            so.FindProperty("_renameCancel").objectReferenceValue = cancel;
            so.FindProperty("_giftButton").objectReferenceValue = giftButton;
            so.FindProperty("_gridViewport").objectReferenceValue = viewport;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_bigAvatar").objectReferenceValue = bigAvatar;
            so.FindProperty("_gridContent").objectReferenceValue = content;
            so.FindProperty("_cellTemplate").objectReferenceValue = cellButton;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_idText").objectReferenceValue = idText;
            so.FindProperty("_copyButton").objectReferenceValue = copy;
            so.FindProperty("_copiedText").objectReferenceValue = copied.gameObject;
            so.FindProperty("_accountText").objectReferenceValue = accountText;
            so.FindProperty("_accountButton").objectReferenceValue = linkButton;
            so.ApplyModifiedPropertiesWithoutUndo();

            root.gameObject.SetActive(false);
            return popup;
        }

        // Nút icon: nền vuông tô màu, không chữ (các hình con do người gọi thêm).
        private static Button IconButton(string name, RectTransform parent, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent);
            Place(rect, anchor, anchor, position, size);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = AddImage(rect, sprite, color, raycast: true);
            return button;
        }

        // Cột phải của hộp Hồ sơ: lề trái 500, lề phải 40, neo trên; top < 0 là khoảng cách từ mép trên.
        private static void StretchRight(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0, 1);
            rect.offsetMin = new Vector2(500, top - height);
            rect.offsetMax = new Vector2(-40, top);
        }

        // Nút chiếm [x0, x1] bề ngang của hàng cha.
        private static Button HalfButton(string name, RectTransform row, Sprite sprite, Font font, string key, float x0, float x1)
        {
            var button = BattleSceneBuilder.LabelButton(name, row, sprite, font, key, GreyButton, Center, Vector2.zero, new Vector2(100, 80));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(x0, 0);
            rect.anchorMax = new Vector2(x1, 1);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var text = button.GetComponentInChildren<Text>();
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 20;
            text.resizeTextMaxSize = 36;
            return button;
        }

        // Hộp con vẽ trên thanh (spec 5.1 bước 6): Canvas con overrideSorting cao hơn canvas chính, kèm GraphicRaycaster.
        // Hộp nằm dưới view của nó nên tắt theo panel cha; Task 5, 6 gọi cho các hộp xác nhận và phần thưởng.
        public static void OverBar(RectTransform box)
        {
            var canvas = box.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 10;
            box.gameObject.AddComponent<GraphicRaycaster>();
            box.gameObject.AddComponent<PopupSound>();
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<PopupMotion>(); // _box đặt sau khi dựng hộp con: ProjectSetup.WirePopupMotion
        }

        // Panel Menu: kín màn, nằm trên panel đang mở và dưới thanh. Bố cục theo spec 5.6; Task 4 nối Ngôn ngữ và Reset.
        public static RectTransform BuildMenu(RectTransform canvas, Font font, Sprite sprite, out MenuView view)
        {
            var panel = NewRect("MenuPanel_PH_1920x1080", canvas);
            Stretch(panel);
            AddImage(panel, null, Background, raycast: true);
            view = panel.gameObject.AddComponent<MenuView>();

            var frame = CharactersSceneBuilder.FitFrame(panel, "MenuFrame", 1000);
            var title = NewLabel("MenuTitle", frame, font, "hub.menu_title", 64, TextAnchor.MiddleCenter, Gold);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -6), new Vector2(800, 76));

            // Nhãn Ngôn ngữ do MenuView ghi lúc chạy (theo ngôn ngữ hiện tại), nên không gắn LocalizedText.
            // Online đợt 1 (ảnh mô phỏng bản 1): Xoá tài khoản ngay dưới Reset; cả cột dịch lên để Đóng vẫn trên vạch 120 px.
            var language = NewButton("MenuLanguageBtn_PH_700x100", frame, sprite, font, "", ButtonColor, Center, new Vector2(0, 364), new Vector2(700, 100));
            var inventory = BattleSceneBuilder.LabelButton("MenuInventoryBtn_PH_700x100", frame, sprite, font, "hub.inventory", ButtonColor, Center, new Vector2(0, 260), new Vector2(700, 100));
            AudioBuilder.BuildMenuSection(frame, sprite, font, new Vector2(0, 101));
            var reset = BattleSceneBuilder.LabelButton("MenuResetBtn_PH_700x100", frame, sprite, font, "hub.reset", DangerColor, Center, new Vector2(0, -58), new Vector2(700, 100));
            var deleteAccount = BattleSceneBuilder.LabelButton("MenuDeleteAccountBtn_PH_700x100", frame, sprite, font, "menu.delete_account", GreyButton, Center, new Vector2(0, -162), new Vector2(700, 100));
            deleteAccount.GetComponentInChildren<Text>().color = DeleteText;
            // D-021 (web): Đăng xuất itch.io đứng ở chỗ nút DEV (DEV chỉ có ở bản dev; MenuView ẩn DEV khi hiện nút này).
            var itchLogout = BattleSceneBuilder.LabelButton("MenuItchLogoutBtn_PH_700x100", frame, sprite, font, "menu.itch_logout", GreyButton, Center, new Vector2(0, -266), new Vector2(700, 100));
            itchLogout.gameObject.SetActive(false);
            var dev = BattleSceneBuilder.LabelButton("MenuDevBtn_PH_700x100", frame, sprite, font, "hub.dev", GreyButton, Center, new Vector2(0, -266), new Vector2(700, 100));
            var status = NewText("MenuStatus", frame, font, "", 36, TextAnchor.MiddleCenter, Warning);
            Place(status.rectTransform, Center, Center, new Vector2(0, -340), new Vector2(1000, 40));
            var close = BattleSceneBuilder.LabelButton("MenuCloseBtn_PH_300x90", frame, sprite, font, "common.close", GreyButton, Center, new Vector2(0, -409), new Vector2(300, 90));

            // Hộp xác nhận Reset: nền mờ kín màn che cả thanh (OverBar) và hộp đỏ giữa màn.
            var confirmRoot = NewRect("ResetConfirmRoot", panel);
            Stretch(confirmRoot);
            AddImage(confirmRoot, null, Dim, raycast: true);
            OverBar(confirmRoot);
            var box = NewRect("ResetConfirm_PH_800x420", confirmRoot);
            Place(box, Center, Center, Vector2.zero, ResetConfirmSize);
            AddImage(box, sprite, DangerPanel, raycast: false);
            var prompt = NewLabel("PromptText", box, font, "hub.reset_confirm", 40, TextAnchor.MiddleCenter, Color.white);
            Place(prompt.rectTransform, TopCenter, TopCenter, new Vector2(0, -40), new Vector2(720, 200));
            FitText(prompt);
            var yes = BattleSceneBuilder.LabelButton("ResetYesBtn_PH_340x110", box, sprite, font, "hub.reset_yes", DangerColor, BottomCenter, new Vector2(-190, 50), new Vector2(340, 110));
            var no = BattleSceneBuilder.LabelButton("ResetNoBtn_PH_340x110", box, sprite, font, "common.cancel", GreyButton, BottomCenter, new Vector2(190, 50), new Vector2(340, 110));
            confirmRoot.gameObject.SetActive(false);

            // Hộp xác nhận Xoá tài khoản (spec 5.8): như hộp Reset, chữ riêng.
            var deleteRoot = NewRect("DeleteAccountRoot", panel);
            Stretch(deleteRoot);
            AddImage(deleteRoot, null, Dim, raycast: true);
            OverBar(deleteRoot);
            var deleteBox = NewRect("DeleteAccountBox_PH_900x420", deleteRoot);
            Place(deleteBox, Center, Center, Vector2.zero, new Vector2(900, 420));
            AddImage(deleteBox, sprite, DangerPanel, raycast: false);
            var deletePrompt = NewLabel("PromptText", deleteBox, font, "menu.delete_account_confirm", 40, TextAnchor.MiddleCenter, Color.white);
            Place(deletePrompt.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(820, 150));
            FitText(deletePrompt);
            // Chỉ hiện khi đã đăng nhập itch.io (MenuView): Xoá tài khoản không đụng tài khoản itch.io (D-021).
            var deleteItchNote = NewLabel("ItchNote", deleteBox, font, "account.delete_itch_note", 30, TextAnchor.MiddleCenter, Gold);
            Place(deleteItchNote.rectTransform, TopCenter, TopCenter, new Vector2(0, -185), new Vector2(820, 60));
            FitText(deleteItchNote);
            var deleteYes = BattleSceneBuilder.LabelButton("DeleteYesBtn_PH_340x110", deleteBox, sprite, font, "menu.delete_yes", DangerColor, BottomCenter, new Vector2(-190, 50), new Vector2(340, 110));
            var deleteNo = BattleSceneBuilder.LabelButton("DeleteNoBtn_PH_340x110", deleteBox, sprite, font, "common.cancel", GreyButton, BottomCenter, new Vector2(190, 50), new Vector2(340, 110));
            deleteRoot.gameObject.SetActive(false);

            // Hộp xác nhận Đăng xuất itch.io (hộp 900x420 như Xoá tài khoản, nền mờ che cả thanh).
            var logoutRoot = NewRect("ItchLogoutRoot", panel);
            Stretch(logoutRoot);
            AddImage(logoutRoot, null, Dim, raycast: true);
            OverBar(logoutRoot);
            var logoutBox = NewRect("ItchLogoutBox_PH_900x420", logoutRoot);
            Place(logoutBox, Center, Center, Vector2.zero, new Vector2(900, 420));
            AddImage(logoutBox, sprite, DangerPanel, raycast: false);
            var logoutTitle = NewLabel("TitleText", logoutBox, font, "menu.itch_logout_title", 44, TextAnchor.MiddleCenter, Gold);
            Place(logoutTitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(820, 70));
            var logoutBody = NewLabel("PromptText", logoutBox, font, "menu.itch_logout_body", 34, TextAnchor.MiddleCenter, Color.white);
            Place(logoutBody.rectTransform, TopCenter, TopCenter, new Vector2(0, -110), new Vector2(820, 150));
            FitText(logoutBody);
            var logoutYes = BattleSceneBuilder.LabelButton("ItchLogoutYesBtn_PH_340x110", logoutBox, sprite, font, "menu.itch_logout_yes", DangerColor, BottomCenter, new Vector2(-190, 40), new Vector2(340, 110));
            var logoutNo = BattleSceneBuilder.LabelButton("ItchLogoutNoBtn_PH_340x110", logoutBox, sprite, font, "common.cancel", GreyButton, BottomCenter, new Vector2(190, 40), new Vector2(340, 110));
            logoutRoot.gameObject.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("_itchLogoutButton").objectReferenceValue = itchLogout;
            so.FindProperty("_itchLogoutConfirmRoot").objectReferenceValue = logoutRoot.gameObject;
            so.FindProperty("_itchLogoutYesButton").objectReferenceValue = logoutYes;
            so.FindProperty("_itchLogoutNoButton").objectReferenceValue = logoutNo;
            so.FindProperty("_deleteItchNote").objectReferenceValue = deleteItchNote.gameObject;
            so.FindProperty("_languageButton").objectReferenceValue = language;
            so.FindProperty("_languageLabel").objectReferenceValue = language.GetComponentInChildren<Text>();
            so.FindProperty("_resetButton").objectReferenceValue = reset;
            so.FindProperty("_devButton").objectReferenceValue = dev;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_inventoryButton").objectReferenceValue = inventory;
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_resetConfirmRoot").objectReferenceValue = confirmRoot.gameObject;
            so.FindProperty("_resetYesButton").objectReferenceValue = yes;
            so.FindProperty("_resetNoButton").objectReferenceValue = no;
            so.FindProperty("_deleteAccountButton").objectReferenceValue = deleteAccount;
            so.FindProperty("_deleteConfirmRoot").objectReferenceValue = deleteRoot.gameObject;
            so.FindProperty("_deleteYesButton").objectReferenceValue = deleteYes;
            so.FindProperty("_deleteNoButton").objectReferenceValue = deleteNo;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
            return panel;
        }

        // Câu xác nhận dài (thêm câu về máy chủ, bản tiếng Anh) co chữ cho vừa hộp thay vì bị cắt.
        private static void FitText(Text text)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 24;
            text.resizeTextMaxSize = text.fontSize;
        }

        private static Button BuildTab(RectTransform bar, Font font, Sprite sprite, int index)
        {
            const bool locked = false; // Cốt truyện đã mở khoá (Phiên 5c)
            var tab = NewRect(TabNames[index], bar);
            tab.anchorMin = new Vector2(index / 6f, 0);
            tab.anchorMax = new Vector2((index + 1) / 6f, 1);
            tab.offsetMin = new Vector2(2, 4);
            tab.offsetMax = new Vector2(-2, -4);
            var image = AddImage(tab, sprite, locked ? LockedTabColor : TabColor, raycast: true);
            var button = tab.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var label = NewLabel("Label", tab, font, TabKeys[index], 36, TextAnchor.MiddleCenter, locked ? new Color(0.72f, 0.73f, 0.78f) : Color.white);
            Stretch(label.rectTransform);
            // Ô hẹp hoặc chữ Anh dài: chữ co lại thay vì tràn sang ô bên cạnh (Review Focus 5).
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = 36;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (locked) BuildLock(tab, "Lock_PH_40x48", new Vector2(125, 0));
            if (index == (int)HubTab.Story)
            {
                // Chấm đỏ còn đoạn cốt truyện chưa xem (spec redesign 8.1); StoryTabDot bật theo AffinityService.Changed.
                var dot = NewRect("StoryTabDot_PH_22x22", tab);
                Place(dot, TopRight, TopRight, new Vector2(-10, -10), new Vector2(22, 22));
                AddImage(dot, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), NotifyDotColor, raycast: false);
                dot.gameObject.SetActive(false);
                var dotSo = new SerializedObject(tab.gameObject.AddComponent<StoryTabDot>());
                dotSo.FindProperty("_dot").objectReferenceValue = dot.gameObject;
                dotSo.ApplyModifiedPropertiesWithoutUndo();
            }
            if (index == (int)HubTab.Characters)
            {
                // Chấm đỏ nâng sao (spec UI đợt 2 Việc 5): góc trên-phải ô, lúc đầu tắt, CharactersTabDot bật theo Roster.
                var dot = NewRect("TabDot_PH_22x22", tab);
                Place(dot, TopRight, TopRight, new Vector2(-10, -10), new Vector2(22, 22));
                AddImage(dot, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), NotifyDotColor, raycast: false);
                dot.gameObject.SetActive(false);
                var so = new SerializedObject(tab.gameObject.AddComponent<CharactersTabDot>());
                so.FindProperty("_dot").objectReferenceValue = dot.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return button;
        }

        // Ổ khoá ghép từ hình vuông, như ổ khoá ở nút bản đồ: quai, lỗ quai, thân vàng. Dùng cho ô Cốt truyện và nút Shop.
        internal static void BuildLock(RectTransform parent, string name, Vector2 position)
        {
            var root = NewRect(name, parent);
            Place(root, Center, Center, position, new Vector2(40, 48));
            var shackle = NewRect("Shackle", root);
            Place(shackle, Center, Center, new Vector2(0, 12), new Vector2(22, 24));
            AddImage(shackle, null, Dark, raycast: false);
            var hole = NewRect("ShackleHole", shackle);
            Place(hole, Center, Center, new Vector2(0, -3), new Vector2(10, 14));
            AddImage(hole, null, Muted, raycast: false);
            var body = NewRect("LockBody", root);
            Place(body, Center, Center, new Vector2(0, -9), new Vector2(40, 30));
            AddImage(body, null, Gold, raycast: false);
        }

        private static void SetRefs(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
