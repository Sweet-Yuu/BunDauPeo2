using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Số liệu trận cờ trong Inspector (spec Trận cờ 3, 5.2, 7).
    public class ChessDataTests
    {
        private static ChessSkillDefinition Skill(string id = "s", int cooldown = 3, ChessTarget target = ChessTarget.Enemy, params ChessSkillEffect[] effects)
        {
            var skill = ScriptableObject.CreateInstance<ChessSkillDefinition>();
            if (effects.Length == 0) effects = new[] { new ChessSkillEffect { Kind = ChessEffectKind.Damage, Value = 50 } };
            TestData.Edit(skill, so => ChessDataSetup.WriteSkill(so, id, cooldown, target, ChessRange.Any, 1, ChessArea.Single, effects));
            return skill;
        }

        private static CharacterDefinition Character(string id, ChessClass c = ChessClass.King, int hp = 300, int attack = 15, int crit = 0)
        {
            var character = TestData.Character(id);
            TestData.Edit(character, so =>
            {
                ChessDataSetup.WriteStats(so, c, hp, attack, crit);
                var skills = so.FindProperty("_chessSkills");
                skills.arraySize = 3;
                for (var i = 0; i < 3; i++) skills.GetArrayElementAtIndex(i).objectReferenceValue = Skill($"{id}_{i}");
                so.FindProperty("_chessUltimate").objectReferenceValue = Skill($"{id}_u");
            });
            return character;
        }

        private static StageDefinition Stage(params (ChessClass Class, int Column, int Row)[] enemies)
        {
            var stage = CombatTestData.Stage("st", new[] { CombatTestData.Enemy() });
            TestData.Edit(stage, so => ChessDataSetup.WriteStage(so, 4, ChessAiLevel.Normal,
                enemies.Select(e => (Character(e.Class.ToString(), e.Class), e.Column, e.Row)).ToArray()));
            return stage;
        }

        [Test]
        public void ChessConfig_RangeWarnings_OutsideWarns_NotError()
        {
            var config = ScriptableObject.CreateInstance<ChessConfig>();
            CollectionAssert.IsEmpty(config.Validate());
            CollectionAssert.IsEmpty(config.RangeWarnings(Character("a", ChessClass.King, 280, 18, 5)), "hai đầu khoảng vẫn tính là trong khoảng");

            var strong = Character("b", ChessClass.King, 321, 11, 6);
            var warnings = config.RangeWarnings(strong);
            Assert.AreEqual(3, warnings.Count, string.Join("|", warnings));
            CollectionAssert.IsEmpty(strong.Validate(), "ngoài khoảng chỉ cảnh báo");
        }

        [Test]
        public void ChessConfig_ToData_SpecNumbers()
        {
            var rules = ScriptableObject.CreateInstance<ChessConfig>().ToData(2, 10);
            var expected = ChessTestData.Data().Chess;
            Assert.AreEqual(JsonUtility.ToJson(expected), JsonUtility.ToJson(rules));
        }

        [Test]
        public void Skill_ToData_CopiesAllFields()
        {
            var skill = ScriptableObject.CreateInstance<ChessSkillDefinition>();
            TestData.Edit(skill, so => ChessDataSetup.WriteSkill(so, "id", 7, ChessTarget.AllyOther, ChessRange.Diagonal, 4, ChessArea.Cross, new[]
            {
                new ChessSkillEffect { Kind = ChessEffectKind.TakenPercent, Value = 60, Turns = 2, OnAllies = true },
                new ChessSkillEffect { Kind = ChessEffectKind.MoveAs, MoveClass = ChessClass.Bishop, MoveLimit = 3, IgnoreBlockers = true },
            }));
            var d = skill.ToData();
            Assert.AreEqual(("id", 7, (int)ChessTarget.AllyOther, (int)ChessRange.Diagonal, 4, (int)ChessArea.Cross, 2),
                (d.Id, d.Cooldown, d.Target, d.Range, d.RangeCells, d.Area, d.Effects.Count));
            var a = d.Effects[0];
            Assert.AreEqual(((int)ChessEffectKind.TakenPercent, 60, 2, true, 0, 0, false), (a.Kind, a.Value, a.Turns, a.OnAllies, a.MoveClass, a.MoveLimit, a.IgnoreBlockers));
            var b = d.Effects[1];
            Assert.AreEqual(((int)ChessEffectKind.MoveAs, 0, 0, false, (int)ChessClass.Bishop, 3, true), (b.Kind, b.Value, b.Turns, b.OnAllies, b.MoveClass, b.MoveLimit, b.IgnoreBlockers));
        }

        [Test]
        public void Skill_Validate_CooldownBelow1_Error()
        {
            CollectionAssert.IsEmpty(Skill(cooldown: 1).Validate());
            Assert.That(Skill(cooldown: 0).Validate(), Has.Some.StartsWith("Cooldown"));
        }

        [Test]
        public void Skill_Validate_StunNot1Turn_Error()
        {
            foreach (var turns in new[] { 0, 1, 2 })
            {
                var errors = Skill(effects: new ChessSkillEffect { Kind = ChessEffectKind.Stun, Turns = turns }).Validate();
                Assert.AreEqual(turns == 1 ? 0 : 1, errors.Count, $"turns {turns}");
            }
        }

        // Đánh dấu sai bên thì chiêu không bao giờ trúng ai mà không báo gì.
        [Test]
        public void Skill_Validate_EffectSideNotMatchingTarget_Error()
        {
            foreach (var target in new[] { ChessTarget.Self, ChessTarget.Ally, ChessTarget.AllyOther, ChessTarget.Enemy })
            foreach (var onAllies in new[] { true, false })
            {
                var errors = Skill(target: target, effects: new ChessSkillEffect { Kind = ChessEffectKind.TakenPercent, Value = 50, Turns = 2, OnAllies = onAllies }).Validate();
                Assert.AreEqual(onAllies == (target != ChessTarget.Enemy), errors.Count == 0, $"{target} onAllies {onAllies}");
            }
        }

        [Test]
        public void Skill_Validate_MoveSkillNeedsMoveEffect_Error()
        {
            CollectionAssert.IsEmpty(Skill(target: ChessTarget.Move, effects: new ChessSkillEffect { Kind = ChessEffectKind.DoubleMove }).Validate());
            Assert.IsNotEmpty(Skill(target: ChessTarget.Move).Validate(), "chiêu di chuyển chỉ có sát thương");
            Assert.IsNotEmpty(Skill(target: ChessTarget.Enemy, effects: new ChessSkillEffect { Kind = ChessEffectKind.MoveAs, MoveClass = ChessClass.Rook }).Validate());
        }

        [Test]
        public void Character_Validate_NeedsThreeSkillsAndUltimate()
        {
            CollectionAssert.IsEmpty(Character("ok").Validate());

            var two = Character("two");
            TestData.Edit(two, so => so.FindProperty("_chessSkills").arraySize = 2);
            Assert.That(two.Validate(), Has.Some.StartsWith("ChessSkills"));

            var missing = Character("missing");
            TestData.Edit(missing, so => so.FindProperty("_chessSkills").GetArrayElementAtIndex(1).objectReferenceValue = null);
            Assert.That(missing.Validate(), Has.Some.StartsWith("ChessSkills[1]"));

            var noUltimate = Character("no_ultimate");
            TestData.SetRef(noUltimate, "_chessUltimate", null);
            Assert.That(noUltimate.Validate(), Has.Some.StartsWith("ChessUltimate"));
        }

        // AI chia cho máu tối đa: máu 0 làm hỏng cả trận.
        [Test]
        public void Character_Validate_HpOrAttackBelow1_Error()
        {
            Assert.That(Character("hp", hp: 0).Validate(), Has.Some.StartsWith("ChessHp"));
            Assert.That(Character("attack", attack: 0).Validate(), Has.Some.StartsWith("ChessAttack"));
            Assert.That(Character("crit", crit: 101).Validate(), Has.Some.StartsWith("ChessCrit"));
        }

        [Test]
        public void Stage_Validate_NoKing_Error()
        {
            CollectionAssert.IsEmpty(Stage((ChessClass.King, 3, 5), (ChessClass.Pawn, 0, 2)).Validate());
            Assert.That(Stage((ChessClass.Pawn, 3, 5)).Validate(), Has.Some.Contains("King"));
        }

        [Test]
        public void Stage_Validate_HardAi_Error()
        {
            var stage = Stage((ChessClass.King, 3, 5));
            CollectionAssert.IsEmpty(stage.Validate());
            TestData.Edit(stage, so => so.FindProperty("_aiLevel").intValue = (int)ChessAiLevel.Hard);
            Assert.That(stage.Validate(), Has.Some.StartsWith("AiLevel"));
        }

        [Test]
        public void Stage_Validate_TwoKings_Error() =>
            Assert.That(Stage((ChessClass.King, 3, 5), (ChessClass.King, 2, 5)).Validate(), Has.Some.Contains("King"));

        [Test]
        public void Stage_Validate_SameCell_Error() =>
            Assert.That(Stage((ChessClass.King, 3, 5), (ChessClass.Rook, 3, 5)).Validate(), Has.Some.StartsWith("Enemies[1]"));

        [Test]
        public void Stage_Validate_InPlayerRows_Error()
        {
            foreach (var row in new[] { 0, 1 })
                Assert.That(Stage((ChessClass.King, 3, 5), (ChessClass.Rook, 3, row)).Validate(), Has.Some.StartsWith("Enemies[1]"), $"row {row}");
        }

        [Test]
        public void Stage_Validate_OutsideBoard_Error()
        {
            foreach (var (column, row) in new[] { (-1, 3), (6, 3), (3, 6), (3, -1) })
                Assert.That(Stage((ChessClass.King, 3, 5), (ChessClass.Rook, column, row)).Validate(), Has.Some.StartsWith("Enemies[1]"), $"{column},{row}");
        }

        private static void SetEnemy(StageDefinition stage, int index, int hp, int attack, int crit) =>
            TestData.Edit(stage, so =>
            {
                var e = so.FindProperty("_chessEnemies").GetArrayElementAtIndex(index);
                e.FindPropertyRelative("Hp").intValue = hp;
                e.FindPropertyRelative("Attack").intValue = attack;
                e.FindPropertyRelative("CritPercent").intValue = crit;
            });

        // Số địch do user gõ tùy ý (spec 3.1, user chốt 2026-12-25): chỉ chặn số vô nghĩa, không cảnh báo khoảng class.
        [TestCase(1, 0, 0)]
        [TestCase(5000, 3, 100)]
        [TestCase(ChessEnemyLimits.MaxStat, ChessEnemyLimits.MaxStat, 50)]
        public void Stage_Validate_EnemyNumbers_AnySensibleNumberPasses(int hp, int attack, int crit)
        {
            var stage = Stage((ChessClass.King, 3, 5), (ChessClass.Pawn, 0, 2));
            SetEnemy(stage, 1, hp, attack, crit);
            CollectionAssert.IsEmpty(stage.Validate());
        }

        [TestCase(0, 10, 0, "Hp")]
        [TestCase(-5, 10, 0, "Hp")]
        [TestCase(ChessEnemyLimits.MaxStat + 1, 10, 0, "Hp")]
        [TestCase(50, -1, 0, "Attack")]
        [TestCase(50, ChessEnemyLimits.MaxStat + 1, 0, "Attack")]
        [TestCase(50, 10, -1, "CritPercent")]
        [TestCase(50, 10, 101, "CritPercent")]
        public void Stage_Validate_EnemyNumbers_NonsenseRejected(int hp, int attack, int crit, string field)
        {
            var stage = Stage((ChessClass.King, 3, 5), (ChessClass.Pawn, 0, 2));
            SetEnemy(stage, 1, hp, attack, crit);
            Assert.That(stage.Validate(), Has.Some.StartsWith("Enemies[1]").And.Contains(field));
        }

        private static GameData Build(out GameDataBuilderTests.Rig rig)
        {
            rig = GameDataBuilderTests.MakeRig();
            var king = Character("k", ChessClass.King, 300, 15, 3);
            rig.Characters = TestData.Catalog(king);
            var stage = Stage((ChessClass.King, 3, 5));
            TestData.Edit(stage, so => so.FindProperty("_chessEnemies").GetArrayElementAtIndex(0).FindPropertyRelative("Character").objectReferenceValue = king);
            rig.Combat = GameDataBuilderTests.MakeCombat(stage);
            return GameDataBuilder.Build(rig.Characters, rig.Banners, rig.Stars, rig.Combat, rig.NewGame,
                leveling: ScriptableObject.CreateInstance<LevelConfig>(), chess: ScriptableObject.CreateInstance<ChessConfig>());
        }

        [Test]
        public void Build_ExportsChess_NoSpritesOrSounds()
        {
            var data = Build(out _);
            Assert.AreEqual((50, 2, 10), (data.Chess.TurnLimit, data.Chess.PercentPerLevel, data.Chess.PercentPerStar));
            var c = data.Characters[0];
            Assert.AreEqual(((int)ChessClass.King, 300, 15, 3, 3, "k_0", "k_u"), (c.ChessClass, c.Hp, c.Attack, c.CritPercent, c.Skills.Count, c.Skills[0].Id, c.Ultimate.Id));
            var s = data.Stages[0];
            Assert.AreEqual((4, (int)ChessAiLevel.Normal, 1), (s.RecommendedLevel, s.AiLevel, s.Enemies.Count));
            Assert.AreEqual(("k", 4, 3, 5), (s.Enemies[0].CharacterId, s.Enemies[0].Level, s.Enemies[0].Column, s.Enemies[0].Row));
            Assert.AreEqual((300, 15, 0), (s.Enemies[0].Hp, s.Enemies[0].Attack, s.Enemies[0].CritPercent), "số gốc của nhân vật dùng khi dựng màn mẫu");

            var json = GameDataBuilder.ToJson(data);
            foreach (var word in new[] { "instanceID", "Icon", "Sound", "Clip", "Animation" }) StringAssert.DoesNotContain(word, json);
        }

        // Repeat = thưởng cố định mọi lần thắng, FirstClear = thưởng một lần, cộng thêm lần đầu (spec 8).
        [Test]
        public void Build_StageRewards_FixedAndOnce()
        {
            var rig = GameDataBuilderTests.MakeRig();
            TestData.Edit(rig.Combat.Stages.Items[0], so =>
            {
                CombatTestData.SetRewards(so.FindProperty("_repeatReward"), new CurrencyAmount(CurrencyType.Coin, 100));
                CombatTestData.SetRewards(so.FindProperty("_firstClearReward"), new CurrencyAmount(CurrencyType.Gem, 30));
            });
            var stage = GameDataBuilder.Build(rig.Characters, rig.Banners, rig.Stars, rig.Combat, rig.NewGame).Stages[0];
            Assert.AreEqual((100L, 0L), (stage.Repeat.Coin, stage.Repeat.Gem), "cố định");
            Assert.AreEqual((0L, 30L), (stage.FirstClear.Coin, stage.FirstClear.Gem), "một lần");
        }

        [Test]
        public void Validate_WithChess_CharacterWithoutClass_Error()
        {
            Build(out var rig);
            var chess = ScriptableObject.CreateInstance<ChessConfig>();
            rig.Characters = TestData.Catalog(rig.Characters.Items[0], TestData.Character("old"));
            var errors = GameDataBuilder.Validate(rig.Characters, rig.Banners, rig.Stars, rig.Combat, rig.NewGame, chess: chess);
            Assert.That(errors, Has.Some.Contains("Character old"));
        }

        // ---- Asset thật của project ----

        private static readonly (string Id, ChessClass Class)[] Characters =
        {
            ("char_long_doi", ChessClass.King), ("char_bun_la", ChessClass.Queen), ("char_mam_tom", ChessClass.Rook),
            ("char_dau_phu", ChessClass.Bishop), ("char_cha_com", ChessClass.Knight), ("char_nem_chua", ChessClass.Pawn),
        };

        // Bảng spec 3.2 đã gõ tay ở ChessTestData (viết trước, có test từng chiêu); asset phải ra đúng những số đó.
        // User chỉnh số trong Inspector thì test này không đỏ: chỉ so loại chiêu, không so con số.
        [Test]
        public void ProjectCharacters_ClassesAndSkillsMatchSpecTable()
        {
            var data = ServerDataExport.BuildFromProject(out var errors);
            CollectionAssert.IsEmpty(errors);
            var spec = ChessTestData.Data();
            foreach (var (id, chessClass) in Characters)
            {
                var real = data.Characters.Find(c => c.Id == id);
                var expected = spec.Characters.Find(c => c.ChessClass == (int)chessClass);
                Assert.AreEqual((int)chessClass, real.ChessClass, id);
                Assert.AreEqual(Shape(expected), Shape(real), id);
                Assert.AreEqual(expected.Promotion.Class, real.Promotion.Class, id);
            }
        }

        private static string Shape(CharacterData c) =>
            string.Join("\n", c.Skills.Append(c.Ultimate).Append(c.Promotion.Ultimate).Select(k =>
                $"{k.Id} {(ChessTarget)k.Target} {(ChessRange)k.Range} {(ChessArea)k.Area}: "
                + string.Join(", ", k.Effects.Select(e => $"{(ChessEffectKind)e.Kind} {(ChessClass)e.MoveClass} {e.OnAllies} {e.IgnoreBlockers}"))));

        [Test]
        public void ProjectStages_ChapterOneMatchesSpecTable()
        {
            // K Q R B N P theo spec 7.
            var expected = new[] { "KP", "KPP", "KNP", "KPPR", "KNPR", "KPPQ", "KNPPR", "KPQR", "BKPP", "KPPQR" };
            var data = ServerDataExport.BuildFromProject(out _);
            for (var i = 0; i < expected.Length; i++)
            {
                var stage = data.Stages.Find(s => s.Id == $"st_1_{i + 1}");
                var letters = stage.Enemies.Select(e => ".KQRBNP"[data.Characters.Find(c => c.Id == e.CharacterId).ChessClass]).OrderBy(l => l);
                Assert.AreEqual(expected[i], string.Concat(letters), stage.Id);
                Assert.Greater(stage.RecommendedLevel, 0, stage.Id);
            }
        }

        [Test]
        public void ProjectNewGame_StartersCanFillALegalTeam()
        {
            var data = ServerDataExport.BuildFromProject(out _);
            var team = data.NewGame.StarterCharacterIds.Select((id, i) => new ChessPlacement { CharacterId = id, Cell = i, Level = 1 }).ToList();
            Assert.AreEqual(5, team.Count);
            Assert.AreEqual(ChessFormationError.None, ChessRules.CheckFormation(data, team));
        }

        [Test]
        public void ProjectSkills_DescriptionsFillNumbersFromData()
        {
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                GameLanguage.Current = language;
                foreach (var skill in LocalizationTablesTests.Assets(typeof(ChessSkillDefinition)).Cast<ChessSkillDefinition>())
                {
                    Assert.IsNotEmpty(skill.DisplayName, skill.name);
                    StringAssert.DoesNotContain("{", skill.Description, skill.name);
                    StringAssert.DoesNotContain("#", skill.Description, skill.name);
                }
            }

            GameLanguage.Current = Language.Vi;
            var pounce = AssetDatabase.LoadAssetAtPath<ChessSkillDefinition>(ChessDataSetup.SkillPath("final_pounce"));
            StringAssert.Contains($"{pounce.Effects[0].Value}%", pounce.Description);
        }

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        // Chạy lại Setup không được đè số user đã chỉnh trong Inspector.
        [Test]
        public void Setup_RunAgain_KeepsUserNumbers()
        {
            var skillPath = ChessDataSetup.SkillPath("stomp");
            const string characterPath = "Assets/_Project/Characters/Data/new/Characters/char_cha_com.asset";
            const string stagePath = "Assets/_Project/Combat/Data/new/Stages/st_1_1.asset";
            var before = (Int(skillPath, "_cooldown"), Int(characterPath, "_chessHp"), Int(stagePath, "_recommendedLevel"));
            try
            {
                Set(skillPath, "_cooldown", 9);
                Set(characterPath, "_chessHp", 111);
                Set(stagePath, "_recommendedLevel", 17);
                ChessDataSetup.Ensure();
                Assert.AreEqual((9, 111, 17), (Int(skillPath, "_cooldown"), Int(characterPath, "_chessHp"), Int(stagePath, "_recommendedLevel")));
            }
            finally
            {
                Set(skillPath, "_cooldown", before.Item1);
                Set(characterPath, "_chessHp", before.Item2);
                Set(stagePath, "_recommendedLevel", before.Item3);
                AssetDatabase.SaveAssets();
            }
        }

        // Số địch: chỉ điền một lần cho quân chưa có số (Máu 0); số user đã gõ không bao giờ bị đè.
        [Test]
        public void Setup_RunAgain_FillsOnlyEnemiesWithoutNumbers()
        {
            const string stagePath = "Assets/_Project/Combat/Data/new/Stages/st_1_2.asset";
            const string hp0 = "_chessEnemies.Array.data[0].Hp", hp1 = "_chessEnemies.Array.data[1].Hp";
            var before = (Int(stagePath, hp0), Int(stagePath, hp1));
            try
            {
                Assert.Greater(before.Item1, 0, "màn mẫu đã có số khởi đầu");
                Set(stagePath, hp0, 4321);
                Set(stagePath, hp1, 0);
                ChessDataSetup.Ensure();
                Assert.AreEqual(4321, Int(stagePath, hp0), "số user gõ giữ nguyên");
                Assert.Greater(Int(stagePath, hp1), 0, "quân chưa có số được điền số khởi đầu");
                Set(stagePath, hp1, 777);
                ChessDataSetup.Ensure();
                Assert.AreEqual(777, Int(stagePath, hp1), "chạy lần hai không đè");
            }
            finally
            {
                Set(stagePath, hp0, before.Item1);
                Set(stagePath, hp1, before.Item2);
                AssetDatabase.SaveAssets();
            }
        }

        private static int Int(string path, string field) => new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(path)).FindProperty(field).intValue;

        private static void Set(string path, string field, int value) =>
            TestData.Edit(AssetDatabase.LoadAssetAtPath<ScriptableObject>(path), so => so.FindProperty(field).intValue = value);
    }
}
