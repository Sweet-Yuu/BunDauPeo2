using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Missions;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Luật danh mục Item trong GameDataBuilder.Validate (spec Item 5.2). Rig: 6 nhân vật r0..x0, banner b1 có cả 6.
    public class ItemCatalogTests
    {
        static readonly string[] BannerIds = { "r0", "r1", "r2", "s0", "s1", "x0" };

        internal static ItemDefinition Item(string id, ItemGroup group, string characterId = "")
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            TestData.Edit(item, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_group").enumValueIndex = (int)group;
                so.FindProperty("_nameKey").stringValue = $"item.{id}.name";
                so.FindProperty("_descKey").stringValue = $"item.{id}.desc";
                so.FindProperty("_sourceKey").stringValue = $"item.{id}.source";
                so.FindProperty("_characterId").stringValue = characterId;
            });
            return item;
        }

        internal static ItemCatalog Catalog(int cap, params ItemDefinition[] items)
        {
            var catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            TestData.Edit(catalog, so =>
            {
                so.FindProperty("_ingredientCap").intValue = cap;
                var array = so.FindProperty("_items");
                array.arraySize = items.Length;
                for (var i = 0; i < items.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            });
            return catalog;
        }

        static ItemDefinition[] Fragments(params string[] characterIds) =>
            characterIds.Select(c => Item("item_frag_" + c, ItemGroup.Fragment, c)).ToArray();

        // Mảnh đủ cho banner + extra.
        static ItemCatalog Full(params ItemDefinition[] extra) => Catalog(50, Fragments(BannerIds).Concat(extra).ToArray());

        static List<string> Validate(ItemCatalog items, Func<string, bool> hasText = null, GameDataBuilderTests.Rig rig = null, MissionCatalog missions = null)
        {
            var r = rig ?? GameDataBuilderTests.MakeRig();
            return GameDataBuilder.Validate(r.Characters, r.Banners, r.Stars, r.Combat, r.NewGame, missions, items, null, null, hasText);
        }

        static void SetItems(UnityEngine.Object asset, string field, params (string id, long count)[] lines) =>
            TestData.Edit(asset, so =>
            {
                var array = so.FindProperty(field);
                array.arraySize = lines.Length;
                for (var i = 0; i < lines.Length; i++)
                {
                    array.GetArrayElementAtIndex(i).FindPropertyRelative("Id").stringValue = lines[i].id;
                    array.GetArrayElementAtIndex(i).FindPropertyRelative("Count").longValue = lines[i].count;
                }
            });

        [Test]
        public void Validate_DuplicateId_Error()
        {
            Assert.IsEmpty(Validate(Full(Item("item_a", ItemGroup.FarmIngredient))), "the valid catalog has no errors");

            var errors = Validate(Full(Item("item_a", ItemGroup.FarmIngredient), Item("item_a", ItemGroup.Blueprint)));

            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("item_a", errors[0]);
            StringAssert.Contains("duplicate", errors[0]);
        }

        [Test]
        public void Validate_BadIdPattern_Error()
        {
            foreach (var id in new[] { "Item_a", "item_", "frag_a", "item-a", "item_A", "item_a b", "" })
            {
                var errors = Validate(Full(Item(id, ItemGroup.FarmIngredient)));
                Assert.AreEqual(1, errors.Count(e => e.Contains("must match")), $"id = '{id}': {string.Join("|", errors)}");
            }

            Assert.IsEmpty(Validate(Full(Item("item_a_9", ItemGroup.FarmIngredient))));
        }

        [Test]
        public void Validate_MissingLocalizationKey_ViOrEn_Error()
        {
            var item = Item("item_a", ItemGroup.FarmIngredient);
            Assert.IsEmpty(Validate(Full(item), _ => true));

            // hasText false = thiếu ở vi hoặc en (ServerDataExport.HasUiText kiểm cả hai).
            var errors = Validate(Full(item), key => key != "item.item_a.desc");
            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("DescKey", errors[0]);

            TestData.Edit(item, so => so.FindProperty("_sourceKey").stringValue = "");
            errors = Validate(Full(item));
            Assert.AreEqual(1, errors.Count, "an empty key is an error even without a text check");
            StringAssert.Contains("SourceKey", errors[0]);
        }

        [Test]
        public void Validate_EveryBannerCharacter_HasExactlyOneFragment()
        {
            var missing = Validate(Catalog(50, Fragments("r0", "r1", "r2", "s0", "s1")));
            Assert.AreEqual(1, missing.Count, string.Join("|", missing));
            StringAssert.Contains("x0", missing[0]);

            var twice = Validate(Full(Item("item_frag_x0_b", ItemGroup.Fragment, "x0")));
            Assert.AreEqual(1, twice.Count, string.Join("|", twice));
            StringAssert.Contains("x0", twice[0]);

            var unknown = Validate(Full(Item("item_frag_zz", ItemGroup.Fragment, "zz")));
            Assert.AreEqual(1, unknown.Count, string.Join("|", unknown));
            StringAssert.Contains("zz", unknown[0]);

            var blank = Validate(Full(Item("item_frag_blank", ItemGroup.Fragment)));
            Assert.AreEqual(1, blank.Count, "a fragment without CharacterId");
        }

        [Test]
        public void Validate_RewardItem_NotInCatalog_Error()
        {
            var rig = GameDataBuilderTests.MakeRig();
            var stage = rig.Combat.Stages.Items[0];
            SetItems(stage, "_firstClearItems", ("item_a", 2));
            Assert.IsEmpty(Validate(Full(Item("item_a", ItemGroup.FarmIngredient)), rig: rig));

            SetItems(stage, "_firstClearItems", ("item_nope", 2));
            var errors = Validate(Full(), rig: rig);
            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("s1", errors[0]);
            StringAssert.Contains("item_nope", errors[0]);

            SetItems(stage, "_firstClearItems");
            SetItems(rig.NewGame, "_startingItems", ("item_nope", 1));
            Assert.AreEqual(1, Validate(Full(), rig: rig).Count, "starting items");

            SetItems(rig.NewGame, "_startingItems");
            var mission = ScriptableObject.CreateInstance<MissionDefinition>();
            TestData.Edit(mission, so => so.FindProperty("_id").stringValue = "m1");
            SetItems(mission, "_rewardItems", ("item_nope", 1));
            var missions = ScriptableObject.CreateInstance<MissionCatalog>();
            TestData.Edit(missions, so =>
            {
                so.FindProperty("_items").arraySize = 1;
                so.FindProperty("_items").GetArrayElementAtIndex(0).objectReferenceValue = mission;
            });
            errors = Validate(Full(), rig: rig, missions: missions);
            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("m1", errors[0]);
        }

        [Test]
        public void Validate_RewardItem_DishGroup_Error()
        {
            var rig = GameDataBuilderTests.MakeRig();
            SetItems(rig.Combat.Stages.Items[0], "_repeatItems", ("item_dish", 1));

            var errors = Validate(Full(Item("item_dish", ItemGroup.Dish)), rig: rig);

            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("Dish", errors[0]);
            // Món làm vật phẩm khởi đầu thì được (spec Quán có thể cấp món mẫu).
            SetItems(rig.Combat.Stages.Items[0], "_repeatItems");
            SetItems(rig.NewGame, "_startingItems", ("item_dish", 1));
            Assert.IsEmpty(Validate(Full(Item("item_dish", ItemGroup.Dish)), rig: rig));
        }

        [Test]
        public void Validate_ItemLineListedTwice_Error()
        {
            var rig = GameDataBuilderTests.MakeRig();
            SetItems(rig.NewGame, "_startingItems", ("item_a", 1), ("item_a", 2));

            var errors = Validate(Full(Item("item_a", ItemGroup.FarmIngredient)), rig: rig);

            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("twice", errors[0]);
        }

        [Test]
        public void Validate_IngredientCap_LessThan1_Error()
        {
            var errors = Validate(Catalog(0, Fragments(BannerIds)));
            Assert.AreEqual(1, errors.Count, string.Join("|", errors));
            StringAssert.Contains("IngredientCap", errors[0]);

            Assert.IsEmpty(Validate(Catalog(1, Fragments(BannerIds))));
        }

        [Test]
        public void ItemGroups_CountsTowardCap_OnlyFarmAndRare()
        {
            foreach (ItemGroup g in Enum.GetValues(typeof(ItemGroup)))
                Assert.AreEqual(g == ItemGroup.FarmIngredient || g == ItemGroup.RareIngredient, ItemGroups.CountsTowardCap(g), g.ToString());
        }

        [Test]
        public void ItemGroups_InInventory_AllButDish()
        {
            foreach (ItemGroup g in Enum.GetValues(typeof(ItemGroup)))
                Assert.AreEqual(g != ItemGroup.Dish, ItemGroups.InInventory(g), g.ToString());
            // Số ghim: JsonUtility/Newtonsoft ghi enum dạng số.
            Assert.AreEqual(6, (int)ItemGroup.Fragment);
        }

        [Test]
        public void Catalog_Find_UnknownId_Null()
        {
            var a = Item("item_a", ItemGroup.Blueprint);
            var catalog = Catalog(50, a);
            Assert.AreSame(a, catalog.Find("item_a"));
            Assert.IsNull(catalog.Find("item_zz"));
            Assert.IsNull(catalog.Find(null));
        }

        [Test]
        public void ProjectCatalog_FragmentsHaveTextAndIcon()
        {
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalog>(EditorTools.ProjectSetup.ItemCatalogPath);
            Assert.IsNotNull(catalog, "run ProjectSetup.SetupItems");
            Assert.AreEqual(50, catalog.IngredientCap);
            foreach (var item in catalog.Items)
            {
                Assert.IsNotNull(item.Icon, item.Id);
                foreach (var key in new[] { item.NameKey, item.DescKey, item.SourceKey })
                    Assert.IsTrue(EditorTools.ServerDataExport.HasUiText(key), key);
            }

            var dev = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalog>(EditorTools.ProjectSetup.DevItemCatalogPath);
            Assert.IsNotNull(dev);
            // Fish: luật quán đã có, Item cá thêm ở Task 5 của kế hoạch Quán; lúc đó bỏ Fish khỏi chỗ loại trừ này.
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(ItemGroup)).Cast<ItemGroup>().Where(g => g != ItemGroup.Fragment && g != ItemGroup.Fish), dev.Items.Select(i => i.Group));
        }
    }
}
