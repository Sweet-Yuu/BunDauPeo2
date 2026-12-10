namespace BunDauPeo.UI
{
    public static partial class UiText
    {
        private static readonly (string Key, string Vi, string En)[] Furniture =
        {
            ("furniture.shop", "Cửa hàng", "Shop"),
            ("furniture.storage", "Kho", "Storage"),
            ("furniture.build", "Xây dựng", "Build"),
            ("furniture.place_piece", "{0}\n+{1} điểm Trang trí · {2}×{3}\nTrang trí {4}/{5}", "{0}\n+{1} decor pts · {2}×{3}\nDecor {4}/{5}"),
            ("furniture.place_fixed", "{0}\nCố định · {1}×{2}\nTrang trí {3}/{4}", "{0}\nFixed · {1}×{2}\nDecor {3}/{4}"),
            ("furniture.place_none", "Trang trí {0}/{1}\nChạm vào món để chọn", "Decor {0}/{1}\nTap a piece to select"),
            ("furniture.shop_title", "Cửa hàng nội thất", "Furniture shop"),
            ("furniture.storage_title", "Kho nội thất", "Furniture storage"),
            ("furniture.storage_empty", "Kho trống, mua ở Cửa hàng", "Storage is empty, buy in the Shop"),
            ("furniture.close", "Đóng", "Close"),
            ("furniture.buy_store", "Mua cất kho", "Buy to storage"),
            ("furniture.buy_place", "Mua và đặt", "Buy and place"),
            ("furniture.place", "Đặt", "Place"),
            ("furniture.shop_card", "+{0} điểm · sở hữu {1}/{2}", "+{0} pts · owned {1}/{2}"),
            ("furniture.storage_card", "+{0} điểm · ×{1} trong kho", "+{0} pts · ×{1} in storage"),
            ("furniture.footer", "Đã đặt: {0} · Trang trí {1}/{2}", "Placed: {0} · Decor {1}/{2}"),
            ("furniture.coin", "{0} Coin", "{0} Coin"),
            ("furniture.rotate", "Xoay", "Rotate"),
            ("furniture.store", "Cất kho", "Store"),
            ("furniture.done", "Xong", "Done"),
            ("furniture.msg_bought", "Đã mua, món nằm trong kho.", "Bought, the item is in storage."),
            ("furniture.msg_not_enough", "Không đủ Coin.", "Not enough Coin."),
            ("furniture.msg_max", "Đã sở hữu đủ số lượng tối đa.", "You already own the maximum."),
            ("furniture.msg_no_room", "Sàn hết chỗ, món nằm trong kho.", "No room on the floor, the item is in storage."),
            ("furniture.msg_none_storage", "Kho không còn món này.", "None left in storage."),
            ("furniture.msg_invalid", "Không đặt được ở đây.", "Cannot be placed here."),
        ("furniture.msg_level_too_low", "Chưa đủ cấp người chơi.", "Player level too low."),
        ("furniture.need_level", "Cần Lv {0}", "Needs Lv {0}"),
        ("furniture.filter_chip", "Mục: {0}  ✕", "Category: {0}  ✕"),
        ("furniture.page", "Trang {0}/{1}", "Page {0}/{1}"),
        ("furniture.shop_card_cat", "+{0} {3} · sở hữu {1}/{2}", "+{0} {3} · owned {1}/{2}"),
        ("furniture.storage_card_cat", "+{0} {2} · ×{1} trong kho", "+{0} {2} · ×{1} in storage"),
            ("furniture.msg_unknown", "Không tìm thấy món này.", "Item not found."),
            ("furniture.msg_functional", "Bàn, bếp, thu ngân không bán và không cất.", "Tables, kitchen and cashier cannot be bought or stored."),
            ("furniture.msg_unsaved", "Cảnh báo: chưa lưu được, game sẽ thử lưu lại sau.", "Warning: could not save, the game will try again later."),
        };
    }
}
