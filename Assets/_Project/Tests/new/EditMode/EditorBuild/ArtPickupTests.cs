using System.IO;
using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Hình-1: nhặt hình theo tên gốc (thật > _PH > không có), hình UI từ Art/UI, trình nhập âm thanh theo thư mục.
    public class ArtPickupTests
    {
        private const string Tag = "ZzTmpArt";
        private readonly System.Collections.Generic.List<string> _made = new();

        [TearDown]
        public void Cleanup()
        {
            foreach (var path in _made) AssetDatabase.DeleteAsset(path);
            _made.Clear();
        }

        private string MakePng(string folder, string name)
        {
            var tex = new Texture2D(8, 8);
            var path = $"{folder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            _made.Add(path);
            return path;
        }

        private string MakeWav(string folder, string name)
        {
            var path = $"{folder}/{name}.wav";
            var samples = 4410;
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + samples * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(samples * 2);
                for (var i = 0; i < samples; i++) w.Write((short)(i % 50 * 300));
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            _made.Add(path);
            return path;
        }

        // ---- ArtLookup.Pick ----

        [Test]
        public void Pick_RealNameBeatsPlaceholder()
        {
            var paths = new[] { "A/BushBlue_PH_182x164.png", "A/BushBlue.png", "A/BushBlueX.png" };
            Assert.AreEqual("A/BushBlue.png", ArtLookup.Pick(paths, "BushBlue"));
        }

        [Test]
        public void Pick_PlaceholderWhenNoReal_NullWhenNothing()
        {
            var paths = new[] { "A/BushBlue_PH_182x164.png", "A/Bush_old.png", "A/BushBlue.txt", "A/Other.png" };
            Assert.AreEqual("A/BushBlue_PH_182x164.png", ArtLookup.Pick(paths, "BushBlue"));
            Assert.IsNull(ArtLookup.Pick(paths, "Bush"), "Bush không được nhận BushBlue_PH");
            Assert.IsNull(ArtLookup.Pick(paths, "Missing"));
            Assert.IsNull(ArtLookup.Pick(new string[0], "BushBlue"));
        }

        [Test]
        public void Pick_IsCaseInsensitive_AndDeterministic()
        {
            Assert.AreEqual("A/bushblue.PNG", ArtLookup.Pick(new[] { "A/BushBlue_PH_1x1.png", "A/bushblue.PNG" }, "BushBlue"));
            Assert.AreEqual("A/X_PH_1x1.png", ArtLookup.Pick(new[] { "A/X_PH_2x2.png", "A/X_PH_1x1.png" }, "X"));
        }

        // ---- Art/Restaurant ----

        [Test]
        public void RestaurantArt_RealBeatsPlaceholder_OrNullOrThrows()
        {
            var folder = RestaurantArtImporter.Folder;
            MakePng(folder, Tag + "R_PH_8x8");
            Assert.IsNotNull(RestaurantSceneBuilder.Art(Tag + "R"), "chỉ có _PH vẫn nhặt được");
            MakePng(folder, Tag + "R");
            var real = AssetDatabase.GetAssetPath(RestaurantSceneBuilder.Art(Tag + "R"));
            Assert.AreEqual($"{folder}/{Tag}R.png", real, "hình thật ưu tiên hơn _PH");
            Assert.IsNull(RestaurantSceneBuilder.ArtOrNull(Tag + "Nope"));
            Assert.Throws<System.InvalidOperationException>(() => RestaurantSceneBuilder.Art(Tag + "Nope"));
        }

        [Test]
        public void RestaurantArt_Importer_KeepsPixelsPerUnit192()
        {
            var path = MakePng(RestaurantArtImporter.Folder, Tag + "P");
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(RestaurantArtImporter.PixelsPerUnit, importer.spritePixelsPerUnit);
        }

        // ---- Art/UI ----

        [TestCase("NavBar_PH_1920x120", "NavBar")]
        [TestCase("Res_Coin_PH_175x76", "Res_Coin")]
        [TestCase("Plain", null)]
        [TestCase("Odd_PH_x", null)]
        public void UiArt_BaseName(string name, string expected) => Assert.AreEqual(expected, UiArt.BaseName(name));

        [Test]
        public void UiArt_Importer_SetsSpriteSettings()
        {
            var path = MakePng(UiArt.Folder, Tag + "Imp");
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(UiArt.PixelsPerUnit, importer.spritePixelsPerUnit);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(path));
        }

        private static Image Img(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var image = go.GetComponent<Image>();
            image.color = color;
            image.type = Image.Type.Sliced;
            return image;
        }

        private static Image Track(System.Collections.Generic.List<Image> list, Image image)
        {
            list.Add(image);
            return image;
        }

        [Test]
        public void UiArt_Apply_AssignsByName_KeepsAlpha_RespectsKeepTint_RealBeatsPh()
        {
            var tinted = new Color(0.2f, 0.3f, 0.4f, 0.5f);
            MakePng(UiArt.Folder, Tag + "Btn_PH_8x8");
            MakePng(UiArt.Folder, Tag + "Two_PH_8x8");
            MakePng(UiArt.Folder, Tag + "Two");
            MakePng(UiArt.Folder, Tag + "Keep");
            var made = new System.Collections.Generic.List<Image>();
            try
            {
                var btn = Track(made, Img(Tag + "Btn_PH_100x40", tinted));
                var two = Track(made, Img(Tag + "Two_PH_100x40", tinted));
                var keep = Track(made, Img(Tag + "Keep_PH_100x40", tinted));
                keep.gameObject.AddComponent<UiArtKeepTint>();
                var none = Track(made, Img(Tag + "None_PH_100x40", tinted));
                var before = none.sprite;

                Assert.AreEqual(3, UiArt.Apply(new[] { btn, two, keep, none }));

                Assert.AreEqual(Tag + "Btn_PH_8x8", btn.sprite.name);
                Assert.AreEqual(new Color(1, 1, 1, 0.5f), btn.color, "bỏ màu tạm, giữ độ trong suốt");
                Assert.AreEqual(Image.Type.Simple, btn.type, "hình không có viền 9-slice thì Simple");
                Assert.AreEqual(Tag + "Two", two.sprite.name, "tên thật ưu tiên hơn _PH");
                Assert.AreEqual(tinted, keep.color, "UiArtKeepTint giữ màu");
                Assert.AreSame(before, none.sprite, "không có file: không đụng");
                Assert.AreEqual(tinted, none.color);
            }
            finally
            {
                foreach (var image in made) Object.DestroyImmediate(image.gameObject);
            }
        }

        // ---- Âm thanh ----

        [Test]
        public void Audio_KindOf_ByFolder()
        {
            Assert.AreEqual(AudioFolderImporter.Kind.Sfx, AudioFolderImporter.KindOf("Assets/_Project/Audio/new/Sfx/a.wav"));
            Assert.AreEqual(AudioFolderImporter.Kind.Music, AudioFolderImporter.KindOf("Assets/_Project/Audio/new/Music/a.ogg"));
            Assert.AreEqual(AudioFolderImporter.Kind.None, AudioFolderImporter.KindOf("Assets/_Project/Audio/a.wav"));
        }

        [Test]
        public void Audio_Import_AppliesSettingsPerFolder()
        {
            var sfx = (AudioImporter)AssetImporter.GetAtPath(MakeWav(AudioFolderImporter.SfxFolder, Tag + "S"));
            Assert.IsTrue(sfx.forceToMono);
            Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, sfx.defaultSampleSettings.loadType);
            Assert.AreEqual(AudioCompressionFormat.Vorbis, sfx.defaultSampleSettings.compressionFormat);
            Assert.IsFalse(sfx.loadInBackground);

            var music = (AudioImporter)AssetImporter.GetAtPath(MakeWav(AudioFolderImporter.MusicFolder, Tag + "M"));
            Assert.IsFalse(music.forceToMono);
            Assert.AreEqual(AudioClipLoadType.CompressedInMemory, music.defaultSampleSettings.loadType);
        }

        [Test]
        public void TempFiles_AreGone_AfterCleanup()
        {
            MakePng(UiArt.Folder, Tag + "Gone");
            Cleanup();
            Assert.IsEmpty(AssetDatabase.FindAssets(Tag).Select(AssetDatabase.GUIDToAssetPath).ToArray());
        }
    }
}
