using System.Runtime.InteropServices;
using BunDauPeo.Core;

namespace BunDauPeo.Online
{
    // IItchBrowser thật: WebGL qua ItchBridge.jslib. Editor/nền tảng khác: không có trình duyệt nên Open trả false (Blocked).
    public sealed class ItchBrowser : IItchBrowser
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int ItchBridge_Open(string url, string origin);
        [DllImport("__Internal")] private static extern string ItchBridge_Poll();
        [DllImport("__Internal")] private static extern void ItchBridge_Close();
        [DllImport("__Internal")] private static extern void ItchBridge_Random(byte[] buffer, int length);

        public bool Open(string url, string expectedOrigin) => ItchBridge_Open(url, expectedOrigin) == 1;

        public string Poll()
        {
            var message = ItchBridge_Poll();
            return string.IsNullOrEmpty(message) ? null : message;
        }

        public void Close() => ItchBridge_Close();

        public byte[] Random(int count)
        {
            var bytes = new byte[count];
            ItchBridge_Random(bytes, count);
            return bytes;
        }
#else
        public bool Open(string url, string expectedOrigin) => false;
        public string Poll() => null;
        public void Close() { }
        public byte[] Random(int count) => Pkce.SystemRandom(count);
#endif
    }
}
