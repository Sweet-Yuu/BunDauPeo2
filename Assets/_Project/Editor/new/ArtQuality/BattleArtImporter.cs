using UnityEditor;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Ảnh khung tạm của trận cờ (tools/gen_battle_art.py). Ảnh thật thả vào cùng thư mục cũng nhập đúng như vậy.
    public class BattleArtImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/new/Battle";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Compressed;
            // Tranh cutscene chiếu gần kín màn nên cho lớn hơn.
            importer.maxTextureSize = assetPath.StartsWith(Folder + "/Ulti/") ? 2048 : 512;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            // Mèo đứng bằng chân nên pivot ở bàn chân; hiệu ứng nở từ giữa.
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = assetPath.StartsWith(Folder + "/Cat/") ? new Vector2(0.5f, 0.08f) : new Vector2(0.5f, 0.5f);
            // Khung nét đứt lặp theo cạnh nên cần viền.
            if (System.IO.Path.GetFileName(assetPath).StartsWith("Frame_")) settings.spriteBorder = new Vector4(16, 16, 16, 16);
            importer.SetTextureSettings(settings);
        }
    }
}
