using System.Linq;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class ServerStateApplierTests
    {
        // Bảng "server giữ" của spec con 4.3 và spec Item 8.1: mọi field của ServerState chảy sang PlayerSave.
        private static readonly string[] ServerHeld =
            { "Gem", "OwnedCharacterIds", "Items", "StarUps", "GachaPity", "GachaHistory", "Stamina", "ClearedStages", "StageStars",
              "Coin", "PlayerExp", "CharacterLevels", "RewardMails", "FurnitureBought" };

        private static ServerState Sample() => new ServerState
        {
            Gem = 321,
            Coin = 654,
            PlayerExp = 130,
            CharacterLevels = new List<CharacterLevelEntry> { new() { CharacterId = "a", Level = 3 } },
            RewardMails = new List<RewardMail> { new() { Id = "m1", Items = new List<ItemCount> { new ItemCount("item_farm", 2) } } },
            OwnedCharacterIds = new List<string> { "a", "b" },
            Items = new List<ItemCount> { new ItemCount("item_frag_a", 4), new ItemCount("item_unknown", 9) },
            StarUps = new List<StarUpEntry> { new() { CharacterId = "a", Count = 2 } },
            GachaPity = new List<PityEntry> { new() { BannerId = "b1", Pulls = 9 } },
            GachaHistory = new List<GachaHistoryEntry> { new() { Utc = 638_000_000_000_000_000L, BannerId = "b1", Count = 1, CharacterIds = new[] { "a" } } },
            Stamina = new StaminaState { Current = 40, AnchorUtcTicks = 777 },
            ClearedStages = new List<string> { "s1" },
            StageStars = new List<StageStar> { new() { Id = "s1", Stars = 2 } },
            FurnitureBought = new List<ItemCount> { new ItemCount("plant", 2) },
        };

        [Test]
        public void Apply_CopiesEveryServerField()
        {
            var state = Sample();
            foreach (var name in ServerHeld)
            {
                var value = typeof(ServerState).GetField(name).GetValue(state);
                Assert.IsNotNull(value, name);
                var empty = value is System.Collections.ICollection c ? c.Count == 0 : value is long l && l == 0;
                Assert.IsFalse(empty, $"sample must fill {name}, or this test proves nothing");
            }

            var save = new PlayerSave();
            save.Balances.Add(new CurrencyAmount(CurrencyType.Gem, 1));
            save.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 50));
            save.OwnedCharacterIds.Add("old");

            ServerStateApplier.Apply(save, state);

            Assert.AreEqual(1, save.Balances.FindAll(b => b.Type == CurrencyType.Gem).Count, "the old Gem entry is replaced, not added to");
            Assert.AreEqual(321, new Wallet(save).Get(CurrencyType.Gem));
            Assert.AreEqual(654, new Wallet(save).Get(CurrencyType.Coin), "the server copy replaces the old Coin");
            // Đi vòng về state: nếu thiếu field nào thì JSON lệch.
            Assert.AreEqual(JsonUtility.ToJson(state), JsonUtility.ToJson(ServerStateApplier.FromSave(save)));
        }

        [Test]
        public void Apply_CopiesListsAndMails_NotSharedWithTheState()
        {
            var state = Sample();
            var save = new PlayerSave();
            ServerStateApplier.Apply(save, state);

            state.Items.Clear();
            state.RewardMails[0].Items.Clear();

            Assert.AreEqual(2, save.Items.Count);
            Assert.AreEqual(1, save.RewardMails[0].Items.Count);
        }

        // Bản đệm đợt 1 ghi giây Unix; GachaViewText đọc ticks, nên FromSave đổi sang ticks, còn ticks thật giữ nguyên.
        [Test]
        public void FromSave_OldUnixSecondsHistory_BecomesTicks_TicksKept()
        {
            var save = new PlayerSave();
            var when = new System.DateTime(2026, 11, 3, 8, 0, 0, System.DateTimeKind.Utc);
            save.GachaHistory.Add(new GachaHistoryEntry { Utc = new System.DateTimeOffset(when).ToUnixTimeSeconds(), BannerId = "b", Count = 1 });
            save.GachaHistory.Add(new GachaHistoryEntry { Utc = when.Ticks, BannerId = "b", Count = 1 });

            var history = ServerStateApplier.FromSave(save).GachaHistory;

            Assert.AreEqual(when.Ticks, history[0].Utc, "seconds converted");
            Assert.AreEqual(when.Ticks, history[1].Utc, "ticks untouched");
        }

        // Ticks thật (lớn hơn ngưỡng giây Unix của FromSave).
        const long Base = 637_000_000_000_000_000L;

        static System.Collections.Generic.List<GachaHistoryEntry> Tens(int entries)
        {
            var list = new System.Collections.Generic.List<GachaHistoryEntry>();
            for (var i = 0; i < entries; i++)
            {
                var ids = new string[10];
                for (var k = 0; k < 10; k++) ids[k] = $"e{i}-{k}";
                list.Add(new GachaHistoryEntry { Utc = Base + i, BannerId = "b", Count = 10, CharacterIds = ids });
            }
            return list;
        }

        static int PullsIn(System.Collections.Generic.List<GachaHistoryEntry> history) => history.Sum(e => e.CharacterIds.Length);

        // Server cũ chưa deploy còn giữ 50 mục (tới 500 lượt): máy vẫn chỉ giữ 100 lượt mới nhất.
        [Test]
        public void Apply_OldServerSends50Tens_SaveKeepsNewest100()
        {
            var save = new PlayerSave();
            ServerStateApplier.Apply(save, new ServerState { GachaHistory = Tens(50) });

            Assert.AreEqual(100, PullsIn(save.GachaHistory));
            Assert.AreEqual(Base + 40, save.GachaHistory[0].Utc);
            Assert.AreEqual(Base + 49, save.GachaHistory[save.GachaHistory.Count - 1].Utc);
        }

        [Test]
        public void Apply_MoreThan100Pulls_Trimmed_ExactlyAt100_Kept_EmptyStaysEmpty()
        {
            var save = new PlayerSave();
            ServerStateApplier.Apply(save, new ServerState { GachaHistory = Tens(11) });
            Assert.AreEqual(100, PullsIn(save.GachaHistory));
            Assert.AreEqual(10, save.GachaHistory.Count, "the oldest ten went whole");

            ServerStateApplier.Apply(save, new ServerState { GachaHistory = Tens(10) });
            Assert.AreEqual(10, save.GachaHistory.Count);
            Assert.AreEqual(Base, save.GachaHistory[0].Utc);

            ServerStateApplier.Apply(save, new ServerState());
            Assert.IsEmpty(save.GachaHistory);
        }

        // Save đã nằm trên đĩa với 50 mục: nạp vào LocalGameServer cũng cắt, và không mất gì khác.
        [Test]
        public void FromSave_Legacy50Tens_Keeps100Newest_OtherFieldsUntouched()
        {
            var save = new PlayerSave { GachaHistory = Tens(50) };
            save.OwnedCharacterIds.Add("a");
            save.GachaPity.Add(new PityEntry { BannerId = "b", Pulls = 7 });

            var state = ServerStateApplier.FromSave(save);

            Assert.AreEqual(100, PullsIn(state.GachaHistory));
            Assert.AreEqual(Base + 49, state.GachaHistory[state.GachaHistory.Count - 1].Utc);
            CollectionAssert.AreEqual(new[] { "a" }, state.OwnedCharacterIds);
            Assert.AreEqual(7, state.GachaPity[0].Pulls);
            Assert.AreEqual(50, save.GachaHistory.Count, "the save passed in is not edited");
        }

        [Test]
        public void UploadJson_HasNoServerFields()
        {
            var save = new PlayerSave { PlayerName = "Peo" };
            save.BattleTeam.Add("a");
            ServerStateApplier.Apply(save, Sample());

            var upload = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            Assert.AreEqual(0, new Wallet(upload).Get(CurrencyType.Gem));
            Assert.IsEmpty(upload.Balances, "no Coin or Gem entry at all");
            Assert.IsEmpty(upload.Items);
            Assert.IsEmpty(upload.RewardMails);
            Assert.AreEqual(0, upload.PlayerExp);
            Assert.IsEmpty(upload.CharacterLevels);
            Assert.AreEqual(0, upload.OwnedCharacterIds.Count);
            Assert.AreEqual(0, upload.StarUps.Count);
            Assert.AreEqual(0, upload.GachaPity.Count);
            Assert.AreEqual(0, upload.GachaHistory.Count);
            Assert.AreEqual(0, upload.ClearedStages.Count);
            Assert.AreEqual(0, upload.StageStars.Count);
            Assert.AreEqual(0, upload.Stamina.Current);
            CollectionAssert.AreEqual(new[] { "a" }, upload.BattleTeam);
            Assert.AreEqual("Peo", upload.PlayerName);
            Assert.AreEqual(321, new Wallet(save).Get(CurrencyType.Gem), "the in-memory save is not touched");
        }

        [Test]
        public void Prune_RemovesUnownedFromTeamCastAvatar()
        {
            var save = new PlayerSave { AvatarCharacterId = "x" };
            save.OwnedCharacterIds.AddRange(new[] { "a", "b" });
            save.BattleTeam.AddRange(new[] { "a", "x", "b" });
            save.RestaurantCast.AddRange(new[] { "x", "b" });

            Assert.IsTrue(ServerStateApplier.PruneUnowned(save));

            CollectionAssert.AreEqual(new[] { "a", "b" }, save.BattleTeam, "order of the rest is kept");
            CollectionAssert.AreEqual(new[] { "b" }, save.RestaurantCast);
            Assert.AreEqual("", save.AvatarCharacterId);
            Assert.IsFalse(ServerStateApplier.PruneUnowned(save), "nothing left to remove");

            var owned = new PlayerSave { AvatarCharacterId = "a" };
            owned.OwnedCharacterIds.Add("a");
            Assert.IsFalse(ServerStateApplier.PruneUnowned(owned));
            Assert.AreEqual("a", owned.AvatarCharacterId, "an owned avatar stays");
        }

        [Test]
        public void PruneUnowned_RemovesCharacterLevelsOfUnownedIds()
        {
            var save = new PlayerSave();
            save.OwnedCharacterIds.Add("a");
            save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 4 });
            save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "x", Level = 9 });

            Assert.IsTrue(ServerStateApplier.PruneUnowned(save));

            Assert.AreEqual(1, save.CharacterLevels.Count);
            Assert.AreEqual(("a", 4), (save.CharacterLevels[0].CharacterId, save.CharacterLevels[0].Level));
            Assert.IsFalse(ServerStateApplier.PruneUnowned(save));
        }

        // Sao gắn với id màn, không với nhân vật: bỏ nhân vật không còn sở hữu không được đụng sao (kể cả id màn lạ).
        [Test]
        public void Prune_KeepsStageStars()
        {
            var save = new PlayerSave();
            save.OwnedCharacterIds.Add("a");
            save.BattleTeam.Add("x");
            save.StageStars.Add(new StageStar { Id = "s1", Stars = 3 });
            save.StageStars.Add(new StageStar { Id = "gone", Stars = 1 });

            Assert.IsTrue(ServerStateApplier.PruneUnowned(save), "setup: something else was pruned");

            Assert.AreEqual(2, save.StageStars.Count);
            Assert.AreEqual(("s1", 3), (save.StageStars[0].Id, save.StageStars[0].Stars));
        }

        // Apply thay cả danh sách bằng bản của server (server là bản chính), không gộp với sao cũ trong máy.
        [Test]
        public void Apply_ReplacesStageStars_WithServerCopy()
        {
            var save = new PlayerSave();
            save.StageStars.Add(new StageStar { Id = "edited", Stars = 3 });

            ServerStateApplier.Apply(save, new ServerState { StageStars = { new StageStar { Id = "s1", Stars = 1 } } });
            Assert.AreEqual(1, save.StageStars.Count);
            Assert.AreEqual(("s1", 1), (save.StageStars[0].Id, save.StageStars[0].Stars));

            ServerStateApplier.Apply(save, new ServerState());
            Assert.IsEmpty(save.StageStars, "a reset server state empties the copy");
        }

        // Save trên đĩa trước Combat 2 không có field StageStars: nạp ra rỗng, phần khác giữ nguyên.
        [Test]
        public void OldSave_WithoutStageStars_LoadsEmpty()
        {
            var json = JsonUtility.ToJson(new PlayerSave { PlayerName = "Peo", ClearedStages = { "s1" } });
            var stripped = System.Text.RegularExpressions.Regex.Replace(json, ",?\"StageStars\":\\[[^\\]]*\\]", "");
            Assert.AreNotEqual(json, stripped, "the old JSON must really lack StageStars, or this test proves nothing");

            var save = JsonUtility.FromJson<PlayerSave>(stripped);

            Assert.IsNotNull(save.StageStars);
            Assert.IsEmpty(save.StageStars);
            Assert.AreEqual("Peo", save.PlayerName);
            CollectionAssert.AreEqual(new[] { "s1" }, save.ClearedStages);
        }

        [Test]
        public void Apply_CopiesMissions()
        {
            var state = Sample();
            state.Missions = new MissionState { DailyDay = 20_000, DailyWins = 3, FreePullDay = 19_999 };
            state.Missions.DailyClaimed.Add("daily_win_5");
            state.Missions.NewbieClaimed.Add("new_name");
            var save = new PlayerSave();

            ServerStateApplier.Apply(save, state);
            state.Missions.DailyClaimed.Clear();

            Assert.AreEqual(20_000, save.Missions.DailyDay);
            Assert.AreEqual(3, save.Missions.DailyWins);
            Assert.AreEqual(19_999, save.Missions.FreePullDay);
            CollectionAssert.AreEqual(new[] { "daily_win_5" }, save.Missions.DailyClaimed, "the save holds a copy, not the state's list");
            CollectionAssert.AreEqual(new[] { "new_name" }, save.Missions.NewbieClaimed);
        }

        [Test]
        public void UploadCopy_StripsMissions()
        {
            var save = new PlayerSave { DemoCapNoticeSeen = true };
            save.Missions.DailyWins = 4;
            save.Missions.NewbieClaimed.Add("new_name");

            var copy = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            Assert.AreEqual(0, copy.Missions.DailyWins);
            Assert.IsEmpty(copy.Missions.NewbieClaimed);
            Assert.IsTrue(copy.DemoCapNoticeSeen, "client-held flags still go up");
            Assert.AreEqual(4, save.Missions.DailyWins, "the live save is untouched");
        }

        // Review Focus 5: state đợt 2 thật không có field Missions.
        [Test]
        public void Phase2State_WithoutMissions_DefaultsAndKeepsGem()
        {
            var json = JsonUtility.ToJson(Sample());
            var stripped = System.Text.RegularExpressions.Regex.Replace(json, @"""Missions"":\{[^{}]*\},?", "");
            Assert.AreNotEqual(json, stripped, "the phase-2 JSON must really lack Missions, or this test proves nothing");
            var state = JsonUtility.FromJson<ServerState>(stripped);
            var save = new PlayerSave();
            save.Missions.DailyWins = 9;

            ServerStateApplier.Apply(save, state);

            Assert.AreEqual(0, save.Missions.DailyWins);
            Assert.IsEmpty(save.Missions.DailyClaimed);
            Assert.AreEqual(321, new Wallet(save).Get(CurrencyType.Gem));
            CollectionAssert.AreEqual(new[] { "a", "b" }, save.OwnedCharacterIds);
        }

        private static int Owned(PlayerSave save, string id) => save.Furniture.Owned.Find(o => o.DefId == id).Count;

        [Test]
        public void Apply_FurnitureBought_AddsOnlyWhatIsMissing_SameStateTwiceAddsNothing()
        {
            var save = new PlayerSave();
            save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 1 }); // được tặng, server không biết
            var state = new ServerState { FurnitureBought = { new ItemCount("plant", 1), new ItemCount("shelf", 2) } };

            ServerStateApplier.Apply(save, state);
            ServerStateApplier.Apply(save, state);
            Assert.AreEqual((2, 2), (Owned(save, "plant"), Owned(save, "shelf")));

            state.FurnitureBought[0] = new ItemCount("plant", 3);
            ServerStateApplier.Apply(save, state);
            Assert.AreEqual((4, 2), (Owned(save, "plant"), Owned(save, "shelf")));
        }

        // Reset xong trên server nhưng máy chưa áp, rồi mua: món vừa trả tiền không bị số đã nhận của game cũ nuốt mất.
        [Test]
        public void Apply_ServerCountRestarted_NewPurchaseStillArrives()
        {
            var save = new PlayerSave();
            ServerStateApplier.Apply(save, new ServerState { FurnitureBought = { new ItemCount("plant", 2) } });

            ServerStateApplier.Apply(save, new ServerState { FurnitureBought = { new ItemCount("plant", 1) } });

            Assert.AreEqual(3, Owned(save, "plant"));
        }

        // Máy nạp lại save tải lên TRƯỚC khi mua: Owned và BoughtReceived lùi về cùng nhau nên món được trả lại đúng một lần.
        [Test]
        public void Apply_OlderSaveFromServer_GetsTheBoughtItemBackOnce()
        {
            var save = new PlayerSave();
            ServerStateApplier.Apply(save, new ServerState { FurnitureBought = { new ItemCount("plant", 1) } });
            var older = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            ServerStateApplier.Apply(older, new ServerState { FurnitureBought = { new ItemCount("plant", 2) } });

            Assert.AreEqual(2, Owned(older, "plant"));
        }

        [Test]
        public void UploadJson_KeepsFurniture()
        {
            var save = new PlayerSave();
            save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 2 });
            save.Furniture.Placed.Add(new FurniturePlacement { DefId = "plant", Index = 0, Col = 4, Row = 5, Rotation = 1 });

            var upload = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            Assert.AreEqual(2, upload.Furniture.Owned[0].Count);
            Assert.AreEqual((4, 5, 1), (upload.Furniture.Placed[0].Col, upload.Furniture.Placed[0].Row, upload.Furniture.Placed[0].Rotation));
        }

        // Trận chờ gửi chỉ thuộc máy vừa đánh.
        [Test]
        public void UploadJson_DropsUnsentWin()
        {
            var save = new PlayerSave { UnsentWin = new UnsentWin { Ticket = "t1", Moves = { new ChessMove { To = 3 } } } };

            var upload = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            Assert.AreEqual("", upload.UnsentWin.Ticket);
            Assert.IsEmpty(upload.UnsentWin.Moves);
            Assert.AreEqual("t1", save.UnsentWin.Ticket, "the save in memory is untouched");
        }

        [Test]
        public void UploadJson_KeepsWeather()
        {
            var save = new PlayerSave();
            save.Weather.RainEndsUtcTicks = 5000;
            save.Weather.ContinuousSeconds = 321;

            var upload = JsonUtility.FromJson<PlayerSave>(ServerStateApplier.ToUploadJson(save));

            Assert.AreEqual(5000, upload.Weather.RainEndsUtcTicks);
            Assert.AreEqual(321, upload.Weather.ContinuousSeconds);
        }
}
}
