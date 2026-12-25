using BunDauPeo.Characters;
using BunDauPeo.Core;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    public enum HitTier { Normal, Crit, Kill, King }

    public enum DuelClip { Idle, Attack, Hurt, Down }

    // Tư thế một mèo trong cảnh phóng to. Offset.x và Angle dương là về phía đối thủ; Red 0–1 là độ nhuộm đỏ.
    public struct DuelPose
    {
        public DuelClip Clip;
        public int Frame;
        public Vector2 Offset, Scale;
        public float Angle, Red, Alpha;

        public static DuelPose Rest => new() { Scale = Vector2.one, Alpha = 1f };
    }

    // Công thức dùng chung cho cảnh phóng to và bàn cờ.
    public static class HitFeel
    {
        private const float ShakesPerSecond = 11f;

        public static HitTier Tier(bool crit, bool dies, bool king) => dies ? king ? HitTier.King : HitTier.Kill : crit ? HitTier.Crit : HitTier.Normal;

        public static HitStyle Style(this ChessFeelTuning feel, HitTier tier) => tier switch
        {
            HitTier.King => feel.King,
            HitTier.Kill => feel.Kill,
            HitTier.Crit => feel.Crit,
            _ => feel.Normal,
        };

        // Rung ngang yếu dần về 0; elapsed là số giây từ lúc trúng.
        public static float ShakeX(float elapsed, HitStyle style)
        {
            if (elapsed < 0f || elapsed >= style.ShakeSeconds) return 0f;
            var left = 1f - elapsed / style.ShakeSeconds;
            return style.ShakePx * left * left * Mathf.Sin(2f * Mathf.PI * ShakesPerSecond * elapsed + 1.2f);
        }

        // Đoạn [at, at + seconds] đã đi được bao nhiêu phần, 0–1.
        public static float Part(float time, float at, float seconds) => seconds <= 0f ? (time >= at ? 1f : 0f) : Mathf.Clamp01((time - at) / seconds);

        public static float Eased(float from, float to, float part, Ease ease) => from + (to - from) * DOVirtual.EasedValue(0f, 1f, part, ease);

        // Cung nhấc lên rồi rơi xuống: 0 → 1 → 0.
        public static float Arc(float part) => Mathf.Sin(Mathf.PI * part);

        // Hiệu ứng trúng đòn bỏ khung đầu (còn nhỏ) để nổ ngay lúc chạm.
        public static float SecondFrame(FrameClip clip) => clip != null ? 1f / clip.FramesPerSecond : 0f;
    }

    // Diễn biến cảnh phóng to (spec game feel 3.1): đưa giây vào, trả tư thế hai mèo ra. Không giữ trạng thái nên tạm dừng và x2 tự đúng.
    public sealed class DuelTimeline
    {
        private const float ReturnSeconds = 0.20f;
        private const float KnockSeconds = 0.12f;
        private const float KnockReturnSeconds = 0.22f;
        private const float RedSeconds = 0.14f;
        private const float LandSeconds = 0.12f;
        private const float FadeSeconds = 0.12f;
        private const float TrailDelay = 0.08f;
        private const float PushSeconds = 0.12f;
        private const float BlinksPerSecond = 60f;
        // Hai mèo thở lệch nhịp nhau.
        private const float TargetPhase = 0.2f;

        private readonly struct Blow
        {
            public readonly HitTier Tier;
            public readonly HitStyle Style;
            public readonly float Start, WindUp, Lunge, Contact;

            public Blow(ChessFeelTuning feel, HitTier tier, float start, float windUp, float lunge)
            {
                Tier = tier;
                Style = feel.Style(tier);
                Start = start;
                WindUp = windUp;
                Lunge = lunge;
                Contact = start + windUp + lunge;
            }

            public bool Kills => Tier >= HitTier.Kill;
            // Hết khựng.
            public float Free => Contact + Style.Stop;
        }

        private readonly ChessFeelTuning _feel;
        private readonly Blow _first;
        private readonly Blow _counter;

        public DuelTimeline(ChessFeelTuning feel, AttackPace first, HitTier firstTier, AttackPace? counter = null, HitTier counterTier = HitTier.Normal)
        {
            _feel = feel;
            _first = new Blow(feel, firstTier, feel.WindUpAt, first.WindUp, first.Lunge);
            HasCounter = counter != null;
            if (counter != null) _counter = new Blow(feel, counterTier, _first.Free + feel.CounterGap, feel.CounterWindUp * counter.Value.WindUp, counter.Value.Lunge);
            var last = HasCounter ? _counter : _first;
            End = last.Free + (last.Tier == HitTier.King ? feel.KingSeconds : last.Tier == HitTier.Kill ? feel.KillSeconds : feel.HoldSeconds);
        }

        public bool HasCounter { get; }
        public float Contact1 => _first.Contact;
        public float Contact2 => HasCounter ? _counter.Contact : -1f;
        public float End { get; }

        // Mốc gọi tiếng và hiệu ứng của một đòn (0: đòn đầu, 1: đánh trả).
        public float SwingAt(int blow) => At(blow).Contact - At(blow).Lunge;
        public float ContactAt(int blow) => At(blow).Contact;
        public bool Kills(int blow) => At(blow).Kills;
        // Chạm đất sau khi bay.
        public float LandAt(int blow) => At(blow).Free + FlySeconds(At(blow));

        public DuelPose Attacker(float t)
        {
            var pose = Breathing(t);
            if (HasCounter && t >= _counter.Contact) Struck(_counter, t, ref pose);
            else Strike(_first, t, 0f, ref pose);
            return pose;
        }

        public DuelPose Target(float t)
        {
            var pose = Breathing(t + TargetPhase);
            if (HasCounter && t >= _counter.Start)
            {
                // Lấy đà ngay từ chỗ đang bị bật lùi, không giật về chỗ cũ.
                var knocked = DuelPose.Rest;
                Struck(_first, _counter.Start, ref knocked);
                Strike(_counter, t, knocked.Offset.x, ref pose);
            }
            else
            {
                Struck(_first, t, ref pose);
            }

            return pose;
        }

        public float ShakeX(float t) => HitFeel.ShakeX(t - _first.Contact, _first.Style) + (HasCounter ? HitFeel.ShakeX(t - _counter.Contact, _counter.Style) : 0f);

        // Máy quay đẩy gần khi hạ Vua.
        public float Push(float t)
        {
            var last = HasCounter ? _counter : _first;
            return last.Tier == HitTier.King ? HitFeel.Eased(1f, _feel.CameraPush, HitFeel.Part(t, last.Contact, PushSeconds), Ease.OutCubic) : 1f;
        }

        // Vệt máu vừa mất đã rút bao nhiêu phần, 0 → 1.
        public float Trail(int blow, float t) => HitFeel.Eased(0f, 1f, HitFeel.Part(t, At(blow).Free + TrailDelay, _feel.TrailSeconds), Ease.InOutQuad);

        private Blow At(int blow) => blow == 0 ? _first : _counter;

        private float FlySeconds(in Blow blow) => blow.Tier == HitTier.King ? _feel.KingFlySeconds : _feel.FlySeconds;

        private DuelPose Breathing(float t)
        {
            var pose = DuelPose.Rest;
            pose.Frame = (int)(t * _feel.IdleFps);
            return pose;
        }

        // Người đánh: lùi lấy đà, lao tới, khựng lúc chạm, về chỗ.
        private void Strike(in Blow blow, float t, float from, ref DuelPose pose)
        {
            var back = HitFeel.Part(t, blow.Free, ReturnSeconds);
            if (t < blow.Start || back >= 1f) return;
            var wind = HitFeel.Part(t, blow.Start, blow.WindUp);
            var lunge = HitFeel.Part(t, blow.Contact - blow.Lunge, blow.Lunge);
            float x, squash;
            pose.Clip = DuelClip.Attack;
            if (lunge <= 0f)
            {
                x = HitFeel.Eased(from, -_feel.WindUpPx, wind, Ease.OutQuad);
                squash = HitFeel.Eased(0f, _feel.Squash, wind, Ease.OutQuad);
                pose.Frame = 0;
                pose.Angle = -6f * wind;
            }
            else if (t < blow.Free)
            {
                x = HitFeel.Eased(-_feel.WindUpPx, _feel.ReachPx, lunge, Ease.InCubic);
                squash = t < blow.Contact ? -1.2f * _feel.Squash : 0.5f * _feel.Squash;
                pose.Frame = 1;
                pose.Angle = 5f;
            }
            else
            {
                x = HitFeel.Eased(_feel.ReachPx, 0f, back, Ease.OutCubic);
                squash = 0.5f * _feel.Squash * (1f - back);
                pose.Clip = back < 0.55f ? DuelClip.Attack : DuelClip.Idle;
                pose.Frame = back < 0.55f ? 2 : 0;
                pose.Angle = 5f * (1f - back);
            }

            pose.Offset = new Vector2(x, 0f);
            pose.Scale = new Vector2(1f + squash, 1f - squash);
        }

        // Người trúng: khựng và giật nhẹ, rồi bật lùi về chỗ, hoặc bay đi và nằm luôn.
        private void Struck(in Blow blow, float t, ref DuelPose pose)
        {
            if (t < blow.Contact) return;
            var after = t - blow.Free;
            var red = 1f - HitFeel.Part(after, 0f, RedSeconds);
            float squash;
            if (after < 0f)
            {
                pose.Clip = DuelClip.Hurt;
                pose.Frame = 0;
                pose.Red = 1f;
                pose.Offset = new Vector2((int)(t * BlinksPerSecond) % 2 == 0 ? 1f : -5f, 0f);
                pose.Scale = new Vector2(1f - 1.2f * _feel.Squash, 1f + 0.9f * _feel.Squash);
                return;
            }

            if (blow.Kills)
            {
                var king = blow.Tier == HitTier.King;
                var fly = HitFeel.Part(after, 0f, FlySeconds(blow));
                var height = king ? _feel.KingFlyHeight : _feel.FlyHeight;
                squash = fly < 1f ? 0f : 1.4f * _feel.Squash * (1f - HitFeel.Part(after, FlySeconds(blow), LandSeconds));
                pose.Clip = DuelClip.Down;
                pose.Frame = fly < 0.25f ? 0 : fly < 0.8f ? 1 : 2;
                pose.Red = 0.7f * red;
                pose.Offset = new Vector2(-HitFeel.Eased(0f, blow.Style.KnockPx, fly, Ease.OutQuad), height * HitFeel.Arc(fly));
                pose.Scale = new Vector2(1f + squash, 1f - squash);
                pose.Alpha = king ? 1f : 1f - HitFeel.Part(t, End - FadeSeconds, FadeSeconds);
                return;
            }

            if (after >= KnockSeconds + KnockReturnSeconds) return;
            var knock = after < KnockSeconds
                ? HitFeel.Eased(0f, 1f, HitFeel.Part(after, 0f, KnockSeconds), Ease.OutCubic)
                : 1f - HitFeel.Eased(0f, 1f, HitFeel.Part(after, KnockSeconds, KnockReturnSeconds), Ease.InOutSine);
            squash = 0.5f * _feel.Squash * knock;
            pose.Clip = DuelClip.Hurt;
            pose.Frame = after < KnockSeconds ? 1 : 2;
            pose.Red = red;
            pose.Offset = new Vector2(-blow.Style.KnockPx * knock, 0f);
            pose.Angle = -4f * knock;
            pose.Scale = new Vector2(1f + squash, 1f - squash);
        }
    }
}
