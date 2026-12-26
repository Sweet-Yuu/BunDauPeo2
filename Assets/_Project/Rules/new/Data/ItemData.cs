#nullable disable
using System;

namespace BunDauPeo.Rules
{
    // Nhóm Item (spec Item 5.1). Số ghim vì JsonUtility và Newtonsoft ghi enum dạng số: chỉ thêm ở cuối, không chèn giữa.
    public enum ItemGroup
    {
        FarmIngredient = 0, RareIngredient = 1, Dish = 2, Blueprint = 3, AscensionMaterial = 4, SweepTicket = 5, Fragment = 6,
        Fish = 7, ExpPotion = 8,
    }

    public enum ItemRarity { Common = 0, Rare = 1, Legendary = 2 }

    [Serializable]
    public struct ItemCount
    {
        public string Id;
        public long Count;

        public ItemCount(string id, long count)
        {
            Id = id;
            Count = count;
        }
    }

    // Phần server cần của một Item: không có tên/icon (chỉ máy dùng). Group = (int)ItemGroup; CharacterId chỉ nhóm Fragment; Rarity = (int)ItemRarity; ExpValue chỉ nhóm ExpPotion.
    [Serializable]
    public class ItemData
    {
        public string Id = "";
        public int Group;
        public string CharacterId = "";
        public int Rarity;
        public int ExpValue;
    }

    // Luật suy từ nhóm (spec Item 5.1), không phải field dữ liệu.
    public static class ItemGroups
    {
        public static bool CountsTowardCap(ItemGroup group) => group == ItemGroup.FarmIngredient || group == ItemGroup.RareIngredient;

        // Món nằm trên Quầy (spec Quán), không nằm trong Inventory.
        public static bool InInventory(ItemGroup group) => group != ItemGroup.Dish;
    }
}
