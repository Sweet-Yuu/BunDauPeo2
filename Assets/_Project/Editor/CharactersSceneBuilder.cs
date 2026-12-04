using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng scene Nhân vật bằng code, theo khuôn GachaSceneBuilder: Image với sprite có sẵn của Unity, chữ là Text uGUI.
    // Danh sách thẻ phủ cả panel; bấm thẻ mở DetailRoot (phủ lên danh sách) có tab Cấp / Sao, mũi tên ‹ ›, nút Quay lại (spec cấp nhân vật mục 8).
    internal static class CharactersSceneBuilder
    {
        // shortcut: 12 thẻ cố định (4 cột × 3 hàng), đủ cho 6 nhân vật hiện có; nhiều hơn thì thêm cuộn.
        private const int CardCount = 12;
        private const int Columns = 4;
        // Nội dung dựng tới y = 900 (dòng Tốc độ ở chi tiết), nên khung cao 900 là vừa; màn dài (cao tham chiếu 900) trừ thanh dưới còn 780 thì co 0,87.
        private const float FrameHeight = 900;
        // Nội dung info nhân vật chạy từ x 40 tới 1540: khung rộng 1580 để lề trái = lề phải (căn giữa ngang).
        internal const float DetailFrameWidth = 1580;

        private static readonly Color Background = new(0.10f, 0.11f, 0.15f);
        private static readonly Color Panel = new(0.18f, 0.20f, 0.27f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color TabColor = new(0.30f, 0.34f, 0.46f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color ExpFill = new(0.35f, 0.75f, 0.40f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);

        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 BottomCenter = new(0.5f, 0);

        // Khung nội dung 1920 × height nằm trên thanh dưới; FitWidthScale co theo cả bề ngang lẫn chiều cao và canh giữa nên nội dung không dồn trái, không chui xuống thanh.
        // frameWidth/centerVertically: khung hẹp hơn 1920 hoặc canh giữa dọc trong vùng trên thanh dưới (Info nhân vật, trang Total).
        internal static RectTransform FitFrame(RectTransform parent, string name, float height, float frameWidth = HudScale.DesignWidth, bool centerVertically = false, bool reserveBar = true)
        {
            var outer = GachaSceneBuilder.NewRect(name + "Outer", parent);
            GachaSceneBuilder.Stretch(outer);
            outer.offsetMin = new Vector2(0, reserveBar ? HubNav.BarHeight : 0f); // trang Total ẩn thanh dưới nên không chừa chỗ
            var frame = GachaSceneBuilder.NewRect(name, outer);
            frame.anchorMin = frame.anchorMax = frame.pivot = TopLeft;
            frame.anchoredPosition = Vector2.zero;
            frame.sizeDelta = new Vector2(frameWidth, height);
            var fit = outer.gameObject.AddComponent<FitWidthScale>();
            fit.Content = frame;
            fit.DesignHeight = height;
            fit.FrameWidth = frameWidth;
            fit.CenterVertically = centerVertically;
            return frame;
        }

        // Panel Nhân vật của Lobby (spec UI hub 5.4): kín màn, nền đặc chặn bấm, lúc đầu tắt. Lưới và panel chi tiết đã nằm trên vạch 120 px.
        public static RectTransform BuildPanel(RectTransform canvas, Sprite sprite, Font font)
        {
            var root = GachaSceneBuilder.NewRect("CharactersPanel_PH_1920x1080", canvas);
            GachaSceneBuilder.Stretch(root);
            GachaSceneBuilder.AddImage(root, sprite, Background, raycast: true);

            var list = FitFrame(root, "CharactersListFrame", FrameHeight);
            var title = GachaSceneBuilder.NewLabel("TitleText", list, font, "characters.title", 56, TextAnchor.MiddleLeft, Color.white);
            GachaSceneBuilder.Place(title.rectTransform, TopLeft, TopLeft, new Vector2(40, -30), new Vector2(340, 80));

            // Lưới thẻ.
            var cards = new CharacterCardView[CardCount];
            // Vùng chứa 1840 (x 40..1880): thẻ rộng = (1840 − 3 × 24) ÷ 4 nên hàng nào cũng kín tới mép phải.
            const float gap = 24, cardH = 230, rowGap = 14, cardW = (1840 - (Columns - 1) * gap) / Columns;
            for (var i = 0; i < CardCount; i++)
            {
                var position = new Vector2(40 + (i % Columns) * (cardW + gap), -165 - (i / Columns) * (cardH + rowGap));
                cards[i] = NewCard(i, list, sprite, font, position, new Vector2(cardW, cardH));
            }

            // Nút Lọc cạnh thanh Lv, dòng "không có nhân vật khớp" (kèm Đặt lại) và hộp lọc phủ lên danh sách.
            var filter = Labeled(GachaSceneBuilder.NewButton("FilterButton_PH_160x60", list, sprite, font, "", ButtonColor, TopLeft, new Vector2(390, -40), new Vector2(160, 60)),
                "characters.filter_btn");
            var emptyRoot = GachaSceneBuilder.NewRect("EmptyRoot", list);
            GachaSceneBuilder.Place(emptyRoot, TopLeft, TopLeft, new Vector2(40, -300), new Vector2(1840, 260));
            var emptyText = GachaSceneBuilder.NewLabel("EmptyText", emptyRoot, font, "characters.filter_empty", 44, TextAnchor.MiddleCenter, Color.white);
            GachaSceneBuilder.Place(emptyText.rectTransform, TopLeft, TopLeft, Vector2.zero, new Vector2(1840, 100));
            var emptyReset = Labeled(GachaSceneBuilder.NewButton("EmptyResetBtn_PH_320x90", emptyRoot, sprite, font, "", ButtonColor, TopLeft, new Vector2(760, -140), new Vector2(320, 90)),
                "characters.filter_reset");
            emptyRoot.gameObject.SetActive(false);
            var popup = BuildFilterPopup(root, sprite, font);

            // Panel chi tiết phủ lên danh sách.
            var detail = GachaSceneBuilder.NewRect("DetailRoot_PH_1920x1080", root);
            GachaSceneBuilder.Stretch(detail);
            GachaSceneBuilder.AddImage(detail, sprite, Background, raycast: true);

            var df = FitFrame(detail, "CharactersDetailFrame", FrameHeight, DetailFrameWidth, centerVertically: true);
            var back = Labeled(GachaSceneBuilder.NewButton("CharBackBtn_PH_260x90", df, sprite, font, "", TabColor, TopLeft, new Vector2(40, -30), new Vector2(260, 90)),
                "characters.back");
            var detailTitle = GachaSceneBuilder.NewLabel("DetailTitleText", df, font, "characters.detail_title", 52, TextAnchor.MiddleLeft, Color.white);
            GachaSceneBuilder.Place(detailTitle.rectTransform, TopLeft, TopLeft, new Vector2(340, -30), new Vector2(600, 90));

            // Trái: ảnh nhân vật (hình tạm), tên, độ hiếm, sao, cấp và chỉ số hiện tại.
            var portrait = GachaSceneBuilder.NewRect("DetailPortrait_PH_640x440", df);
            GachaSceneBuilder.Place(portrait, TopLeft, TopLeft, new Vector2(40, -150), new Vector2(640, 440));
            GachaSceneBuilder.AddImage(portrait, sprite, Panel, raycast: false);
            var prev = Labeled(GachaSceneBuilder.NewButton("CharPrevBtn_PH_90x140", df, sprite, font, "", TabColor, TopLeft, new Vector2(50, -290), new Vector2(90, 140)),
                "characters.prev");
            var next = Labeled(GachaSceneBuilder.NewButton("CharNextBtn_PH_90x140", df, sprite, font, "", TabColor, TopLeft, new Vector2(580, -290), new Vector2(90, 140)),
                "characters.next");
            var name = Line("NameText", df, font, 52, TextAnchor.MiddleLeft, Color.white, 40, -610, 440, 70);
            var rarity = Line("RarityText", df, font, 38, TextAnchor.MiddleLeft, Gold, 40, -610, 200, 70);
            rarity.rectTransform.anchoredPosition = new Vector2(500, -610);
            var stars = Line("StarsText", df, font, 44, TextAnchor.MiddleLeft, Gold, 40, -685, 640, 60);
            var levelLine = Line("LevelLineText", df, font, 38, TextAnchor.MiddleLeft, Color.white, 40, -750, 300, 50);
            var hp = Line("HpText", df, font, 34, TextAnchor.MiddleLeft, Color.white, 340, -750, 340, 50);
            var attack = Line("AttackText", df, font, 34, TextAnchor.MiddleLeft, Color.white, 40, -800, 300, 50);
            var defense = Line("DefenseText", df, font, 34, TextAnchor.MiddleLeft, Color.white, 340, -800, 340, 50);
            var speed = Line("SpeedText", df, font, 34, TextAnchor.MiddleLeft, Color.white, 40, -850, 300, 50);

            // Phải: hai tab và nội dung của tab.
            var levelTab = Labeled(GachaSceneBuilder.NewButton("LevelTabBtn_PH_320x90", df, sprite, font, "", ButtonColor, TopLeft, new Vector2(760, -150), new Vector2(320, 90)),
                "characters.tab_level");
            var starTab = Labeled(GachaSceneBuilder.NewButton("StarTabBtn_PH_320x90", df, sprite, font, "", TabColor, TopLeft, new Vector2(1100, -150), new Vector2(320, 90)),
                "characters.tab_star");
            // Chấm đỏ cạnh chữ Sao: cùng điều kiện CanStarUp với thẻ (CharactersView bật/tắt).
            var starTabDot = NewUpgradeDot(starTab.transform);

            var levelGroup = GachaSceneBuilder.NewRect("LevelGroup", df);
            GachaSceneBuilder.Place(levelGroup, TopLeft, TopLeft, new Vector2(760, -270), new Vector2(780, 560));
            var levelChange = Line("LevelChangeText", levelGroup, font, 44, TextAnchor.MiddleLeft, Color.white, 0, 0, 780, 70);
            var levelPreview = Line("LevelPreviewText", levelGroup, font, 38, TextAnchor.MiddleLeft, Color.white, 0, -80, 780, 70);
            var levelCap = Line("LevelCapText", levelGroup, font, 36, TextAnchor.MiddleLeft, Gold, 0, -170, 780, 60);
            var potion = Line("PotionText", levelGroup, font, 38, TextAnchor.MiddleLeft, Color.white, 0, -250, 780, 60);
            var coin = Line("CoinText", levelGroup, font, 38, TextAnchor.MiddleLeft, Color.white, 0, -320, 780, 60);
            var levelUp = GachaSceneBuilder.NewButton("LevelUpBtn_PH_760x110", levelGroup, sprite, font, "", ButtonColor, TopLeft, new Vector2(0, -420), new Vector2(760, 110));
            var levelUpLabel = levelUp.GetComponentInChildren<Text>();

            var starGroup = GachaSceneBuilder.NewRect("StarGroup", df);
            GachaSceneBuilder.Place(starGroup, TopLeft, TopLeft, new Vector2(760, -270), new Vector2(780, 560));
            var starPreview = Line("StarPreviewText", starGroup, font, 38, TextAnchor.MiddleLeft, Color.white, 0, 0, 780, 70);
            var fragments = Line("FragmentsText", starGroup, font, 40, TextAnchor.MiddleLeft, Gold, 0, -90, 780, 60);
            var starUp = GachaSceneBuilder.NewButton("StarUpButton", starGroup, sprite, font, "", ButtonColor, TopLeft, new Vector2(0, -190), new Vector2(760, 110));
            var starUpLabel = starUp.GetComponentInChildren<Text>();

            var status = Line("StarUpStatus", df, font, 36, TextAnchor.MiddleLeft, Gold, 760, -790, 780, 80);

            var viewObject = GachaSceneBuilder.NewRect("CharactersView", root);
            var view = viewObject.gameObject.AddComponent<CharactersView>();
            var so = new SerializedObject(view);
            var cardsProp = so.FindProperty("_cards");
            cardsProp.arraySize = CardCount;
            for (var i = 0; i < CardCount; i++) cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            Set(so, "_detailRoot", detail.gameObject);
            Set(so, "_backButton", back);
            Set(so, "_prevButton", prev);
            Set(so, "_nextButton", next);
            Set(so, "_levelTabButton", levelTab);
            Set(so, "_starTabButton", starTab);
            Set(so, "_starTabDot", starTabDot);
            Set(so, "_levelGroup", levelGroup.gameObject);
            Set(so, "_starGroup", starGroup.gameObject);
            Set(so, "_nameText", name);
            Set(so, "_rarityText", rarity);
            Set(so, "_starsText", stars);
            Set(so, "_levelLineText", levelLine);
            Set(so, "_hpText", hp);
            Set(so, "_attackText", attack);
            Set(so, "_defenseText", defense);
            Set(so, "_speedText", speed);
            Set(so, "_levelChangeText", levelChange);
            Set(so, "_levelPreviewText", levelPreview);
            Set(so, "_levelCapText", levelCap);
            Set(so, "_potionText", potion);
            Set(so, "_coinText", coin);
            Set(so, "_levelUpButton", levelUp);
            Set(so, "_levelUpLabel", levelUpLabel);
            Set(so, "_starPreviewText", starPreview);
            Set(so, "_fragmentsText", fragments);
            Set(so, "_starUpButton", starUp);
            Set(so, "_starUpLabel", starUpLabel);
            Set(so, "_statusText", status);
            Set(so, "_filterButton", filter);
            Set(so, "_filterPopup", popup);
            Set(so, "_emptyRoot", emptyRoot.gameObject);
            Set(so, "_emptyResetButton", emptyReset);
            so.ApplyModifiedPropertiesWithoutUndo();

            detail.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return root;
        }

        // Popup lên cấp người chơi (spec mục 8): hộp giữa màn trên nền mờ, vẽ đè lên thanh dưới; lúc đầu tắt.
        public static LevelUpPopupView BuildLevelUpPopup(RectTransform canvas, Sprite sprite, Font font)
        {
            var root = GachaSceneBuilder.NewRect("LevelUpPopupRoot", canvas);
            GachaSceneBuilder.Stretch(root);
            GachaSceneBuilder.AddImage(root, null, Dim, raycast: true);
            var box = GachaSceneBuilder.NewRect("LevelUpPopupBox_PH_900x560", root);
            GachaSceneBuilder.Place(box, Center, Center, Vector2.zero, new Vector2(900, 560));
            GachaSceneBuilder.AddImage(box, sprite, Panel, raycast: false);
            var title = GachaSceneBuilder.NewLabel("TitleText", box, font, "level.up_title", 64, TextAnchor.MiddleCenter, Gold);
            GachaSceneBuilder.Place(title.rectTransform, TopLeft, TopLeft, new Vector2(50, -40), new Vector2(800, 90));
            var body = GachaSceneBuilder.NewText("BodyText", box, font, "", 40, TextAnchor.UpperCenter, Color.white);
            GachaSceneBuilder.Place(body.rectTransform, TopLeft, TopLeft, new Vector2(50, -160), new Vector2(800, 220));
            var ok = Labeled(GachaSceneBuilder.NewButton("LevelUpOkBtn_PH_320x100", box, sprite, font, "", ButtonColor, BottomCenter, new Vector2(0, 40), new Vector2(320, 100)),
                "level.up_ok");
            NavBarBuilder.OverBar(root);
            root.GetComponent<Canvas>().sortingOrder = 20; // trên camera thế giới và các hộp khác của Lobby (cùng bậc 10)
            root.gameObject.SetActive(false);

            var popup = GachaSceneBuilder.NewRect("LevelUpPopup", canvas).gameObject.AddComponent<LevelUpPopupView>();
            var so = new SerializedObject(popup);
            Set(so, "_root", root.gameObject);
            Set(so, "_bodyText", body);
            Set(so, "_okButton", ok);
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        // Hộp Lọc / Sắp xếp (ảnh C): nền mờ bấm để đóng, hộp 900×640 giữa khung co theo màn; lúc đầu tắt.
        private static CharacterListFilterPopup BuildFilterPopup(RectTransform panelRoot, Sprite sprite, Font font)
        {
            var root = GachaSceneBuilder.NewRect("FilterPopupRoot", panelRoot);
            GachaSceneBuilder.Stretch(root);
            // Nền mờ là anh em của khung (không phải cha của hộp): chạm trong hộp không nổi bọt lên nền nên không đóng hộp.
            var backdropRect = GachaSceneBuilder.NewRect("Backdrop", root);
            GachaSceneBuilder.Stretch(backdropRect);
            var backdrop = GachaSceneBuilder.AddImage(backdropRect, null, Dim, raycast: true);
            var frame = FitFrame(root, "FilterFrame", FrameHeight);
            var box = GachaSceneBuilder.NewRect("FilterBox_PH_900x640", frame);
            GachaSceneBuilder.Place(box, Center, Center, Vector2.zero, new Vector2(900, 640));
            GachaSceneBuilder.AddImage(box, sprite, Panel, raycast: true); // nền hộp nuốt chạm, không đóng hộp

            var title = GachaSceneBuilder.NewLabel("TitleText", box, font, "characters.filter_title", 52, TextAnchor.MiddleCenter, Gold);
            GachaSceneBuilder.Place(title.rectTransform, TopLeft, TopLeft, new Vector2(40, -16), new Vector2(820, 70));
            var close = GachaSceneBuilder.NewButton("FilterCloseBtn_PH_70x70", box, sprite, font, "X", TabColor, TopRight, new Vector2(-16, -16), new Vector2(70, 70));
            var tabSort = Labeled(GachaSceneBuilder.NewButton("FilterTabSortBtn_PH_400x70", box, sprite, font, "", ButtonColor, TopLeft, new Vector2(40, -100), new Vector2(400, 70)), "characters.filter_tab_sort");
            var tabIcon = Labeled(GachaSceneBuilder.NewButton("FilterTabIconBtn_PH_400x70", box, sprite, font, "", TabColor, TopLeft, new Vector2(460, -100), new Vector2(400, 70)), "characters.filter_tab_icon");

            // Tab 1.
            var sortGroup = GachaSceneBuilder.NewRect("SortGroup", box);
            GachaSceneBuilder.Place(sortGroup, TopLeft, TopLeft, new Vector2(0, -190), new Vector2(900, 330));
            GroupLabel("SortByText", sortGroup, font, "characters.filter_sort_by", 0);
            var sortKeys = new[] { "characters.sort_acquired", "characters.sort_rarity", "characters.sort_name", "characters.sort_level", "characters.sort_upgradable" };
            var sortButtons = new Button[sortKeys.Length];
            for (var i = 0; i < sortKeys.Length; i++)
                sortButtons[i] = Chip("SortChip" + i + "_PH_160x56", sortGroup, sprite, font, sortKeys[i], 40 + i * 170, -50, 160);
            var desc = Chip("OrderDescChip_PH_200x56", sortGroup, sprite, font, "characters.order_desc", 40, -125, 200);
            var asc = Chip("OrderAscChip_PH_200x56", sortGroup, sprite, font, "characters.order_asc", 260, -125, 200);
            GroupLabel("RarityFilterText", sortGroup, font, "characters.filter_rarity", -190);
            var rarityButtons = new Button[3];
            for (var i = 0; i < 3; i++)
            {
                rarityButtons[i] = Chip("RarityChip" + i + "_PH_160x56", sortGroup, sprite, font, "", 40 + i * 170, -240, 160);
                var rarityName = ((BunDauPeo.Characters.Rarity)i).ToString();
                rarityButtons[i].GetComponentInChildren<Text>().text = rarityName;
            }

            var upgradable = Chip("UpgradableChip_PH_300x56", sortGroup, sprite, font, "characters.filter_upgradable", 560, -240, 300);

            // Tab 2.
            var iconGroup = GachaSceneBuilder.NewRect("IconGroup", box);
            GachaSceneBuilder.Place(iconGroup, TopLeft, TopLeft, new Vector2(0, -190), new Vector2(900, 330));
            GroupLabel("IconInfoText", iconGroup, font, "characters.icon_info", 0);
            var iconKeys = new[] { "characters.icon_name", "characters.icon_level", "characters.icon_stars" };
            var iconButtons = new Button[3];
            for (var i = 0; i < 3; i++)
                iconButtons[i] = Chip("IconChip" + i + "_PH_160x56", iconGroup, sprite, font, iconKeys[i], 40 + i * 170, -50, 160);
            var reset = Labeled(GachaSceneBuilder.NewButton("FilterResetBtn_PH_260x80", box, sprite, font, "", TabColor, new Vector2(0, 0), new Vector2(40, 30), new Vector2(260, 80)), "characters.filter_reset");
            reset.GetComponent<RectTransform>().pivot = Vector2.zero;
            var done = Labeled(GachaSceneBuilder.NewButton("FilterDoneBtn_PH_260x80", box, sprite, font, "", ButtonColor, new Vector2(1, 0), new Vector2(-40, 30), new Vector2(260, 80)), "characters.filter_done");
            done.GetComponent<RectTransform>().pivot = new Vector2(1, 0);

            var popup = GachaSceneBuilder.NewRect("CharacterListFilterPopup", panelRoot).gameObject.AddComponent<CharacterListFilterPopup>();
            var so = new SerializedObject(popup);
            Set(so, "_root", root.gameObject);
            Set(so, "_backdrop", backdrop);
            Set(so, "_doneButton", done);
            Set(so, "_closeButton", close);
            Set(so, "_resetButton", reset);
            Set(so, "_tabSortButton", tabSort);
            Set(so, "_tabIconButton", tabIcon);
            Set(so, "_sortGroup", sortGroup.gameObject);
            Set(so, "_iconGroup", iconGroup.gameObject);
            SetArray(so, "_sortKeyButtons", sortButtons);
            Set(so, "_descButton", desc);
            Set(so, "_ascButton", asc);
            SetArray(so, "_rarityButtons", rarityButtons);
            Set(so, "_upgradableButton", upgradable);
            SetArray(so, "_iconButtons", iconButtons);
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return popup;
        }

        private static void GroupLabel(string name, RectTransform parent, Font font, string key, float y)
        {
            var text = GachaSceneBuilder.NewLabel(name, parent, font, key, 36, TextAnchor.MiddleLeft, Gold);
            GachaSceneBuilder.Place(text.rectTransform, TopLeft, TopLeft, new Vector2(40, y), new Vector2(820, 44));
        }

        // Ô chọn nhỏ: chữ co theo ô; màu do popup tô theo trạng thái chọn.
        private static Button Chip(string name, RectTransform parent, Sprite sprite, Font font, string key, float x, float y, float width)
        {
            var chip = GachaSceneBuilder.NewButton(name, parent, sprite, font, "", TabColor, TopLeft, new Vector2(x, y), new Vector2(width, 56));
            var label = chip.GetComponentInChildren<Text>();
            label.fontSize = 28;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 28;
            if (key != "") Labeled(chip, key); // key rỗng: chữ rarity là tên riêng, không dịch
            return chip;
        }

        private static void SetArray<T>(SerializedObject so, string field, T[] items) where T : Object
        {
            var prop = so.FindProperty(field);
            prop.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static void Set(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        // Chữ nhãn của nút lấy từ UiText và gắn LocalizedText để đổi theo ngôn ngữ.
        private static Button Labeled(Button button, string key)
        {
            var label = button.GetComponentInChildren<Text>();
            label.text = UiText.Get(key);
            label.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return button;
        }

        // Thanh Lv + EXP người chơi ở trên thanh tiêu đề, tránh thanh tài nguyên bên phải: nền tối, lớp xanh kéo từ trái, "Lv n" bên trái và "exp/cần" bên phải.
        // Kích thước khác 420 thì chữ và lề co theo tỉ lệ (HUD quán dùng 260×76).
        private static GameObject NewUpgradeDot(Transform parent)
        {
            var dot = GachaSceneBuilder.NewRect("UpgradeDot_PH_22x22", (RectTransform)parent);
            GachaSceneBuilder.Place(dot, Vector2.one, Vector2.one, new Vector2(-10, -10), new Vector2(22, 22));
            GachaSceneBuilder.AddImage(dot, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), new Color(0.92f, 0.20f, 0.20f), raycast: false);
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        internal static void NewLevelBar(string name, RectTransform parent, Sprite sprite, Font font, Vector2 position, Vector2 size)
        {
            var k = size.x / 420f;
            var bar = GachaSceneBuilder.NewRect(name, parent);
            GachaSceneBuilder.Place(bar, TopLeft, TopLeft, position, size);
            GachaSceneBuilder.AddImage(bar, sprite, Panel, raycast: false);
            var fill = GachaSceneBuilder.NewRect("Fill", bar);
            GachaSceneBuilder.Stretch(fill);
            GachaSceneBuilder.AddImage(fill, sprite, ExpFill, raycast: false);
            var level = GachaSceneBuilder.NewText("LevelText", bar, font, "", Mathf.RoundToInt(40 * k), TextAnchor.MiddleLeft, Color.white);
            GachaSceneBuilder.Place(level.rectTransform, TopLeft, TopLeft, new Vector2(20 * k, 0), new Vector2(200 * k, size.y));
            var exp = GachaSceneBuilder.NewText("ExpText", bar, font, "", Mathf.RoundToInt(32 * k), TextAnchor.MiddleRight, Color.white);
            GachaSceneBuilder.Place(exp.rectTransform, TopRight, TopRight, new Vector2(-20 * k, 0), new Vector2(240 * k, size.y));
            foreach (var text in new[] { level, exp })
            {
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = text.fontSize;
            }

            var view = bar.gameObject.AddComponent<PlayerLevelBarView>();
            var so = new SerializedObject(view);
            Set(so, "_levelText", level);
            Set(so, "_expText", exp);
            Set(so, "_fill", fill);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Dòng chữ ghi lúc chạy (không LocalizedText).
        private static Text Line(string name, RectTransform parent, Font font, int size, TextAnchor align, Color color, float x, float y, float width, float height)
        {
            var text = GachaSceneBuilder.NewText(name, parent, font, "", size, align, color);
            GachaSceneBuilder.Place(text.rectTransform, TopLeft, TopLeft, new Vector2(x, y), new Vector2(width, height));
            return text;
        }

        // Khung (viền chọn) là Image của thẻ; chân dung màu độ hiếm lùi 8 px nên viền lộ ra.
        private static CharacterCardView NewCard(int index, RectTransform parent, Sprite sprite, Font font, Vector2 position, Vector2 size)
        {
            var root = GachaSceneBuilder.NewRect("CharacterCard" + index, parent);
            GachaSceneBuilder.Place(root, TopLeft, TopLeft, position, size);
            var frame = GachaSceneBuilder.AddImage(root, sprite, Color.white, raycast: true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;

            var portraitRect = GachaSceneBuilder.NewRect("Portrait", root);
            GachaSceneBuilder.Stretch(portraitRect, 8);
            var portrait = GachaSceneBuilder.AddImage(portraitRect, sprite, Color.white, raycast: false);

            var textWidth = size.x - 48;
            // Thẻ là ảnh nhân vật (hình tạm xám khi chưa có chân dung); một dòng chữ (Tên / Lv / sao theo tuỳ chọn) ở đáy thẻ trên dải tối.
            var bar = GachaSceneBuilder.NewRect("LabelBar_PH", root);
            GachaSceneBuilder.Place(bar, BottomCenter, BottomCenter, new Vector2(0, 8), new Vector2(size.x - 16, 64));
            GachaSceneBuilder.AddImage(bar, sprite, new Color(0f, 0f, 0f, 0.6f), raycast: false);
            var name = GachaSceneBuilder.NewText("NameText", root, font, "", 34, TextAnchor.MiddleCenter, Color.white);
            GachaSceneBuilder.Place(name.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 8), new Vector2(textWidth, 64));

            // Chấm đỏ nâng cấp (spec 2026-12-04 Việc 2): góc trên-phải, lúc đầu tắt, không chặn bấm thẻ.
            var dot = NewUpgradeDot(root);

            var view = root.gameObject.AddComponent<CharacterCardView>();
            var so = new SerializedObject(view);
            Set(so, "_button", button);
            Set(so, "_frame", frame);
            Set(so, "_portrait", portrait);
            Set(so, "_name", name);
            Set(so, "_upgradeDot", dot);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
