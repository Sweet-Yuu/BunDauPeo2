using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Gacha;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    // Kiểm dữ liệu 3 bảng qua API Editor, không phụ thuộc runtime (spec localization 6.9).
    public class LocalizationTablesTests
    {
        // Loại SO có chữ ở bảng Names, kèm các trường của nó (spec localization 6.5).
        internal static readonly (Type Type, string[] Fields)[] NamedTypes =
        {
            (typeof(CharacterDefinition), new[] { "name", "passive", "passive_desc" }),
            (typeof(SkillDefinition), new[] { "name" }),
            (typeof(ChessSkillDefinition), new[] { "name", "desc" }),
            (typeof(EnemyDefinition), new[] { "name" }),
            (typeof(StageDefinition), new[] { "name" }),
            (typeof(ChapterDefinition), new[] { "title", "summary" }),
            (typeof(GachaBannerDefinition), new[] { "name" }),
            (typeof(CustomerDefinition), new[] { "name" }),
            (typeof(DishDefinition), new[] { "name" }),
            (typeof(FurnitureDefinition), new[] { "name" }),
            (typeof(IconicCustomerDefinition), new[] { "name" }),
            (typeof(UpgradeDefinition), new[] { "name" }),
        };

        private static readonly string[] Tables = { GameText.TableUi, GameText.TableNames, GameText.TableStory };

        internal static StringTableCollection Collection(string name) => LocalizationEditorSettings.GetStringTableCollection(name);

        internal static StringTable Table(string name, string locale) => (StringTable)Collection(name).GetTable(locale);

        internal static IEnumerable<Object> Assets(Type type) =>
            AssetDatabase.FindAssets($"t:{type.Name}", new[] { "Assets/_Project" })
                .Select(guid => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type));

        private static IEnumerable<(string Key, string Vi, string En)> Rows(string table)
        {
            var vi = Table(table, "vi");
            var en = Table(table, "en");
            return Collection(table).SharedData.Entries.Select(e => (e.Key, vi.GetEntry(e.Id)?.Value, en.GetEntry(e.Id)?.Value));
        }

        [Test]
        public void Collections_ExistWithViAndEn()
        {
            foreach (var name in Tables)
            {
                var collection = Collection(name);
                Assert.IsNotNull(collection, $"thiếu collection {name}");
                Assert.IsNotNull(collection.GetTable("vi"), $"{name}: thiếu bảng vi");
                Assert.IsNotNull(collection.GetTable("en"), $"{name}: thiếu bảng en");
            }

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            Assert.IsNotNull(settings, "dự án chưa đặt LocalizationSettings");
            // Ngôn ngữ chỉ do GameLanguage quyết định: selector nào đó lưu PlayerPrefs thì Reset Save không xoá hết (D-005).
            Assert.IsEmpty(settings.GetStartupLocaleSelectors());
        }

        [Test]
        public void AllEntries_HaveBothLanguages()
        {
            foreach (var table in Tables)
            {
                Assert.IsNotEmpty(Collection(table).SharedData.Entries, $"bảng {table} rỗng");
                foreach (var (key, vi, en) in Rows(table))
                {
                    // Chỉ lời dẫn không người nói và chương không tóm tắt được để trống, và phải trống cả hai ngôn ngữ.
                    var mayBeEmpty = table != GameText.TableUi && (key.EndsWith(".speaker") || key.EndsWith(".summary"));
                    if (mayBeEmpty && string.IsNullOrEmpty(vi) && string.IsNullOrEmpty(en)) continue;
                    Assert.IsFalse(string.IsNullOrWhiteSpace(vi), $"Vi rỗng: {table}/{key}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(en), $"En rỗng: {table}/{key}");
                }
            }
        }

        [Test]
        public void AllEntries_PlaceholdersAndLineBreaksMatch()
        {
            foreach (var table in Tables)
            foreach (var (key, vi, en) in Rows(table))
            {
                CollectionAssert.AreEquivalent(Placeholders(vi ?? ""), Placeholders(en ?? ""), $"{{n}} lệch: {table}/{key}");
                Assert.AreEqual((vi ?? "").Count(c => c == '\n'), (en ?? "").Count(c => c == '\n'), $"số \\n lệch: {table}/{key}");
            }
        }

        // Smart Format bật nhầm sẽ nuốt ngoặc {} thường và đổi cách điền {n}.
        [Test]
        public void AllEntries_SmartFormatOff()
        {
            foreach (var table in Tables)
            foreach (var locale in new[] { "vi", "en" })
            foreach (var entry in Table(table, locale).Values)
                Assert.IsFalse(entry.IsSmart, $"{table}/{locale}/{entry.Key}");
        }

        [Test]
        public void UiKeys_FollowFormat()
        {
            foreach (var (key, _, _) in Rows(GameText.TableUi))
                // Ngoại lệ duy nhất: khoá Item theo spec Item 9 `item.<id>.name|desc|source` (id đã có dạng item_...).
                Assert.IsTrue(Regex.IsMatch(key, @"^[a-z]+\.[a-z0-9_]+$") || Regex.IsMatch(key, @"^item\.item_[a-z0-9_]+\.(name|desc|source)$"),
                    $"key sai dạng: {key}");
        }

        [Test]
        public void Names_EveryAssetHasKeys()
        {
            var keys = new HashSet<string>(Rows(GameText.TableNames).Select(r => r.Key));
            foreach (var (type, fields) in NamedTypes)
            {
                Assert.IsNotEmpty(Assets(type), $"không thấy asset {type.Name}");
                foreach (var asset in Assets(type))
                foreach (var field in fields)
                    Assert.IsTrue(keys.Contains($"{asset.name}.{field}"), $"Names thiếu {asset.name}.{field}");
            }
        }

        // Key là tên file: hai SO trùng tên sẽ dùng chung một dòng.
        [Test]
        public void Names_AssetNamesUnique()
        {
            var names = NamedTypes.SelectMany(t => Assets(t.Type)).Select(a => a.name).ToList();
            CollectionAssert.IsEmpty(names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key));
        }

        [Test]
        public void Story_EveryScriptHasKeys()
        {
            var keys = new HashSet<string>(Rows(GameText.TableStory).Select(r => r.Key));
            var scripts = Assets(typeof(StoryScript)).Cast<StoryScript>().ToList();
            Assert.IsNotEmpty(scripts);
            foreach (var script in scripts)
            {
                Assert.IsTrue(keys.Contains($"{script.name}.title"), $"Story thiếu {script.name}.title");
                for (var i = 0; i < script.Count; i++)
                {
                    Assert.IsTrue(keys.Contains($"{script.name}.{i}.speaker"), $"Story thiếu {script.name}.{i}.speaker");
                    Assert.IsTrue(keys.Contains($"{script.name}.{i}.text"), $"Story thiếu {script.name}.{i}.text");
                }

                var extra = new Regex($@"^{Regex.Escape(script.name)}\.(\d+)\.");
                foreach (var key in keys)
                {
                    var match = extra.Match(key);
                    if (match.Success) Assert.Less(int.Parse(match.Groups[1].Value), script.Count, $"Story thừa dòng {key}");
                }
            }
        }

        private static List<string> Placeholders(string text) =>
            Regex.Matches(text, @"\{(\d+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
    }
}
