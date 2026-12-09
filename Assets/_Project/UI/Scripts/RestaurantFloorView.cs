using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Sàn và sân lớn dần theo cấp người chơi (spec redesign 5.3, user chốt 2026-12-09: khu mới hiện ra bình thường, không che mờ; hai tường giữ nguyên).
    // Scene có sẵn mọi ô ở cỡ tối đa (FloorPart); view chỉ bật phần đã mở, đổi ảnh sàn/cỏ, dời hàng rào và đồ trang trí sân, hiện vệt bẩn theo độ bẩn.
    public class RestaurantFloorView : MonoBehaviour
    {
        public const int SideDoorEnd = 9;
        public const int BaseEdge = 12; // sân khi dựng scene = 10 + 2
        public static readonly float[] DirtLevels = { 40f, 60f, 80f };

        [SerializeField] private Sprite _floor;
        [SerializeField] private Sprite _floorBack;
        [SerializeField] private Sprite _floorLeft;
        [SerializeField] private Sprite _floorCorner;
        [SerializeField] private Sprite _grass;
        [SerializeField] private Sprite _gridMain;
        [SerializeField] private Sprite _gridYard;
        [SerializeField] private Sprite _gridKitchen;
        [SerializeField] private Sprite _gridEntrance;

        private FloorPart[] _parts;
        private SpriteRenderer[] _renderers;
        private RestaurantService _service;
        private int _n = -1;
        private int _d = -1;

        // 0 = chưa mở, 1 = sàn chính, 2 = sân cỏ (dải dưới và dải phải của chữ L).
        public static int CellKind(int col, int row, int n, int d)
        {
            if (col >= 0 && col < n && row >= 0 && row < n) return 1;
            if (row >= n && row < n + d && col >= 0 && col < n + d) return 2;
            if (col >= n && col < n + d && row >= 0 && row < n) return 2;
            return 0;
        }

        // Mảng vườn ngoài tường trái, dưới phòng bếp: cỏ từ hàng KitchenRows tới hết sân.
        public static bool LeftYardOpen(int row, int n, int d) => row >= FurnitureLayout.KitchenRows && row < n + d;

        public static int DirtStains(float dirt)
        {
            var count = 0;
            foreach (var level in DirtLevels)
                if (dirt > level) count++;
            return count;
        }

        public int N => _n;
        public int D => _d;

        private void OnEnable()
        {
            _parts = GetComponentsInChildren<FloorPart>(true);
            _renderers = new SpriteRenderer[_parts.Length];
            for (var i = 0; i < _parts.Length; i++) _renderers[i] = _parts[i].GetComponent<SpriteRenderer>();

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (System.InvalidOperationException)
            {
                _service = null;
            }

            if (_service?.Furniture != null) _service.Furniture.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_service?.Furniture != null) _service.Furniture.Changed -= Refresh;
            _service = null;
        }

        private void Refresh()
        {
            if (_service?.Furniture != null) Apply(_service.Furniture.MainSize, _service.Furniture.YardDepth);
            else Apply(FurnitureLayout.Size, FurnitureLayout.YardDepth);
        }

        private void Update()
        {
            if (_service?.Hygiene != null) ApplyDirt((float)_service.Hygiene.Dirt);
        }

        public void ApplyDirt(float dirt)
        {
            var stains = DirtStains(dirt);
            for (var i = 0; i < _parts.Length; i++)
                if (_parts[i].Kind == FloorPartKind.Dirt && _parts[i].gameObject.activeSelf != _parts[i].Col < stains)
                    _parts[i].gameObject.SetActive(_parts[i].Col < stains);
        }

        public void Apply(int n, int d)
        {
            if (_parts == null || (n == _n && d == _d)) return;

            _n = n;
            _d = d;
            var edge = n + d;
            for (var i = 0; i < _parts.Length; i++)
            {
                var part = _parts[i];
                switch (part.Kind)
                {
                    case FloorPartKind.Floor:
                    {
                        var kind = CellKind(part.Col, part.Row, n, d);
                        Show(part, kind != 0);
                        if (kind == 2) _renderers[i].sprite = _grass;
                        else if (kind == 1) _renderers[i].sprite = part.Col == 0 ? (part.Row == 0 ? _floorCorner : _floorLeft) : (part.Row == 0 ? _floorBack : _floor);
                        break;
                    }
                    case FloorPartKind.LeftYard:
                        Show(part, LeftYardOpen(part.Row, n, d));
                        break;
                    case FloorPartKind.Grid:
                    {
                        var zone = FurnitureLayout.ZoneOf(part.Col, part.Row, n, d);
                        Show(part, zone != Zone.None);
                        _renderers[i].sprite = zone switch
                        {
                            Zone.Main => _gridMain,
                            Zone.Kitchen => _gridKitchen,
                            Zone.Entrance => _gridEntrance,
                            _ => _gridYard,
                        };
                        break;
                    }
                    case FloorPartKind.PostFront:
                        PlacePost(part, i, -3.4f + part.Col, edge + 0.5f, -3.4f + part.Col <= edge + 0.5f);
                        break;
                    case FloorPartKind.PostLeft:
                        PlacePost(part, i, -3.4f, FurnitureLayout.KitchenRows + part.Col, FurnitureLayout.KitchenRows + part.Col <= edge + 0.5f);
                        break;
                    case FloorPartKind.PostRight:
                        PlacePost(part, i, edge + 0.5f, -0.4f + part.Col, -0.4f + part.Col <= edge + 0.5f);
                        break;
                    // Tường lặp theo N (user chốt 2026-12-09: thêm mảng tường khi sàn mở rộng): tường sau c < N, đầu tường ở c = N; tường trái r < N, đầu tường ở r = max(N, 9) (cửa hông chiếm r ∈ [7, 9)).
                    case FloorPartKind.WallBack:
                        Show(part, part.Col < n);
                        break;
                    case FloorPartKind.WallBackCap:
                        Show(part, part.Col == n);
                        break;
                    case FloorPartKind.WallLeft:
                        Show(part, part.Col < n);
                        break;
                    case FloorPartKind.WallLeftCap:
                        Show(part, part.Col == Mathf.Max(n, SideDoorEnd));
                        break;
                    case FloorPartKind.Decor:
                    {
                        var shift = edge - BaseEdge;
                        part.transform.localPosition = part.BasePos + part.ShiftPerEdge * shift;
                        _renderers[i].sortingOrder = part.BaseOrder + Mathf.RoundToInt(-part.ShiftPerEdge.y * 40f * shift);
                        break;
                    }
                }
            }
        }

        private static void Show(FloorPart part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        // Trụ đứng trên đường nghiêng của lưới: chân ở (c, r), thứ tự vẽ theo y chân như người.
        private void PlacePost(FloorPart part, int index, float c, float r, bool visible)
        {
            Show(part, visible);
            if (!visible) return;

            var foot = GridMath.CellToWorld(c, r);
            part.transform.localPosition = new Vector3(foot.x, foot.y + (_renderers[index].sprite != null ? _renderers[index].sprite.bounds.extents.y : 0f), 0f);
            _renderers[index].sortingOrder = Mathf.RoundToInt(foot.y * -40f);
        }
    }
}
