using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Combat
{
    public enum StageStatus { Unknown, Locked, Available, Cleared }

    public enum StageEnterStatus { Ready, Unknown, Invalid, WrongKind, Locked, EmptyTeam, NotEnoughStamina }

    public enum StageCompleteStatus { Success, NotWon, AlreadyClaimed, AlreadyCleared, Unknown, Invalid, WrongKind, Locked, NotPaid, Offline, Rejected, NotCleared, NotEnoughTickets, NotEnoughStamina, Outdated }

    public sealed class StageCompleteResult
    {
        private static readonly IReadOnlyList<CurrencyAmount> NoRewards = Array.Empty<CurrencyAmount>();

        public StageCompleteResult(StageCompleteStatus status, bool firstClear = false, IReadOnlyList<CurrencyAmount> rewards = null,
            int staminaSpent = 0, bool saved = false, IReadOnlyList<ItemCount> items = null, IReadOnlyList<ItemCount> mailed = null,
            RewardData fixedReward = null, RewardData onceReward = null)
        {
            Fixed = fixedReward ?? new RewardData();
            Once = onceReward ?? new RewardData();
            Status = status;
            FirstClear = firstClear;
            Rewards = rewards ?? NoRewards;
            StaminaSpent = staminaSpent;
            Saved = saved;
            Items = items ?? Array.Empty<ItemCount>();
            Mailed = mailed ?? Array.Empty<ItemCount>();
        }

        public StageCompleteStatus Status { get; }
        public bool FirstClear { get; }
        public IReadOnlyList<CurrencyAmount> Rewards { get; }
        // Item thưởng đã vào kho, và phần dư vào thư vì kho đầy.
        public IReadOnlyList<ItemCount> Items { get; }
        public IReadOnlyList<ItemCount> Mailed { get; }
        // Server tách thưởng theo nguồn (spec Trận cờ 8): Cố định mỗi lần thắng, Một lần chỉ ở lần đầu.
        public RewardData Fixed { get; }
        public RewardData Once { get; }
        // Thể lực đã trả (lúc vào trận, hoặc trong lệnh quét), chỉ để hiện.
        public int StaminaSpent { get; }
        public bool Saved { get; }
    }

    // Tiến độ màn và thưởng (spec Combat 4.6). Mọi bước có thể thất bại đứng trước bước đổi đầu tiên; đọc thẳng PlayerSave
    // mỗi lần nên Reset (ghi đè tại chỗ) không để lại gì cũ. Catalog null (config lỗi) thì mọi id là Unknown.
    public sealed class StageProgressService
    {
        private readonly PlayerSave _save;
        private readonly StageCatalog _catalog;
        private readonly StaminaService _stamina;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Func<bool> _persist;
        // Đoạn truyện vừa mở (thắng lần đầu) chờ popup khi về Bản đồ; chỉ trong bộ nhớ, dấu "chưa xem" mới bền.
        private readonly Queue<string> _pendingStories = new();

        // apply chép state server vào PlayerSave và báo view; trả false khi lưu bản đệm thất bại.
        public StageProgressService(PlayerSave save, StageCatalog catalog, StaminaService stamina,
            IGameServer server, CommandGate gate, Func<ServerState, bool> apply, Func<bool> persist = null)
        {
            _persist = persist ?? (() => true);
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _catalog = catalog;
            _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        public event Action Changed;

        // Ải ngoài chương nào đang là nhiệm vụ của mèo khách (phần quán đặt vào); chưa đặt thì mọi ải ngoài chương đều khoá.
        public Func<string, bool> QuestStageOpen { get; set; }

        // ---- Cốt truyện màn (demo, D-020): mở khi màn nằm trong ClearedStages; "đã xem" = PlayerSave.StageStorySeen ----
        public bool HasStory(string id) => TryGetStage(id, out var stage) && stage.Story != null && stage.Story.Count > 0;

        public bool IsStoryOpen(string id) => HasStory(id) && _save.ClearedStages.Contains(id);

        public bool IsStorySeen(string id) => _save.StageStorySeen.Contains(id);

        // Đoạn đã mở mà chưa xem: chấm đỏ, dấu Mới.
        public bool IsStoryNew(string id) => IsStoryOpen(id) && !IsStorySeen(id);

        public int StoryTotal() => _catalog == null ? 0 : _catalog.Items.Count(s => s != null && HasStory(s.Id));

        public int StoryOpened() => _catalog == null ? 0 : _catalog.Items.Count(s => s != null && IsStoryOpen(s.Id));

        public int StoryUnseen() => _catalog == null ? 0 : _catalog.Items.Count(s => s != null && IsStoryNew(s.Id));

        // Đánh dấu đã xem; chỉ đoạn đã mở mới nhận. Trả true khi đổi (và lưu được).
        public bool MarkStorySeen(string id)
        {
            if (!IsStoryNew(id)) return false;
            _save.StageStorySeen.Add(id);
            var saved = _persist();
            Changed.SafeInvoke();
            return saved;
        }

        // Lấy một đoạn vừa mở khi không có popup nào chặn (cùng luật hàng chờ khách quen).
        public bool TryTakePendingStory(bool blocked, out string stageId)
        {
            stageId = null;
            if (blocked || _pendingStories.Count == 0) return false;
            stageId = _pendingStories.Dequeue();
            return true;
        }

        // Xếp popup "Cốt truyện mới!" cho màn đã mở truyện (gọi khi thắng lần đầu; test UI gọi trực tiếp).
        public void QueueStoryPopup(string id)
        {
            if (HasStory(id) && !_pendingStories.Contains(id)) _pendingStories.Enqueue(id);
        }

        public int PendingStoryCount => _pendingStories.Count;

        public void ResetRuntime() => _pendingStories.Clear();

        // Màn thứ i mở khi i = 0, màn i-1 đã clear, hoặc chính nó đã clear (chèn màn vào giữa không khoá lại người đã đi qua).
        public StageStatus GetStatus(string id)
        {
            var index = IndexOf(id);
            if (index < 0) return StageStatus.Unknown;
            var offChapter = _catalog.Items[index].OffChapter;
            if (offChapter && QuestStageOpen?.Invoke(id) != true) return StageStatus.Locked;
            if (_save.ClearedStages.Contains(id)) return StageStatus.Cleared;
            if (offChapter) return StageStatus.Available;
            var before = Neighbour(index, -1);
            if (before < 0) return StageStatus.Available;
            var previous = _catalog.Items[before];
            return previous != null && _save.ClearedStages.Contains(previous.Id) ? StageStatus.Available : StageStatus.Locked;
        }

        // Chỉ hỏi, không đổi gì. Thứ tự kiểm là hợp đồng.
        public StageEnterStatus CanEnter(string id, int teamSize)
        {
            if (!TryGetStage(id, out var stage)) return StageEnterStatus.Unknown;
            if (stage.Validate().Count > 0) return StageEnterStatus.Invalid;
            if (stage.Kind != StageKind.Battle) return StageEnterStatus.WrongKind;
            if (GetStatus(id) == StageStatus.Locked) return StageEnterStatus.Locked;
            if (teamSize < 1) return StageEnterStatus.EmptyTeam;
            return _stamina.CanAfford(stage.StaminaCost) ? StageEnterStatus.Ready : StageEnterStatus.NotEnoughStamina;
        }

        // Gửi các nước đã đi; server chơi lại, cộng thưởng và đánh dấu màn qua (spec Trận cờ 5.4). Payload chỉ để hiện.
        public async Task<StageCompleteResult> CompleteAsync(ChessBattle won)
        {
            if (won == null) throw new ArgumentNullException(nameof(won));
            if (won.State.Result != (int)ChessResult.Won) return new StageCompleteResult(StageCompleteStatus.NotWon);
            if (won.RewardsClaimed) return new StageCompleteResult(StageCompleteStatus.AlreadyClaimed);
            if (string.IsNullOrEmpty(won.Ticket)) return new StageCompleteResult(StageCompleteStatus.NotPaid);

            // Ghi xuống máy trước khi gửi: tắt game lúc mất mạng thì lần mở sau OnlineStartup gửi lại.
            _save.UnsentWin = new UnsentWin { Ticket = won.Ticket, Moves = won.PlayerMoves.ToList() };
            _persist();
            var result = await _gate.RunAsync(requestId => _server.CompleteStageAsync(requestId, won.Ticket, won.PlayerMoves));
            // Server đã trả lời dứt khoát, kể cả từ chối. Không cần lưu riêng: vé đã dùng thì lần mở sau tự bỏ.
            if (result.Ok || result.Status == OnlineStatus.AlreadyDone) _save.UnsentWin = new UnsentWin();
            if (result.Status == OnlineStatus.AlreadyDone)
            {
                won.RewardsClaimed = true;
                Changed.SafeInvoke();
                return new StageCompleteResult(StageCompleteStatus.AlreadyClaimed);
            }

            // Lỗi mạng cuối cùng (hộp mạng đã hiện) hoặc phiên hỏng: không đổi gì, gọi lại được.
            if (!result.Ok) return new StageCompleteResult(StageCompleteStatus.Offline);

            var response = result.Value;
            switch ((CommandCode)response.Code)
            {
                case CommandCode.Ok:
                    break;
                case CommandCode.BattleRejected:
                    // Máy thấy thắng mà server không ra thắng: hai bên lệch luật hoặc có gian lận. Ghi đủ để dựng lại trận.
                    Debug.LogError($"{nameof(StageProgressService)}: battle rejected, stage {won.Stage.Id}, ticket {won.Ticket}, seed {won.Seed}, " +
                        $"team {string.Join(" ", won.Team.Select(t => $"{t.CharacterId}@{t.Cell}/{t.Level}/{t.StarUps}"))}, " +
                        $"moves {string.Join(" ", won.PlayerMoves.Select(m => $"{m.Kind}:{m.PieceId}:{m.Skill}:{m.To}"))}");
                    if (response.State != null) _apply(response.State);
                    return new StageCompleteResult(StageCompleteStatus.Rejected);
                case CommandCode.BattleOutdated:
                    if (response.State != null) _apply(response.State);
                    Changed.SafeInvoke();
                    return new StageCompleteResult(StageCompleteStatus.Outdated);
                case CommandCode.TicketMismatch:
                    return new StageCompleteResult(StageCompleteStatus.NotPaid);
                case CommandCode.Invalid:
                    return new StageCompleteResult(StageCompleteStatus.Invalid);
                default:
                    return new StageCompleteResult(StageCompleteStatus.Unknown);
            }

            won.RewardsClaimed = true;
            var done = ApplyReward(response, won.Stage.StaminaCost);
            if (done.Status != StageCompleteStatus.Success) return done;
            if (done.FirstClear) QueueStoryPopup(won.Stage.Id);
            Changed.SafeInvoke();
            return done;
        }

        // Vào màn mới thì server thay vé cũ, nên trận thắng còn chờ phải gửi xong trước. false: vẫn chưa gửi được.
        public async Task<bool> SendUnsentAsync()
        {
            var win = _save.UnsentWin;
            if (string.IsNullOrEmpty(win.Ticket)) return true;

            var result = await _gate.RunAsync(requestId => _server.CompleteStageAsync(requestId, win.Ticket, win.Moves));
            if (!result.Ok && result.Status != OnlineStatus.AlreadyDone) return false;

            _save.UnsentWin = new UnsentWin();
            if (result.Ok && (CommandCode)result.Value.Code != CommandCode.Ok)
                Debug.LogWarning($"{nameof(StageProgressService)}: unsent win refused, code {result.Value.Code}, ticket {win.Ticket}");
            if (result.Ok && result.Value.State != null) _apply(result.Value.State);
            Changed.SafeInvoke();
            return true;
        }

        // Chỉ hỏi, để nút Quét ghi đúng lý do; Success = bấm được. Server kiểm lại.
        public StageCompleteStatus CanSweep(string id)
        {
            if (!TryGetStage(id, out var stage)) return StageCompleteStatus.Unknown;
            if (stage.Kind != StageKind.Battle) return StageCompleteStatus.WrongKind;
            if (GetStatus(id) != StageStatus.Cleared) return StageCompleteStatus.NotCleared;
            if (SweepTickets < 1) return StageCompleteStatus.NotEnoughTickets;
            return _stamina.CanAfford(stage.StaminaCost) ? StageCompleteStatus.Success : StageCompleteStatus.NotEnoughStamina;
        }

        public long SweepTickets
        {
            get
            {
                foreach (var line in _save.Items)
                    if (line.Id == ServerHandlers.SweepTicketId) return line.Count;
                return 0;
            }
        }

        // Quét một lần (spec Trận cờ 8): 1 vé + thể lực, nhận thưởng Cố định.
        public async Task<StageCompleteResult> SweepAsync(string id)
        {
            var can = CanSweep(id);
            if (can != StageCompleteStatus.Success) return new StageCompleteResult(can);

            var result = await _gate.RunAsync(requestId => _server.SweepStageAsync(requestId, id));
            if (result.Status == OnlineStatus.AlreadyDone) return new StageCompleteResult(StageCompleteStatus.AlreadyClaimed);
            if (!result.Ok) return new StageCompleteResult(StageCompleteStatus.Offline);

            var code = (CommandCode)result.Value.Code;
            if (code != CommandCode.Ok)
                return new StageCompleteResult(code switch
                {
                    CommandCode.NotCleared => StageCompleteStatus.NotCleared,
                    CommandCode.NotEnoughTickets => StageCompleteStatus.NotEnoughTickets,
                    CommandCode.NotEnoughStamina => StageCompleteStatus.NotEnoughStamina,
                    CommandCode.WrongKind => StageCompleteStatus.WrongKind,
                    CommandCode.Invalid => StageCompleteStatus.Invalid,
                    _ => StageCompleteStatus.Unknown,
                });

            var done = ApplyReward(result.Value, 0);
            if (done.Status == StageCompleteStatus.Success) Changed.SafeInvoke();
            return done;
        }

        // Đọc thưởng rồi áp state; staminaPaid là số đã trả từ lúc vào trận (quét thì payload tự ghi).
        private StageCompleteResult ApplyReward(CommandResponse response, int staminaPaid)
        {
            StageRewardPayload payload;
            try
            {
                payload = JsonUtility.FromJson<StageRewardPayload>(response.ResultJson);
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e);
                return new StageCompleteResult(StageCompleteStatus.Offline);
            }

            if (payload == null || response.State == null) return new StageCompleteResult(StageCompleteStatus.Offline);

            var saved = _apply(response.State);
            var rewards = new List<CurrencyAmount>();
            if (payload.Coin > 0) rewards.Add(new CurrencyAmount(CurrencyType.Coin, payload.Coin));
            if (payload.Gem > 0) rewards.Add(new CurrencyAmount(CurrencyType.Gem, payload.Gem));
            return new StageCompleteResult(StageCompleteStatus.Success, payload.FirstClear, rewards, staminaPaid + payload.StaminaCost, saved,
                payload.Items, payload.Mailed, payload.Fixed, payload.Once);
        }

        public async Task<StageCompleteResult> CompleteStoryAsync(string id)
        {
            if (!TryGetStage(id, out var stage)) return new StageCompleteResult(StageCompleteStatus.Unknown);
            if (stage.Validate().Count > 0) return new StageCompleteResult(StageCompleteStatus.Invalid);
            if (stage.Kind != StageKind.Story) return new StageCompleteResult(StageCompleteStatus.WrongKind);
            var status = GetStatus(id);
            if (status == StageStatus.Cleared) return new StageCompleteResult(StageCompleteStatus.AlreadyCleared);
            if (status == StageStatus.Locked) return new StageCompleteResult(StageCompleteStatus.Locked);

            var result = await _gate.RunAsync(requestId => _server.CompleteStoryAsync(requestId, id));
            if (!result.Ok) return new StageCompleteResult(StageCompleteStatus.Offline);

            var response = result.Value;
            switch ((CommandCode)response.Code)
            {
                case CommandCode.Ok:
                    break;
                case CommandCode.AlreadyCleared:
                    return new StageCompleteResult(StageCompleteStatus.AlreadyCleared);
                case CommandCode.Locked:
                    return new StageCompleteResult(StageCompleteStatus.Locked);
                case CommandCode.WrongKind:
                    return new StageCompleteResult(StageCompleteStatus.WrongKind);
                case CommandCode.Invalid:
                    return new StageCompleteResult(StageCompleteStatus.Invalid);
                default:
                    return new StageCompleteResult(StageCompleteStatus.Unknown);
            }

            if (response.State == null) return new StageCompleteResult(StageCompleteStatus.Offline);
            var saved = _apply(response.State);
            Changed.SafeInvoke();
            return new StageCompleteResult(StageCompleteStatus.Success, saved: saved);
        }

        public StageDefinition Find(string id) => TryGetStage(id, out var stage) ? stage : null;

        // Màn đứng ngay sau màn này trong danh mục (có thể là Truyện hoặc sang chương khác); null nếu là màn cuối hoặc ải ngoài chương.
        public StageDefinition NextStage(string id)
        {
            var index = IndexOf(id);
            if (index < 0 || _catalog.Items[index].OffChapter) return null;
            var next = Neighbour(index, 1);
            return next < 0 ? null : _catalog.Items[next];
        }

        // Vị trí màn liền kề, bỏ qua ải ngoài chương; -1 nếu hết danh mục.
        private int Neighbour(int index, int step)
        {
            for (var i = index + step; i >= 0 && i < _catalog.Items.Count; i += step)
                if (_catalog.Items[i] == null || !_catalog.Items[i].OffChapter) return i;
            return -1;
        }

        private int IndexOf(string id)
        {
            if (_catalog == null || string.IsNullOrEmpty(id)) return -1;
            var items = _catalog.Items;
            for (var i = 0; i < items.Count; i++)
                if (items[i] != null && items[i].Id == id) return i;
            return -1;
        }

        private bool TryGetStage(string id, out StageDefinition stage)
        {
            stage = null;
            return _catalog != null && _catalog.TryGet(id, out stage);
        }
    }
}
