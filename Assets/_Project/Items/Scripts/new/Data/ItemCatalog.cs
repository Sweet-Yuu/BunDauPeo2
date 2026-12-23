using UnityEngine;
using BunDauPeo.Core;

namespace BunDauPeo.Items
{
    // Danh mục Item (spec Item 5.1, 5.2); GameDataBuilder xuất Id/Group/CharacterId và IngredientCap cho server.
    [CreateAssetMenu(menuName = "BunDauPeo/Items/Item Catalog")]
    public class ItemCatalog : Catalog<ItemDefinition>
    {
        // Số tạm 50 (spec Item 5.2); spec Quán chốt số thật.
        [SerializeField] private int _ingredientCap = 50;

        public int IngredientCap => _ingredientCap;

        // null khi không có (Id lạ từ server mới hơn: máy hiện thẻ Id, không ném lỗi).
        public ItemDefinition Find(string id) => TryGet(id, out var item) ? item : null;
    }
}
