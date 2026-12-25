using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class CharacterUpgradePreviewTests
    {
        private LevelConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LevelConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        // Mắm Tôm gốc HP 1000, Tấn công 110; một lần nâng sao (+10%), mỗi cấp +2%.
        [Test]
        public void Preview_ShowsBeforeAndAfterStats()
        {
            var c = CombatTestData.Hero("mam_tom", hp: 1000, attack: 110);

            var p = CharacterUpgradePreview.Build(c, 1, 5, 7, _config, 10);

            Assert.IsTrue(p.HasNext);
            Assert.AreEqual(1180, p.Before.HP);
            Assert.AreEqual(1200, p.After.HP);
            Assert.AreEqual(130, p.Before.Attack);
            Assert.AreEqual(132, p.After.Attack);
        }

        [Test]
        public void Preview_AtMaxLevel_HasNoNext()
        {
            var c = CombatTestData.Hero("mam_tom", hp: 1000, attack: 110);

            var p = CharacterUpgradePreview.Build(c, 1, 7, 7, _config, 10);

            Assert.IsFalse(p.HasNext);
            Assert.AreEqual(p.Before.HP, p.After.HP);
        }

        // Màn nâng cấp phải hiện đúng số quân cờ có khi vào trận (spec Trận cờ 9): cùng công thức cấp và sao, không còn Thủ, Tốc độ.
        [Test]
        public void StarUpPreview_HpAttackOnly()
        {
            var data = ServerDataExport.BuildFromProject(out var errors);
            CollectionAssert.IsEmpty(errors);
            var characters = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(ProjectSetup.CatalogPath).Items.Where(c => c.ChessClass != ChessClass.None).ToArray();
            Assert.IsNotEmpty(characters);
            foreach (var c in characters)
            foreach (var (level, starUps) in new[] { (1, 0), (1, 1), (7, 0), (13, 4) })
            {
                var piece = ChessRules.Setup(data, new List<ChessEnemyData>(), new[] { new ChessPlacement { CharacterId = c.Id, Cell = 0, Level = level, StarUps = starUps } }).Pieces.Single();
                var shown = GrowthStats.Get(c, starUps, level, data.Chess.PercentPerStar, data.Chess.PercentPerLevel);
                Assert.AreEqual((piece.MaxHp, piece.Attack), (shown.HP, shown.Attack), $"{c.Id} level {level} starUps {starUps}");
            }

            CollectionAssert.AreEquivalent(new[] { "HP", "Attack" }, typeof(CombatStats).GetFields().Select(f => f.Name));
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var names = RestaurantSceneTests.All<Text>(scene).Select(t => t.name).ToArray();
                CollectionAssert.DoesNotContain(names, "DefenseText");
                CollectionAssert.DoesNotContain(names, "SpeedText");
            });
        }
    }
}
