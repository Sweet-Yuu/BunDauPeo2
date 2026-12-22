using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.EditorTools
{
    // Hình UI thật: user thả `<Tên>.png` (hoặc giữ `<Tên>_PH_<w>x<h>.png`) vào Art/UI; mọi trình dựng scene gọi Apply trước khi lưu
    // nên Image tên `<Tên>_PH_<w>x<h>` tự nhận hình, không mất khi dựng lại scene. Không có file thì không đụng gì (giữ hình có sẵn của Unity).
    public static class UiArt
    {
        public const string Folder = "Assets/_Project/Art/new/UI";
        public const float PixelsPerUnit = 100f;

        private static readonly Regex Placeholder = new(@"^(?<base>.+?)_PH_\d+x\d+$", RegexOptions.Compiled);

        // "NavBar_PH_1920x120" -> "NavBar"; tên không có đuôi _PH_<w>x<h> -> null.
        public static string BaseName(string objectName)
        {
            var m = Placeholder.Match(objectName ?? "");
            return m.Success ? m.Groups["base"].Value : null;
        }

        public static int Apply(Scene scene) =>
            Apply(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Image>(true)));

        // Gán hình thật cho các Image `_PH`; trả số Image đã đổi. Hình thật giữ độ trong suốt của Image nhưng bỏ màu tạm, trừ Image có UiArtKeepTint.
        public static int Apply(IEnumerable<Image> images)
        {
            var files = ArtLookup.Files(Folder);
            if (files.Count == 0) return 0;
            var changed = 0;
            var cache = new Dictionary<string, Sprite>();
            foreach (var image in images)
            {
                var name = BaseName(image.gameObject.name);
                if (name == null) continue;
                if (!cache.TryGetValue(name, out var sprite))
                {
                    var path = ArtLookup.Pick(files, name);
                    cache[name] = sprite = path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }

                if (sprite == null) continue;
                image.sprite = sprite;
                if (image.GetComponent<UiArtKeepTint>() == null) image.color = new Color(1f, 1f, 1f, image.color.a);
                if (sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
                else if (image.type == Image.Type.Sliced) image.type = Image.Type.Simple;
                changed++;
            }

            return changed;
        }
    }

    // Hình UI nhập thành Sprite nét: 100 px/đơn vị, không mipmap, Bilinear, kẹp mép, nén thường (hình nền 1920×1080 không chiếm 8 MB bộ nhớ). Viền 9-slice do user đặt trong Sprite Editor; trình nhập không đụng.
    public class UiArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(UiArt.Folder + "/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = UiArt.PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.maxTextureSize = 2048;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
        }
    }
}
