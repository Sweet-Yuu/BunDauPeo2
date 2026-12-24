using BunDauPeo.Core;
using BunDauPeo.Online;

namespace BunDauPeo.Boot
{
    // Bản build Android dùng UGS production/development; bản web Release (D-020) dùng UGS `demo`, bản web Development dùng `development`
    // (để thử module mới khi `demo` còn module cũ). Editor mặc định Local, bật UGS qua Tools/BunDauPeo/Online Mode (spec 5.12).
    public static class ServerChoice
    {
        public const string Development = "development";
        public const string Production = "production";
        public const string Demo = "demo";

        // null = LocalGameServer (Boot tự dựng, nạp bản đệm).
        public static IGameServer Create(bool isEditor, bool useUgsInEditor, bool isDevelopmentBuild, bool isWeb = WebDemo.IsWeb)
        {
            if (isEditor) return useUgsInEditor ? new UgsGameServer(Development) : null;
            if (isWeb && !isDevelopmentBuild) return new UgsGameServer(Demo);
            return new UgsGameServer(isDevelopmentBuild ? Development : Production);
        }
    }
}
