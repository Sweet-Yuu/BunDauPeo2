using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.EditorTools;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Số của bản demo trong asset thật (spec hành trình 3.1, 5, 8.1). Lệch thì chạy lại DemoDataSetup.Apply hoặc sửa spec.
    public class DemoDataTests
    {
        private const string Kitchen = "building_kitchen";

        private GameData _data;

        [OneTimeSetUp]
        public void Load() => _data = ServerDataExport.BuildFromProject(out _);

        private static T Asset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        private static CharacterDefinition Character(string id) => Asset<CharacterDefinition>(ProjectSetup.CharacterPath(id));

        [Test]
        public void PlayerExp_MatchesSpec()
        {
            var spec = CharacterLevelRulesTests.SpecLeveling();
            Assert.AreEqual(30, _data.Leveling.MaxPlayerLevel);
            CollectionAssert.AreEqual(spec.ExpToNext, _data.Leveling.ExpToNext);
            Assert.AreEqual(7970, _data.Leveling.ExpToNext.Sum());
            Assert.AreEqual((200L, 20, 3), (_data.Leveling.LevelUpRewardCoinPerLevel, _data.Leveling.ExpPerTargetLevel, _data.Leveling.CoinPerExp));
            foreach (var (level, item, count) in new[] { (2, "item_exp_m", 1), (10, "item_exp_m", 1), (11, "item_exp_m", 2), (20, "item_exp_m", 2), (21, "item_exp_l", 1), (30, "item_exp_l", 1) })
            {
                var reward = PlayerLevelRules.RewardAt(_data.Leveling, level);
                Assert.AreEqual((item, count), (reward.ItemId, reward.Count), $"level {level}");
            }
        }

        [Test]
        public void Potions_20_100_500() =>
            CollectionAssert.AreEquivalent(new[] { ("item_exp_s", 20), ("item_exp_m", 100), ("item_exp_l", 500) },
                _data.Items.Where(i => i.Group == (int)ItemGroup.ExpPotion).Select(i => (i.Id, i.ExpValue)));

        [Test]
        public void Ascension_Costs()
        {
            CollectionAssert.AreEqual(new[] { 20, 30, 40 }, _data.Leveling.CharacterLevelCaps);
            CollectionAssert.AreEqual(new[] { ("item_ascension_01", 1, 2000L), ("item_ascension_02", 1, 5000L) },
                _data.Leveling.Ascensions.Select(a => (a.ItemId, a.Count, a.Coin)));
            Assert.IsTrue(_data.Items.Exists(i => i.Id == "item_ascension_03"), "ready for the next cap");
        }

        [Test]
        public void Buildings_UnlockLevels()
        {
            foreach (var (id, levels) in new[]
                     {
                         (Kitchen, new[] { 4, 14, 22 }), (CafeRules.FishPondId, new[] { 5, 15, 24 }),
                         ("building_milk_farm", new[] { 6, 16, 26 }), ("building_tea_garden", new[] { 7, 17, 28 }),
                     })
            {
                var building = _data.Cafe.Buildings.Single(b => b.Id == id);
                CollectionAssert.AreEqual(levels, building.Levels.Select(l => l.PlayerLevel), id);
                Assert.AreEqual(id == Kitchen ? 0 : 10, building.FirstBuildGift, id);
            }
        }

        [Test]
        public void Kitchen_FirstBuild_3s()
        {
            Assert.AreEqual(3, _data.Cafe.Buildings.Single(b => b.Id == Kitchen).Levels[0].Seconds);
            Assert.AreEqual(10, _data.Cafe.FirstCookSeconds);
        }

        [Test]
        public void Guest_Level8() => Assert.AreEqual(8, _data.Cafe.Guests.Single().PlayerLevel);

        [Test]
        public void Features_MatchSpec() =>
            CollectionAssert.AreEquivalent(new[]
            {
                ("characters", 2, ""), ("inventory", 2, ""), ("story", 2, ""), ("gacha", 3, ""), ("formation", 3, ""), ("auto_arrange", 3, ""),
                ("build", 4, ""), ("hot", 4, ""), ("missions", 4, ""), ("shop", 4, ""), ("fishing", 9, ""), ("trend", 10, ""), ("decor", 11, ""), ("floor2", 12, ""),
                ("ascend", 0, "st_1_10"), ("hard", 0, "st_2_10"),
            }, _data.Features.Select(f => (f.Id, f.PlayerLevel, f.StageId)));

        [Test]
        public void Features_AllHaveNameInPopup()
        {
            foreach (var feature in _data.Features.Where(f => f.StageId == ""))
                StringAssert.DoesNotContain("#", BunDauPeo.UI.UiText.Get("feature." + feature.Id), feature.Id);
        }

        [Test]
        public void Starters_CatAndHeroine_Only() =>
            CollectionAssert.AreEqual(new[] { "char_cat", "char_heroine" }, _data.NewGame.StarterCharacterIds);

        [Test]
        public void Cat_KingClass_70_18_10() => AssertStats("char_cat", ChessClass.King, 70, 18, 10);

        [Test]
        public void Heroine_KnightClass_118_33_25() => AssertStats("char_heroine", ChessClass.Knight, 118, 33, 25);

        private void AssertStats(string id, ChessClass chessClass, int hp, int attack, int crit)
        {
            var c = _data.Characters.Single(x => x.Id == id);
            Assert.AreEqual(((int)chessClass, hp, attack, crit), (c.ChessClass, c.Hp, c.Attack, c.CritPercent));
            Assert.AreEqual(3, c.Skills.Count, "skills");
            Assert.IsNotNull(Character(id).Portrait, "portrait");
            Assert.IsNotNull(Character(id).BattleSprite, "battle sprite");
        }

        [Test]
        public void Cat_RarityR_OneStar()
        {
            foreach (var id in new[] { "char_cat", "char_heroine" })
                Assert.AreEqual((Rarity.R, 1, true), (Character(id).Rarity, Character(id).Stars, Character(id).StoryOnly), id);
        }

        [Test]
        public void Heroine_ShownName_NoTempMark() =>
            Assert.AreEqual("Nữ chính", Character("char_heroine").DisplayName);

        [Test]
        public void Cat_NoFragmentItem_ValidatePasses()
        {
            Assert.IsFalse(_data.Items.Exists(i => i.CharacterId == "char_cat" || i.CharacterId == "char_heroine"));
            ServerDataExport.BuildFromProject(out var errors);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void StoryOnly_NotInBanner() => CollectionAssert.IsEmpty(BannerIds().Intersect(new[] { "char_cat", "char_heroine" }));

        [Test]
        public void OldKing_NotInBanner_AssetStillExists()
        {
            CollectionAssert.DoesNotContain(BannerIds(), "char_long_doi");
            Assert.IsNotNull(Character("char_long_doi"));
            Assert.AreEqual((int)ChessClass.King, _data.Characters.Single(c => c.Id == "char_long_doi").ChessClass, "old accounts still fight with the old King");
        }

        [Test]
        public void Banner_FiveCharacters() => Assert.AreEqual(5, BannerIds().Length);

        private static string[] BannerIds() => Asset<GachaBannerDefinition>(ProjectSetup.BannerPath).Characters.Select(c => c.Id).ToArray();

        [Test]
        public void NewGame_10Fish10Milk10Tea_1500Gem_500Coin()
        {
            Assert.AreEqual((1500L, 500L), (_data.NewGame.StartingGem, _data.NewGame.StartingCoin));
            CollectionAssert.AreEquivalent(new[] { 10L, 10L, 10L }, _data.NewGame.StartingItems.Select(i => i.Count));
        }

        [Test]
        public void FirstPull_IsMamTom()
        {
            Assert.AreEqual("char_mam_tom", _data.NewGame.FirstPullCharacterId);
            CollectionAssert.Contains(_data.Banners.Single(b => b.Id == _data.NewGame.FirstPullBannerId).CharacterIds, "char_mam_tom");
        }
    }
}
