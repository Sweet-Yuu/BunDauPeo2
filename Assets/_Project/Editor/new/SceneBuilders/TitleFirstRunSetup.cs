using System;
using System.Linq;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Sửa Title.unity tại chỗ (spec 2026-12-16 5.3, 5.4): giữ art, animation, nhạc của user. Chạy lại được:
    // hộp đã có thì giữ nguyên (prefab là bản chính), chỉ gán lại thứ tự và tham chiếu.
    // Không gắn menu; gọi bằng unity run -executeMethod.
    public static class TitleFirstRunSetup
    {
        public const string FirstRunBoxPath = "Assets/_Project/UI/Prefabs/new/FirstRunBox_PH_920x600.prefab";
        public const string AccountMenuBoxPath = "Assets/_Project/UI/Prefabs/new/AccountMenuBox_PH_920x600.prefab";

        private static readonly Color Dim = new(0, 0, 0, 0.6f);
        private static readonly Color Panel = new(0.766f, 0.766f, 0.766f);
        private static readonly Color Ink = new(0.13f, 0.13f, 0.2f);
        private static readonly Color Green = new(0.22f, 0.55f, 0.32f);
        // Cùng xám với nút Khách user làm trong hộp thử.
        private static readonly Color Grey = new(0.532f, 0.532f, 0.532f);
        private static readonly Color CloseRed = new(1f, 0f, 0f);
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 Top = new(0.5f, 1f);
        private static readonly Vector2 TopRight = new(1f, 1f);

        public static void Apply()
        {
            AddSwitchKey();
            ProjectSetup.EnsurePopupTween();

            var scene = EditorSceneManager.OpenScene(ProjectSetup.TitleScenePath, OpenSceneMode.Single);
            var view = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TitleView>(true)).Single();
            var canvas = (RectTransform)view.transform;

            var tap = Child(canvas, "TapArea");
            tap.anchorMin = Vector2.zero;
            tap.anchorMax = Vector2.one;
            tap.offsetMin = tap.offsetMax = Vector2.zero;

            var firstRun = canvas.Find("FirstRunBox_PH_920x600") is { } f ? f.GetComponent<FirstRunBox>() : BuildFirstRun(canvas);
            var menu = canvas.Find("AccountMenuBox_PH_920x600") is { } m ? m.GetComponent<AccountMenuBox>() : BuildAccountMenu(canvas);
            var corner = canvas.Find("TitleAccountBtn_PH_220x110") is { } c ? c.GetComponent<Button>() : BuildCorner(canvas);

            // Thứ tự vẽ (spec 5.4): art, TapHint ở dưới; rồi lớp chạm, hai nút góc, hai hộp.
            tap.SetAsLastSibling();
            corner.transform.SetAsLastSibling();
            Child(canvas, "AudioMuteBtn_PH_110x110").SetAsLastSibling();
            firstRun.transform.SetAsLastSibling();
            menu.transform.SetAsLastSibling();

            // Chỉ lớp chạm, nút và nền mờ hộp được nhận chạm: art (logo, mèo) nhận chạm sẽ chặn TapArea.
            foreach (var graphic in canvas.GetComponentsInChildren<Graphic>(true))
            {
                if (graphic.transform == tap || graphic.GetComponent<Button>() != null || graphic.GetComponent<CanvasGroup>() != null) continue;
                if (!graphic.raycastTarget) continue;
                graphic.raycastTarget = false;
                EditorUtility.SetDirty(graphic);
                PrefabUtility.RecordPrefabInstancePropertyModifications(graphic);
            }

            var so = new SerializedObject(view);
            Set(so, "_accountButton", corner);
            Set(so, "_firstRunBox", firstRun);
            Set(so, "_accountMenuBox", menu);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("cannot save Title scene");
            AssetDatabase.SaveAssets();
        }

        private static void AddSwitchKey()
        {
            const string key = "account.switch_btn";
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            if (collection.SharedData.GetEntry(key) == null) collection.SharedData.AddKey(key);
            foreach (var (code, value) in new[] { ("vi", "Đổi tài khoản"), ("en", "Switch account") })
            {
                var table = (StringTable)collection.GetTable(code);
                table.AddEntry(key, value);
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(collection.SharedData);
            AssetDatabase.SaveAssets();
        }

        // Nội dung hộp thử "box" của user (logo nhỏ, hai nút, ô đỏ) chuyển vào prefab, giữ toạ độ; đổi tên theo spec.
        private static FirstRunBox BuildFirstRun(RectTransform canvas)
        {
            var old = Child(canvas, "box");
            var (root, panel, dim) = NewBox("FirstRunBox_PH_920x600", canvas);
            var box = root.gameObject.AddComponent<FirstRunBox>();
            while (old.childCount > 0) old.GetChild(0).SetParent(panel, false);

            var signIn = Rename(panel, "TitleAccountBtn_PH_480x90", "FirstRunSignInBtn_PH_480x90");
            var guest = Rename(panel, "TitleAccountBtn_PH_480x90 (1)", "FirstRunGuestBtn_PH_480x90");
            var close = Rename(panel, "Image", "BoxCloseBtn_PH_100x100");
            for (var i = close.onClick.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(close.onClick, i);
            NewText("Label", (RectTransform)close.transform, 72, Color.white, Center, Vector2.zero, new Vector2(100, 100)).text = "×";

            var font = UiFont.Load();
            foreach (var text in panel.GetComponentsInChildren<Text>(true)) text.font = font;

            var so = new SerializedObject(box);
            SetCommon(so, panel, dim, close);
            Set(so, "_signIn", signIn);
            Set(so, "_guest", guest);
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(old.gameObject);
            return SavePrefab(box, FirstRunBoxPath);
        }

        private static AccountMenuBox BuildAccountMenu(RectTransform canvas)
        {
            var (root, panel, dim) = NewBox("AccountMenuBox_PH_920x600", canvas);
            var box = root.gameObject.AddComponent<AccountMenuBox>();

            var title = NewText("AccountMenuTitle", panel, 46, Ink, Top, new Vector2(0, -75), new Vector2(820, 70));
            title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<LocalizedText>().SetKey("account.row");
            var status = NewText("AccountMenuStatus", panel, 28, Ink, Top, new Vector2(0, -150), new Vector2(820, 60));
            var link = NewButton("AccountMenuLinkBtn_PH_480x90", panel, "account.link_btn", Green, Top, new Vector2(0, -295), new Vector2(480, 90), 36);
            var change = NewButton("AccountMenuSwitchBtn_PH_480x90", panel, "account.switch_btn", Grey, Top, new Vector2(0, -400), new Vector2(480, 90), 36);
            var close = NewButton("BoxCloseBtn_PH_100x100", panel, null, CloseRed, Center, new Vector2(379, 223), new Vector2(100, 100), 72);
            close.GetComponent<Image>().sprite = null;
            close.GetComponentInChildren<Text>().text = "×";

            var so = new SerializedObject(box);
            SetCommon(so, panel, dim, close);
            Set(so, "_link", link);
            Set(so, "_switch", change);
            Set(so, "_status", status);
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(box, AccountMenuBoxPath);
        }

        private static Button BuildCorner(RectTransform canvas)
        {
            var corner = NewButton("TitleAccountBtn_PH_220x110", canvas, "account.row", Green, TopRight, new Vector2(-150, -20), new Vector2(220, 110), 32);
            ((RectTransform)corner.transform).pivot = TopRight;
            return corner;
        }

        // Gốc phủ kín (ẩn) → nền mờ kín màn (chặn chạm, CanvasGroup) → hộp 920×600 giữa màn lệch xuống 62.
        private static (RectTransform Root, RectTransform Panel, CanvasGroup Dim) NewBox(string name, RectTransform canvas)
        {
            var root = NewRect(name, canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = NewRect("BoxDim", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = Dim;
            var group = dim.gameObject.AddComponent<CanvasGroup>();
            var panel = NewRect("BoxPanel", dim, Center, Center, new Vector2(0, -62), new Vector2(920, 600));
            var image = panel.gameObject.AddComponent<Image>();
            image.color = Panel;
            image.raycastTarget = false;
            return (root, panel, group);
        }

        private static T SavePrefab<T>(T box, string path) where T : Component
        {
            box.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAssetAndConnect(box.gameObject, path, InteractionMode.AutomatedAction, out var saved);
            if (!saved) throw new InvalidOperationException("cannot save " + path);
            return box;
        }

        private static void SetCommon(SerializedObject so, RectTransform panel, CanvasGroup dim, Button close)
        {
            Set(so, "_panel", panel);
            Set(so, "_dim", dim);
            Set(so, "_tween", AssetDatabase.LoadAssetAtPath<PopupTweenSettings>(ProjectSetup.PopupTweenPath));
            Set(so, "_close", close);
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            var p = so.FindProperty(property) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no {property}");
            p.objectReferenceValue = value != null ? value : throw new InvalidOperationException($"{property}: nothing to assign");
        }

        private static RectTransform Child(Transform parent, string name) =>
            parent.Find(name) as RectTransform ?? throw new InvalidOperationException($"Title scene has no {name}");

        private static Button Rename(Transform parent, string from, string to)
        {
            var child = Child(parent, from);
            child.name = to;
            return child.GetComponent<Button>();
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Button NewButton(string name, RectTransform parent, string labelKey, Color color, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var rect = NewRect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = color;
            var button = rect.gameObject.AddComponent<Button>();
            var label = NewText("Label", rect, fontSize, Color.white, Center, Vector2.zero, size);
            if (labelKey != null) label.gameObject.AddComponent<LocalizedText>().SetKey(labelKey);
            return button;
        }

        private static Text NewText(string name, RectTransform parent, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var rect = NewRect(name, parent, anchor, anchor, position, box);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = UiFont.Load();
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
