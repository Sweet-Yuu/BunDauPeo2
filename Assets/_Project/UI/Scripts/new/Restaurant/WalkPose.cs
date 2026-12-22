using System;

namespace BunDauPeo.UI
{
    // Tư thế đi của người trong quán (spec 5.6): mỗi bước nhún lên rồi về, nghiêng một bên; bước sau nghiêng bên kia.
    public static class WalkPose
    {
        // Số nằm ở UiTuning.Restaurant (chỉnh trong Inspector); công thức giữ code (spec 4.1 "Giữ code").
        private static RestaurantTuning T => UiTuning.Current.Restaurant;
        public static float StepsPerSecond => T.StepsPerSecond;
        public static float LiftPx => T.LiftPx;
        public static float SwayDegrees => T.SwayDegrees;

        // Hoạt hình mèo (chỉ có một tư thế mỗi con): nhún đi kèm co giãn, đứng thì thở, làm việc thì nhấp nhô.
        public static float SquashAmount => T.SquashAmount;
        public static float BreatheAmount => T.BreatheAmount;
        public static float BreathePerSecond => T.BreathePerSecond;
        public static float BounceLiftPx => T.BounceLiftPx;
        public static float BouncePerSecond => T.BouncePerSecond;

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
