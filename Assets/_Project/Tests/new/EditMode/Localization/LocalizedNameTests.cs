using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEditor;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    public class LocalizedNameTests
    {
        private static readonly Type[] NamedTypes =
        {
            typeof(CharacterDefinition), typeof(SkillDefinition), typeof(GachaBannerDefinition), typeof(DishDefinition),
            typeof(CustomerDefinition), typeof(UpgradeDefinition), typeof(EnemyDefinition), typeof(StageDefinition),
        };

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        private static IEnumerable<Object> Assets(Type type) =>
            AssetDatabase.FindAssets($"t:{type.Name}", new[] { "Assets/_Project" })
                .Select(guid => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type));

        private static string Name(Object asset, Language language)
        {
            GameLanguage.Current = language;
            return GameText.Name(asset);
        }

        [Test]
        public void LocalizedNames_AllCatalogAssetsHaveEnglish()
        {
            foreach (var type in NamedTypes)
            {
                var assets = Assets(type).ToList();
                Assert.IsNotEmpty(assets, $"no {type.Name} asset found (test would pass for nothing)");
                foreach (var asset in assets)
                {
                    var english = Name(asset, Language.En);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(english) || english.StartsWith("#"), $"{type.Name} {asset.name}: '{english}'");
                }
            }
        }

        [Test]
        public void LocalizedNames_CharactersAndDishesHaveNoDiacritics()
        {
            var assets = Assets(typeof(CharacterDefinition)).Concat(Assets(typeof(DishDefinition))).ToList();
            Assert.IsNotEmpty(assets);
            foreach (var asset in assets)
            {
                var english = Name(asset, Language.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(english), $"{asset.name}: empty English name");
                Assert.IsFalse(Regex.IsMatch(english, "[À-ỹĐđ]"), $"{asset.name}: '{english}' has diacritics");
            }
        }

        [Test]
        public void DisplayName_FollowsLanguage_AndFallsBack()
        {
            var character = Assets(typeof(CharacterDefinition)).Cast<CharacterDefinition>()
                .First(c => Name(c, Language.Vi) != Name(c, Language.En));
            var key = $"{character.name}.name";
            var vietnamese = LocalizationTablesTests.Table(GameText.TableNames, "vi").GetEntry(key).Value;
            var english = LocalizationTablesTests.Table(GameText.TableNames, "en").GetEntry(key).Value;

            GameLanguage.Current = Language.Vi;
            Assert.AreEqual(vietnamese, character.DisplayName);
            GameLanguage.Current = Language.En;
            Assert.AreEqual(english, character.DisplayName);

            // Sửa trong bộ nhớ rồi trả lại: không đánh dấu dirty nên không ghi ra asset.
            var entry = GameText.Table(GameText.TableNames, Language.En).GetEntry(key);
            try
            {
                entry.Value = "";
                Assert.AreEqual(vietnamese, character.DisplayName);
            }
            finally
            {
                entry.Value = english;
            }
        }
    }
}
