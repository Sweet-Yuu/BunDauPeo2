using System.IO;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.EditorTools.ChessBattleBuilder;
using static BunDauPeo.EditorTools.GachaSceneBuilder;

namespace BunDauPeo.EditorTools
{
    // Mỗi mèo một cutscene Ulti: prefab riêng và thư mục ảnh riêng, chép ra từ hình tạm nên thay của con này không đụng con khác.
    // Chỉ tạo cái còn thiếu, không bao giờ ghi đè prefab, ảnh hay ô user đã đặt. Gọi từ ChessDataSetup.Run.
    public static class UltimateCutsceneBuilder
    {
        public const string PrefabFolder = "Assets/_Project/UI/Prefabs/new/Cutscenes";
        public const string ArtFolder = BattleArtImporter.Folder + "/Ulti";
        private static readonly Vector2 TopLeft = new(0f, 1f), Center = new(0.5f, 0.5f);

        // Giây của từng Ulti (đề xuất 2026-12-25); mèo mới có chiêu ngoài bảng thì lấy mặc định của component.
        private static readonly (string Skill, float Seconds)[] Lengths =
        {
            ("final_pounce", 1.9f), ("never_give_up", 2.2f), ("command", 2.3f), ("sweep", 2.4f), ("blade_storm", 2.5f), ("smite", 2.7f), ("crowned_wrath", 2.7f),
        };

        public static void EnsureAll()
        {
            foreach (var path in AssetDatabase.FindAssets("t:CharacterDefinition").Select(AssetDatabase.GUIDToAssetPath))
            {
                var character = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                Ensure(character, character.name, "_ultimateCutscene", character.ChessClass, character.ChessUltimate);
                Ensure(character, character.name + "_promoted", "_chessPromotion.Cutscene", character.ChessPromotion.Class, character.ChessPromotion.Ultimate);
            }

            AssetDatabase.SaveAssets();
        }

        private static void Ensure(CharacterDefinition character, string id, string slot, BunDauPeo.Rules.ChessClass chessClass, ChessSkillDefinition skill)
        {
            if (skill == null || character.Animations == null) return;
            var so = new SerializedObject(character);
            var property = so.FindProperty(slot);
            if (property.objectReferenceValue != null) return;
            var path = $"{PrefabFolder}/Cutscene_{id}_PH_1920x1080.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            property.objectReferenceValue = prefab != null ? prefab : Build(path, id, chessClass, skill, character.Animations);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(character);
        }

        private static GameObject Build(string path, string id, BunDauPeo.Rules.ChessClass chessClass, ChessSkillDefinition skill, CharacterAnimationSet animations)
        {
            var folder = $"{ArtFolder}/{id}";
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();
            Sprite Own(string name, string source)
            {
                var size = Path.GetFileNameWithoutExtension(source).Split('_').Last();
                var target = $"{folder}/{name}_PH_{size}.png";
                if (!File.Exists(target) && !AssetDatabase.CopyAsset(source, target)) throw new IOException($"cannot copy {source}");
                return AssetDatabase.LoadAssetAtPath<Sprite>(target);
            }

            Sprite Art(string name) => Own(name, $"{ArtFolder}/Ulti{name}_PH_{(name == "Star" ? "128x128" : "512x512")}.png");
            var cast = animations.Cast.Frames;
            Sprite Pose(string name, int frame) => Own(name, AssetDatabase.GetAssetPath(cast[Mathf.Min(frame, cast.Count - 1)]));
            var effects = skill.Effect == null ? System.Array.Empty<Sprite>() : skill.Effect.Frames.Select((f, i) => Own($"Effect_{i + 1:00}", AssetDatabase.GetAssetPath(f))).ToArray();
            var shots = new (string Field, Sprite Picture, Vector2 From, Vector2 To, float ScaleFrom, float ScaleTo)[]
            {
                ("_charge", Pose("Charge", 0), new(0f, -300f), new(0f, -300f), 1.25f, 1.7f),
                // Mặt cao hơn chân 249 px trong ảnh 512, nên hạ chân xuống chừng đó lần phóng thì mặt vào giữa màn.
                ("_face", Pose("Face", 1), new(900f, -1170f), new(60f, -1046f), 4.7f, 4.2f),
                ("_release", Pose("Release", 2), new(-900f, -330f), new(-470f, -330f), 1.5f, 1.85f),
            };

            var go = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(RectTransform));
            try
            {
                const float Tile = 2900f;
                var root = (RectTransform)go.transform;
                Stretch(root);
                var back = AddImage(root, null, Color.black, raycast: false);
                Image Middle(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
                {
                    var rect = NewRect(name, parent);
                    Place(rect, Center, Center, new Vector2(x, y), new Vector2(w, h));
                    return AddImage(rect, sprite, Color.white, raycast: false);
                }

                var rays = Middle(root, "UltiRays_PH_512x512", 0, 0, 2900, 2900, Art("Rays"));
                var lines = NewRect("UltiLines", root);
                Place(lines, Center, Center, Vector2.zero, new Vector2(Tile, 1500));
                for (var i = 0; i < 2; i++) Middle(lines, $"UltiLines{i}_PH_512x512", i * Tile, 0, Tile, 1500, Art("Lines")).color = new Color(1f, 1f, 1f, 0.55f);
                var stars = NewRect("UltiStars", root);
                Place(stars, Center, Center, Vector2.zero, Vector2.one);
                for (var i = 0; i < 12; i++) Middle(stars, $"UltiStar{i}_PH_128x128", 0, 0, 110, 110, Art("Star")).color = i % 2 == 0 ? Yellow : Color.white;
                var portrait = Standing(root, "UltiPortrait_PH_512x512", 512, 512, null);
                var effect = Middle(root, "UltiEffect_PH_760x760", 430, 130, 760, 760, null);

                var band = NewRect("UltiNameBand_PH_1120x250", root);
                Place(band, Center, Center, new Vector2(380, -290), new Vector2(1120, 250));
                band.localRotation = Quaternion.Euler(0f, 0f, 4f);
                AddImage(band, null, new Color(0f, 0f, 0f, 0.6f), raycast: false);
                var group = band.gameObject.AddComponent<CanvasGroup>();
                var name = Outlined(Label(band, "UltiName", 40, 16, 1040, 56, 40, TextAnchor.MiddleCenter, Yellow));
                var skillText = Outlined(Label(band, "UltiSkill", 40, 80, 1040, 140, 100, TextAnchor.MiddleCenter, Color.white));
                // Label lấy font của lượt dựng scene, ở đây chưa có.
                name.font = skillText.font = UiFont.Load();
                Fit(skillText, 48);
                // Bật quanh giữa chữ.
                Place(skillText.rectTransform, TopLeft, Center, new Vector2(560, -150), new Vector2(1040, 140));

                var flash = NewRect("UltiFlash_PH_1920x1080", root);
                Stretch(flash);
                var flashImage = AddImage(flash, null, Color.white, raycast: false);

                portrait.sprite = shots[0].Picture;
                var view = go.AddComponent<ThreeShotCutscene>();
                var palette = UiPalette.Current.Chess;
                var dark = palette.UltiDim;
                dark.a = 1f;
                ProjectSetup.Apply(view, so =>
                {
                    void Set(string field, Object value) => so.FindProperty(field).objectReferenceValue = value;
                    var length = Lengths.FirstOrDefault(l => skill.name.EndsWith(l.Skill));
                    if (length.Skill != null) so.FindProperty("_seconds").floatValue = length.Seconds;
                    foreach (var shot in shots)
                    {
                        var slot = so.FindProperty(shot.Field);
                        slot.FindPropertyRelative("Picture").objectReferenceValue = shot.Picture;
                        slot.FindPropertyRelative("From").vector2Value = shot.From;
                        slot.FindPropertyRelative("To").vector2Value = shot.To;
                        slot.FindPropertyRelative("ScaleFrom").floatValue = shot.ScaleFrom;
                        slot.FindPropertyRelative("ScaleTo").floatValue = shot.ScaleTo;
                    }

                    so.FindProperty("_chargeBack").colorValue = dark;
                    so.FindProperty("_mainBack").colorValue = palette.ClassText(chessClass);
                    ProjectSetup.SetObjects(so.FindProperty("_effectFrames"), effects);
                    ProjectSetup.SetObjects(so.FindProperty("_cats"), new Object[] { portrait });
                    Set("_back", back);
                    Set("_rays", rays);
                    Set("_lines", lines);
                    Set("_portrait", portrait);
                    Set("_effect", effect);
                    Set("_stars", stars);
                    Set("_nameBand", group);
                    Set("_name", name);
                    Set("_skill", skillText);
                    Set("_flash", flashImage);
                });
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
