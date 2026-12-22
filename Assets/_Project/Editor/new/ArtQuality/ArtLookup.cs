using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Tìm hình trong một thư mục Art theo tên gốc. Thứ tự ưu tiên: hình thật `<Tên>.png` > hình tạm `<Tên>_PH_<w>x<h>.png` > không có (null).
    // Dùng chung cho Art/Restaurant (hình thế giới) và Art/UI (hình giao diện), để user thay hình thật mà không phải giữ `_PH` trong tên.
    public static class ArtLookup
    {
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        // Thuần chuỗi (test được): chọn đường dẫn tốt nhất cho `name` trong danh sách `paths`, null nếu không có.
        public static string Pick(IEnumerable<string> paths, string name)
        {
            string real = null, placeholder = null;
            foreach (var path in paths)
            {
                if (Array.IndexOf(Extensions, Path.GetExtension(path).ToLowerInvariant()) < 0) continue;
                var file = Path.GetFileNameWithoutExtension(path);
                if (string.Equals(file, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (real == null || string.CompareOrdinal(path, real) < 0) real = path;
                }
                else if (file.StartsWith(name + "_PH_", StringComparison.OrdinalIgnoreCase))
                {
                    if (placeholder == null || string.CompareOrdinal(path, placeholder) < 0) placeholder = path;
                }
            }

            return real ?? placeholder;
        }

        // Mọi file hình trực tiếp trong thư mục (không đệ quy); thư mục chưa có thì rỗng.
        public static List<string> Files(string folder)
        {
            var result = new List<string>();
            if (!AssetDatabase.IsValidFolder(folder)) return result;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path).Replace('\\', '/') == folder) result.Add(path);
            }

            return result;
        }

        public static Sprite Load(string folder, string name)
        {
            var path = Pick(Files(folder), name);
            return path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
