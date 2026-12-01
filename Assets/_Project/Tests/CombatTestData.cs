using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Số khởi điểm của CombatConfig lấy từ field initializer, đúng bảng spec 3.4; edit chỉ ghi đè cái test cần.
    internal static class CombatTestData
    {
        public static CombatConfig Config(Action<SerializedObject> edit = null)
        {
            var config = ScriptableObject.CreateInstance<CombatConfig>();
            TestData.Edit(config, so =>
            {
                so.FindProperty("_stages").objectReferenceValue = Catalog(Stage("st_a", new[] { Enemy() }));
                edit?.Invoke(so);
            });
            return config;
        }

        public static SkillDefinition Skill(SkillKind kind, SkillTarget target = SkillTarget.SingleEnemy,
            SkillEffect effect = SkillEffect.Damage, float power = 1f, int cooldown = 0, int energy = 0)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            TestData.Edit(skill, so =>
            {
                so.FindProperty("_kind").enumValueIndex = (int)kind;
                so.FindProperty("_target").enumValueIndex = (int)target;
                so.FindProperty("_effect").enumValueIndex = (int)effect;
                so.FindProperty("_power").floatValue = power;
                so.FindProperty("_cooldown").intValue = cooldown;
                so.FindProperty("_energyCost").intValue = energy;
            });
            return skill;
        }

        public static EnemyDefinition Enemy(string name = "e", int hp = 100, int attack = 10, int defense = 0, int speed = 50,
            SkillDefinition skill = null, bool boss = false)
        {
            var enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
            TestData.Edit(enemy, so =>
            {
                so.FindProperty("_displayName").stringValue = name;
                var stats = so.FindProperty("_stats");
                stats.FindPropertyRelative("HP").intValue = hp;
                stats.FindPropertyRelative("Attack").intValue = attack;
                stats.FindPropertyRelative("Defense").intValue = defense;
                stats.FindPropertyRelative("Speed").intValue = speed;
                so.FindProperty("_basicAttack").objectReferenceValue = Skill(SkillKind.Basic);
                so.FindProperty("_skill").objectReferenceValue = skill;
                so.FindProperty("_isBoss").boolValue = boss;
            });
            return enemy;
        }

        // Nhân vật hợp lệ cả Validate() lẫn CombatSkillRules. Skill mặc định: Damage SingleEnemy hệ số 2, hồi chiêu 3;
        // ultimate mặc định: Damage AllEnemies hệ số 3, năng lượng 100.
        public static CharacterDefinition Hero(string id, CharacterClass cls = CharacterClass.Fighter, int hp = 1000,
            int attack = 100, int defense = 0, int speed = 100, SkillDefinition skill = null, SkillDefinition ultimate = null)
        {
            var hero = TestData.Character(id);
            TestData.Edit(hero, so =>
            {
                so.FindProperty("_displayName").stringValue = id;
                so.FindProperty("_class").enumValueIndex = (int)cls;
                var stats = so.FindProperty("_combatStats");
                stats.FindPropertyRelative("HP").intValue = hp;
                stats.FindPropertyRelative("Attack").intValue = attack;
                stats.FindPropertyRelative("Defense").intValue = defense;
                stats.FindPropertyRelative("Speed").intValue = speed;
                so.FindProperty("_basicAttack").objectReferenceValue = Skill(SkillKind.Basic);
                so.FindProperty("_skill").objectReferenceValue = skill ?? Skill(SkillKind.Skill, power: 2f, cooldown: 3);
                so.FindProperty("_ultimate").objectReferenceValue =
                    ultimate ?? Skill(SkillKind.Ultimate, SkillTarget.AllEnemies, power: 3f, energy: 100);
            });
            return hero;
        }

        public static BattleSession Battle(IReadOnlyList<CharacterDefinition> team, StageDefinition stage,
            CombatConfig config = null, System.Random random = null, Func<CharacterDefinition, CombatStats> statsOf = null) =>
            new BattleSession(team, stage, config ?? Config(), random ?? new ScriptedRandom(), statsOf);

        // Mọi test tạo CombatService qua đây, để task thể lực và tiến độ đổi chữ ký ở một chỗ.
        public static CombatService Service(CombatConfig config = null, Roster roster = null, Func<bool> persist = null,
            StaminaService stamina = null, StageProgressService progress = null, StarService stars = null,
            IGameServer server = null, CommandGate gate = null, Func<ServerState, bool> apply = null,
            CharacterLevelService levels = null, PlayerLevelService playerLevel = null, LevelConfig levelConfig = null, StarConfig starConfig = null)
        {
            config ??= Config();
            persist ??= () => true;
            // Không truyền server: lệnh nào gửi đi thì thất bại (server trống chưa đăng nhập); ca không gửi lệnh vẫn chạy.
            server ??= new LocalGameServer();
            gate ??= new CommandGate(_ => new System.Threading.Tasks.TaskCompletionSource<bool>().Task);
            apply ??= _ => true;
            var save = new PlayerSave();
            stamina ??= new StaminaService(save, config, () => DateTime.UtcNow);
            progress ??= new StageProgressService(save, new Wallet(save), config.Stages, stamina, server, gate, apply);
            roster ??= new Roster(new PlayerSave(), TestData.Catalog());
            // Mặc định: catalog rỗng nên không nhân vật nào được cộng sao, chỉ số trận bằng chỉ số SO.
            stars ??= ServerRig.IdleStars(new PlayerSave(), roster, TestData.Catalog(), ScriptableObject.CreateInstance<StarConfig>());
            // Mặc định: save riêng, catalog rỗng nên mọi nhân vật là cấp 1 và chỉ số trận bằng chỉ số SO.
            levelConfig ??= ScriptableObject.CreateInstance<LevelConfig>();
            starConfig ??= ScriptableObject.CreateInstance<StarConfig>();
            var levelSave = new PlayerSave();
            playerLevel ??= new PlayerLevelService(levelSave, new Wallet(levelSave), levelConfig, () => true);
            levels ??= new CharacterLevelService(levelSave, roster, new Wallet(levelSave), TestData.Catalog(), levelConfig, playerLevel, () => true);
            return new CombatService(config, roster, stars, levels, playerLevel, levelConfig, starConfig, stamina, progress,
                new ScriptedRandom(), persist, server, gate, apply);
        }

        // Đánh tới Won bằng đòn thường (quái trong test có 1 HP, nhân vật nhanh hơn).
        public static void PlayToWin(BattleSession session)
        {
            for (var i = 0; i < 200 && (session.State == BattleState.PlayerTurn || session.State == BattleState.EnemyTurn); i++)
            {
                if (session.State == BattleState.PlayerTurn)
                    session.PlayerAct(BattleActionKind.Basic, session.DefaultTarget(BattleActionKind.Basic));
                else
                    session.EnemyAct();
            }

            NUnit.Framework.Assert.AreEqual(BattleState.Won, session.State, "PlayToWin needs weak enemies");
        }

        // Vào trận bằng đường thật (EnterStage, có trả thể lực) rồi thắng: dựng được trận EntryPaid dù ở assembly khác.
        public static BattleSession PaidWin(CombatService service, string stageId)
        {
            var entered = service.EnterStageAsync(stageId).Sync();
            NUnit.Framework.Assert.AreEqual(EnterStageStatus.Entered, entered.Status, $"stage '{stageId}'");
            PlayToWin(entered.Session);
            return entered.Session;
        }

        // Màn Battle: thể lực 10, lần đầu 30 Material + 150 Gem, đánh lại 30 Material + 30 Gem.
        public static StageDefinition Stage(string id, params EnemyDefinition[][] waves)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            TestData.Edit(stage, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_displayName").stringValue = id;
                so.FindProperty("_kind").enumValueIndex = (int)StageKind.Battle;
                so.FindProperty("_staminaCost").intValue = 10;
                var array = so.FindProperty("_waves");
                array.arraySize = waves.Length;
                for (var i = 0; i < waves.Length; i++)
                {
                    var enemies = array.GetArrayElementAtIndex(i).FindPropertyRelative("_enemies");
                    enemies.arraySize = waves[i].Length;
                    for (var j = 0; j < waves[i].Length; j++)
                        enemies.GetArrayElementAtIndex(j).objectReferenceValue = waves[i][j];
                }

                SetRewards(so.FindProperty("_firstClearReward"),
                    new CurrencyAmount(CurrencyType.Material, 30), new CurrencyAmount(CurrencyType.Gem, 150));
                SetRewards(so.FindProperty("_repeatReward"),
                    new CurrencyAmount(CurrencyType.Material, 30), new CurrencyAmount(CurrencyType.Gem, 30));
            });
            return stage;
        }

        public static StageDefinition Story(string id)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            TestData.Edit(stage, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_displayName").stringValue = id;
                so.FindProperty("_kind").enumValueIndex = (int)StageKind.Story;
            });
            return stage;
        }

        public static StageCatalog Catalog(params StageDefinition[] stages)
        {
            var catalog = ScriptableObject.CreateInstance<StageCatalog>();
            TestData.Edit(catalog, so =>
            {
                var array = so.FindProperty("_items");
                array.arraySize = stages.Length;
                for (var i = 0; i < stages.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
            });
            return catalog;
        }

        public static StageDefinition Boss(StageDefinition stage)
        {
            TestData.Edit(stage, so => so.FindProperty("_isBoss").boolValue = true);
            return stage;
        }

        public static ChapterDefinition Chapter(string id, int part, int number, params StageDefinition[] stages)
        {
            var chapter = ScriptableObject.CreateInstance<ChapterDefinition>();
            TestData.Edit(chapter, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_part").intValue = part;
                so.FindProperty("_number").intValue = number;
                so.FindProperty("_title").stringValue = id;
                so.FindProperty("_titleEn").stringValue = id;
                var array = so.FindProperty("_stages");
                array.arraySize = stages.Length;
                for (var i = 0; i < stages.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = stages[i];
            });
            return chapter;
        }

        public static ChapterCatalog Chapters(params ChapterDefinition[] chapters)
        {
            var catalog = ScriptableObject.CreateInstance<ChapterCatalog>();
            TestData.Edit(catalog, so =>
            {
                var array = so.FindProperty("_items");
                array.arraySize = chapters.Length;
                for (var i = 0; i < chapters.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = chapters[i];
            });
            return catalog;
        }

        // Config có đúng các chapter này; StageCatalog = hợp của chúng (hợp lệ), trừ khi stages truyền riêng.
        public static CombatConfig ConfigWith(ChapterDefinition[] chapters, StageDefinition[] stages = null)
        {
            stages ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(chapters, c => c.Stages));
            return Config(so =>
            {
                so.FindProperty("_stages").objectReferenceValue = Catalog(stages);
                so.FindProperty("_chapters").objectReferenceValue = Chapters(chapters);
            });
        }

        public static void SetRewards(SerializedProperty array, params CurrencyAmount[] lines)
        {
            array.arraySize = lines.Length;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = array.GetArrayElementAtIndex(i);
                line.FindPropertyRelative("Type").enumValueIndex = (int)lines[i].Type;
                line.FindPropertyRelative("Amount").longValue = lines[i].Amount;
            }
        }
    }
}
