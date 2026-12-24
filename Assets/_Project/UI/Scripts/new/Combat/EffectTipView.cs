using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bảng hiện khi giữ nút chiêu hoặc icon trạng thái (spec Trận cờ 6.1, khung N). Cao theo nội dung, luôn nằm trọn trong khung màn.
    public sealed class EffectTipView : MonoBehaviour
    {
        [SerializeField] private RectTransform _box;
        [SerializeField] private Text _title;
        [SerializeField] private Text _detail;
        [SerializeField, Tooltip("Mỗi dòng một hiệu ứng; thừa thì ẩn")] private GameObject[] _rows;
        [SerializeField] private Image[] _icons;
        [SerializeField] private Text[] _rowTitles;
        [SerializeField] private Text[] _rowTexts;
        [SerializeField, Tooltip("Khoảng cách tới chỗ đang giữ")] private float _gap = 20f;

        public bool IsOpen => _box.gameObject.activeSelf;

        public void Show(string title, string detail, IReadOnlyList<ChessEffectLine> lines, RectTransform near)
        {
            _title.text = title;
            _detail.text = detail;
            _detail.gameObject.SetActive(detail != "");
            for (var i = 0; i < _rows.Length; i++)
            {
                _rows[i].SetActive(i < lines.Count);
                if (i >= lines.Count) continue;
                _icons[i].sprite = lines[i].Icon;
                _rowTitles[i].text = lines[i].Title;
                _rowTitles[i].color = lines[i].Color;
                _rowTexts[i].text = lines[i].Text;
            }

            _box.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_box);
            Place(near);
        }

        public void Hide() => _box.gameObject.SetActive(false);

        // Nút bên phải màn: bảng nằm bên trái nút. Icon bên trái: bảng nằm dưới icon. Không đè lên chỗ tay đang giữ.
        private void Place(RectTransform near)
        {
            var area = (RectTransform)_box.parent;
            var corners = new Vector3[4];
            near.GetWorldCorners(corners);
            Vector2 min = area.InverseTransformPoint(corners[0]), max = area.InverseTransformPoint(corners[2]);
            var bounds = area.rect;
            var size = _box.rect.size;
            var onRight = (min.x + max.x) / 2f > bounds.center.x;
            var x = onRight ? min.x - _gap - size.x : min.x;
            var y = onRight ? max.y : min.y - _gap;
            _box.localPosition = new Vector3(Mathf.Clamp(x, bounds.xMin, bounds.xMax - size.x), Mathf.Clamp(y, bounds.yMin + size.y, bounds.yMax), 0f);
        }
    }
}
