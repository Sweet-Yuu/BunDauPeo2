using System;

namespace BunDauPeo.Core
{
    // Thân thiết của một khách quen (spec redesign 6.3, 13). HighestLevel làm sàn: điểm không tụt dưới ngưỡng mức đã đạt.
    // StorySeen: bitmask đoạn cốt truyện đã xem (bit i = đoạn i+1; phát hết hoặc Bỏ qua trong StoryPlayerPopup). Trước Phiên 5c luôn 0, nên save cũ đọc được.
    [Serializable]
    public struct AffinityEntry
    {
        public string CustomerId;
        public int Points;
        public int HighestLevel;
        public int StorySeen;
        // Quà nội thất mức 4 đã vào Kho (Phiên 5d). Trước đó luôn false, nên save cũ đọc được; Reset xoá cả mục này cùng save.
        public bool GiftGranted;
    }
}
