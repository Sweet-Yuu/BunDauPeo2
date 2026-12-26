using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class ServerStateTests
    {
        static ServerState Filled() => new ServerState
        {
            Version = 2,
            Revision = 7,
            Gem = 123,
            OwnedCharacterIds = new List<string> { "a", "b" },
            StarUps = new List<StarUpEntry> { new StarUpEntry { CharacterId = "a", Count = 2 } },
            GachaPity = new List<PityEntry> { new PityEntry { BannerId = "x", Pulls = 9 } },
            GachaHistory = new List<GachaHistoryEntry>
            {
                new GachaHistoryEntry { Utc = 1, BannerId = "x", Count = 2, CharacterIds = new[] { "a", "b" } },
            },
            Stamina = new StaminaState { Current = 40, AnchorUtcTicks = 99 },
            ClearedStages = new List<string> { "s1" },
            Missions = new MissionState
            {
                DailyDay = 740_000, DailyWins = 3, DailyPulls = 2, DailyClaimed = { "d1" },
                FreePullDay = 740_000, NewbieClaimed = { "n1" },
            },
            PendingTicket = "t",
            PendingStageId = "s2",
            ActiveSessionId = "sess",
            LastRequestId = "r",
            LastResultJson = "{}",
            ClaimedGiftIds = new List<string> { "g1" },
            StageStars = new List<StageStar> { new StageStar { Id = "s1", Stars = 2 } },
            Coin = 77,
            Items = new List<ItemCount> { new ItemCount("item_frag_a", 5) },
            PlayerExp = 12,
            CharacterLevels = new List<CharacterLevelEntry> { new CharacterLevelEntry { CharacterId = "a", Level = 3, Exp = 8, Ascension = 1 } },
            RewardMails = new List<RewardMail>
            {
                new RewardMail { Id = "m1", SourceKey = "mail.source.stage", SourceArg = "1-1", CreatedUtcTicks = 5, Items = new List<ItemCount> { new ItemCount("item_x", 2) }, Coin = 9, Dishes = { new ItemCount("dish_x", 2) } },
            },
            RestaurantCoinAnchorUtcTicks = 6,
            FurnitureBought = new List<ItemCount> { new ItemCount("plant", 2) },
            PendingBattle = { Seed = 4_000_000_000, Team = { new ChessPlacement { CharacterId = "a", Cell = 3, Level = 2, StarUps = 1 } }, DataMark = "m" },
            LastResultCode = 4,
            RecentRequestIds = { "q" },
            Cafe = CafeTestData.SampleCafe(),
            TutorialsDone = { "intro" },
        };

        [Test]
        public void Defaults_MatchSpec()
        {
            var s = new ServerState();
            Assert.AreEqual(2, s.Version);
            Assert.AreEqual(ServerState.CurrentVersion, s.Version);
            Assert.AreEqual(0, s.Revision);
            Assert.AreEqual(0, s.Gem);
            Assert.AreEqual("", s.PendingTicket);
            Assert.AreEqual("", s.PendingStageId);
            Assert.AreEqual("", s.ActiveSessionId);
            Assert.AreEqual("", s.LastRequestId);
            Assert.AreEqual("", s.LastResultJson);
            Assert.IsNotNull(s.Stamina);
            // Mọi field List phải khác null, rỗng (thêm field List mới thì ca này tự bắt).
            foreach (var f in typeof(ServerState).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!f.FieldType.IsGenericType || f.FieldType.GetGenericTypeDefinition() != typeof(List<>)) continue;
                var list = (IList)f.GetValue(s);
                Assert.IsNotNull(list, f.Name);
                Assert.AreEqual(0, list.Count, f.Name);
            }
        }

        [Test]
        public void Defaults_HaveEmptyMissions()
        {
            var m = new ServerState().Missions;
            Assert.IsNotNull(m);
            Assert.AreEqual(0, m.DailyDay);
            Assert.AreEqual(0, m.FreePullDay);
            Assert.AreEqual(0, m.DailyClaimed.Count);
            Assert.AreEqual(0, m.NewbieClaimed.Count);
        }

        [Test]
        public void JsonUtility_RoundTrip_KeepsMissionDays()
        {
            var orig = Filled();
            var back = JsonUtility.FromJson<ServerState>(JsonUtility.ToJson(orig));
            Assert.AreEqual(740_000, back.Missions.DailyDay);
            Assert.AreEqual(740_000, back.Missions.FreePullDay);
            CollectionAssert.AreEqual(new[] { "d1" }, back.Missions.DailyClaimed);
            CollectionAssert.AreEqual(new[] { "n1" }, back.Missions.NewbieClaimed);
        }

        [Test]
        public void Clone_IsDeep_ForEveryListField()
        {
            var orig = Filled();
            var clone = orig.Clone();
            Assert.AreEqual(JsonUtility.ToJson(orig), JsonUtility.ToJson(clone));

            var checkedFields = 0;
            foreach (var f in typeof(ServerState).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                var isList = f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(List<>);
                if (!isList && f.FieldType != typeof(StaminaState)) continue;
                Assert.IsFalse(ReferenceEquals(f.GetValue(orig), f.GetValue(clone)), f.Name + " dùng chung tham chiếu");
                checkedFields++;
            }
            Assert.AreEqual(14, checkedFields, "đổi số field List/StaminaState thì cập nhật Clone và số này");
            Assert.IsFalse(ReferenceEquals(orig.Missions, clone.Missions));
            Assert.IsFalse(ReferenceEquals(orig.Missions.DailyClaimed, clone.Missions.DailyClaimed));
            Assert.IsFalse(ReferenceEquals(orig.Missions.NewbieClaimed, clone.Missions.NewbieClaimed));

            // Mảng trong mục lịch sử cũng phải là bản riêng.
            clone.GachaHistory[0].CharacterIds[0] = "changed";
            Assert.AreEqual("a", orig.GachaHistory[0].CharacterIds[0]);

            // Trận đang chờ: đội là bản riêng tới từng quân.
            clone.PendingBattle.Team[0].Cell = 9;
            clone.PendingBattle.Team.Clear();
            Assert.AreEqual(3, orig.PendingBattle.Team[0].Cell);

            // Thư thưởng: mỗi thư và danh sách Item trong thư cũng là bản riêng.
            Assert.IsFalse(ReferenceEquals(orig.RewardMails[0], clone.RewardMails[0]));
            clone.RewardMails[0].Items.Add(new ItemCount("item_y", 1));
            Assert.AreEqual(1, orig.RewardMails[0].Items.Count);
            clone.RewardMails[0].Dishes.Clear();
            Assert.AreEqual(1, orig.RewardMails[0].Dishes.Count);

            // Quán: sửa mọi thứ trên bản sao, bản gốc giữ nguyên mẫu.
            clone.Cafe.Buildings[0].Stored = 99;
            clone.Cafe.CookSlots[0].Count = 99;
            clone.Cafe.Counter.Clear();
            clone.Cafe.Guests[0].QuestsDone = 99;
            clone.Cafe.Guests.Clear();
            clone.Cafe.FishUsed = 99;
            Assert.AreEqual(CafeTestData.SampleCafeJson, JsonUtility.ToJson(orig.Cafe));
        }

        [Test]
        public void JsonUtility_RoundTrip_KeepsLongAndLists()
        {
            var orig = Filled();
            orig.Gem = 9_000_000_000;
            orig.Stamina.AnchorUtcTicks = 638_700_000_000_000_000;
            var back = JsonUtility.FromJson<ServerState>(JsonUtility.ToJson(orig));
            Assert.AreEqual(9_000_000_000, back.Gem);
            Assert.AreEqual(638_700_000_000_000_000, back.Stamina.AnchorUtcTicks);
            CollectionAssert.AreEqual(orig.OwnedCharacterIds, back.OwnedCharacterIds);
            Assert.AreEqual(JsonUtility.ToJson(orig), JsonUtility.ToJson(back));
        }

        // Chuỗi này cũng nằm ở ServerModule/BunDauPeoServer.Tests (ServerStateJsonSample): đổi một nơi phải đổi cả hai.
        [Test]
        public void Json_Shape_MatchesNewtonsoftSample()
        {
            var state = new ServerState
            {
                Revision = 2,
                Gem = 9_000_000_000,
                OwnedCharacterIds = { "a" },
                StarUps = { new StarUpEntry { CharacterId = "a", Count = 1 } },
                GachaPity = { new PityEntry { BannerId = "b", Pulls = 4 } },
                GachaHistory = { new GachaHistoryEntry { Utc = 5, BannerId = "b", Count = 1, CharacterIds = new[] { "a" } } },
                Stamina = new StaminaState { Current = 40, AnchorUtcTicks = 638_700_000_000_000_123 },
                ClearedStages = { "s1" },
                Missions = { DailyDay = 740_000, DailyWins = 2, DailyPulls = 1, DailyClaimed = { "d" }, FreePullDay = 739_999, NewbieClaimed = { "n" } },
                PendingTicket = "t",
                PendingStageId = "s2",
                ActiveSessionId = "sess",
                LastRequestId = "r",
                LastResultJson = "{}",
                ClaimedGiftIds = { "g" },
                StageStars = { new StageStar { Id = "s1", Stars = 2 } },
                Coin = 500,
                Items = { new ItemCount("item_frag_a", 3) },
                PlayerExp = 7,
                CharacterLevels = { new CharacterLevelEntry { CharacterId = "a", Level = 2, Exp = 3, Ascension = 1 } },
                RewardMails = { new RewardMail { Id = "m", SourceKey = "k", SourceArg = "1-1", CreatedUtcTicks = 9, Items = { new ItemCount("item_b", 3) }, Coin = 462, Dishes = { new ItemCount("dish_a", 6) } } },
                RestaurantCoinAnchorUtcTicks = 11,
                FurnitureBought = { new ItemCount("plant", 2) },
                PendingBattle = { Seed = 4_000_000_000, Team = { new ChessPlacement { CharacterId = "a", Cell = 3, Level = 2, StarUps = 1 } }, DataMark = "m" },
                LastResultCode = 4,
                RecentRequestIds = { "q" },
                Cafe = CafeTestData.SampleCafe(),
                TutorialsDone = { "intro" },
            };
            const string expected =
                "{\"Version\":2,\"Revision\":2,\"Gem\":9000000000,\"OwnedCharacterIds\":[\"a\"],"
                + "\"StarUps\":[{\"CharacterId\":\"a\",\"Count\":1}],"
                + "\"GachaPity\":[{\"BannerId\":\"b\",\"Pulls\":4}],"
                + "\"GachaHistory\":[{\"Utc\":5,\"BannerId\":\"b\",\"Count\":1,\"CharacterIds\":[\"a\"]}],"
                + "\"Stamina\":{\"Current\":40,\"AnchorUtcTicks\":638700000000000123},\"ClearedStages\":[\"s1\"],"
                + "\"Missions\":{\"DailyDay\":740000,\"DailyWins\":2,\"DailyPulls\":1,\"DailyClaimed\":[\"d\"],\"FreePullDay\":739999,\"NewbieClaimed\":[\"n\"]},"
                + "\"PendingTicket\":\"t\",\"PendingStageId\":\"s2\",\"ActiveSessionId\":\"sess\",\"LastRequestId\":\"r\",\"LastResultJson\":\"{}\",\"ClaimedGiftIds\":[\"g\"],"
                + "\"StageStars\":[{\"Id\":\"s1\",\"Stars\":2}],\"Coin\":500,\"Items\":[{\"Id\":\"item_frag_a\",\"Count\":3}],\"PlayerExp\":7,"
                + "\"CharacterLevels\":[{\"CharacterId\":\"a\",\"Level\":2,\"Exp\":3,\"Ascension\":1}],"
                + "\"RewardMails\":[{\"Id\":\"m\",\"SourceKey\":\"k\",\"SourceArg\":\"1-1\",\"CreatedUtcTicks\":9,\"Items\":[{\"Id\":\"item_b\",\"Count\":3}],\"Coin\":462,\"Dishes\":[{\"Id\":\"dish_a\",\"Count\":6}]}],"
                + "\"RestaurantCoinAnchorUtcTicks\":11,\"FurnitureBought\":[{\"Id\":\"plant\",\"Count\":2}],"
                + "\"PendingBattle\":{\"Seed\":4000000000,\"Team\":[{\"CharacterId\":\"a\",\"Cell\":3,\"Level\":2,\"StarUps\":1}],\"DataMark\":\"m\"},\"LastResultCode\":4,\"RecentRequestIds\":[\"q\"],\"Cafe\":" + CafeTestData.SampleCafeJson + ",\"TutorialsDone\":[\"intro\"]}";
            Assert.AreEqual(expected, JsonUtility.ToJson(state));
        }

        [Test]
        public void Phase3State_DefaultsClaimedGiftIdsEmpty()
        {
            const string phase3 = "{\"Version\":1,\"Revision\":4,\"Gem\":50,\"OwnedCharacterIds\":[\"a\"],\"ClearedStages\":[\"s1\"],\"LastRequestId\":\"r\"}";
            var s = JsonUtility.FromJson<ServerState>(phase3);
            Assert.IsNotNull(s.ClaimedGiftIds);
            Assert.AreEqual(0, s.ClaimedGiftIds.Count);
            Assert.AreEqual(0, s.FurnitureBought.Count);
            Assert.AreEqual(50, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages);
            Assert.AreEqual("r", s.LastRequestId);
            var fresh = ServerState.NewGame(new GameData { Stamina = new StaminaData(), NewGame = new NewGameData() });
            Assert.AreEqual(0, fresh.ClaimedGiftIds.Count);
        }

        // State trên server trước Combat 2 (chưa có StageStars) mở ra rỗng; màn đã qua vẫn còn.
        [Test]
        public void OldState_WithoutStageStars_DefaultsEmpty()
        {
            const string old = "{\"Version\":1,\"Revision\":4,\"Gem\":50,\"ClearedStages\":[\"s1\"],\"ClaimedGiftIds\":[\"g\"]}";
            var s = JsonUtility.FromJson<ServerState>(old);
            Assert.IsNotNull(s.StageStars);
            Assert.IsEmpty(s.StageStars);
            CollectionAssert.AreEqual(new[] { "s1" }, s.ClearedStages);
        }

        // State trước trận cờ: chưa có PendingBattle, LastResultCode, RecentRequestIds.
        [Test]
        public void OldState_WithoutChessFields_DefaultsEmpty()
        {
            var s = JsonUtility.FromJson<ServerState>("{\"Version\":2,\"Revision\":4,\"PendingTicket\":\"t\",\"LastRequestId\":\"r\"}");
            Assert.AreEqual((0u, 0, 0, 0), (s.PendingBattle.Seed, s.PendingBattle.Team.Count, s.LastResultCode, s.RecentRequestIds.Count));
            Assert.AreEqual("r", s.LastRequestId);
        }

        // State trước Quán: chưa có Cafe, thư chưa có Coin và Dishes.
        [Test]
        public void OldState_WithoutCafe_LoadsEmpty()
        {
            var s = JsonUtility.FromJson<ServerState>("{\"Version\":2,\"Coin\":8,\"RewardMails\":[{\"Id\":\"m\",\"Items\":[{\"Id\":\"item_a\",\"Count\":2}]}],\"RecentRequestIds\":[\"q\"]}");
            Assert.AreEqual((8L, 1, 0L, 0), (s.Coin, s.RewardMails[0].Items.Count, s.RewardMails[0].Coin, s.RewardMails[0].Dishes.Count));
            Assert.AreEqual(JsonUtility.ToJson(new CafeState()), JsonUtility.ToJson(s.Cafe));
            Assert.AreEqual(JsonUtility.ToJson(s), JsonUtility.ToJson(s.Clone()));
        }

        // Tài khoản chơi lâu, 30 ngày không nhận thư món thừa. In số ra để ghi sổ đo; trần 64 KB là mức tự đặt.
        [Test]
        public void LargestState_30UnclaimedMails_Under64KB()
        {
            string Id(int i) => i.ToString("x32");
            var s = Filled();
            s.LastResultJson = new string('x', 2_000);
            for (var i = 0; i < 40; i++)
            {
                var id = "character_long_name_" + i;
                s.OwnedCharacterIds.Add(id);
                s.StarUps.Add(new StarUpEntry { CharacterId = id, Count = 5 });
                s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = id, Level = 20 });
                s.Items.Add(new ItemCount("item_frag_" + id, 999_999));
                s.Items.Add(new ItemCount("item_other_" + i, 999_999));
                s.FurnitureBought.Add(new ItemCount("furniture_long_name_" + i, 99));
                s.ClearedStages.Add("stage_long_name_" + i);
                s.ClaimedGiftIds.Add("gift_long_name_" + i);
            }

            for (var i = 0; i < 100; i++) s.GachaHistory.Add(new GachaHistoryEntry { Utc = 638_700_000_000_000_000, BannerId = "banner_standard", Count = 1, CharacterIds = new[] { "character_long_name_" + i } });
            for (var i = 0; i < CommandRunner.RememberedRequests; i++) s.RecentRequestIds.Add(Id(i));
            for (var i = 0; i < 4; i++) s.Cafe.Buildings.Add(new BuildingState { Id = "building_long_name_" + i, Level = 3, AnchorUtcTicks = 638_700_000_000_000_000, Stored = 40 });
            for (var i = 0; i < 6; i++) s.Cafe.Counter.Add(new ItemCount("dish_long_name_" + i, 80));
            var before = JsonUtility.ToJson(s).Length;
            for (var i = 0; i < 30; i++)
                s.RewardMails.Add(new RewardMail { Id = Id(i), SourceKey = CafeRules.MailSourceLeftover, CreatedUtcTicks = 638_700_000_000_000_000, Coin = 9_999, Dishes = new List<ItemCount>(s.Cafe.Counter.GetRange(0, 3)) });
            var after = JsonUtility.ToJson(s).Length;
            TestContext.WriteLine($"state {before} B, with 30 leftover mails {after} B, {(after - before) / 30} B per mail");
            Assert.Less(after, 64 * 1024);
        }

        [Test]
        public void NewGame_Version2_StartingCoinAndItems()
        {
            var data = new GameData
            {
                Stamina = new StaminaData { Max = 100 },
                NewGame = new NewGameData { StartingCoin = 500, StartingItems = new List<ItemCount> { new ItemCount("item_a", 3) } },
            };
            var s = ServerState.NewGame(data);
            Assert.AreEqual(2, s.Version);
            Assert.AreEqual(500, s.Coin);
            CollectionAssert.AreEqual(new[] { new ItemCount("item_a", 3) }, s.Items);
            Assert.AreEqual(0, s.PlayerExp);
            Assert.IsEmpty(s.RewardMails);
            // Danh sách Item của state là bản riêng.
            s.Items.Add(new ItemCount("item_b", 1));
            Assert.AreEqual(1, data.NewGame.StartingItems.Count);
        }

        [Test]
        public void NewGame_FromData()
        {
            var data = new GameData
            {
                Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
                NewGame = new NewGameData { StartingGem = 1500, StarterCharacterIds = new List<string> { "s1", "s2" } },
            };
            var s = ServerState.NewGame(data);
            Assert.AreEqual(1500, s.Gem);
            CollectionAssert.AreEqual(new[] { "s1", "s2" }, s.OwnedCharacterIds);
            Assert.AreEqual(100, s.Stamina.Current);
            Assert.AreEqual(0, s.Stamina.AnchorUtcTicks);
            Assert.AreEqual(0, s.Revision);
            // Danh sách starter của state phải là bản riêng, không dùng chung với GameData.
            s.OwnedCharacterIds.Add("x");
            Assert.AreEqual(2, data.NewGame.StarterCharacterIds.Count);
        }
    }
}
