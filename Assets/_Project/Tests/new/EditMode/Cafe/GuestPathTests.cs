using System;
using System.Collections.Generic;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class GuestPathTests
    {
        private readonly bool[] _blocked = new bool[CafeLayout.FloorSize * CafeLayout.FloorSize];
        private readonly List<Vector2Int> _path = new();

        [SetUp]
        public void SetUp()
        {
            Array.Clear(_blocked, 0, _blocked.Length);
            _path.Clear();
        }

        private void Block(int x, int y) => _blocked[y * CafeLayout.FloorSize + x] = true;

        private void AssertWalkable(Vector2Int from, Vector2Int to)
        {
            var at = from;
            foreach (var cell in _path)
            {
                Assert.AreEqual(1, Mathf.Abs(cell.x - at.x) + Mathf.Abs(cell.y - at.y), $"{at} → {cell} không kề nhau");
                if (cell != to) Assert.IsFalse(_blocked[cell.y * CafeLayout.FloorSize + cell.x], $"đi qua đồ ở {cell}");
                at = cell;
            }

            Assert.AreEqual(to, at);
        }

        [Test]
        public void Straight_ShortestPath()
        {
            Assert.IsTrue(GuestPath.TryFind(_blocked, new Vector2Int(15, 7), new Vector2Int(2, 7), _path));

            Assert.AreEqual(13, _path.Count);
            AssertWalkable(new Vector2Int(15, 7), new Vector2Int(2, 7));
        }

        [Test]
        public void Wall_WalksAround()
        {
            for (var y = 0; y < 15; y++) Block(8, y);

            Assert.IsTrue(GuestPath.TryFind(_blocked, new Vector2Int(15, 7), new Vector2Int(2, 7), _path));

            AssertWalkable(new Vector2Int(15, 7), new Vector2Int(2, 7));
            CollectionAssert.Contains(_path, new Vector2Int(8, 15));
        }

        [Test]
        public void Sealed_ReturnsFalse_EmptyPath()
        {
            for (var y = 0; y < 16; y++) Block(8, y);
            _path.Add(Vector2Int.one);

            Assert.IsFalse(GuestPath.TryFind(_blocked, new Vector2Int(15, 7), new Vector2Int(2, 7), _path));
            Assert.AreEqual(0, _path.Count);
        }

        [Test]
        public void BlockedGoal_StillReached()
        {
            Block(5, 5);
            Assert.IsTrue(GuestPath.TryFind(_blocked, new Vector2Int(5, 9), new Vector2Int(5, 5), _path));
            AssertWalkable(new Vector2Int(5, 9), new Vector2Int(5, 5));
            Assert.IsTrue(GuestPath.TryFind(_blocked, new Vector2Int(5, 5), new Vector2Int(5, 9), _path), "đứng dậy khỏi ghế");
        }

        [Test]
        public void SecondCall_SameList_NoAllocation()
        {
            Vector2Int from = new(15, 7), to = new(0, 15);
            GuestPath.TryFind(_blocked, from, to, _path);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100; i++) GuestPath.TryFind(_blocked, from, to, _path);

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
