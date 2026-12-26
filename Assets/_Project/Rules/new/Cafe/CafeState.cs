#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Level 0 = đang xây lần đầu. JobTargetLevel 0 = không có việc. Sản lượng tính từ AnchorUtcTicks, cộng Stored (phần thu không hết).
    [Serializable]
    public class BuildingState
    {
        public string Id = "";
        public int Level;
        public long AnchorUtcTicks;
        public long Stored;
        public int JobTargetLevel;
        public long JobEndUtcTicks;

        public BuildingState Clone() => (BuildingState)MemberwiseClone();
    }

    // DishId "" = trống. Mẻ đã xong mà quầy đầy thì Count còn lại vẫn giữ chỗ này.
    [Serializable]
    public class CookSlot
    {
        public string DishId = "";
        public int Count;
        public long EndUtcTicks;

        public CookSlot Clone() => (CookSlot)MemberwiseClone();
    }

    [Serializable]
    public class GuestProgress
    {
        public string GuestId = "";
        public int QuestsDone;
        public bool HiddenDone;

        public GuestProgress Clone() => (GuestProgress)MemberwiseClone();
    }

    // Phần quán trong ServerState (spec Quán 5.2). Mọi mốc giờ là giờ server; chỉ CafeRules.Settle tính thời gian trôi.
    [Serializable]
    public class CafeState
    {
        public List<BuildingState> Buildings = new();
        // Settle cho đủ CafeData.CookSlots phần tử.
        public List<CookSlot> CookSlots = new();
        // Món trên quầy; không có mục Count = 0.
        public List<ItemCount> Counter = new();
        // Ngày của món trên quầy và trong Bếp (MissionRules.DayIndex); cũng là "hôm nay" của quán sau Settle.
        public long DishDay;
        public long FishDay;
        public int FishUsed;
        // Lượt câu đang chơi: con cá server đã bốc.
        public string FishTicket = "";
        public string FishItemId = "";
        public List<GuestProgress> Guests = new();
        // Số tầng đã mở thêm ngoài tầng 1.
        public int UnlockedFloors;
        // Cho nhiệm vụ "Nấu mẻ đầu tiên": món bán hết rồi thì không còn dấu vết nào khác.
        public bool CookedEver;
        // Lượt câu đầu tiên trong đời không trừ lượt.
        public bool FishedEver;

        public CafeState Clone()
        {
            var c = (CafeState)MemberwiseClone();
            c.Buildings = Buildings.ConvertAll(b => b.Clone());
            c.CookSlots = CookSlots.ConvertAll(k => k.Clone());
            c.Counter = new List<ItemCount>(Counter);
            c.Guests = Guests.ConvertAll(g => g.Clone());
            return c;
        }
    }
}
