using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    // Dữ liệu quán thật của project (Task 5): đúng số spec, đủ chữ, và mỗi lỗi nhập liệu đều bị bắt trước khi xuất ra server.
    public class CafeDataTests
    {
        private static CafeConfig Config() => AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath);

        [Test]
        public void GameDataBuilder_Cafe_MatchesSpecNumbers()
        {
            var data = ServerDataExport.BuildFromProject(out var errors);
            CollectionAssert.IsEmpty(errors);
            var spec = CafeTestData.Data();
            // Số bản demo đè lên spec Quán (spec hành trình 8.1); CafeTestData giữ số cũ để test luật không phụ thuộc cấp mở.
            spec.Cafe.FirstCookSeconds = 10;
            spec.Cafe.Guests[0].PlayerLevel = 8;
            var levels = new[] { new[] { 4, 14, 22 }, new[] { 5, 15, 24 }, new[] { 6, 16, 26 }, new[] { 7, 17, 28 } };
            for (var b = 0; b < levels.Length; b++)
            {
                for (var l = 0; l < 3; l++) spec.Cafe.Buildings[b].Levels[l].PlayerLevel = levels[b][l];
                if (b > 0) spec.Cafe.Buildings[b].FirstBuildGift = 10;
            }

            spec.Cafe.Buildings[0].Levels[0].Seconds = 3;

            Assert.AreEqual(JsonUtility.ToJson(spec.Cafe, true), JsonUtility.ToJson(data.Cafe, true));
            Assert.AreEqual(spec.IngredientCap, data.IngredientCap);
            foreach (var item in spec.Items)
            {
                var actual = data.Items.Single(i => i.Id == item.Id);
                Assert.AreEqual((item.Group, item.Rarity), (actual.Group, actual.Rarity), item.Id);
            }

            CollectionAssert.AreEqual(new[] { "item_fish 10", "item_milk 10", "item_tea 10" }, data.NewGame.StartingItems.Select(i => $"{i.Id} {i.Count}"));
            CollectionAssert.IsSubsetOf(new[] { "item_blueprint_2", "item_blueprint_3" }, data.Stages.Single(s => s.Id == "st_1_10").Repeat.Items.Select(i => i.Id));
            CollectionAssert.IsSubsetOf(new[] { "yard_flower:200", "yard_bench:300", "yard_tree:400", "yard_lamp:600" }, data.FurniturePrices.Select(f => $"{f.Id}:{f.CoinCost}"));
        }

        [Test]
        public void CafeConfig_MachineNumbers_MatchSpec()
        {
            var c = Config();
            Assert.AreEqual((15f, 180f, 3f, 12, 1.5f, 0.4f, 100),
                (c.SellFlushSeconds, c.GuestArrivalSeconds, c.CustomerIntervalSeconds, c.MaxCustomers, c.ConfusedSeconds, c.FadeAlpha, c.MaxYardDecor));
            // Mỗi lần gửi món đã bán là một RequestId; số server nhớ phải phủ được một lúc bán dài khi mạng chập chờn (spec 5.3).
            Assert.GreaterOrEqual(c.SellFlushSeconds, 15f);
        }

        [Test]
        public void ToData_IsACopy_EditingItLeavesTheAssetAlone()
        {
            var data = Config().ToData();
            data.Buildings[0].Levels[0].Portions = 999;
            data.Dishes[0].Ingredients.Clear();
            Assert.AreEqual(10, Config().Buildings[0].Levels[0].Portions);
            Assert.AreEqual(2, Config().Dishes[0].Ingredients.Count);
        }

        [Test]
        public void Validate_DuplicateBuildingId()
        {
            var config = Object.Instantiate(Config());
            var copy = Edited(config.Buildings[2], so => so.FindProperty("_id").stringValue = config.Buildings[1].Id);
            HasError(Replace(config, "_buildings", 2, copy), "duplicate id");
        }

        [Test]
        public void Validate_DishWithUnknownOrNoIngredient()
        {
            var config = Object.Instantiate(Config());
            HasError(Replace(config, "_dishes", 0, Edited(config.Dishes[0], so => so.FindProperty("_ingredients").arraySize = 0)), "has no ingredients");
            config = Object.Instantiate(Config());
            HasError(Replace(config, "_dishes", 0, Edited(config.Dishes[0], so => so.FindProperty("_ingredients").GetArrayElementAtIndex(0).FindPropertyRelative("Id").stringValue = "item_nope")), "item_nope");
        }

        [Test]
        public void Validate_BuildingMissingLevel()
        {
            var config = Object.Instantiate(Config());
            HasError(Replace(config, "_buildings", 0, Edited(config.Buildings[0], so => so.FindProperty("_levels").arraySize = 2)), "needs 3 levels, found 2");
        }

        [Test]
        public void Validate_FewerThanTwoCommonDishes()
        {
            var config = Object.Instantiate(Config());
            TestData.Edit(config, so => ProjectSetup.SetObjects(so.FindProperty("_dishes"), Config().Dishes.Skip(2).Cast<Object>().ToArray()));
            HasError(config, "at least 2 common dishes, found 1");
        }

        [Test]
        public void Validate_NoTrendDish()
        {
            var config = Object.Instantiate(Config());
            TestData.Edit(config, so => ProjectSetup.SetObjects(so.FindProperty("_dishes"), Config().Dishes.Where(d => !d.Trend).Cast<Object>().ToArray()));
            HasError(config, "at least 1 trend dishes, found 0");
        }

        [Test]
        public void Validate_BattleQuest_NeedsAnOffChapterStage()
        {
            CafeConfig WithBattle(string stage)
            {
                var config = Object.Instantiate(Config());
                return Replace(config, "_guests", 0, Edited(config.Guests[0], so =>
                {
                    var quest = so.FindProperty("_quests").GetArrayElementAtIndex(1);
                    quest.FindPropertyRelative("Kind").intValue = (int)QuestKind.Battle;
                    quest.FindPropertyRelative("StageId").stringValue = stage;
                }));
            }

            HasError(WithBattle("st_nope"), "'st_nope' must be an off-chapter stage");
            HasError(WithBattle("st_1_1"), "'st_1_1' must be an off-chapter stage");
            ServerDataExport.BuildFromProject(WithBattle("st_order_01"), out var errors);
            CollectionAssert.IsEmpty(errors, "the ready-made guest stage works");
        }

        [Test]
        public void Validate_GuestWithoutFiveQuests()
        {
            var config = Object.Instantiate(Config());
            HasError(Replace(config, "_guests", 0, Edited(config.Guests[0], so => so.FindProperty("_quests").arraySize = 4)), "needs 5 quests, found 4");
        }

        [Test]
        public void Validate_FishWeightWithoutFish()
        {
            var config = Object.Instantiate(Config());
            var fishing = Edited(config.Fishing, so => so.FindProperty("_fish").arraySize = 2);
            TestData.SetRef(config, "_fishing", fishing);
            HasError(config, "no fish of rarity Rare");
        }

        [Test]
        public void AllCafeTexts_HaveViAndEn()
        {
            var config = Config();
            var names = config.Buildings.Select(b => $"{b.name}.name").Concat(config.Dishes.SelectMany(d => new[] { $"{d.name}.name", $"{d.name}.post" })).ToList();
            foreach (var guest in config.Guests)
            {
                names.Add($"{guest.name}.name");
                foreach (var quest in new[] { "1", "2", "3", "4", "5", "hidden" }) names.AddRange(new[] { $"{guest.name}.quest_{quest}", $"{guest.name}.line_{quest}" });
            }

            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(ProjectSetup.FurnitureCatalogPath);
            names.AddRange(furniture.Items.Where(f => f.Place == FurniturePlace.Yard).Select(f => $"{f.name}.name"));
            names.Add("st_order_01.name");
            CheckTexts("Names", names);

            var stories = config.Guests.SelectMany(g => g.Stories.Append(g.HiddenStory)).ToList();
            Assert.AreEqual(6, stories.Distinct().Count());
            CheckTexts("Story", stories.SelectMany(s => Enumerable.Range(0, s.Count).SelectMany(i => new[] { $"{s.name}.{i}.speaker", $"{s.name}.{i}.text" }).Append($"{s.name}.title")));
        }

        [Test]
        public void AllCafeImages_Assigned()
        {
            var config = Config();
            foreach (var b in config.Buildings) { Assert.IsNotNull(b.ImageOf(1), b.Id); Assert.IsNotNull(b.ImageOf(3), b.Id); Assert.IsNotNull(b.Scaffold, b.Id); }
            foreach (var d in config.Dishes) Assert.IsNotNull(d.Image, d.Id);
            foreach (var g in config.Guests) Assert.IsNotNull(g.Portrait, g.Id);
            Assert.IsTrue(config.Skin.Floor != null && config.Skin.WallLeft != null && config.Skin.WallRight != null && config.Skin.Window != null);
        }

        [Test]
        public void ExportedJson_UpToDate()
        {
            var data = ServerDataExport.BuildFromProject(out var errors);
            CollectionAssert.IsEmpty(errors);
            var exported = JsonUtility.FromJson<GameData>(System.IO.File.ReadAllText(ServerDataExport.FullOutputPath));
            Assert.AreEqual(4, exported.Cafe.Buildings.Count);
            Assert.AreEqual(JsonUtility.ToJson(data.Cafe), JsonUtility.ToJson(exported.Cafe), "run Tools/BunDauPeo/Export Server Data");
        }

        private static void CheckTexts(string table, IEnumerable<string> keys)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(table);
            foreach (var key in keys)
                foreach (var code in new[] { "vi", "en" })
                    Assert.IsNotEmpty(((StringTable)collection.GetTable(code)).GetEntry(key)?.Value ?? "", $"{table}/{key} ({code})");
        }

        private static T Edited<T>(T asset, Action<SerializedObject> edit) where T : Object
        {
            var copy = Object.Instantiate(asset);
            TestData.Edit(copy, edit);
            return copy;
        }

        private static CafeConfig Replace(CafeConfig config, string list, int index, Object item)
        {
            TestData.Edit(config, so => so.FindProperty(list).GetArrayElementAtIndex(index).objectReferenceValue = item);
            return config;
        }

        private static void HasError(CafeConfig config, string text)
        {
            ServerDataExport.BuildFromProject(config, out var errors);
            StringAssert.Contains(text, string.Join("|", errors));
        }
    }
}
