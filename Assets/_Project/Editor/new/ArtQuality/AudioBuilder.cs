using System.IO;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Âm thanh: asset SoundBank_PH (slot trống chờ user thả clip) và UI âm thanh (nút loa Tiêu đề, mục Âm thanh ở Menu).
    // Dựng lại scene KHÔNG đụng clip: clip nằm trong asset SoundBank, scene chỉ trỏ tới asset đó.
    internal static class AudioBuilder
    {
        public const string BankPath = "Assets/_Project/Audio/new/SoundBank_PH.asset";

        private static readonly Vector2 TopRight = new(1, 1);
        private static readonly Vector2 TopCenter = new(0.5f, 1);
        internal static readonly Color Panel = new(0.16f, 0.20f, 0.32f);

        // Tạo asset nếu chưa có và thêm slot còn thiếu; không bao giờ xoá clip đã gán.
        [MenuItem("Tools/BunDauPeo/Ensure Sound Bank")]
        public static SoundBank EnsureBank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(BankPath)!);
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            if (bank.EnsureSlots())
            {
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
            }

            return bank;
        }

        // Loa tròn góc trên-phải Tiêu đề (hình vuông có sẵn; Unity không có sprite tròn sẵn dùng được ở đây, user đổi sau).
        public static AudioMuteButton AddTitleSpeaker(RectTransform canvas, Sprite sprite, Font font)
        {
            var b = NewButton("AudioMuteBtn_PH_110x110", canvas, sprite, font, "", Color.white, TopRight, new Vector2(-20, -20), new Vector2(110, 110));
            return Wire(b, speaker: true, fontSize: 28);
        }

        // Mục Âm thanh trong Menu: nút bật/tắt + hai thanh trượt, trong một khung.
        public static void BuildMenuSection(RectTransform frame, Sprite sprite, Font font, Vector2 position)
        {
            var section = NewRect("AudioSection_PH_700x210", frame);
            Place(section, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(700, 210));
            AddImage(section, sprite, Panel, raycast: false);

            var title = NewLabel("AudioTitle", section, font, "audio.title", 40, TextAnchor.MiddleLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -5), new Vector2(360, 60));
            var mute = NewButton("AudioMuteBtn_PH_220x56", section, sprite, font, "", Color.white, TopRight, new Vector2(-30, -8), new Vector2(220, 56));
            var muteView = Wire(mute, speaker: false, fontSize: 32);

            var group = NewRect("SliderRows", section);
            Stretch(group);
            var dim = group.gameObject.AddComponent<CanvasGroup>();
            var music = SliderRow(group, sprite, font, "Music", "audio.music", -95);
            var sfx = SliderRow(group, sprite, font, "Sfx", "audio.sfx", -160);

            var panel = section.gameObject.AddComponent<AudioSettingsPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_music").objectReferenceValue = music;
            so.FindProperty("_sfx").objectReferenceValue = sfx;
            so.FindProperty("_dim").objectReferenceValue = dim;
            so.ApplyModifiedPropertiesWithoutUndo();
            _ = muteView;
        }

        private static AudioMuteButton Wire(Button button, bool speaker, int fontSize)
        {
            var label = button.GetComponentInChildren<Text>();
            label.fontSize = fontSize;
            label.color = Color.white;
            var view = button.gameObject.AddComponent<AudioMuteButton>();
            var so = new SerializedObject(view);
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_image").objectReferenceValue = button.GetComponent<Image>();
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_speakerWording").boolValue = speaker;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Slider SliderRow(RectTransform parent, Sprite sprite, Font font, string id, string labelKey, float y)
        {
            var label = NewLabel(id + "Label", parent, font, labelKey, 34, TextAnchor.MiddleLeft, Color.white);
            Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, y + 30), new Vector2(200, 60));

            var go = DefaultControls.CreateSlider(new DefaultControls.Resources { standard = sprite, background = sprite, knob = sprite });
            go.name = id + "Slider_PH_400x20";
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            Place(rect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(250, y + 10), new Vector2(400, 20));
            // Tay cầm to hơn thanh để dễ chạm; phần còn lại giữ mặc định của Unity.
            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            ((RectTransform)slider.handleRect).sizeDelta = new Vector2(40, 50);
            return slider;
        }
    }
}
