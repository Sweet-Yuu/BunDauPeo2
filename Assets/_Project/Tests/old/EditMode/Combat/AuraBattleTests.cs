using System;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using NUnit.Framework;
using UnityEditor;

namespace BunDauPeo.Tests
{
    // Aura theo hàng trong trận (Combat 2 Task 2). Số khởi điểm: chính 20, phụ 5, AuraMax 100.
    // Hàng trước nhận chính khi trúng đòn; hàng giữa khi dùng skill; hàng cuối khi đánh thường.
    public class AuraBattleTests
    {
        // Mặc định nhanh hơn quái (200 so với 10): người chơi đánh trước.
        private static CharacterDefinition Hero(string id, CharacterClass cls = CharacterClass.Fighter, int speed = 200, int hp = 1000,
            int auraMax = 100, SkillDefinition skill = null, SkillDefinition ultimate = null)
        {
            var hero = CombatTestData.Hero(id, cls, hp: hp, speed: speed, skill: skill, ultimate: ultimate);
            TestData.Edit(hero, so => so.FindProperty("_auraMax").intValue = auraMax);
            return hero;
        }

        private static EnemyDefinition Foe(int hp = 100000, int speed = 10) => CombatTestData.Enemy("e", hp, speed: speed);

        private static CombatConfig Aura(int main, int side) => CombatTestData.Config(so =>
        {
            so.FindProperty("_auraMain").intValue = main;
            so.FindProperty("_auraSide").intValue = side;
        });

        private static BattleSession Battle(CharacterDefinition[] team, EnemyDefinition[] wave, CombatConfig config = null) =>
            CombatTestData.Battle(team, CombatTestData.Stage("s", wave), config);

        private static void PassEnemyTurns(BattleSession s)
        {
            while (s.State == BattleState.EnemyTurn) s.EnemyAct();
        }

        [Test]
        public void FrontRow_GainsMain_WhenHit_AndSide_OnBasicAndSkill()
        {
            var hit = Battle(new[] { Hero("a", speed: 5) }, new[] { Foe() });
            hit.EnemyAct();
            Assert.AreEqual(20, hit.Allies[0].Energy, "trúng đòn");

            var basic = Battle(new[] { Hero("a") }, new[] { Foe() });
            basic.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(5, basic.Allies[0].Energy, "đánh thường");

            var skill = Battle(new[] { Hero("a") }, new[] { Foe() });
            skill.PlayerAct(BattleActionKind.Skill);
            Assert.AreEqual(5, skill.Allies[0].Energy, "skill");
        }

        [Test]
        public void MidRow_GainsMain_OnSkill_AndSide_OnBasicAndHit()
        {
            var skill = Battle(new[] { Hero("a", CharacterClass.Support) }, new[] { Foe() });
            Assert.AreEqual(BattlePosition.Mid, skill.Allies[0].Position);
            skill.PlayerAct(BattleActionKind.Skill);
            Assert.AreEqual(20, skill.Allies[0].Energy, "skill");

            var basic = Battle(new[] { Hero("a", CharacterClass.Marksman) }, new[] { Foe() });
            basic.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(5, basic.Allies[0].Energy, "đánh thường");

            var hit = Battle(new[] { Hero("a", CharacterClass.Marksman, speed: 5) }, new[] { Foe() });
            hit.EnemyAct();
            Assert.AreEqual(5, hit.Allies[0].Energy, "trúng đòn");
        }

        [Test]
        public void BackRow_GainsMain_OnBasic_AndSide_OnSkillAndHit()
        {
            var basic = Battle(new[] { Hero("a", CharacterClass.Mage) }, new[] { Foe() });
            Assert.AreEqual(BattlePosition.Back, basic.Allies[0].Position);
            basic.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(20, basic.Allies[0].Energy, "đánh thường");

            var skill = Battle(new[] { Hero("a", CharacterClass.Mage) }, new[] { Foe() });
            skill.PlayerAct(BattleActionKind.Skill);
            Assert.AreEqual(5, skill.Allies[0].Energy, "skill");

            var hit = Battle(new[] { Hero("a", CharacterClass.Mage, speed: 5) }, new[] { Foe() });
            hit.EnemyAct();
            Assert.AreEqual(5, hit.Allies[0].Energy, "trúng đòn");
        }

        [Test]
        public void Assassin_RowComesFromClassAtStart_SkillIsMain()
        {
            var s = Battle(new[] { Hero("front", CharacterClass.Tank, speed: 190), Hero("a", CharacterClass.Assassin) }, new[] { Foe() });
            var assassin = s.Allies[1];
            Assert.AreEqual(BattlePosition.Mid, assassin.Position);

            s.PlayerAct(BattleActionKind.Skill);
            Assert.AreEqual(20, assassin.Energy);
        }

        [Test]
        public void Gains_FollowConfigValues()
        {
            var s = Battle(new[] { Hero("a", speed: 5) }, new[] { Foe() }, Aura(main: 33, side: 7));
            s.EnemyAct();
            Assert.AreEqual(33, s.Allies[0].Energy);

            var side = Battle(new[] { Hero("a") }, new[] { Foe() }, Aura(main: 33, side: 7));
            side.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(7, side.Allies[0].Energy);
        }

        [Test]
        public void Energy_CapsAtOwnAuraMax()
        {
            var s = Battle(new[] { Hero("a", auraMax: 30) }, new[] { Foe() }, Aura(main: 0, side: 20));
            s.PlayerAct(BattleActionKind.Basic);
            PassEnemyTurns(s);
            s.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(30, s.Allies[0].Energy, "20 + 20 kẹp ở AuraMax 30");
            Assert.AreEqual(30, s.Allies[0].MaxEnergy);
        }

        [Test]
        public void AuraMax_IsPerCharacter()
        {
            var s = Battle(new[] { Hero("a", auraMax: 50), Hero("b", speed: 190, auraMax: 100) }, new[] { Foe() }, Aura(main: 60, side: 60));
            s.PlayerAct(BattleActionKind.Basic);
            s.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual((50, 60), (s.Allies[0].Energy, s.Allies[1].Energy));
            Assert.AreEqual((50, 100), (s.Allies[0].MaxEnergy, s.Allies[1].MaxEnergy));
        }

        [Test]
        public void Ultimate_NeedsAuraCost_AndSpendsExactlyThat()
        {
            var ult = CombatTestData.Skill(SkillKind.Ultimate, SkillTarget.AllEnemies, power: 3f, energy: 60);

            var short59 = Battle(new[] { Hero("a", ultimate: ult) }, new[] { Foe() }, Aura(main: 0, side: 59));
            short59.PlayerAct(BattleActionKind.Basic);
            PassEnemyTurns(short59);
            Assert.AreEqual(ActionAvailability.NotEnoughEnergy, short59.GetAvailability(BattleActionKind.Ultimate), "59 trên 60");

            var enough = Battle(new[] { Hero("a", ultimate: ult) }, new[] { Foe() }, Aura(main: 0, side: 100));
            enough.PlayerAct(BattleActionKind.Basic);
            PassEnemyTurns(enough);
            Assert.AreEqual(ActionAvailability.Available, enough.GetAvailability(BattleActionKind.Ultimate));
            enough.PlayerAct(BattleActionKind.Ultimate);
            Assert.AreEqual(40, enough.Allies[0].Energy, "100 - 60, ra chiêu không cộng Aura");
        }

        [Test]
        public void Ultimate_CostAboveOwnAuraMax_NeedsFullOwnBarOnly()
        {
            var ult = CombatTestData.Skill(SkillKind.Ultimate, SkillTarget.AllEnemies, power: 3f, energy: 100);
            var s = Battle(new[] { Hero("a", auraMax: 50, ultimate: ult) }, new[] { Foe() }, Aura(main: 0, side: 50));
            s.PlayerAct(BattleActionKind.Basic);
            PassEnemyTurns(s);
            Assert.AreEqual(ActionAvailability.Available, s.GetAvailability(BattleActionKind.Ultimate), "đầy thanh 50 là đủ cho giá 100");
            s.PlayerAct(BattleActionKind.Ultimate);
            Assert.AreEqual(0, s.Allies[0].Energy, "trừ 50 (giá hiệu dụng), không âm");
        }

        [Test]
        public void Energy_StartsAtZero_AndCarriesAcrossWaves()
        {
            var s = CombatTestData.Battle(new[] { Hero("a") },
                CombatTestData.Stage("s", new[] { Foe(hp: 1) }, new[] { Foe() }));
            Assert.AreEqual(0, s.Allies[0].Energy);

            var result = s.PlayerAct(BattleActionKind.Basic);

            Assert.IsTrue(result.NextWaveStarted);
            Assert.AreEqual(5, s.Allies[0].Energy, "wave mới không đặt lại Aura");
        }

        [Test]
        public void Enemies_HaveNoAura()
        {
            var s = Battle(new[] { Hero("a", speed: 5) }, new[] { Foe() }, Aura(main: 100, side: 100));
            s.EnemyAct();
            Assert.AreEqual((0, 0), (s.Enemies[0].Energy, s.Enemies[0].MaxEnergy));
        }

        [Test]
        public void Heal_GivesTargetNoAura_OnlyCasterGainsFromSkill()
        {
            var heal = CombatTestData.Skill(SkillKind.Skill, SkillTarget.SingleAlly, SkillEffect.Heal, 1f, 3);
            var s = Battle(new[] { Hero("front", speed: 190), Hero("healer", CharacterClass.Support, skill: heal) }, new[] { Foe() });
            var healer = s.Allies[1];
            Assert.AreSame(healer, s.Current);

            s.PlayerAct(BattleActionKind.Skill);

            Assert.AreEqual(0, s.Allies[0].Energy, "được hồi máu không phải trúng đòn");
            Assert.AreEqual(20, healer.Energy, "hàng giữa dùng skill là sự kiện chính");
        }

        [Test]
        public void Kill_GivesNoExtraAura_AndKnockedOutAllyGainsNone()
        {
            var kill = Battle(new[] { Hero("a") }, new[] { Foe(hp: 1) });
            kill.PlayerAct(BattleActionKind.Basic);
            Assert.AreEqual(BattleState.Won, kill.State);
            Assert.AreEqual(5, kill.Allies[0].Energy, "chỉ phần của đòn đánh thường, không thưởng hạ gục");

            var ko = Battle(new[] { Hero("a", speed: 5, hp: 1) }, new[] { Foe() });
            ko.EnemyAct();
            Assert.AreEqual(BattleState.Lost, ko.State);
            Assert.AreEqual(0, ko.Allies[0].Energy, "bị hạ gục thì không nhận Aura");
        }

        [Test]
        public void AreaHit_FeedsEachRowByItsOwnRule()
        {
            var aoe = CombatTestData.Skill(SkillKind.Skill, SkillTarget.AllEnemies, power: 1f, cooldown: 3);
            var team = new[] { Hero("front", CharacterClass.Tank, speed: 5), Hero("mid", CharacterClass.Support, speed: 5), Hero("back", CharacterClass.Mage, speed: 5) };
            var s = CombatTestData.Battle(team, CombatTestData.Stage("s", new[] { CombatTestData.Enemy("e", 100000, skill: aoe, speed: 500) }));

            s.EnemyAct();

            CollectionAssert.AreEqual(new[] { 20, 5, 5 }, new[] { s.Allies[0].Energy, s.Allies[1].Energy, s.Allies[2].Energy });
        }

        [Test]
        public void RejectedAction_GivesNoAura()
        {
            var s = Battle(new[] { Hero("a", CharacterClass.Support) }, new[] { Foe() });
            s.PlayerAct(BattleActionKind.Skill);
            PassEnemyTurns(s);
            var before = s.Allies[0].Energy;

            var rejected = s.PlayerAct(BattleActionKind.Skill);

            Assert.AreEqual(BattleActionStatus.Unavailable, rejected.Status, "hồi chiêu");
            Assert.AreEqual(before, s.Allies[0].Energy);
            Assert.AreEqual(BattleActionStatus.Unavailable, s.PlayerAct(BattleActionKind.Ultimate).Status, "chưa đủ Aura");
            Assert.AreEqual(before, s.Allies[0].Energy);
        }

        [Test]
        public void Auto_UsesUltimate_OnceBackRowAuraIsEnough()
        {
            // Pháp sư hàng cuối: đánh thường là sự kiện chính (20), nên 5 lần đánh thường đủ 100 (side 0 để trúng đòn không cộng thêm).
            var s = Battle(new[] { Hero("a", CharacterClass.Mage) }, new[] { Foe() }, Aura(main: 20, side: 0));
            for (var i = 0; i < 5; i++)
            {
                Assert.AreNotEqual(BattleActionKind.Ultimate, AutoPolicy.Choose(s).Kind, $"lượt {i}: chưa đủ Aura");
                s.PlayerAct(BattleActionKind.Basic);
                PassEnemyTurns(s);
            }

            Assert.AreEqual(100, s.Allies[0].Energy);
            Assert.AreEqual(BattleActionKind.Ultimate, AutoPolicy.Choose(s).Kind);
        }
    }
}
