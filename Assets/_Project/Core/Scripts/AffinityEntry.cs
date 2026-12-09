using System;

namespace BunDauPeo.Core
{
    // Thân thiết của một khách quen (spec redesign 6.3, 13). HighestLevel làm sàn: điểm không tụt dưới ngưỡng mức đã đạt.
    // StorySeen: số đoạn cốt truyện đã xem ở Hồ sơ khách (Phiên 5 dùng; Phiên 4 chỉ giữ chỗ để save không đổi dạng).
    [Serializable]
    public struct AffinityEntry
    {
        public string CustomerId;
        public int Points;
        public int HighestLevel;
        public int StorySeen;
    }
}
