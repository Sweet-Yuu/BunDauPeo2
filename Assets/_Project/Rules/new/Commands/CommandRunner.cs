#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    public class CommandRun
    {
        public CommandResponse Response;
        public ServerState ToWrite;   // null = không ghi gì
    }

    // Bước 1–6 của spec con 6.1, không dính kho lưu: người gọi đọc stored (có write lock) và ghi ToWrite.
    public static class CommandRunner
    {
        // Số RequestId cũ còn nhớ. Bản gửi trễ sống ít nhất qua một lần hết giờ của máy (CommandGate.Timeout 10 giây). Mỗi lần bấm
        // có thể kèm một lệnh Coin quán/bán món, nên bấm liên tục là 2 mã mỗi ~0,6 giây: 16 mã chỉ giữ khoảng 5 giây, 64 mã khoảng 20 giây
        // (chơi thường, 15 giây một lần bán: 16 phút). Tốn khoảng 2,2 KB trong state.
        public const int RememberedRequests = 64;

        public static CommandRun Run(ServerState stored, ServerRequest request,
            Func<ServerState, HandlerOutcome> handler, Func<object, string> toJson)
        {
            if (request.ProtocolVersion < ServerProtocol.MinProtocolVersion)
                throw new ClientTooOldException(request.ProtocolVersion);
            if (stored == null) return Reject(CommandCode.NoState);
            if (request.SessionId != stored.ActiveSessionId) return Reject(CommandCode.OtherDevice);

            // RequestId rỗng không bao giờ là "lệnh đã chạy": state mới có LastRequestId rỗng.
            if (request.RequestId.Length > 0 && request.RequestId == stored.LastRequestId)
                return new CommandRun { Response = new CommandResponse { Code = stored.LastResultCode, State = stored, ResultJson = stored.LastResultJson } };
            // Bản gửi trễ của lệnh đã chạy trước lệnh cuối: chạy lại là trừ hoặc cộng lần hai.
            if (stored.RecentRequestIds.Contains(request.RequestId))
                return new CommandRun { Response = new CommandResponse { Code = (int)CommandCode.AlreadyDone, State = stored } };

            var outcome = handler(stored.Clone());
            if (outcome.Code != CommandCode.Ok && outcome.State == null) return Reject(outcome.Code);

            var state = outcome.State;
            state.Revision++;
            state.RecentRequestIds = RequestsBefore(stored);
            state.LastRequestId = request.RequestId;
            state.LastResultCode = (int)outcome.Code;
            state.LastResultJson = outcome.Payload == null ? "" : toJson(outcome.Payload);
            return new CommandRun
            {
                Response = new CommandResponse { Code = state.LastResultCode, State = state, ResultJson = state.LastResultJson },
                ToWrite = state,
            };
        }

        // Mọi mã đã chạy tới giờ, kể cả mã cuối, cắt còn RememberedRequests. Reset cũng giữ lại (không phải tiến độ chơi):
        // bản trễ của lệnh trước Reset vẫn đúng phiên nên phải bị chặn.
        internal static List<string> RequestsBefore(ServerState stored)
        {
            var ids = new List<string>(stored.RecentRequestIds);
            if (stored.LastRequestId.Length > 0) ids.Add(stored.LastRequestId);
            if (ids.Count > RememberedRequests) ids.RemoveRange(0, ids.Count - RememberedRequests);
            return ids;
        }

        // Lệnh chỉ đọc (ListGifts): cùng kiểm phiên bản/NoState/phiên như Run, không cần RequestId, không ghi gì.
        public static CommandResponse RunReadOnly(ServerState stored, ServerRequest request,
            Func<ServerState, HandlerOutcome> handler, Func<object, string> toJson)
        {
            if (request.ProtocolVersion < ServerProtocol.MinProtocolVersion)
                throw new ClientTooOldException(request.ProtocolVersion);
            if (stored == null) return Reject(CommandCode.NoState).Response;
            if (request.SessionId != stored.ActiveSessionId) return Reject(CommandCode.OtherDevice).Response;

            var outcome = handler(stored.Clone());
            if (outcome.Code != CommandCode.Ok) return Reject(outcome.Code).Response;
            return new CommandResponse { Code = (int)CommandCode.Ok, ResultJson = outcome.Payload == null ? "" : toJson(outcome.Payload) };
        }

        static CommandRun Reject(CommandCode code) =>
            new CommandRun { Response = new CommandResponse { Code = (int)code } };
    }
}
