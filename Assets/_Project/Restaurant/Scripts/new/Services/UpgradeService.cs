using System;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    public enum UpgradeBuyStatus { Success, UnknownUpgrade, InvalidUpgrade, MaxLevel, NotEnoughCurrency, LevelTooLow, Unavailable }

    public sealed class UpgradeBuyResult
    {
        public UpgradeBuyStatus Status;
        public int NewLevel;
    }

    public sealed class UpgradeService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly UpgradeCatalog _catalog;
        // null = không đòi cấp người chơi (test cũ, màn không có hệ cấp).
        private readonly Func<int> _playerLevel;

        public UpgradeService(PlayerSave save, Wallet wallet, UpgradeCatalog catalog, Func<int> playerLevel = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _playerLevel = playerLevel;
        }

        // Lấy dòng cao nhất như RestaurantProfile, để hai nơi không bao giờ lệch nhau khi save có dòng trùng.
        public int GetLevel(string id)
        {
            var level = 0;
            foreach (var entry in _save.Upgrades)
                if (entry.UpgradeId == id && entry.Level > level) level = entry.Level;
            return level;
        }

        // shortcut: 6 nâng cấp quán không bán nữa (Coin là của server, chưa có lệnh trừ cho chúng), luôn trả thất bại và không trừ gì; xoá cùng bảng khi Quán v2 thay.
        public UpgradeBuyResult TryBuy(string id)
        {
            var status = CheckBuy(id);
            return new UpgradeBuyResult { Status = status == UpgradeBuyStatus.Success ? UpgradeBuyStatus.Unavailable : status, NewLevel = GetLevel(id) };
        }

        // Kiểm tra quyền mua nâng cấp (không thực hiện giao dịch); trả về status tương tự TryBuy nhưng chỉ đọc.
        public UpgradeBuyStatus CheckBuy(string id)
        {
            if (!_catalog.TryGet(id, out var upgrade)) return UpgradeBuyStatus.UnknownUpgrade;
            var level = GetLevel(id);
            if (upgrade.Validate().Count > 0) return UpgradeBuyStatus.InvalidUpgrade;
            if (level >= upgrade.MaxLevel) return UpgradeBuyStatus.MaxLevel;

            if (_playerLevel != null && upgrade.Levels[level].RequiredPlayerLevel > _playerLevel()) return UpgradeBuyStatus.LevelTooLow;

            var cost = upgrade.Levels[level].Cost;
            if (!_wallet.CanAfford(cost)) return UpgradeBuyStatus.NotEnoughCurrency;
            return UpgradeBuyStatus.Success;
        }
    }
}
