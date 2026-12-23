using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Lệnh Coin + Item (spec Item 7.2–7.7): từ chối thì state không đổi; cùng RequestId qua CommandRunner chỉ áp một lần.
    public class ItemCommandTests
    {
        static readonly DateTime Now = new DateTime(2026, 12, 23, 9, 0, 0, DateTimeKind.Utc);

        int _ids;

        [SetUp]
        public void SetUp() => _ids = 0;

        // Trần kho 10; cấp nhân vật tối đa 20, giá 100 Coin × cấp đích; ghế 300 Coin; quán tối đa 60 Coin/phút.
        internal static GameData Data() => new GameData
        {
            Characters = new List<CharacterData> { new CharacterData { Id = "a" }, new CharacterData { Id = "b" } },
            Items = new List<ItemData>
            {
                new ItemData { Id = "A", Group = (int)ItemGroup.FarmIngredient },
                new ItemData { Id = "F", Group = (int)ItemGroup.Fragment, CharacterId = "a" },
            },
            IngredientCap = 10,
            Leveling = new LevelingData { CharacterLevelCap = 20, CoinPerTargetLevel = 100 },
            FurniturePrices = new List<FurniturePriceData> { new FurniturePriceData { Id = "chair", CoinCost = 300 } },
            RestaurantCoinPerMinuteCap = 60,
        };

        static ServerState State(long coin = 1000) => new ServerState
        {
            Coin = coin,
            OwnedCharacterIds = new List<string> { "a" },
            ActiveSessionId = "sess",
        };

        ServerContext Ctx(DateTime? now = null) => new ServerContext { NowUtc = now ?? Now, NewId = () => "m" + (++_ids) };

        static void AssertRejected(HandlerOutcome r, CommandCode code, ServerState s, string before, string label = "")
        {
            Assert.AreEqual(code, r.Code, label);
            Assert.IsNull(r.State, label);
            Assert.AreEqual(before, JsonUtility.ToJson(s), label + ": the state is untouched");
        }

        static int LevelOf(ServerState s, string id) => s.CharacterLevels.Find(e => e.CharacterId == id).Level;

        // ---- Lên cấp nhân vật (7.2) ----

        [Test]
        public void LevelUpCharacter_SpendsCoinPerTargetLevelTimesTarget()
        {
            var s = State();
            var r = ServerHandlers.LevelUpCharacter(s, Data(), "a");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (LevelUpCharacterPayload)r.Payload;
            Assert.AreEqual(("a", 2, 200L), (p.CharacterId, p.Level, p.CoinSpent), "level 1 -> 2 costs 100 x 2");
            Assert.AreEqual(800, s.Coin);
            Assert.AreEqual(2, LevelOf(s, "a"));

            ServerHandlers.LevelUpCharacter(s, Data(), "a");
            Assert.AreEqual((500L, 3), (s.Coin, LevelOf(s, "a")), "2 -> 3 costs 300; the row is updated, not added");
            Assert.AreEqual(1, s.CharacterLevels.Count);
        }

        [Test]
        public void LevelUpCharacter_NotOwned()
        {
            var s = State();
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.LevelUpCharacter(s, Data(), "b"), CommandCode.NotOwned, s, before, "owned by nobody");
            AssertRejected(ServerHandlers.LevelUpCharacter(s, Data(), "ghost"), CommandCode.Invalid, s, before, "unknown id");
            AssertRejected(ServerHandlers.LevelUpCharacter(s, Data(), null), CommandCode.Invalid, s, before, "null id");
        }

        [Test]
        public void LevelUpCharacter_AtCap20_MaxLevel()
        {
            var s = State(1_000_000);
            s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 20 });
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.LevelUpCharacter(s, Data(), "a"), CommandCode.MaxLevel, s, before);

            s.CharacterLevels[0] = new CharacterLevelEntry { CharacterId = "a", Level = 19 };
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.LevelUpCharacter(s, Data(), "a").Code);
            Assert.AreEqual((20, 1_000_000L - 2000), (LevelOf(s, "a"), s.Coin));
        }

        [Test]
        public void LevelUpCharacter_NotEnoughCoin_NoChange()
        {
            var s = State(199);
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.LevelUpCharacter(s, Data(), "a"), CommandCode.NotEnoughCoin, s, before);
            s.Coin = 200;
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.LevelUpCharacter(s, Data(), "a").Code, "exactly enough");
            Assert.AreEqual(0, s.Coin);
        }

        // ---- Mua nội thất (7.3) ----

        [Test]
        public void BuyFurniture_SpendsPrice()
        {
            var s = State();
            var r = ServerHandlers.BuyFurniture(s, Data(), "chair");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (BuyFurniturePayload)r.Payload;
            Assert.AreEqual(("chair", 300L), (p.FurnitureId, p.CoinSpent));
            Assert.AreEqual(700, s.Coin);
            CollectionAssert.AreEqual(new[] { new ItemCount("chair", 1) }, s.FurnitureBought);

            ServerHandlers.BuyFurniture(s, Data(), "chair");
            CollectionAssert.AreEqual(new[] { new ItemCount("chair", 2) }, s.FurnitureBought, "one line per item");
        }

        [Test]
        public void BuyFurniture_UnknownId_Invalid()
        {
            var s = State();
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.BuyFurniture(s, Data(), "throne"), CommandCode.Invalid, s, before, "unknown");
            AssertRejected(ServerHandlers.BuyFurniture(s, Data(), ""), CommandCode.Invalid, s, before, "empty");
            AssertRejected(ServerHandlers.BuyFurniture(s, Data(), null), CommandCode.Invalid, s, before, "null");
        }

        [Test]
        public void BuyFurniture_NotEnoughCoin_NoChange()
        {
            var s = State(299);
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.BuyFurniture(s, Data(), "chair"), CommandCode.NotEnoughCoin, s, before);
        }

        // ---- Thư thưởng (6.3) ----

        static ServerState WithMails(long have, params (string id, long count)[][] mails)
        {
            var s = State();
            if (have > 0) s.Items.Add(new ItemCount("A", have));
            for (var i = 0; i < mails.Length; i++)
                s.RewardMails.Add(new RewardMail
                {
                    Id = "mail" + i,
                    CreatedUtcTicks = i,
                    Items = new List<ItemCount>(Array.ConvertAll(mails[i], l => new ItemCount(l.id, l.count))),
                });
            return s;
        }

        [Test]
        public void ClaimRewardMail_Ok_StoresAndDeletesMail()
        {
            var s = WithMails(0, new[] { ("A", 4L), ("F", 2L) });
            var r = ServerHandlers.ClaimRewardMail(s, Data(), "mail0");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (RewardMailClaimPayload)r.Payload;
            CollectionAssert.AreEqual(new[] { new ItemCount("A", 4), new ItemCount("F", 2) }, p.Stored);
            Assert.AreEqual(0, p.MailsLeft);
            CollectionAssert.IsEmpty(s.RewardMails);
        }

        [Test]
        public void ClaimRewardMail_InventoryFull_NothingStored()
        {
            var s = WithMails(10, new[] { ("A", 4L) });
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.ClaimRewardMail(s, Data(), "mail0"), CommandCode.InventoryFull, s, before);
        }

        [Test]
        public void ClaimRewardMail_NoMail_Invalid()
        {
            var s = WithMails(0, new[] { ("A", 4L) });
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.ClaimRewardMail(s, Data(), "nope"), CommandCode.Invalid, s, before, "unknown id");
            AssertRejected(ServerHandlers.ClaimRewardMail(s, Data(), null), CommandCode.Invalid, s, before, "null id");
        }

        [Test]
        public void ClaimAllRewardMails_OldestFirst_StopsWhenFull()
        {
            // Kho còn 6 chỗ: thư cũ (A ×4) vào hết, thư sau (A ×5 + F ×1) vào A ×2 + F ×1, còn A ×3 ở lại; thư cuối (A ×1) giữ nguyên.
            var s = WithMails(4, new[] { ("A", 4L) }, new[] { ("A", 5L), ("F", 1L) }, new[] { ("A", 1L) });
            var r = ServerHandlers.ClaimAllRewardMails(s, Data());
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (RewardMailClaimPayload)r.Payload;
            CollectionAssert.AreEqual(new[] { new ItemCount("A", 6), new ItemCount("F", 1) }, p.Stored);
            Assert.AreEqual(2, p.MailsLeft);
            Assert.AreEqual(("mail1", "mail2"), (s.RewardMails[0].Id, s.RewardMails[1].Id));
            CollectionAssert.AreEqual(new[] { new ItemCount("A", 3) }, s.RewardMails[0].Items);
            Assert.AreEqual(10, InventoryRules.Count(s, "A"));
        }

        [Test]
        public void ClaimAllRewardMails_NoneOrFull_Rejected()
        {
            var empty = State();
            var before = JsonUtility.ToJson(empty);
            AssertRejected(ServerHandlers.ClaimAllRewardMails(empty, Data()), CommandCode.NothingToClaim, empty, before, "no mail");
            var full = WithMails(10, new[] { ("A", 1L) });
            before = JsonUtility.ToJson(full);
            AssertRejected(ServerHandlers.ClaimAllRewardMails(full, Data()), CommandCode.InventoryFull, full, before, "full");
        }

        // ---- Coin quán cũ (7.6, lệnh tạm) ----

        static ServerState Anchored(double minutesAgo)
        {
            var s = State(0);
            s.RestaurantCoinAnchorUtcTicks = Now.AddMinutes(-minutesAgo).Ticks;
            return s;
        }

        long Report(ServerState s, long amount, DateTime? now = null) =>
            ((ReportRestaurantCoinPayload)ServerHandlers.ReportRestaurantCoin(s, Data(), Ctx(now), amount).Payload).Accepted;

        [Test]
        public void ReportRestaurantCoin_CapsByMinutesSinceAnchor()
        {
            var s = Anchored(2);
            Assert.AreEqual(120, Report(s, 1000), "60 Coin/minute x 2 minutes");
            Assert.AreEqual(120, s.Coin);
            Assert.AreEqual(50, Report(Anchored(2), 50), "under the cap: all of it");
        }

        [Test]
        public void ReportRestaurantCoin_CapsAt10Minutes()
        {
            Assert.AreEqual(600, Report(Anchored(60), 100_000));
            Assert.AreEqual(600, Report(State(0), 100_000), "no anchor yet: at most 10 minutes");
            Assert.AreEqual(0, Report(Anchored(-5), 100), "an anchor in the future counts as 0 minutes");
        }

        [Test]
        public void ReportRestaurantCoin_TwiceInSameSecond_SecondGetsZero()
        {
            var s = Anchored(1);
            Assert.AreEqual(60, Report(s, 1000));
            Assert.AreEqual(0, Report(s, 1000));
            Assert.AreEqual(60, s.Coin);
        }

        [Test]
        public void ReportRestaurantCoin_NonPositive_Invalid()
        {
            var s = Anchored(5);
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.ReportRestaurantCoin(s, Data(), Ctx(), 0), CommandCode.Invalid, s, before, "0");
            AssertRejected(ServerHandlers.ReportRestaurantCoin(s, Data(), Ctx(), -10), CommandCode.Invalid, s, before, "negative");
        }

        [Test]
        public void ReportRestaurantCoin_KeepsUnusedAllowance_NeverAboveTheCap()
        {
            var s = Anchored(3);
            Assert.AreEqual(1, Report(s, 1));
            Assert.AreEqual(100, Report(s, 100, Now.AddSeconds(1)), "a big reward right after a small report is not clipped");
            Assert.AreEqual(109, Report(s, 1000, Now.AddSeconds(30)), "3.5 minutes x 60 = 210 in total, 101 already used");
            Assert.AreEqual(0, Report(s, 1000, Now.AddSeconds(30)));
        }

        [Test]
        public void ReportRestaurantCoin_ManySmallReports_SumStaysUnderTheCap()
        {
            var s = Anchored(1);
            for (var i = 0; i < 100; i++) Report(s, 7, Now.AddMilliseconds(i * 10));
            Assert.LessOrEqual(s.Coin, 61, "60 Coin/minute over 61 seconds");
            Assert.Greater(s.Coin, 50, "rounding does not eat the allowance");
        }

        // ---- Lệnh Dev (7.7) ----

        [Test]
        public void DevGrantItem_OverCap_GoesToMail()
        {
            var s = State();
            var r = ServerHandlers.DevGrantItem(s, Data(), Ctx(), "A", 15);
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (ItemGrantPayload)r.Payload;
            CollectionAssert.AreEqual(new[] { new ItemCount("A", 10) }, p.Stored);
            CollectionAssert.AreEqual(new[] { new ItemCount("A", 5) }, p.Mailed);
            Assert.AreEqual(ServerHandlers.MailSourceDev, s.RewardMails[0].SourceKey);
        }

        [Test]
        public void DevGrantItem_UnknownOrBadCount_Rejected()
        {
            var s = State();
            var before = JsonUtility.ToJson(s);
            AssertRejected(ServerHandlers.DevGrantItem(s, Data(), Ctx(), "nope", 1), CommandCode.UnknownItem, s, before, "unknown");
            AssertRejected(ServerHandlers.DevGrantItem(s, Data(), Ctx(), "A", 0), CommandCode.Invalid, s, before, "0");
            AssertRejected(ServerHandlers.DevGrantItem(s, Data(), Ctx(), "A", InventoryRules.MaxCount + 1), CommandCode.Invalid, s, before, "too many");
            AssertRejected(ServerHandlers.DevAddCoin(s, 0), CommandCode.Invalid, s, before, "coin 0");
            AssertRejected(ServerHandlers.DevAddCoin(s, ServerHandlers.MaxDevCoin + 1), CommandCode.Invalid, s, before, "coin too many");
        }

        [Test]
        public async System.Threading.Tasks.Task DevCommands_Production_DevOnly()
        {
            var server = new LocalGameServer(Data());
            await server.SignInAsync();
            await server.BootstrapAsync();
            server.RejectDev = true;
            var before = JsonUtility.ToJson(server.State);

            Assert.AreEqual((int)CommandCode.DevOnly, (await server.DevAddCoinAsync("r1", 50)).Value.Code);
            Assert.AreEqual((int)CommandCode.DevOnly, (await server.DevGrantItemAsync("r2", "A", 2)).Value.Code);
            Assert.AreEqual(before, JsonUtility.ToJson(server.State));

            server.RejectDev = false;
            Assert.AreEqual((int)CommandCode.Ok, (await server.DevAddCoinAsync("r3", 50)).Value.Code);
            Assert.AreEqual((int)CommandCode.Ok, (await server.DevGrantItemAsync("r4", "A", 2)).Value.Code);
            Assert.AreEqual((50L, 2L), (server.State.Coin, InventoryRules.Count(server.State, "A")));
        }

        // ---- Review Focus 2: cùng RequestId chỉ áp một lần (CommandRunner.Run) ----

        static ServerRequest Req(string id, int version = ServerProtocol.Version) =>
            new ServerRequest { ProtocolVersion = version, SessionId = "sess", RequestId = id };

        static string ToJson(object o) => JsonUtility.ToJson(o);

        // Chạy lệnh, rồi gửi lại cùng mã trên state đã ghi: lần hai trả kết quả cũ, không ghi gì.
        static ServerState RunTwice(ServerState stored, Func<ServerState, HandlerOutcome> handler)
        {
            var first = CommandRunner.Run(stored, Req("r1"), handler, ToJson);
            Assert.AreEqual((int)CommandCode.Ok, first.Response.Code);
            var again = CommandRunner.Run(first.ToWrite, Req("r1"), handler, ToJson);
            Assert.AreEqual((int)CommandCode.Ok, again.Response.Code);
            Assert.IsNull(again.ToWrite, "the replay writes nothing");
            Assert.AreEqual(first.Response.ResultJson, again.Response.ResultJson);
            return first.ToWrite;
        }

        [Test]
        public void LevelUpCharacter_SameRequestId_AppliesOnce()
        {
            var after = RunTwice(State(), s => ServerHandlers.LevelUpCharacter(s, Data(), "a"));
            Assert.AreEqual((800L, 2), (after.Coin, LevelOf(after, "a")));
        }

        [Test]
        public void BuyFurniture_SameRequestId_AppliesOnce()
        {
            var after = RunTwice(State(), s => ServerHandlers.BuyFurniture(s, Data(), "chair"));
            Assert.AreEqual(700, after.Coin);
            CollectionAssert.AreEqual(new[] { new ItemCount("chair", 1) }, after.FurnitureBought);
        }

        [Test]
        public void ReportRestaurantCoin_SameRequestId_AppliesOnce()
        {
            var stored = Anchored(5);
            stored.ActiveSessionId = "sess";
            var after = RunTwice(stored, s => ServerHandlers.ReportRestaurantCoin(s, Data(), Ctx(), 100));
            Assert.AreEqual(100, after.Coin);
        }

        [Test]
        public void ClaimRewardMail_SameRequestId_AppliesOnce()
        {
            var after = RunTwice(WithMails(0, new[] { ("A", 4L) }), s => ServerHandlers.ClaimRewardMail(s, Data(), "mail0"));
            Assert.AreEqual(4, InventoryRules.Count(after, "A"));
            CollectionAssert.IsEmpty(after.RewardMails);
        }

        [Test]
        public void ClientVersion4_Rejected_ClientTooOld()
        {
            var stored = State();
            var before = JsonUtility.ToJson(stored);
            Assert.Throws<ClientTooOldException>(() =>
                CommandRunner.Run(stored, Req("r1", 4), s => ServerHandlers.LevelUpCharacter(s, Data(), "a"), ToJson));
            Assert.AreEqual(before, JsonUtility.ToJson(stored));
        }
    }
}
