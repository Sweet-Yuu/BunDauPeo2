using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Chữ động của Cửa hàng, Kho, chế độ đặt (khu `furniture` của UiText).
    public static class FurnitureViewText
    {
        // Món trang trí (có bán) theo thứ tự catalog. Đồ ngoài sân chỉ quán mới dùng.
        public static System.Collections.Generic.List<FurnitureDefinition> DecorItems(FurnitureCatalog catalog, FurniturePlace place = FurniturePlace.Indoor)
        {
            var result = new System.Collections.Generic.List<FurnitureDefinition>();
            foreach (var item in catalog.Items)
                if (item != null && !item.IsFunctional && item.Place == place) result.Add(item);
            return result;
        }

        // Cửa hàng: món trang trí có bán (không gồm quà cốt truyện).
        public static System.Collections.Generic.List<FurnitureDefinition> ShopItems(FurnitureCatalog catalog, FurniturePlace place = FurniturePlace.Indoor)
        {
            var result = DecorItems(catalog, place);
            result.RemoveAll(item => item.StoryGift);
            return result;
        }

        // Kho: chỉ món đã sở hữu (kể cả đã đặt hết), theo thứ tự catalog.
        public static System.Collections.Generic.List<FurnitureDefinition> StorageItems(FurnitureCatalog catalog, System.Func<string, int> ownedCount)
        {
            var result = DecorItems(catalog);
            result.RemoveAll(item => ownedCount(item.Id) <= 0);
            return result;
        }

        public static int PlacedDecor(FurnitureService service)
        {
            var count = 0;
            foreach (var piece in service.Layout())
                if (!piece.Def.IsFunctional) count++;
            return count;
        }

        public static string Status(FurnitureStatus status, bool saved, bool bought = false)
        {
            var text = status switch
            {
                FurnitureStatus.Success => bought ? UiText.Get("furniture.msg_bought") : "",
                FurnitureStatus.UnknownFurniture => UiText.Get("furniture.msg_unknown"),
                FurnitureStatus.Functional => UiText.Get("furniture.msg_functional"),
                FurnitureStatus.MaxOwned => UiText.Get("furniture.msg_max"),
                FurnitureStatus.NotEnoughCurrency => UiText.Get("furniture.msg_not_enough"),
                FurnitureStatus.NoRoom => UiText.Get("furniture.msg_no_room"),
                FurnitureStatus.NoneInStorage => UiText.Get("furniture.msg_none_storage"),
                FurnitureStatus.InvalidPlacement => UiText.Get("furniture.msg_invalid"),
                FurnitureStatus.LevelTooLow => UiText.Get("furniture.msg_level_too_low"),
                _ => "",
            };
            var failed = status != FurnitureStatus.Success && status != FurnitureStatus.NoRoom;
            // Chỉ báo "chưa lưu được" khi thao tác thành công mà lưu lỗi.
            if (!failed && !saved) text = (text.Length > 0 ? text + "\n" : "") + UiText.Get("furniture.msg_unsaved");
            return text;
        }

        // Món Trang trí vẫn "+N điểm"; món của mục chất lượng khác ghi tên mục ("+40 Vệ sinh").
        public static string ShopCard(FurnitureDefinition def, int owned) => def.Category == QualityCategory.Decor
            ? UiText.Format("furniture.shop_card", def.DecorPoints, owned, def.MaxOwned)
            : UiText.Format("furniture.shop_card_cat", def.QualityPoints, owned, def.MaxOwned, RestaurantViewText.CategoryName(def.Category));

        public static string StorageCard(FurnitureDefinition def, int inStorage) => def.Category == QualityCategory.Decor
            ? UiText.Format("furniture.storage_card", def.DecorPoints, inStorage)
            : UiText.Format("furniture.storage_card_cat", def.QualityPoints, inStorage, RestaurantViewText.CategoryName(def.Category));

        // Món bán/kho lọc theo mục chất lượng; null = tất cả.
        public static System.Collections.Generic.List<FurnitureDefinition> Filter(System.Collections.Generic.List<FurnitureDefinition> items, QualityCategory? category)
        {
            if (category != null) items.RemoveAll(item => item.Category != category.Value);
            return items;
        }

        public static string Footer(int placed, float points, int max) =>
            UiText.Format("furniture.footer", placed, UiText.Decimal(points, "0.#"), max);

        // Thông tin món đang chọn ở khung bên phải lúc xây dựng; `size` là kích thước theo hướng hiện tại.
        public static string PlacePiece(FurnitureDefinition def, UnityEngine.Vector2Int size, float totalPoints, int max) =>
            def.IsFunctional
                ? UiText.Format("furniture.place_fixed", def.DisplayName, size.x, size.y, UiText.Decimal(totalPoints, "0.#"), max)
                : UiText.Format("furniture.place_piece", def.DisplayName, def.DecorPoints, size.x, size.y, UiText.Decimal(totalPoints, "0.#"), max);

        public static string PlaceNone(float totalPoints, int max) =>
            UiText.Format("furniture.place_none", UiText.Decimal(totalPoints, "0.#"), max);

    }
}
