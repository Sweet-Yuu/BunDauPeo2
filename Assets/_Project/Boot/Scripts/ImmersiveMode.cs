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

        private void Start() => Apply();

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) Apply();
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

        private static void ApplyOnUiThread()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = activity.Call<AndroidJavaObject>("getWindow");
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
