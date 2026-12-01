using System;
using System.Collections.Generic;

namespace BunDauPeo.Core
{
    // Rotation 0 hoặc 1 (×90°). Index = thứ tự bàn (0..n-1) hoặc số thứ tự của món cùng loại.
    [Serializable]
    public struct FurniturePlacement
    {
        public string DefId;
        public int Index;
        public int Col;
        public int Row;
        public int Rotation;
    }

    // Tổng đã mua (đã đặt + trong kho).
    [Serializable]
    public struct FurnitureOwned
    {
        public string DefId;
        public int Count;
    }

    // Nội thất của quán (spec Nội thất 7.2); do máy giữ, không lên ServerState. Rỗng = bố cục mặc định, không món trang trí.
    [Serializable]
    public class FurnitureState
    {
        public List<FurniturePlacement> Placed = new();
        public List<FurnitureOwned> Owned = new();
    }
}
