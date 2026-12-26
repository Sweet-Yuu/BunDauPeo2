using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Lưới ô, vùng đỏ cấm đặt và dấu chân của món đang cầm; chỉ hiện trong chế độ Xây. Lưới là một sprite lát, cắt theo sân hoặc theo sàn tầng 2.
    public class BuildOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject _yardParts;
        [SerializeField] private GameObject _floorParts;
        // Đủ cho dấu chân lớn nhất (công trình 4×4).
        [SerializeField] private SpriteRenderer[] _cells;
        // Vòng vàng quanh món đã đặt đang chọn lại.
        [SerializeField] private SpriteRenderer _ring;

        public void Show(BuildMode mode)
        {
            _yardParts.SetActive(mode.Area != CafeArea.Floor2);
            _floorParts.SetActive(mode.Area == CafeArea.Floor2);
            var palette = UiPalette.Current.Cafe;
            var cells = mode.Cells;
            var origin = CafeLayout.OriginOf(mode.Area);
            var count = mode.Holding ? Mathf.Min(_cells.Length, cells.width * cells.height) : 0;
            _ring.gameObject.SetActive(mode.HeldIndex >= 0);
            _ring.transform.position = CafeSorting.CenterOf(new RectInt(origin.x + cells.x, origin.y + cells.y, cells.width, cells.height));
            _ring.transform.localScale = Vector3.one * Mathf.Max(cells.width, cells.height);
            for (var i = 0; i < _cells.Length; i++)
            {
                _cells[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                _cells[i].transform.position = CafeSorting.CenterOf(new RectInt(origin.x + cells.x + i % cells.width, origin.y + cells.y + i / cells.width, 1, 1));
                _cells[i].color = mode.Valid ? palette.PlaceValid : palette.PlaceInvalid;
            }
        }
    }
}
