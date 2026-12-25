using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Số bật từng chữ từ trái sang (spec game feel 3.1). Phóng từng chữ ngay trên lưới của Text; đặt trên Outline để viền phóng theo.
    [RequireComponent(typeof(Text))]
    public sealed class HitNumber : BaseMeshEffect
    {
        [SerializeField] [Tooltip("Màu lúc vừa bật của số đòn nặng")] private Color _flash = Color.white;

        private Text _text;
        private float _elapsed = float.MaxValue;

        // Chưa hiện chữ nào cho tới hết delay. Độ trong suốt do nơi gọi tự chỉnh, ở đây giữ nguyên.
        public void Show(string text, Color color, int size, bool whiteFirst, float delay = 0f)
        {
            if (_text == null) _text = GetComponent<Text>();
            DOTween.Kill(this);
            gameObject.SetActive(true);
            _text.text = text;
            _text.fontSize = _text.resizeTextMaxSize = size;
            _text.color = color;
            var feel = UiTuning.Current.ChessFeel;
            var white = whiteFirst ? feel.NumberWhite : 0f;
            var seconds = delay + Mathf.Max(white, (text.Length - 1) * feel.DigitGap + feel.DigitSeconds);
            UiTween.Value(this, seconds, Ease.Linear, k =>
            {
                _elapsed = k * seconds - delay;
                var now = _elapsed < white ? _flash : color;
                now.a = _text.color.a;
                _text.color = now;
                _text.SetVerticesDirty();
            }, manual: true);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var feel = UiTuning.Current.ChessFeel;
            var vertex = default(UIVertex);
            for (var first = 0; first + 3 < vh.currentVertCount; first += 4)
            {
                var part = HitFeel.Part(_elapsed, first / 4 * feel.DigitGap, feel.DigitSeconds);
                if (part >= 1f) continue;
                var scale = _elapsed < first / 4 * feel.DigitGap ? 0f : HitFeel.Eased(feel.NumberPop, 1f, part, Ease.OutBack);
                vh.PopulateUIVertex(ref vertex, first);
                var corner = vertex.position;
                vh.PopulateUIVertex(ref vertex, first + 2);
                var middle = (corner + vertex.position) * 0.5f;
                for (var i = first; i < first + 4; i++)
                {
                    vh.PopulateUIVertex(ref vertex, i);
                    vertex.position = middle + (vertex.position - middle) * scale;
                    vh.SetUIVertex(vertex, i);
                }
            }
        }
    }
}
