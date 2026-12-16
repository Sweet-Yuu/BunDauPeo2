using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // So bảng với dữ liệu cũ trong code/SO, từng ký tự; xoá cùng dữ liệu cũ (Task 5).
    public class LocalizationMigrationTests
    {
        [Test]
        public void UiTable_MatchesUiTextEntries()
        {
            foreach (var entry in UiText.AllEntries) AssertRow(GameText.TableUi, entry.Key, entry.Vi, entry.En);
            Assert.AreEqual(UiText.AllEntries.Count, LocalizationTablesTests.Collection(GameText.TableUi).SharedData.Entries.Count, "bảng UI thừa dòng");
        }

        [Test]
        public void NamesAndStory_MatchOldFields()
        {
            foreach (var (type, fields) in LocalizationMigration.NamedTypes)
            foreach (var asset in LocalizationTablesTests.Assets(type))
            {
                var so = new SerializedObject(asset);
                foreach (var field in fields)
                {
                    var old = field == "name" ? "_displayName" : "_" + field;
                    AssertRow(GameText.TableNames, $"{asset.name}.{field}",
                        so.FindProperty(old).stringValue, so.FindProperty(old + "En").stringValue);
                }
            }

            foreach (var asset in LocalizationTablesTests.Assets(typeof(StoryScript)))
            {
                var so = new SerializedObject(asset);
                AssertRow(GameText.TableStory, $"{asset.name}.title",
                    so.FindProperty("_titleVi").stringValue, so.FindProperty("_titleEn").stringValue);
                var lines = so.FindProperty("_lines");
                for (var i = 0; i < lines.arraySize; i++)
                {
                    var line = lines.GetArrayElementAtIndex(i);
                    AssertRow(GameText.TableStory, $"{asset.name}.{i}.speaker",
                        line.FindPropertyRelative("SpeakerVi").stringValue, line.FindPropertyRelative("SpeakerEn").stringValue);
                    AssertRow(GameText.TableStory, $"{asset.name}.{i}.text",
                        line.FindPropertyRelative("TextVi").stringValue, line.FindPropertyRelative("TextEn").stringValue);
                }
            }
        }

        // Bản en cũ rỗng thì bảng chép vi (spec 6.8).
        private static void AssertRow(string table, string key, string vi, string en)
        {
            Assert.AreEqual(vi, LocalizationTablesTests.Table(table, "vi").GetEntry(key)?.Value, $"vi {table}/{key}");
            Assert.AreEqual(string.IsNullOrEmpty(en) ? vi : en, LocalizationTablesTests.Table(table, "en").GetEntry(key)?.Value, $"en {table}/{key}");
        }
    }
}
