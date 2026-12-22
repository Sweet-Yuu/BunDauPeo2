using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Kho nội thất (spec Nội thất mục 6): số trong kho = sở hữu − đang đặt; "Đặt" đóng hộp và vào chế độ đặt.
    public class FurnitureStoragePanel : FurniturePopupBase
    {
        protected override System.Collections.Generic.List<FurnitureDefinition> SourceItems() =>
            FurnitureViewText.StorageItems(Service.Furniture.Catalog, Service.Furniture.OwnedCount);

        protected override void HookCard(int index, FurnitureCard card) => card.Primary.onClick.AddListener(() => PlaceFromStorage(PageOffset + index));

        protected override void BindCard(FurnitureDefinition def, FurnitureCard card)
        {
            var status = Service.Furniture.CheckPlace(def.Id);
            card.Name.text = def.DisplayName;
            card.Info.text = FurnitureViewText.StorageCard(def, Service.Furniture.StorageCount(def.Id));
            card.Primary.interactable = status == FurnitureStatus.Success;
        }

        public void PlaceFromStorage(int index)
        {
            if (Service == null || index < 0 || index >= Items.Count) return;

            var def = Items[index];
            var result = Service.Furniture.Place(def.Id);
            Say(FurnitureViewText.Status(result.Status, result.Saved));
            Refresh();
            if (result.Status == FurnitureStatus.Success && result.Saved) CloseAndPlace(def.Id);
        }
    }
}
