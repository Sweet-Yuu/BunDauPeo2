using System;
using System.Collections.Generic;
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

        // Đứng thay server: ghi thêm một món đã mua rồi máy nhận về.
        public static void ReceiveBought(this PlayerSave save, string id)
        {
            var bought = new List<ItemCount>(save.Furniture.BoughtReceived);
            var at = bought.FindIndex(b => b.Id == id);
            if (at < 0) bought.Add(new ItemCount(id, 1));
            else bought[at] = new ItemCount(id, bought[at].Count + 1);
            save.Furniture.Receive(bought);
        }

        // Đứng thay FurniturePurchase: server đồng ý, trừ Coin theo catalog và trao món.
        public static Func<string, Task<FurnitureStatus>> PayFrom(this Wallet wallet, RestaurantConfig config, PlayerSave save) => id =>
        {
            config.Furniture.TryGet(id, out var def);
            wallet.Grant(CurrencyType.Coin, -def.CoinCost);
            save.ReceiveBought(id);
            return Task.FromResult(FurnitureStatus.Success);
        };
    }
}
