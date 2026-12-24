using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Core
{
    // Trận đã thắng mà server chưa trả lời: ghi trước khi gửi, lần mở game sau gửi lại (OnlineStartup). Vé rỗng = không có.
    // Server chỉ nhận mỗi vé một lần nên gửi thừa cũng không trao thưởng hai lần.
    [Serializable]
    public class UnsentWin
    {
        public string Ticket = "";
        public List<ChessMove> Moves = new();
    }
}
