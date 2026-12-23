using System;
using BunDauPeo.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BunDauPeo.UI
{
    // Hộp mạng (spec 5.4, ảnh mô phỏng bản 1 ở mục 10): Không kết nối được, Mất kết nối, Tài khoản đang dùng ở máy khác.
    // Một hộp giữ cỡ, đổi chữ; nền mờ kín màn chặn mọi chạm, vẽ trên mọi scene, thanh dưới, nút Thông báo và panel DEV.
    // Prefab Resources/OnlineOverlay sống qua mọi scene (DontDestroyOnLoad) mà không builder scene nào phải nhớ.
    public static class OnlineOverlay
    {
        public const int SortingOrder = 1100;
        public const string ResourcePath = "new/OnlineOverlay";

        private static OnlineOverlayView _view;
        private static Action _action;
        private static IGameStarter _watched;
        private static CommandGate _gate;
        // Hộp đang chờ Thử lại một lệnh (Reset, Xoá tài khoản): sự kiện đẩy save chung không được đổi nút hay đóng hộp.
        private static bool _forCommand;
        // Factory để lấy CloudSync (được cung cấp bởi TitleView để tránh ServiceLocator ở static class).
        internal static Func<CloudSync> _cloudSyncFactory;

        // Tắt domain reload thì static còn nguyên sang lần Play sau.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _view = null;
            _action = null;
            _watched = null;
            _gate = null;
            _forCommand = false;
            _cloudSyncFactory = null;
        }

        public static bool IsShown => _view != null && _view.Dim.activeSelf;

        public static void ShowConnectFailed(Action retry) => Show("online.connect_failed_title", "online.connect_failed_body", "online.retry", retry);

        // Thử lại một lệnh đang dở (Reset, Xoá tài khoản); Mất kết nối của đẩy save dùng OnProblem.
        public static void ShowLost(Action retry)
        {
            Show("online.lost_title", "online.lost_body", "online.retry", retry);
            _forCommand = true;
        }

        // Máy dưới MinProtocolVersion: không có nút vì không có đường đi tiếp (spec con 7.2).
        public static void ShowTooOld()
        {
            Show("online.too_old_title", "online.too_old_body", null, null);
        }

        public static void ShowOtherDevice(Action toTitle) => Show("online.other_device_title", "online.other_device_body", "online.to_title", toTitle);

        public static void Hide()
        {
            _action = null;
            _forCommand = false;
            if (_view != null) _view.Dim.SetActive(false);
        }

        // Hộp giữa game: starter sống suốt app (qua Shutdown), nên nghe nó một lần; Tiêu đề gọi trước khi dựng session.
        public static void Watch(IGameStarter starter)
        {
            if (starter == null || starter == _watched) return;
            if (_watched != null)
            {
                _watched.ConnectionProblem -= OnProblem;
                _watched.ConnectionRestored -= OnRestored;
                _watched.NoState -= ToTitle;
            }

            _watched = starter;
            starter.ConnectionProblem += OnProblem;
            starter.ConnectionRestored += OnRestored;
            starter.NoState += ToTitle;
        }

        // Cổng lệnh sống suốt app: lệnh mất kết nối, máy khác, bản cũ đều hiện hộp từ đây.
        public static void Watch(CommandGate gate)
        {
            if (gate == null || gate == _gate) return;
            if (_gate != null)
            {
                _gate.Lost -= OnCommandLost;
                _gate.OtherDevice -= OnCommandOtherDevice;
                _gate.TooOld -= OnCommandTooOld;
            }

            _gate = gate;
            gate.Lost += OnCommandLost;
            gate.OtherDevice += OnCommandOtherDevice;
            gate.TooOld += OnCommandTooOld;
        }

        private static void OnCommandLost(Action retry) => ShowLost(() =>
        {
            Hide();
            retry();
        });

        private static void OnCommandOtherDevice() => ShowOtherDevice(ToTitle);

        private static void OnCommandTooOld()
        {
            // Đẩy save tiếp cũng chỉ bị từ chối; dừng cho khỏi gửi vô ích.
            try
            {
                _cloudSyncFactory?.Invoke()?.Stop();
            }
            catch (InvalidOperationException)
            {
                // Chưa có session (hộp hiện ở Tiêu đề): không có gì để dừng.
            }

            ShowTooOld();
        }

        private static void OnProblem(OnlineStatus status)
        {
            if (status == OnlineStatus.OtherDevice) ShowOtherDevice(ToTitle);
            // Hộp đóng khi lượt đẩy thành công (ConnectionRestored); lỗi nữa thì hộp ở lại để bấm tiếp.
            else if (!_forCommand) Show("online.lost_title", "online.lost_body", "online.retry", () => _ = _cloudSyncFactory?.Invoke()?.FlushAsync());
        }

        private static void OnRestored()
        {
            if (!_forCommand) Hide();
        }

        // Bỏ thay đổi chưa đẩy: Tiêu đề đăng nhập lại và tải bản trên server (spec 5.4, máy đăng nhập sau thắng).
        private static void ToTitle()
        {
            Hide();
            _watched?.Shutdown();
            SceneManager.LoadScene(TitleView.TitleScene);
        }

        private static void Show(string titleKey, string bodyKey, string buttonKey, Action action)
        {
            Build();
            _view.Title.text = UiText.Get(titleKey);
            _view.Body.text = UiText.Get(bodyKey);
            // Hộp không nút (Cần cập nhật) dùng cả phần dưới cho chữ: bản tiếng Anh dài hơn hai dòng.
            _view.Button.gameObject.SetActive(buttonKey != null);
            if (buttonKey != null) _view.ButtonLabel.text = UiText.Get(buttonKey);
            _view.LayoutBody(buttonKey != null);
            _action = action;
            _forCommand = false;
            _view.Dim.SetActive(true);
        }

        private static void OnButton()
        {
            var action = _action;
            action?.Invoke();
        }

        // Nạp prefab một lần; đổi scene hay test dọn mà object bị huỷ thì nạp lại (L-046).
        private static void Build()
        {
            if (_view != null) return;
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) throw new InvalidOperationException($"Missing Resources/{ResourcePath} prefab (Tools: OverlayPrefabBuilder.Build).");

            var root = UnityEngine.Object.Instantiate(prefab);
            root.name = prefab.name;
            UnityEngine.Object.DontDestroyOnLoad(root);
            _view = root.GetComponent<OnlineOverlayView>();
            _view.Button.onClick.AddListener(OnButton);
        }
    }
}
