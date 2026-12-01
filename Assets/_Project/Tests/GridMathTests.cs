using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class GridMathTests
    {
        [Test]
        public void CellToWorld_WorldToCell_RoundTrip()
        {
            for (var r = 0; r < 8; r++)
            {
                for (var c = 0; c < 8; c++)
                {
                    foreach (var offset in new[] { 0f, 0.5f, 0.37f })
                    {
                        var back = GridMath.WorldToCell(GridMath.CellToWorld(c + offset, r + offset));
                        Assert.AreEqual(c + offset, back.x, 1e-4f, $"({c},{r})+{offset} col");
                        Assert.AreEqual(r + offset, back.y, 1e-4f, $"({c},{r})+{offset} row");
                    }
                }
            }
        }

        [Test]
        public void CellToWorld_DownRightAndDownLeft()
        {
            Assert.AreEqual(new Vector2(0, 0), GridMath.CellToWorld(0, 0), "đỉnh trên");
            Assert.AreEqual(new Vector2(0.5f, -0.25f), GridMath.CellToWorld(1, 0), "c đi xuống-phải");
            Assert.AreEqual(new Vector2(-0.5f, -0.25f), GridMath.CellToWorld(0, 1), "r đi xuống-trái");
        }

        [Test]
        public void DepthKey_IncreasesTowardFrontCorner()
        {
            Assert.Less(GridMath.DepthKey(0, 0), GridMath.DepthKey(1, 0));
            Assert.Less(GridMath.DepthKey(1, 0), GridMath.DepthKey(1, 1));
            Assert.Less(GridMath.DepthKey(7, 6), GridMath.DepthKey(8, 8));
        }

        [Test]
        public void FloorBounds_Contains8x8()
        {
            var bounds = GridMath.FloorBounds;
            foreach (var corner in new[] { new Vector2Int(0, 0), new Vector2Int(8, 0), new Vector2Int(0, 8), new Vector2Int(8, 8) })
            {
                // Rect.Contains bỏ cạnh trên và phải, nên so sánh tay.
                var p = GridMath.CellToWorld(corner.x, corner.y);
                Assert.IsTrue(p.x >= bounds.xMin - 1e-5f && p.x <= bounds.xMax + 1e-5f && p.y >= bounds.yMin - 1e-5f && p.y <= bounds.yMax + 1e-5f, $"{corner}");
            }
            Assert.AreEqual(8f, bounds.width, 1e-5f);
            Assert.AreEqual(4f, bounds.height, 1e-5f);
        }
    }
}
