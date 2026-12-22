using System;
using System.Security.Cryptography;
using System.Text;

namespace BunDauPeo.Core
{
    // PKCE (RFC 7636) cho OAuth itch.io: verifier và state sinh trong bộ nhớ, challenge = base64url(sha256(verifier)).
    public static class Pkce
    {
        public const int VerifierBytes = 32; // 32 byte -> 43 ký tự base64url, đúng cận dưới của RFC.
        public const int StateBytes = 16;

        // random: nguồn byte ngẫu nhiên an toàn (WebGL dùng crypto.getRandomValues của trình duyệt, xem ItchBridge).
        public static string NewVerifier(Func<int, byte[]> random) => Base64Url(random(VerifierBytes));

        public static string NewState(Func<int, byte[]> random) => Base64Url(random(StateBytes));

        public static string Challenge(string verifier)
        {
            using var sha = SHA256.Create();
            return Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        }

        public static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] SystemRandom(int count)
        {
            var bytes = new byte[count];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return bytes;
        }
    }
}
