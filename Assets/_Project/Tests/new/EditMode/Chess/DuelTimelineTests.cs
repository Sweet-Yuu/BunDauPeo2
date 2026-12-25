using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Dòng thời gian của cảnh phóng to (spec game feel 3.1), giây ở Pace 1.
    public class DuelTimelineTests
    {
        private const float Tolerance = 0.001f;
        private static readonly AttackPace Queen = new(0.20f, 0.07f), Pawn = new(0.16f, 0.06f);
        private readonly ChessFeelTuning _feel = new();

        private DuelTimeline Single(HitTier tier) => new(_feel, Queen, tier);
        private DuelTimeline WithCounter(HitTier counter = HitTier.Normal) => new(_feel, Queen, HitTier.Normal, Pawn, counter);

        private static void AssertAtRest(DuelPose pose, string message)
        {
            Assert.AreEqual((Vector2.zero, Vector2.one, 0f, 0f, 1f), (pose.Offset, pose.Scale, pose.Angle, pose.Red, pose.Alpha), message);
            Assert.AreEqual(DuelClip.Idle, pose.Clip, message);
        }

        [Test]
        public void Times_MatchSpec()
        {
            Assert.AreEqual(0.41f, Single(HitTier.Normal).Contact1, Tolerance);
            Assert.AreEqual(-1f, Single(HitTier.Normal).Contact2);
            foreach (var (tier, end) in new[] { (HitTier.Normal, 0.98f), (HitTier.Crit, 1.02f), (HitTier.Kill, 1.10f), (HitTier.King, 1.46f) })
                Assert.AreEqual(end, Single(tier).End, Tolerance, tier.ToString());
            Assert.AreEqual(0.782f, WithCounter().Contact2, Tolerance);
            Assert.AreEqual(1.352f, WithCounter().End, Tolerance);
        }

        [Test]
        public void Counter_AllPairs_AverageWithin1_5Seconds()
        {
            var cats = new[] { new AttackPace(0.12f, 0.05f), Pawn, Queen, new AttackPace(0.22f, 0.08f), new AttackPace(0.26f, 0.09f), new AttackPace(0.28f, 0.10f) };
            var ends = from a in cats from b in cats select new DuelTimeline(_feel, a, HitTier.Normal, b).End;
            Assert.LessOrEqual(ends.Average(), 1.5f);
        }

        [Test]
        public void Contact_AttackerReachesThenFreezes()
        {
            var line = Single(HitTier.Normal);
            var hit = line.Attacker(line.Contact1 + 0.0001f);
            Assert.AreEqual((DuelClip.Attack, 1), (hit.Clip, hit.Frame));
            Assert.AreEqual(390f, hit.Offset.x, 0.1f);
            Assert.AreEqual(hit.Offset, line.Attacker(line.Contact1 + 0.03f).Offset, "đang khựng");
            Assert.AreEqual(1f, line.Target(line.Contact1 + 0.03f).Red);
            Assert.AreEqual((0f, 1f), (line.Trail(0, line.Contact1), line.Trail(0, line.End)));
        }

        [Test]
        public void End_SurvivorsBackAtRest()
        {
            foreach (var line in new[] { Single(HitTier.Normal), Single(HitTier.Crit), WithCounter(), WithCounter(HitTier.Crit) })
            {
                AssertAtRest(line.Attacker(line.End), "người đánh");
                AssertAtRest(line.Target(line.End), "người trúng");
            }
        }

        [Test]
        public void Counter_WindsUpFromKnockedPlace()
        {
            var line = WithCounter();
            var start = line.SwingAt(1) - _feel.CounterWindUp * Pawn.WindUp;
            Assert.AreEqual(line.Target(start - 0.001f).Offset.x, line.Target(start + 0.001f).Offset.x, 2f, "không giật về chỗ cũ");
        }

        [Test]
        public void Shake_OnlyAfterContact_WithinLimit()
        {
            var line = Single(HitTier.Crit);
            Assert.AreEqual(0f, line.ShakeX(line.Contact1 - 0.001f));
            Assert.AreEqual(0f, line.ShakeX(line.Contact1 + _feel.Crit.ShakeSeconds + 0.001f));
            var peak = Enumerable.Range(0, 220).Max(i => Mathf.Abs(line.ShakeX(line.Contact1 + i * 0.001f)));
            Assert.That(peak, Is.InRange(_feel.Crit.ShakePx * 0.5f, _feel.Crit.ShakePx));
        }

        [Test]
        public void CounterKills_AttackerDown_TargetStands()
        {
            var line = WithCounter(HitTier.Kill);
            Assert.AreEqual(DuelClip.Down, line.Attacker(line.End).Clip);
            Assert.AreEqual(0f, line.Attacker(line.End).Alpha, Tolerance);
            Assert.AreEqual(DuelClip.Idle, line.Target(line.End).Clip);
        }

        [Test]
        public void King_CameraPushes_StaysVisible()
        {
            var line = Single(HitTier.King);
            Assert.AreEqual(1f, line.Push(line.Contact1));
            Assert.AreEqual(1.08f, line.Push(line.End), Tolerance);
            Assert.AreEqual(1f, line.Target(line.End).Alpha);
            Assert.AreEqual(1f, Single(HitTier.Kill).Push(1f), "chỉ khi hạ Vua");
        }

        [Test]
        public void Tier_FromHit()
        {
            Assert.AreEqual(HitTier.Normal, HitFeel.Tier(false, false, true));
            Assert.AreEqual(HitTier.Crit, HitFeel.Tier(true, false, false));
            Assert.AreEqual(HitTier.Kill, HitFeel.Tier(true, true, false));
            Assert.AreEqual(HitTier.King, HitFeel.Tier(false, true, true));
        }
    }
}
