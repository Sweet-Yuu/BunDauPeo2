using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BunDauPeo.UI
{
    // Màn chờ của mọi lệnh server do người chơi bấm (spec con 7.1): lớp trong suốt kín màn chặn mọi chạm kể cả thanh dưới;
    // sau 0,5 giây (đồng hồ thật) mới hiện ô xoay và chữ, nên lệnh trả lời nhanh không nháy gì.
    // Prefab Resources/WaitOverlay sống qua mọi scene (DontDestroyOnLoad); vẽ dưới OnlineOverlay để hộp mạng bấm được.
    public static class WaitOverlay
    {
        public const int SortingOrder = OnlineOverlay.SortingOrder - 1;
        public static float ShowAfterSeconds => UiTuning.Current.Wait.ShowAfterSeconds;
        public const string ResourcePath = "new/WaitOverlay";

        // Bật/tắt theo chủ (code-style L-015): nhiều nguồn cùng chờ thì lớp chỉ tắt khi mọi chủ đã nhả.
        private static readonly HashSet<object> Owners = new();
        private static WaitOverlayView _view;
        private static WaitDriver _driver;
        private static CommandGate _watched;

        // Tắt domain reload thì static còn nguyên sang lần Play sau.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Owners.Clear();
            _view = null;
            _driver = null;
            _watched = null;
        }

        public static bool IsWaiting => Owners.Count > 0;
        public static bool IsBlocking => _view != null && _view.Blocker.activeSelf;
        public static bool IsSpinnerShown => _view != null && _view.Spinner.activeSelf;

        // Cổng sống suốt app (OnlineStartup tạo một lần); gọi lại với cùng cổng thì bỏ qua.
        public static void Watch(CommandGate gate)
        {
            if (gate == null || gate == _watched) return;
            if (_watched != null) _watched.WaitingChanged -= OnWaiting;
            _watched = gate;
            gate.WaitingChanged += OnWaiting;
        }

        public static void SetWaiting(object owner, bool waiting)
        {
            if (waiting) Owners.Add(owner);
            else Owners.Remove(owner);
            Build();
            _view.Blocker.SetActive(IsWaiting);
            _view.Spinner.SetActive(false);
            _view.Label.SetActive(false);
            if (IsWaiting) _driver.Restart();
            else _driver.Stop();
        }

        private static void OnWaiting(bool waiting) => SetWaiting(_watched, waiting);

        // Nạp prefab một lần; đổi scene hay test dọn mà object bị huỷ thì nạp lại (L-046).
        private static void Build()
        {
            if (_view != null) return;
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) throw new InvalidOperationException($"Missing Resources/{ResourcePath} prefab (Tools: OverlayPrefabBuilder.Build).");

            var root = Object.Instantiate(prefab);
            root.name = prefab.name;
            Object.DontDestroyOnLoad(root);
            _view = root.GetComponent<WaitOverlayView>();
            _driver = root.GetComponent<WaitDriver>();
        }
    }
}
