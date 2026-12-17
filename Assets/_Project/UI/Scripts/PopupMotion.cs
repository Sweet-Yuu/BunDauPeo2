using System;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Hiện/ẩn hộp ở Quán (spec bước 3+4 mục 5.2): bật gốc thì PopupTween.Show, đóng qua Close để ẩn xong mới tắt gốc.
    // _box null = hộp kín màn, chỉ mờ. Mở qua Open: gốc đang ẩn dở vẫn còn bật nên OnEnable không chạy lại.
    [RequireComponent(typeof(CanvasGroup))]
    public class PopupMotion : MonoBehaviour
    {
        [SerializeField] private RectTransform _box;

        private PopupTweenSettings _settings;

        // True từ lúc hiện tới lúc bắt đầu đóng (gốc còn bật trong lúc ẩn).
        public bool IsOpen { get; private set; }

        private void OnEnable() => Play();

        private void Play()
        {
            IsOpen = true;
            if (!Application.isPlaying) return;
            if (_settings == null) _settings = PopupTweenSettings.Load();
            PopupTween.Show(_box, GetComponent<CanvasGroup>(), _settings);
        }

        public static void Open(GameObject root)
        {
            root.SetActive(true);
            var motion = root.GetComponent<PopupMotion>();
            if (motion != null && !motion.IsOpen) motion.Play();
        }

        // Ngoài Play DOTween không chạy (test EditMode) nên tắt ngay. Gọi lần hai khi đang ẩn: bỏ qua (done của lần đầu vẫn chạy).
        public static void Close(GameObject root, Action done = null)
        {
            var motion = root.GetComponent<PopupMotion>();
            if (motion == null || !root.activeInHierarchy || !Application.isPlaying)
            {
                if (motion != null) motion.IsOpen = false;
                root.SetActive(false);
                done?.Invoke();
                return;
            }

            if (!motion.IsOpen) return;
            motion.IsOpen = false;
            if (motion._settings == null) motion._settings = PopupTweenSettings.Load();
            PopupTween.Hide(motion._box, motion.GetComponent<CanvasGroup>(), motion._settings, () =>
            {
                root.SetActive(false);
                done?.Invoke();
            });
        }

        public static bool IsShown(GameObject root)
        {
            if (root == null || !root.activeSelf) return false;
            var motion = root.GetComponent<PopupMotion>();
            return motion == null || motion.IsOpen;
        }
    }
}
