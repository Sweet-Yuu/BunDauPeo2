using System;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Mở Kho đồ từ Menu hub. Prefab Resources/InventoryPanel nạp một lần; đổi scene thì object bị huỷ và lần sau nạp lại.
    public static class InventoryOverlay
    {
        // Trên DevOverlay (1000) và dưới WaitOverlay (1099)/OnlineOverlay (1100).
        public const int SortingOrder = 1050;
        public const string ResourcePath = "new/InventoryPanel";

        private static InventoryPanelView _view;

        // Tắt domain reload thì static còn nguyên sang lần Play sau.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _view = null;

        public static bool IsShown => _view != null && _view.IsShown;

        public static void Show()
        {
            var view = EnsureView();
            view.Show();
        }

        public static void Hide()
        {
            if (_view != null) _view.Hide();
        }

        private static InventoryPanelView EnsureView()
        {
            if (_view != null) return _view;
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null) throw new InvalidOperationException($"Missing Resources/{ResourcePath} prefab (Tools: InventoryPrefabBuilder.Build).");
            var root = UnityEngine.Object.Instantiate(prefab);
            root.name = prefab.name;
            var view = root.GetComponent<InventoryPanelView>();
            if (view == null) throw new InvalidOperationException($"Resources/{ResourcePath} has no {nameof(InventoryPanelView)}.");
            _view = view;
            return view;
        }
    }
}
