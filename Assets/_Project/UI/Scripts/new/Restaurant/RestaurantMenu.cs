using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Menu chung của quán (spec Menu quán 2.1): nút Menu mở danh sách Xây dựng / Xếp nhân vật / Nâng cấp. Bấm lại nút, bấm ngoài (_blocker: MenuBlocker) hay chọn một mục thì đóng.
    // Các mục tự nối với việc của chúng (PlaceController, CastPanel, UpgradeTestPanel); script này chỉ đóng danh sách. Nút nằm trong LobbyHud: Build, nút mắt (HUD mờ) hay HubNav (tắt HUD) đều đóng danh sách.
    public class RestaurantMenu : MonoBehaviour
    {
        [SerializeField] private Button _menuButton;
        [SerializeField] private GameObject _list;
        [SerializeField] private GameObject _blocker;
        [SerializeField] private Button[] _items;

        private CanvasGroup _hud;

        public bool IsOpen => _list != null && _list.activeSelf;

        private void Awake()
        {
            _hud = GetComponentInParent<CanvasGroup>();
        }

        private void OnEnable()
        {
            if (_menuButton == null || _list == null || _blocker == null || _items == null)
            {
                Debug.LogError($"{nameof(RestaurantMenu)}: a serialized reference is not assigned.", this);
                return;
            }

            _menuButton.onClick.AddListener(Toggle);
                        foreach (var item in _items) item.onClick.AddListener(Close);
            Close();
        }

        private void OnDisable()
        {
            if (_menuButton == null || _list == null || _blocker == null || _items == null) return;
            _menuButton.onClick.RemoveListener(Toggle);
                        foreach (var item in _items) item.onClick.RemoveListener(Close);
            Close();
        }

        // Danh sách nằm ngoài LobbyHud (để dưới dấu "!"): HUD mờ đi (nút mắt, Build) thì Menu đóng theo.
        private void Update()
        {
            if (!IsOpen) return;
            if (_hud != null && _hud.alpha < 0.5f) Close();
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void Close() => SetOpen(false);

        private void SetOpen(bool open)
        {
            _list.SetActive(open);
            _blocker.SetActive(open);
        }
    }
}
