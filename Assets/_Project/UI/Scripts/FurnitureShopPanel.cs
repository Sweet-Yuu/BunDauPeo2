using BunDauPeo.Core;
using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Cửa hàng nội thất (spec Nội thất mục 6): mua bằng Coin; "Mua cất kho" hoặc "Mua và đặt" (đóng hộp, vào chế độ đặt).
    public class FurnitureShopPanel : FurniturePopupBase
    {
        protected override void HookCard(int index, FurnitureCard card)
        {
            card.Primary.onClick.AddListener(() => Buy(PageOffset + index, false));
            card.Secondary.onClick.AddListener(() => Buy(PageOffset + index, true));
        }

        protected override void BindCard(FurnitureDefinition def, FurnitureCard card)
        {
            var owned = Service.Furniture.OwnedCount(def.Id);
            card.Name.text = def.DisplayName;
            card.Info.text = FurnitureViewText.ShopCard(def, owned);
            card.Cost.text = UiText.Format("furniture.coin", def.CoinCost);
            // Món chưa đủ cấp: mờ, ghi "Cần Lv X" thay giá, nút tắt.
            var locked = def.RequiredPlayerLevel > PlayerLevel;
            if (locked)
            {
                card.Cost.text = UiText.Format("furniture.need_level", def.RequiredPlayerLevel);
                if (card.Icon != null) card.Icon.color = new UnityEngine.Color(def.Tint.r, def.Tint.g, def.Tint.b, 0.35f);
            }

            var canBuy = !locked && owned < def.MaxOwned && Wallet.CanAfford(new CurrencyAmount(CurrencyType.Coin, def.CoinCost));
            card.Primary.interactable = canBuy;
            card.Secondary.interactable = canBuy;
        }

        // Public để test bấm thẳng; index là thứ tự món trang trí của catalog.
        public void Buy(int index, bool place)
        {
            if (Service == null || index < 0 || index >= Items.Count) return;

            var def = Items[index];
            var result = Service.Furniture.Buy(def.Id, place);
            Say(FurnitureViewText.Status(result.Status, result.Saved, bought: !place));
            Refresh();
            // Lưu lỗi thì giữ hộp mở để người chơi đọc báo lỗi (L-003).
            if (place && result.Status == FurnitureStatus.Success && result.Saved) CloseAndPlace(def.Id);
        }
    }
}
