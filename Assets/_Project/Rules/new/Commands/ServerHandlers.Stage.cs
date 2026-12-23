#nullable disable
using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Rules
{
    [Serializable]
    public class EnterStagePayload
    {
        public string Ticket = "";
        public int StaminaCost;
        // EXP người chơi = thể lực đã tốn (spec Item 7.1); Coin thưởng lên cấp server đã cộng vào state.
        public int PlayerLevelsGained;
        public long LevelUpCoin;
    }

    [Serializable]
    public class StageRewardPayload
    {
        public bool FirstClear;
        public long Gem;
        public long Coin;
        // Item đã vào kho / phần vượt trần đã vào một thư (Hộp quà).
        public List<ItemCount> Items = new();
        public List<ItemCount> Mailed = new();
        // Sao tốt nhất của màn sau lượt này (thua: 0).
        public int Stars;
    }

    // Màn, thể lực, reset. Handler nhận state đã là bản sao (CommandRunner); từ chối thì không để lại thay đổi nào trên state.
    public static partial class ServerHandlers
    {
        const int StageKindBattle = 0;
        const int StageKindStory = 1;

        public static HandlerOutcome EnterStage(ServerState s, GameData data, ServerContext ctx, string stageId, List<string> team)
        {
            var index = StageIndex(data, stageId);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            var stage = data.Stages[index];
            if (stage.Kind != StageKindBattle) return HandlerOutcome.Reject(CommandCode.WrongKind);
            if (!IsStageOpen(s, data, index)) return HandlerOutcome.Reject(CommandCode.Locked);
            if (team == null || team.Count == 0) return HandlerOutcome.Reject(CommandCode.EmptyTeam);
            if (team.Count > data.MaxTeamSize || new HashSet<string>(team).Count != team.Count)
                return HandlerOutcome.Reject(CommandCode.Invalid);
            foreach (var id in team)
                if (id == null || !s.OwnedCharacterIds.Contains(id)) return HandlerOutcome.Reject(CommandCode.NotOwned);

            // Chốt và trừ trên bản nháp: bị từ chối thì s không dính phần chốt hồi.
            var stamina = new StaminaState { Current = s.Stamina.Current, AnchorUtcTicks = s.Stamina.AnchorUtcTicks };
            var regen = data.Stamina.RegenSeconds <= 0 ? 0 : data.Stamina.RegenSeconds * TimeSpan.TicksPerSecond;
            if (!StaminaRules.TrySpend(stamina, stage.StaminaCost, ctx.NowUtc.Ticks, data.Stamina.Max, regen))
                return HandlerOutcome.Reject(CommandCode.NotEnoughStamina);

            s.Stamina = stamina;
            s.PendingTicket = ctx.NewId();
            s.PendingStageId = stageId;
            var levelUpCoin = PlayerLevelRules.AddExp(s, data, stage.StaminaCost, out var levels);
            return HandlerOutcome.Ok(s, new EnterStagePayload
            {
                Ticket = s.PendingTicket, StaminaCost = stage.StaminaCost, PlayerLevelsGained = levels, LevelUpCoin = levelUpCoin,
            });
        }

        const int MaxStars = 3;
        // Khoá chữ nguồn của thư vượt trần (máy dựng tiêu đề, spec Item 6.3).
        public const string MailSourceStage = "mail.source.stage";
        public const string MailSourceMission = "mail.source.mission";
        public const string MailSourceGift = "mail.source.gift";
        public const string MailSourceDev = "mail.source.dev";

        // stars là số client tự tính (như won): server tin, chỉ kẹp 1..3 khi thắng và giữ số cao nhất (kế hoạch Combat 2, Task 8 (g)).
        public static HandlerOutcome CompleteStage(ServerState s, GameData data, ServerContext ctx, string ticket, bool won, int stars = 0)
        {
            // Hai chuỗi rỗng không được coi là khớp.
            if (string.IsNullOrEmpty(ticket) || ticket != s.PendingTicket) return HandlerOutcome.Reject(CommandCode.TicketMismatch);
            var index = StageIndex(data, s.PendingStageId);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);

            s.PendingTicket = "";
            s.PendingStageId = "";
            if (!won) return HandlerOutcome.Ok(s, new StageRewardPayload());

            var stage = data.Stages[index];
            var first = !s.ClearedStages.Contains(stage.Id);
            var reward = first ? stage.FirstClear : stage.Repeat;
            // Id lạ chỉ có khi dữ liệu xuất hỏng (Validate chặn); từ chối trước bước đổi đầu tiên.
            var grant = InventoryRules.Grant(s, data, reward.Items, MailSourceStage, stage.Id, ctx);
            if (grant.UnknownItem) return HandlerOutcome.Reject(CommandCode.UnknownItem);
            s.Gem += reward.Gem;
            s.Coin += reward.Coin;
            if (first) s.ClearedStages.Add(stage.Id);
            MissionRules.RollDay(s.Missions, ctx.NowUtc);
            s.Missions.DailyWins = Math.Min(s.Missions.DailyWins + 1, MissionRules.CounterCap(data, MissionRules.CounterWins));
            var best = RecordStars(s, stage.Id, Math.Clamp(stars, 1, MaxStars));
            return HandlerOutcome.Ok(s, new StageRewardPayload
            {
                FirstClear = first, Gem = reward.Gem, Coin = reward.Coin, Items = grant.Stored, Mailed = grant.Mailed, Stars = best,
            });
        }

        // Ghi khi cao hơn số đã có; trả số tốt nhất sau lần này.
        static int RecordStars(ServerState s, string stageId, int stars)
        {
            var at = s.StageStars.FindIndex(e => e.Id == stageId);
            if (at < 0) s.StageStars.Add(new StageStar { Id = stageId, Stars = stars });
            else if (stars > s.StageStars[at].Stars) s.StageStars[at] = new StageStar { Id = stageId, Stars = stars };
            else return s.StageStars[at].Stars;
            return stars;
        }

        public static HandlerOutcome CompleteStory(ServerState s, GameData data, string stageId)
        {
            var index = StageIndex(data, stageId);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (data.Stages[index].Kind != StageKindStory) return HandlerOutcome.Reject(CommandCode.WrongKind);
            if (!IsStageOpen(s, data, index)) return HandlerOutcome.Reject(CommandCode.Locked);
            if (s.ClearedStages.Contains(stageId)) return HandlerOutcome.Reject(CommandCode.AlreadyCleared);

            s.ClearedStages.Add(stageId);
            return HandlerOutcome.Ok(s, null);
        }

        public static ServerState ResetState(GameData data, string keepSessionId, DateTime nowUtc)
        {
            var state = ServerState.NewGame(data);
            state.ActiveSessionId = keepSessionId;
            // Lượt báo Coin quán cũ tới muộn sau Reset không được dùng trần 10 phút của game mới (D-005).
            state.RestaurantCoinAnchorUtcTicks = nowUtc.Ticks;
            return state;
        }

        static int StageIndex(GameData data, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (var i = 0; i < data.Stages.Count; i++)
                if (data.Stages[i].Id == id) return i;
            return -1;
        }

        // Màn thứ i mở khi i = 0, màn i-1 đã qua, hoặc chính nó đã qua (chèn màn vào giữa không khoá lại người đã đi qua).
        static bool IsStageOpen(ServerState s, GameData data, int index)
        {
            if (index == 0 || s.ClearedStages.Contains(data.Stages[index].Id)) return true;
            return s.ClearedStages.Contains(data.Stages[index - 1].Id);
        }
    }
}
