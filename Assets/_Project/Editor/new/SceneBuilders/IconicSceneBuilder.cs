using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Dựng phần khách quen, sự kiện và Lật hình cho scene quán (spec redesign 6, 8, 9; mockup 3–7). Hình đều là Image/hình có sẵn của Unity,
    // object đặt tên `<Tên>_PH_<w>x<h>` để thay ảnh thật qua Inspector. RestaurantSceneBuilder.Create gọi các hàm này.
    internal static class IconicSceneBuilder
    {
        private static readonly Color CardColor = new(1f, 1f, 1f, 0.95f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);
        private static readonly Color DarkText = new(0.20f, 0.22f, 0.30f);
        private static readonly Color SoftText = new(0.36f, 0.38f, 0.46f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color PlayGreen = new(0.20f, 0.60f, 0.35f);
        private static readonly Color GreyButton = new(0.45f, 0.47f, 0.55f);
        private static readonly Color ButtonColor = new(0.30f, 0.50f, 0.90f);
        private static readonly Color Warning = new(0.75f, 0.10f, 0.10f);
        private static readonly Color ScreenColor = new(0.10f, 0.14f, 0.22f);
        private static readonly Color PanelColor = new(0.18f, 0.20f, 0.27f);
        private static readonly Color RowColor = new(0.22f, 0.36f, 0.62f);
        private const int ConnectCols = 8;
        private const int ConnectRows = 6;
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 TopCenter = new(0.5f, 1);
        private static readonly Vector2 BottomCenter = new(0.5f, 0);

        // Mẫu hình món của Lật hình (Phiên 4: hình có sẵn của Unity, đổi màu); thay Sprite ở Inspector khi có icon món thật.
        private static readonly (string Name, string Sprite, Color Color)[] Tiles =
        {
            ("Dish_Bun_PH_96x96", "UI/Skin/Knob.psd", new Color(0.97f, 0.95f, 0.85f)),
            ("Dish_Dau_PH_96x96", "UI/Skin/UISprite.psd", new Color(0.96f, 0.80f, 0.25f)),
            ("Dish_Cha_PH_96x96", "UI/Skin/Checkmark.psd", new Color(0.70f, 0.40f, 0.20f)),
            ("Dish_Rau_PH_96x96", "UI/Skin/DropdownArrow.psd", new Color(0.35f, 0.75f, 0.35f)),
            ("Dish_Mam_PH_96x96", "UI/Skin/Background.psd", new Color(0.62f, 0.38f, 0.75f)),
            ("Dish_Nem_PH_96x96", "UI/Skin/InputFieldBackground.psd", new Color(0.88f, 0.30f, 0.28f)),
        };

        // Hồ sơ khách (mockup 6): cột trái là thẻ từng khách (420×230), bên phải là chi tiết khách đang chọn: 5 chip mức, thanh điểm, 4 đoạn truyện.
        internal static (GuestProfilePage Page, GuestProfileRow Template) BuildProfile(RectTransform canvas, Button open, Font font, Sprite sprite, StoryPlayerPopup player)
        {
            var (root, box) = RestaurantSceneBuilder.PageFrame(canvas, "GuestProfileRoot", "Box", PanelColor);
            var title = NewLabel("TitleText", box, font, "iconic.profile_title", 52, TextAnchor.MiddleCenter, Color.white);
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -25), new Vector2(700, 70));
            var close = RestaurantSceneBuilder.BackButton(box, font, sprite);
            var empty = NewText("EmptyText", box, font, UiText.Get("iconic.profile_empty"), 38, TextAnchor.MiddleCenter, new Color(0.80f, 0.82f, 0.88f));
            Place(empty.rectTransform, Center, Center, Vector2.zero, new Vector2(900, 80));

            var list = NewRect("ListRoot", box);
            Place(list, TopLeft, TopLeft, new Vector2(110, -130), new Vector2(430, 800));
            // Thẻ mẫu (tắt): GuestProfilePage nhân bản cho từng khách. Gốc là viền (vàng khi chọn), bên trong là thẻ.
            var template = NewRect("GuestCard_PH_420x230", list);
            Place(template, TopLeft, TopLeft, Vector2.zero, new Vector2(420, 230));
            var frameImage = AddImage(template, sprite, new Color(0f, 0f, 0f, 0f), raycast: true);
            var button = template.gameObject.AddComponent<Button>();
            button.targetGraphic = frameImage;
            button.transition = Selectable.Transition.None;
            var card = NewRect("Card", template);
            Stretch(card, 6);
            AddImage(card, sprite, RowColor, raycast: false);
            var portrait = NewRect("Portrait_PH_130x130", card);
            Place(portrait, TopLeft, TopLeft, new Vector2(20, -30), new Vector2(130, 130));
            var portraitImage = AddImage(portrait, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"), new Color(0.91f, 0.69f, 0.28f), raycast: false);
            portraitImage.type = Image.Type.Simple;
            var name = NewText("NameText", card, font, "", 36, TextAnchor.MiddleLeft, Color.white);
            Place(name.rectTransform, TopLeft, TopLeft, new Vector2(170, -40), new Vector2(230, 60));
            name.fontStyle = FontStyle.Bold;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 20;
            name.resizeTextMaxSize = 36;
            var level = NewText("LevelText", card, font, "", 26, TextAnchor.MiddleLeft, Gold);
            Place(level.rectTransform, TopLeft, TopLeft, new Vector2(170, -110), new Vector2(230, 44));
            level.resizeTextForBestFit = true;
            level.resizeTextMinSize = 16;
            level.resizeTextMaxSize = 26;
            var row = template.gameObject.AddComponent<GuestProfileRow>();
            var rowSo = new SerializedObject(row);
            rowSo.FindProperty("_button").objectReferenceValue = button;
            rowSo.FindProperty("_portrait").objectReferenceValue = portraitImage;
            rowSo.FindProperty("_frame").objectReferenceValue = frameImage;
            rowSo.FindProperty("_nameText").objectReferenceValue = name;
            rowSo.FindProperty("_levelText").objectReferenceValue = level;
            rowSo.ApplyModifiedPropertiesWithoutUndo();
            template.gameObject.SetActive(false);

            // Chi tiết khách đang chọn.
            var detail = NewRect("DetailRoot", box);
            Place(detail, TopLeft, TopLeft, new Vector2(600, -130), new Vector2(1200, 900));
            var detailTitle = NewText("DetailTitle", detail, font, "", 40, TextAnchor.MiddleLeft, Color.white);
            Place(detailTitle.rectTransform, TopLeft, TopLeft, new Vector2(20, 0), new Vector2(1100, 70));
            var chips = new Image[5];
            var chipTexts = new Text[5];
            for (var i = 0; i < chips.Length; i++)
            {
                var chip = NewRect($"LevelChip{i}", detail);
                Place(chip, TopLeft, TopLeft, new Vector2(20 + i * 220, -90), new Vector2(200, 60));
                chips[i] = AddImage(chip, sprite, new Color(0.45f, 0.47f, 0.55f), raycast: false);
                chipTexts[i] = NewText("Text", chip, font, "", 26, TextAnchor.MiddleCenter, Color.white);
                Stretch(chipTexts[i].rectTransform);
                chipTexts[i].resizeTextForBestFit = true;
                chipTexts[i].resizeTextMinSize = 16;
                chipTexts[i].resizeTextMaxSize = 26;
            }
            var barBack = NewRect("BarBack", detail);
            Place(barBack, TopLeft, TopLeft, new Vector2(20, -180), new Vector2(1080, 30));
            AddImage(barBack, sprite, new Color(0.10f, 0.14f, 0.24f), raycast: false);
            var fill = NewRect("BarFill", barBack);
            Stretch(fill, 3);
            var fillImage = AddImage(fill, sprite, Gold, raycast: false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            var points = NewText("PointsText", detail, font, "", 26, TextAnchor.MiddleLeft, Gold);
            Place(points.rectTransform, TopLeft, TopLeft, new Vector2(20, -215), new Vector2(1080, 40));
            var storyBacks = new Image[IconicCustomerDefinition.StoryCount];
            var storyTexts = new Text[IconicCustomerDefinition.StoryCount];
            var storyButtons = new Button[IconicCustomerDefinition.StoryCount];
            var storyBadges = new GameObject[IconicCustomerDefinition.StoryCount];
            for (var i = 0; i < storyBacks.Length; i++)
            {
                var story = NewRect($"Story{i}", detail);
                Place(story, TopLeft, TopLeft, new Vector2(20, -290 - i * 120), new Vector2(1080, 105));
                storyBacks[i] = AddImage(story, sprite, RowColor, raycast: true);
                storyButtons[i] = story.gameObject.AddComponent<Button>();
                storyButtons[i].targetGraphic = storyBacks[i];
                storyTexts[i] = NewText("Text", story, font, "", 26, TextAnchor.MiddleLeft, Color.white);
                Stretch(storyTexts[i].rectTransform, 12);
                storyTexts[i].resizeTextForBestFit = true;
                storyTexts[i].resizeTextMinSize = 16;
                storyTexts[i].resizeTextMaxSize = 26;
                storyBadges[i] = BuildNewBadge($"ProfileNewBadge{i}_PH_90x50", story, font, sprite, new Vector2(-10, -8), new Vector2(90, 50), 28).gameObject;
            }
            root.gameObject.SetActive(false);

            var page = NewRect("GuestProfilePage", canvas).gameObject.AddComponent<GuestProfilePage>();
            var so = new SerializedObject(page);
            so.FindProperty("_openButton").objectReferenceValue = open;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_emptyText").objectReferenceValue = empty;
            so.FindProperty("_listRoot").objectReferenceValue = list;
            so.FindProperty("_rowTemplate").objectReferenceValue = row;
            so.FindProperty("_detailRoot").objectReferenceValue = detail.gameObject;
            so.FindProperty("_detailTitle").objectReferenceValue = detailTitle;
            SetRefs(so.FindProperty("_levelChips"), chips);
            SetRefs(so.FindProperty("_levelChipTexts"), chipTexts);
            so.FindProperty("_bar").objectReferenceValue = fillImage;
            so.FindProperty("_pointsText").objectReferenceValue = points;
            SetRefs(so.FindProperty("_storyBacks"), storyBacks);
            SetRefs(so.FindProperty("_storyTexts"), storyTexts);
            SetRefs(so.FindProperty("_storyButtons"), storyButtons);
            so.FindProperty("_storyPlayer").objectReferenceValue = player;
            SetRefs(so.FindProperty("_storyNewBadges"), storyBadges);
            so.ApplyModifiedPropertiesWithoutUndo();
            return (page, row);
        }

        // Popup giới thiệu ván, màn Lật hình, popup sự kiện và view vẽ khách trên quán. Gọi sau khi các trang khác dựng xong (vẽ trên thanh qua OverBar).
        internal static IconicWorldView BuildPlay(RectTransform canvas, RectTransform chipLayer, Camera camera, FurnitureWorldView furniture, Transform actors,
            Transform customerTemplate, Font font, Sprite sprite, Sprite knob)
        {
            var memory = BuildGameScreen(canvas, font, sprite, knob);
            var connect = BuildConnectScreen(canvas, font, sprite, knob);
            var wordle = BuildWordleScreen(canvas, font, sprite);
            var game = BuildLauncher(canvas, memory, connect, wordle);
            var intro = BuildIntro(canvas, font, sprite, knob, game);
            BuildEvent(canvas, font, sprite);

            // Chip mẫu nổi trên khách (mockup 3): tên, huy hiệu, nút Giúp, vòng đếm ngược. Gốc chip ở chân giữa.
            var chip = NewRect("IconicChip_PH_220x130", chipLayer);
            Place(chip, Center, BottomCenter, Vector2.zero, new Vector2(220, 130));
            var badge = NewRect("IconicBadge_PH_48x48", chip);
            Place(badge, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(48, 48));
            AddImage(badge, knob, new Color(0.95f, 0.70f, 0.15f), raycast: false).type = Image.Type.Simple;
            var nameText = NewText("NameText", chip, font, "", 30, TextAnchor.MiddleLeft, DarkText);
            Place(nameText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -6), new Vector2(166, 40));
            nameText.fontStyle = FontStyle.Bold;
            nameText.resizeTextForBestFit = true;
            nameText.resizeTextMinSize = 16;
            nameText.resizeTextMaxSize = 30;
            var help = RestaurantSceneBuilder.LabelButton("HelpButton_PH_140x56", chip, sprite, font, "iconic.help", ButtonColor, new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(140, 56));
            var ringBack = NewRect("RingBack", chip);
            Place(ringBack, new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(76, 76));
            AddImage(ringBack, knob, new Color(0.25f, 0.10f, 0.40f), raycast: false).type = Image.Type.Simple;
            var ring = NewRect("Ring", ringBack);
            Stretch(ring);
            var ringImage = AddImage(ring, knob, new Color(0.70f, 0.45f, 0.95f), raycast: false);
            ringImage.type = Image.Type.Filled;
            ringImage.fillMethod = Image.FillMethod.Radial360;
            ringImage.fillOrigin = 2;
            ringImage.fillClockwise = false;
            var clock = NewText("ClockText", ringBack, font, "", 22, TextAnchor.MiddleCenter, Color.white);
            Stretch(clock.rectTransform);
            var chipView = chip.gameObject.AddComponent<IconicChip>();
            var chipSo = new SerializedObject(chipView);
            chipSo.FindProperty("_helpButton").objectReferenceValue = help;
            chipSo.FindProperty("_ring").objectReferenceValue = ringImage;
            chipSo.FindProperty("_clockText").objectReferenceValue = clock;
            chipSo.FindProperty("_nameText").objectReferenceValue = nameText;
            chipSo.ApplyModifiedPropertiesWithoutUndo();
            chip.gameObject.SetActive(false);

            var view = NewRect("IconicWorldView", canvas).gameObject.AddComponent<IconicWorldView>();
            var so = new SerializedObject(view);
            so.FindProperty("_camera").objectReferenceValue = camera;
            so.FindProperty("_furniture").objectReferenceValue = furniture;
            so.FindProperty("_actors").objectReferenceValue = actors;
            so.FindProperty("_customerTemplate").objectReferenceValue = customerTemplate;
            so.FindProperty("_chipLayer").objectReferenceValue = chipLayer;
            so.FindProperty("_chipTemplate").objectReferenceValue = chipView;
            so.FindProperty("_intro").objectReferenceValue = intro;
            so.FindProperty("_game").objectReferenceValue = game;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static IconicIntroPopup BuildIntro(RectTransform canvas, Font font, Sprite sprite, Sprite knob, MiniGameLauncher game)
        {
            var root = NewRect("IconicIntroRoot", canvas);
            Stretch(root);
            AddImage(root, null, Dim, raycast: true);
            var box = NewRect("IconicIntroBox", root);
            Place(box, Center, Center, Vector2.zero, new Vector2(1100, 640));
            AddImage(box, sprite, CardColor, raycast: false);

            var portrait = NewRect("Portrait_PH_150x150", box);
            Place(portrait, TopLeft, TopLeft, new Vector2(50, -50), new Vector2(150, 150));
            var portraitImage = AddImage(portrait, knob, new Color(0.91f, 0.69f, 0.28f), raycast: false);
            portraitImage.type = Image.Type.Simple;
            var title = NewText("TitleText", box, font, "", 52, TextAnchor.MiddleLeft, DarkText);
            Place(title.rectTransform, TopLeft, TopLeft, new Vector2(240, -45), new Vector2(820, 70));
            title.fontStyle = FontStyle.Bold;
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 28;
            title.resizeTextMaxSize = 52;
            var level = NewText("LevelText", box, font, "", 34, TextAnchor.MiddleLeft, new Color(0.65f, 0.40f, 0.05f));
            Place(level.rectTransform, TopLeft, TopLeft, new Vector2(240, -120), new Vector2(400, 50));
            var pips = new Image[4];
            for (var i = 0; i < pips.Length; i++)
            {
                var pip = NewRect($"Pip{i}", box);
                Place(pip, TopLeft, TopLeft, new Vector2(660 + i * 46, -128), new Vector2(34, 34));
                pips[i] = AddImage(pip, sprite, new Color(0.80f, 0.80f, 0.82f), raycast: false);
            }
            var points = NewText("PointsText", box, font, "", 30, TextAnchor.MiddleLeft, SoftText);
            Place(points.rectTransform, TopLeft, TopLeft, new Vector2(240, -170), new Vector2(500, 44));
            var rule = NewText("RuleText", box, font, "", 36, TextAnchor.MiddleCenter, DarkText);
            Place(rule.rectTransform, TopCenter, TopCenter, new Vector2(0, -250), new Vector2(980, 130));
            var reward = NewText("RewardText", box, font, "", 34, TextAnchor.MiddleCenter, new Color(0.15f, 0.50f, 0.25f));
            Place(reward.rectTransform, TopCenter, TopCenter, new Vector2(0, -400), new Vector2(980, 50));
            var play = RestaurantSceneBuilder.LabelButton("PlayButton", box, sprite, font, "iconic.play", PlayGreen, new Vector2(0.28f, 0), new Vector2(0, 40), new Vector2(380, 100));
            var later = RestaurantSceneBuilder.LabelButton("LaterButton", box, sprite, font, "iconic.later", GreyButton, new Vector2(0.72f, 0), new Vector2(0, 40), new Vector2(380, 100));
            CenterOnAnchor(play);
            CenterOnAnchor(later);
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var popup = NewRect("IconicIntroPopup", canvas).gameObject.AddComponent<IconicIntroPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_portrait").objectReferenceValue = portraitImage;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_levelText").objectReferenceValue = level;
            so.FindProperty("_pointsText").objectReferenceValue = points;
            SetRefs(so.FindProperty("_pips"), pips);
            so.FindProperty("_ruleText").objectReferenceValue = rule;
            so.FindProperty("_rewardText").objectReferenceValue = reward;
            so.FindProperty("_playButton").objectReferenceValue = play;
            so.FindProperty("_laterButton").objectReferenceValue = later;
            so.FindProperty("_game").objectReferenceValue = game;
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        private static MemoryGameScreen BuildGameScreen(RectTransform canvas, Font font, Sprite sprite, Sprite knob)
        {
            var root = NewRect("MemoryGameRoot", canvas);
            Stretch(root);
            AddImage(root, null, ScreenColor, raycast: true);

            // Thanh trên: tên khách, giờ, lượt, nút Thoát.
            var name = NewText("NameText", root, font, "", 44, TextAnchor.MiddleLeft, Gold);
            Place(name.rectTransform, TopLeft, TopLeft, new Vector2(60, -25), new Vector2(620, 70));
            name.fontStyle = FontStyle.Bold;
            var time = NewText("TimeText", root, font, "", 44, TextAnchor.MiddleCenter, Color.white);
            Place(time.rectTransform, TopCenter, TopCenter, new Vector2(-150, -25), new Vector2(300, 70));
            var turns = NewText("TurnsText", root, font, "", 44, TextAnchor.MiddleCenter, Color.white);
            Place(turns.rectTransform, TopCenter, TopCenter, new Vector2(170, -25), new Vector2(360, 70));
            var quit = RestaurantSceneBuilder.LabelButton("QuitButton", root, sprite, font, "iconic.quit", GreyButton, TopRight, new Vector2(-40, -20), new Vector2(220, 80));

            // Lưới 4 cột × 3 hàng thẻ 200×200, cách 30. Mặt sau Card_PH_96x96 (hình vuông có sẵn), mặt trước là hình món lấy từ Dish_*.
            var cards = new Button[12];
            var faces = new Image[12];
            for (var i = 0; i < cards.Length; i++)
            {
                var card = NewRect("Card_PH_96x96", root);
                Place(card, Center, Center, new Vector2((i % 4 - 1.5f) * 230f, 20f + (1 - i / 4) * 230f), new Vector2(200, 200));
                var image = AddImage(card, sprite, ButtonColor, raycast: true);
                cards[i] = card.gameObject.AddComponent<Button>();
                cards[i].targetGraphic = image;
                cards[i].transition = Selectable.Transition.None;
                var face = NewRect("Face", card);
                Place(face, Center, Center, Vector2.zero, new Vector2(140, 140));
                faces[i] = AddImage(face, sprite, Color.white, raycast: false);
                faces[i].type = Image.Type.Simple;
                faces[i].preserveAspect = true;
                face.gameObject.SetActive(false);
            }

            // Mẫu hình món: nằm dưới object tắt nên không hiện; thẻ id n lấy sprite và màu của mẫu n.
            var tilesRoot = NewRect("Tiles", root);
            var tiles = new Image[Tiles.Length];
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = NewRect(Tiles[i].Name, tilesRoot);
                Place(tile, Center, Center, Vector2.zero, new Vector2(96, 96));
                var tileSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>(Tiles[i].Sprite) ?? sprite;
                tiles[i] = AddImage(tile, tileSprite, Tiles[i].Color, raycast: false);
                tiles[i].type = Image.Type.Simple;
            }
            tilesRoot.gameObject.SetActive(false);

            // Hộp xác nhận thoát.
            var confirm = NewRect("QuitConfirm", root);
            Stretch(confirm);
            AddImage(confirm, null, Dim, raycast: true);
            var confirmBox = NewRect("Box", confirm);
            Place(confirmBox, Center, Center, Vector2.zero, new Vector2(860, 360));
            AddImage(confirmBox, sprite, CardColor, raycast: false);
            var confirmText = NewLabel("Text", confirmBox, font, "iconic.quit_confirm", 40, TextAnchor.MiddleCenter, DarkText);
            Place(confirmText.rectTransform, TopCenter, TopCenter, new Vector2(0, -40), new Vector2(780, 120));
            var yes = RestaurantSceneBuilder.LabelButton("YesButton", confirmBox, sprite, font, "iconic.quit_yes", Warning, new Vector2(0.27f, 0), new Vector2(0, 40), new Vector2(340, 100));
            var no = RestaurantSceneBuilder.LabelButton("NoButton", confirmBox, sprite, font, "iconic.quit_no", PlayGreen, new Vector2(0.73f, 0), new Vector2(0, 40), new Vector2(340, 100));
            CenterOnAnchor(yes);
            CenterOnAnchor(no);
            confirm.gameObject.SetActive(false);

            // Bảng kết quả (mockup 4 phải).
            var result = NewRect("ResultRoot", root);
            Stretch(result);
            AddImage(result, null, Dim, raycast: true);
            var resultBox = NewRect("Box", result);
            Place(resultBox, Center, Center, Vector2.zero, new Vector2(900, 560));
            AddImage(resultBox, sprite, CardColor, raycast: false);
            var resultTitle = NewText("TitleText", resultBox, font, "", 76, TextAnchor.MiddleCenter, PlayGreen);
            Place(resultTitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(800, 100));
            resultTitle.fontStyle = FontStyle.Bold;
            var resultLine = NewText("LineText", resultBox, font, "", 38, TextAnchor.MiddleCenter, DarkText);
            Place(resultLine.rectTransform, TopCenter, TopCenter, new Vector2(0, -150), new Vector2(820, 70));
            var resultAffinity = NewText("AffinityText", resultBox, font, "", 36, TextAnchor.MiddleCenter, new Color(0.65f, 0.40f, 0.05f));
            Place(resultAffinity.rectTransform, TopCenter, TopCenter, new Vector2(0, -235), new Vector2(820, 60));
            var levelUp = NewText("LevelUpText", resultBox, font, "", 44, TextAnchor.MiddleCenter, new Color(0.75f, 0.30f, 0.65f));
            Place(levelUp.rectTransform, TopCenter, TopCenter, new Vector2(0, -310), new Vector2(820, 70));
            levelUp.fontStyle = FontStyle.Bold;
            var resultClose = RestaurantSceneBuilder.LabelButton("CloseButton", resultBox, sprite, font, "common.close", ButtonColor, BottomCenter, new Vector2(0, 40), new Vector2(380, 100));
            result.gameObject.SetActive(false);

            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var screen = NewRect("MemoryGameScreen", canvas).gameObject.AddComponent<MemoryGameScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_nameText").objectReferenceValue = name;
            so.FindProperty("_timeText").objectReferenceValue = time;
            so.FindProperty("_turnsText").objectReferenceValue = turns;
            so.FindProperty("_quitButton").objectReferenceValue = quit;
            so.FindProperty("_quitConfirm").objectReferenceValue = confirm.gameObject;
            so.FindProperty("_quitYesButton").objectReferenceValue = yes;
            so.FindProperty("_quitNoButton").objectReferenceValue = no;
            SetRefs(so.FindProperty("_cards"), cards);
            SetRefs(so.FindProperty("_faces"), faces);
            SetRefs(so.FindProperty("_tiles"), tiles);
            so.FindProperty("_resultRoot").objectReferenceValue = result.gameObject;
            so.FindProperty("_resultTitle").objectReferenceValue = resultTitle;
            so.FindProperty("_resultLine").objectReferenceValue = resultLine;
            so.FindProperty("_resultAffinity").objectReferenceValue = resultAffinity;
            so.FindProperty("_resultLevelUp").objectReferenceValue = levelUp;
            so.FindProperty("_resultClose").objectReferenceValue = resultClose;
            so.ApplyModifiedPropertiesWithoutUndo();
            return screen;
        }

        private static MiniGameLauncher BuildLauncher(RectTransform canvas, MemoryGameScreen memory, ConnectGameScreen connect, WordleGameScreen wordle)
        {
            var launcher = NewRect("MiniGameLauncher", canvas).gameObject.AddComponent<MiniGameLauncher>();
            var so = new SerializedObject(launcher);
            var ids = so.FindProperty("_ids");
            ids.arraySize = 3;
            ids.GetArrayElementAtIndex(0).stringValue = "memory";
            ids.GetArrayElementAtIndex(1).stringValue = "connect";
            ids.GetArrayElementAtIndex(2).stringValue = "wordle";
            SetRefs(so.FindProperty("_screens"), new Object[] { memory, connect, wordle });
            so.ApplyModifiedPropertiesWithoutUndo();
            return launcher;
        }

        // Màn Nối cặp (mockup 5): lưới 8×6 ô 130×110 cách 150×130, mỗi ô là hình món (Image). Mẫu hình món Tile_*_PH_96x96 nằm dưới object tắt.
        private static ConnectGameScreen BuildConnectScreen(RectTransform canvas, Font font, Sprite sprite, Sprite knob)
        {
            var host = NewRect("ConnectGameScreen", canvas);
            var root = NewRect("ConnectGameRoot", canvas);
            Stretch(root);
            AddImage(root, null, ScreenColor, raycast: true);
            var cells = new Button[ConnectCols * ConnectRows];
            var faces = new Image[cells.Length];
            for (var i = 0; i < cells.Length; i++)
            {
                var cell = NewRect("Cell", root);
                Place(cell, Center, Center, new Vector2((i % ConnectCols - (ConnectCols - 1) / 2f) * 150f, ((ConnectRows - 1) / 2f - i / ConnectCols) * 130f), new Vector2(130, 110));
                var image = AddImage(cell, sprite, new Color(0.96f, 0.93f, 0.80f), raycast: true);
                cells[i] = cell.gameObject.AddComponent<Button>();
                cells[i].targetGraphic = image;
                cells[i].transition = Selectable.Transition.None;
                var face = NewRect("Face", cell);
                Place(face, Center, Center, Vector2.zero, new Vector2(84, 84));
                faces[i] = AddImage(face, sprite, Color.white, raycast: false);
                faces[i].type = Image.Type.Simple;
                faces[i].preserveAspect = true;
            }
            var tiles = BuildTiles(root, "ConnectTile_");
            var frame = BuildFrame(host.gameObject, root, font, sprite);
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var screen = host.gameObject.AddComponent<ConnectGameScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_frame").objectReferenceValue = frame;
            SetRefs(so.FindProperty("_cells"), cells);
            SetRefs(so.FindProperty("_faces"), faces);
            SetRefs(so.FindProperty("_tiles"), tiles);
            so.ApplyModifiedPropertiesWithoutUndo();
            return screen;
        }

        // Màn Wordle (mockup 5): 6 hàng × 5 ô chữ 100×92 cách 120×105, bàn phím 3 hàng bên dưới. Ô chữ là nội dung trò nên dùng Text.
        private static WordleGameScreen BuildWordleScreen(RectTransform canvas, Font font, Sprite sprite)
        {
            var host = NewRect("WordleGameScreen", canvas);
            var root = NewRect("WordleGameRoot", canvas);
            Stretch(root);
            AddImage(root, null, ScreenColor, raycast: true);
            var backs = new Image[30];
            var letters = new Text[30];
            for (var i = 0; i < backs.Length; i++)
            {
                var tile = NewRect("Tile", root);
                Place(tile, Center, Center, new Vector2(-240f + i % 5 * 120f, 354f - i / 5 * 105f), new Vector2(100, 92));
                backs[i] = AddImage(tile, sprite, new Color(0.93f, 0.93f, 0.93f), raycast: false);
                letters[i] = NewText("Letter", tile, font, "", 52, TextAnchor.MiddleCenter, DarkText);
                Stretch(letters[i].rectTransform);
                letters[i].fontStyle = FontStyle.Bold;
            }
            var message = NewText("MessageText", root, font, "", 28, TextAnchor.MiddleCenter, Gold);
            Place(message.rectTransform, Center, Center, new Vector2(0, -233), new Vector2(900, 34));

            // Bàn phím QWERTY: hàng 10, 9, rồi Enter + 7 + Xoá.
            const string rows = "QWERTYUIOP ASDFGHJKL ZXCVBNM";
            var keys = new Button[26];
            var rowY = -288f;
            foreach (var row in rows.Split(' '))
            {
                for (var k = 0; k < row.Length; k++)
                {
                    var x = (k - (row.Length - 1) / 2f) * 112f;
                    var key = NewButton($"Key_{row[k]}", root, sprite, font, row[k].ToString(), new Color(0.78f, 0.80f, 0.86f), Center, new Vector2(x, rowY), new Vector2(100, 76));
                    key.GetComponentInChildren<Text>().color = DarkText;
                    keys[row[k] - 'A'] = key;
                }
                rowY -= 85f;
            }
            var enter = NewButton("Key_Enter", root, sprite, font, "OK", PlayGreen, Center, new Vector2(-477f, -458f), new Vector2(170, 76));
            var back = NewButton("Key_Back", root, sprite, font, "<", GreyButton, Center, new Vector2(477f, -458f), new Vector2(170, 76));
            var frame = BuildFrame(host.gameObject, root, font, sprite);
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var screen = host.gameObject.AddComponent<WordleGameScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("_frame").objectReferenceValue = frame;
            SetRefs(so.FindProperty("_tileBacks"), backs);
            SetRefs(so.FindProperty("_tileLetters"), letters);
            SetRefs(so.FindProperty("_letterKeys"), keys);
            so.FindProperty("_enterKey").objectReferenceValue = enter;
            so.FindProperty("_backKey").objectReferenceValue = back;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.ApplyModifiedPropertiesWithoutUndo();
            return screen;
        }

        // Mẫu hình món: nằm dưới object tắt nên không hiện; ô id n lấy sprite và màu của mẫu n.
        private static Image[] BuildTiles(RectTransform root, string prefix)
        {
            var tilesRoot = NewRect("Tiles", root);
            var tiles = new Image[Tiles.Length];
            for (var i = 0; i < tiles.Length; i++)
            {
                var tile = NewRect(prefix + Tiles[i].Name.Substring("Dish_".Length), tilesRoot);
                Place(tile, Center, Center, Vector2.zero, new Vector2(96, 96));
                tiles[i] = AddImage(tile, AssetDatabase.GetBuiltinExtraResource<Sprite>(Tiles[i].Sprite), Tiles[i].Color, raycast: false);
                tiles[i].type = Image.Type.Simple;
            }
            tilesRoot.gameObject.SetActive(false);
            return tiles;
        }

        // Khung chung của Nối cặp và Wordle: thanh trên, hộp xác nhận thoát, bảng kết quả (cùng bố cục Lật hình).
        private static MiniGameFrame BuildFrame(GameObject host, RectTransform root, Font font, Sprite sprite)
        {
            var name = NewText("NameText", root, font, "", 44, TextAnchor.MiddleLeft, Gold);
            Place(name.rectTransform, TopLeft, TopLeft, new Vector2(60, -25), new Vector2(620, 70));
            name.fontStyle = FontStyle.Bold;
            var time = NewText("TimeText", root, font, "", 44, TextAnchor.MiddleCenter, Color.white);
            Place(time.rectTransform, TopCenter, TopCenter, new Vector2(-150, -25), new Vector2(300, 70));
            var info = NewText("InfoText", root, font, "", 44, TextAnchor.MiddleCenter, Color.white);
            Place(info.rectTransform, TopCenter, TopCenter, new Vector2(170, -25), new Vector2(360, 70));
            var quit = RestaurantSceneBuilder.LabelButton("QuitButton", root, sprite, font, "iconic.quit", GreyButton, TopRight, new Vector2(-40, -20), new Vector2(220, 80));

            var confirm = NewRect("QuitConfirm", root);
            Stretch(confirm);
            AddImage(confirm, null, Dim, raycast: true);
            var confirmBox = NewRect("Box", confirm);
            Place(confirmBox, Center, Center, Vector2.zero, new Vector2(860, 360));
            AddImage(confirmBox, sprite, CardColor, raycast: false);
            var confirmText = NewLabel("Text", confirmBox, font, "iconic.quit_confirm", 40, TextAnchor.MiddleCenter, DarkText);
            Place(confirmText.rectTransform, TopCenter, TopCenter, new Vector2(0, -40), new Vector2(780, 120));
            var yes = RestaurantSceneBuilder.LabelButton("YesButton", confirmBox, sprite, font, "iconic.quit_yes", Warning, new Vector2(0.27f, 0), new Vector2(0, 40), new Vector2(340, 100));
            var no = RestaurantSceneBuilder.LabelButton("NoButton", confirmBox, sprite, font, "iconic.quit_no", PlayGreen, new Vector2(0.73f, 0), new Vector2(0, 40), new Vector2(340, 100));
            CenterOnAnchor(yes);
            CenterOnAnchor(no);
            confirm.gameObject.SetActive(false);

            var result = NewRect("ResultRoot", root);
            Stretch(result);
            AddImage(result, null, Dim, raycast: true);
            var resultBox = NewRect("Box", result);
            Place(resultBox, Center, Center, Vector2.zero, new Vector2(900, 560));
            AddImage(resultBox, sprite, CardColor, raycast: false);
            var resultTitle = NewText("TitleText", resultBox, font, "", 76, TextAnchor.MiddleCenter, PlayGreen);
            Place(resultTitle.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(800, 100));
            resultTitle.fontStyle = FontStyle.Bold;
            var resultLine = NewText("LineText", resultBox, font, "", 38, TextAnchor.MiddleCenter, DarkText);
            Place(resultLine.rectTransform, TopCenter, TopCenter, new Vector2(0, -150), new Vector2(820, 70));
            var resultAffinity = NewText("AffinityText", resultBox, font, "", 36, TextAnchor.MiddleCenter, new Color(0.65f, 0.40f, 0.05f));
            Place(resultAffinity.rectTransform, TopCenter, TopCenter, new Vector2(0, -235), new Vector2(820, 60));
            var levelUp = NewText("LevelUpText", resultBox, font, "", 44, TextAnchor.MiddleCenter, new Color(0.75f, 0.30f, 0.65f));
            Place(levelUp.rectTransform, TopCenter, TopCenter, new Vector2(0, -310), new Vector2(820, 70));
            levelUp.fontStyle = FontStyle.Bold;
            var resultClose = RestaurantSceneBuilder.LabelButton("CloseButton", resultBox, sprite, font, "common.close", ButtonColor, BottomCenter, new Vector2(0, 40), new Vector2(380, 100));
            result.gameObject.SetActive(false);

            var frame = host.AddComponent<MiniGameFrame>();
            var so = new SerializedObject(frame);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_nameText").objectReferenceValue = name;
            so.FindProperty("_timeText").objectReferenceValue = time;
            so.FindProperty("_infoText").objectReferenceValue = info;
            so.FindProperty("_quitButton").objectReferenceValue = quit;
            so.FindProperty("_quitConfirm").objectReferenceValue = confirm.gameObject;
            so.FindProperty("_quitYesButton").objectReferenceValue = yes;
            so.FindProperty("_quitNoButton").objectReferenceValue = no;
            so.FindProperty("_resultRoot").objectReferenceValue = result.gameObject;
            so.FindProperty("_resultTitle").objectReferenceValue = resultTitle;
            so.FindProperty("_resultLine").objectReferenceValue = resultLine;
            so.FindProperty("_resultAffinity").objectReferenceValue = resultAffinity;
            so.FindProperty("_resultLevelUp").objectReferenceValue = levelUp;
            so.FindProperty("_resultClose").objectReferenceValue = resultClose;
            so.ApplyModifiedPropertiesWithoutUndo();
            return frame;
        }

        // Dấu đỏ "Mới" góc trên-phải của một dòng/thẻ (hình tạm `StoryNewBadge_PH_90x50`).
        internal static RectTransform BuildNewBadge(string name, RectTransform parent, Font font, Sprite sprite, Vector2 position, Vector2 size, int fontSize)
        {
            var badge = NewRect(name, parent);
            Place(badge, TopRight, TopRight, position, size);
            AddImage(badge, sprite, new Color(0.85f, 0.15f, 0.15f), raycast: false);
            var label = NewLabel("Text", badge, font, "story.badge_new", fontSize, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);
            return badge;
        }

        // Trình phát visual novel dùng chung: nền mờ chạm để sang dòng, chân dung trái (_PH), hộp thoại dưới, nút Bỏ qua. Vẽ trên mọi trang (cuối canvas).
        internal static StoryPlayerPopup BuildStoryPlayer(RectTransform canvas, Font font, Sprite sprite)
        {
            var root = NewRect("StoryPlayerRoot", canvas);
            Stretch(root);
            var dim = AddImage(root, null, Dim, raycast: true);
            var tap = root.gameObject.AddComponent<Button>();
            tap.targetGraphic = dim;
            tap.transition = Selectable.Transition.None;
            var portrait = NewRect("StoryPortrait_PH_420x560", root);
            Place(portrait, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(120, 300), new Vector2(420, 560));
            var portraitImage = AddImage(portrait, sprite, new Color(0.91f, 0.69f, 0.28f), raycast: false);
            var box = NewRect("StoryBox", root);
            Place(box, BottomCenter, BottomCenter, new Vector2(0, 60), new Vector2(1500, 300));
            AddImage(box, sprite, CardColor, raycast: false);
            var speaker = NewText("SpeakerText", box, font, "", 44, TextAnchor.MiddleLeft, Warning);
            Place(speaker.rectTransform, TopLeft, TopLeft, new Vector2(40, -20), new Vector2(900, 60));
            speaker.fontStyle = FontStyle.Bold;
            var body = NewText("BodyText", box, font, "", 38, TextAnchor.UpperLeft, DarkText);
            Place(body.rectTransform, TopLeft, TopLeft, new Vector2(40, -90), new Vector2(1420, 190));
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 22;
            body.resizeTextMaxSize = 38;
            var skip = RestaurantSceneBuilder.LabelButton("StorySkipButton", root, sprite, font, "iconic.story_skip", GreyButton, TopRight, new Vector2(-40, -30), new Vector2(220, 80));
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var popup = NewRect("StoryPlayerPopup", canvas).gameObject.AddComponent<StoryPlayerPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_tapButton").objectReferenceValue = tap;
            so.FindProperty("_skipButton").objectReferenceValue = skip;
            so.FindProperty("_portrait").objectReferenceValue = portraitImage;
            so.FindProperty("_speakerText").objectReferenceValue = speaker;
            so.FindProperty("_bodyText").objectReferenceValue = body;
            so.ApplyModifiedPropertiesWithoutUndo();
            CafeBuilder.StageStory(root, popup, font, sprite);
            return popup;
        }

        private static EventPopup BuildEvent(RectTransform canvas, Font font, Sprite sprite)
        {
            var root = NewRect("EventPopupRoot", canvas);
            Stretch(root);
            AddImage(root, null, Dim, raycast: true);
            var box = NewRect("EventPopupBox", root);
            Place(box, Center, Center, Vector2.zero, new Vector2(1200, 700));
            AddImage(box, sprite, CardColor, raycast: false);
            var title = NewText("TitleText", box, font, "", 56, TextAnchor.MiddleCenter, DarkText);
            Place(title.rectTransform, TopCenter, TopCenter, new Vector2(0, -30), new Vector2(900, 80));
            title.fontStyle = FontStyle.Bold;
            var line = NewText("LineText", box, font, "", 34, TextAnchor.MiddleCenter, SoftText);
            Place(line.rectTransform, TopCenter, TopCenter, new Vector2(0, -115), new Vector2(1100, 60));
            var timer = NewText("TimerText", box, font, "", 30, TextAnchor.MiddleRight, new Color(0.75f, 0.30f, 0.10f));
            Place(timer.rectTransform, TopRight, TopRight, new Vector2(-30, -20), new Vector2(240, 40));
            var buttons = new Button[3];
            var texts = new Text[3];
            for (var i = 0; i < 3; i++)
            {
                buttons[i] = NewButton($"ChoiceButton{i}", box, sprite, font, "", ButtonColor, TopCenter, new Vector2(0, -200 - i * 125), new Vector2(1040, 110));
                texts[i] = buttons[i].GetComponentInChildren<Text>();
                texts[i].fontSize = 34;
                texts[i].resizeTextForBestFit = true;
                texts[i].resizeTextMinSize = 20;
                texts[i].resizeTextMaxSize = 34;
            }
            var message = NewText("MessageText", box, font, "", 32, TextAnchor.MiddleCenter, Warning);
            Place(message.rectTransform, BottomCenter, BottomCenter, new Vector2(0, 25), new Vector2(1000, 50));
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var popup = NewRect("EventPopup", canvas).gameObject.AddComponent<EventPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_lineText").objectReferenceValue = line;
            so.FindProperty("_timerText").objectReferenceValue = timer;
            so.FindProperty("_messageText").objectReferenceValue = message;
            SetRefs(so.FindProperty("_choiceButtons"), buttons);
            SetRefs(so.FindProperty("_choiceTexts"), texts);
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }

        // Place đặt pivot = anchor; nút ở anchor x lẻ cần pivot giữa để tâm nút nằm đúng anchor.
        private static void CenterOnAnchor(Button button) => ((RectTransform)button.transform).pivot = new Vector2(0.5f, 0f);

        private static void SetRefs(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
