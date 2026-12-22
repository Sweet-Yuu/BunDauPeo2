using UnityEngine;

namespace BunDauPeo.UI
{
    // Hình bình hành từ một sprite vuông có sẵn: hai object lồng nhau (xoay·co rồi xoay) cho ra mọi ma trận 2×2 mà một Transform không làm được (cắt xiên).
    public static class IsoShapes
    {
        // Phủ hình bình hành có góc `origin`, hai cạnh e1, e2 (đơn vị thế giới). Trả về SpriteRenderer (object con trong).
        public static SpriteRenderer Face(Transform parent, string name, Sprite sprite, Vector2 origin, Vector2 e1, Vector2 e2, Color color, int order = 0)
        {
            var outer = new GameObject(name).transform;
            outer.SetParent(parent, false);
            var inner = new GameObject("Face").transform;
            inner.SetParent(outer, false);
            var size = sprite.bounds.size;
            Decompose(e1 / size.x, e2 / size.y, out var phi, out var scale, out var theta);
            outer.localPosition = origin + (e1 + e2) * 0.5f;
            outer.localRotation = Quaternion.Euler(0f, 0f, phi);
            outer.localScale = new Vector3(scale.x, scale.y, 1f);
            inner.localRotation = Quaternion.Euler(0f, 0f, theta);
            var renderer = inner.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        // N = [c1 c2] = Rot(phi) · diag(scale) · Rot(theta); góc theo độ.
        public static void Decompose(Vector2 c1, Vector2 c2, out float phi, out Vector2 scale, out float theta)
        {
            float a = c1.x, b = c2.x, c = c1.y, d = c2.y;
            float e = (a + d) / 2f, f = (a - d) / 2f, g = (c + b) / 2f, h = (c - b) / 2f;
            var q = Mathf.Sqrt(e * e + h * h);
            var r = Mathf.Sqrt(f * f + g * g);
            var a1 = Mathf.Atan2(g, f);
            var a2 = Mathf.Atan2(h, e);
            scale = new Vector2(q + r, q - r);
            theta = (a2 - a1) * 0.5f * Mathf.Rad2Deg;
            phi = (a2 + a1) * 0.5f * Mathf.Rad2Deg;
        }
    }
}
