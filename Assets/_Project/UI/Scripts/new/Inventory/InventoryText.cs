using BunDauPeo.Items;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    // Chữ của Kho đồ, Hộp quà và màn kết quả cho Item. Id lạ: tên = Id, không ném lỗi (spec Item 8.2).
    public static class InventoryText
    {
        public static string NameOf(InventoryEntry entry) => NameOf(entry.Definition, entry.Id);

        public static string NameOf(ItemDefinition definition, string id) =>
            definition != null && !string.IsNullOrEmpty(definition.NameKey) ? UiText.Get(definition.NameKey) : id;

        public static string RarityOf(BunDauPeo.Rules.ItemRarity rarity) => UiText.Get("inventory.rarity_" + (int)rarity);

        public static string CountOf(long count) => "×" + GiftFormat.Amount(count);

        // "Cá khô ×6": một dòng Item ở thư, màn kết quả, thông báo nhận.
        public static string Line(ItemDefinition definition, string id, long count) => NameOf(definition, id) + " " + CountOf(count);

        public static string CapLine(long used, int cap) => UiText.Format("inventory.cap", GiftFormat.Amount(used), GiftFormat.Amount(cap));

        // Nhóm + luật trần: "Nguyên liệu · tính trần kho".
        public static string GroupLine(InventoryEntry entry)
        {
            var key = entry.Known ? "inventory.group_" + (int)entry.Definition.Group : "inventory.group_unknown";
            var rule = entry.Known && ItemGroups.CountsTowardCap(entry.Definition.Group) ? "inventory.rule_cap" : "inventory.rule_nocap";
            return UiText.Get(key) + " · " + UiText.Get(rule);
        }

        public static string DescOf(InventoryEntry entry) =>
            entry.Known && !string.IsNullOrEmpty(entry.Definition.DescKey) ? UiText.Get(entry.Definition.DescKey) : "";

        public static string SourceOf(InventoryEntry entry) =>
            entry.Known && !string.IsNullOrEmpty(entry.Definition.SourceKey) ? UiText.Get(entry.Definition.SourceKey) : "";

        public static string HaveLine(long count) => UiText.Get("inventory.have") + " " + CountOf(count);
    }
}
