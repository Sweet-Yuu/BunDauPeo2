using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Cửa hàng nội thất (spec Nội thất mục 6): mua bằng Coin; "Mua cất kho" hoặc "Mua và đặt" (đóng hộp, vào chế độ đặt).
    public class FurnitureShopPanel : FurniturePopupBase
    {
        // Mở từ chế độ Xây của quán mới: bán đồ của khu đang xem, "Mua và đặt" đưa món cho chế độ Xây. null = quán cũ.
        private Action<string> _placeInCafe;
        private FurniturePlace _section;

        public void OpenFor(FurniturePlace section, Action<string> place)
        {
            _section = section;
            _placeInCafe = place;
            Open();
        }

        // Đóng hộp là hết nối với chế độ Xây: lần mở sau từ quán cũ bán đủ mọi món.
        public override void Close()
        {
            base.Close();
            _placeInCafe = null;
            _section = default;
        }

        protected override List<FurnitureDefinition> SourceItems() => FurnitureViewText.ShopItems(Service.Furniture.Catalog, _section);

        // Chân hộp đếm chỗ đặt của quán cũ, không nói gì về quán mới.
        protected override bool ShowFooter => _placeInCafe == null;

        protected override void HookCard(int index, FurnitureCard card)
        {
            card.Primary.onClick.AddListener(() => Buy(PageOffset + index, false));
            card.Secondary.onClick.AddListener(() => Buy(PageOffset + index, true));
        }

        protected override void BindCard(FurnitureDefinition def, FurnitureCard card)
        {
            var status = Service.Furniture.CheckBuy(def.Id);
            card.Name.text = def.DisplayName;
            card.Info.text = FurnitureViewText.ShopCard(def, Service.Furniture.OwnedCount(def.Id));
            card.Cost.text = UiText.Format("furniture.coin", def.CoinCost);
            // Món chưa đủ cấp: mờ, ghi "Cần Lv X" thay giá, nút tắt.
            if (status == FurnitureStatus.LevelTooLow)
            {
                card.Cost.text = UiText.Format("furniture.need_level", def.RequiredPlayerLevel);
            }
            else if (status == FurnitureStatus.MaxOwned || status == FurnitureStatus.NotEnoughCurrency)
            {
                card.Cost.text = UiText.Format("furniture.need_coin", def.CoinCost);
            }

            // Trang trí mở theo cấp người chơi: server từ chối mọi món khi chưa mở.
            var locked = FeatureGate.LockedHint(FeatureRules.Decor);
            if (locked != "") card.Cost.text = locked;
            var canBuy = status == FurnitureStatus.Success && locked == "";
            card.Primary.interactable = canBuy;
            card.Secondary.interactable = canBuy;
        }

        // Public để test bấm thẳng; index là thứ tự món trang trí của catalog.
        public async void Buy(int index, bool place)
        {
            if (Service == null || index < 0 || index >= Items.Count) return;

            var def = Items[index];
            var placeInCafe = _placeInCafe;
            FurnitureResult result;
            try
            {
                result = await Service.Furniture.BuyAsync(def.Id, place && placeInCafe == null);
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                return;
            }

            // Hộp bị tắt trong lúc chờ server: món đã vào kho, không còn gì để vẽ.
            if (this == null || Service == null) return;
            Say(FurnitureViewText.Status(result.Status, result.Saved, bought: !place));
            Refresh();
            if (place && placeInCafe != null)
            {
                if (result.Status != FurnitureStatus.Success) return;
                Close();
                placeInCafe(def.Id);
                return;
            }

            // Lưu lỗi thì giữ hộp mở để người chơi đọc báo lỗi (L-003).
            if (place && result.Status == FurnitureStatus.Success && result.Saved) CloseAndPlace(def.Id);
        }
    }
}
