using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Chữ người chơi thấy phải nằm trong String Table (UiText/GameText). shortcut: chỉ bắt chuỗi có dấu; chữ Việt không dấu hay tiếng Anh viết cứng thì lọt, dựa vào review.
    public class HardcodedTextTests
    {
        private static readonly Regex StringLiteral = new(@"\$?@?""(?:[^""\\]|\\.)*""");
        private static readonly Regex Vietnamese = new("[À-ÖØ-öø-ỹĐđ]");

        [Test]
        public void UiAndBuilders_HaveNoHardcodedVietnamese()
        {
            var root = Path.Combine(Application.dataPath, "_Project");
            var files = Directory.GetFiles(Path.Combine(root, "UI/Scripts"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(root, "Editor"), "*SceneBuilder.cs"))
                .Where(path => Path.GetFileName(path) != "DevOverlay.cs")
                .Concat(LocalizationTablesTests.NamedTypes.Select(t => ScriptPath(t.Type))).Append(ScriptPath(typeof(StoryScript)))
                .ToList();
            Assert.IsNotEmpty(files, "không tìm thấy file nào để quét");

            var violations = files.SelectMany(path => FindViolations(Path.GetFileName(path), File.ReadAllLines(path))).ToList();
            Assert.IsEmpty(violations, "chữ Việt viết cứng, chuyển vào String Table:\n" + string.Join("\n", violations));
        }

        // Chữ Việt nằm sẵn trong scene phải gắn LocalizedText, trừ ô mà view ghi lại khi mở.
        private static readonly Regex WrittenByView = new(@"(AfkPopupBox/LaterButton/Label|BannerNameText|SingleButton/Label|TenButton/Label|EmptyText|Placeholder|WaveLabel\d|TotalPullAgainButton/Label|TapHint)$");

        [Test]
        public void Scenes_BakedVietnamese_IsLocalizedOrWrittenByView()
        {
            var violations = new List<string>();
            foreach (var path in new[] { ProjectSetup.BootScenePath, ProjectSetup.TitleScenePath, ProjectSetup.RestaurantScenePath, ProjectSetup.BattleScenePath })
                RestaurantSceneTests.WithScene(path, scene => violations.AddRange(RestaurantSceneTests.All<Text>(scene)
                    .Where(text => Vietnamese.IsMatch(text.text) && text.GetComponent<LocalizedText>() == null)
                    .Select(text => (text.text, path: AnimationUtility.CalculateTransformPath(text.transform, null)))
                    .Where(x => !WrittenByView.IsMatch(x.path))
                    .Select(x => $"{scene.name}: {x.path} = {x.text}")));
            Assert.IsEmpty(violations, "chữ trong scene không đổi theo ngôn ngữ:\n" + string.Join("\n", violations));
        }

        // Chữ đã chuyển hết vào String Table (D-022): không còn ô hay hàm đọc chữ song ngữ nào.
        [Test]
        public void NoLegacyBilingualFields()
        {
            var legacy = new Regex(@"GameLanguage\.Pick|_displayNameEn|_titleEn|_summaryEn|SpeakerVi|SpeakerEn|TextVi|TextEn|EnglishNames|UiText\.AllEntries");
            var violations = Directory.GetFiles(Path.Combine(Application.dataPath, "_Project"), "*.cs", SearchOption.AllDirectories)
                .Where(path => Path.GetFileName(path) != "HardcodedTextTests.cs")
                .SelectMany(path => File.ReadAllLines(path)
                    .Select((line, i) => (line, i))
                    .Where(x => legacy.IsMatch(x.line))
                    .Select(x => $"{Path.GetFileName(path)}:{x.i + 1}"))
                .ToList();
            Assert.IsEmpty(violations, string.Join("\n", violations));
        }

        private static string ScriptPath(System.Type type) => AssetDatabase.FindAssets($"t:MonoScript {type.Name}")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Single(path => Path.GetFileName(path) == type.Name + ".cs");

        [Test]
        public void Scanner_FindsVietnameseLiteral_IgnoresComment()
        {
            Assert.AreEqual(1, FindViolations("a.cs", new[] { "var a = \"Đóng\";" }).Count);
            Assert.AreEqual(0, FindViolations("a.cs", new[] { "// \"Đóng\"" }).Count);
            Assert.AreEqual(0, FindViolations("a.cs", new[] { "var a = 1; // Đóng \"Đóng\"" }).Count);
            Assert.AreEqual(0, FindViolations("a.cs", new[] { "Debug.LogError(\"Lỗi\");" }).Count);
            Assert.AreEqual(0, FindViolations("a.cs", new[] { "var a = \"Close\";" }).Count);
        }

        internal static List<string> FindViolations(string fileName, string[] lines)
        {
            var result = new List<string>();
            for (var i = 0; i < lines.Length; i++)
            {
                var line = CutComment(lines[i]);
                // Log và Tooltip (chữ Inspector) người chơi không thấy.
                if (line.Contains("Debug.Log") || line.Contains("Tooltip(")) continue;
                foreach (Match literal in StringLiteral.Matches(line))
                    if (Vietnamese.IsMatch(literal.Value)) result.Add($"{fileName}:{i + 1}: {literal.Value}");
            }

            return result;
        }

        // Cắt ở "//" đầu tiên nằm ngoài chuỗi (số dấu " đứng trước là chẵn). Thô: bỏ qua \" trong chuỗi.
        internal static string CutComment(string line)
        {
            for (var i = line.IndexOf("//"); i >= 0; i = line.IndexOf("//", i + 1))
                if (line.Take(i).Count(c => c == '"') % 2 == 0) return line.Substring(0, i);
            return line;
        }
    }
}
