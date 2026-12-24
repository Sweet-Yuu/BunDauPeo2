using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Dựng scene ChessBattle và prefab quân cờ theo mockup khung B, B2, C, I. Toạ độ là góc trên trái trên khung 1920×1080.
    // Scene riêng, không đụng scene Battle cũ: trận cũ còn chạy tới Task 13 của kế hoạch Trận cờ.
    internal static class ChessBattleBuilder
    {
        public const string PiecePrefabPath = "Assets/_Project/UI/Prefabs/new/Combat/ChessPiece_PH.prefab";
        internal const float Cell = 150f;

        private static readonly Color Background = Hex("#5d6f86");
        private static readonly Color LightCell = Hex("#e9dcc0");
        private static readonly Color DarkCell = Hex("#b99a6b");
        internal static readonly Color TopBox = Hex("#2d3a4d");
        internal static readonly Color Panel = Hex("#f4efe4");
        internal static readonly Color Border = Hex("#c98a3a");
        internal static readonly Color Ink = Hex("#2b2b2b");
        private static readonly Color StatusInk = Hex("#a8500a");
        internal static readonly Color BarBack = Hex("#3a3a3a");
        private static readonly Color Yellow = Hex("#ffe14a");
        internal static readonly Color Green = Hex("#2fae5f");
        internal static readonly Color Grey = Hex("#7a8596");
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0f, 1f);

        private static Sprite _sprite;
        private static Sprite _knob;
        private static Font _font;

        // Dựng lại từ đầu: `unity run . -- -executeMethod BunDauPeo.EditorTools.ChessBattleBuilder.Rebuild` (Editor đóng).
        public static void Rebuild() => Create(ProjectSetup.ChessBattleScenePath);

        public static void Create(string scenePath)
        {
            var mode = Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);

            // Nạp sau NewScene (L-002): Single dỡ asset không được scene nào dùng.
            LoadAssets();
            var piece = BuildPiecePrefab();

            CreateCamera(scene);
            CreateEventSystem(scene);
            var canvas = CreateCanvas(scene);
            // Expand: màn hẹp hay rộng hơn 16:9 đều thấy trọn khung 1920×1080 ở giữa.
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var back = NewRect("Background", canvas);
            Stretch(back);
            AddImage(back, null, Background, raycast: false);
            var frame = NewRect("Frame", canvas);
            Place(frame, Center, Center, Vector2.zero, new Vector2(1920, 1080));

            var view = frame.gameObject.AddComponent<ChessBattleView>();
            var board = BuildBoard(frame, piece, 510, 130);
            var player = BuildPlayer(frame, board);
            var so = new SerializedObject(view);
            Set(so, "_characters", AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath));
            Set(so, "_board", board);
            Set(so, "_player", player);
            Set(so, "_card", BuildCard(frame));
            Set(so, "_skills", BuildSkillPanel(frame));
            BuildTopBar(frame, so);
            BuildNotice(frame, so);
            BuildBox(canvas, so);
            so.ApplyModifiedPropertiesWithoutUndo();

            FxBuilder.AddLayer(canvas, withHooks: false);
            UiArt.Apply(scene);
            ProjectSetup.EnsureFolderPath(System.IO.Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(scene, scenePath);
            if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
        }

        // Gọi trước mọi hàm dựng bên dưới; builder khác (Đội hình, thông tin màn) dùng chung các hàm này.
        internal static Sprite UiSprite => _sprite;
        internal static Sprite Knob => _knob;

        internal static void LoadAssets()
        {
            _sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            _font = UiFont.Load();
        }

        // ---- Quân cờ ----

        // Khung một ô 150×150. Không có biểu tượng class (user): class chỉ ghi bằng chữ ở ô thông tin.
        private static ChessPieceView BuildPiecePrefab()
        {
            ProjectSetup.EnsureFolderPath(System.IO.Path.GetDirectoryName(PiecePrefabPath));
            var root = new GameObject("ChessPiece_PH", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                var rect = (RectTransform)root.transform;
                Place(rect, TopLeft, Center, Vector2.zero, new Vector2(Cell, Cell));
                var group = root.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;

                var pedestal = Box(rect, "PieceBase_PH_102x28", 24, 94, 102, 28, _knob, Color.white);
                pedestal.type = Image.Type.Simple;
                var picture = Box(rect, "CatPicture_PH_130x114", 10, 0, 130, 114, FirstFrame("CatIdle_PH"), Color.white);
                picture.type = Image.Type.Simple;
                picture.preserveAspect = true;
                // Lật quanh giữa hình.
                Place(picture.rectTransform, TopLeft, Center, new Vector2(75, -57), new Vector2(130, 114));
                var frames = picture.gameObject.AddComponent<FramePlayer>();
                Assign(frames, "_image", picture);

                var hpFill = Bar(rect, "PieceHp", 20, 126, 110, 14);
                var badge = Box(rect, "StatusBadge_PH_36x36", 112, 4, 36, 36, _knob, TopBox);
                badge.type = Image.Type.Simple;
                var badgeText = Label(badge.rectTransform, "BadgeText", 0, 0, 36, 36, 22, TextAnchor.MiddleCenter, Color.white);

                var view = root.AddComponent<ChessPieceView>();
                var so = new SerializedObject(view);
                Set(so, "_group", group);
                Set(so, "_base", pedestal);
                Set(so, "_picture", picture);
                Set(so, "_frames", frames);
                Set(so, "_hpFill", hpFill);
                Set(so, "_badge", badge.gameObject);
                Set(so, "_badgeText", badgeText);
                so.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, PiecePrefabPath).GetComponent<ChessPieceView>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Sprite FirstFrame(string clip)
        {
            var asset = AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.ClipPath(clip));
            return asset != null && asset.Frames.Count > 0 ? asset.Frames[0] : null;
        }

        // ---- Bàn cờ ----

        internal static ChessBoardView BuildBoard(RectTransform frame, ChessPieceView piece, float x, float y)
        {
            var root = NewRect("Board", frame);
            At(root, x, y, 6 * Cell, 6 * Cell);
            var cellLayer = Layer(root, "Cells");
            var pieceLayer = Layer(root, "Pieces");
            var fxLayer = Layer(root, "Effects");

            var cells = new Object[36];
            for (var i = 0; i < cells.Length; i++)
            {
                int column = i % 6, row = i / 6;
                var rect = NewRect($"Cell_{column}_{row}", cellLayer);
                Place(rect, TopLeft, Center, new Vector2((column + 0.5f) * Cell, -(5 - row + 0.5f) * Cell), new Vector2(Cell, Cell));
                var image = AddImage(rect, null, (column + row) % 2 == 0 ? DarkCell : LightCell, raycast: true);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                var range = Mark(rect, "RangeTint_PH_150x150", 150, null, Hex("#ffd84a55"));
                var area = Mark(rect, "AreaTint_PH_150x150", 150, null, Hex("#ff6a00aa"));
                var dot = Mark(rect, "MoveDot_PH_54x54", 54, _knob, Hex("#2fae5fcc"));
                dot.type = Image.Type.Simple;
                var attack = Mark(rect, "AttackFrame_PH_150x150", 150, _sprite, Hex("#e23b3b"));
                attack.fillCenter = false;
                var cell = rect.gameObject.AddComponent<ChessCellView>();
                var cellSo = new SerializedObject(cell);
                Set(cellSo, "_button", button);
                Set(cellSo, "_moveDot", dot);
                Set(cellSo, "_attackFrame", attack);
                Set(cellSo, "_rangeTint", range);
                Set(cellSo, "_areaTint", area);
                cellSo.ApplyModifiedPropertiesWithoutUndo();
                cells[i] = cell;
            }

            var fxRect = NewRect("FxTemplate_PH_170x170", fxLayer);
            Place(fxRect, TopLeft, Center, Vector2.zero, new Vector2(170, 170));
            var fxImage = AddImage(fxRect, FirstFrame("FxHit_PH"), Color.white, raycast: false);
            fxImage.type = Image.Type.Simple;
            var fx = fxRect.gameObject.AddComponent<FramePlayer>();
            Assign(fx, "_image", fxImage);
            fxRect.gameObject.SetActive(false);

            var number = NewText("FloatTemplate", fxLayer, _font, "0", 44, TextAnchor.MiddleCenter, Color.white);
            Place(number.rectTransform, TopLeft, Center, Vector2.zero, new Vector2(200, 60));
            // Bàn màu sáng nên số bay cần viền tối mới đọc được.
            number.gameObject.AddComponent<Outline>().effectColor = Ink;
            number.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<ChessBoardView>();
            var so = new SerializedObject(view);
            ProjectSetup.SetObjects(so.FindProperty("_cells"), cells);
            Set(so, "_piecePrefab", piece);
            Set(so, "_pieceLayer", pieceLayer);
            Set(so, "_fxTemplate", fx);
            Set(so, "_floatTemplate", number);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Image Mark(RectTransform cell, string name, float size, Sprite sprite, Color color)
        {
            var rect = NewRect(name, cell);
            Place(rect, Center, Center, Vector2.zero, new Vector2(size, size));
            var image = AddImage(rect, sprite, color, raycast: false);
            image.enabled = false;
            return image;
        }

        private static ChessEventPlayer BuildPlayer(RectTransform frame, ChessBoardView board)
        {
            var player = NewRect("EventPlayer", frame).gameObject.AddComponent<ChessEventPlayer>();
            var so = new SerializedObject(player);
            Set(so, "_board", board);
            foreach (var name in new[] { "Dust", "Hit", "Crit", "Smoke", "Stun", "Promote" })
                Set(so, "_" + name.ToLowerInvariant(), AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath(name)));
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        // ---- Hai cột ----

        private static ChessUnitCard BuildCard(RectTransform frame)
        {
            var holder = NewRect("UnitCard", frame);
            At(holder, 30, 130, 420, 450);
            var border = Box(holder, "UnitCard_PH_420x450", 0, 0, 420, 450, _sprite, Border);
            var root = border.rectTransform;
            Inside(root, Panel);
            var picture = Box(root, "UnitCat_PH_190x190", 115, 14, 190, 190, FirstFrame("CatIdle_PH"), Color.white);
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            Place(picture.rectTransform, TopLeft, Center, new Vector2(210, -109), new Vector2(190, 190));
            var name = Label(root, "UnitName", 20, 206, 380, 46, 34, TextAnchor.MiddleCenter, Ink);
            var hp = Bar(root, "UnitHp", 30, 258, 360, 22);
            var classLine = Label(root, "ClassLine", 20, 290, 380, 38, 26, TextAnchor.MiddleCenter, Ink);
            var stats = Label(root, "StatLine", 20, 328, 380, 38, 26, TextAnchor.MiddleCenter, Ink);
            var status = Label(root, "StatusLine", 20, 370, 380, 68, 24, TextAnchor.MiddleCenter, StatusInk);
            Fit(status, 16);

            var card = holder.gameObject.AddComponent<ChessUnitCard>();
            var so = new SerializedObject(card);
            Set(so, "_root", root.gameObject);
            Set(so, "_frame", border);
            Set(so, "_picture", picture);
            Set(so, "_name", name);
            Set(so, "_hpFill", hp);
            Set(so, "_classLine", classLine);
            Set(so, "_statLine", stats);
            Set(so, "_statusLine", status);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static ChessSkillPanel BuildSkillPanel(RectTransform frame)
        {
            var root = NewRect("SkillPanel", frame);
            At(root, 1470, 130, 420, 720);
            var skills = new Object[4];
            for (var i = 0; i < 4; i++) skills[i] = BuildSkill(root, i);

            var viewOnly = NewLabel("ViewOnly", root, _font, "chess.view_only", 28, TextAnchor.MiddleCenter, Color.white);
            At(viewOnly.rectTransform, 0, 650, 420, 50);

            var detail = NewRect("SkillDetail", root);
            At(detail, 0, 0, 420, 430);
            var box = Box(detail, "SkillDetail_PH_420x300", 0, 0, 420, 300, _sprite, Border);
            Inside(box.rectTransform, Panel);
            var name = Label(box.rectTransform, "DetailName", 20, 16, 380, 50, 34, TextAnchor.MiddleCenter, Ink);
            var text = Label(box.rectTransform, "DetailText", 24, 74, 372, 208, 26, TextAnchor.UpperLeft, Ink);
            Fit(text, 18);
            var cancel = Push(detail, "CancelButton_PH_200x100", 0, 330, 200, 100, Grey);
            var use = Push(detail, "UseButton_PH_200x100", 220, 330, 200, 100, Green);
            BattleSceneBuilder.Localized(use, "chess.use");
            detail.gameObject.SetActive(false);

            var panel = root.gameObject.AddComponent<ChessSkillPanel>();
            var so = new SerializedObject(panel);
            ProjectSetup.SetObjects(so.FindProperty("_skills"), skills);
            Set(so, "_viewOnly", viewOnly.gameObject);
            Set(so, "_detail", detail.gameObject);
            Set(so, "_detailName", name);
            Set(so, "_detailText", text);
            Set(so, "_useButton", use);
            Set(so, "_cancelButton", cancel);
            Set(so, "_cancelLabel", cancel.GetComponentInChildren<Text>());
            so.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static ChessSkillButton BuildSkill(RectTransform parent, int index)
        {
            var root = NewRect($"SkillButton{index}", parent);
            At(root, 0, index * 160, 420, 146);
            var border = Box(root, "SkillButton_PH_420x146", 0, 0, 420, 146, _sprite, index == 3 ? Hex("#d9a21a") : Border);
            border.raycastTarget = true;
            var back = Inside(border.rectTransform, Color.white);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            // Trạng thái chờ đã có màu xám riêng; để Button nhuộm thêm thì chữ khó đọc.
            button.transition = Selectable.Transition.None;
            var icon = Box(root, "SkillIcon_PH_110x110", 18, 18, 110, 110, null, Color.white);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            var wait = Label(root, "WaitText", 18, 18, 110, 110, 64, TextAnchor.MiddleCenter, Ink);
            var name = Label(root, "SkillName", 140, 10, 268, 36, 28, TextAnchor.MiddleLeft, Ink);
            Fit(name, 20);
            var line = Label(root, "SkillLine", 140, 52, 268, 86, 20, TextAnchor.UpperLeft, Ink);
            Fit(line, 15);

            var view = root.gameObject.AddComponent<ChessSkillButton>();
            var so = new SerializedObject(view);
            Set(so, "_button", button);
            Set(so, "_back", back);
            Set(so, "_icon", icon);
            Set(so, "_wait", wait);
            Set(so, "_name", name);
            Set(so, "_line", line);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ---- Thanh trên, thông báo, hộp ----

        private static void BuildTopBar(RectTransform frame, SerializedObject view)
        {
            var counter = Box(frame, "TurnCounter_PH_200x72", 30, 24, 200, 72, _sprite, TopBox);
            Set(view, "_turnCounter", Label(counter.rectTransform, "TurnText", 0, 0, 200, 72, 40, TextAnchor.MiddleCenter, Color.white));
            var banner = Box(frame, "TurnBanner_PH_420x72", 750, 24, 420, 72, _sprite, Hex("#2f6fd0"));
            Set(view, "_turnBanner", banner);
            Set(view, "_turnBannerText", Label(banner.rectTransform, "BannerText", 0, 0, 420, 72, 36, TextAnchor.MiddleCenter, Color.white));
            var speed = Push(frame, "SpeedButton_PH_100x72", 1670, 24, 100, 72, Yellow);
            var speedLabel = speed.GetComponentInChildren<Text>();
            speedLabel.color = Ink;
            Set(view, "_speedButton", speed);
            Set(view, "_speedLabel", speedLabel);
            var pause = Push(frame, "PauseButton_PH_100x72", 1790, 24, 100, 72, TopBox);
            // Hai vạch dọc vẽ bằng Image, khỏi phụ thuộc font có ký tự tạm dừng hay không.
            Box((RectTransform)pause.transform, "PauseBarLeft", 34, 18, 10, 36, null, Color.white);
            Box((RectTransform)pause.transform, "PauseBarRight", 56, 18, 10, 36, null, Color.white);
            Set(view, "_pauseButton", pause);
        }

        private static void BuildNotice(RectTransform frame, SerializedObject view)
        {
            var bar = Box(frame, "NoticeBar_PH_900x110", 510, 244, 900, 110, _sprite, Hex("#1d2734ee"));
            Set(view, "_notice", bar.gameObject);
            Set(view, "_noticeText", Label(bar.rectTransform, "NoticeText", 0, 0, 900, 110, 44, TextAnchor.MiddleCenter, Color.white));
            bar.gameObject.SetActive(false);
        }

        private static void BuildBox(RectTransform canvas, SerializedObject view)
        {
            var root = NewRect("EndBox", canvas);
            Stretch(root);
            AddImage(root, null, new Color(0f, 0f, 0f, 0.65f), raycast: true);
            var box = NewRect("EndBox_PH_900x420", root);
            Place(box, Center, Center, Vector2.zero, new Vector2(900, 420));
            AddImage(box, _sprite, TopBox, raycast: false);
            Set(view, "_boxText", Label(box, "EndText", 40, 40, 820, 200, 60, TextAnchor.MiddleCenter, Color.white));
            var resume = Push(box, "ContinueButton_PH_340x110", 80, 270, 340, 110, Green);
            BattleSceneBuilder.Localized(resume, "common.continue");
            var leave = Push(box, "LeaveButton_PH_340x110", 480, 270, 340, 110, Grey);
            BattleSceneBuilder.Localized(leave, "combat.back_short");
            Set(view, "_box", root.gameObject);
            Set(view, "_continueButton", resume);
            Set(view, "_leaveButton", leave);
            root.gameObject.SetActive(false);
        }

        // ---- Tiện ích ----

        internal static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var c) ? c : throw new System.ArgumentException(html);

        internal static void At(RectTransform rect, float x, float y, float w, float h) => Place(rect, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        private static RectTransform Layer(RectTransform parent, string name)
        {
            var rect = NewRect(name, parent);
            Stretch(rect);
            return rect;
        }

        internal static Image Box(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite, Color color)
        {
            var rect = NewRect(name, parent);
            At(rect, x, y, w, h);
            return AddImage(rect, sprite, color, raycast: false);
        }

        // Nền bên trong, chừa viền 6 px của khung.
        internal static Image Inside(RectTransform border, Color color)
        {
            var rect = NewRect("Fill", border);
            Stretch(rect, 6);
            return AddImage(rect, _sprite, color, raycast: false);
        }

        internal static Text Label(RectTransform parent, string name, float x, float y, float w, float h, int size, TextAnchor align, Color color)
        {
            var text = NewText(name, parent, _font, "", size, align, color);
            At(text.rectTransform, x, y, w, h);
            return text;
        }

        // Mô tả dài thì chữ nhỏ dần thay vì bị cắt.
        internal static void Fit(Text text, int min)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = text.fontSize;
        }

        internal static Button Push(RectTransform parent, string name, float x, float y, float w, float h, Color color) =>
            NewButton(name, parent, _sprite, _font, "", color, TopLeft, new Vector2(x, -y), new Vector2(w, h));

        private static Image Bar(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var back = Box(parent, $"{name}Back_PH_{w}x{h}", x, y, w, h, _sprite, BarBack);
            var rect = NewRect($"{name}Fill", back.rectTransform);
            Stretch(rect, 2);
            // Ô vuông trơn: UISprite kéo dài thì hai đầu mờ dần, đầy máu mà trông như chưa đầy.
            var fill = AddImage(rect, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/new/Restaurant/Square_PH_64x64.png"), Color.white, raycast: false);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            return fill;
        }

        private static void Set(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        private static void Assign(Object target, string field, Object value) => ProjectSetup.Apply(target, so => Set(so, field, value));
    }
}
