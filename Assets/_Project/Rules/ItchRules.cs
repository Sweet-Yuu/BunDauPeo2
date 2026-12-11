using System;

namespace BunDauPeo.Rules
{
    // Giá trị số cố định (thêm cuối, không đổi thứ tự): máy và server cùng đọc (spec 6.1).
    public enum ItchLoginStatus
    {
        Linked = 0,
        Switch = 1,
        InvalidCode = 2,
        Unavailable = 3,
        ClientTooOld = 4,
    }

    // IdToken/SessionToken chỉ có khi Status = Switch (token của chủ danh tính); Username có khi Linked/Switch.
    [Serializable]
    public class ItchLoginResponse
    {
        public ItchLoginStatus Status;
        public string Username = "";
        public string IdToken = "";
        public string SessionToken = "";
    }

    // Khoá Cloud Save lớp Protected "itch" (ServerProtocol.ItchKey).
    [Serializable]
    public class ItchIdentity
    {
        public long Id;
        public string Username = "";
    }

    public static class ItchRules
    {
        public const int MinVerifierLength = 43;
        public const int MaxVerifierLength = 128;
        public const int MaxCodeLength = 512;

        // Mã itch.io: 1..MaxCodeLength, chỉ ký tự in được ASCII (0x21–0x7E), kiểm trước khi gọi mạng.
        public static bool IsValidCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length > MaxCodeLength) return false;
            foreach (var c in code)
                if (c < 0x21 || c > 0x7E) return false;
            return true;
        }

        // RFC 7636: 43–128 ký tự [A-Za-z0-9-._~].
        public static bool IsValidVerifier(string verifier)
        {
            if (verifier == null || verifier.Length < MinVerifierLength || verifier.Length > MaxVerifierLength) return false;
            foreach (var c in verifier)
            {
                var ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')
                    || c == '-' || c == '.' || c == '_' || c == '~';
                if (!ok) return false;
            }
            return true;
        }

        public static string ExternalId(long itchUserId) => "itch:" + itchUserId;
    }
}
