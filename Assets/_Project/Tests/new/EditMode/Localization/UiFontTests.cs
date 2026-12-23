using System.Collections.Generic;
using System.IO;
using System.Linq;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BunDauPeo.Tests
{
    // L-075: WebGL không có font hệ điều hành, nên mọi ký tự game hiện ra phải nằm trong file font đóng kèm.
    // Editor mượn font hệ điều hành nên nhìn ảnh Editor không phát hiện được; kiểm thẳng glyph trong file.
    public class UiFontTests
    {
        private const string VietnameseLetters =
            "aàáảãạăằắẳẵặâầấẩẫậeèéẻẽẹêềếểễệiìíỉĩịoòóỏõọôồốổỗộơờớởỡợuùúủũụưừứửữựyỳýỷỹỵđ";

        private const string BuiltinFontReference = "m_Font: {fileID: 10102, guid: 0000000000000000e000000000000000";

        [Test]
        public void Fonts_HaveEveryCharacterTheGameShows()
        {
            var font = UiFont.Load();
            Assert.IsNotNull(font, "thiếu font " + UiFont.ResourcePath);
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(font));
            var fonts = new List<Font> { font };
            fonts.AddRange(importer.fontReferences ?? new Font[0]);

            var missing = new HashSet<char>(CharactersShown());
            foreach (var candidate in fonts)
            {
                Assert.AreEqual(FontEngineError.Success, FontEngine.LoadFontFace(candidate), candidate.name);
                missing.RemoveWhere(c => FontEngine.TryGetGlyphIndex(c, out var glyph) && glyph != 0);
            }

            Assert.IsEmpty(string.Join(" ", missing.OrderBy(c => c).Select(c => $"{c}(U+{(int)c:X4})")));
        }

        [Test]
        public void ScenesPrefabsAndScripts_DoNotUseTheBuiltinFont()
        {
            var offenders = Directory.EnumerateFiles("Assets/_Project", "*.*", SearchOption.AllDirectories)
                .Where(path => !path.Replace('\\', '/').Contains("/Tests/"))
                .Where(path => path.EndsWith(".unity") || path.EndsWith(".prefab")
                    ? File.ReadAllText(path).Contains(BuiltinFontReference)
                    : path.EndsWith(".cs") && File.ReadAllText(path).Contains("GetBuiltinResource<Font>"))
                .ToList();

            Assert.IsEmpty(string.Join("\n", offenders));
        }

        // Mọi chữ dùng một font của game (Coiny); font khác chỉ làm dự phòng trong import settings.
        [Test]
        public void ScenesAndPrefabs_UseOnlyTheGameFont()
        {
            var gameFont = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(UiFont.Load()));
            var otherFonts = AssetDatabase.FindAssets("t:Font", new[] { "Assets/_Project" }).Where(guid => guid != gameFont).ToList();
            var offenders = Directory.EnumerateFiles("Assets/_Project", "*.*", SearchOption.AllDirectories)
                .Where(path => !path.Replace('\\', '/').Contains("/Tests/") && (path.EndsWith(".unity") || path.EndsWith(".prefab")))
                .Where(path => { var text = File.ReadAllText(path); return otherFonts.Any(text.Contains); })
                .ToList();

            Assert.IsNotEmpty(otherFonts, "thiếu font dự phòng");
            Assert.IsEmpty(string.Join("\n", offenders));
        }

        private static IEnumerable<char> CharactersShown()
        {
            var tables = LocalizationEditorSettings.GetStringTableCollections()
                .SelectMany(collection => collection.StringTables)
                .SelectMany(table => table.Values)
                .SelectMany(entry => entry.Value ?? "");
            return (VietnameseLetters + VietnameseLetters.ToUpperInvariant() + "★×")
                .Concat(tables)
                .Where(c => c > ' ');
        }
    }
}
