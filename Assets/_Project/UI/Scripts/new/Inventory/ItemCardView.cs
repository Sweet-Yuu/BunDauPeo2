using System;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một thẻ Item trong lưới Kho đồ (prefab ItemCard_PH_150x170). View chỉ điền chữ, icon và màu; không dựng UI lúc chạy.
    public class ItemCardView : MonoBehaviour
    {
        // Icon của Id lạ: xám (spec Item 8.2).
        public static InventoryPalette Palette => UiPalette.Current.Inventory;

        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private Text _name;
        [SerializeField] private Text _count;
        [SerializeField] private Image _tagBack;
        [SerializeField] private Text _tag;
        [SerializeField] private GameObject _selected;
        [Tooltip("Viền thẻ, tô theo độ hiếm.")]
        [SerializeField] private Image _border;

        public Button Button => _button;
        public Image Icon => _icon;
        public Text Name => _name;
        public Text Count => _count;
        public Text Tag => _tag;
        public Image Border => _border;
        public InventoryEntry Entry { get; private set; }

        public void Bind(InventoryEntry entry, Action<ItemCardView> onClick)
        {
            Entry = entry;
            // Gắn ở Bind (không ở Awake): thẻ dùng lại và EditMode không chạy Awake.
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(() => onClick?.Invoke(this));
            _name.text = InventoryText.NameOf(entry);
            _count.text = InventoryText.CountOf(entry.Count);
            var ingredient = entry.Known && ItemGroups.CountsTowardCap(entry.Definition.Group);
            _tag.text = UiText.Get(ingredient ? "inventory.tag_ingredient" : "inventory.tag_key");
            _tagBack.color = ingredient ? Palette.IngredientTag : Palette.KeyTag;
            _border.color = Palette.RarityOf(entry.Known ? entry.Definition.Rarity : ItemRarity.Common);
            Paint(_icon, entry);
            SetSelected(false);
        }

        public void SetSelected(bool selected) => _selected.SetActive(selected);

        // Id lạ không có sprite: giữ hình tạm của prefab và nhuộm xám; có sprite thì dùng sprite, màu trắng.
        public static void Paint(Image icon, InventoryEntry entry)
        {
            if (entry.Known && entry.Definition.Icon != null) icon.sprite = entry.Definition.Icon;
            icon.color = entry.Known ? Palette.KnownIcon : Palette.UnknownIcon;
        }
    }
}
