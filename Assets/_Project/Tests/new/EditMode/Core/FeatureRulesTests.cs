using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Mở tính năng theo cấp người chơi hoặc theo màn (spec hành trình 3.1, 3.3), và phần server tự từ chối.
    public class FeatureRulesTests
    {
        static readonly DateTime Now = At(0, 9, 0);

        static GameData With(params FeatureUnlockData[] features)
        {
            var data = Data();
            data.Features.AddRange(features);
            return data;
        }

        static FeatureUnlockData Feature(string id, int level, string stage = "") => new FeatureUnlockData { Id = id, PlayerLevel = level, StageId = stage };

        static ServerContext Ctx(DateTime? now = null) => new ServerContext { NowUtc = now ?? Now, NewId = () => "id", Random = new Random(1) };

        [Test]
        public void Unknown_IsOpen()
        {
            Assert.IsTrue(FeatureRules.IsOpen(With(), FeatureRules.Gacha, 1, Array.Empty<string>()));
            Assert.IsTrue(FeatureRules.IsOpen(With(Feature(FeatureRules.Trend, 10)), State(), FeatureRules.Gacha));
        }

        [Test]
        public void ByLevel()
        {
            var data = With(Feature(FeatureRules.Fishing, 9));
            Assert.IsFalse(FeatureRules.IsOpen(data, FeatureRules.Fishing, 8, Array.Empty<string>()));
            Assert.IsTrue(FeatureRules.IsOpen(data, FeatureRules.Fishing, 9, Array.Empty<string>()));
            Assert.IsFalse(FeatureRules.IsOpen(data, State(8), FeatureRules.Fishing), "the state overload reads the level from EXP");
            Assert.IsTrue(FeatureRules.IsOpen(data, State(9), FeatureRules.Fishing));
        }

        [Test]
        public void ByStage()
        {
            var data = With(Feature(FeatureRules.Hard, 0, "st_2_10"));
            var s = State(20);
            Assert.IsFalse(FeatureRules.IsOpen(data, s, FeatureRules.Hard));
            s.ClearedStages.Add("st_2_10");
            Assert.IsTrue(FeatureRules.IsOpen(data, s, FeatureRules.Hard));
        }

        [Test]
        public void BothConditions_NeedBoth()
        {
            var data = With(Feature("x", 5, "s"));
            foreach (var (level, cleared, open) in new[] { (5, "", false), (4, "s", false), (5, "s", true) })
                Assert.AreEqual(open, FeatureRules.IsOpen(data, "x", level, new[] { cleared }), $"level {level}, cleared '{cleared}'");
        }

        // ---- Server từ chối: chưa mở thì Locked và state không đổi; đúng cấp thì qua ----

        static void AssertGate(GameData data, string feature, Action<ServerState> setup, Func<ServerState, HandlerOutcome> run)
        {
            data.Features.Add(Feature(feature, 9));
            foreach (var (level, code) in new[] { (8, CommandCode.Locked), (9, CommandCode.Ok) })
            {
                var s = State(level, 100_000);
                s.Gem = 100_000;
                setup(s);
                CafeRules.Settle(s, data, Now, () => "id");
                var before = UnityEngine.JsonUtility.ToJson(s);
                Assert.AreEqual(code, run(s).Code, $"{feature} at level {level}");
                if (code == CommandCode.Locked) Assert.AreEqual(before, UnityEngine.JsonUtility.ToJson(s), feature + ": the state is untouched");
            }
        }

        static GameData WithBanner()
        {
            var data = GachaRulesTests.Data();
            data.Banners[0].FreePullDaily = true;
            data.Leveling = Data().Leveling;
            return data;
        }

        [Test]
        public void GachaPull_Locked()
        {
            var data = WithBanner();
            AssertGate(data, FeatureRules.Gacha, _ => { }, s => ServerHandlers.GachaPull(s, data, Ctx(), "b", 1));
        }

        [Test]
        public void GachaFreePull_Locked()
        {
            var data = WithBanner();
            AssertGate(data, FeatureRules.Gacha, _ => { }, s => ServerHandlers.GachaFreePull(s, data, Ctx(), "b"));
        }

        [Test]
        public void CookTrend_Locked_CommonStillCooks()
        {
            var data = With(Feature(FeatureRules.Trend, 9));
            var now = At(DayWithHot(data, MatchaLatte, MilkTea), 9, 0);
            foreach (var (level, trend) in new[] { (8, CommandCode.Locked), (9, CommandCode.Ok) })
            {
                var s = State(level);
                AddBuilding(s, Kitchen, 1, now);
                foreach (var id in new[] { Milk, Tea, Matcha }) s.Items.Add(new ItemCount(id, 90));
                Assert.AreEqual(trend, ServerHandlers.CookDish(s, data, Ctx(now), 0, MatchaLatte, 1).Code, "trend at level " + level);
                Assert.AreEqual(CommandCode.Ok, ServerHandlers.CookDish(s, data, Ctx(now), 1, MilkTea, 1).Code, "common at level " + level);
            }
        }

        [Test]
        public void BuyFurniture_Locked()
        {
            var data = Data();
            data.FurniturePrices.Add(new FurniturePriceData { Id = "chair", CoinCost = 300 });
            AssertGate(data, FeatureRules.Decor, _ => { }, s => ServerHandlers.BuyFurniture(s, data, "chair"));
        }

        [Test]
        public void UnlockFloor_Locked()
        {
            var data = Data();
            AssertGate(data, FeatureRules.Floor2, _ => { }, s => ServerHandlers.UnlockFloor(s, data, Ctx(), 2));
        }

        [Test]
        public void Fishing_Locked()
        {
            var data = Data();
            AssertGate(data, FeatureRules.Fishing, s => AddBuilding(s, Pond, 1, Now), s => ServerHandlers.FishStart(s, data, Ctx()));
        }

        [Test]
        public void Ascend_Locked()
        {
            var data = Data();
            data.Characters.Add(new CharacterData { Id = "a" });
            data.Items.Add(new ItemData { Id = "asc", Group = (int)ItemGroup.AscensionMaterial });
            data.Leveling.CharacterLevelCaps.AddRange(new[] { 20, 30 });
            data.Leveling.Ascensions.Add(new AscensionData { ItemId = "asc", Count = 1, Coin = 10 });
            AssertGate(data, FeatureRules.Ascend, s =>
            {
                s.OwnedCharacterIds.Add("a");
                s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 20 });
                s.Items.Add(new ItemCount("asc", 1));
            }, s => ServerHandlers.AscendCharacter(s, data, "a"));
        }
    }
}
