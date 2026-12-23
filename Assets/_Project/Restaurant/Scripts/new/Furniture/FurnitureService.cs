using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    public enum FurnitureStatus
    {
        Success,
        UnknownFurniture,
        // Món chức năng (bàn, bếp, thu ngân): không bán, không cất.
        Functional,
        MaxOwned,
        NotEnoughCurrency,
        // Mua và đặt khi sàn hết chỗ: món đã mua và nằm trong kho. Place thì không đặt được.
        NoRoom,
        NoneInStorage,
        InvalidPlacement,
        NothingToStore,
        // Chưa đủ cấp người chơi để mua món (FurnitureDefinition.RequiredPlayerLevel).
        LevelTooLow,
        // Quà cốt truyện: không mua được (chỉ nhận qua Grant).
        NotForSale,
        // Lệnh mua không tới được server hoặc phiên hỏng: không đổi gì.
        Offline,
    }

    public enum FurnitureAction { Bought, Placed, PickedUp }

    public sealed class FurnitureResult
    {
        public FurnitureStatus Status;
        public bool Saved;
    }

    // Mua, đặt, dời, xoay, cất nội thất (spec Nội thất 7.2). Không giữ bản sao: đọc PlayerSave.Furniture mỗi lần (D-005).
    // `index` của Move/Rotate/Store là vị trí trong Layout() lúc gọi; view lấy lại Layout() sau mỗi Changed.
    public sealed class FurnitureService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly RestaurantConfig _config;
        private readonly Func<int> _tableCount;
        private readonly Func<bool> _persist;
        // null = sàn cũ cố định Size/YardDepth và không đòi cấp (test cũ).
        private readonly Func<int> _playerLevel;
        private readonly Func<string, Task<FurnitureStatus>> _pay;

        public event Action Changed;

        // Một việc người chơi vừa làm thành công (cho âm/hiệu ứng); Changed gộp cả mua, đặt, nhấc, làm tươi nên không dùng được.
        public event Action<FurnitureAction> Acted;

        // pay trừ Coin trên server theo id món (FurniturePurchase.PayAsync); null = không mua được (chỉ đọc bố cục).
        public FurnitureService(PlayerSave save, Wallet wallet, RestaurantConfig config, Func<int> tableCount, Func<bool> persist,
            Func<int> playerLevel = null, Func<string, Task<FurnitureStatus>> pay = null)
        {
            _playerLevel = playerLevel;
            _pay = pay ?? (_ => Task.FromResult(FurnitureStatus.Offline));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _tableCount = tableCount ?? throw new ArgumentNullException(nameof(tableCount));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            if (config.Furniture == null) throw new ArgumentException("Config has no furniture catalog.", nameof(config));
        }

        public FurnitureCatalog Catalog => _config.Furniture;

        // Cấp phát danh sách mới mỗi lần; view giữ bản chụp và gọi lại sau Changed.
        public List<PlacedFurniture> Layout() => FurnitureLayout.Resolve(_save, _config, Catalog, _tableCount(), MainSize, YardDepth, MainRows);

        // Cạnh sàn chính và độ sâu sân theo cấp người chơi hiện tại (spec 5.3 / 5.6.1).
        public int MainSize => _playerLevel == null ? FurnitureLayout.Size : FurnitureLayout.MainSizeForLevel(_playerLevel());
        // Số hàng sàn chính: bằng MainSize tới Lv14, 10 từ Lv15 (sàn 15×10).
        public int MainRows => _playerLevel == null ? FurnitureLayout.Size : FurnitureLayout.MainRowsForLevel(_playerLevel());
        public int YardDepth => _playerLevel == null ? FurnitureLayout.YardDepth : FurnitureLayout.YardDepthForLevel(_playerLevel());

        public float DecorPoints => PlacedPoints(QualityCategory.Decor);
        public double CleaningPerSecond => FurnitureLayout.PlacedCleaning(_save, _config);
        public float PlacedPoints(QualityCategory category) => FurnitureLayout.PlacedPoints(_save, _config, category);

        public int OwnedCount(string id) => FurnitureLayout.OwnedCount(_save, id);

        public int PlacedCount(string id)
        {
            var count = 0;
            foreach (var p in Layout())
                if (p.Def.Id == id) count++;
            return count;
        }

        public int StorageCount(string id) => OwnedCount(id) - PlacedCount(id);

        // Kiểm tra điều kiện mua món (không thực hiện giao dịch); trạng thái trả về tương tự Buy nhưng chỉ đọc.
        public FurnitureStatus CheckBuy(string id)
        {
            if (!Catalog.TryGet(id, out var def)) return FurnitureStatus.UnknownFurniture;
            if (def.IsFunctional) return FurnitureStatus.Functional;
            if (def.StoryGift) return FurnitureStatus.NotForSale;
            if (OwnedCount(id) >= def.MaxOwned) return FurnitureStatus.MaxOwned;
            if (_playerLevel != null && def.RequiredPlayerLevel > _playerLevel()) return FurnitureStatus.LevelTooLow;
            var cost = new CurrencyAmount(CurrencyType.Coin, def.CoinCost);
            if (!_wallet.CanAfford(cost)) return FurnitureStatus.NotEnoughCurrency;
            return FurnitureStatus.Success;
        }

        // Kiểm tra món có thể đặt vào kho không (chỉ kiểm tra có món trong kho và chỗ trống).
        public FurnitureStatus CheckPlace(string id)
        {
            if (!Catalog.TryGet(id, out var def)) return FurnitureStatus.UnknownFurniture;
            if (def.IsFunctional) return FurnitureStatus.Functional;
            if (def.StoryGift) return FurnitureStatus.NotForSale;
            if (StorageCount(id) <= 0) return FurnitureStatus.NoneInStorage;
            // Kiểm tra có chỗ trống trên sàn theo định dạng món.
            var layout = Layout();
            if (!FurnitureLayout.TryFirstFreeNear(layout, _config, def, 0, out _, MainSize, YardDepth, MainRows)) return FurnitureStatus.NoRoom;
            return FurnitureStatus.Success;
        }

        // Báo view vẽ lại khi bố cục đổi mà không qua service (số bàn đổi).
        public void Refresh() => Changed.SafeInvoke();

        // Server trừ Coin trước; chỉ khi thành công mới thêm món vào save (spec Item 7.3).
        public async Task<FurnitureResult> BuyAsync(string id, bool place)
        {
            var check = CheckBuy(id);
            if (check != FurnitureStatus.Success) return Failure(check);
            var paid = await _pay(id);
            if (paid != FurnitureStatus.Success) return Failure(paid);

            Catalog.TryGet(id, out var def);
            SetOwned(id, OwnedCount(id) + 1);
            var status = FurnitureStatus.Success;
            if (place)
            {
                var layout = Layout();
                if (TryFirstFree(layout, def, out var cell, out var rotation))
                {
                    layout.Add(new PlacedFurniture(def, 0, cell.x, cell.y, rotation));
                    Commit(layout);
                }
                else status = FurnitureStatus.NoRoom;
            }

            return Acted_(FurnitureAction.Bought, Done(status));
        }

        // Tặng một món (quà cốt truyện): vào Kho, không tốn gì; false nếu id lạ, món chức năng hoặc đã đủ MaxOwned.
        public bool Grant(string id)
        {
            if (!Catalog.TryGet(id, out var def) || def.IsFunctional || OwnedCount(id) >= Math.Max(1, def.MaxOwned)) return false;

            SetOwned(id, OwnedCount(id) + 1);
            Done(FurnitureStatus.Success);
            return true;
        }

        // Thử hướng gốc rồi xoay 90° trước khi báo hết chỗ (kệ 2×1 có thể vừa khi đứng dọc).
        private bool TryFirstFree(IReadOnlyList<PlacedFurniture> layout, FurnitureDefinition def, out Vector2Int cell, out int rotation)
        {
            rotation = 0;
            if (FurnitureLayout.TryFirstFreeNear(layout, _config, def, 0, out cell, MainSize, YardDepth, MainRows)) return true;
            rotation = 1;
            return FurnitureLayout.TryFirstFreeNear(layout, _config, def, 1, out cell, MainSize, YardDepth, MainRows);
        }

        public FurnitureResult Place(string id)
        {
            if (!Catalog.TryGet(id, out var def)) return Failure(FurnitureStatus.UnknownFurniture);
            if (def.IsFunctional) return Failure(FurnitureStatus.Functional);

            var layout = Layout();
            var placed = 0;
            foreach (var p in layout)
                if (p.Def.Id == id) placed++;
            if (OwnedCount(id) - placed <= 0) return Failure(FurnitureStatus.NoneInStorage);
            if (!TryFirstFree(layout, def, out var cell, out var rotation)) return Failure(FurnitureStatus.NoRoom);

            layout.Add(new PlacedFurniture(def, 0, cell.x, cell.y, rotation));
            Commit(layout);
            return Acted_(FurnitureAction.Placed, Done(FurnitureStatus.Success));
        }

        public FurnitureResult Move(int index, int col, int row)
        {
            var layout = Layout();
            if (index < 0 || index >= layout.Count) return Failure(FurnitureStatus.UnknownFurniture);
            var p = layout[index];
            if (!FurnitureLayout.CanPlace(layout, _config, p.Def, col, row, p.Rotation, index, MainSize, YardDepth, MainRows)) return Failure(FurnitureStatus.InvalidPlacement);

            layout[index] = p.At(col, row, p.Rotation);
            Commit(layout);
            return Acted_(FurnitureAction.Placed, Done(FurnitureStatus.Success));
        }

        // Lưu một lần vị trí + hướng của nháp (Xong ở món): hợp lệ cả hai cùng lúc, nên không tách thành Move rồi Rotate.
        public FurnitureResult Reposition(int index, int col, int row, int rotation)
        {
            var layout = Layout();
            if (index < 0 || index >= layout.Count) return Failure(FurnitureStatus.UnknownFurniture);
            var p = layout[index];
            if (!FurnitureLayout.CanPlace(layout, _config, p.Def, col, row, rotation & 1, index, MainSize, YardDepth, MainRows)) return Failure(FurnitureStatus.InvalidPlacement);

            layout[index] = p.At(col, row, rotation);
            Commit(layout);
            return Acted_(FurnitureAction.Placed, Done(FurnitureStatus.Success));
        }

        public FurnitureResult Rotate(int index)
        {
            var layout = Layout();
            if (index < 0 || index >= layout.Count) return Failure(FurnitureStatus.UnknownFurniture);
            if (!FurnitureLayout.TryRotate(layout, _config, index, MainSize, YardDepth, MainRows)) return Failure(FurnitureStatus.InvalidPlacement);

            Commit(layout);
            return Done(FurnitureStatus.Success);
        }

        // Cất về kho: mất điểm trang trí của món đó. Món chức năng không cất được.
        public FurnitureResult Store(int index)
        {
            var layout = Layout();
            if (index < 0 || index >= layout.Count) return Failure(FurnitureStatus.UnknownFurniture);
            if (layout[index].Def.IsFunctional) return Failure(FurnitureStatus.Functional);

            layout.RemoveAt(index);
            Commit(layout);
            return Acted_(FurnitureAction.PickedUp, Done(FurnitureStatus.Success));
        }

        public FurnitureResult StoreAllDecor()
        {
            var layout = Layout();
            if (layout.RemoveAll(p => !p.Def.IsFunctional) == 0) return Failure(FurnitureStatus.NothingToStore);

            Commit(layout);
            return Acted_(FurnitureAction.PickedUp, Done(FurnitureStatus.Success));
        }

        private FurnitureResult Acted_(FurnitureAction action, FurnitureResult result)
        {
            // Mua xong nhưng hết chỗ đặt vẫn là đã mua (món vào Kho).
            if (result.Status == FurnitureStatus.Success || (action == FurnitureAction.Bought && result.Status == FurnitureStatus.NoRoom)) Acted.SafeInvoke(action);
            return result;
        }

        // Ghi bố cục vào save: món trang trí đánh lại số thứ tự theo loại; vị trí của id lạ (catalog đã đổi) được giữ nguyên.
        private void Commit(List<PlacedFurniture> layout)
        {
            var placed = _save.Furniture.Placed;
            var unknown = placed.FindAll(p => !Catalog.TryGet(p.DefId, out _));
            placed.Clear();
            var decorIndex = new Dictionary<string, int>();
            foreach (var p in layout)
            {
                var index = p.Index;
                if (!p.Def.IsFunctional)
                {
                    decorIndex.TryGetValue(p.Def.Id, out index);
                    decorIndex[p.Def.Id] = index + 1;
                }

                placed.Add(new FurniturePlacement { DefId = p.Def.Id, Index = index, Col = p.Col, Row = p.Row, Rotation = p.Rotation });
            }

            placed.AddRange(unknown);
        }

        private void SetOwned(string id, int count)
        {
            var owned = _save.Furniture.Owned;
            var entry = new FurnitureOwned { DefId = id, Count = count };
            var index = owned.FindIndex(e => e.DefId == id);
            if (index < 0) owned.Add(entry);
            else owned[index] = entry;
        }

        // Lưu lỗi thì giữ nguyên bộ nhớ và không hoàn tiền; OnApplicationPause/Quit sẽ thử lưu lại.
        private FurnitureResult Done(FurnitureStatus status)
        {
            Changed.SafeInvoke();
            return new FurnitureResult { Status = status, Saved = _persist() };
        }

        private static FurnitureResult Failure(FurnitureStatus status) => new() { Status = status, Saved = false };
    }
}
