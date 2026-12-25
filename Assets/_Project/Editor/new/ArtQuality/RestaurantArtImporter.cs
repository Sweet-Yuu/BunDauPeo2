using UnityEditor;
using UnityEngine;

namespace BunDauPeo.EditorTools
{
    // Ảnh tạm của quán (tools/gen_restaurant_art.py) nhập thành Sprite nét: 192 px/đơn vị, không nén, không mipmap, Bilinear, kẹp mép, pivot giữa.
    // Ảnh thật thay vào cùng thư mục sẽ nhập đúng như vậy; đổi PPU thì sửa hằng này và hằng PxPerUnit của RestaurantSceneBuilder.
    public class RestaurantArtImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/new/Restaurant";
        public const float PixelsPerUnit = 192f;
        // Quán mới (tools/gen_cafe_art.py): 96 px = 1 ô = 1 đơn vị.
        public const string CafeFolder = "Assets/_Project/Art/new/Cafe";
        public const float CafePixelsPerUnit = 96f;

        private void OnPreprocessTexture()
        {
            var cafe = assetPath.StartsWith(CafeFolder + "/");
            if (!cafe && !assetPath.StartsWith(Folder + "/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = cafe ? CafePixelsPerUnit : PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
        }
    }
}
