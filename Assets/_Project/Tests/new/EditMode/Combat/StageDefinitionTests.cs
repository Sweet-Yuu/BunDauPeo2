using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class StageDefinitionTests
    {
        private static StageDefinition Battle() => CombatTestData.Stage("st");

        private static List<string> Edited(StageDefinition stage, System.Action<UnityEditor.SerializedObject> edit)
        {
            TestData.Edit(stage, edit);
            return stage.Validate();
        }

        private static CurrencyAmount Amount(CurrencyType type, long amount) => new CurrencyAmount(type, amount);

        [Test]
        public void Validate_ValidBattle_NoErrors() => CollectionAssert.IsEmpty(Battle().Validate());

        [Test]
        public void Validate_ValidStory_NoErrors() => CollectionAssert.IsEmpty(CombatTestData.Story("s").Validate());

        [Test]
        public void Validate_BlankId_Reported()
        {
            foreach (var id in new[] { "", "  " })
                Assert.That(CombatTestData.Stage(id).Validate(), Has.Some.StartsWith("Id"), $"id '{id}'");
        }

        [Test]
        public void Validate_BattleStaminaBelowOne_Reported()
        {
            foreach (var cost in new[] { 0, -1 })
                Assert.That(Edited(Battle(), so => so.FindProperty("_staminaCost").intValue = cost),
                    Has.Some.StartsWith("StaminaCost"), $"cost {cost}");
            Assert.That(Edited(Battle(), so => so.FindProperty("_staminaCost").intValue = 1), Has.None.StartsWith("StaminaCost"));
        }

        [Test]
        public void Validate_StoryWithStamina_Reported()
        {
            foreach (var cost in new[] { 1, -1 })
                Assert.That(Edited(CombatTestData.Story("s"), so => so.FindProperty("_staminaCost").intValue = cost),
                    Has.Some.StartsWith("StaminaCost"), $"cost {cost}");
        }

        [Test]
        public void Validate_BattleMissingFirstClearReward_Reported() =>
            Assert.That(Edited(Battle(), so => so.FindProperty("_firstClearReward").arraySize = 0),
                Has.Some.StartsWith("FirstClearReward"));

        [Test]
        public void Validate_RewardLineNonPositive_Reported()
        {
            foreach (var (field, name) in new[] { ("_firstClearReward", "FirstClearReward"), ("_repeatReward", "RepeatReward") })
            foreach (var bad in new long[] { 0, -1 })
            {
                var errors = Edited(Battle(), so => CombatTestData.SetRewards(so.FindProperty(field),
                    Amount(CurrencyType.Coin, 5), Amount(CurrencyType.Gem, bad)));
                Assert.That(errors, Has.Some.StartsWith($"{name}[1]"), $"{name} second line {bad}");
                Assert.That(errors, Has.None.StartsWith($"{name}[0]"), $"{name} first line is fine");
            }
        }

        [Test]
        public void CoinRewardLine_IsAllowed()
        {
            // Coin màn do server cộng (spec Item 5.2).
            var errors = Edited(Battle(), so => CombatTestData.SetRewards(so.FindProperty("_firstClearReward"),
                Amount(CurrencyType.Gem, 10), Amount(CurrencyType.Coin, 5)));
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Validate_StoryWithItems_Reported()
        {
            var errors = Edited(CombatTestData.Story("s"), so =>
            {
                var items = so.FindProperty("_firstClearItems");
                items.arraySize = 1;
                items.GetArrayElementAtIndex(0).FindPropertyRelative("Id").stringValue = "item_x";
                items.GetArrayElementAtIndex(0).FindPropertyRelative("Count").longValue = 1;
            });
            Assert.That(errors, Has.Some.StartsWith("Items"));
        }

        [Test]
        public void Validate_RewardWithCoin_AllowedInBothLists()
        {
            foreach (var (field, name) in new[] { ("_firstClearReward", "FirstClearReward"), ("_repeatReward", "RepeatReward") })
            {
                var errors = Edited(Battle(), so => CombatTestData.SetRewards(so.FindProperty(field),
                    Amount(CurrencyType.Gem, 5), Amount(CurrencyType.Coin, 5)));
                Assert.IsEmpty(errors, name);
            }
        }

        [Test]
        public void Validate_StoryWithReward_Reported()
        {
            Assert.That(Edited(CombatTestData.Story("s"), so => CombatTestData.SetRewards(so.FindProperty("_firstClearReward"),
                Amount(CurrencyType.Gem, 5))), Has.Some.StartsWith("FirstClearReward"));
            Assert.That(Edited(CombatTestData.Story("s"), so => CombatTestData.SetRewards(so.FindProperty("_repeatReward"),
                Amount(CurrencyType.Gem, 5))), Has.Some.StartsWith("RepeatReward"));
        }

        [Test]
        public void Validate_IsBoss_OnlyForBattle()
        {
            CollectionAssert.IsEmpty(CombatTestData.Boss(Battle()).Validate());
            Assert.That(CombatTestData.Boss(CombatTestData.Story("s")).Validate(), Has.Some.StartsWith("IsBoss"));
        }
    }
}
