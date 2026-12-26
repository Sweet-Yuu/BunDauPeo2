using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một thẻ trong danh sách của chế độ Xây: hình, tên, giá hoặc số còn trong kho.
    public class BuildCardView : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _name;
        [SerializeField] private Text _info;

        public Button Button => _button;
        public string Id { get; private set; } = "";

        public void Show(string id, Sprite icon, string title, string info, bool held, bool locked = false)
        {
            Id = id;
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            _name.text = title;
            _info.text = info;
            var palette = UiPalette.Current.Cafe;
            _frame.color = held ? palette.Selected : palette.Unselected;
            // Hình tối như nút chưa mở; thẻ này không gắn GateButton vì mở theo cấp của từng công trình.
            _icon.color = locked ? UiPalette.Current.Hub.LockedTint : palette.PlainRow;
            _button.interactable = !locked;
        }
    }
}
