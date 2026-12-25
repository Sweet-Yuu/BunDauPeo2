using System.Collections.Generic;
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
            var so = new SerializedObject(view);
            Set(so, "_characters", AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath));
            Set(so, "_board", board);
            Set(so, "_card", BuildCard(frame));
            Set(so, "_skills", BuildSkillPanel(frame));
            BuildTopBar(frame, so);
            BuildNotice(frame, so);
            Set(so, "_tip", BuildTip(frame));
            Set(so, "_aim", BuildAim(board));
            // Che cả hai cột và phần thừa của màn dài, nhưng dưới hộp tạm dừng và kết quả.
            var flash = BuildFlash(canvas);
            var duel = BuildDuel(canvas, flash);
            var strip = BuildStrip(canvas);
            flash.transform.SetAsLastSibling();
            Set(so, "_player", BuildPlayer(frame, board, duel, strip));
            BuildBox(canvas, so);
            BuildWin(canvas, so);
            BuildLose(canvas, so);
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

        // Khung một ô 150×150. Không có biểu tượng class (user): class chỉ ghi bằng chữ, ở ô thông tin và dưới chân quân.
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

                // Rộng hơn nhãn tên class để còn thấy màu bên và màu đang chọn.
                var pedestal = Oval(rect, "PieceBase_PH_138x36", Color.white);
                var ring = Oval(rect, "CastRing_PH_138x36", Yellow);
                ring.gameObject.SetActive(false);
                // Chỗ đứng đặt ở chân; nhảy, nhún, bật lùi chỉ dời hình bên trong.
                var home = NewRect("CatHome", rect);
                Place(home, TopLeft, Center, new Vector2(75, -105), new Vector2(1, 1));
                var picture = Standing(home, "CatPicture_PH_130x114", 130, 114, FirstFrame("CatIdle_PH"));
                var frames = picture.gameObject.AddComponent<FramePlayer>();
                Assign(frames, "_image", picture);

                var label = Box(rect, "PieceLabel_PH_98x34", 26, 98, 98, 34, _sprite, Hex("#ffffffd8"));
                var labelText = Label(label.rectTransform, "LabelText", 0, 0, 98, 34, 28, TextAnchor.MiddleCenter, Ink);
                var hpFill = Bar(rect, "PieceHp", 20, 133, 110, 14);
                var hpTrail = Trail(hpFill, "PieceHpTrail");
                var status = Box(rect, "PieceStatus_PH_48x48", 100, 2, 48, 48, _sprite, Hex("#222222d8"));
                var statusPicture = Box(status.rectTransform, "StatusPicture_PH_40x40", 4, 4, 40, 40, Icon("Stun"), Color.white);
                statusPicture.type = Image.Type.Simple;
                var statusMore = Label(status.rectTransform, "StatusMore", -50, 4, 48, 40, 28, TextAnchor.MiddleRight, Color.white);
                statusMore.gameObject.AddComponent<Outline>().effectColor = Ink;

                var view = root.AddComponent<ChessPieceView>();
                var so = new SerializedObject(view);
                Set(so, "_group", group);
                Set(so, "_base", pedestal);
                Set(so, "_picture", picture);
                Set(so, "_frames", frames);
                Set(so, "_hpFill", hpFill);
                Set(so, "_hpTrail", hpTrail);
                Set(so, "_castRing", ring);
                Set(so, "_label", label.gameObject);
                Set(so, "_labelText", labelText);
                Set(so, "_status", status.gameObject);
                Set(so, "_statusPicture", statusPicture);
                Set(so, "_statusMore", statusMore);
                so.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, PiecePrefabPath).GetComponent<ChessPieceView>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Image Oval(RectTransform piece, string name, Color color)
        {
            var oval = Box(piece, name, 0, 0, 138, 36, _knob, color);
            oval.type = Image.Type.Simple;
            Place(oval.rectTransform, TopLeft, Center, new Vector2(75, -112), new Vector2(138, 36));
            return oval;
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
            var ghostLayer = Layer(root, "Ghosts");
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
                var castle = Mark(rect, "CastleTint_PH_150x150", 150, null, Hex("#3f8cff55"));
                castle.enabled = true;
                castle.gameObject.SetActive(false);
                Dashed(castle.rectTransform, Color.white);
                var old = NewRect("OldArea_PH_150x150", rect);
                Stretch(old);
                Dashed(old, Hex("#ff6a00"));
                old.gameObject.SetActive(false);
                var hold = rect.gameObject.AddComponent<HoldPress>();
                var cell = rect.gameObject.AddComponent<ChessCellView>();
                var cellSo = new SerializedObject(cell);
                Set(cellSo, "_button", button);
                Set(cellSo, "_hold", hold);
                Set(cellSo, "_castleTint", castle.gameObject);
                Set(cellSo, "_oldArea", old.gameObject);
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

            var ghosts = new Object[2];
            var ghostLabels = new Object[2];
            for (var i = 0; i < 2; i++)
            {
                var ghost = Box(ghostLayer, "GhostPiece_PH_130x114", 0, 0, 130, 114, FirstFrame("CatIdle_PH"), new Color(1f, 1f, 1f, 0.6f));
                Place(ghost.rectTransform, TopLeft, Center, Vector2.zero, new Vector2(130, 114));
                ghost.type = Image.Type.Simple;
                ghost.preserveAspect = true;
                ghosts[i] = ghost;
                var ghostLabel = Label(ghost.rectTransform, "GhostLabel", 0, 90, 130, 40, 28, TextAnchor.MiddleCenter, Color.white);
                ghostLabel.gameObject.AddComponent<Outline>().effectColor = Ink;
                ghostLabels[i] = ghostLabel;
                ghost.gameObject.SetActive(false);
            }

            var number = NewText("FloatTemplate", fxLayer, _font, "0", 44, TextAnchor.MiddleCenter, Color.white);
            Place(number.rectTransform, TopLeft, Center, Vector2.zero, new Vector2(200, 60));
            // Bàn màu sáng nên số bay cần viền tối mới đọc được.
            var popping = Popping(number);
            number.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<ChessBoardView>();
            var so = new SerializedObject(view);
            ProjectSetup.SetObjects(so.FindProperty("_cells"), cells);
            Set(so, "_piecePrefab", piece);
            Set(so, "_pieceLayer", pieceLayer);
            Set(so, "_fxTemplate", fx);
            Set(so, "_floatTemplate", popping);
            ProjectSetup.SetObjects(so.FindProperty("_ghosts"), ghosts);
            ProjectSetup.SetObjects(so.FindProperty("_ghostLabels"), ghostLabels);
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

        private static SkillAimView BuildAim(ChessBoardView board)
        {
            var aim = board.gameObject.AddComponent<SkillAimView>();
            Assign(aim, "_cells", board.transform.Find("Cells"));
            aim.enabled = false;
            return aim;
        }

        // ---- Cảnh phóng to và dải Ulti (khung D, E) ----

        private static DuelView BuildDuel(RectTransform canvas, Image flash)
        {
            const int Columns = 9, Rows = 5;
            const float Tile = 390f;
            var holder = Layer(canvas, "Duel");
            var root = Layer(holder, "DuelRoot");
            // Chặn chạm: bàn cờ phía dưới đang bị che.
            AddImage(root, null, Color.clear, raycast: true);
            var zoom = NewRect("Zoom", root);
            Place(zoom, Center, Center, Vector2.zero, new Vector2(1920, 1080));
            for (var i = 0; i < Columns * Rows; i++)
            {
                int column = i % Columns, row = i / Columns;
                var tile = NewRect("DuelTile_PH_390x390", zoom);
                Place(tile, Center, Center, new Vector2((column - Columns / 2) * Tile, (row - Rows / 2) * Tile), new Vector2(Tile, Tile));
                AddImage(tile, null, (column + row) % 2 == 0 ? DarkCell : LightCell, raycast: false);
            }

            var dim = Box(zoom, "DuelDim_PH_1920x1080", 0, 0, 1920, 1080, null, Hex("#00000077"));
            Place(dim.rectTransform, Center, Center, Vector2.zero, new Vector2(Columns * Tile, Rows * Tile));
            // Hai mèo chung một lớp để con đang đánh đè lên con kia; tên, máu, số luôn ở trên mèo.
            var cats = NewRect("DuelCats", zoom);
            At(cats, 0, 0, 1920, 1080);
            var player = BuildDuelSide(zoom, cats, "PlayerSide", 320, 370, 20, flip: false);
            var enemy = BuildDuelSide(zoom, cats, "EnemySide", 1060, 1110, 1540, flip: true);

            root.gameObject.SetActive(false);
            var view = holder.gameObject.AddComponent<DuelView>();
            var so = new SerializedObject(view);
            Set(so, "_root", root.gameObject);
            Set(so, "_zoom", zoom);
            Set(so, "_player", player);
            Set(so, "_enemy", enemy);
            Set(so, "_hit", AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath("Hit")));
            Set(so, "_crit", AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath("Crit")));
            Set(so, "_smoke", AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath("Smoke")));
            Set(so, "_kingBlast", AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath("QueenBlast")));
            Set(so, "_flash", flash);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Lớp trắng phủ cả màn, trên cảnh phóng to và dải Ulti, dưới hộp tạm dừng.
        private static Image BuildFlash(RectTransform canvas)
        {
            var rect = NewRect("HitFlash_PH_1920x1080", canvas);
            Stretch(rect);
            var image = AddImage(rect, null, Color.white, raycast: false);
            rect.gameObject.SetActive(false);
            return image;
        }

        // Tâm xoay và nhún ở chân: 42% chiều cao dưới giữa hình.
        private static Image Standing(RectTransform home, string name, float w, float h, Sprite sprite)
        {
            var cat = Box(home, name, 0, 0, w, h, sprite, Color.white);
            cat.type = Image.Type.Simple;
            cat.preserveAspect = true;
            Place(cat.rectTransform, Center, new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(w, h));
            return cat;
        }

        private static FramePlayer DuelFx(RectTransform root, string name, float x, float y, float size, string clip)
        {
            var rect = NewRect(name, root);
            Place(rect, TopLeft, Center, new Vector2(x, -y), new Vector2(size, size));
            var image = AddImage(rect, FirstFrame(clip), Color.white, raycast: false);
            image.type = Image.Type.Simple;
            var fx = rect.gameObject.AddComponent<FramePlayer>();
            Assign(fx, "_image", image);
            rect.gameObject.SetActive(false);
            return fx;
        }

        private static DuelSideView BuildDuelSide(RectTransform zoom, RectTransform cats, string name, float catX, float textX, float damageX, bool flip)
        {
            var root = NewRect(name, zoom);
            At(root, 0, 0, 1920, 1080);
            // Chỗ đứng đặt ở chân; tư thế chỉ dời hình bên trong.
            var home = NewRect(name + "Cat", cats);
            Place(home, TopLeft, Center, new Vector2(catX + 270, -736), new Vector2(1, 1));
            var cat = Standing(home, "DuelCat_PH_540x474", 540, 474, FirstFrame("CatIdle_PH"));
            if (flip) cat.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var title = Outlined(Label(root, "DuelName_PH_440x60", textX, 216, 440, 60, 40, TextAnchor.MiddleCenter, Color.white));
            Fit(title, 28);
            var hp = Bar(root, "DuelHpBar_PH_440x30", textX, 800, 440, 30);
            var trail = Trail(hp, "DuelHpBarTrail");
            var hpText = Outlined(Label(root, "DuelHpText", textX, 838, 440, 50, 34, TextAnchor.MiddleCenter, Color.white));

            // Hiệu ứng lệch 60 px về phía người đánh; khói ở chỗ rơi, phía sau lưng con bị hạ.
            var front = flip ? -1f : 1f;
            var blast = DuelFx(root, "Fx_Blast_PH_860x860", catX + 270 + 60 * front, 500, 860, "FxQueenBlast_PH");
            var smoke = DuelFx(root, "Fx_Smoke_PH_340x340", catX + 270 - 160 * front, 690, 340, "FxSmoke_PH");
            var fx = DuelFx(root, "Fx_Hit_PH_256x256", catX + 270 + 60 * front, 500, 256, "FxHit_PH");
            var damage = Popping(Label(root, "DamageText_PH_360x130", damageX, 310, 360, 130, 76, TextAnchor.MiddleCenter, Yellow));
            var crit = NewLabel("CritText", root, _font, "chess.crit", 42, TextAnchor.MiddleCenter, Hex("#ff8a3c"));
            Place(crit.rectTransform, TopLeft, Center, new Vector2(damageX + 180, -290), new Vector2(360, 60));
            Outlined(crit);

            var view = root.gameObject.AddComponent<DuelSideView>();
            var so = new SerializedObject(view);
            Set(so, "_cat", cat);
            Set(so, "_catHome", home);
            Set(so, "_name", title);
            Set(so, "_hpFill", hp);
            Set(so, "_hpTrail", trail);
            Set(so, "_hpText", hpText);
            Set(so, "_fx", fx);
            Set(so, "_blast", blast);
            Set(so, "_smoke", smoke);
            Set(so, "_damage", damage);
            Set(so, "_crit", crit.rectTransform);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static UltimateStrip BuildStrip(RectTransform canvas)
        {
            var holder = Layer(canvas, "UltimateStrip");
            var root = Layer(holder, "UltiRoot");
            AddImage(root, null, Hex("#000000a0"), raycast: true);
            // Rộng hơn màn để hai đầu nghiêng không lộ mép, kể cả màn 21:9.
            var strip = NewRect("UltiStrip_PH_1920x320", root);
            Place(strip, Center, Center, new Vector2(0, 230), new Vector2(2900, 320));
            strip.localRotation = Quaternion.Euler(0f, 0f, 4f);
            AddImage(strip, null, Color.white, raycast: false);
            var fill = NewRect("Fill", strip);
            Stretch(fill);
            fill.offsetMin = new Vector2(0f, 10f);
            fill.offsetMax = new Vector2(0f, -10f);
            AddImage(fill, null, Hex("#d9a21a"), raycast: false);

            var content = NewRect("Content", root);
            Place(content, Center, Center, Vector2.zero, new Vector2(1920, 1080));
            var stand = NewRect("UltiPortraitHome", content);
            Place(stand, TopLeft, Center, new Vector2(350, -465), new Vector2(1, 1));
            var portrait = Standing(stand, "UltiPortrait_PH_420x370", 420, 370, FirstFrame("CatIdle_PH"));
            var frames = portrait.gameObject.AddComponent<FramePlayer>();
            Assign(frames, "_image", portrait);
            var name = Outlined(Label(content, "UltiName", 640, 215, 1040, 56, 40, TextAnchor.MiddleCenter, Color.white));
            var skill = Outlined(Label(content, "UltiSkill", 640, 265, 1040, 130, 92, TextAnchor.MiddleCenter, Color.white));
            Fit(skill, 48);
            // Bật quanh giữa chữ.
            Place(skill.rectTransform, TopLeft, Center, new Vector2(1160, -330), new Vector2(1040, 130));

            root.gameObject.SetActive(false);
            var view = holder.gameObject.AddComponent<UltimateStrip>();
            var so = new SerializedObject(view);
            Set(so, "_root", root.gameObject);
            Set(so, "_content", content);
            Set(so, "_portrait", portrait);
            Set(so, "_frames", frames);
            Set(so, "_name", name);
            Set(so, "_skill", skill);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Text Outlined(Text text)
        {
            text.gameObject.AddComponent<Outline>().effectColor = Ink;
            return text;
        }

        // Số bật từng chữ: HitNumber phải đứng trước Outline để viền phóng theo chữ.
        private static HitNumber Popping(Text text)
        {
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var number = text.gameObject.AddComponent<HitNumber>();
            Outlined(text);
            return number;
        }

        private static ChessEventPlayer BuildPlayer(RectTransform frame, ChessBoardView board, DuelView duel, UltimateStrip strip)
        {
            // Chỉ bàn ở trận mới có lớp tối; bàn Đội hình dùng chung BuildBoard thì không.
            var boardRoot = (RectTransform)board.transform;
            var tint = Box(boardRoot, "BoardTint_PH_900x900", 0, 0, 6 * Cell, 6 * Cell, null, Color.white);
            tint.transform.SetSiblingIndex(boardRoot.Find("Cells").GetSiblingIndex() + 1);
            tint.gameObject.SetActive(false);

            // Trùng khung bàn cờ để dùng chung toạ độ ô, nhưng nằm trên thanh trên cùng nên quân hàng cuối không bị che tên chiêu.
            var names = NewRect("SkillNameLayer", frame);
            At(names, 510, 130, 6 * Cell, 6 * Cell);
            var bubble = Box(names, "SkillName_PH_300x56", 0, 0, 300, 56, _sprite, Ink);
            Place(bubble.rectTransform, TopLeft, Center, Vector2.zero, new Vector2(300, 56));
            var bubbleFill = NewRect("Fill", bubble.rectTransform);
            Stretch(bubbleFill, 4);
            AddImage(bubbleFill, _sprite, Color.white, raycast: false);
            var bubbleText = Label(bubble.rectTransform, "SkillNameText", 6, 0, 288, 56, 30, TextAnchor.MiddleCenter, Ink);
            Fit(bubbleText, 28);
            var bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            bubbleGroup.blocksRaycasts = bubbleGroup.interactable = false;
            bubble.gameObject.SetActive(false);

            var total = Label(frame, "TotalText_PH_400x80", 760, 76, 400, 80, 54, TextAnchor.MiddleCenter, Yellow);
            var totalNumber = Popping(total);
            total.gameObject.SetActive(false);

            var player = NewRect("EventPlayer", frame).gameObject.AddComponent<ChessEventPlayer>();
            var so = new SerializedObject(player);
            Set(so, "_board", board);
            Set(so, "_duel", duel);
            Set(so, "_strip", strip);
            Set(so, "_tint", tint);
            Set(so, "_skillName", bubbleGroup);
            Set(so, "_skillNameText", bubbleText);
            Set(so, "_total", totalNumber);
            foreach (var name in new[] { "Dust", "Hit", "Crit", "Smoke", "Stun", "Promote" })
                Set(so, "_" + name.ToLowerInvariant(), AssetDatabase.LoadAssetAtPath<FrameClip>(ChessDataSetup.FxClipPath(name)));
            so.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        // ---- Hai cột ----

        // Khung M của mockup: mèo, tên, máu, chỉ số, rồi 10 ô trạng thái.
        private static ChessUnitCard BuildCard(RectTransform frame)
        {
            var holder = NewRect("UnitCard", frame);
            At(holder, 30, 124, 420, 600);
            var border = Box(holder, "UnitCard_PH_420x600", 0, 0, 420, 600, _sprite, Border);
            var root = border.rectTransform;
            Inside(root, Panel);
            var picture = Box(root, "UnitCat_PH_184x162", 16, 20, 184, 162, FirstFrame("CatIdle_PH"), Color.white);
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            Place(picture.rectTransform, TopLeft, Center, new Vector2(108, -101), new Vector2(184, 162));
            var name = Label(root, "UnitName", 204, 20, 200, 100, 40, TextAnchor.LowerCenter, Ink);
            Fit(name, 28);
            var classText = Label(root, "ClassText", 204, 124, 200, 50, 34, TextAnchor.MiddleCenter, Ink);
            var hp = Bar(root, "UnitHp", 22, 196, 376, 48);
            var hpText = Label(root, "HpText", 22, 196, 376, 48, 30, TextAnchor.MiddleCenter, Color.white);
            hpText.gameObject.AddComponent<Outline>().effectColor = Ink;
            var stats = Label(root, "StatLine", 24, 256, 372, 106, 32, TextAnchor.MiddleLeft, Ink);

            const float Step = 78f;
            var statuses = new Object[10];
            for (var i = 0; i < statuses.Length; i++) statuses[i] = BuildStatus(root, 18 + i % 5 * Step, 384 + i / 5 * 92f);
            var none = NewLabel("NoStatus", root, _font, "chess.no_status", 30, TextAnchor.MiddleCenter, StatusInk);
            At(none.rectTransform, 18, 384, 384, 72);

            var card = holder.gameObject.AddComponent<ChessUnitCard>();
            var so = new SerializedObject(card);
            Set(so, "_root", root.gameObject);
            Set(so, "_frame", border);
            Set(so, "_picture", picture);
            Set(so, "_name", name);
            Set(so, "_classText", classText);
            Set(so, "_hpFill", hp);
            Set(so, "_hpText", hpText);
            Set(so, "_statLine", stats);
            ProjectSetup.SetObjects(so.FindProperty("_statuses"), statuses);
            Set(so, "_noStatus", none.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static ChessStatusIcon BuildStatus(RectTransform parent, float x, float y)
        {
            var tile = Box(parent, "StatusIcon_PH_72x72", x, y, 72, 72, _sprite, Color.white);
            tile.raycastTarget = true;
            var icon = Box(tile.rectTransform, "Picture_PH_64x64", 4, 4, 64, 64, Icon("Stun"), Color.white);
            icon.type = Image.Type.Simple;
            var badge = Box(tile.rectTransform, "TurnsBadge_PH_36x36", 42, 42, 36, 36, _knob, TopBox);
            badge.type = Image.Type.Simple;
            var count = Label(badge.rectTransform, "TurnsText", 0, 0, 36, 36, 28, TextAnchor.MiddleCenter, Color.white);
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            count.verticalOverflow = VerticalWrapMode.Overflow;

            var view = tile.gameObject.AddComponent<ChessStatusIcon>();
            var so = new SerializedObject(view);
            Set(so, "_icon", icon);
            Set(so, "_count", count);
            Set(so, "_hold", tile.gameObject.AddComponent<HoldPress>());
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static ChessSkillPanel BuildSkillPanel(RectTransform frame)
        {
            var root = NewRect("SkillPanel", frame);
            At(root, 1444, 124, 450, 740);
            var skills = new Object[4];
            for (var i = 0; i < 4; i++) skills[i] = BuildSkill(root, i);

            var castle = Push(root, "CastleButton_PH_450x108", 0, 624, 450, 108, Yellow);
            BattleSceneBuilder.Localized(castle, "chess.castle");
            var castleRect = (RectTransform)castle.transform;
            Inside(castleRect, TopBox).transform.SetAsFirstSibling();
            var castleIcon = Box(castleRect, "CastleIcon_PH_76x76", 28, 16, 76, 76, Icon("Castle"), Color.white);
            castleIcon.type = Image.Type.Simple;
            castle.gameObject.SetActive(false);

            var viewOnly = NewLabel("ViewOnly", root, _font, "chess.view_only", 32, TextAnchor.MiddleCenter, Color.white);
            At(viewOnly.rectTransform, 0, 624, 450, 60);

            var detail = NewRect("SkillDetail", root);
            At(detail, 0, 0, 450, 430);
            var box = Box(detail, "SkillDetail_PH_450x316", 0, 0, 450, 316, _sprite, Border);
            Inside(box.rectTransform, Panel);
            var name = Label(box.rectTransform, "DetailName", 20, 12, 410, 52, 36, TextAnchor.MiddleLeft, Ink);
            Fit(name, 28);
            var meta = Label(box.rectTransform, "DetailMeta", 20, 64, 410, 40, 28, TextAnchor.MiddleLeft, StatusInk);
            var text = Label(box.rectTransform, "DetailText", 20, 106, 410, 200, 30, TextAnchor.UpperLeft, Ink);
            Fit(text, 28);
            var cancel = Push(detail, "CancelButton_PH_214x100", 0, 328, 214, 100, Grey);
            var use = Push(detail, "UseButton_PH_214x100", 236, 328, 214, 100, Hex("#d9731a"));
            BattleSceneBuilder.Localized(use, "chess.use");
            detail.gameObject.SetActive(false);

            var panel = root.gameObject.AddComponent<ChessSkillPanel>();
            var so = new SerializedObject(panel);
            ProjectSetup.SetObjects(so.FindProperty("_skills"), skills);
            Set(so, "_castleButton", castle);
            Set(so, "_viewOnly", viewOnly.gameObject);
            Set(so, "_detail", detail.gameObject);
            Set(so, "_detailName", name);
            Set(so, "_detailMeta", meta);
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
            At(root, 0, index * 154, 450, 146);
            var border = Box(root, "SkillButton_PH_450x146", 0, 0, 450, 146, _sprite, Border);
            border.raycastTarget = true;
            var back = Inside(border.rectTransform, Color.white);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            // Trạng thái chờ đã có màu xám riêng; để Button nhuộm thêm thì chữ khó đọc.
            button.transition = Selectable.Transition.None;
            // Hình chiêu vẽ sáng màu nên cần nền tối mới thấy.
            Box(root, "SkillPictureBack_PH_100x108", 14, 19, 100, 108, _sprite, Hex("#4b5f7d"));
            var icon = Box(root, "SkillPicture_PH_92x92", 18, 27, 92, 92, null, Color.white);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            var cover = Box(root, "WaitCover_PH_100x108", 14, 19, 100, 108, _sprite, Hex("#000000aa"));
            var wait = Label(cover.rectTransform, "WaitText", 0, 0, 100, 108, 60, TextAnchor.MiddleCenter, Color.white);
            var name = Label(root, "SkillName", 126, 14, 312, 54, 34, TextAnchor.MiddleLeft, Ink);
            Fit(name, 28);

            var chips = NewRect("Chips", root);
            At(chips, 126, 74, 316, 52);
            Row(chips, 6, TextAnchor.MiddleLeft);
            var roots = new Object[2];
            var icons = new Object[2];
            var texts = new Object[2];
            for (var i = 0; i < 2; i++)
            {
                var chip = NewRect("EffectChip_PH_130x44", chips);
                Row(chip, 4, TextAnchor.MiddleLeft);
                roots[i] = chip.gameObject;
                icons[i] = Sized(Box(chip, "ChipIcon_PH_44x44", 0, 0, 44, 44, Icon("Damage"), Color.white), 44, 44);
                var chipText = Label(chip, "ChipText", 0, 0, 86, 44, 30, TextAnchor.MiddleLeft, Ink);
                chipText.horizontalOverflow = HorizontalWrapMode.Overflow;
                texts[i] = chipText;
            }

            var reason = Label(root, "ReasonText", 126, 74, 312, 52, 30, TextAnchor.MiddleLeft, Hex("#a01f1f"));

            var view = root.gameObject.AddComponent<ChessSkillButton>();
            var so = new SerializedObject(view);
            Set(so, "_button", button);
            Set(so, "_hold", root.gameObject.AddComponent<HoldPress>());
            Set(so, "_border", border);
            Set(so, "_back", back);
            Set(so, "_icon", icon);
            Set(so, "_waitCover", cover.gameObject);
            Set(so, "_wait", wait);
            Set(so, "_name", name);
            Set(so, "_chips", chips.gameObject.AddComponent<CanvasGroup>());
            ProjectSetup.SetObjects(so.FindProperty("_chipRoots"), roots);
            ProjectSetup.SetObjects(so.FindProperty("_chipIcons"), icons);
            ProjectSetup.SetObjects(so.FindProperty("_chipTexts"), texts);
            Set(so, "_reason", reason);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // Bảng khi giữ (khung N): cao theo nội dung nên xếp bằng layout, 440 chỉ là cỡ mẫu.
        private static EffectTipView BuildTip(RectTransform frame)
        {
            var holder = NewRect("EffectTip", frame);
            Stretch(holder);
            var border = Box(holder, "EffectTip_PH_560x440", 850, 340, 560, 440, _sprite, Border);
            var box = border.rectTransform;
            Column(box, 12);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(20, 20, 18, 28);
            box.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Inside(box, Panel).gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var title = Label(box, "TipTitle", 0, 0, 520, 50, 40, TextAnchor.MiddleLeft, Ink);
            // Font Coiny báo một dòng chỉ cao khoảng nửa cỡ chữ: không đặt sàn thì dòng dưới đè lên.
            title.gameObject.AddComponent<LayoutElement>().minHeight = 48;
            var detail = Label(box, "TipDetail", 0, 0, 520, 90, 28, TextAnchor.UpperLeft, Ink);

            const int Rows = 3;
            var rows = new Object[Rows];
            var icons = new Object[Rows];
            var titles = new Object[Rows];
            var texts = new Object[Rows];
            for (var i = 0; i < Rows; i++)
            {
                var row = Box(box, "EffectTipRow_PH_520x100", 0, 0, 520, 100, _sprite, Color.white);
                Row(row.rectTransform, 12, TextAnchor.MiddleLeft);
                row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(10, 10, 10, 20);
                rows[i] = row.gameObject;
                icons[i] = Sized(Box(row.rectTransform, "RowIcon_PH_64x64", 0, 0, 64, 64, Icon("Damage"), Color.white), 64, 64);
                var column = NewRect("Texts", row.rectTransform);
                Column(column, 2);
                column.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                var rowTitle = Label(column, "RowTitle", 0, 0, 420, 40, 32, TextAnchor.MiddleLeft, Ink);
                rowTitle.gameObject.AddComponent<LayoutElement>().minHeight = 38;
                titles[i] = rowTitle;
                texts[i] = Label(column, "RowText", 0, 0, 420, 70, 28, TextAnchor.UpperLeft, Ink);
            }

            border.gameObject.SetActive(false);
            var view = holder.gameObject.AddComponent<EffectTipView>();
            var so = new SerializedObject(view);
            Set(so, "_box", box);
            Set(so, "_title", title);
            Set(so, "_detail", detail);
            ProjectSetup.SetObjects(so.FindProperty("_rows"), rows);
            ProjectSetup.SetObjects(so.FindProperty("_icons"), icons);
            ProjectSetup.SetObjects(so.FindProperty("_rowTitles"), titles);
            ProjectSetup.SetObjects(so.FindProperty("_rowTexts"), texts);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ---- Thanh trên, thông báo, hộp ----

        private static void BuildTopBar(RectTransform frame, SerializedObject view)
        {
            var counter = Box(frame, "TurnCounter_PH_200x72", 30, 24, 200, 72, _sprite, TopBox);
            Set(view, "_turnCounter", Label(counter.rectTransform, "TurnText", 0, 0, 200, 72, 40, TextAnchor.MiddleCenter, Color.white));
            var banner = Box(frame, "TurnBanner_PH_500x72", 710, 24, 500, 72, _sprite, Hex("#2f6fd0"));
            Set(view, "_turnBanner", banner);
            Set(view, "_turnBannerText", Label(banner.rectTransform, "BannerText", 0, 0, 500, 72, 36, TextAnchor.MiddleCenter, Color.white));
            var auto = Push(frame, "AutoButton_PH_204x72", 1444, 24, 204, 72, Hex("#5b6678"));
            var autoRect = (RectTransform)auto.transform;
            Sized(Box(autoRect, "AutoIcon_PH_48x48", 18, 12, 48, 48, Icon("Auto"), Color.white), 48, 48);
            var autoLabel = auto.GetComponentInChildren<Text>();
            At(autoLabel.rectTransform, 72, 0, 124, 72);
            autoLabel.color = Color.white;
            autoLabel.gameObject.AddComponent<LocalizedText>().SetKey("chess.auto");
            // Viền vàng nằm sau nút: thấy ngay là đang bật.
            var autoFrame = Box(frame, "AutoFrame_PH_216x84", 1438, 18, 216, 84, _sprite, Yellow);
            autoFrame.transform.SetSiblingIndex(auto.transform.GetSiblingIndex());
            Set(view, "_autoButton", auto);
            Set(view, "_autoPicture", auto.GetComponent<Image>());
            Set(view, "_autoFrame", autoFrame.gameObject);
            var speed = Push(frame, "SpeedButton_PH_104x72", 1666, 24, 104, 72, Yellow);
            var speedLabel = speed.GetComponentInChildren<Text>();
            speedLabel.color = Ink;
            Set(view, "_speedButton", speed);
            Set(view, "_speedLabel", speedLabel);
            var pause = Push(frame, "PauseButton_PH_104x72", 1786, 24, 104, 72, TopBox);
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
            var box = NewRect("EndBox_PH_900x530", root);
            Place(box, Center, Center, Vector2.zero, new Vector2(900, 530));
            AddImage(box, _sprite, TopBox, raycast: false);
            Set(view, "_boxText", Label(box, "EndText", 40, 40, 820, 200, 60, TextAnchor.MiddleCenter, Color.white));
            var resume = Push(box, "ContinueButton_PH_340x110", 80, 270, 340, 110, Green);
            BattleSceneBuilder.Localized(resume, "common.continue");
            var leave = Push(box, "LeaveButton_PH_340x110", 480, 270, 340, 110, Grey);
            // Chữ đổi theo Bật/Tắt nên do ChessBattleView ghi (L-065).
            var shake = Push(box, "ShakeButton_PH_740x90", 80, 400, 740, 90, Grey);
            Set(view, "_shakeButton", shake);
            Set(view, "_shakeLabel", shake.GetComponentInChildren<Text>());
            Set(view, "_box", root.gameObject);
            Set(view, "_continueButton", resume);
            Set(view, "_leaveButton", leave);
            Set(view, "_leaveLabel", leave.GetComponentInChildren<Text>());
            root.gameObject.SetActive(false);

            // Hỏi lại khi bỏ trận. Hai nút đảo chỗ so với hộp trên: bấm đúp vào Bỏ trận không bỏ luôn.
            var ask = NewRect("LeaveBox", canvas);
            Stretch(ask);
            AddImage(ask, null, new Color(0f, 0f, 0f, 0.65f), raycast: true);
            var askBox = NewRect("LeaveBox_PH_900x420", ask);
            Place(askBox, Center, Center, Vector2.zero, new Vector2(900, 420));
            AddImage(askBox, _sprite, TopBox, raycast: false);
            var question = Label(askBox, "LeaveText", 40, 40, 820, 200, 44, TextAnchor.MiddleCenter, Color.white);
            question.gameObject.AddComponent<LocalizedText>().SetKey("combat.surrender_confirm");
            var yes = Push(askBox, "LeaveYesButton_PH_340x110", 80, 270, 340, 110, Hex("#b33a3a"));
            BattleSceneBuilder.Localized(yes, "combat.surrender");
            var no = Push(askBox, "LeaveNoButton_PH_340x110", 480, 270, 340, 110, Green);
            BattleSceneBuilder.Localized(no, "common.continue");
            Set(view, "_leaveBox", ask.gameObject);
            Set(view, "_leaveYesButton", yes);
            Set(view, "_leaveNoButton", no);
            ask.gameObject.SetActive(false);
        }


        // ---- Màn Thắng và màn Thua (spec Trận cờ 6, khung G và H) ----

        private static readonly Color DimBack = Hex("#141c27");

        // Gốc phủ kín, bên trong là khung 1920×1080 giữa màn để màn dài vẫn bố cục như 16:9.
        private static RectTransform ResultFrame(RectTransform canvas, string name)
        {
            var root = NewRect(name, canvas);
            Stretch(root);
            AddImage(root, null, DimBack, raycast: true);
            var frame = NewRect($"{name}Frame", root);
            Place(frame, Center, Center, Vector2.zero, new Vector2(1920, 1080));
            return frame;
        }

        private static Text Title(RectTransform frame, string name, string key, int size, Color color, float y, float h)
        {
            var text = Label(frame, name, 0, y, 1920, h, size, TextAnchor.MiddleCenter, color);
            text.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return text;
        }

        private static Text Keyed(RectTransform parent, string name, string key, float x, float y, float w, float h, int size, TextAnchor align, Color color)
        {
            var text = Label(parent, name, x, y, w, h, size, align, color);
            text.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return text;
        }

        private static void BuildWin(RectTransform canvas, SerializedObject view)
        {
            var frame = ResultFrame(canvas, "WinBox");
            var win = frame.parent.gameObject.AddComponent<ChessWinView>();
            var so = new SerializedObject(win);
            Title(frame, "WinTitle", "chess.win_title", 80, Yellow, 30, 110);
            Set(so, "_line", Label(frame, "WinLine", 0, 140, 1920, 64, 40, TextAnchor.MiddleCenter, Color.white));

            // Bảng: ảnh, tên, bốn cột số. Sáu hàng là số quân tối đa của đội.
            const int rowCount = 6;
            var table = Box(frame, "StatTable_PH_1140x500", 60, 230, 1140, 500, _sprite, TopBox);
            var columns = new[] { 450f, 620f, 790f, 960f };
            var heads = new[] { "chess.stat_dealt", "chess.stat_taken", "chess.stat_healed", "chess.stat_kills" };
            for (var c = 0; c < columns.Length; c++)
                Keyed(table.rectTransform, $"Head{c}", heads[c], columns[c] - 60, 10, 170, 50, 30, TextAnchor.MiddleCenter, Yellow);
            var rows = new List<Object>();
            var pictures = new List<Object>();
            var names = new List<Object>();
            var values = new List<Object>();
            for (var i = 0; i < rowCount; i++)
            {
                var row = NewRect($"StatRow{i}", table.rectTransform);
                At(row, 0, 70 + i * 70, 1140, 64);
                rows.Add(row.gameObject);
                var picture = Box(row, "Picture", 20, 4, 56, 56, null, Color.white);
                picture.preserveAspect = true;
                pictures.Add(picture);
                names.Add(Label(row, "Name", 90, 0, 290, 64, 32, TextAnchor.MiddleLeft, Color.white));
                foreach (var x in columns)
                    values.Add(Label(row, "Value", x - 60, 0, 170, 64, 32, TextAnchor.MiddleCenter, Color.white));
            }

            ProjectSetup.SetObjects(so.FindProperty("_rows"), rows.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_rowPictures"), pictures.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_rowNames"), names.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_rowValues"), values.ToArray());

            // Hai khối thưởng: cố định mỗi lần thắng, và một lần ở lần thắng đầu.
            var fixedPanel = Box(frame, "RewardFixed_PH_620x230", 1240, 230, 620, 230, _sprite, TopBox);
            var fixedText = Label(fixedPanel.rectTransform, "Text", 24, 12, 572, 206, 34, TextAnchor.UpperLeft, Color.white);
            Fit(fixedText, 28);
            var oncePanel = Box(frame, "RewardOnce_PH_620x230", 1240, 480, 620, 230, _sprite, TopBox);
            var onceText = Label(oncePanel.rectTransform, "Text", 24, 12, 572, 206, 34, TextAnchor.UpperLeft, Color.white);
            Fit(onceText, 28);
            var status = Label(frame, "RewardStatus", 1240, 725, 620, 150, 34, TextAnchor.UpperCenter, Color.white);
            Fit(status, 28);
            Set(so, "_fixedPanel", fixedPanel.gameObject);
            Set(so, "_fixedText", fixedText);
            Set(so, "_oncePanel", oncePanel.gameObject);
            Set(so, "_onceText", onceText);
            Set(so, "_status", status);

            // MVP: ảnh, nhãn, tên, số liệu.
            var mvp = NewRect("Mvp", frame);
            At(mvp, 60, 740, 1140, 170);
            var portrait = Box(mvp, "MvpPortrait_PH_160x160", 10, 5, 160, 160, null, Color.white);
            portrait.preserveAspect = true;
            var badge = Box(mvp, "MvpBadge_PH_170x70", 200, 10, 170, 70, _sprite, Yellow);
            var badgeText = Keyed(badge.rectTransform, "Text", "chess.mvp", 0, 0, 170, 70, 44, TextAnchor.MiddleCenter, Ink);
            Fit(badgeText, 28);
            var mvpName = Label(mvp, "MvpName", 390, 5, 740, 80, 54, TextAnchor.MiddleLeft, Color.white);
            Fit(mvpName, 36);
            var mvpLine = Label(mvp, "MvpLine", 200, 95, 930, 64, 38, TextAnchor.MiddleLeft, Color.white);
            Fit(mvpLine, 28);
            Set(so, "_mvpRoot", mvp.gameObject);
            Set(so, "_mvpPicture", portrait);
            Set(so, "_mvpName", mvpName);
            Set(so, "_mvpLine", mvpLine);

            var map = Push(frame, "WinMapButton_PH_420x110", 500, 930, 420, 110, Grey);
            BattleSceneBuilder.Localized(map, "chess.to_map");
            var next = Push(frame, "WinNextButton_PH_420x110", 1000, 930, 420, 110, Green);
            BattleSceneBuilder.Localized(next, "chess.next_stage");
            Set(so, "_mapButton", map);
            Set(so, "_nextButton", next);
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(view, "_win", win);
            frame.parent.gameObject.SetActive(false);
        }

        private static void BuildLose(RectTransform canvas, SerializedObject view)
        {
            var frame = ResultFrame(canvas, "LoseBox");
            var lose = frame.parent.gameObject.AddComponent<ChessLoseView>();
            var so = new SerializedObject(lose);
            Title(frame, "LoseTitle", "chess.lose_title", 80, Hex("#ff7a6a"), 30, 110);
            Set(so, "_reason", Label(frame, "LoseReason", 0, 140, 1920, 70, 44, TextAnchor.MiddleCenter, Color.white));
            var portrait = Box(frame, "LosePortrait_PH_420x420", 80, 250, 420, 420, null, Hex("#8a8a8a"));
            portrait.preserveAspect = true;
            Set(so, "_picture", portrait);

            var rows = new List<Object>();
            var titles = new List<Object>();
            var details = new List<Object>();
            var goes = new List<Object>();
            for (var i = 0; i < ChessLoseView.TipCount; i++)
            {
                var row = Box(frame, "TipRow_PH_1300x150", 540, 240 + i * 165, 1300, 150, _sprite, TopBox);
                rows.Add(row.gameObject);
                var title = Label(row.rectTransform, "TipTitle", 24, 10, 1040, 60, 44, TextAnchor.MiddleLeft, Yellow);
                Fit(title, 32);
                titles.Add(title);
                var detail = Label(row.rectTransform, "TipDetail", 24, 72, 1040, 70, 32, TextAnchor.UpperLeft, Color.white);
                Fit(detail, 28);
                details.Add(detail);
                var go = Push(row.rectTransform, "TipGoButton_PH_170x90", 1090, 30, 170, 90, Green);
                BattleSceneBuilder.Localized(go, "chess.tip_go");
                goes.Add(go);
            }

            ProjectSetup.SetObjects(so.FindProperty("_tipRows"), rows.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_tipTitles"), titles.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_tipDetails"), details.ToArray());
            ProjectSetup.SetObjects(so.FindProperty("_tipGoButtons"), goes.ToArray());
            var none = Keyed(frame, "NoTips", "chess.tip_none", 540, 300, 1300, 260, 44, TextAnchor.MiddleCenter, Color.white);
            Fit(none, 32);
            Set(so, "_noTips", none);

            var map = Push(frame, "LoseMapButton_PH_380x110", 400, 910, 380, 110, Grey);
            BattleSceneBuilder.Localized(map, "chess.to_map");
            var formation = Push(frame, "LoseFormationButton_PH_380x110", 820, 910, 380, 110, Hex("#3a78c2"));
            BattleSceneBuilder.Localized(formation, "chess.lose_formation");
            var retry = Push(frame, "LoseRetryButton_PH_380x110", 1240, 910, 380, 110, Green);
            BattleSceneBuilder.Localized(retry, "chess.lose_retry");
            var note = Label(frame, "RetryNote", 460, 1024, 1000, 48, 32, TextAnchor.MiddleCenter, Color.white);
            Fit(note, 28);
            Set(so, "_mapButton", map);
            Set(so, "_formationButton", formation);
            Set(so, "_retryButton", retry);
            Set(so, "_retryNote", note);
            so.ApplyModifiedPropertiesWithoutUndo();

            Set(view, "_lose", lose);
            frame.parent.gameObject.SetActive(false);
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

        internal static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ChessDataSetup.IconPath(name));

        // Viền nét đứt phủ kín cha.
        internal static Image Dashed(RectTransform parent, Color color)
        {
            var rect = NewRect("DashedFrame", parent);
            Stretch(rect);
            var image = AddImage(rect, AssetDatabase.LoadAssetAtPath<Sprite>($"{BattleArtImporter.Folder}/Icon/Frame_Dashed_PH_64x64.png"), color, raycast: false);
            image.type = Image.Type.Tiled;
            image.fillCenter = false;
            return image;
        }

        // Xếp con thành hàng ngang hoặc cột dọc theo cỡ chữ thật, vì chữ đổi theo ngôn ngữ và dữ liệu.
        internal static void Row(RectTransform rect, float spacing, TextAnchor align) => Lay(rect.gameObject.AddComponent<HorizontalLayoutGroup>(), spacing, align);

        private static void Column(RectTransform rect, float spacing) => Lay(rect.gameObject.AddComponent<VerticalLayoutGroup>(), spacing, TextAnchor.UpperLeft);

        private static void Lay(HorizontalOrVerticalLayoutGroup group, float spacing, TextAnchor align)
        {
            group.spacing = spacing;
            group.childAlignment = align;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
        }

        internal static Image Sized(Image image, float w, float h)
        {
            image.type = Image.Type.Simple;
            var size = image.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = w;
            size.minHeight = size.preferredHeight = h;
            return image;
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

        // Vệt nhạt của phần máu vừa mất: cùng chỗ, cùng hình với thanh máu, nằm ngay dưới nó.
        private static Image Trail(Image fill, string name)
        {
            var trail = Object.Instantiate(fill, fill.transform.parent);
            trail.name = name;
            trail.transform.SetAsFirstSibling();
            return trail;
        }

        private static void Set(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        private static void Assign(Object target, string field, Object value) => ProjectSetup.Apply(target, so => Set(so, field, value));
    }
}
