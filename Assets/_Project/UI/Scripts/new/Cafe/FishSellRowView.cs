using BunDauPeo.Items;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một dòng của popup Bán cá: vạch màu độ hiếm, số đang có, giá hoặc câu gợi ý, nút Bán.
    public class FishSellRowView : MonoBehaviour
    {
        [SerializeField] private Image _back;
        [SerializeField] private Image _stripe;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _name;
        [SerializeField] private Text _rarity;
        [SerializeField] private Text _count;
        [SerializeField] private Text _price;
        [SerializeField] private Button _sellButton;

        public Button SellButton => _sellButton;
        public Text Price => _price;
        public string Id { get; private set; } = "";

        public void Show(FishSellPopup.Row row, ItemDefinition fish, bool ready)
        {
            var palette = UiPalette.Current;
            var rarity = fish != null ? fish.Rarity : ItemRarity.Common;
            Id = row.Id;
            _back.color = row.Hot ? palette.Cafe.HotRow : palette.Cafe.PlainRow;
            _stripe.color = _rarity.color = palette.Inventory.RarityOf(rarity);
            _icon.enabled = fish != null && fish.Icon != null;
            if (_icon.enabled) _icon.sprite = fish.Icon;
            _name.text = InventoryText.NameOf(fish, row.Id);
            _rarity.text = InventoryText.RarityOf(rarity);
            _count.text = UiText.Format("cafe.fish_have", CafeViewText.Number(row.Count));
            _price.text = !row.CanSell ? UiText.Get("cafe.fish_hint")
                : row.Hot ? UiText.Format("cafe.fish_hot_price", CafeViewText.Number(row.BasePrice), CafeViewText.Number(row.Price), row.Price / row.BasePrice)
                : UiText.Format("cafe.coin", CafeViewText.Number(row.Price));
            _sellButton.gameObject.SetActive(row.CanSell);
            _sellButton.interactable = ready && row.Count > 0;
        }
    }
}
