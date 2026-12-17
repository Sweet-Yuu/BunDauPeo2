using BunDauPeo.Characters;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Nội Tại chỉ số tĩnh (Combat 2 Task 3): % HP/Tấn công/Thủ/Tốc độ cộng một lần lúc vào trận, chỉ phe ta.
    public class PassiveBattleTests
    {
        private static CharacterDefinition Hero(string id, float hp = 0f, float atk = 0f, float def = 0f, float spd = 0f,
            int baseHp = 1000, int baseSpeed = 100)
        {
            var hero = CombatTestData.Hero(id, hp: baseHp, attack: 100, defense: 50, speed: baseSpeed);
            TestData.Edit(hero, so =>
            {
                var passive = so.FindProperty("_passive");
                passive.FindPropertyRelative("HpPercent").floatValue = hp;
                passive.FindPropertyRelative("AttackPercent").floatValue = atk;
                passive.FindPropertyRelative("DefensePercent").floatValue = def;
                passive.FindPropertyRelative("SpeedPercent").floatValue = spd;
            });
            return hero;
        }

        private static EnemyDefinition Foe(int hp = 100000, int speed = 10) => CombatTestData.Enemy("e", hp, speed: speed);

        private static BattleSession Battle(CharacterDefinition[] team, params EnemyDefinition[][] waves) =>
            CombatTestData.Battle(team, CombatTestData.Stage("s", waves));

        [Test]
        public void Bonuses_ApplyToEachStat_AtStart()
        {
            var s = Battle(new[] { Hero("a", hp: 10, atk: 20, def: -10, spd: 5) }, new[] { Foe() });
            var unit = s.Allies[0];
            Assert.AreEqual((1100, 1100), (unit.MaxHp, unit.Hp));
            Assert.AreEqual((120, 45, 105), (unit.Attack, unit.Defense, unit.Speed));
        }

        [Test]
        public void EmptyPassive_ChangesNothing()
        {
            var s = Battle(new[] { Hero("a") }, new[] { Foe() });
            var unit = s.Allies[0];
            Assert.AreEqual((1000, 100, 50, 100), (unit.MaxHp, unit.Attack, unit.Defense, unit.Speed));
        }

        [Test]
        public void Enemies_AreNotAffected()
        {
            var foe = CombatTestData.Enemy("e", hp: 777, attack: 33, defense: 11, speed: 22);
            var s = Battle(new[] { Hero("a", hp: 50, atk: 50, def: 50, spd: 50) }, new[] { foe });
            var enemy = s.Enemies[0];
            Assert.AreEqual((777, 33, 11, 22), (enemy.MaxHp, enemy.Attack, enemy.Defense, enemy.Speed));
        }

        [Test]
        public void TurnOrder_UsesSpeedWithBonus()
        {
            var plain = Hero("plain", baseSpeed: 100);
            var boosted = Hero("boosted", spd: 10, baseSpeed: 95);
            var s = Battle(new[] { plain, boosted }, new[] { Foe() });
            Assert.AreEqual(105, s.Allies[1].Speed);
            Assert.AreSame(s.Allies[1], s.Current, "95 +10% = 105 nhanh hơn 100");
        }

        [Test]
        public void Bonus_IsAppliedOnce_OnTopOfStatsFromCaller()
        {
            var hero = Hero("a", hp: 10, atk: 10, def: 10, spd: 10);
            var s = CombatTestData.Battle(new[] { hero }, CombatTestData.Stage("s", new[] { Foe() }),
                statsOf: _ => new CombatStats { HP = 2000, Attack = 200, Defense = 100, Speed = 150 });
            var unit = s.Allies[0];
            Assert.AreEqual((2200, 220, 110, 165), (unit.MaxHp, unit.Attack, unit.Defense, unit.Speed), "+10% một lần, không cộng lại");
        }

        [Test]
        public void Negative_LowersStat_ButNeverBelowOne()
        {
            var s = Battle(new[] { Hero("a", hp: -50, atk: -90, baseHp: 1000) }, new[] { Foe() });
            Assert.AreEqual(500, s.Allies[0].MaxHp);
            Assert.AreEqual(10, s.Allies[0].Attack);

            var tiny = CombatTestData.Battle(new[] { Hero("b", hp: -90) }, CombatTestData.Stage("s", new[] { Foe() }),
                statsOf: _ => new CombatStats { HP = 5, Attack = 1, Defense = 1, Speed = 1 });
            Assert.AreEqual(1, tiny.Allies[0].MaxHp, "5 -90% = 0,5 làm tròn 1, tối thiểu 1");
        }

        [Test]
        public void EachAlly_UsesItsOwnPassive()
        {
            var s = Battle(new[] { Hero("a", hp: 10), Hero("b", hp: 30), Hero("c") }, new[] { Foe() });
            CollectionAssert.AreEqual(new[] { 1100, 1300, 1000 }, new[] { s.Allies[0].MaxHp, s.Allies[1].MaxHp, s.Allies[2].MaxHp });
        }

        [Test]
        public void Bonus_StaysForAllWaves()
        {
            var s = Battle(new[] { Hero("a", hp: 10, atk: 10) }, new[] { Foe(hp: 1) }, new[] { Foe() });
            var unit = s.Allies[0];
            Assert.IsTrue(s.PlayerAct(BattleActionKind.Basic).NextWaveStarted);
            Assert.AreEqual((1100, 110), (unit.MaxHp, unit.Attack), "sang wave 2 vẫn đúng chỉ số cộng một lần");
        }
    }
}
