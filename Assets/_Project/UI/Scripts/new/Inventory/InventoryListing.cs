using System.Collections.Generic;
using BunDauPeo.Items;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    public enum InventoryTab { All = 0, Ingredient = 1, Upgrade = 2, Fragment = 3, Other = 4 }

    // Một thẻ trong lưới: Definition null = Id lạ (server mới hơn máy), hiện Id và icon xám, nhóm "Khác" (spec Item 8.2).
    public sealed class InventoryEntry
    {
        public string Id = "";
        public long Count;
        public ItemDefinition Definition;

        public bool Known => Definition != null;
    }

    // Lọc và xếp thẻ Kho đồ (spec Item 9.2): chỉ Count > 0, theo nhóm (thứ tự enum) rồi thứ tự danh mục; Id lạ xếp cuối. Hàm tĩnh để test EditMode.
    public static class InventoryListing
    {
        public const int GridColumns = 6;

        public static InventoryTab TabOf(ItemDefinition definition)
        {
            if (definition == null) return InventoryTab.Other;
            switch (definition.Group)
            {
                case ItemGroup.FarmIngredient:
                case ItemGroup.RareIngredient: return InventoryTab.Ingredient;
                case ItemGroup.Blueprint:
                case ItemGroup.AscensionMaterial: return InventoryTab.Upgrade;
                case ItemGroup.Fragment: return InventoryTab.Fragment;
                default: return InventoryTab.Other;
            }
        }

        public static List<InventoryEntry> Build(IReadOnlyList<ItemCount> lines, ItemLookup lookup, InventoryTab tab)
        {
            var found = new List<(int Group, int Order, InventoryEntry Entry)>();
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line.Count <= 0) continue;
                var definition = lookup?.Find(line.Id);
                // Món (Dish) nằm trên Quầy, không nằm trong Inventory (spec Item 5.1).
                if (definition != null && !ItemGroups.InInventory(definition.Group)) continue;
                if (tab != InventoryTab.All && TabOf(definition) != tab) continue;
                var group = definition == null ? int.MaxValue : (int)definition.Group;
                var order = definition == null ? i : lookup.IndexOf(line.Id);
                found.Add((group, order, new InventoryEntry { Id = line.Id, Count = line.Count, Definition = definition }));
            }

            found.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Order.CompareTo(b.Order));
            return found.ConvertAll(f => f.Entry);
        }
    }
}
