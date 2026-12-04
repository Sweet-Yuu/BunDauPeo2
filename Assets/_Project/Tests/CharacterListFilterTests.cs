using System.Globalization;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Luật thuần sắp xếp/lọc danh sách nhân vật + tuỳ chọn lưu trong PlayerSave (spec 2026-12-04 Việc 3).
    public class CharacterListFilterTests
    {
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en");

        // Thứ tự nhận: ant(R, Lv5), Bee(SSR, Lv1, nâng cấp được), cat(SR, Lv5), Dog(R, Lv9, nâng cấp được), eel(SSR, Lv1).
        private static CharacterListRow[] Rows() => new[]
        {
            Row("ant", Rarity.R, 5, false),
            Row("Bee", Rarity.SSR, 1, true),
            Row("cat", Rarity.SR, 5, false),
            Row("Dog", Rarity.R, 9, true),
            Row("eel", Rarity.SSR, 1, false),
        };

        private static CharacterListRow Row(string id, Rarity rarity, int level, bool canLevelUp, int stars = 1) =>
            new(TestData.Character(id, rarity), stars, 0, 2, false, false, default, default, level, canLevelUp);

        private static string Ids(System.Collections.Generic.IEnumerable<CharacterListRow> rows) =>
            string.Join(",", rows.Select(r => r.Character.Id));

        private static CharacterListPrefs Prefs(CharacterSortKey key, bool desc = false, int mask = CharacterListPrefs.AllRarities, bool upgradableOnly = false) =>
            new() { SortKey = key, Descending = desc, RarityMask = mask, UpgradableOnly = upgradableOnly };

        private static string Arrange(CharacterListPrefs prefs) => Ids(CharacterListRows.Arrange(Rows(), prefs, En));

        [Test]
        public void Default_IsAcquiredAscending_AllRarities_NameOnIcon()
        {
            var prefs = new CharacterListPrefs();
            Assert.AreEqual(CharacterSortKey.Acquired, prefs.SortKey);
            Assert.IsFalse(prefs.Descending);
            Assert.AreEqual(CharacterListPrefs.AllRarities, prefs.RarityMask);
            Assert.IsFalse(prefs.UpgradableOnly);
            Assert.AreEqual(CharacterIconInfo.Name, prefs.IconInfo);
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(prefs));
        }

        [Test]
        public void Acquired_BothDirections()
        {
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(Prefs(CharacterSortKey.Acquired)));
            Assert.AreEqual("eel,Dog,cat,Bee,ant", Arrange(Prefs(CharacterSortKey.Acquired, desc: true)));
        }

        [Test]
        public void Rarity_SsrFirstWhenDescending_TiesKeepAcquiredOrder()
        {
            Assert.AreEqual("Bee,eel,cat,ant,Dog", Arrange(Prefs(CharacterSortKey.Rarity, desc: true)));
            Assert.AreEqual("ant,Dog,cat,Bee,eel", Arrange(Prefs(CharacterSortKey.Rarity)));
        }

        [Test]
        public void Name_IgnoresCase_BothDirections()
        {
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(Prefs(CharacterSortKey.Name)));
            Assert.AreEqual("eel,Dog,cat,Bee,ant", Arrange(Prefs(CharacterSortKey.Name, desc: true)));
        }

        [Test]
        public void Level_BothDirections_TiesKeepAcquiredOrder()
        {
            Assert.AreEqual("Bee,eel,ant,cat,Dog", Arrange(Prefs(CharacterSortKey.Level)));
            Assert.AreEqual("Dog,ant,cat,Bee,eel", Arrange(Prefs(CharacterSortKey.Level, desc: true)));
        }

        [Test]
        public void Upgradable_DescendingPutsRedDotFirst()
        {
            Assert.AreEqual("Bee,Dog,ant,cat,eel", Arrange(Prefs(CharacterSortKey.Upgradable, desc: true)));
            Assert.AreEqual("ant,cat,eel,Bee,Dog", Arrange(Prefs(CharacterSortKey.Upgradable)));
        }

        [Test]
        public void RarityFilter_OneTwoThreeAndNoneMeansAll()
        {
            Assert.AreEqual("ant,Dog", Arrange(Prefs(CharacterSortKey.Acquired, mask: 1)));
            Assert.AreEqual("cat", Arrange(Prefs(CharacterSortKey.Acquired, mask: 2)));
            Assert.AreEqual("Bee,eel", Arrange(Prefs(CharacterSortKey.Acquired, mask: 4)));
            Assert.AreEqual("ant,cat,Dog", Arrange(Prefs(CharacterSortKey.Acquired, mask: 3)));
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(Prefs(CharacterSortKey.Acquired, mask: 7)));
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(Prefs(CharacterSortKey.Acquired, mask: 0)), "none selected = all");
        }

        [Test]
        public void UpgradableOnly_KeepsRedDotRows_AndCombinesWithRarity()
        {
            Assert.AreEqual("Bee,Dog", Arrange(Prefs(CharacterSortKey.Acquired, upgradableOnly: true)));
            Assert.AreEqual("Dog", Arrange(Prefs(CharacterSortKey.Acquired, mask: 1, upgradableOnly: true)));
        }

        [Test]
        public void NothingMatches_ReturnsEmpty()
        {
            Assert.AreEqual("", Arrange(Prefs(CharacterSortKey.Acquired, mask: 2, upgradableOnly: true)));
        }

        [Test]
        public void Arrange_KeepsEachRowsData_SoRedDotSurvives()
        {
            var rows = CharacterListRows.Arrange(Rows(), Prefs(CharacterSortKey.Name, desc: true), En);
            Assert.IsTrue(rows.Single(r => r.Character.Id == "Bee").CanUpgrade);
            Assert.IsFalse(rows.Single(r => r.Character.Id == "ant").CanUpgrade);
        }

        [Test]
        public void StrangeValues_FallBackToDefaults()
        {
            var prefs = new CharacterListPrefs { SortKey = (CharacterSortKey)99, IconInfo = (CharacterIconInfo)(-3), RarityMask = 64 }.Normalized();
            Assert.AreEqual(CharacterSortKey.Acquired, prefs.SortKey);
            Assert.AreEqual(CharacterIconInfo.Name, prefs.IconInfo);
            Assert.AreEqual(CharacterListPrefs.AllRarities, prefs.RarityMask);
            Assert.AreEqual("ant,Bee,cat,Dog,eel", Arrange(new CharacterListPrefs { SortKey = (CharacterSortKey)99 }));
        }

        [Test]
        public void CardInfo_NameLevelOrStars()
        {
            var row = Row("ant", Rarity.R, 7, false, stars: 3);
            Assert.AreEqual("ant", CharactersViewText.CardInfo(row, CharacterIconInfo.Name));
            StringAssert.Contains("7", CharactersViewText.CardInfo(row, CharacterIconInfo.Level));
            Assert.AreEqual("★★★", CharactersViewText.CardInfo(row, CharacterIconInfo.Stars));
        }

        // ---- Lưu (D-005) ----

        [Test]
        public void Save_NewGame_HasDefaultPrefs()
        {
            var save = new PlayerSave();
            Assert.IsNotNull(save.CharacterListPrefs);
            Assert.AreEqual(CharacterListPrefs.AllRarities, save.CharacterListPrefs.RarityMask);
        }

        [Test]
        public void Save_OldJsonWithoutPrefs_LoadsDefaults()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"OwnedCharacterIds\":[\"a\"]}");
            Assert.IsNotNull(loaded.CharacterListPrefs);
            Assert.AreEqual(CharacterSortKey.Acquired, loaded.CharacterListPrefs.SortKey);
            Assert.AreEqual(CharacterListPrefs.AllRarities, loaded.CharacterListPrefs.RarityMask);
            Assert.AreEqual(CharacterIconInfo.Name, loaded.CharacterListPrefs.IconInfo);
        }

        [Test]
        public void Save_JsonRoundTrip_KeepsPrefs()
        {
            var save = new PlayerSave();
            save.CharacterListPrefs = new CharacterListPrefs { SortKey = CharacterSortKey.Level, Descending = true, RarityMask = 5, UpgradableOnly = true, IconInfo = CharacterIconInfo.Stars };

            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save)).CharacterListPrefs;

            Assert.AreEqual((CharacterSortKey.Level, true, 5, true, CharacterIconInfo.Stars),
                (loaded.SortKey, loaded.Descending, loaded.RarityMask, loaded.UpgradableOnly, loaded.IconInfo));
        }

        [Test]
        public void EnumValues_ArePinned()
        {
            Assert.AreEqual(0, (int)CharacterSortKey.Acquired);
            Assert.AreEqual(1, (int)CharacterSortKey.Rarity);
            Assert.AreEqual(2, (int)CharacterSortKey.Name);
            Assert.AreEqual(3, (int)CharacterSortKey.Level);
            Assert.AreEqual(4, (int)CharacterSortKey.Upgradable);
            Assert.AreEqual(0, (int)CharacterIconInfo.Name);
            Assert.AreEqual(1, (int)CharacterIconInfo.Level);
            Assert.AreEqual(2, (int)CharacterIconInfo.Stars);
        }

        [Test]
        public void Settings_SetPersistsAndRaisesChanged_FailedSaveKeepsValueInMemory()
        {
            var save = new PlayerSave();
            var persists = 0;
            var ok = true;
            var settings = new CharacterListSettings(save, () => { persists++; return ok; });
            var changed = 0;
            settings.Changed += () => changed++;

            Assert.IsTrue(settings.Set(new CharacterListPrefs { SortKey = CharacterSortKey.Name }));
            Assert.AreEqual(CharacterSortKey.Name, settings.Prefs.SortKey);
            Assert.AreEqual(CharacterSortKey.Name, save.CharacterListPrefs.SortKey);
            Assert.AreEqual((1, 1), (persists, changed));

            ok = false;
            Assert.IsFalse(settings.Set(new CharacterListPrefs { SortKey = CharacterSortKey.Level }));
            Assert.AreEqual(CharacterSortKey.Level, settings.Prefs.SortKey, "UI preference: kept in memory like the language");
            Assert.AreEqual(2, changed);
        }

        [Test]
        public void Settings_ReadsLiveSave_AndNormalizesStrangeValues()
        {
            var save = new PlayerSave();
            var settings = new CharacterListSettings(save, () => true);
            save.CharacterListPrefs.SortKey = (CharacterSortKey)42;
            save.CharacterListPrefs.RarityMask = 0;

            Assert.AreEqual(CharacterSortKey.Acquired, settings.Prefs.SortKey);
            Assert.AreEqual(CharacterListPrefs.AllRarities, settings.Prefs.RarityMask);
        }
    }
}
