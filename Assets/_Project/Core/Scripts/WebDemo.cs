namespace BunDauPeo.Core
{
    // Cờ bản web test (D-018): chạy offline bằng LocalGameServer, ẩn mục tài khoản. Một chỗ duy nhất cho #if UNITY_WEBGL.
    public static class WebDemo
    {
#if UNITY_WEBGL
        public const bool IsWeb = true;
#else
        public const bool IsWeb = false;
#endif

        // Liên kết/Đăng nhập/Xoá tài khoản chỉ có ngoài web.
        public static bool AccountUiVisible(bool isWeb = IsWeb) => !isWeb;
    }
}
