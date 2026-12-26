using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Bảng EXP người chơi, lọ EXP và thăng cấp (spec hành trình 3.2, 5.2, 5.3).
    public class CharacterLevelRulesTests
    {
        const string S = "item_exp_s", M = "item_exp_m", L = "item_exp_l", Asc1 = "item_ascension_01", Asc2 = "item_ascension_02";

        // Số đúng spec; DemoDataTests kiểm asset thật khớp cùng các số này.
        internal static LevelingData SpecLeveling()
        {
            var l = new LevelingData
            {
                MaxPlayerLevel = 30, LevelUpRewardCoinPerLevel = 200, ExpPerTargetLevel = 20, CoinPerExp = 3,
                ExpToNext = new List<long> { 10, 10, 10, 40, 60, 80, 100, 120, 140 },
                CharacterLevelCaps = new List<int> { 20, 30, 40 },
            };
            for (var level = 10; level < 30; level++) l.ExpToNext.Add(180 + 20 * (level - 10));
            l.LevelRewards.Add(new LevelRewardData { UpToLevel = 10, ItemId = M, Count = 1 });
            l.LevelRewards.Add(new LevelRewardData { UpToLevel = 20, ItemId = M, Count = 2 });
            l.LevelRewards.Add(new LevelRewardData { UpToLevel = 30, ItemId = L, Count = 1 });
            l.Ascensions.Add(new AscensionData { ItemId = Asc1, Count = 1, Coin = 2000 });
            l.Ascensions.Add(new AscensionData { ItemId = Asc2, Count = 1, Coin = 5000 });
            return l;
        }

        // Hai mèo a, b; ba cỡ lọ; số của spec. Test của dịch vụ và màn Nhân vật dùng chung.
        internal static GameData Data() => new GameData
        {
            Characters = new List<CharacterData> { new CharacterData { Id = "a" }, new CharacterData { Id = "b" } },
            Items = new List<ItemData>
            {
                Potion(S, 20), Potion(M, 100), Potion(L, 500),
                new ItemData { Id = Asc1, Group = (int)ItemGroup.AscensionMaterial }, new ItemData { Id = Asc2, Group = (int)ItemGroup.AscensionMaterial },
            },
            Leveling = SpecLeveling(),
        };

        static ItemData Potion(string id, int exp) => new ItemData { Id = id, Group = (int)ItemGroup.ExpPotion, ExpValue = exp };

        static List<ItemCount> Items(params (string id, long count)[] lines) => lines.Select(l => new ItemCount(l.id, l.count)).ToList();

        static ServerState State(long coin, int level = 1, long exp = 0, int ascension = 0, List<ItemCount> items = null) => new ServerState
        {
            Coin = coin,
            OwnedCharacterIds = new List<string> { "a" },
            CharacterLevels = new List<CharacterLevelEntry> { Entry(level, exp, ascension) },
            Items = items ?? new List<ItemCount>(),
        };

        static CharacterLevelEntry Entry(int level, long exp = 0, int ascension = 0) =>
            new CharacterLevelEntry { CharacterId = "a", Level = level, Exp = exp, Ascension = ascension };

        static ServerContext Ctx() => new ServerContext { NowUtc = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc), NewId = () => "id", Random = new Random(1) };

        static void AssertRejected(CommandCode code, ServerState s, Func<HandlerOutcome> run)
        {
            var before = (s.Coin, s.CharacterLevels[0], string.Join(",", s.Items.Select(i => i.Id + i.Count)));
            var r = run();
            Assert.AreEqual(code, r.Code);
            Assert.IsNull(r.State);
            Assert.AreEqual(before, (s.Coin, s.CharacterLevels[0], string.Join(",", s.Items.Select(i => i.Id + i.Count))), "nothing is spent");
        }

        // ---- Người chơi ----

        [Test]
        public void Player_ExpTable_Total7970_Level30()
        {
            var l = SpecLeveling();
            Assert.AreEqual(l.MaxPlayerLevel, l.ExpToNext.Count + 1);
            Assert.AreEqual(7970, l.ExpToNext.Sum());
            Assert.AreEqual((29, 30), (PlayerLevelRules.LevelOf(7969, l), PlayerLevelRules.LevelOf(7970, l)));
        }

        [Test]
        public void Player_Level2_After10_Level3_After20_Level4_After30_Level5_After70()
        {
            var l = SpecLeveling();
            foreach (var (exp, level) in new[] { (0, 1), (9, 1), (10, 2), (19, 2), (20, 3), (30, 4), (69, 4), (70, 5) })
                Assert.AreEqual(level, PlayerLevelRules.LevelOf(exp, l), $"{exp} EXP");
        }

        [Test]
        public void Player_AtMax_ExpStops_NoOverflow()
        {
            var s = new ServerState { PlayerExp = long.MaxValue - 5 };
            var granted = new List<ItemCount>();
            Assert.AreEqual(0, PlayerLevelRules.AddExp(s, Data(), Ctx(), 100, out var levels, granted));
            Assert.AreEqual((long.MaxValue, 0), (s.PlayerExp, levels));
            Assert.AreEqual(30, PlayerLevelRules.LevelOf(s.PlayerExp, SpecLeveling()));
            CollectionAssert.IsEmpty(granted);
        }

        [Test]
        public void LevelRewards_2To10_OneMedium_11To20_TwoMedium_21To30_OneLarge()
        {
            var l = SpecLeveling();
            for (var level = 2; level <= 30; level++)
            {
                var r = PlayerLevelRules.RewardAt(l, level);
                Assert.AreEqual(level <= 10 ? (M, 1) : level <= 20 ? (M, 2) : (L, 1), (r.ItemId, r.Count), $"level {level}");
            }

            Assert.IsNull(PlayerLevelRules.RewardAt(l, 31));
        }

        [Test]
        public void AddExp_ThreeLevelsAtOnce_GrantsAll()
        {
            var s = new ServerState();
            var granted = new List<ItemCount>();
            var coin = PlayerLevelRules.AddExp(s, Data(), Ctx(), 30, out var levels, granted);
            Assert.AreEqual((3, 200L * (2 + 3 + 4)), (levels, coin));
            Assert.AreEqual(coin, s.Coin);
            CollectionAssert.AreEqual(Items((M, 3)), granted);
            CollectionAssert.AreEqual(Items((M, 3)), s.Items);
            CollectionAssert.IsEmpty(s.RewardMails);
        }

        // ---- Lọ EXP ----

        [Test]
        public void Level1To2_40Exp_2SmallPotions_120Coin()
        {
            var s = State(120, items: Items((S, 3)));
            var r = ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((S, 2)));
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (LevelUpCharacterPayload)r.Payload;
            Assert.AreEqual(("a", 2, 0L, 120L), (p.CharacterId, p.Level, p.Exp, p.CoinSpent));
            Assert.AreEqual(Entry(2), s.CharacterLevels[0]);
            Assert.AreEqual((0L, 1L), (s.Coin, InventoryRules.Count(s, S)));
        }

        [Test]
        public void FirstLevelUp_NoEntryYet_AddsOne()
        {
            var s = State(120, items: Items((S, 2)));
            s.CharacterLevels.Clear();
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((S, 2))).Code);
            CollectionAssert.AreEqual(new[] { Entry(2) }, s.CharacterLevels);
        }

        [Test]
        public void OneLarge_ManyLevels_KeepsRemainder()
        {
            var plan = CharacterLevelRules.Plan(Data(), Entry(1), Items((L, 1)));
            Assert.AreEqual((CommandCode.Ok, 6, 100L, 500L, 1500L), (plan.Code, plan.Level, plan.Exp, plan.ExpUsed, plan.Coin), "40+60+80+100+120 = 400");
            plan = CharacterLevelRules.Plan(Data(), Entry(6, 100), Items((S, 2)));
            Assert.AreEqual((7, 0L), (plan.Level, plan.Exp), "the remainder counts: 100 + 40 = 140");
        }

        [Test]
        public void AtCap20_Rejected()
        {
            var s = State(100_000, 20, items: Items((S, 5)));
            AssertRejected(CommandCode.MaxLevel, s, () => ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((S, 1))));
        }

        [Test]
        public void OverflowAtCap_NotCharged()
        {
            // 19 -> 20 cần 400; đã có 350 nên lọ Vừa chỉ dùng 50.
            var s = State(150, 19, 350, items: Items((M, 1)));
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((M, 1))).Code);
            Assert.AreEqual((Entry(20), 0L), (s.CharacterLevels[0], s.Coin));
        }

        [Test]
        public void RedundantPotion_Invalid()
        {
            var s = State(100_000, 19, 350, items: Items((S, 9), (M, 9)));
            AssertRejected(CommandCode.Invalid, s, () => ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((M, 2))));
            AssertRejected(CommandCode.Invalid, s, () => ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((M, 1), (S, 1))));
            Assert.AreEqual(CommandCode.Ok, CharacterLevelRules.Plan(Data(), Entry(19, 350), Items((S, 3))).Code, "two Small give only 40 of 50");
        }

        [Test]
        public void BadPotions_Invalid()
        {
            var s = State(100_000, items: Items((S, 5), (Asc1, 5)));
            var bad = new Dictionary<string, List<ItemCount>>
            {
                ["null"] = null, ["empty"] = Items(), ["unknown"] = Items(("ghost", 1)), ["null id"] = Items((null, 1)), ["not a potion"] = Items((Asc1, 1)),
                ["zero"] = Items((S, 0)), ["negative"] = Items((S, -1)), ["huge"] = Items((S, long.MaxValue)), ["same potion twice"] = Items((S, 1), (S, 1)),
            };
            foreach (var pair in bad)
                Assert.AreEqual(CommandCode.Invalid, ServerHandlers.LevelUpCharacter(s, Data(), "a", pair.Value).Code, pair.Key);
            Assert.AreEqual((100_000L, 5L), (s.Coin, InventoryRules.Count(s, S)));
        }

        [Test]
        public void MissingPotion_NothingSpent()
        {
            var s = State(100_000, items: Items((S, 1), (M, 1)));
            AssertRejected(CommandCode.NotEnoughItems, s, () => ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((M, 1), (S, 2))));
        }

        [Test]
        public void MissingCoin_NothingSpent()
        {
            var s = State(119, items: Items((S, 2)));
            AssertRejected(CommandCode.NotEnoughCoin, s, () => ServerHandlers.LevelUpCharacter(s, Data(), "a", Items((S, 2))));
        }

        // ---- Tự chọn ----

        [Test]
        public void PickOneLevel_UsesSmallFirst()
        {
            var owned = Items((L, 1), (M, 5), (S, 5));
            CollectionAssert.AreEqual(Items((S, 2)), CharacterLevelRules.PickOneLevel(Data(), Entry(1), owned, 100_000));
            CollectionAssert.AreEqual(Items((S, 1)), CharacterLevelRules.PickOneLevel(Data(), Entry(1, 20), owned, 100_000), "the bar already holds half");
            CollectionAssert.AreEqual(Items((M, 1)), CharacterLevelRules.PickOneLevel(Data(), Entry(1), Items((S, 1), (M, 1)), 100_000), "one Small is not enough and then not needed");
        }

        [Test]
        public void PickMax_StopsAtCoin()
        {
            var owned = Items((S, 10), (M, 10));
            // 10 Nhỏ = 600 Coin, mỗi Vừa 300 Coin.
            CollectionAssert.AreEqual(Items((S, 10), (M, 2)), CharacterLevelRules.PickMax(Data(), Entry(1), owned, 1499));
            CollectionAssert.AreEqual(Items((S, 10), (M, 3)), CharacterLevelRules.PickMax(Data(), Entry(1), owned, 1500));
        }

        [Test]
        public void PickMax_StopsAtCap_NoRedundant()
        {
            var owned = Items((S, 100), (M, 100), (L, 100));
            for (var level = 1; level < 20; level++)
                for (var exp = 0; exp < 40; exp += 7)
                {
                    var e = Entry(level, exp);
                    var plan = CharacterLevelRules.Plan(Data(), e, CharacterLevelRules.PickMax(Data(), e, owned, long.MaxValue));
                    Assert.AreEqual((CommandCode.Ok, 20, 0L), (plan.Code, plan.Level, plan.Exp), $"level {level} + {exp}");
                    plan = CharacterLevelRules.Plan(Data(), e, CharacterLevelRules.PickOneLevel(Data(), e, owned, long.MaxValue));
                    Assert.AreEqual((CommandCode.Ok, level + 1), (plan.Code, plan.Level), $"one level from {level} + {exp}");
                }
        }

        [Test]
        public void Pick_NothingAffordable_Empty()
        {
            foreach (var pick in new Func<GameData, CharacterLevelEntry, IReadOnlyList<ItemCount>, long, List<ItemCount>>[] { CharacterLevelRules.PickOneLevel, CharacterLevelRules.PickMax })
            {
                CollectionAssert.IsEmpty(pick(Data(), Entry(1), Items((S, 5)), 59), "one Small costs 60");
                CollectionAssert.IsEmpty(pick(Data(), Entry(1), Items((Asc1, 5)), 1000), "no potion");
                CollectionAssert.IsEmpty(pick(Data(), Entry(20), Items((S, 5)), 1000), "at the cap");
            }
        }

        // ---- Thăng cấp ----

        [Test]
        public void Ascend_20To30_One01_2000Coin()
        {
            var s = State(2000, 20, items: Items((Asc1, 1)));
            var r = ServerHandlers.AscendCharacter(s, Data(), "a");
            Assert.AreEqual(CommandCode.Ok, r.Code);
            var p = (AscendCharacterPayload)r.Payload;
            Assert.AreEqual(("a", 1, 2000L), (p.CharacterId, p.Ascension, p.CoinSpent));
            Assert.AreEqual((Entry(20, 0, 1), 0L, 0), (s.CharacterLevels[0], s.Coin, s.Items.Count));
            Assert.AreEqual(21, CharacterLevelRules.Plan(Data(), s.CharacterLevels[0], Items((L, 1))).Level, "the next cap is open");
        }

        [Test]
        public void Ascend_30To40_One02_5000Coin()
        {
            var s = State(5000, 30, 0, 1, Items((Asc2, 2)));
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.AscendCharacter(s, Data(), "a").Code);
            Assert.AreEqual((Entry(30, 0, 2), 0L, 1L), (s.CharacterLevels[0], s.Coin, InventoryRules.Count(s, Asc2)));
        }

        [Test]
        public void Ascend_BelowCap_Locked()
        {
            var s = State(9999, 19, 399, items: Items((Asc1, 1)));
            AssertRejected(CommandCode.Locked, s, () => ServerHandlers.AscendCharacter(s, Data(), "a"));
        }

        [Test]
        public void Ascend_At40_MaxLevel()
        {
            var s = State(99_999, 40, 0, 2, Items((Asc1, 9), (Asc2, 9)));
            AssertRejected(CommandCode.MaxLevel, s, () => ServerHandlers.AscendCharacter(s, Data(), "a"));
        }

        [Test]
        public void Ascend_MissingMaterialOrCoin_NothingSpent()
        {
            var s = State(2000, 20, items: Items((Asc2, 5)));
            AssertRejected(CommandCode.NotEnoughItems, s, () => ServerHandlers.AscendCharacter(s, Data(), "a"));
            var poor = State(1999, 20, items: Items((Asc1, 1)));
            AssertRejected(CommandCode.NotEnoughCoin, poor, () => ServerHandlers.AscendCharacter(poor, Data(), "a"));
        }

        [Test]
        public void NotOwnedOrUnknown_Rejected()
        {
            var s = State(99_999, 20, items: Items((S, 1), (Asc1, 1)));
            foreach (var (id, code) in new[] { ("b", CommandCode.NotOwned), ("ghost", CommandCode.Invalid), (null, CommandCode.Invalid) })
            {
                Assert.AreEqual(code, ServerHandlers.LevelUpCharacter(s, Data(), id, Items((S, 1))).Code, id);
                Assert.AreEqual(code, ServerHandlers.AscendCharacter(s, Data(), id).Code, id);
            }
        }

        // Save cũ chỉ có CharacterId và Level: field mới là 0.
        [Test]
        public void OldEntry_NoExpNoAscension_Loads()
        {
            var old = UnityEngine.JsonUtility.FromJson<ServerState>("{\"CharacterLevels\":[{\"CharacterId\":\"a\",\"Level\":7}]}").CharacterLevels[0];
            Assert.AreEqual(Entry(7), old);
            Assert.AreEqual(8, CharacterLevelRules.Plan(Data(), old, Items((M, 1), (S, 3))).Level, "level 7 needs 160");
        }
    }
}
