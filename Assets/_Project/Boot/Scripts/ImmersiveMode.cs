using UnityEngine;

namespace BunDauPeo.Boot
{
    /// <summary>
    /// Android: ẩn thanh trạng thái + thanh điều hướng kiểu immersive sticky (vuốt mép hiện tạm rồi tự ẩn).
    /// `androidStartInFullscreen` chỉ ẩn lúc mở; hệ thống hiện lại thanh sau khi mất/lấy lại focus hay kéo thông báo,
    /// nên áp lại ở mỗi lần focus. Chỉ chạy trên máy thật; Editor/test không đụng.
    /// </summary>
    public class ImmersiveMode : MonoBehaviour
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const int BehaviorShowTransientBarsBySwipe = 2;
        private const int TypeStatusBars = 1;      // WindowInsets.Type.statusBars()
        private const int TypeNavigationBars = 2;  // WindowInsets.Type.navigationBars()

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject(nameof(ImmersiveMode)) { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<ImmersiveMode>();
        }

        // Legacy View flags: IMMERSIVE_STICKY | HIDE_NAVIGATION | FULLSCREEN (không LAYOUT_* để khỏi đổi safe area).
        private const int LegacyImmersiveFlags = 0x1000 | 0x2 | 0x4;
        private const int WindowFlagFullscreen = 0x400;
        // ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE: xoay Landscape trái/phải theo cảm biến, bất kể công tắc Auto-rotate của OS.
        private const int SensorLandscape = 6;

        private void Start() => StartCoroutine(ApplyRepeatedly());

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) StartCoroutine(ApplyRepeatedly());
        }

        // Lật máy 180° (Landscape Left <-> Right): Android tạo lại insets và hiện lại thanh trạng thái, nên áp lại.
        // Screen.safeArea được đọc lại ở nơi dùng (không cache ở đây).
        private ScreenOrientation lastOrientation;
        private Vector2Int lastSize;

        private void Update()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            if (Screen.orientation == lastOrientation && size == lastSize) return;
            bool first = lastSize == default;
            lastOrientation = Screen.orientation;
            lastSize = size;
            if (!first) StartCoroutine(ApplyRepeatedly());
        }

        // HyperOS/MIUI hiện lại thanh sau khi activity lấy focus: áp lại vài lần.
        private System.Collections.IEnumerator ApplyRepeatedly()
        {
            Screen.fullScreen = true;
            Apply();
            yield return null;
            Apply();
            foreach (var delay in new[] { 0.5f, 0.5f, 1f })
            {
                yield return new WaitForSecondsRealtime(delay);
                Apply();
            }
        }

        private static void Apply()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                // Runnable chạy sau khi Apply() thoát: không dùng lại activity/player đã Dispose, lấy mới trong lambda.
                activity.Call("runOnUiThread", new AndroidJavaRunnable(ApplyOnUiThread));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"{nameof(ImmersiveMode)}: {e}");
            }
        }

        // Unity phát requestedOrientation=LANDSCAPE cố định một chiều; ép lại SENSOR_LANDSCAPE rồi đọc ngược để D xem logcat.
        private static void LockSensorLandscape(AndroidJavaObject activity)
        {
            if (activity.Call<int>("getRequestedOrientation") != SensorLandscape) activity.Call("setRequestedOrientation", SensorLandscape);
            var now = activity.Call<int>("getRequestedOrientation");
            if (now != SensorLandscape) Debug.LogError($"{nameof(ImmersiveMode)}: requestedOrientation is {now}, expected {SensorLandscape}.");
            else if (!_orientationLogged) { _orientationLogged = true; Debug.Log($"{nameof(ImmersiveMode)}: orientation locked to SENSOR_LANDSCAPE ({now})"); }
        }

        private static bool _orientationLogged;

        private static void ApplyOnUiThread()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                LockSensorLandscape(activity);
                window.Call("addFlags", WindowFlagFullscreen);
                using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
                    decor.Call("setSystemUiVisibility", LegacyImmersiveFlags);
                using var controller = window.Call<AndroidJavaObject>("getInsetsController");
                if (controller == null)
                {
                    Debug.LogError($"{nameof(ImmersiveMode)}: getInsetsController returned null.");
                    return;
                }
                controller.Call("setSystemBarsBehavior", BehaviorShowTransientBarsBySwipe);
                controller.Call("hide", TypeStatusBars | TypeNavigationBars);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"{nameof(ImmersiveMode)}: {e}");
            }
        }
#endif
    }
}
