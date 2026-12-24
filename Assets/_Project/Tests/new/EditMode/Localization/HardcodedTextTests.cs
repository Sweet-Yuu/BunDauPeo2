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
    // Chữ người chơi thấy phải nằm trong String Table (UiText/GameText). Bắt chữ Việt có dấu trong code, chữ Anh viết cứng ở chỗ sinh chữ hiển thị, và chữ Latin/Việt nằm sẵn trong scene.
    public class HardcodedTextTests
    {
        private static readonly Regex StringLiteral = new(@"\$?@?""(?:[^""\\]|\\.)*""");
        private static readonly Regex Vietnamese = new("[À-ÖØ-öø-ỹĐđ]");
        private static readonly Regex EnglishWord = new("[A-Za-z]{2,}");
        private static readonly Regex KeyLike = new(@"^[a-z0-9_]+(\.[a-z0-9_{}]*)+$");
        private static readonly Regex DateTimeFormat = new(@"^[dMyHhms/:.\- ]+$");
        private static readonly Regex Placeholder = new(@"\{[^}]*\}");
        // Tên enum của tiền/loại hiện ra màn hình (T4): bắt cả khi nằm trong {...} nội suy.
        private static readonly Regex EnumTypeText = new(@"\.Type\.ToString\(\)|\{[^}]*\.Type\}");

        // Chuỗi được phép (không phải chữ người chơi đọc), mỗi dòng một lý do.
        private static readonly Dictionary<string, string> AllowedEnglish = new()
        {
            { "hp", "mã chỉ số truyền vào CharactersViewText.StatLine, ghép thành key" },
            { "attack", "mã chỉ số truyền vào StatLine" },
            { "defense", "mã chỉ số truyền vào StatLine" },
            { "speed", "mã chỉ số truyền vào StatLine" },
            { "Label", "tên object con trong Transform.Find, không hiển thị" },
            { "connect", "mã trò chơi phụ trong IconicText.Rule" },
            { "wordle", "mã trò chơi phụ trong IconicText.Rule" },
            { "_desc", "đuôi khoá câu nghĩa trong ChessEffectText.Meaning" },
            { "<color=#></color>", "thẻ màu của Text, không phải chữ hiển thị" },
            { "n<size=26></size>", "thẻ cỡ chữ của dòng dưới trong nút" },
            { "n<size=30></size>", "thẻ cỡ chữ của dòng lý do trong nút Quét" },
            { "n<size=34></size>", "thẻ cỡ chữ của dòng thưởng trong hộp kết quả" },
        };

        [Test]
        public void UiAndBuilders_HaveNoHardcodedVietnamese()
        {
            var root = Path.Combine(Application.dataPath, "_Project");
            var files = Directory.GetFiles(Path.Combine(root, "UI/Scripts"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(Path.Combine(root, "Editor"), "*SceneBuilder.cs", SearchOption.AllDirectories))
                .Where(path => Path.GetFileName(path) != "DevOverlay.cs")
                .Concat(LocalizationTablesTests.NamedTypes.Select(t => ScriptPath(t.Type))).Append(ScriptPath(typeof(StoryScript)))
                .ToList();
            Assert.IsNotEmpty(files, "không tìm thấy file nào để quét");

            var violations = files.SelectMany(path => FindViolations(Path.GetFileName(path), File.ReadAllLines(path))).ToList();
            Assert.IsEmpty(violations, "chữ Việt viết cứng, chuyển vào String Table:\n" + string.Join("\n", violations));
        }

        // Chữ Việt nằm sẵn trong scene phải gắn LocalizedText, trừ ô mà view ghi lại khi mở.
        private static readonly Regex WrittenByView = new(@"(AfkPopupBox/LaterButton/Label|BannerNameText|SingleButton/Label|TenButton/Label|EmptyText|Placeholder|WaveLabel\d|TotalPullAgainButton/Label|TapHint|VersionText|ActionPanel/SkillButton/Label)$");

        // Ký hiệu, không phải chữ cần dịch: độ hiếm SR/SSR (spec 4.5 giữ nguyên), nhãn phím Enter "OK" của bàn phím Wordle.
        private static readonly Regex SymbolText = new("^(SR|SSR|OK)$");

        [Test]
        public void Scenes_BakedVietnamese_IsLocalizedOrWrittenByView()
        {
            var violations = new List<string>();
            foreach (var path in new[] { ProjectSetup.BootScenePath, ProjectSetup.TitleScenePath, ProjectSetup.RestaurantScenePath, ProjectSetup.BattleScenePath, ProjectSetup.ChessBattleScenePath })
                RestaurantSceneTests.WithScene(path, scene => violations.AddRange(RestaurantSceneTests.All<Text>(scene)
                    .Where(text => (Vietnamese.IsMatch(text.text) || EnglishWord.IsMatch(text.text)) && !SymbolText.IsMatch(text.text) && text.GetComponent<LocalizedText>() == null)
                    .Select(text => (text.text, path: AnimationUtility.CalculateTransformPath(text.transform, null)))
                    .Where(x => !WrittenByView.IsMatch(x.path))
                    .Select(x => $"{scene.name}: {x.path} = {x.text}")));
            Assert.IsEmpty(violations, "chữ trong scene không đổi theo ngôn ngữ:\n" + string.Join("\n", violations));
        }

        // Chữ Anh viết cứng ở chỗ sinh chữ hiển thị (spec 4.5): file *Text.cs, GiftFormat.cs (cả file) và mọi dòng `.text =` trong UI/Scripts.
        [Test]
        public void UiTextProducers_HaveNoHardcodedEnglish()
        {
            var root = Path.Combine(Application.dataPath, "_Project", "UI", "Scripts");
            var violations = new List<string>();
            foreach (var path in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(path);
                if (name == "DevOverlay.cs") continue;
                var producer = name.EndsWith("Text.cs") || name == "GiftFormat.cs";
                violations.AddRange(FindEnglish(name, File.ReadAllLines(path), producer));
            }

            Assert.IsEmpty(violations, "chữ Anh viết cứng, chuyển vào String Table:\n" + string.Join("\n", violations));
        }

        [Test]
        public void Scanner_FindsEnglishLiteral_IgnoresKeysAndFormats()
        {
            Assert.AreEqual(1, FindEnglish("a.cs", new[] { "var a = \"Skill\";" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "x = UiText.Get(\"combat.skill\");" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "x = UiText.Get($\"quality.cat_{(int)c}\");" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "x = t.ToString(\"dd/MM HH:mm\");" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "x = n.ToString(\"0.00\");" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "// \"Skill\"" }, true).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "Debug.Log(\"Skill\");" }, true).Count);
            Assert.AreEqual(1, FindEnglish("a.cs", new[] { "x = $\"{line.Amount} {line.Type}\";" }, true).Count);
            Assert.AreEqual(1, FindEnglish("a.cs", new[] { "x = line.Type.ToString();" }, true).Count);
            Assert.AreEqual(1, FindEnglish("a.cs", new[] { "_t.text = \"Coin\";" }, false).Count);
            Assert.AreEqual(0, FindEnglish("a.cs", new[] { "var a = \"Coin\";" }, false).Count, "dòng không phải .text = ở file không phải nơi sinh chữ thì bỏ qua");
        }

        internal static List<string> FindEnglish(string fileName, string[] lines, bool wholeFile)
        {
            var result = new List<string>();
            for (var i = 0; i < lines.Length; i++)
            {
                var line = CutComment(lines[i]);
                if (line.Contains("Debug.Log") || line.Contains("Tooltip(") || line.Contains("[Header(")) continue;
                if (!wholeFile && !line.Contains(".text =")) continue;
                if (EnumTypeText.IsMatch(line)) result.Add($"{fileName}:{i + 1}: tên enum hiện ra màn hình");
                foreach (var body in StringBodies(line))
                {
                    if (KeyLike.IsMatch(body) || DateTimeFormat.IsMatch(body) || AllowedEnglish.ContainsKey(body)) continue;
                    if (EnglishWord.IsMatch(Placeholder.Replace(body, ""))) result.Add($"{fileName}:{i + 1}: \"{body}\"");
                }
            }

            return result;
        }

        // Nội dung các chuỗi trong một dòng, bỏ phần {...} của chuỗi nội suy (kể cả chuỗi lồng bên trong).
        internal static IEnumerable<string> StringBodies(string line)
        {
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] != '"') continue;
                var interpolated = (i > 0 && line[i - 1] == '$') || (i > 1 && line[i - 1] == '@' && line[i - 2] == '$');
                var body = new System.Text.StringBuilder();
                for (i++; i < line.Length && line[i] != '"'; i++)
                {
                    if (line[i] == '\\' && i + 1 < line.Length) { body.Append(line[++i]); continue; }
                    if (interpolated && line[i] == '{')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '{') { body.Append('{'); i++; continue; }
                        for (var depth = 1; ++i < line.Length && depth > 0;)
                        {
                            if (line[i] == '"') while (++i < line.Length && line[i] != '"') { }
                            else if (line[i] == '{') depth++;
                            else if (line[i] == '}') depth--;
                        }
                        i--;
                        continue;
                    }
                    body.Append(line[i]);
                }

                yield return body.ToString();
            }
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
                // Log, Tooltip và Header (chữ Inspector) người chơi không thấy.
                if (line.Contains("Debug.Log") || line.Contains("Tooltip(") || line.Contains("[Header(")) continue;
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
