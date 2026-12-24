using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nút Đội hình ở cột nút phải Lobby: mở trang Đội hình không kèm màn nào.
    public sealed class FormationEntryButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private FormationPage _page;

        private void OnEnable() => _button.onClick.AddListener(Open);

        private void OnDisable() => _button.onClick.RemoveListener(Open);

        private void Open() => _page.Open(null);
    }
}
