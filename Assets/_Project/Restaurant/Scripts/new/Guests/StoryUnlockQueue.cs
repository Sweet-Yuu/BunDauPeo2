using System.Collections.Generic;

namespace BunDauPeo.Restaurant
{
    // Hàng đợi popup "Cốt truyện mới!" (spec redesign 8.1): đoạn mở khoá xếp hàng, chỉ lấy ra khi không có popup nào đang chặn
    // (Kết quả mini game, ván đang chơi...), mỗi lần một đoạn. Chỉ trong bộ nhớ: cờ "chưa xem" mới là dữ liệu bền (AffinityEntry.StorySeen).
    public sealed class StoryUnlockQueue
    {
        private readonly Queue<StoryUnlock> _items = new();

        public int Count => _items.Count;

        public void Enqueue(StoryUnlock unlock) => _items.Enqueue(unlock);

        // `blocked` = đang có popup/màn khác che; lúc đó không lấy gì.
        public bool TryTake(bool blocked, out StoryUnlock unlock)
        {
            unlock = default;
            if (blocked || _items.Count == 0) return false;
            unlock = _items.Dequeue();
            return true;
        }

        public void Clear() => _items.Clear();
    }
}
