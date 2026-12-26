using System.Collections.Generic;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Đồ che mèo thì mờ (spec Quán 3.3, 5.4). Mỗi món là một ô vuông cạnh 1.
    public class CoverFadeTests
    {
        private const float Faded = 0.4f;
        private readonly List<Object> _made = new();
        private CoverFade _fade;

        [SetUp]
        public void SetUp() => _fade = new CoverFade(Faded);

        [TearDown]
        public void TearDown()
        {
            foreach (var made in _made) Object.DestroyImmediate(made);
            _made.Clear();
        }

        private SpriteRenderer Piece(int order, int owner = CoverFade.NoOwner, float x = 0f)
        {
            var texture = Texture2D.whiteTexture;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f, texture.width);
            var renderer = new GameObject("piece").AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.transform.position = new Vector3(x, 0f);
            _made.Add(renderer.gameObject);
            _made.Add(sprite);
            _fade.Add(renderer, owner);
            return renderer;
        }

        // Nửa giây có con mèo đứng ở x, hoặc không có con nào.
        private void Run(float? x, int order = 0, int owner = CoverFade.NoOwner)
        {
            for (var t = 0f; t < 0.5f; t += 0.02f)
            {
                if (_fade.Due(0.02f) && x is { } at) _fade.Cat(new Bounds(new Vector3(at, 0f), Vector3.one), order, owner);
                _fade.Animate(0.02f);
            }
        }

        [Test]
        public void Fade_CoveringPiece_To40Percent()
        {
            var (front, behind, far) = (Piece(5), Piece(-5), Piece(5, x: 3f));
            Run(0f);
            Assert.AreEqual(Faded, front.color.a, 1e-3f);
            Assert.AreEqual(1f, behind.color.a, "đứng sau mèo thì không che");
            Assert.AreEqual(1f, far.color.a, "không chồng hình");
        }

        [Test]
        public void Fade_OwnTableAndCashierCounter_Ignored()
        {
            var (table, counter) = (Piece(5, owner: 3), Piece(5, CoverFade.CounterOwner, 3f));
            Run(0f, owner: 3);
            Assert.AreEqual(1f, table.color.a, "khách ngồi bàn của mình");
            Run(3f, owner: CoverFade.CounterOwner);
            Assert.AreEqual(1f, counter.color.a, "mèo thu ngân sau quầy");
        }

        // Bàn, quầy, thang cũng mờ khi che con mèo không thuộc chỗ đó.
        [Test]
        public void Fade_FixedFurniture_Too()
        {
            var (table, counter) = (Piece(5, owner: 3), Piece(5, CoverFade.CounterOwner));
            Run(0f);
            Assert.AreEqual(Faded, table.color.a, 1e-3f);
            Assert.AreEqual(Faded, counter.color.a, 1e-3f);
        }

        [Test]
        public void Fade_ReturnsWhenCatLeaves()
        {
            var piece = Piece(5);
            Run(0f);
            Run(null);
            Assert.AreEqual(1f, piece.color.a, 1e-3f);

            Run(0f);
            _fade.Clear();
            Assert.AreEqual(1f, piece.color.a, "sắp lại đồ thì món cũ phải đậm lại");
        }

        [Test]
        public void Bubble_StaysBesideRightButtons_WhileOnScreen()
        {
            Assert.AreEqual(0.5f, CafeView.BesideButtons(0.5f, 1920f, 130f), "ở giữa thì không dời");
            Assert.LessOrEqual(CafeView.BesideButtons(0.97f, 1920f, 130f) * 1920f + 65f, 1920f - 135f, "mép phải không chạm cột nút");
            Assert.AreEqual(1.2f, CafeView.BesideButtons(1.2f, 1920f, 130f), "công trình ngoài màn");
        }
    }
}
