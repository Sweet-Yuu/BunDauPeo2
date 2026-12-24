using System.Collections.Generic;

namespace BunDauPeo.Items
{
    // Tra Item theo Id cho UI: gộp catalog thật (và catalog thử của Editor) theo thứ tự đã nối. Id lạ trả null (máy cũ hơn server).
    public sealed class ItemLookup
    {
        private readonly List<ItemDefinition> _items = new();

        public ItemLookup(params ItemCatalog[] catalogs)
        {
            foreach (var catalog in catalogs)
                if (catalog != null)
                    foreach (var item in catalog.Items)
                        if (item != null) _items.Add(item);
        }

        // Thứ tự trong danh mục (đã nối), dùng để xếp thẻ Kho đồ.
        public IReadOnlyList<ItemDefinition> All => _items;

        public ItemDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var item in _items)
                if (item.Id == id) return item;
            return null;
        }

        public int IndexOf(string id)
        {
            for (var i = 0; i < _items.Count; i++)
                if (_items[i].Id == id) return i;
            return -1;
        }
    }
}
