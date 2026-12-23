using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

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

    // Tổng đang có, gồm món mua và món được tặng (đã đặt + trong kho).
    [Serializable]
    public struct FurnitureOwned
    {
        public string DefId;
        public int Count;
    }

    // Nội thất của quán (spec Nội thất 7.2); do máy giữ; server chỉ giữ số món đã mua. Rỗng = bố cục mặc định, không món trang trí.
    [Serializable]
    public class FurnitureState
    {
        public List<FurniturePlacement> Placed = new();
        public List<FurnitureOwned> Owned = new();
        // Số món mua đã nhận từ server vào Owned. Nằm cùng khoá save với Owned nên hai số luôn lùi về cùng nhau.
        public List<ItemCount> BoughtReceived = new();

        // Cộng phần server đã bán mà máy chưa nhận; áp lại cùng state thì không cộng thêm.
        public void Receive(List<ItemCount> bought)
        {
            foreach (var line in bought)
            {
                var received = BoughtReceived.Find(r => r.Id == line.Id).Count;
                // Số của server chỉ giảm khi Reset đã xong trên server mà máy chưa áp: mọi món server ghi đều là mua mới.
                var missing = (int)(line.Count < received ? line.Count : line.Count - received);
                if (missing <= 0) continue;
                var at = Owned.FindIndex(o => o.DefId == line.Id);
                if (at < 0) Owned.Add(new FurnitureOwned { DefId = line.Id, Count = missing });
                else Owned[at] = new FurnitureOwned { DefId = line.Id, Count = Owned[at].Count + missing };
            }

            BoughtReceived = new List<ItemCount>(bought);
        }
    }
}
