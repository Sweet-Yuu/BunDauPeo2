using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nút Quản lý trong hộp quán (spec Nội thất mục 6): bấm mở/đóng menu nổi bên trái hộp; bấm ngoài hoặc chọn một mục thì đóng.
    // Component nằm trên ManageButton, con của hộp quán: hộp đóng (hoặc chế độ đặt ẩn hộp) thì OnDisable đóng menu.
    public class ManageMenu : MonoBehaviour
    {
        [SerializeField] private Button _manageButton;
        [SerializeField] private GameObject _menu;
        // Lớp trong suốt phủ cả màn dưới hộp quán: bấm ra ngoài menu rơi vào đây.
        [SerializeField] private ClickCatcher _dismiss;
        // Mỗi mục đóng menu; trang tương ứng tự mở bằng listener của chính nó.
        [SerializeField] private Button[] _items;

        public bool IsOpen => _menu != null && _menu.activeSelf;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            SetOpen(false);
            _manageButton.onClick.AddListener(Toggle);
            _dismiss.Clicked += Close;
            foreach (var item in _items) item.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (_manageButton == null || _dismiss == null || _items == null) return;

            _manageButton.onClick.RemoveListener(Toggle);
            _dismiss.Clicked -= Close;
            foreach (var item in _items)
                if (item != null) item.onClick.RemoveListener(Close);
            SetOpen(false);
        }

        private bool HasAllReferences()
        {
            var ok = _manageButton != null && _menu != null && _dismiss != null && _items != null && System.Array.TrueForAll(_items, i => i != null);
            if (!ok) Debug.LogError($"{nameof(ManageMenu)}: a serialized reference is not assigned.", this);
            return ok;
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void Close() => SetOpen(false);

        private void SetOpen(bool open)
        {
            if (_menu != null) _menu.SetActive(open);
            if (_dismiss != null) _dismiss.gameObject.SetActive(open);
        }
    }
}
