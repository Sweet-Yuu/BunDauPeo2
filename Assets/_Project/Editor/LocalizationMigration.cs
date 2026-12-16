using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace BunDauPeo.EditorTools
{
    // Chuyển chữ trong code/SO sang String Table một lần (spec localization 6.8); chạy lại được. Xoá ở Task 5.
    public static class LocalizationMigration
    {
        internal const string Root = "Assets/_Project/Localization";

        // Các SO có chữ người chơi thấy, kèm trường trong bảng Names (spec 6.5); test dùng chung danh sách này.
        internal static readonly (Type Type, string[] Fields)[] NamedTypes =
        {
            (typeof(CharacterDefinition), new[] { "name" }),
            (typeof(SkillDefinition), new[] { "name" }),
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

        public static void Run()
        {
            EnsureSettings();
            MigrateUi();
            MigrateNames();
            MigrateStory();
            AssetDatabase.SaveAssets();
            Debug.Log("[Localization] migrate OK");
        }

        internal static void EnsureSettings()
        {
            EnsureFolder(Root);
            EnsureFolder($"{Root}/Locales");

            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, $"{Root}/LocalizationSettings.asset");
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            // GameText luôn truyền locale tường minh; selector mặc định sẽ lưu PlayerPrefs ngoài tầm Reset Save.
            settings.GetStartupLocaleSelectors().Clear();
            EditorUtility.SetDirty(settings);

            foreach (var code in new[] { "vi", "en" })
            {
                if (LocalizationEditorSettings.GetLocale(code) != null) continue;
                var locale = Locale.CreateLocale(code);
                AssetDatabase.CreateAsset(locale, $"{Root}/Locales/{code}.asset");
                LocalizationEditorSettings.AddLocale(locale);
            }

            foreach (var name in new[] { GameText.TableUi, GameText.TableNames, GameText.TableStory })
                if (LocalizationEditorSettings.GetStringTableCollection(name) == null)
                    LocalizationEditorSettings.CreateStringTableCollection(name, $"{Root}/Tables");

            var addressables = AddressableAssetSettingsDefaultObject.Settings;
            addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);
        }

        private static void MigrateUi()
        {
            var seen = new HashSet<string>();
            foreach (var entry in UiText.AllEntries)
            {
                if (!seen.Add(entry.Key)) throw new InvalidOperationException($"UiText: duplicate key '{entry.Key}'");
                Set(GameText.TableUi, entry.Key, entry.Vi, entry.En);
            }
        }

        private static void MigrateNames()
        {
            foreach (var (type, fields) in NamedTypes)
            foreach (var asset in Assets(type))
            {
                var so = new SerializedObject(asset);
                foreach (var field in fields)
                {
                    var old = field == "name" ? "_displayName" : "_" + field;
                    Move(GameText.TableNames, $"{asset.name}.{field}", so.FindProperty(old), so.FindProperty(old + "En"));
                }
            }
        }

        private static void MigrateStory()
        {
            foreach (var asset in Assets(typeof(StoryScript)))
            {
                var so = new SerializedObject(asset);
                Move(GameText.TableStory, $"{asset.name}.title", so.FindProperty("_titleVi"), so.FindProperty("_titleEn"));
                var lines = so.FindProperty("_lines");
                for (var i = 0; i < lines.arraySize; i++)
                {
                    var line = lines.GetArrayElementAtIndex(i);
                    Move(GameText.TableStory, $"{asset.name}.{i}.speaker", line.FindPropertyRelative("SpeakerVi"), line.FindPropertyRelative("SpeakerEn"));
                    Move(GameText.TableStory, $"{asset.name}.{i}.text", line.FindPropertyRelative("TextVi"), line.FindPropertyRelative("TextEn"));
                }
            }
        }

        private static IEnumerable<UnityEngine.Object> Assets(Type type) =>
            AssetDatabase.FindAssets($"t:{type.Name}", new[] { "Assets/_Project" })
                .Select(guid => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type));

        private static void Move(string table, string key, SerializedProperty vi, SerializedProperty en)
        {
            if (string.IsNullOrEmpty(en.stringValue)) Debug.Log($"[Localization] en trống: {key}");
            Set(table, key, vi.stringValue, string.IsNullOrEmpty(en.stringValue) ? vi.stringValue : en.stringValue);
        }

        private static void Set(string table, string key, string vi, string en)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(table);
            foreach (var (locale, value) in new[] { ("vi", vi), ("en", en) })
            {
                var target = (StringTable)collection.GetTable(locale);
                target.AddEntry(key, value).IsSmart = false;
                EditorUtility.SetDirty(target);
            }

            EditorUtility.SetDirty(collection.SharedData);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
