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
        public List<ItemCount> LevelUpItems = new();
        // Hạt giống và đội (cấp, sao server điền) để máy dựng đúng trận mà server sẽ chơi lại (spec Trận cờ 5.4).
        public uint Seed;
        public List<ChessPlacement> Team = new();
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
        // Tách Gem/Coin/Items ở trên theo nguồn (spec Trận cờ 8): Cố định mỗi lần thắng, Một lần chỉ có ở lần đầu (sau đó rỗng).
        public RewardData Fixed = new();
        public RewardData Once = new();
        // Phần Ngẫu nhiên vừa tung được ở trận này.
        public RewardData Lucky = new();
        // Chỉ lệnh quét dùng: thể lực đã tốn và lên cấp như lúc vào trận.
        public int StaminaCost;
        public int PlayerLevelsGained;
        public long LevelUpCoin;
        public List<ItemCount> LevelUpItems = new();
    }

    // Màn, thể lực, reset. Handler nhận state đã là bản sao (CommandRunner); từ chối thì không để lại thay đổi nào trên state.
    public static partial class ServerHandlers
    {
        const int StageKindBattle = 0;
        const int StageKindStory = 1;

        // Vé quét (spec Trận cờ 8).
        public const string SweepTicketId = "item_sweep_ticket";
        // Khoá chữ nguồn của thư vượt trần (máy dựng tiêu đề, spec Item 6.3).
        public const string MailSourceStage = "mail.source.stage";
        public const string MailSourceMission = "mail.source.mission";
        public const string MailSourceGift = "mail.source.gift";
        public const string MailSourceDev = "mail.source.dev";
        public const string MailSourceBuild = "mail.source.build";

        // Máy gửi quân + ô theo thứ tự đội của nó (thứ tự là một phần của trận); cấp và sao server tự điền, số máy gửi bị bỏ.
        // Dấu số liệu lệch thì từ chối trước khi trừ thể lực: chơi lại chắc chắn ra kết quả khác.
        public static HandlerOutcome EnterStage(ServerState s, GameData data, ServerContext ctx, string stageId, List<ChessPlacement> team, string dataMark)
        {
            var index = StageIndex(data, stageId);
            if (dataMark != ChessReplay.DataMark(data, index < 0 ? null : data.Stages[index])) return HandlerOutcome.Reject(CommandCode.DataMismatch);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            var stage = data.Stages[index];
            if (stage.Kind != StageKindBattle) return HandlerOutcome.Reject(CommandCode.WrongKind);
            // Màn chưa có đội địch (chương chưa làm).
            if (stage.Enemies.Count == 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!IsStageOpen(s, data, index)) return HandlerOutcome.Reject(CommandCode.Locked);
            if (team == null || team.Count == 0) return HandlerOutcome.Reject(CommandCode.EmptyTeam);
            foreach (var t in team)
                if (t?.CharacterId == null || !s.OwnedCharacterIds.Contains(t.CharacterId)) return HandlerOutcome.Reject(CommandCode.NotOwned);
            if (ChessRules.CheckFormation(data, team) != ChessFormationError.None) return HandlerOutcome.Reject(CommandCode.BadFormation);

            var stamina = SpendStamina(s, data, ctx, stage.StaminaCost);
            if (stamina == null) return HandlerOutcome.Reject(CommandCode.NotEnoughStamina);

            s.Stamina = stamina;
            s.PendingTicket = ctx.NewId();
            s.PendingStageId = stageId;
            s.PendingBattle = new PendingBattle { Seed = (uint)ctx.Random.Next(1, int.MaxValue), Team = team.ConvertAll(t => OnServer(s, t)), DataMark = dataMark };
            var levelUpItems = new List<ItemCount>();
            var levelUpCoin = PlayerLevelRules.AddExp(s, data, ctx, stage.StaminaCost, out var levels, levelUpItems);
            var sent = s.PendingBattle.Clone();
            return HandlerOutcome.Ok(s, new EnterStagePayload
            {
                Ticket = s.PendingTicket, StaminaCost = stage.StaminaCost, PlayerLevelsGained = levels, LevelUpCoin = levelUpCoin, LevelUpItems = levelUpItems,
                Seed = sent.Seed, Team = sent.Team,
            });
        }

        static ChessPlacement OnServer(ServerState s, ChessPlacement sent)
        {
            var level = s.CharacterLevels.Find(e => e.CharacterId == sent.CharacterId).Level;
            var ups = s.StarUps.Find(e => e.CharacterId == sent.CharacterId).Count;
            return new ChessPlacement { CharacterId = sent.CharacterId, Cell = sent.Cell, Level = Math.Max(1, level), StarUps = Math.Max(0, ups) };
        }

        // Chốt hồi và trừ trên bản nháp: bị từ chối (null) thì s không dính phần chốt hồi.
        static StaminaState SpendStamina(ServerState s, GameData data, ServerContext ctx, int cost)
        {
            var stamina = new StaminaState { Current = s.Stamina.Current, AnchorUtcTicks = s.Stamina.AnchorUtcTicks };
            return StaminaRules.TrySpend(stamina, cost, ctx.NowUtc.Ticks, data.Stamina.Max, RegenTicks(data)) ? stamina : null;
        }

        static long RegenTicks(GameData data) => data.Stamina.RegenSeconds <= 0 ? 0 : data.Stamina.RegenSeconds * TimeSpan.TicksPerSecond;

        // Server không tin "thắng": chơi lại từ hạt giống và đội đã lưu (spec Trận cờ 5.4). Không ra thắng thì vé vẫn mất
        // (ghi state cùng mã từ chối), để một vé không thử được nhiều chuỗi nước.
        public static HandlerOutcome CompleteStage(ServerState s, GameData data, ServerContext ctx, string ticket, List<ChessMove> moves)
        {
            // Hai chuỗi rỗng không được coi là khớp.
            if (string.IsNullOrEmpty(ticket) || ticket != s.PendingTicket) return HandlerOutcome.Reject(CommandCode.TicketMismatch);
            var index = StageIndex(data, s.PendingStageId);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);

            var stage = data.Stages[index];
            var battle = s.PendingBattle;
            // Vé của bản cũ (trước trận cờ) không có hạt giống nên không chơi lại được.
            if (battle.Seed == 0 || !ReplayWins(data, stage, battle, moves))
            {
                // Server lên bản mới giữa trận thì không phải lỗi người chơi: hoàn thể lực. Dấu lệch mà vẫn ra thắng thì trao thưởng như thường.
                var outdated = battle.Seed != 0 && battle.DataMark != ChessReplay.DataMark(data, stage);
                if (outdated)
                    StaminaRules.Add(s.Stamina, stage.StaminaCost, ctx.NowUtc.Ticks, data.Stamina.Max, RegenTicks(data), int.MaxValue);
                ClearPending(s);
                return HandlerOutcome.RejectAndSave(outdated ? CommandCode.BattleOutdated : CommandCode.BattleRejected, s);
            }

            var first = !s.ClearedStages.Contains(stage.Id);
            var lucky = RollRandom(stage.Repeat, ctx.Random);
            if (first) lucky.AddRange(RollRandom(stage.FirstClear, ctx.Random));
            var payload = WinStage(s, data, ctx, stage, first, lucky);
            if (payload == null) return HandlerOutcome.Reject(CommandCode.UnknownItem);
            ClearPending(s);
            if (first) s.ClearedStages.Add(stage.Id);
            return HandlerOutcome.Ok(s, payload);
        }

        // Dữ liệu mới bỏ mất nhân vật hay chiêu của trận cũ thì chơi lại ném lỗi: coi như không thắng để vé được xoá,
        // nếu không máy gửi lại mãi và người chơi không vào được màn nào.
        static bool ReplayWins(GameData data, StageData stage, PendingBattle battle, List<ChessMove> moves)
        {
            try
            {
                return ChessReplay.Run(data, stage, battle.Team, battle.Seed, moves).Status == ChessReplayStatus.Won;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static void ClearPending(ServerState s)
        {
            s.PendingTicket = "";
            s.PendingStageId = "";
            s.PendingBattle = new PendingBattle();
        }

        // Quét màn đã qua: 1 vé + thể lực, chỉ thưởng Cố định; EXP và nhiệm vụ ngày như một trận thắng (spec Trận cờ 8).
        public static HandlerOutcome SweepStage(ServerState s, GameData data, ServerContext ctx, string stageId)
        {
            var index = StageIndex(data, stageId);
            if (index < 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            var stage = data.Stages[index];
            if (stage.Kind != StageKindBattle) return HandlerOutcome.Reject(CommandCode.WrongKind);
            // Như EnterStage: tài khoản cũ có thể đã qua màn mà chương chưa có đội địch.
            if (stage.Enemies.Count == 0) return HandlerOutcome.Reject(CommandCode.Invalid);
            if (!s.ClearedStages.Contains(stageId)) return HandlerOutcome.Reject(CommandCode.NotCleared);
            // Ải mèo khách đã xong nhiệm vụ thì đóng, kể cả với quét.
            if (!IsStageOpen(s, data, index)) return HandlerOutcome.Reject(CommandCode.Locked);
            if (InventoryRules.Count(s, SweepTicketId) < 1) return HandlerOutcome.Reject(CommandCode.NotEnoughTickets);
            var stamina = SpendStamina(s, data, ctx, stage.StaminaCost);
            if (stamina == null) return HandlerOutcome.Reject(CommandCode.NotEnoughStamina);

            var payload = WinStage(s, data, ctx, stage, false, new List<ItemCount>());
            if (payload == null) return HandlerOutcome.Reject(CommandCode.UnknownItem);
            InventoryRules.TryRemove(s, SweepTicketId, 1);
            s.Stamina = stamina;
            payload.StaminaCost = stage.StaminaCost;
            payload.LevelUpCoin = PlayerLevelRules.AddExp(s, data, ctx, stage.StaminaCost, out payload.PlayerLevelsGained, payload.LevelUpItems);
            return HandlerOutcome.Ok(s, payload);
        }

        public static List<ItemCount> RollRandom(RewardData reward, Random random)
        {
            var won = new List<ItemCount>();
            foreach (var line in reward.Random)
                if (random.Next(100) < line.ChancePercent) InventoryRules.Merge(won, line.Id, random.Next(line.Min, line.Max + 1));
            return won;
        }

        // Thưởng một trận thắng: Cố định, phần Ngẫu nhiên vừa tung, cộng thêm Một lần ở lần đầu; qua một lần Grant nên phần tràn chỉ vào một thư.
        // Id lạ chỉ có khi dữ liệu xuất hỏng (Validate chặn): trả null trước bước đổi đầu tiên.
        static StageRewardPayload WinStage(ServerState s, GameData data, ServerContext ctx, StageData stage, bool first, List<ItemCount> lucky)
        {
            var once = first ? stage.FirstClear : new RewardData();
            var items = new List<ItemCount>(stage.Repeat.Items);
            items.AddRange(once.Items);
            items.AddRange(lucky);
            var grant = InventoryRules.Grant(s, data, items, MailSourceStage, stage.Id, ctx);
            if (grant.UnknownItem) return null;
            var gem = stage.Repeat.Gem + once.Gem;
            var coin = stage.Repeat.Coin + once.Coin;
            s.Gem += gem;
            s.Coin += coin;
            MissionRules.RollDay(s.Missions, ctx.NowUtc);
            s.Missions.DailyWins = Math.Min(s.Missions.DailyWins + 1, MissionRules.CounterCap(data, MissionRules.CounterWins));
            return new StageRewardPayload
            {
                FirstClear = first, Gem = gem, Coin = coin, Items = grant.Stored, Mailed = grant.Mailed, Fixed = stage.Repeat, Once = once,
                Lucky = new RewardData { Items = lucky },
            };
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

        // previous: state trước Reset, chỉ để giữ các RequestId đã chạy (CommandRunner.RequestsBefore); null = không có.
        public static ServerState ResetState(GameData data, string keepSessionId, DateTime nowUtc, ServerState previous = null)
        {
            var state = ServerState.NewGame(data);
            state.ActiveSessionId = keepSessionId;
            // Lượt báo Coin quán cũ tới muộn sau Reset không được dùng trần 10 phút của game mới (D-005).
            state.RestaurantCoinAnchorUtcTicks = nowUtc.Ticks;
            // Quán trống nên không có thư nào cần Id; chỉ đặt ngày và chỗ nấu.
            CafeRules.Settle(state, data, nowUtc, null);
            if (previous != null) state.RecentRequestIds = CommandRunner.RequestsBefore(previous);
            return state;
        }

        static int StageIndex(GameData data, string id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (var i = 0; i < data.Stages.Count; i++)
                if (data.Stages[i].Id == id) return i;
            return -1;
        }

        // Ải ngoài chương chỉ mở theo nhiệm vụ của mèo khách, và không chắn màn đứng sau nó (spec Quán 5.3).
        // Màn có UnlockStageId mở theo màn đó; còn lại màn thứ i mở khi i = 0, màn i-1 đã qua, hoặc chính nó đã qua (chèn màn vào giữa không khoá lại người đã đi qua).
        static bool IsStageOpen(ServerState s, GameData data, int index)
        {
            if (data.Stages[index].OffChapter) return GuestRules.CanEnterQuestStage(s, data, data.Stages[index].Id);
            if (s.ClearedStages.Contains(data.Stages[index].Id)) return true;
            if (!string.IsNullOrEmpty(data.Stages[index].UnlockStageId)) return s.ClearedStages.Contains(data.Stages[index].UnlockStageId);
            var before = index - 1;
            while (before >= 0 && data.Stages[before].OffChapter) before--;
            return before < 0 || s.ClearedStages.Contains(data.Stages[before].Id);
        }
    }
}
