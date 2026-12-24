using BunDauPeo.Core;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.ChessBattleBuilder;
using static BunDauPeo.EditorTools.GachaSceneBuilder;
using Object = UnityEngine.Object;

namespace BunDauPeo.EditorTools
{
    // Mục Cutscene Ulti trong Menu (spec Trận cờ 6, khung F). Một hàng nằm giữa tiêu đề và nút Ngôn ngữ: cột nút bên dưới đã kín chiều cao, đứng cạnh cột thì khung lệch.
    public static class CutsceneMenuBuilder
    {
        private static readonly string[] Keys = { "cutscene.always", "cutscene.daily", "cutscene.never" };

        // Chạy lại được; chỉ thay đúng mục này trong prefab Menu. Gọi khi Editor đóng:
        // unity run . -- -executeMethod BunDauPeo.EditorTools.CutsceneMenuBuilder.Patch
        [MenuItem("Tools/BunDauPeo/Rebuild Cutscene Menu Section")]
        public static void Patch()
        {
            ChessDataSetup.Ensure();
            LoadAssets();
            var contents = PrefabUtility.LoadPrefabContents(InventoryPrefabBuilder.MenuPanelPath);
            try
            {
                var frame = (RectTransform)contents.transform.Find("MenuFrameOuter/MenuFrame");
                var old = frame.GetComponentInChildren<CutsceneOptions>(true);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Build(frame, UiSprite, UiFont.Load());
                PrefabUtility.SaveAsPrefabAsset(contents, InventoryPrefabBuilder.MenuPanelPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        public static void Build(RectTransform frame, Sprite sprite, Font font)
        {
            var center = new Vector2(0.5f, 0.5f);
            var left = new Vector2(0f, 0.5f);
            var section = NewRect("CutsceneSection_PH_1000x100", frame);
            Place(section, center, center, new Vector2(0, 364), new Vector2(1000, 100));
            AddImage(section, sprite, AudioBuilder.Panel, raycast: false);
            var title = NewLabel("CutsceneTitle", section, font, "cutscene.title", 28, TextAnchor.MiddleLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, left, left, new Vector2(20, 26), new Vector2(280, 44));

            var options = new Object[Keys.Length];
            for (var i = 0; i < Keys.Length; i++)
            {
                var option = BattleSceneBuilder.LabelButton("CutsceneOption_PH_220x84", section, sprite, font, Keys[i], Color.white, left, new Vector2(310 + 228 * i, 0), new Vector2(220, 84));
                var label = option.GetComponentInChildren<Text>();
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 20;
                label.fontSize = label.resizeTextMaxSize = 26; // lúc lưu Unity kéo cỡ tối đa lên bằng fontSize
                options[i] = option;
            }

            var note = NewLabel("CutsceneNote", section, font, "cutscene.note", 20, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.8f));
            Place(note.rectTransform, left, left, new Vector2(20, -22), new Vector2(280, 52));

            var view = section.gameObject.AddComponent<CutsceneOptions>();
            var so = new SerializedObject(view);
            ProjectSetup.SetObjects(so.FindProperty("_options"), options);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
