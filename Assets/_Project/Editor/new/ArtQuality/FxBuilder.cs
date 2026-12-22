using System.IO;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Hiệu ứng (Âm-3): FxBank_PH và các prefab hạt `Fx<Tên>_PH` ở Assets/_Project/Art/new/Fx, rồi FxLayer trong scene. Hình tạm = sprite có sẵn
    // (Square_PH, Coin_PH). Prefab đã có thì GIỮ (user thay bằng prefab thật rồi dựng lại scene không mất); chỉ tạo cái còn thiếu.
    internal static class FxBuilder
    {
        public const string Folder = "Assets/_Project/Art/new/Fx";
        public const string BankPath = Folder + "/FxBank_PH.asset";

        private sealed class Spec
        {
            public FxId Id;
            public int Parts;
            public bool Coin;
            public Color Color;
            public float Size;
            public float Life;
            public float SpeedMin, SpeedMax, Gravity, Center, Spread, StartScale, EndScale;
            public Vector2 Area;
            public bool Loop;
        }

        // Số hạt ≤ UiFxBurst.MaxParts; góc 90 = lên, 270 = xuống.
        private static readonly Spec[] Specs =
        {
            new() { Id = FxId.CoinBurst, Parts = 12, Coin = true, Color = Color.white, Size = 38, Life = 0.8f, SpeedMin = 250, SpeedMax = 520, Gravity = 1100, Center = 90, Spread = 140, StartScale = 1f, EndScale = 0.6f },
            new() { Id = FxId.LevelUp, Parts = 28, Color = new Color(1f, 0.85f, 0.25f), Size = 22, Life = 1.4f, SpeedMin = 200, SpeedMax = 700, Gravity = 500, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.3f, Area = new Vector2(500, 60) },
            new() { Id = FxId.StoryUnlock, Parts = 20, Color = new Color(0.72f, 0.55f, 1f), Size = 20, Life = 1.2f, SpeedMin = 150, SpeedMax = 450, Gravity = 200, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f, Area = new Vector2(300, 100) },
            new() { Id = FxId.Upgrade, Parts = 16, Color = new Color(0.45f, 0.9f, 0.5f), Size = 20, Life = 0.9f, SpeedMin = 150, SpeedMax = 420, Gravity = 300, Center = 90, Spread = 200, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.PlacePuff, Parts = 10, Color = new Color(0.85f, 0.8f, 0.7f), Size = 26, Life = 0.55f, SpeedMin = 60, SpeedMax = 200, Gravity = -120, Center = 90, Spread = 360, StartScale = 0.6f, EndScale = 1.6f },
            new() { Id = FxId.IconicArrive, Parts = 18, Color = new Color(1f, 0.95f, 0.5f), Size = 18, Life = 1.0f, SpeedMin = 120, SpeedMax = 320, Gravity = 0, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.Hit, Parts = 10, Color = new Color(1f, 0.95f, 0.8f), Size = 16, Life = 0.4f, SpeedMin = 250, SpeedMax = 600, Gravity = 0, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.Heal, Parts = 10, Color = new Color(0.4f, 1f, 0.55f), Size = 18, Life = 0.8f, SpeedMin = 60, SpeedMax = 180, Gravity = -200, Center = 90, Spread = 120, StartScale = 1f, EndScale = 0.3f, Area = new Vector2(100, 40) },
            new() { Id = FxId.Down, Parts = 14, Color = new Color(0.55f, 0.55f, 0.6f), Size = 22, Life = 0.7f, SpeedMin = 80, SpeedMax = 260, Gravity = 400, Center = 90, Spread = 300, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.Confetti, Parts = 30, Color = new Color(1f, 0.5f, 0.7f), Size = 18, Life = 1.8f, SpeedMin = 300, SpeedMax = 900, Gravity = 900, Center = 90, Spread = 120, StartScale = 1f, EndScale = 0.8f, Area = new Vector2(900, 0) },
            new() { Id = FxId.GachaRevealLow, Parts = 12, Color = new Color(0.6f, 0.75f, 1f), Size = 18, Life = 0.9f, SpeedMin = 150, SpeedMax = 400, Gravity = 200, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.GachaRevealMid, Parts = 20, Color = new Color(0.8f, 0.6f, 1f), Size = 20, Life = 1.1f, SpeedMin = 200, SpeedMax = 550, Gravity = 200, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.GachaRevealTop, Parts = 30, Color = new Color(1f, 0.82f, 0.2f), Size = 24, Life = 1.5f, SpeedMin = 250, SpeedMax = 750, Gravity = 250, Center = 90, Spread = 360, StartScale = 1f, EndScale = 0.2f },
            new() { Id = FxId.Rain, Parts = 30, Color = new Color(0.7f, 0.82f, 1f, 0.35f), Size = 6, Life = 1.1f, SpeedMin = 900, SpeedMax = 1200, Gravity = 0, Center = 260, Spread = 6, StartScale = 1f, EndScale = 1f, Area = new Vector2(2200, 0), Loop = true },
        };

        // Tạo asset/prefab còn thiếu và gán slot còn trống; không đè gì đã có.
        [MenuItem("Tools/BunDauPeo/Ensure Fx Bank")]
        public static FxBank EnsureBank()
        {
            Directory.CreateDirectory(Folder);
            var bank = AssetDatabase.LoadAssetAtPath<FxBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<FxBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }

            var dirty = bank.EnsureSlots();
            foreach (var spec in Specs)
            {
                var slot = bank.Find(spec.Id);
                if (slot.Prefab != null) continue;
                slot.Prefab = EnsurePrefab(spec);
                dirty = true;
            }

            if (dirty)
            {
                EditorUtility.SetDirty(bank);
                AssetDatabase.SaveAssets();
            }

            return bank;
        }

        private static UiFxBurst EnsurePrefab(Spec spec)
        {
            var path = $"{Folder}/Fx{spec.Id}_PH.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing.GetComponent<UiFxBurst>();

            var root = new GameObject($"Fx{spec.Id}_PH", typeof(RectTransform), typeof(UiFxBurst));
            ((RectTransform)root.transform).sizeDelta = Vector2.zero;
            var sprite = FindSprite(spec.Coin ? "Coin_PH_38x38" : "Square_PH_64x64");
            var parts = new RectTransform[spec.Parts];
            for (var i = 0; i < spec.Parts; i++)
            {
                var go = new GameObject($"Part{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(root.transform, false);
                var rect = (RectTransform)go.transform;
                rect.sizeDelta = new Vector2(spec.Size, spec.Id == FxId.Rain ? spec.Size * 7f : spec.Size);
                var image = go.GetComponent<Image>();
                image.sprite = sprite;
                image.raycastTarget = false;
                // Mỗi hạt lệch màu nhẹ cho đỡ đơn điệu (hạt xu giữ nguyên hình).
                image.color = spec.Coin ? Color.white : Color.Lerp(spec.Color, Color.white, (i % 3) * 0.15f);
                parts[i] = rect;
            }

            var burst = root.GetComponent<UiFxBurst>();
            var so = new SerializedObject(burst);
            var array = so.FindProperty("_parts");
            array.arraySize = parts.Length;
            for (var i = 0; i < parts.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            so.FindProperty("_lifetime").floatValue = spec.Life;
            so.FindProperty("_speedMin").floatValue = spec.SpeedMin;
            so.FindProperty("_speedMax").floatValue = spec.SpeedMax;
            so.FindProperty("_gravity").floatValue = spec.Gravity;
            so.FindProperty("_centerDegrees").floatValue = spec.Center;
            so.FindProperty("_spreadDegrees").floatValue = spec.Spread;
            so.FindProperty("_startScale").floatValue = spec.StartScale;
            so.FindProperty("_endScale").floatValue = spec.EndScale;
            so.FindProperty("_area").vector2Value = spec.Area;
            so.FindProperty("_loop").boolValue = spec.Loop;
            so.ApplyModifiedPropertiesWithoutUndo();

            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved.GetComponent<UiFxBurst>();
        }

        private static Sprite FindSprite(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name, new[] { "Assets/_Project/Art/new/Restaurant" }))
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null) return sprite;
            }

            return null;
        }

        // Lớp hiệu ứng phủ canvas: Canvas con vẽ trên mọi hộp (sortingOrder 20, không có GraphicRaycaster nên không nhận chạm).
        public static FxLayer AddLayer(RectTransform canvas, bool withHooks)
        {
            var bank = EnsureBank();
            var root = new GameObject("FxLayer", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(canvas, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var sub = root.GetComponent<Canvas>();
            sub.overrideSorting = true;
            sub.sortingOrder = 20;
            var layer = root.AddComponent<FxLayer>();
            var so = new SerializedObject(layer);
            so.FindProperty("_bank").objectReferenceValue = bank;
            so.FindProperty("_root").objectReferenceValue = rect;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (withHooks) root.AddComponent<FxHooks>();
            return layer;
        }
    }
}
