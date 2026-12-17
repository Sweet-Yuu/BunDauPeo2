using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Dữ liệu của Combat 2 (Task 1): AuraMax, Nội Tại, số trong CombatConfig, class Sát Thủ.
    public class AuraDataTests
    {
        private static List<string> Validate(Action<SerializedObject> edit) => CombatTestData.Config(edit).Validate();

        private static List<string> ValidateHero(Action<SerializedObject> edit)
        {
            var hero = CombatTestData.Hero("h");
            TestData.Edit(hero, edit);
            return hero.Validate();
        }

        private static Action<SerializedObject> Passive(string field, float value) =>
            so => so.FindProperty("_passive").FindPropertyRelative(field).floatValue = value;

        [Test]
        public void Assassin_IsClassSix_AndHeroWithItIsValid()
        {
            Assert.AreEqual(6, (int)CharacterClass.Assassin);
            var hero = CombatTestData.Hero("a", CharacterClass.Assassin);
            Assert.AreEqual(CharacterClass.Assassin, hero.Class);
            CollectionAssert.IsEmpty(hero.Validate());
        }

        [Test]
        public void AuraMax_DefaultsTo100()
        {
            Assert.AreEqual(100, CombatTestData.Hero("h").AuraMax);
            Assert.AreEqual(100, UnityEngine.ScriptableObject.CreateInstance<CharacterDefinition>().AuraMax);
        }

        [Test]
        public void AuraMax_BelowOne_Reported()
        {
            foreach (var value in new[] { 0, -5 })
                Assert.That(ValidateHero(so => so.FindProperty("_auraMax").intValue = value), Has.Some.StartsWith("AuraMax"), $"AuraMax = {value}");
            Assert.That(ValidateHero(so => so.FindProperty("_auraMax").intValue = 1), Has.None.StartsWith("AuraMax"));
        }

        [Test]
        public void Passive_DefaultIsEmpty_AndChangesNothing()
        {
            var hero = CombatTestData.Hero("h", hp: 1000, attack: 100, defense: 50, speed: 90);
            Assert.IsTrue(hero.Passive.IsEmpty);
            var stats = hero.Passive.Apply(hero.CombatStats);
            Assert.AreEqual((1000, 100, 50, 90), (stats.HP, stats.Attack, stats.Defense, stats.Speed));
        }

        [Test]
        public void Passive_Apply_ScalesEachStat_RoundsAndKeepsAtLeastOne()
        {
            var passive = new PassiveDefinition { HpPercent = 10f, AttackPercent = -10f, DefensePercent = 25f, SpeedPercent = -90f };
            var stats = passive.Apply(new CombatStats { HP = 1000, Attack = 105, Defense = 10, Speed = 1 });
            Assert.AreEqual(1100, stats.HP);
            Assert.AreEqual(95, stats.Attack, "94.5 rounds away from zero");
            Assert.AreEqual(13, stats.Defense, "12.5 rounds away from zero");
            Assert.AreEqual(1, stats.Speed, "never below 1");
        }

        [Test]
        public void Passive_OutOfRange_Reported()
        {
            foreach (var field in new[] { "HpPercent", "AttackPercent", "DefensePercent", "SpeedPercent" })
            foreach (var value in new[] { PassiveDefinition.MaxPercent + 1f, PassiveDefinition.MinPercent - 1f, float.NaN })
                Assert.That(ValidateHero(Passive(field, value)), Has.Some.StartsWith($"Passive.{field}"), $"{field} = {value}");
            Assert.That(ValidateHero(Passive("HpPercent", PassiveDefinition.MaxPercent)), Has.None.StartsWith("Passive"));
            Assert.That(ValidateHero(Passive("HpPercent", PassiveDefinition.MinPercent)), Has.None.StartsWith("Passive"));
        }

        [Test]
        public void Config_Defaults_MatchUserChoices()
        {
            var c = CombatTestData.Config();
            Assert.AreEqual((20, 5), (c.AuraMain, c.AuraSide));
            Assert.AreEqual((2, 0.15f, 2), (c.TicketsPerWave, c.LuckyChance, c.LuckyTickets));
            Assert.AreEqual((6, 1, 3f), (c.SlotCount, c.RerollCount, c.AutoPickSeconds));
            Assert.AreEqual(3, c.CoreTierByWave.Count);
            Assert.Greater(c.TierWeights(0).Common, c.TierWeights(2).Common, "wave 1 chủ yếu Thường");
            Assert.Less(c.TierWeights(0).Mythic, c.TierWeights(2).Mythic, "wave 3 nhiều Thần hơn");
            CollectionAssert.IsEmpty(c.Validate());
        }

        [Test]
        public void Config_AuraGain_MainEventByRow()
        {
            var c = CombatTestData.Config();
            Assert.AreEqual(20, c.AuraGain(BattlePosition.Front, AuraEvent.Hit));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Front, AuraEvent.Skill));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Front, AuraEvent.Basic));
            Assert.AreEqual(20, c.AuraGain(BattlePosition.Mid, AuraEvent.Skill));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Mid, AuraEvent.Hit));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Mid, AuraEvent.Basic));
            Assert.AreEqual(20, c.AuraGain(BattlePosition.Back, AuraEvent.Basic));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Back, AuraEvent.Hit));
            Assert.AreEqual(5, c.AuraGain(BattlePosition.Back, AuraEvent.Skill));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.AuraGain((BattlePosition)9, AuraEvent.Hit));
        }

        [Test]
        public void Config_NegativeAuraOrTickets_Reported()
        {
            foreach (var field in new[] { "_auraMain", "_auraSide", "_ticketsPerWave", "_luckyTickets", "_rerollCount" })
            {
                var name = char.ToUpper(field[1]) + field.Substring(2);
                Assert.That(Validate(so => so.FindProperty(field).intValue = -1), Has.Some.StartsWith(name), $"{field} = -1");
                Assert.That(Validate(so => so.FindProperty(field).intValue = 0), Has.None.StartsWith(name), $"{field} = 0");
            }
        }

        [Test]
        public void Config_LuckyChanceOutsideZeroOne_Reported()
        {
            foreach (var value in new[] { -0.01f, 1.01f, float.NaN })
                Assert.That(Validate(so => so.FindProperty("_luckyChance").floatValue = value), Has.Some.StartsWith("LuckyChance"), $"{value}");
            foreach (var value in new[] { 0f, 1f })
                Assert.That(Validate(so => so.FindProperty("_luckyChance").floatValue = value), Has.None.StartsWith("LuckyChance"), $"{value}");
        }

        [Test]
        public void Config_SlotCountAndAutoPickSeconds_Reported()
        {
            foreach (var value in new[] { 0, -1 })
                Assert.That(Validate(so => so.FindProperty("_slotCount").intValue = value), Has.Some.StartsWith("SlotCount"), $"{value}");
            Assert.That(Validate(so => so.FindProperty("_slotCount").intValue = 1), Has.None.StartsWith("SlotCount"));

            foreach (var value in new[] { -0.5f, float.NaN })
                Assert.That(Validate(so => so.FindProperty("_autoPickSeconds").floatValue = value), Has.Some.StartsWith("AutoPickSeconds"), $"{value}");
            Assert.That(Validate(so => so.FindProperty("_autoPickSeconds").floatValue = 0f), Has.None.StartsWith("AutoPickSeconds"));
        }

        [Test]
        public void Config_CoreTierWeights_Validated_AndWaveBeyondArrayUsesLast()
        {
            Assert.That(Validate(so => so.FindProperty("_coreTierByWave").arraySize = 0), Has.Some.StartsWith("CoreTierByWave"));
            Assert.That(Validate(so => so.FindProperty("_coreTierByWave").GetArrayElementAtIndex(1).FindPropertyRelative("Rare").floatValue = -1f),
                Has.Some.StartsWith("CoreTierByWave[1]"));
            Assert.That(Validate(so =>
            {
                var w = so.FindProperty("_coreTierByWave").GetArrayElementAtIndex(2);
                w.FindPropertyRelative("Common").floatValue = 0f;
                w.FindPropertyRelative("Rare").floatValue = 0f;
                w.FindPropertyRelative("Mythic").floatValue = 0f;
            }), Has.Some.StartsWith("CoreTierByWave[2]"));

            var c = CombatTestData.Config();
            Assert.AreEqual(c.TierWeights(2).Mythic, c.TierWeights(7).Mythic);
            Assert.AreEqual(c.TierWeights(0).Mythic, c.TierWeights(-1).Mythic);
        }
    }
}
