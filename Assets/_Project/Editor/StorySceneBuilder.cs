using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using Object = UnityEngine.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Màn Cốt truyện và popup "Cốt truyện mới!" (spec redesign 8.1, mockup 10–13): hub 1 thẻ lớn + 3 thẻ nhỏ, trang Khách quen 3 cột × 4 đoạn,
    // trang rỗng (Màn đánh, Nhân vật), popup mở khoá. Hình tạm `<Tên>_PH_<w>x<h>`, tên object duy nhất (L-064), chữ tối trên nền sáng.
    internal static class StorySceneBuilder
    {
        private static readonly Color Bg = new(0.61f, 0.72f, 0.83f);
        private static readonly Color Header = new(0.35f, 0.31f, 0.66f);
        private static readonly Color Card = new(1f, 1f, 1f, 0.96f);
        private static readonly Color Dark = new(0.13f, 0.13f, 0.20f);
        private static readonly Color Soft = new(0.27f, 0.33f, 0.40f);
        private static readonly Color Muted = new(0.47f, 0.50f, 0.55f);
        private static readonly Color Brown = new(0.65f, 0.40f, 0.05f);
        private static readonly Color Blue = new(0.20f, 0.44f, 0.85f);
        private static readonly Color Green = new(0.18f, 0.54f, 0.23f);
        private static readonly Color Grey = new(0.62f, 0.64f, 0.70f);
        private static readonly Color ArtColor = new(0.55f, 0.66f, 0.80f);
        private static readonly Color Dim = new(0f, 0f, 0f, 0.65f);
        private static readonly Vector2 TopLeft = new(0, 1);
        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 Center = new(0.5f, 0.5f);

        // Panel của ô Cốt truyện: root phủ màn dưới thanh dưới, ba "trang" (hub, Khách quen, rỗng) bật/tắt bởi StoryHubView.
        internal static (RectTransform Panel, StoryHubView View) BuildHub(RectTransform canvas, Font font, Sprite sprite, Sprite knob, StoryPlayerPopup player)
        {
            var (root, box) = RestaurantSceneBuilder.PageFrame(canvas, "StoryPanel", "StoryPanelBox", Bg);
            var bgArt = NewRect("StoryBG_PH_1920x1080", box);
            Stretch(bgArt);
            AddImage(bgArt, null, Bg, raycast: false);

            // Khung nội dung 1920×960 (dưới thanh dưới): màn hẹp hơn 16:9 thì co đều để không mất cột phải (FitWidthScale như Mail).
            var frame = NewRect("StoryFrame", box);
            frame.anchorMin = frame.anchorMax = frame.pivot = TopLeft;
            frame.anchoredPosition = Vector2.zero;
            frame.sizeDelta = new Vector2(1920, 960);
            var fit = box.gameObject.AddComponent<FitWidthScale>();
            fit.Content = frame;
            fit.DesignHeight = 960f;

            // --- Hub ---
            var hub = NewRect("StoryHubRoot", frame);
            Stretch(hub);
            var character = NewRect("StoryCharacter_PH_420x420", hub);
            Place(character, TopLeft, TopLeft, new Vector2(60, -300), new Vector2(420, 420));
            AddImage(character, knob, new Color(0.62f, 0.71f, 0.82f), raycast: false);
            var title = HeaderChip(hub, "StoryTitleChip", font, "story.hub_title", new Vector2(20, -20), new Vector2(440, 80));

            var battle = BigCard(hub, font, sprite, out var battleChip, out var battleBadge);
            var chars = SmallCard(hub, 0, "StoryCharsCard", "story.card_chars", "story.card_chars_desc", font, sprite, locked: false, new Color(0.65f, 0.67f, 0.72f), out _, out _, out _);
            var regulars = SmallCard(hub, 1, "StoryRegularsCard", "story.card_regulars", "story.card_regulars_desc", font, sprite, locked: false, Green, out var regDesc, out var regChip, out var regBadge);
            var events = SmallCard(hub, 2, "StoryEventsCard", "story.card_events", "story.card_events_desc", font, sprite, locked: true, Grey, out _, out _, out _);
            _ = title;

            // --- Khách quen ---
            var regularsRoot = NewRect("StoryRegularsRoot", frame);
            Stretch(regularsRoot);
            var regularsBack = BackAndTitle(regularsRoot, "StoryRegularsBackButton", "story.page_regulars", font, sprite);
            var columns = new StoryGuestColumn[3];
            for (var i = 0; i < columns.Length; i++) columns[i] = BuildColumn(regularsRoot, i, font, sprite, knob);
            var regularsPage = regularsRoot.gameObject.AddComponent<StoryRegularsPage>();
            var pageSo = new SerializedObject(regularsPage);
            SetRefs(pageSo.FindProperty("_columns"), columns);
            pageSo.FindProperty("_player").objectReferenceValue = player;
            pageSo.ApplyModifiedPropertiesWithoutUndo();

            // --- Trang rỗng ---
            var emptyRoot = NewRect("StoryEmptyRoot", frame);
            Stretch(emptyRoot);
            var emptyBack = BackAndTitle(emptyRoot, "StoryEmptyBackButton", null, font, sprite, out var emptyTitle);
            var emptyCard = NewRect("StoryEmptyCard", emptyRoot);
            Place(emptyCard, TopLeft, TopLeft, new Vector2(460, -300), new Vector2(1000, 380));
            AddImage(emptyCard, sprite, Card, raycast: false);
            var emptyHeading = NewLabel("StoryEmptyHeading", emptyCard, font, "story.empty_title", 56, TextAnchor.MiddleCenter, Dark);
            emptyHeading.fontStyle = FontStyle.Bold;
            Place(emptyHeading.rectTransform, TopLeft, TopLeft, new Vector2(40, -60), new Vector2(920, 90));
            var emptyMessage = NewText("StoryEmptyMessage", emptyCard, font, "", 30, TextAnchor.MiddleCenter, Soft);
            Place(emptyMessage.rectTransform, TopLeft, TopLeft, new Vector2(40, -170), new Vector2(920, 80));

            // --- Màn đánh (mockup B1) ---
            var battleRoot = NewRect("StoryBattleRoot", frame);
            Stretch(battleRoot);
            var battleBack = BackAndTitle(battleRoot, "StoryBattleBackButton", "story.page_battle", font, sprite);
            var battlePage = BuildBattlePage(battleRoot, font, sprite, player);
            regularsRoot.gameObject.SetActive(false);
            emptyRoot.gameObject.SetActive(false);
            battleRoot.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<StoryHubView>();
            var so = new SerializedObject(view);
            so.FindProperty("_hubRoot").objectReferenceValue = hub.gameObject;
            so.FindProperty("_regularsRoot").objectReferenceValue = regularsRoot.gameObject;
            so.FindProperty("_emptyRoot").objectReferenceValue = emptyRoot.gameObject;
            so.FindProperty("_battleCard").objectReferenceValue = battle;
            so.FindProperty("_charsCard").objectReferenceValue = chars;
            so.FindProperty("_regularsCard").objectReferenceValue = regulars;
            so.FindProperty("_eventsCard").objectReferenceValue = events;
            so.FindProperty("_regularsDescText").objectReferenceValue = regDesc;
            so.FindProperty("_regularsChipText").objectReferenceValue = regChip;
            so.FindProperty("_regularsBadge").objectReferenceValue = regBadge;
            so.FindProperty("_regularsBack").objectReferenceValue = regularsBack;
            so.FindProperty("_emptyBack").objectReferenceValue = emptyBack;
            so.FindProperty("_emptyPageTitle").objectReferenceValue = emptyTitle;
            so.FindProperty("_emptyMessage").objectReferenceValue = emptyMessage;
            so.FindProperty("_regularsPage").objectReferenceValue = regularsPage;
            so.FindProperty("_battleRoot").objectReferenceValue = battleRoot.gameObject;
            so.FindProperty("_battleBack").objectReferenceValue = battleBack;
            so.FindProperty("_battlePage").objectReferenceValue = battlePage;
            so.FindProperty("_battleChipText").objectReferenceValue = battleChip;
            so.FindProperty("_battleBadge").objectReferenceValue = battleBadge;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return (root, view);
        }

        private static RectTransform HeaderChip(RectTransform parent, string name, Font font, string key, Vector2 position, Vector2 size)
        {
            var chip = NewRect(name, parent);
            Place(chip, TopLeft, TopLeft, new Vector2(position.x, position.y), size);
            AddImage(chip, null, Header, raycast: false);
            var label = key == null ? NewText("Text", chip, font, "", 38, TextAnchor.MiddleCenter, Color.white) : NewLabel("Text", chip, font, key, 38, TextAnchor.MiddleCenter, Color.white);
            label.fontStyle = FontStyle.Bold;
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = 44;
            return chip;
        }

        private static Button BackAndTitle(RectTransform parent, string backName, string titleKey, Font font, Sprite sprite) =>
            BackAndTitle(parent, backName, titleKey, font, sprite, out _);

        private static Button BackAndTitle(RectTransform parent, string backName, string titleKey, Font font, Sprite sprite, out Text titleText)
        {
            var back = RestaurantSceneBuilder.LabelButton(backName, parent, sprite, font, "hub.back", Blue, TopLeft, new Vector2(20, -20), new Vector2(200, 80));
            var chip = HeaderChip(parent, parent.name + "Title", font, titleKey, new Vector2(240, -20), new Vector2(520, 80));
            titleText = chip.GetComponentInChildren<Text>();
            return back;
        }

        private static Button BigCard(RectTransform parent, Font font, Sprite sprite, out Text chipText, out GameObject badge)
        {
            var card = NewRect("StoryBattleCard", parent);
            Place(card, TopLeft, TopLeft, new Vector2(600, -150), new Vector2(1240, 400));
            var image = AddImage(card, sprite, Card, raycast: true);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var art = NewRect("StoryCardBig_PH_520x360", card);
            Place(art, TopLeft, TopLeft, new Vector2(20, -20), new Vector2(520, 360));
            AddImage(art, null, ArtColor, raycast: false);
            var heading = NewLabel("StoryBattleTitle", card, font, "story.card_battle", 60, TextAnchor.MiddleLeft, Dark);
            heading.fontStyle = FontStyle.Bold;
            Place(heading.rectTransform, TopLeft, TopLeft, new Vector2(570, -50), new Vector2(640, 90));
            var desc = NewLabel("StoryBattleDesc", card, font, "story.card_battle_desc", 30, TextAnchor.UpperLeft, Soft);
            Place(desc.rectTransform, TopLeft, TopLeft, new Vector2(570, -150), new Vector2(640, 110));
            chipText = Chip(card, "StoryBattleChip", null, font, sprite, new Vector2(570, -310), new Vector2(300, 60), 26, Green);
            var badgeRect = IconicSceneBuilder.BuildNewBadge("StoryBattleNewBadge_PH_90x50", card, font, sprite, new Vector2(-10, -10), new Vector2(90, 50), 28);
            badge = badgeRect.gameObject;
            badge.SetActive(false);
            return button;
        }

        private static Button SmallCard(RectTransform parent, int index, string name, string titleKey, string descKey, Font font, Sprite sprite, bool locked,
            Color chipColor, out Text desc, out Text chipText, out GameObject badge)
        {
            var x = 600 + index * 420;
            var card = NewRect(name, parent);
            Place(card, TopLeft, TopLeft, new Vector2(x, -590), new Vector2(400, 330));
            var image = AddImage(card, sprite, Card, raycast: true);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var art = NewRect($"StoryCardSmall{index}_PH_380x170", card);
            Place(art, TopLeft, TopLeft, new Vector2(10, -10), new Vector2(380, 170));
            AddImage(art, null, ArtColor, raycast: false);
            var heading = NewLabel(name + "Title", card, font, titleKey, 42, TextAnchor.MiddleLeft, Dark);
            heading.fontStyle = FontStyle.Bold;
            Place(heading.rectTransform, TopLeft, TopLeft, new Vector2(15, -190), new Vector2(370, 60));
            desc = index == 1 ? NewText(name + "Desc", card, font, "", 24, TextAnchor.MiddleLeft, Soft) : NewLabel(name + "Desc", card, font, descKey, 24, TextAnchor.MiddleLeft, Soft);
            Place(desc.rectTransform, TopLeft, TopLeft, new Vector2(15, -250), new Vector2(370, 36));
            desc.resizeTextForBestFit = true;
            desc.resizeTextMinSize = 16;
            desc.resizeTextMaxSize = 24;
            chipText = Chip(card, name + "Chip", locked ? "story.chip_soon" : index == 1 ? null : "story.chip_empty", font, sprite, new Vector2(15, -288), new Vector2(260, 36), 22, chipColor);
            badge = null;
            if (index == 1)
            {
                var badgeRect = IconicSceneBuilder.BuildNewBadge("StoryNewBadge_PH_90x50", card, font, sprite, new Vector2(-10, -10), new Vector2(90, 50), 28);
                badge = badgeRect.gameObject;
                badge.SetActive(false);
            }
            if (locked)
            {
                var dim = NewRect(name + "Dim", card);
                Stretch(dim);
                AddImage(dim, null, new Color(0f, 0f, 0f, 0.55f), raycast: false);
                var soon = NewLabel(name + "DimText", dim, font, "story.chip_soon", 44, TextAnchor.MiddleCenter, Color.white);
                Stretch(soon.rectTransform);
            }
            return button;
        }

        private static Text Chip(RectTransform parent, string name, string key, Font font, Sprite sprite, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var chip = NewRect(name, parent);
            Place(chip, TopLeft, TopLeft, position, size);
            AddImage(chip, sprite, color, raycast: false);
            var label = key == null ? NewText("Text", chip, font, "", fontSize, TextAnchor.MiddleCenter, Color.white) : NewLabel("Text", chip, font, key, fontSize, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = fontSize;
            return label;
        }

        // Trang Màn đánh: cột trái 2 tab chương, phải 10 dòng đoạn truyện chia 2 cột (mỗi cột 5 dòng).
        private static StoryBattlePage BuildBattlePage(RectTransform parent, Font font, Sprite sprite, StoryPlayerPopup player)
        {
            var tabs = new Button[2];
            var tabTexts = new Text[2];
            for (var c = 0; c < tabs.Length; c++)
            {
                tabs[c] = NewButton($"StoryChapterTab{c}", parent, sprite, font, "", new Color(0.45f, 0.47f, 0.55f), TopLeft, new Vector2(40, -140 - c * 130), new Vector2(380, 110));
                tabTexts[c] = tabs[c].GetComponentInChildren<Text>();
                tabTexts[c].fontSize = 32;
                tabTexts[c].resizeTextForBestFit = true;
                tabTexts[c].resizeTextMinSize = 18;
                tabTexts[c].resizeTextMaxSize = 32;
            }

            var rows = new StoryRowView[10];
            for (var i = 0; i < rows.Length; i++) rows[i] = BuildBattleRow(parent, i, font, sprite);
            var page = parent.gameObject.AddComponent<StoryBattlePage>();
            var so = new SerializedObject(page);
            SetRefs(so.FindProperty("_chapterTabs"), tabs);
            SetRefs(so.FindProperty("_chapterTabTexts"), tabTexts);
            SetRefs(so.FindProperty("_rows"), rows);
            so.FindProperty("_player").objectReferenceValue = player;
            so.ApplyModifiedPropertiesWithoutUndo();
            return page;
        }

        private static StoryRowView BuildBattleRow(RectTransform parent, int k, Font font, Sprite sprite)
        {
            var col = k / 5;
            var line = k % 5;
            var row = NewRect($"StoryBattleRow{k}", parent);
            Place(row, TopLeft, TopLeft, new Vector2(450 + col * 735, -140 - line * 160), new Vector2(715, 145));
            var back = AddImage(row, sprite, new Color(0.93f, 0.95f, 0.99f), raycast: false);
            var part = NewText("PartText", row, font, "", 26, TextAnchor.MiddleLeft, Muted);
            part.fontStyle = FontStyle.Bold;
            Place(part.rectTransform, TopLeft, TopLeft, new Vector2(15, -8), new Vector2(300, 36));
            var title = NewText("TitleText", row, font, "", 28, TextAnchor.UpperLeft, Dark);
            Place(title.rectTransform, TopLeft, TopLeft, new Vector2(15, -48), new Vector2(520, 88));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 16;
            title.resizeTextMaxSize = 28;
            var status = NewText("StatusText", row, font, "", 22, TextAnchor.MiddleCenter, Muted);
            Place(status.rectTransform, TopLeft, TopLeft, new Vector2(545, -40), new Vector2(160, 70));
            var play = NewButton($"StoryBattlePlay{k}", row, sprite, font, "", Blue, TopLeft, new Vector2(550, -40), new Vector2(150, 70));
            var playLabel = play.GetComponentInChildren<Text>();
            playLabel.fontSize = 28;
            playLabel.resizeTextForBestFit = true;
            playLabel.resizeTextMinSize = 16;
            playLabel.resizeTextMaxSize = 28;
            var badge = IconicSceneBuilder.BuildNewBadge($"StoryBattleRowNew{k}_PH_90x50", row, font, sprite, new Vector2(-170, -6), new Vector2(80, 40), 22);
            var view = row.gameObject.AddComponent<StoryRowView>();
            var so = new SerializedObject(view);
            so.FindProperty("_back").objectReferenceValue = back;
            so.FindProperty("_partText").objectReferenceValue = part;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_playButton").objectReferenceValue = play;
            so.FindProperty("_playLabel").objectReferenceValue = playLabel;
            so.FindProperty("_newBadge").objectReferenceValue = badge.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static StoryGuestColumn BuildColumn(RectTransform parent, int index, Font font, Sprite sprite, Sprite knob)
        {
            var x = 60 + index * 610;
            var column = NewRect($"StoryGuestColumn{index}", parent);
            Place(column, TopLeft, TopLeft, new Vector2(x, -130), new Vector2(580, 810));
            AddImage(column, sprite, Card, raycast: false);
            var portrait = NewRect($"StoryPortrait{index}_PH_140x140", column);
            Place(portrait, TopLeft, TopLeft, new Vector2(20, -20), new Vector2(140, 140));
            var portraitImage = AddImage(portrait, knob, new Color(0.91f, 0.69f, 0.28f), raycast: false);
            var name = NewText($"StoryGuestName{index}", column, font, "", 40, TextAnchor.MiddleLeft, Dark);
            name.fontStyle = FontStyle.Bold;
            Place(name.rectTransform, TopLeft, TopLeft, new Vector2(180, -25), new Vector2(380, 60));
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 22;
            name.resizeTextMaxSize = 40;
            var level = NewText($"StoryGuestLevel{index}", column, font, "", 28, TextAnchor.MiddleLeft, Brown);
            Place(level.rectTransform, TopLeft, TopLeft, new Vector2(180, -90), new Vector2(380, 44));
            var barBack = NewRect($"StoryBarBack{index}", column);
            Place(barBack, TopLeft, TopLeft, new Vector2(20, -175), new Vector2(540, 22));
            AddImage(barBack, sprite, new Color(0.85f, 0.87f, 0.92f), raycast: false);
            var fill = NewRect($"StoryBarFill{index}", barBack);
            Stretch(fill, 2);
            var fillImage = AddImage(fill, sprite, new Color(0.91f, 0.62f, 0.10f), raycast: false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = 0;
            var rows = new StoryRowView[IconicCustomerDefinition.StoryCount];
            for (var k = 0; k < rows.Length; k++) rows[k] = BuildRow(column, index, k, font, sprite);
            var view = column.gameObject.AddComponent<StoryGuestColumn>();
            var so = new SerializedObject(view);
            so.FindProperty("_portrait").objectReferenceValue = portraitImage;
            so.FindProperty("_nameText").objectReferenceValue = name;
            so.FindProperty("_levelText").objectReferenceValue = level;
            so.FindProperty("_bar").objectReferenceValue = fillImage;
            SetRefs(so.FindProperty("_rows"), rows);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static StoryRowView BuildRow(RectTransform column, int c, int k, Font font, Sprite sprite)
        {
            var row = NewRect($"StoryRow{c}_{k}", column);
            Place(row, TopLeft, TopLeft, new Vector2(20, -220 - k * 145), new Vector2(540, 125));
            var back = AddImage(row, sprite, new Color(0.93f, 0.95f, 0.99f), raycast: false);
            var part = NewText("PartText", row, font, "", 24, TextAnchor.MiddleLeft, Muted);
            Place(part.rectTransform, TopLeft, TopLeft, new Vector2(10, -10), new Vector2(260, 40));
            var title = NewText("TitleText", row, font, "", 30, TextAnchor.MiddleLeft, Dark);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, TopLeft, TopLeft, new Vector2(10, -60), new Vector2(380, 50));
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 30;
            var status = NewText("StatusText", row, font, "", 20, TextAnchor.MiddleRight, Muted);
            Place(status.rectTransform, TopLeft, TopLeft, new Vector2(375, -30), new Vector2(155, 65));
            var play = NewButton($"StoryPlay{c}_{k}", row, sprite, font, "", Blue, TopLeft, new Vector2(390, -30), new Vector2(140, 65));
            var playLabel = play.GetComponentInChildren<Text>();
            playLabel.fontSize = 26;
            playLabel.resizeTextForBestFit = true;
            playLabel.resizeTextMinSize = 16;
            playLabel.resizeTextMaxSize = 26;
            var badge = IconicSceneBuilder.BuildNewBadge($"StoryRowNew{c}_{k}_PH_90x50", row, font, sprite, new Vector2(-150, -8), new Vector2(80, 40), 22);
            var view = row.gameObject.AddComponent<StoryRowView>();
            var so = new SerializedObject(view);
            so.FindProperty("_back").objectReferenceValue = back;
            so.FindProperty("_partText").objectReferenceValue = part;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_statusText").objectReferenceValue = status;
            so.FindProperty("_playButton").objectReferenceValue = play;
            so.FindProperty("_playLabel").objectReferenceValue = playLabel;
            so.FindProperty("_newBadge").objectReferenceValue = badge.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Popup "Cốt truyện mới!" (mockup 13): hộp 800×540 giữa màn, vẽ trên thanh qua OverBar.
        internal static StoryUnlockPresenter BuildUnlockPopup(RectTransform canvas, Font font, Sprite sprite, Sprite knob, StoryPlayerPopup player, IconicIntroPopup intro)
        {
            var root = NewRect("StoryUnlockRoot", canvas);
            Stretch(root);
            AddImage(root, null, Dim, raycast: true);
            var box = NewRect("StoryUnlockBox_PH_800x540", root);
            Place(box, Center, Center, Vector2.zero, new Vector2(800, 540));
            AddImage(box, sprite, Card, raycast: false);
            var bar = NewRect("StoryUnlockTitleBar", box);
            Place(bar, TopLeft, TopLeft, Vector2.zero, new Vector2(800, 90));
            AddImage(bar, null, new Color(0.42f, 0.31f, 0.85f), raycast: false);
            var title = NewText("StoryUnlockTitle", bar, font, "", 44, TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            Stretch(title.rectTransform);
            var portrait = NewRect("StoryUnlockPortrait_PH_170x170", box);
            Place(portrait, TopLeft, TopLeft, new Vector2(40, -130), new Vector2(170, 170));
            var portraitImage = AddImage(portrait, knob, new Color(0.91f, 0.69f, 0.28f), raycast: false);
            var body = NewText("StoryUnlockBody", box, font, "", 30, TextAnchor.MiddleLeft, Dark);
            Place(body.rectTransform, TopLeft, TopLeft, new Vector2(230, -125), new Vector2(550, 80));
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 20;
            body.resizeTextMaxSize = 30;
            var line = NewText("StoryUnlockLine", box, font, "", 30, TextAnchor.MiddleLeft, Brown);
            line.fontStyle = FontStyle.Bold;
            Place(line.rectTransform, TopLeft, TopLeft, new Vector2(230, -215), new Vector2(550, 50));
            line.resizeTextForBestFit = true;
            line.resizeTextMinSize = 18;
            line.resizeTextMaxSize = 30;
            var need = NewText("StoryUnlockNeed", box, font, "", 24, TextAnchor.MiddleLeft, Muted);
            Place(need.rectTransform, TopLeft, TopLeft, new Vector2(230, -270), new Vector2(550, 40));
            var gift = NewText("StoryUnlockGift", box, font, "", 26, TextAnchor.MiddleLeft, Green);
            gift.fontStyle = FontStyle.Bold;
            Place(gift.rectTransform, TopLeft, TopLeft, new Vector2(230, -320), new Vector2(550, 44));
            gift.resizeTextForBestFit = true;
            gift.resizeTextMinSize = 16;
            gift.resizeTextMaxSize = 26;
            gift.gameObject.SetActive(false);
            var watch = RestaurantSceneBuilder.LabelButton("StoryUnlockWatchButton", box, sprite, font, "story.watch", Green, TopLeft, new Vector2(60, -390), new Vector2(320, 90));
            var cancel = RestaurantSceneBuilder.LabelButton("StoryUnlockCancelButton", box, sprite, font, "story.unlock_cancel", new Color(0.45f, 0.47f, 0.55f), TopLeft, new Vector2(420, -390), new Vector2(320, 90));
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var presenter = NewRect("StoryUnlockPresenter", canvas).gameObject.AddComponent<StoryUnlockPresenter>();
            var so = new SerializedObject(presenter);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_portrait").objectReferenceValue = portraitImage;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_bodyText").objectReferenceValue = body;
            so.FindProperty("_lineText").objectReferenceValue = line;
            so.FindProperty("_needText").objectReferenceValue = need;
            so.FindProperty("_giftText").objectReferenceValue = gift;
            so.FindProperty("_watchButton").objectReferenceValue = watch;
            so.FindProperty("_cancelButton").objectReferenceValue = cancel;
            so.FindProperty("_player").objectReferenceValue = player;
            so.FindProperty("_intro").objectReferenceValue = intro;
            so.ApplyModifiedPropertiesWithoutUndo();
            return presenter;
        }

        private static void SetRefs(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
