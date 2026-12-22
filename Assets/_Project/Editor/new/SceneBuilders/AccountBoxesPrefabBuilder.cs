using System;
using System.Collections.Generic;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Dựng prefab Resources/AccountBoxes từ bố cục cũ của AccountBoxes.Build() (spec 2026-12-16 5.5). Chạy lại được, ghi đè prefab;
    // từ đó về sau prefab là bản chính (chỉnh trong Inspector), chạy lại sẽ mất chỉnh tay.
    public static class AccountBoxesPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/UI/Resources/new/AccountBoxes.prefab";

        private static readonly Color Dim = new(0, 0, 0, 0.6f);
        private static readonly Color Panel = new(0.13f, 0.16f, 0.22f);
        private static readonly Color Gold = new(1f, 0.85f, 0.4f);
        private static readonly Color Green = new(0.22f, 0.55f, 0.32f);
        private static readonly Color Grey = new(0.35f, 0.38f, 0.45f);
        private static readonly Color Field = new(0.07f, 0.09f, 0.13f);
        private static readonly Color Red = new(1f, 0.55f, 0.5f);
        private static readonly Color Hint = new(0.7f, 0.75f, 0.85f);
        private static readonly Color Placeholder = new(1, 1, 1, 0.4f);

        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 Top = new(0.5f, 1f);
        private static readonly Vector2 Bottom = new(0.5f, 0f);

        private static Font _font;
        private static List<(Text Text, string Key)> _labels;
        private static SerializedObject _so;

        // Không gắn menu: chạy lại sẽ xoá chỉnh tay trong prefab. Gọi bằng unity run -executeMethod.
        public static void Build()
        {
            ProjectSetup.EnsurePopupTween();
            _font = UiFont.Load();
            _labels = new List<(Text, string)>();

            var root = new GameObject("AccountBoxes", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = AccountBoxes.SortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1f;
                var view = root.AddComponent<AccountBoxesView>();
                _so = new SerializedObject(view);
                Set("_tween", AssetDatabase.LoadAssetAtPath<PopupTweenSettings>(ProjectSetup.PopupTweenPath));

                var dim = NewRect("AccountDim", root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                AddImage(dim, Dim);
                Set("_dim", dim.gameObject.AddComponent<CanvasGroup>());

                BuildChoose(dim);
                BuildCredential(dim);
                BuildConflict(dim);
                BuildConfirm(dim);
                BuildItch(dim, "_itchShort", "ItchBox_PH_900x520", 520, paste: false);
                BuildItch(dim, "_itchPaste", "ItchBox_PH_900x700", 700, paste: true);

                var labels = _so.FindProperty("_labels");
                labels.arraySize = _labels.Count;
                for (var i = 0; i < _labels.Count; i++)
                {
                    var element = labels.GetArrayElementAtIndex(i);
                    element.FindPropertyRelative("Text").objectReferenceValue = _labels[i].Text;
                    element.FindPropertyRelative("Key").stringValue = _labels[i].Key;
                }
                _so.ApplyModifiedPropertiesWithoutUndo();

                foreach (Transform box in dim) box.gameObject.SetActive(false);
                dim.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                _so = null;
                _labels = null;
            }
        }

        private static void Set(string property, UnityEngine.Object value)
        {
            var p = _so.FindProperty(property) ?? throw new InvalidOperationException($"AccountBoxesView has no {property}");
            p.objectReferenceValue = value;
        }

        // Hộp chọn cách cao 600, Huỷ neo đáy: nút "Tên đăng nhập…" (355–445 từ mép trên) không còn đè Huỷ (465–545).
        private static void BuildChoose(RectTransform dim)
        {
            var box = NewBox("AccountBox_PH_900x600", dim, 600);
            Set("_choose", box);
            Set("_chooseTitle", Bold(NewText("Title", box, 52, Gold, Top, new Vector2(0, -60), new Vector2(840, 80))));
            Set("_chooseNote", NewText("Note", box, 30, Red, Top, new Vector2(0, -150), new Vector2(820, 70)));
            Set("_google", NewButton("AccountGoogleBtn_PH_700x90", box, "account.google", Green, Top, new Vector2(0, -250), new Vector2(700, 90)));
            Set("_userPass", NewButton("AccountUserPassBtn_PH_700x90", box, "account.userpass", Green, Top, new Vector2(0, -355), new Vector2(700, 90)));
            Set("_chooseCancel", NewButton("AccountCancelBtn_PH_300x80", box, "common.cancel", Grey, Bottom, new Vector2(0, 55), new Vector2(300, 80)));
        }

        private static void BuildItch(RectTransform dim, string field, string name, float height, bool paste)
        {
            var box = NewBox(name, dim, height);
            Set(field + ".Root", box);
            Set(field + ".Title", Bold(NewText("Title", box, 46, Gold, Top, new Vector2(0, -55), new Vector2(840, 80))));
            var body = NewText("Body", box, 30, Color.white, Top, new Vector2(0, -185), new Vector2(820, 150));
            var note = NewText("Note", box, 28, Red, Top, new Vector2(0, -310), new Vector2(820, 90));
            Set(field + ".Body", body);
            Set(field + ".Note", note);
            if (!paste)
            {
                var primary = NewButton("ItchPrimaryBtn_PH_380x90", box, null, Green, Bottom, new Vector2(-200, 55), new Vector2(380, 90));
                Set(field + ".Primary", primary);
                Set(field + ".PrimaryLabel", primary.GetComponentInChildren<Text>());
                Set(field + ".Cancel", NewButton("ItchCancelBtn_PH_300x90", box, "common.cancel", Grey, Bottom, new Vector2(200, 55), new Vector2(300, 90)));
                return;
            }

            body.rectTransform.anchoredPosition = new Vector2(0, -190);
            body.rectTransform.sizeDelta = new Vector2(820, 140);
            note.rectTransform.anchoredPosition = new Vector2(0, -305);
            note.rectTransform.sizeDelta = new Vector2(820, 50);
            var hint = NewText("Hint", box, 28, Hint, Top, new Vector2(0, -370), new Vector2(820, 50));
            _labels.Add((hint, "account.itch_paste_hint"));
            var input = NewInput("ItchPasteInput_PH_700x80", box, "account.itch_paste_ph", new Vector2(0, -415), false);
            input.characterLimit = 256;
            Set(field + ".Input", input);
            var reopen = NewButton("ItchReopenBtn_PH_270x90", box, null, Green, Bottom, new Vector2(-300, 55), new Vector2(270, 90));
            Set(field + ".Primary", reopen);
            Set(field + ".PrimaryLabel", reopen.GetComponentInChildren<Text>());
            Set(field + ".Confirm", NewButton("ItchPasteBtn_PH_270x90", box, "account.itch_paste_btn", Green, Bottom, new Vector2(0, 55), new Vector2(270, 90)));
            Set(field + ".Cancel", NewButton("ItchPasteCancelBtn_PH_270x90", box, "common.cancel", Grey, Bottom, new Vector2(300, 55), new Vector2(270, 90)));
        }

        private static void BuildCredential(RectTransform dim)
        {
            var box = NewBox("CredentialBox_PH_900x620", dim, 620);
            Set("_credential", box);
            Set("_credTitle", Bold(NewText("Title", box, 52, Gold, Top, new Vector2(0, -60), new Vector2(840, 80))));
            Set("_user", NewInput("CredentialUser_PH_700x80", box, "account.username", new Vector2(0, -165), false));
            Set("_pass", NewInput("CredentialPass_PH_700x80", box, "account.password", new Vector2(0, -265), true));
            Set("_credHint", NewText("Hint", box, 26, Hint, Top, new Vector2(0, -390), new Vector2(820, 60)));
            Set("_credError", NewText("Error", box, 32, Red, Top, new Vector2(0, -445), new Vector2(820, 50)));
            var action = NewButton("CredentialActionBtn_PH_380x90", box, null, Green, Bottom, new Vector2(-200, 55), new Vector2(380, 90));
            Set("_credAction", action);
            Set("_credActionLabel", action.GetComponentInChildren<Text>());
            Set("_credCancel", NewButton("CredentialCancelBtn_PH_300x90", box, "common.cancel", Grey, Bottom, new Vector2(200, 55), new Vector2(300, 90)));
        }

        // Hộp xác nhận mất tiến độ ẩn danh, hiện ngay trước khi gọi SignIn (spec đợt 3 8.3).
        private static void BuildConfirm(RectTransform dim)
        {
            var box = NewBox("ConfirmLoseBox_PH_900x420", dim, 420);
            Set("_confirm", box);
            _labels.Add((Bold(NewText("Title", box, 40, Gold, Top, new Vector2(0, -70), new Vector2(840, 80))), "account.confirm_title"));
            _labels.Add((NewText("Body", box, 30, Color.white, Top, new Vector2(0, -200), new Vector2(820, 140)), "account.warn_lose"));
            Set("_confirmOk", NewButton("ConfirmOkBtn_PH_340x100", box, "account.signin", Green, Bottom, new Vector2(-200, 50), new Vector2(340, 100)));
            Set("_confirmCancel", NewButton("ConfirmCancelBtn_PH_340x100", box, "common.cancel", Grey, Bottom, new Vector2(200, 50), new Vector2(340, 100)));
        }

        private static void BuildConflict(RectTransform dim)
        {
            var box = NewBox("ConflictBox_PH_900x420", dim, 420);
            Set("_conflict", box);
            _labels.Add((Bold(NewText("Title", box, 40, Gold, Top, new Vector2(0, -70), new Vector2(840, 80))), "account.conflict_title"));
            var body = NewText("Body", box, 34, Color.white, Top, new Vector2(0, -200), new Vector2(820, 140));
            _labels.Add((body, "account.conflict_body"));
            Set("_conflictBody", body);
            Set("_conflictSwitch", NewButton("ConflictSwitchBtn_PH_340x100", box, "account.switch", Green, Bottom, new Vector2(-200, 50), new Vector2(340, 100)));
            Set("_conflictCancel", NewButton("ConflictCancelBtn_PH_340x100", box, "common.cancel", Grey, Bottom, new Vector2(200, 50), new Vector2(340, 100)));
        }

        private static RectTransform NewBox(string name, RectTransform dim, float height)
        {
            var box = NewRect(name, dim, Center, Center, Vector2.zero, new Vector2(900, height));
            AddImage(box, Panel);
            return box;
        }

        private static Text Bold(Text text)
        {
            text.fontStyle = FontStyle.Bold;
            return text;
        }

        // position là mép trên (neo Top) hoặc mép dưới (neo Bottom) của nút, như bố cục cũ.
        private static Button NewButton(string name, RectTransform parent, string labelKey, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent, anchor, anchor, anchor == Bottom ? position + new Vector2(0, size.y / 2) : position - new Vector2(0, size.y / 2), size);
            var image = AddImage(rect, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var label = NewText("Label", rect, 36, Color.white, Center, Vector2.zero, size);
            if (labelKey != null) _labels.Add((label, labelKey));
            return button;
        }

        private static InputField NewInput(string name, RectTransform parent, string placeholderKey, Vector2 position, bool password)
        {
            var rect = NewRect(name, parent, Top, Top, position - new Vector2(0, 40), new Vector2(700, 80));
            var image = AddImage(rect, Field);
            var text = NewText("Text", rect, 36, Color.white, Center, Vector2.zero, new Vector2(660, 80));
            text.alignment = TextAnchor.MiddleLeft;
            var placeholder = NewText("Placeholder", rect, 36, Placeholder, Center, Vector2.zero, new Vector2(660, 80));
            placeholder.alignment = TextAnchor.MiddleLeft;
            _labels.Add((placeholder, placeholderKey));
            var input = rect.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.contentType = password ? InputField.ContentType.Password : InputField.ContentType.Standard;
            input.characterLimit = 64;
            return input;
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

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        private static Text NewText(string name, Transform parent, int size, Color color, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var text = NewRect(name, parent, anchor, anchor, position, box).gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }
    }
}
