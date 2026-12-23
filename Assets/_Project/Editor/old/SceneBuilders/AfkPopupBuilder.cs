using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Tách nguyên văn từ RestaurantSceneBuilder khi bỏ AFK (Kattery v2); không biên dịch (D-025).
    public static class AfkPopupBuilder
    {
        internal static readonly Vector2 AfkPopupSize = new(1100, 700);

        // Popup Thu AFK (spec 5.4): vắng bao lâu, Coin chờ, chất lượng, hệ số, Coin nhận, mẹo, Thu thập / Để sau.
        private static AfkPopup BuildAfkPopup(RectTransform canvas, Font font, Sprite sprite)
        {
            var (root, box) = PopupFrame(canvas, sprite, "AfkPopupRoot", "AfkPopupBox", AfkPopupSize);
            var title = PopupLabel(box, font, "TitleText", "restaurant.afk_title", 54, DarkText, -30, 800, 70);
            title.fontStyle = FontStyle.Bold;
            var summary = PopupLine(box, font, "SummaryText", "", 36, DarkText, -125, 960, 260);
            summary.alignment = TextAnchor.UpperLeft;
            var tip = PopupLine(box, font, "TipText", "", 30, SoftText, -395, 1000, 50);
            var full = PopupLine(box, font, "FullText", "", 34, FullText, -450, 1000, 48);
            var message = PopupLine(box, font, "MessageText", "", 30, IncidentHintText, -505, 1000, 48);
            var later = NewButton("LaterButton", box, sprite, font, UiText.Get("restaurant.later"), GreyButton, BottomCenter, new Vector2(0, 40), new Vector2(340, 100));
            NavBarBuilder.OverBar(root);
            root.gameObject.SetActive(false);

            var popup = NewRect("AfkPopup", canvas).gameObject.AddComponent<AfkPopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_summaryText").objectReferenceValue = summary;
            so.FindProperty("_tipText").objectReferenceValue = tip;
            so.FindProperty("_fullText").objectReferenceValue = full;
            so.FindProperty("_messageText").objectReferenceValue = message;
            so.FindProperty("_laterButton").objectReferenceValue = later;
            so.FindProperty("_laterLabel").objectReferenceValue = later.GetComponentInChildren<Text>();
            so.ApplyModifiedPropertiesWithoutUndo();
            return popup;
        }
    }
}
