#nullable disable
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Mèo khách (spec Quán 3.5): làm lần lượt Quests, xong hết thì tới nhiệm vụ ẩn (số thứ tự = Quests.Count).
    public static class GuestRules
    {
        // Khoá chữ nguồn của thư quà không vào hết kho (máy dựng tiêu đề).
        public const string MailSourceGuest = "mail.source.guest";

        public static CommandCode Deliver(ServerState s, GameData d, ServerContext c, string guestId, int questIndex)
        {
            var guest = d.Cafe.Guests.Find(g => g.Id == guestId);
            if (guest == null || questIndex < 0 || questIndex > guest.Quests.Count) return CommandCode.Invalid;
            var hidden = questIndex == guest.Quests.Count;
            if (hidden && !HasHidden(guest)) return CommandCode.Invalid;
            if (PlayerLevelRules.LevelOf(s.PlayerExp, d.Leveling) < guest.PlayerLevel) return CommandCode.NeedPlayerLevel;

            var progress = s.Cafe.Guests.Find(g => g.GuestId == guestId) ?? new GuestProgress { GuestId = guestId };
            if (hidden ? progress.HiddenDone : questIndex < progress.QuestsDone) return CommandCode.AlreadyClaimed;
            if (questIndex > progress.QuestsDone) return CommandCode.Locked;

            var quest = hidden ? guest.Hidden : guest.Quests[questIndex];
            // Quà hỏng dữ liệu thì từ chối trước khi lấy đồ.
            if (quest.RewardItems.Exists(r => InventoryRules.Find(d, r.Id) == null)) return CommandCode.UnknownItem;
            if (quest.Kind == (int)QuestKind.Battle)
            {
                if (!s.ClearedStages.Contains(quest.StageId)) return CommandCode.NotCleared;
            }
            else
            {
                if (!HasNeeds(s, quest)) return CommandCode.NotEnoughItems;
                foreach (var need in quest.Needs) InventoryRules.TryRemove(s, need.Id, need.Count);
            }

            s.Gem += quest.RewardGem;
            InventoryRules.Grant(s, d, quest.RewardItems, MailSourceGuest, guestId, c);
            if (hidden) progress.HiddenDone = true;
            else progress.QuestsDone++;
            if (!s.Cafe.Guests.Contains(progress)) s.Cafe.Guests.Add(progress);
            return CommandCode.Ok;
        }

        // Dấu "!" vàng hiện khi đủ mọi điều kiện của nhiệm vụ ẩn (trừ cấp người chơi, vì năm nhiệm vụ trước đã cần cấp đó).
        public static bool HiddenReady(ServerState s, GuestData g)
        {
            var progress = s.Cafe.Guests.Find(x => x.GuestId == g.Id);
            if (progress == null || progress.HiddenDone || progress.QuestsDone < g.Quests.Count || !HasHidden(g)) return false;
            return g.Hidden.Kind == (int)QuestKind.Battle ? s.ClearedStages.Contains(g.Hidden.StageId) : HasNeeds(s, g.Hidden);
        }

        // Ải của mèo khách chỉ mở khi đúng là nhiệm vụ đang làm.
        public static bool CanEnterQuestStage(ServerState s, GameData d, string stageId)
        {
            foreach (var g in d.Cafe.Guests)
            {
                if (PlayerLevelRules.LevelOf(s.PlayerExp, d.Leveling) < g.PlayerLevel) continue;
                var progress = s.Cafe.Guests.Find(x => x.GuestId == g.Id);
                var done = progress?.QuestsDone ?? 0;
                var current = done < g.Quests.Count ? g.Quests[done] : progress is { HiddenDone: true } ? null : g.Hidden;
                if (current != null && IsBattle(current, stageId)) return true;
            }

            return false;
        }

        public static bool IsQuestStage(GameData d, string stageId) =>
            d.Cafe.Guests.Exists(g => IsBattle(g.Hidden, stageId) || g.Quests.Exists(q => IsBattle(q, stageId)));

        static bool IsBattle(QuestData q, string stageId) =>
            !string.IsNullOrEmpty(stageId) && q.Kind == (int)QuestKind.Battle && q.StageId == stageId;

        static bool HasHidden(GuestData g) => g.Hidden.Needs.Count > 0 || g.Hidden.StageId != "";

        // Cùng một thứ ghi hai dòng thì phải đủ cho cả hai.
        static bool HasNeeds(ServerState s, QuestData quest)
        {
            var needs = new List<ItemCount>();
            foreach (var need in quest.Needs) InventoryRules.Merge(needs, need.Id, need.Count);
            return needs.TrueForAll(n => InventoryRules.Count(s, n.Id) >= n.Count);
        }
    }
}
