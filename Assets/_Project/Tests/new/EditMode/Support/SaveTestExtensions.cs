using System;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;

namespace BunDauPeo.Tests
{
    // Đặt thẳng phần do server giữ (Coin, Gem, EXP, mảnh) cho test không chạy lệnh; test có server thì đặt cả Server.State.
    internal static class SaveTestExtensions
    {
        public static void Grant(this Wallet wallet, CurrencyType type, long amount) => wallet.Set(type, wallet.Get(type) + amount);

        // Như server cộng EXP rồi máy áp state.
        public static void GainExp(this PlayerLevelService level, PlayerSave save, long exp)
        {
            save.PlayerExp += exp;
            level.NotifyStateApplied();
        }

        public static void SetFragments(this PlayerSave save, string characterId, long count)
        {
            save.Items.RemoveAll(line => line.Id == FragmentItems.Id(characterId));
            if (count > 0) save.Items.Add(new ItemCount(FragmentItems.Id(characterId), count));
        }

        // Đứng thay FurniturePurchase: server đồng ý và trừ Coin theo catalog.
        public static Func<string, Task<FurnitureStatus>> PayFrom(this Wallet wallet, RestaurantConfig config) => id =>
        {
            config.Furniture.TryGet(id, out var def);
            wallet.Grant(CurrencyType.Coin, -def.CoinCost);
            return Task.FromResult(FurnitureStatus.Success);
        };
    }
}
