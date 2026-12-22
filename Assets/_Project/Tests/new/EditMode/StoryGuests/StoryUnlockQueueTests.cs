using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Hàng đợi popup mở khoá: không chồng popup Kết quả, lần lượt từng đoạn, đúng thứ tự.
    public class StoryUnlockQueueTests
    {
        [Test]
        public void Blocked_TakesNothing_AndKeepsTheItems()
        {
            var queue = new StoryUnlockQueue();
            queue.Enqueue(new StoryUnlock("mai", 1));
            Assert.IsFalse(queue.TryTake(true, out _));
            Assert.AreEqual(1, queue.Count);
        }

        [Test]
        public void Free_TakesOneAtATime_InOrder()
        {
            var queue = new StoryUnlockQueue();
            queue.Enqueue(new StoryUnlock("mai", 1));
            queue.Enqueue(new StoryUnlock("tu", 0));
            Assert.IsTrue(queue.TryTake(false, out var first));
            Assert.AreEqual(("mai", 1), (first.CustomerId, first.Index));
            Assert.IsTrue(queue.TryTake(false, out var second));
            Assert.AreEqual(("tu", 0), (second.CustomerId, second.Index));
            Assert.IsFalse(queue.TryTake(false, out _));
        }

        [Test]
        public void Clear_DropsEverything()
        {
            var queue = new StoryUnlockQueue();
            queue.Enqueue(new StoryUnlock("mai", 0));
            queue.Clear();
            Assert.AreEqual(0, queue.Count);
        }
    }
}
