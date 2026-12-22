namespace BunDauPeo.Core
{
    // Cờ bản web demo (D-020): chạy online như Android nhưng ở môi trường UGS `demo`. Một chỗ duy nhất cho #if UNITY_WEBGL.
    public static class WebDemo
    {
#if UNITY_WEBGL
        public const bool IsWeb = true;
#else
        public const bool IsWeb = false;
#endif
    }
}
