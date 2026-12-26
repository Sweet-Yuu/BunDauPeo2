using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Đồ che mèo thì mờ đi (spec Quán 3.3, 5.4): 10 lần mỗi giây hỏi món nào nằm trên và chồng hình lên một con mèo, độ mờ đổi mượt trong 0,2 giây.
    // Người gọi: Due → Cat cho từng con mèo → Animate mỗi khung. Không cấp phát khi chạy.
    public sealed class CoverFade
    {
        public const int NoOwner = -1;
        // Quầy là "của" mèo thu ngân.
        public const int CounterOwner = 100;
        private const float CheckSeconds = 0.1f, FadeSeconds = 0.2f;
        // Khung hình của hai ảnh thoi chạm nhau ở góc thì chưa che gì: chỉ tính phần giữa thân mèo.
        private const float BodyShare = 0.5f;

        private sealed class Piece
        {
            public SpriteRenderer Renderer;
            public Rect Bounds;
            public int Order;
            public int Owner;
            public bool Covering;
            public float Alpha;
        }

        private readonly List<Piece> _pieces = new();
        private readonly float _alpha;
        private float _wait;

        public CoverFade(float alpha) => _alpha = alpha;

        // owner: số bàn của đồ thuộc một bộ bàn, CounterOwner cho quầy; mèo của chính chỗ đó không làm nó mờ.
        public void Add(SpriteRenderer renderer, int owner = NoOwner)
        {
            var bounds = renderer.bounds;
            _pieces.Add(new Piece
            {
                Renderer = renderer, Bounds = new Rect(bounds.min, bounds.size), Order = renderer.sortingOrder, Owner = owner, Alpha = renderer.color.a,
            });
        }

        // Gọi trước khi đổi đồ: trả mọi món về đậm.
        public void Clear()
        {
            foreach (var piece in _pieces)
                if (piece.Renderer != null) SetAlpha(piece, 1f);
            _pieces.Clear();
            _wait = 0f;
        }

        // true khi tới lượt xét: người gọi báo lại vị trí mọi con mèo bằng Cat.
        public bool Due(float dt)
        {
            _wait -= dt;
            if (_wait > 0f) return false;
            _wait = CheckSeconds;
            for (var i = 0; i < _pieces.Count; i++) _pieces[i].Covering = false;
            return true;
        }

        public void Cat(Bounds body, int order, int owner = NoOwner)
        {
            var size = (Vector2)body.size * BodyShare;
            var cat = new Rect((Vector2)body.center - size * 0.5f, size);
            for (var i = 0; i < _pieces.Count; i++)
            {
                var piece = _pieces[i];
                if (piece.Order > order && (owner == NoOwner || piece.Owner != owner) && piece.Bounds.Overlaps(cat)) piece.Covering = true;
            }
        }

        public void Animate(float dt)
        {
            var step = (1f - _alpha) / FadeSeconds * dt;
            for (var i = 0; i < _pieces.Count; i++)
            {
                var piece = _pieces[i];
                var target = piece.Covering ? _alpha : 1f;
                if (piece.Alpha != target) SetAlpha(piece, Mathf.MoveTowards(piece.Alpha, target, step));
            }
        }

        private static void SetAlpha(Piece piece, float alpha)
        {
            piece.Alpha = alpha;
            var color = piece.Renderer.color;
            color.a = alpha;
            piece.Renderer.color = color;
        }
    }
}
