using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Furniture Catalog")]
    public class FurnitureCatalog : Catalog<FurnitureDefinition>
    {
        // Món chức năng đầu tiên của loại đó; null nếu catalog thiếu.
        public FurnitureDefinition OfKind(FurnitureKind kind)
        {
            foreach (var item in Items)
                if (item != null && item.Kind == kind) return item;
            return null;
        }
    }
}
