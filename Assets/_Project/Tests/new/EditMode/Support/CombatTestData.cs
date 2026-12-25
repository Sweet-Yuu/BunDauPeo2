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
                so.FindProperty("_stages").objectReferenceValue = Catalog(Stage("st_a"));
                edit?.Invoke(so);
            });
            return config;
        }

        // Nhân vật có tên bằng id, chỉ số cờ gốc tuỳ test.
        public static CharacterDefinition Hero(string id, int hp = 1000, int attack = 100)
        {
            var hero = TestData.Character(id, hp: hp, attack: attack);
            TestData.Label(hero, id);
            return hero;
        }

        // Mọi test tạo CombatService qua đây, để task thể lực và tiến độ đổi chữ ký ở một chỗ.
        public static CombatService Service(CombatConfig config = null, Func<bool> persist = null,
            StaminaService stamina = null, StageProgressService progress = null, StarService stars = null,
            IGameServer server = null, CommandGate gate = null, Func<ServerState, bool> apply = null,
            PlayerLevelService playerLevel = null, GameData data = null)
        {
            config ??= Config();
            persist ??= () => true;
            // Không truyền server: lệnh nào gửi đi thì thất bại (server trống chưa đăng nhập); ca không gửi lệnh vẫn chạy.
            server ??= new LocalGameServer();
            gate ??= new CommandGate(_ => new System.Threading.Tasks.TaskCompletionSource<bool>().Task);
            apply ??= _ => true;
            var save = new PlayerSave();
            stamina ??= new StaminaService(save, config, () => DateTime.UtcNow);
            progress ??= new StageProgressService(save, config.Stages, stamina, server, gate, apply);
            // Mặc định: catalog rỗng nên không nhân vật nào được cộng sao.
            stars ??= ServerRig.IdleStars(new PlayerSave(), new Roster(new PlayerSave(), TestData.Catalog()), TestData.Catalog(), ScriptableObject.CreateInstance<StarConfig>());
            playerLevel ??= new PlayerLevelService(new PlayerSave(), ScriptableObject.CreateInstance<LevelConfig>(), () => true);
            return new CombatService(config, stars, playerLevel, stamina, progress, persist, server, gate, apply, data ?? ChessTestData.Data());
        }

        // Hai bên đều do máy cầm; đội của test đủ khoẻ để luôn thắng.
        public static void PlayToWin(ChessBattle battle)
        {
            while (!battle.IsOver)
            {
                if (battle.IsPlayerTurn) battle.Play(ChessAi.Choose(battle.Data, battle.State, (int)ChessAiLevel.Normal));
                else battle.PlayEnemy();
            }

            NUnit.Framework.Assert.AreEqual((int)ChessResult.Won, battle.State.Result, "PlayToWin needs a strong team");
        }

        // Màn Battle: thể lực 10, cố định 30 Coin + 30 Gem mỗi lần thắng, một lần thêm 30 Coin + 150 Gem ở lần đầu.
        public static StageDefinition Stage(string id)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            TestData.Label(stage, id);
            TestData.Edit(stage, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_kind").enumValueIndex = (int)StageKind.Battle;
                so.FindProperty("_staminaCost").intValue = 10;
                SetRewards(so.FindProperty("_firstClearReward"),
                    new CurrencyAmount(CurrencyType.Coin, 30), new CurrencyAmount(CurrencyType.Gem, 150));
                SetRewards(so.FindProperty("_repeatReward"),
                    new CurrencyAmount(CurrencyType.Coin, 30), new CurrencyAmount(CurrencyType.Gem, 30));
            });
            return stage;
        }

        public static StageDefinition Story(string id)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            TestData.Label(stage, id);
            TestData.Edit(stage, so =>
            {
                so.FindProperty("_id").stringValue = id;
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
            TestData.Label(chapter, id, "title");
            TestData.Edit(chapter, so =>
            {
                so.FindProperty("_id").stringValue = id;
                so.FindProperty("_part").intValue = part;
                so.FindProperty("_number").intValue = number;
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
