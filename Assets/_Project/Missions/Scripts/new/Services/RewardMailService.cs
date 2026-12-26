using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Missions
{
    public enum RewardClaimStatus { Ok, Offline, Invalid, InventoryFull, NothingToClaim }

    public struct RewardClaimResult
    {
        public RewardClaimStatus Status;
        // Item đã vào kho lần này và số thư còn lại (phần chưa vừa kho ở lại thư).
        public List<ItemCount> Stored;
        public int MailsLeft;
        // Coin của thư món thừa.
        public long Coin;
    }

    // Nhận thư thưởng vượt trần kho qua lệnh server (spec Item 6.3, 7.4). Máy chỉ gửi mailId; thư và Item do server giữ.
    public sealed class RewardMailService
    {
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;

        public RewardMailService(IGameServer server, CommandGate gate, Func<ServerState, bool> apply)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        // Thư đổi (nhận xong, hoặc state mới có thư): Hộp thư và chấm đỏ vẽ lại.
        public event Action Changed;

        public void NotifyStateApplied() => Changed.SafeInvoke();

        public Task<RewardClaimResult> ClaimAsync(string mailId) =>
            string.IsNullOrEmpty(mailId) ? Task.FromResult(Fail(RewardClaimStatus.Invalid)) : SendAsync(id => _server.ClaimRewardMailAsync(id, mailId));

        public Task<RewardClaimResult> ClaimAllAsync() => SendAsync(id => _server.ClaimAllRewardMailsAsync(id));

        private async Task<RewardClaimResult> SendAsync(Func<string, Task<OnlineResult<CommandResponse>>> call)
        {
            var result = await _gate.RunAsync(call);
            if (!result.Ok) return Fail(RewardClaimStatus.Offline);

            var response = result.Value;
            switch ((CommandCode)response.Code)
            {
                case CommandCode.Ok: break;
                case CommandCode.InventoryFull: return Fail(RewardClaimStatus.InventoryFull);
                case CommandCode.NothingToClaim: return Fail(RewardClaimStatus.NothingToClaim);
                default: return Fail(RewardClaimStatus.Invalid);
            }

            RewardMailClaimPayload payload;
            try
            {
                payload = JsonUtility.FromJson<RewardMailClaimPayload>(response.ResultJson);
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e);
                return Fail(RewardClaimStatus.Offline);
            }

            if (payload == null || response.State == null) return Fail(RewardClaimStatus.Offline);
            _apply(response.State);
            Changed.SafeInvoke();
            return new RewardClaimResult { Status = RewardClaimStatus.Ok, Stored = payload.Stored, Coin = payload.Coin, MailsLeft = payload.MailsLeft };
        }

        private static RewardClaimResult Fail(RewardClaimStatus status) => new() { Status = status, Stored = new List<ItemCount>() };
    }

    // Thư thưởng vượt trần trong Hộp quà (spec Item 6.3): đọc thẳng PlayerSave.RewardMails nên Reset và áp state không để lại thư cũ.
    public sealed class RewardMailSource : IMailSource
    {
        public const string Prefix = "reward:";
        private readonly PlayerSave _save;

        public RewardMailSource(PlayerSave save) => _save = save ?? throw new ArgumentNullException(nameof(save));

        public IEnumerable<MailItem> Items()
        {
            foreach (var mail in _save.RewardMails)
            {
                var leftover = mail.SourceKey == CafeRules.MailSourceLeftover;
                yield return new MailItem
                {
                    Id = Prefix + mail.Id, TitleKey = leftover ? "mail.leftover_title" : "mail.overflow_title",
                    BodyKey = leftover ? "mail.leftover_body" : "mail.overflow_body", HasAttachments = true,
                    Action = MailAction.ClaimReward, Items = mail.Items, SourceKey = mail.SourceKey, SourceArg = mail.SourceArg, Coin = mail.Coin, Dishes = mail.Dishes,
                };
            }
        }
    }
}
