#nullable disable
namespace BunDauPeo.Rules
{
    // xorshift32: số nguyên nên máy và server luôn ra cùng dãy.
    public static class ChessRandom
    {
        private const uint ZeroReplacement = 0x6D2B79F5;

        // 0 .. max-1. Trạng thái 0 làm xorshift đứng im nên đổi thành hằng khác 0.
        public static int Next(ref uint state, int max)
        {
            if (state == 0) state = ZeroReplacement;
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)max);
        }
    }
}
