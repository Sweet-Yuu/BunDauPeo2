#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Thư thưởng vượt trần kho (spec Item 6.3): không hết hạn; nhận tới trần, phần chưa vào ở lại thư, hết Item thì xoá thư.
    [Serializable]
    public class RewardMail
    {
        public string Id = "";
        // Khoá chữ nguồn (vd "mail.source.stage") + tham số ("1-3"); máy dựng tiêu đề.
        public string SourceKey = "";
        public string SourceArg = "";
        public long CreatedUtcTicks;
        public List<ItemCount> Items = new();
        // Coin vào ví ngay lần nhận đầu. Dishes chỉ để hiện "Matcha latte ×6" ở thư món thừa của quán (spec Quán 3.2).
        public long Coin;
        public List<ItemCount> Dishes = new();

        public RewardMail Clone()
        {
            var c = (RewardMail)MemberwiseClone();
            c.Items = new List<ItemCount>(Items);
            c.Dishes = new List<ItemCount>(Dishes);
            return c;
        }
    }
}
