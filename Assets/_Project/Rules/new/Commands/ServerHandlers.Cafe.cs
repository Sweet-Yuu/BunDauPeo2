#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    [Serializable]
    public class CollectPayload
    {
        public long Taken;
    }

    [Serializable]
    public class SellDishesPayload
    {
        // Coin đã cộng thật; có thể ít hơn máy ước tính (món đã hết hoặc đã sang ngày).
        public long Coin;
    }

    [Serializable]
    public class FishStartPayload
    {
        public string Ticket = "";
        public string ItemId = "";
    }

    [Serializable]
    public class SellFishPayload
    {
        public long Coin;
    }

    // Lệnh quán + farm (spec Quán 5.3): tính thời gian đã trôi một lần rồi chạy luật.
    public static partial class ServerHandlers
    {
        public const int MaxDevSkipSeconds = 7 * 24 * 3600;

        public static HandlerOutcome BuildBuilding(ServerState s, GameData data, ServerContext ctx, string id)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            var code = CafeRules.Build(s, data, ctx.NowUtc, id);
            if (code != CommandCode.Ok) return HandlerOutcome.Reject(code);
            // Mỗi công trình chỉ xây được một lần nên quà cũng chỉ trao một lần.
            var building = data.Cafe.Buildings.Find(b => b.Id == id);
            InventoryRules.Grant(s, data, new[] { new ItemCount(building.ItemId, building.FirstBuildGift) }, MailSourceBuild, id, ctx);
            return HandlerOutcome.Ok(s);
        }

        public static HandlerOutcome UpgradeBuilding(ServerState s, GameData data, ServerContext ctx, string id, int targetLevel)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, CafeRules.Upgrade(s, data, ctx.NowUtc, id, targetLevel));
        }

        public static HandlerOutcome SpeedUpBuilding(ServerState s, GameData data, ServerContext ctx, string id, long confirmedGem)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, CafeRules.SpeedUp(s, data, ctx.NowUtc, id, confirmedGem));
        }

        public static HandlerOutcome CollectBuilding(ServerState s, GameData data, ServerContext ctx, string id)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, CafeRules.Collect(s, data, ctx.NowUtc, id, out var taken), new CollectPayload { Taken = taken });
        }

        public static HandlerOutcome CookDish(ServerState s, GameData data, ServerContext ctx, int slot, string dishId, int count)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, CafeRules.Cook(s, data, ctx.NowUtc, slot, dishId, count));
        }

        // Máy chạy ngầm và không báo người chơi, nên không từ chối: món không có thật thì trả 0 Coin.
        public static HandlerOutcome SellDishes(ServerState s, GameData data, ServerContext ctx, List<ItemCount> sold)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return HandlerOutcome.Ok(s, new SellDishesPayload { Coin = CafeRules.Sell(s, data, ctx.NowUtc, sold) });
        }

        public static HandlerOutcome UnlockFloor(ServerState s, GameData data, ServerContext ctx, int floor)
        {
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return Done(s, CafeRules.UnlockFloor(s, data, floor));
        }

        public static HandlerOutcome DevSkipCafeTime(ServerState s, GameData data, ServerContext ctx, int seconds)
        {
            if (seconds < 1 || seconds > MaxDevSkipSeconds) return HandlerOutcome.Reject(CommandCode.Invalid);
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            CafeRules.SkipTime(s, ctx.NowUtc, seconds);
            CafeRules.Settle(s, data, ctx.NowUtc, ctx.NewId);
            return HandlerOutcome.Ok(s);
        }

        // Lên cấp như thật, có Coin và lọ EXP thưởng: để thử điều kiện cấp của công trình và mèo khách.
        public static HandlerOutcome DevAddPlayerLevels(ServerState s, GameData data, ServerContext ctx, int levels)
        {
            if (levels < 1 || levels > data.Leveling.MaxPlayerLevel) return HandlerOutcome.Reject(CommandCode.Invalid);
            for (var i = 0; i < levels; i++)
            {
                var level = PlayerLevelRules.LevelOf(s.PlayerExp, data.Leveling);
                if (level >= data.Leveling.MaxPlayerLevel) break;
                PlayerLevelRules.AddExp(s, data, ctx, data.Leveling.ExpToNext[level - 1], out _, new List<ItemCount>());
            }

            return HandlerOutcome.Ok(s);
        }

        static HandlerOutcome Done(ServerState s, CommandCode code, object payload = null) =>
            code == CommandCode.Ok ? HandlerOutcome.Ok(s, payload) : HandlerOutcome.Reject(code);
    }
}
