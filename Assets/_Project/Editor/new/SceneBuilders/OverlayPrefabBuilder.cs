using System;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng prefab Resources/OnlineOverlay và Resources/WaitOverlay từ bố cục cũ của OnlineOverlay.Build()/WaitOverlay.Build()
    // (spec bước 3+4 H1, H2). Chạy lại được, ghi đè prefab; từ đó prefab là bản chính (chỉnh trong Inspector), chạy lại sẽ mất chỉnh tay.
    public static class OverlayPrefabBuilder
    {
        public const string OnlinePath = "Assets/_Project/UI/Resources/new/OnlineOverlay.prefab";
        public const string WaitPath = "Assets/_Project/UI/Resources/new/WaitOverlay.prefab";

        private static readonly Color Dim = new(0, 0, 0, 0.6f);
        private static readonly Color Panel = new(0.13f, 0.16f, 0.22f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color ButtonColor = new(0.22f, 0.55f, 0.32f);
        private static readonly Color LabelOutline = new(0, 0, 0, 0.9f);

        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 Top = new(0.5f, 1f);
        private static readonly Vector2 Bottom = new(0.5f, 0f);

        // Không gắn menu: chạy lại sẽ xoá chỉnh tay trong prefab. Gọi bằng unity run -executeMethod.
        public static void Build()
        {
            BuildOnline();
            BuildWait();
        }

        private static void BuildOnline()
        {
            var root = NewCanvas("OnlineOverlay", OnlineOverlay.SortingOrder);
            try
            {
                var so = new SerializedObject(root.AddComponent<OnlineOverlayView>());
                var font = UiFont.Load();
                var dim = NewRect("OnlineDim", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                AddImage(dim, Dim, raycast: true);
                Set(so, "_dim", dim.gameObject);

                var box = NewRect("OnlineBox_PH_900x420", dim, Center, Center, Vector2.zero, new Vector2(900, 420));
                AddImage(box, Panel, raycast: true);
                var title = NewText("OnlineTitle", box, font, 52, Gold, Top, new Vector2(0, -75), new Vector2(840, 90));
                title.fontStyle = FontStyle.Bold;
                Set(so, "_title", title);
                Set(so, "_body", NewText("OnlineBody", box, font, 36, Color.white, Top, new Vector2(0, -195), new Vector2(820, 140)));
                // Hộp không nút (Cần cập nhật) dùng cả phần dưới cho chữ: bản tiếng Anh dài hơn hai dòng.
                so.FindProperty("_bodyPosWithButton").vector2Value = new Vector2(0, -195);
                so.FindProperty("_bodySizeWithButton").vector2Value = new Vector2(820, 140);
                so.FindProperty("_bodyPosNoButton").vector2Value = new Vector2(0, -245);
                so.FindProperty("_bodySizeNoButton").vector2Value = new Vector2(820, 240);

                var buttonSize = new Vector2(340, 110);
                var button = NewRect("OnlineRetryBtn_PH_340x110", box, Bottom, Bottom, new Vector2(0, 40 + buttonSize.y / 2), buttonSize);
                var click = button.gameObject.AddComponent<Button>();
                click.targetGraphic = AddImage(button, ButtonColor, raycast: true);
                Set(so, "_button", click);
                Set(so, "_buttonLabel", NewText("Label", button, font, 40, Color.white, Center, Vector2.zero, buttonSize));
                so.ApplyModifiedPropertiesWithoutUndo();

                dim.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, OnlinePath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void BuildWait()
        {
            var root = NewCanvas("WaitOverlay", WaitOverlay.SortingOrder);
            try
            {
                var so = new SerializedObject(root.AddComponent<WaitOverlayView>());
                root.AddComponent<WaitDriver>();
                var blocker = NewRect("WaitBlocker", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                AddImage(blocker, Color.clear, raycast: true);
                Set(so, "_blocker", blocker.gameObject);

                var spinner = NewRect("WaitSpinner_PH_64x64", blocker, Center, Center, new Vector2(0, 20), new Vector2(64, 64));
                AddImage(spinner, Color.white, raycast: false);
                Set(so, "_spinner", spinner.gameObject);

                var label = NewRect("WaitLabel_PH_400x60", blocker, Center, Center, new Vector2(0, -50), new Vector2(400, 60));
                var text = label.gameObject.AddComponent<Text>();
                text.font = UiFont.Load();
                text.fontSize = 36;
                text.color = Color.white;
                text.alignment = TextAnchor.MiddleCenter;
                text.raycastTarget = false;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = LabelOutline;
                outline.effectDistance = new Vector2(2, -2);
                Set(so, "_label", label.gameObject);
                Set(so, "_text", text);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Trạng thái lúc nạp như bản dựng bằng code: ô xoay và chữ chỉ bật sau ShowAfterSeconds.
                spinner.gameObject.SetActive(false);
                label.gameObject.SetActive(false);
                blocker.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, WaitPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject NewCanvas(string name, int sortingOrder)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            return root;
        }

        private static void Set(SerializedObject so, string property, UnityEngine.Object value)
        {
            var p = so.FindProperty(property) ?? throw new InvalidOperationException($"{so.targetObject.GetType().Name} has no {property}");
            p.objectReferenceValue = value;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private static Text NewText(string name, Transform parent, Font font, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var text = NewRect(name, parent, anchor, anchor, position, box).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
