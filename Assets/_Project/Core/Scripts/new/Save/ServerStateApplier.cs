using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Cầu nối PlayerSave (máy) ↔ ServerState (server giữ, spec con 4.3): server là bản chính của mọi field ở Apply.
    public static class ServerStateApplier
    {
        // Chép các field server giữ vào save; Balances chỉ có Coin và Gem nên thay cả danh sách (bỏ luôn loại tiền cũ).
        public static void Apply(PlayerSave save, ServerState state)
        {
            save.Balances = new List<CurrencyAmount>();
            if (state.Coin > 0) save.Balances.Add(new CurrencyAmount(CurrencyType.Coin, state.Coin));
            if (state.Gem > 0) save.Balances.Add(new CurrencyAmount(CurrencyType.Gem, state.Gem));
            save.OwnedCharacterIds = new List<string>(state.OwnedCharacterIds);
            save.Items = new List<ItemCount>(state.Items);
            save.RewardMails = state.RewardMails.ConvertAll(m => m.Clone());
            save.PlayerExp = state.PlayerExp;
            save.CharacterLevels = new List<CharacterLevelEntry>(state.CharacterLevels);
            save.StarUps = new List<StarUpEntry>(state.StarUps);
            save.GachaPity = new List<PityEntry>(state.GachaPity);
            save.GachaHistory = new List<GachaHistoryEntry>(state.Clone().GachaHistory);
            ServerHandlers.TrimHistory(save.GachaHistory);
            save.Stamina = new StaminaState { Current = state.Stamina.Current, AnchorUtcTicks = state.Stamina.AnchorUtcTicks };
            save.ClearedStages = new List<string>(state.ClearedStages);
            save.StageStars = new List<StageStar>(state.StageStars);
            save.Missions = (state.Missions ?? new MissionState()).Clone();
            save.Furniture.Receive(state.FurnitureBought);
            save.Cafe = (state.Cafe ?? new CafeState()).Clone();
            save.TutorialsDone = new List<string>(state.TutorialsDone);
        }

        // Ngược lại của Apply, cho LocalGameServer.Seed: bản đệm đầy đủ thành state (Revision 0, chưa có phiên).
        public static ServerState FromSave(PlayerSave save)
        {
            long coin = 0, gem = 0;
            foreach (var b in save.Balances)
            {
                if (b.Type == CurrencyType.Gem) gem += b.Amount;
                if (b.Type == CurrencyType.Coin) coin += b.Amount;
            }

            var state = new ServerState
            {
                Gem = gem,
                Coin = coin,
                PlayerExp = save.PlayerExp,
                CharacterLevels = new List<CharacterLevelEntry>(save.CharacterLevels),
                RewardMails = new List<RewardMail>(save.RewardMails),
                OwnedCharacterIds = new List<string>(save.OwnedCharacterIds),
                Items = new List<ItemCount>(save.Items),
                StarUps = new List<StarUpEntry>(save.StarUps),
                GachaPity = new List<PityEntry>(save.GachaPity),
                GachaHistory = new List<GachaHistoryEntry>(save.GachaHistory.ConvertAll(HistoryToTicks)),
                Stamina = new StaminaState { Current = save.Stamina.Current, AnchorUtcTicks = save.Stamina.AnchorUtcTicks },
                ClearedStages = new List<string>(save.ClearedStages),
                StageStars = new List<StageStar>(save.StageStars),
                Missions = (save.Missions ?? new MissionState()).Clone(),
                FurnitureBought = new List<ItemCount>(save.Furniture.BoughtReceived),
                Cafe = (save.Cafe ?? new CafeState()).Clone(),
                TutorialsDone = new List<string>(save.TutorialsDone),
            };
            ServerHandlers.TrimHistory(state.GachaHistory);
            return state.Clone();
        }

        // Đợt 1 ghi giây Unix (~1,7 tỉ); ticks của mọi ngày sau năm 0001 đều lớn hơn 1e11 nhiều. Dưới ngưỡng là giây.
        private const long SecondsBelow = 100_000_000_000L;

        private static GachaHistoryEntry HistoryToTicks(GachaHistoryEntry entry)
        {
            if (entry.Utc > 0 && entry.Utc < SecondsBelow) entry.Utc = DateTimeOffset.FromUnixTimeSeconds(entry.Utc).UtcTicks;
            return entry;
        }

        // Bản tải lên khoá save: không còn field server giữ, nên máy khác hay bản sửa tay không đổi được chúng.
        public static string ToUploadJson(PlayerSave save)
        {
            var copy = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            copy.Balances = new List<CurrencyAmount>();
            copy.Items = new List<ItemCount>();
            copy.RewardMails = new List<RewardMail>();
            copy.PlayerExp = 0;
            copy.CharacterLevels = new List<CharacterLevelEntry>();
            copy.OwnedCharacterIds = new List<string>();
            copy.StarUps = new List<StarUpEntry>();
            copy.GachaPity = new List<PityEntry>();
            copy.GachaHistory = new List<GachaHistoryEntry>();
            copy.Stamina = new StaminaState();
            copy.ClearedStages = new List<string>();
            copy.StageStars = new List<StageStar>();
            copy.Missions = new MissionState();
            copy.Cafe = new CafeState();
            copy.TutorialsDone = new List<string>();
            copy.UnsentWin = new UnsentWin();
            return JsonUtility.ToJson(copy);
        }

        // Bỏ khỏi đội, quán, avatar mọi id không còn sở hữu (save đợt 1 có nhân vật gacha mà server không biết). Trả có đổi gì không.
        public static bool PruneUnowned(PlayerSave save)
        {
            var owned = new HashSet<string>(save.OwnedCharacterIds);
            var changed = save.BattleTeam.RemoveAll(id => !owned.Contains(id)) > 0;
            changed |= save.Formation.RemoveAll(p => p == null || !owned.Contains(p.CharacterId)) > 0;
            changed |= save.RestaurantCast.RemoveAll(id => !owned.Contains(id)) > 0;
            changed |= save.CharacterLevels.RemoveAll(e => !owned.Contains(e.CharacterId)) > 0;
            if (!string.IsNullOrEmpty(save.AvatarCharacterId) && !owned.Contains(save.AvatarCharacterId))
            {
                save.AvatarCharacterId = "";
                changed = true;
            }
            return changed;
        }
    }
}
