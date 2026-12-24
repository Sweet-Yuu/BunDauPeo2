using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.ChessBattleBuilder;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Màn Đội hình (spec Trận cờ 6, khung A và A2): dựng prefab trang, vá prefab Bản đồ (hộp thông tin màn mới) và vá Restaurant.unity tại chỗ (L-079).
    // Chạy lại được; ghi đè chỉnh tay trong prefab trang Đội hình và trong InfoRoot. Gọi khi Editor đóng:
    // unity run . -- -executeMethod BunDauPeo.EditorTools.FormationPrefabBuilder.Build
    public static class FormationPrefabBuilder
    {
        public const string PageName = "FormationPage_PH_1920x1080";
        public const string EntryName = "FormationButton_PH_110x110";
        private static readonly Color PageColor = Hex("#5d6f86");
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0f, 1f);

        public static string PagePath => RestaurantHierarchy.PrefabPath("Pages", PageName);

        [MenuItem("Tools/BunDauPeo/Rebuild Formation Page")]
        public static void Build()
        {
            ChessDataSetup.Ensure();
            BuildPagePrefab();
            PatchStageMapPrefab();
            PatchRestaurantScene();
            AssetDatabase.SaveAssets();
        }

        // ---- Prefab trang ----

        private static void BuildPagePrefab()
        {
            LoadAssets();
            var holder = new GameObject(PageName, typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                Stretch(holder);
                FillPage(holder);
                ProjectSetup.EnsureFolderPath(System.IO.Path.GetDirectoryName(PagePath));
                PrefabUtility.SaveAsPrefabAsset(holder.gameObject, PagePath);
            }
            finally
            {
                Object.DestroyImmediate(holder.gameObject);
            }
        }

        private static void FillPage(RectTransform holder)
        {
            var root = NewRect("FormationRoot", holder);
            Stretch(root);
            AddImage(root, null, PageColor, raycast: true);
            // Khung 1920×1080 co đều và canh giữa ở tỉ lệ khác.
            var frame = NewRect("Frame", root);
            At(frame, 0, 0, 1920, 1080);
            var fit = root.gameObject.AddComponent<FitWidthScale>();
            fit.Content = frame;
            fit.DesignHeight = 1080;
            fit.CenterVertically = true;

            var back = BackButton("BackButton", frame, UiSprite, UiFont.Load());
            var title = Label(frame, "Title", 750, 24, 420, 72, 48, TextAnchor.MiddleCenter, Color.white);
            title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<LocalizedText>().SetKey("formation.title");
            var stageLine = Label(frame, "StageLine", 1200, 24, 690, 72, 32, TextAnchor.MiddleRight, Color.white);

            var board = BuildBoard(frame, AssetDatabase.LoadAssetAtPath<GameObject>(PiecePrefabPath).GetComponent<ChessPieceView>(), 30, 130);
            var tint = Box((RectTransform)board.transform, "PlaceRowsTint_PH_900x300", 0, 4 * Cell, 6 * Cell, 2 * Cell, null, Hex("#3f9bff40"));
            tint.transform.SetSiblingIndex(1);
            var boardDrag = board.gameObject.AddComponent<FormationDrag>();

            var filters = new Object[7];
            for (var i = 0; i < filters.Length; i++)
            {
                var filter = Push(frame, "ClassFilter_PH_124x68", 964 + i * 132, 130, 124, 68, TopBox);
                var key = i == 0 ? "formation.filter_all" : $"chess.class_{((Rules.ChessClass)i).ToString().ToLowerInvariant()}";
                BattleSceneBuilder.Localized(filter, key);
                var label = filter.GetComponentInChildren<Text>();
                label.fontSize = 28;
                Fit(label, 16);
                filters[i] = filter;
            }

            var (scroll, grid) = BuildCardList(frame);
            var card = BuildCard(grid, scroll);

            var counterBox = Box(frame, "SlotCounter_PH_440x110", 964, 906, 440, 110, UiSprite, TopBox);
            var counter = Label(counterBox.rectTransform, "Text", 10, 5, 420, 100, 30, TextAnchor.MiddleCenter, Color.white);
            Fit(counter, 18);
            var start = Push(frame, "StartButton_PH_460x110", 1424, 906, 460, 110, Green);
            var startLabel = start.GetComponentInChildren<Text>();
            startLabel.supportRichText = true;
            var message = Label(frame, "MessageText", 964, 1022, 920, 50, 28, TextAnchor.MiddleCenter, Hex("#ffe14a"));
            Fit(message, 18);

            var info = BuildInfoPanel(frame);

            var ghost = Box(frame, "DragCat_PH_150x140", 0, 0, 150, 140, null, new Color(1f, 1f, 1f, 0.85f));
            Place(ghost.rectTransform, TopLeft, Center, Vector2.zero, new Vector2(150, 140));
            ghost.type = Image.Type.Simple;
            ghost.preserveAspect = true;
            ghost.enabled = false;
            root.gameObject.SetActive(false);

            ProjectSetup.Apply(holder.gameObject.AddComponent<FormationPage>(), so =>
            {
                so.FindProperty("_root").objectReferenceValue = root.gameObject;
                so.FindProperty("_characters").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath);
                so.FindProperty("_backButton").objectReferenceValue = back;
                so.FindProperty("_stageLine").objectReferenceValue = stageLine;
                so.FindProperty("_board").objectReferenceValue = board;
                so.FindProperty("_boardDrag").objectReferenceValue = boardDrag;
                so.FindProperty("_ghost").objectReferenceValue = ghost;
                ProjectSetup.SetObjects(so.FindProperty("_filters"), filters);
                so.FindProperty("_cardGrid").objectReferenceValue = grid;
                so.FindProperty("_cardTemplate").objectReferenceValue = card;
                so.FindProperty("_scroll").objectReferenceValue = scroll;
                so.FindProperty("_counter").objectReferenceValue = counter;
                so.FindProperty("_message").objectReferenceValue = message;
                so.FindProperty("_startButton").objectReferenceValue = start;
                so.FindProperty("_startLabel").objectReferenceValue = startLabel;
                so.FindProperty("_info").objectReferenceValue = info;
            });
        }

        private static (ScrollRect Scroll, RectTransform Grid) BuildCardList(RectTransform frame)
        {
            var view = NewRect("CardList", frame);
            At(view, 964, 212, 924, 680);
            view.gameObject.AddComponent<RectMask2D>();
            var grid = NewRect("Content", view);
            grid.anchorMin = new Vector2(0f, 1f);
            grid.anchorMax = new Vector2(1f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.sizeDelta = Vector2.zero;
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(176, 212);
            layout.spacing = new Vector2(11, 12);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            grid.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = grid;
            scroll.viewport = view;
            scroll.horizontal = false;
            ConfigureScroll(scroll);
            return (scroll, grid);
        }

        private static FormationCardView BuildCard(RectTransform grid, ScrollRect scroll)
        {
            var button = Push(grid, "CharacterCard_PH_176x212", 0, 0, 176, 212, Color.white);
            Object.DestroyImmediate(button.GetComponentInChildren<Text>().gameObject);
            button.transition = Selectable.Transition.None;
            var rect = (RectTransform)button.transform;
            var picture = Box(rect, "CatPicture_PH_140x120", 18, 10, 140, 120, null, Color.white);
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            var name = Label(rect, "Name", 6, 132, 164, 42, 28, TextAnchor.MiddleCenter, Ink);
            Fit(name, 16);
            var classText = Label(rect, "Class", 6, 174, 164, 32, 24, TextAnchor.MiddleCenter, Ink);
            Fit(classText, 16);
            var tag = Box(rect, "PlacedTag_PH_96x36", 74, 6, 96, 36, UiSprite, Green);
            var tagText = Label(tag.rectTransform, "Text", 2, 0, 92, 36, 22, TextAnchor.MiddleCenter, Color.white);
            Fit(tagText, 14);
            tagText.gameObject.AddComponent<LocalizedText>().SetKey("formation.placed");
            tag.gameObject.SetActive(false);

            var drag = button.gameObject.AddComponent<FormationDrag>();
            ProjectSetup.Apply(drag, so => so.FindProperty("_scroll").objectReferenceValue = scroll);
            var view = button.gameObject.AddComponent<FormationCardView>();
            ProjectSetup.Apply(view, so =>
            {
                so.FindProperty("_button").objectReferenceValue = button;
                so.FindProperty("_drag").objectReferenceValue = drag;
                so.FindProperty("_back").objectReferenceValue = button.targetGraphic;
                so.FindProperty("_picture").objectReferenceValue = picture;
                so.FindProperty("_name").objectReferenceValue = name;
                so.FindProperty("_classText").objectReferenceValue = classText;
                so.FindProperty("_placedTag").objectReferenceValue = tag.gameObject;
            });
            button.gameObject.SetActive(false);
            return view;
        }

        private static UnitInfoPanel BuildInfoPanel(RectTransform frame)
        {
            var holder = NewRect("UnitInfo", frame);
            Stretch(holder);
            var root = NewRect("UnitInfoRoot", holder);
            Stretch(root);
            var outside = root.gameObject.AddComponent<Button>();
            outside.targetGraphic = AddImage(root, null, new Color(0f, 0f, 0f, 0.35f), raycast: true);
            outside.transition = Selectable.Transition.None;

            var border = Box(root, "UnitInfoPanel_PH_920x920", 964, 120, 920, 920, UiSprite, Border);
            // Chạm trong hộp không được tính là chạm ra ngoài.
            border.raycastTarget = true;
            border.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
            var box = border.rectTransform;
            Inside(box, Panel);
            var picture = Box(box, "CatPicture_PH_220x220", 24, 24, 220, 220, null, Color.white);
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            var name = Label(box, "Name", 264, 24, 540, 64, 44, TextAnchor.MiddleLeft, Ink);
            name.fontStyle = FontStyle.Bold;
            Fit(name, 24);
            var classLine = Label(box, "ClassLine", 264, 94, 620, 44, 30, TextAnchor.MiddleLeft, Ink);
            Fit(classLine, 18);
            var statLine = Label(box, "StatLine", 264, 144, 620, 100, 30, TextAnchor.UpperLeft, Ink);
            Fit(statLine, 18);
            var moveLine = Label(box, "MoveLine", 30, 256, 860, 80, 30, TextAnchor.MiddleLeft, Ink);
            Fit(moveLine, 18);

            var icons = new Object[4];
            var names = new Object[4];
            var lines = new Object[4];
            for (var i = 0; i < 4; i++)
            {
                var row = Box(box, "UnitInfoSkillRow_PH_860x130", 30, 346 + i * 140, 860, 130, UiSprite, Color.white).rectTransform;
                var icon = Box(row, "SkillIcon_PH_110x110", 10, 10, 110, 110, null, Color.white);
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
                var skillName = Label(row, "Name", 134, 4, 716, 44, 30, TextAnchor.MiddleLeft, Ink);
                skillName.fontStyle = FontStyle.Bold;
                var skillLine = Label(row, "Line", 134, 48, 716, 78, 26, TextAnchor.UpperLeft, Ink);
                Fit(skillLine, 16);
                icons[i] = icon;
                names[i] = skillName;
                lines[i] = skillLine;
            }

            var close = Push(box, "CloseButton", 816, 20, 84, 76, Grey);
            close.GetComponentInChildren<Text>().text = "X";
            root.gameObject.SetActive(false);

            var panel = holder.gameObject.AddComponent<UnitInfoPanel>();
            ProjectSetup.Apply(panel, so =>
            {
                so.FindProperty("_root").objectReferenceValue = root.gameObject;
                so.FindProperty("_frame").objectReferenceValue = border;
                so.FindProperty("_picture").objectReferenceValue = picture;
                so.FindProperty("_name").objectReferenceValue = name;
                so.FindProperty("_classLine").objectReferenceValue = classLine;
                so.FindProperty("_statLine").objectReferenceValue = statLine;
                so.FindProperty("_moveLine").objectReferenceValue = moveLine;
                ProjectSetup.SetObjects(so.FindProperty("_skillIcons"), icons);
                ProjectSetup.SetObjects(so.FindProperty("_skillNames"), names);
                ProjectSetup.SetObjects(so.FindProperty("_skillLines"), lines);
                so.FindProperty("_closeButton").objectReferenceValue = close;
                so.FindProperty("_outsideButton").objectReferenceValue = outside;
            });
            return panel;
        }

        // ---- Nối vào Lobby ----

        internal static FormationEntryButton BuildEntryButton(RectTransform lobbyHud)
        {
            LoadAssets();
            var button = RestaurantSceneBuilder.BuildColumnButton(lobbyHud, EntryName, "FormationIcon_PH_44x44", "formation.title", 2, UiFont.Load(), UiSprite, Knob);
            var entry = button.gameObject.AddComponent<FormationEntryButton>();
            ProjectSetup.Apply(entry, so => so.FindProperty("_button").objectReferenceValue = button);
            return entry;
        }

        // Đặt trang vào scene (thay bản cũ nếu có) và nối mọi ô trỏ ra ngoài prefab.
        internal static void PlacePage(RectTransform parent, HubNav hub, StageMapView stageMap, FormationEntryButton entry)
        {
            var page = parent.GetComponentInChildren<FormationPage>(true);
            if (page == null)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PagePath) == null) BuildPagePrefab();
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PagePath), parent);
                page = instance.GetComponent<FormationPage>();
            }

            ProjectSetup.Apply(page, so => so.FindProperty("_hub").objectReferenceValue = hub);
            ProjectSetup.Apply(stageMap, so => so.FindProperty("_formation").objectReferenceValue = page);
            ProjectSetup.Apply(entry, so => so.FindProperty("_page").objectReferenceValue = page);
            ProjectSetup.Apply(hub, so =>
            {
                var pages = so.FindProperty("_pages");
                for (var i = 0; i < pages.arraySize; i++)
                    if (pages.GetArrayElementAtIndex(i).objectReferenceValue == page) return;
                pages.InsertArrayElementAtIndex(pages.arraySize);
                pages.GetArrayElementAtIndex(pages.arraySize - 1).objectReferenceValue = page;
            });
        }

        private static void PatchStageMapPrefab()
        {
            var path = RestaurantHierarchy.PrefabPath("Pages", "StageMapPanel_PH_1920x1080");
            var contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                StageSelectSceneBuilder.FillInfoPopup(contents.GetComponentInChildren<StageInfoPopup>(true));
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void PatchRestaurantScene()
        {
            var scene = EditorSceneManager.OpenScene(ProjectSetup.RestaurantScenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var existing = all.FirstOrDefault(t => t.name == EntryName);
            // Nút đã có trong scene thì giữ: user có thể đã dời chỗ.
            FormationEntryButton entry;
            if (existing != null) entry = existing.GetComponent<FormationEntryButton>();
            else
            {
                entry = BuildEntryButton((RectTransform)all.Single(t => t.name == "LobbyHud"));
                // Cột nút trong scene đã chỉnh tay: đặt ngay dưới nút Kho đồ, cách một khoảng cột.
                var above = (RectTransform)all.Single(t => t.name == "InventoryButton_PH_110x110");
                ((RectTransform)entry.transform).anchoredPosition = above.anchoredPosition - new Vector2(0f, above.sizeDelta.y + RestaurantSceneBuilder.ColumnGap);
                entry.transform.SetSiblingIndex(above.GetSiblingIndex() + 1);
            }

            var pages = (RectTransform)all.Single(t => t.name == "Pages" && t.parent != null && t.parent.GetComponent<Canvas>() != null);
            PlacePage(pages, all.Select(t => t.GetComponent<HubNav>()).Single(h => h != null), all.Select(t => t.GetComponent<StageMapView>()).Single(m => m != null), entry);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
