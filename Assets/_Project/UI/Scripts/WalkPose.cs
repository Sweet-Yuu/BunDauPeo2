using System;

namespace BunDauPeo.UI
{
    // Tư thế đi của người trong quán (spec 5.6): mỗi bước nhún lên rồi về, nghiêng một bên; bước sau nghiêng bên kia.
    public static class WalkPose
    {
        public const float StepsPerSecond = 2f;
        public const float LiftPx = 6f;
        public const float SwayDegrees = 6f;

        // Hoạt hình mèo (chỉ có một tư thế mỗi con): nhún đi kèm co giãn, đứng thì thở, làm việc thì nhấp nhô.
        public const float SquashAmount = 0.07f;
        public const float BreatheAmount = 0.03f;
        public const float BreathePerSecond = 0.35f;
        public const float BounceLiftPx = 3f;
        public const float BouncePerSecond = 1.6f;

        public static readonly (float Lift, float Angle) Idle = (0f, 0f);

        // Đỉnh nhún thì cao ra, hẹp lại; chạm đất thì thấp xuống, rộng ra (giữ thể tích).
        public static (float X, float Y) Squash(float lift)
        {
            var k = lift / LiftPx * 2f - 1f;
            return (1f - SquashAmount * 0.5f * k, 1f + SquashAmount * k);
        }

        public static (float X, float Y) Breathe(float seconds)
        {
            var wave = (float)Math.Sin(2.0 * Math.PI * BreathePerSecond * seconds);
            return (1f - BreatheAmount * 0.5f * wave, 1f + BreatheAmount * wave);
        }

        // Nấp nhô khi làm việc: độ nhún (px) luôn ≥ 0.
        public static float Bounce(float seconds) => BounceLiftPx * (0.5f + 0.5f * (float)Math.Sin(2.0 * Math.PI * BouncePerSecond * seconds));

        public static (float Lift, float Angle) At(float seconds)
        {
            var wave = (float)Math.Sin(Math.PI * seconds * StepsPerSecond);
            return (LiftPx * Math.Abs(wave), SwayDegrees * wave);
        }
    }
}
