using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một ô tài nguyên trong Kho đồ. Prefab Item_* giữ sẵn Image của icon để user thay ảnh; view chỉ điền số lượng lúc chạy.
    public class InventoryItemView : MonoBehaviour
    {
        [SerializeField] private InventoryItemKind _kind;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _name;
        [SerializeField] private Text _amount;

        public InventoryItemKind Kind => _kind;
        public Image Icon => _icon;
        public Text Name => _name;
        public Text Amount => _amount;

        public void SetAmount(long amount) => _amount.text = amount.ToString(CultureInfo.InvariantCulture);

        public void SetAmount(int current, int max) => _amount.text = $"{current}/{max}";
    }
}
