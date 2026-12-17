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

    public enum StageCompleteStatus { Success, NotWon, AlreadyClaimed, AlreadyCleared, Unknown, Invalid, WrongKind, Locked, NotPaid, Offline }

    public sealed class StageCompleteResult
    {
        private static readonly IReadOnlyList<CurrencyAmount> NoRewards = Array.Empty<CurrencyAmount>();

        internal StageCompleteResult(StageCompleteStatus status, bool firstClear = false, IReadOnlyList<CurrencyAmount> rewards = null,
            int staminaSpent = 0, bool saved = false)
        {
            Status = status;
            FirstClear = firstClear;
            Rewards = rewards ?? NoRewards;
            StaminaSpent = staminaSpent;
            Saved = saved;
        }

        public StageCompleteStatus Status { get; }
        public bool FirstClear { get; }
        public IReadOnlyList<CurrencyAmount> Rewards { get; }
        // Thể lực đã trả lúc vào trận, chỉ để hiện; CompleteBattle không đụng thể lực.
        public int StaminaSpent { get; }
        public bool Saved { get; }
    }

    // Tiến độ màn và thưởng (spec Combat 4.6). Mọi bước có thể thất bại đứng trước bước đổi đầu tiên; đọc thẳng PlayerSave
    // mỗi lần nên Reset (ghi đè tại chỗ) không để lại gì cũ. Catalog null (config lỗi) thì mọi id là Unknown.
    public sealed class StageProgressService
    {
        private readonly PlayerSave _save;
        private readonly Wallet _wallet;
        private readonly StageCatalog _catalog;
        private readonly StaminaService _stamina;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Func<bool> _persist;
        // Đoạn truyện vừa mở (thắng lần đầu) chờ popup khi về Bản đồ; chỉ trong bộ nhớ, dấu "chưa xem" mới bền.
        private readonly Queue<string> _pendingStories = new();

        // apply chép state server vào PlayerSave và báo view; trả false khi lưu bản đệm thất bại.
        public StageProgressService(PlayerSave save, Wallet wallet, StageCatalog catalog, StaminaService stamina,
            IGameServer server, CommandGate gate, Func<ServerState, bool> apply, Func<bool> persist = null)
        {
            _persist = persist ?? (() => true);
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _catalog = catalog;
            _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        public event Action Changed;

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
            if (_save.ClearedStages.Contains(id)) return StageStatus.Cleared;
            if (index == 0) return StageStatus.Available;
            var previous = _catalog.Items[index - 1];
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

        // Server cộng Gem và đánh dấu màn qua; Material là phần máy giữ nên cộng vào ví một lần, sau khi lệnh thành công.
        public async Task<StageCompleteResult> CompleteBattleAsync(BattleSession won)
        {
            if (won == null) throw new ArgumentNullException(nameof(won));
            if (won.State != BattleState.Won) return new StageCompleteResult(StageCompleteStatus.NotWon);
            if (won.RewardsClaimed) return new StageCompleteResult(StageCompleteStatus.AlreadyClaimed);
            // Trận từ StartBattle của dải DEV chưa trả thể lực và không có vé: thắng cũng không có thưởng, không gọi server.
            if (!won.EntryPaid || string.IsNullOrEmpty(won.Ticket)) return new StageCompleteResult(StageCompleteStatus.NotPaid);

            var id = won.Stage.Id;
            if (!TryGetStage(id, out var stage)) return new StageCompleteResult(StageCompleteStatus.Unknown);
            if (stage.Validate().Count > 0) return new StageCompleteResult(StageCompleteStatus.Invalid);
            if (stage.Kind != StageKind.Battle) return new StageCompleteResult(StageCompleteStatus.WrongKind);
            if (GetStatus(id) == StageStatus.Locked) return new StageCompleteResult(StageCompleteStatus.Locked);

            // shortcut: chưa tính sao (Task 5 truyền sao từ BattleSession), gửi 0 thì server ghi 1 sao cho trận thắng.
            var result = await _gate.RunAsync(requestId => _server.CompleteStageAsync(requestId, won.Ticket, true, 0));
            // Lỗi mạng cuối cùng (hộp mạng đã hiện) hoặc phiên hỏng: không đổi gì, bấm lại được.
            if (!result.Ok) return new StageCompleteResult(StageCompleteStatus.Offline);

            var response = result.Value;
            switch ((CommandCode)response.Code)
            {
                case CommandCode.Ok:
                    break;
                case CommandCode.TicketMismatch:
                    return new StageCompleteResult(StageCompleteStatus.NotPaid);
                case CommandCode.Invalid:
                    return new StageCompleteResult(StageCompleteStatus.Invalid);
                default:
                    return new StageCompleteResult(StageCompleteStatus.Unknown);
            }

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

            // Material trước, rồi áp state: lần lưu của áp state ghi cả hai.
            if (payload.Material > 0) _wallet.Add(CurrencyType.Material, payload.Material);
            if (payload.ExpPotion > 0) _wallet.Add(CurrencyType.ExpPotion, payload.ExpPotion);
            won.RewardsClaimed = true;
            var saved = _apply(response.State);
            var rewards = new List<CurrencyAmount>();
            if (payload.Material > 0) rewards.Add(new CurrencyAmount(CurrencyType.Material, payload.Material));
            if (payload.Gem > 0) rewards.Add(new CurrencyAmount(CurrencyType.Gem, payload.Gem));
            if (payload.ExpPotion > 0) rewards.Add(new CurrencyAmount(CurrencyType.ExpPotion, payload.ExpPotion));
            if (payload.FirstClear) QueueStoryPopup(id);
            Changed.SafeInvoke();
            return new StageCompleteResult(StageCompleteStatus.Success, payload.FirstClear, rewards, stage.StaminaCost, saved);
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
