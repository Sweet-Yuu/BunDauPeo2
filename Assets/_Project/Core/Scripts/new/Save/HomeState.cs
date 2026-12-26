using System;
using System.Collections.Generic;

namespace BunDauPeo.Core
{
    // Một món trang trí đã đặt ở quán mới. Area = (int)CafeArea; ô tính trong khu đó; Rotation 0 hoặc 1 (×90°).
    [Serializable]
    public struct HomePlacement
    {
        public string DefId;
        public int Area;
        public int Col;
        public int Row;
        public int Rotation;
    }

    // Góc trên của một công trình trên sân.
    [Serializable]
    public struct BuildingSpot
    {
        public string BuildingId;
        public int Col;
        public int Row;
    }

    // Vị trí ở quán mới (spec Quán 5.2): chỉ là hình nên máy giữ, server không cần. Save cũ thiếu field = chưa đặt gì, đồ trang trí cũ về hết kho.
    [Serializable]
    public class HomeState
    {
        public List<HomePlacement> Placed = new();
        public List<BuildingSpot> Buildings = new();
        // Ngày (MissionRules.DayIndex) xem bảng Hot gần nhất, để chấm đỏ nút Hot mỗi ngày một lần.
        public long HotSeenDay;
    }
}
