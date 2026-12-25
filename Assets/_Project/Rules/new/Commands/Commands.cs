#nullable disable
using System;

namespace BunDauPeo.Rules
{
    // Số theo thứ tự này, không đổi về sau (JsonUtility và Newtonsoft đều ghi enum dạng số).
    public enum CommandCode
    {
        Ok, Invalid, NotEnoughGem, Locked, WrongKind, EmptyTeam, NotOwned, NotEnoughStamina,
        NotEnoughFragments, MaxStars, AlreadyCleared, TicketMismatch, OtherDevice, NoState, DevOnly,
        NotReady, AlreadyClaimed, NotInWindow, NothingToClaim, FreePullUsed,
        // Kattery v2 Item + Inventory (spec Item 7).
        NotEnoughCoin, MaxLevel, InventoryFull, UnknownItem, NotEnoughItems,
        // Trận cờ (spec Trận cờ 5.4, 8). AlreadyDone: lệnh này đã chạy trước lệnh cuối, bản gửi trễ không chạy lại.
        BadFormation, DataMismatch, NotCleared, NotEnoughTickets, BattleRejected, AlreadyDone,
        // Server đổi số liệu hoặc luật giữa trận nên không xác nhận được trận thắng; thể lực đã hoàn.
        BattleOutdated,
        // Quán + farm (spec Quán 5.3). Busy: công trình đang xây/nâng, hoặc chỗ nấu đang có mẻ.
        NeedPlayerLevel, Busy, NoTurns,
    }

    [Serializable]
    public class ServerRequest
    {
        public int ProtocolVersion;
        public string SessionId = "";
        public string RequestId = "";
    }

    [Serializable]
    public class CommandResponse
    {
        public int Code;
        public long ServerUtcTicks;
        public ServerState State;
        public string ResultJson = "";
    }

    public class HandlerOutcome
    {
        public CommandCode Code;
        public ServerState State;
        public object Payload;

        public static HandlerOutcome Ok(ServerState state, object payload = null) =>
            new HandlerOutcome { Code = CommandCode.Ok, State = state, Payload = payload };

        public static HandlerOutcome Reject(CommandCode code) => new HandlerOutcome { Code = code };

        // Từ chối nhưng vẫn ghi state (vé trận đã dùng); gửi lại cùng RequestId nhận lại đúng mã này.
        public static HandlerOutcome RejectAndSave(CommandCode code, ServerState state) => new HandlerOutcome { Code = code, State = state };
    }

    public class ServerContext
    {
        public DateTime NowUtc;
        public Random Random;
        public Func<string> NewId;
    }

    public class ClientTooOldException : Exception
    {
        public ClientTooOldException(int version)
            : base($"{ServerProtocol.ClientTooOldTag}: protocol {version} < {ServerProtocol.MinProtocolVersion}") { }
    }
}
