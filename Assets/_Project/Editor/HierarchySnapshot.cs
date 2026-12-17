using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BunDauPeo.EditorTools
{
    // Ghi mọi object dưới Canvas theo thứ tự vẽ + mọi giá trị serialized, để diff trước/sau khi sắp xếp Hierarchy (D-023, spec 6.3).
    // Đường dẫn chuẩn hoá bỏ nhóm và X đã thành cha của XRoot, nên chỉ thay đổi thật (thứ tự vẽ, giá trị, tham chiếu) mới lộ ra trong diff.
    public static class HierarchySnapshot
    {
        private static readonly HashSet<string> SkippedFields = new()
        {
            "m_Father", "m_Children", "m_PrefabInstance", "m_PrefabAsset", "m_CorrespondingSourceObject", "m_GameObject", "m_Component",
        };

        // Batch, Editor đóng: unity run . -- -executeMethod BunDauPeo.EditorTools.HierarchySnapshot.WriteFromCommandLine -snapshotOut <file>
        public static void WriteFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            var i = System.Array.IndexOf(args, "-snapshotOut");
            var result = i >= 0 && i + 1 < args.Length ? Write(RestaurantHierarchy.ScenePath, args[i + 1]) : "ERROR: missing -snapshotOut <file>";
            Debug.Log("HierarchySnapshot: " + result);
            if (result.StartsWith("ERROR")) EditorApplication.Exit(1);
        }

        public static string Write(string scenePath, string outFile)
        {
            var open = SceneManager.GetSceneByPath(scenePath);
            if (open.isLoaded && open.isDirty) return $"ERROR: {scenePath} has unsaved changes; save or discard them first.";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var canvas = scene.GetRootGameObjects().Single(g => g.name == "Canvas").transform;
                var lines = Lines(canvas, RestaurantHierarchy.GroupNames, RestaurantHierarchy.HolderToRoot).ToList();
                Directory.CreateDirectory(Path.GetDirectoryName(outFile));
                File.WriteAllLines(outFile, lines);
                return $"OK {lines.Count}";
            }
            finally
            {
                if (!open.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Nhóm: con của Canvas có tên trong groupNames. X: tổ tiên mà con trên đường đi là XRoot của nó. Chính object không bao giờ bị bỏ.
        internal static string Canonical(Transform t, ISet<string> groupNames, IReadOnlyDictionary<string, string> holderToRoot)
        {
            var parts = new List<string>();
            Transform child = null;
            for (var a = t; a != null; child = a, a = a.parent)
            {
                var isGroup = a.parent != null && a.parent.GetComponent<Canvas>() != null && groupNames.Contains(a.name);
                var isHolder = child != null && holderToRoot.TryGetValue(a.name, out var root) && child.name == root;
                if (a == t || !(isGroup || isHolder)) parts.Add(a.name);
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        // Theo chiều sâu. Nhóm không ra dòng. X (script, không hình) ra ở cuối, không ghi RectTransform: lồng cặp dời X lên trước XRoot và đặt X phủ kín
        // (test riêng ở RestaurantHierarchyTests), còn mọi object có hình giữ nguyên thứ tự.
        internal static IEnumerable<string> Lines(Transform canvasRoot, ISet<string> groupNames, IReadOnlyDictionary<string, string> holderToRoot)
        {
            var body = new List<string>();
            var holders = new List<string>();
            string Path(Transform t) => Canonical(t, groupNames, holderToRoot);
            bool IsGroup(Transform t) => t.parent == canvasRoot && groupNames.Contains(t.name);

            void Visit(Transform t)
            {
                var isHolder = t.parent != null && (t.parent == canvasRoot || IsGroup(t.parent)) && holderToRoot.ContainsKey(t.name);
                if (!IsGroup(t)) (isHolder ? holders : body).AddRange(ObjectLines(t, isHolder, Path));
                foreach (Transform c in t) Visit(c);
            }

            Visit(canvasRoot);
            return body.Concat(holders);
        }

        private static IEnumerable<string> ObjectLines(Transform t, bool skipRect, System.Func<Transform, string> path)
        {
            yield return path(t);
            foreach (var line in Fields(t.gameObject, path)) yield return line;
            foreach (var component in t.GetComponents<Component>())
            {
                if (component == null)
                {
                    yield return "  [missing script]";
                    continue;
                }
                yield return $"  [{component.GetType().Name}]";
                if (skipRect && component is Transform) continue;
                foreach (var line in Fields(component, path)) yield return line;
            }
        }

        // Next(true) để lấy cả ô ẩn: mảng, UnityEvent persistent calls, m_Script.
        private static IEnumerable<string> Fields(Object target, System.Func<Transform, string> path)
        {
            var property = new SerializedObject(target).GetIterator();
            var enter = true;
            while (property.Next(enter))
            {
                enter = false;
                if (SkippedFields.Contains(property.name)) continue;
                if (property.propertyType is SerializedPropertyType.Generic or SerializedPropertyType.ManagedReference or SerializedPropertyType.ExposedReference)
                {
                    enter = true;
                    continue;
                }
                yield return $"    {property.propertyPath}={Value(property, path)}";
            }
        }

        private static string F(double v) => v.ToString("R", CultureInfo.InvariantCulture);
        private static string F(params float[] v) => string.Join(",", v.Select(x => x.ToString("R", CultureInfo.InvariantCulture)));

        private static string Value(SerializedProperty p, System.Func<Transform, string> path)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer: return p.longValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Boolean: return p.boolValue ? "1" : "0";
                case SerializedPropertyType.Float: return F(p.doubleValue);
                case SerializedPropertyType.String: return "\"" + p.stringValue.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
                case SerializedPropertyType.Color: { var c = p.colorValue; return F(c.r, c.g, c.b, c.a); }
                case SerializedPropertyType.ObjectReference: return Ref(p.objectReferenceValue, path);
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Enum:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.Character: return p.intValue.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.Vector2: { var v = p.vector2Value; return F(v.x, v.y); }
                case SerializedPropertyType.Vector3: { var v = p.vector3Value; return F(v.x, v.y, v.z); }
                case SerializedPropertyType.Vector4: { var v = p.vector4Value; return F(v.x, v.y, v.z, v.w); }
                case SerializedPropertyType.Quaternion: { var v = p.quaternionValue; return F(v.x, v.y, v.z, v.w); }
                case SerializedPropertyType.Rect: { var v = p.rectValue; return F(v.x, v.y, v.width, v.height); }
                case SerializedPropertyType.Bounds: { var v = p.boundsValue; return F(v.center.x, v.center.y, v.center.z, v.extents.x, v.extents.y, v.extents.z); }
                case SerializedPropertyType.Vector2Int: return p.vector2IntValue.ToString();
                case SerializedPropertyType.Vector3Int: return p.vector3IntValue.ToString();
                case SerializedPropertyType.RectInt: return p.rectIntValue.ToString();
                case SerializedPropertyType.BoundsInt: return p.boundsIntValue.ToString();
                case SerializedPropertyType.Hash128: return p.hash128Value.ToString();
                case SerializedPropertyType.FixedBufferSize: return p.fixedBufferSize.ToString(CultureInfo.InvariantCulture);
                case SerializedPropertyType.AnimationCurve:
                    return string.Join(";", p.animationCurveValue.keys.Select(k => F(k.time, k.value, k.inTangent, k.outTangent, k.inWeight, k.outWeight)));
                case SerializedPropertyType.Gradient:
                {
                    var g = p.gradientValue;
                    return string.Join(";", g.colorKeys.Select(k => F(k.time, k.color.r, k.color.g, k.color.b))) + "|" + string.Join(";", g.alphaKeys.Select(k => F(k.time, k.alpha)));
                }
                default: return p.propertyType.ToString();
            }
        }

        // Object trong scene → đường chuẩn hoá + kiểu; asset → đường dẫn asset + tên sub-asset.
        private static string Ref(Object o, System.Func<Transform, string> path)
        {
            if (o == null) return "null";
            if (EditorUtility.IsPersistent(o)) return $"asset:{AssetDatabase.GetAssetPath(o)}#{o.name}:{o.GetType().Name}";
            return o switch
            {
                GameObject go => $"{path(go.transform)}:GameObject",
                Component c => $"{path(c.transform)}:{c.GetType().Name}",
                _ => $"{o.name}:{o.GetType().Name}",
            };
        }
    }
}
