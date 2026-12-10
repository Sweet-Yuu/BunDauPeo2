using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using System.Collections.Generic;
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

        private readonly List<GameObject> _batches = new();
        private FloorPart[] _parts;
        private SpriteRenderer[] _renderers;
        private RestaurantService _service;
        private int _n = -1;
        private int _d = -1;
        private int _rows = -1;

        // 0 = chưa mở, 1 = sàn chính, 2 = sân cỏ (dải dưới và dải phải của chữ L).
        // n = số cột sàn chính, rows = số hàng (0 = vuông).
        public static int CellKind(int col, int row, int n, int d, int rows = 0)
        {
            if (rows <= 0) rows = n;
            if (col >= 0 && col < n && row >= 0 && row < rows) return 1;
            if (row >= rows && row < rows + d && col >= 0 && col < n + d) return 2;
            if (col >= n && col < n + d && row >= 0 && row < rows) return 2;
            return 0;
        }

        // Mảng vườn ngoài tường trái, dưới phòng bếp: cỏ từ hàng KitchenRows tới hết sân.
        public static bool LeftYardOpen(int row, int rows, int d) => row >= FurnitureLayout.KitchenRows && row < rows + d;

        public static int DirtStains(float dirt)
        {
            var count = 0;
            foreach (var level in DirtLevels)
                if (dirt > level) count++;
            return count;
        }

        public int N => _n;
        public int D => _d;
        public int Rows => _rows;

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
            if (_service?.Furniture != null) Apply(_service.Furniture.MainSize, _service.Furniture.YardDepth, _service.Furniture.MainRows);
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

        // n = cột sàn chính, rows = hàng (0 = bằng n).
        public void Apply(int n, int d, int rows = 0)
        {
            if (rows <= 0) rows = n;
            if (_parts == null || (n == _n && d == _d && rows == _rows)) return;

            _n = n;
            _d = d;
            _rows = rows;
            var edge = n + d;
            var edgeRows = rows + d;
            for (var i = 0; i < _parts.Length; i++)
            {
                var part = _parts[i];
                switch (part.Kind)
                {
                    case FloorPartKind.Floor:
                    {
                        var kind = CellKind(part.Col, part.Row, n, d, rows);
                        Show(part, kind != 0);
                        if (kind == 2) _renderers[i].sprite = _grass;
                        else if (kind == 1) _renderers[i].sprite = part.Col == 0 ? (part.Row == 0 ? _floorCorner : _floorLeft) : (part.Row == 0 ? _floorBack : _floor);
                        break;
                    }
                    case FloorPartKind.LeftYard:
                        Show(part, LeftYardOpen(part.Row, rows, d));
                        break;
                    case FloorPartKind.Grid:
                    {
                        var zone = FurnitureLayout.ZoneOf(part.Col, part.Row, n, d, rows);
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
                        PlacePost(part, i, -3.4f + part.Col, edgeRows + 0.5f, -3.4f + part.Col <= edge + 0.5f);
                        break;
                    case FloorPartKind.PostLeft:
                        PlacePost(part, i, -3.4f, FurnitureLayout.KitchenRows + part.Col, FurnitureLayout.KitchenRows + part.Col <= edgeRows + 0.5f);
                        break;
                    case FloorPartKind.PostRight:
                        PlacePost(part, i, edge + 0.5f, -0.4f + part.Col, -0.4f + part.Col <= edgeRows + 0.5f);
                        break;
                    // Tường lặp theo N (user chốt 2026-12-09: thêm mảng tường khi sàn mở rộng): tường sau c < cột, đầu tường ở c = cột; tường trái r < hàng, đầu tường ở r = max(hàng, 9) (cửa hông chiếm r ∈ [7, 9)).
                    case FloorPartKind.WallBack:
                        Show(part, part.Col < n);
                        break;
                    case FloorPartKind.WallBackCap:
                        Show(part, part.Col == n);
                        break;
                    case FloorPartKind.WallLeft:
                        Show(part, part.Col < rows);
                        break;
                    case FloorPartKind.WallLeftCap:
                        Show(part, part.Col == Mathf.Max(rows, SideDoorEnd));
                        break;
                    case FloorPartKind.Decor:
                    {
                        var shift = (part.AlongRows ? edgeRows : edge) - BaseEdge;
                        part.transform.localPosition = part.BasePos + part.ShiftPerEdge * shift;
                        _renderers[i].sortingOrder = part.BaseOrder + Mathf.RoundToInt(-part.ShiftPerEdge.y * 40f * shift);
                        break;
                    }
                }
            }

            RebuildBatches();
        }

        // Ô sàn/cỏ cùng ảnh và cùng thứ tự vẽ gộp thành một mesh (Phiên 5d: ~285 SpriteRenderer = ~285 draw call trong URP 2D). SpriteRenderer giữ nguyên
        // (vẫn bật object, chỉ tắt renderer) nên Inspector và test đổi ảnh/ô như cũ; chỉ dựng lại khi cỡ sàn đổi.
        private void RebuildBatches()
        {
            foreach (var go in _batches)
            {
                if (go == null) continue;
                Destroy(go.GetComponent<MeshFilter>().sharedMesh);
                Destroy(go.GetComponent<MeshRenderer>().sharedMaterial);
                Destroy(go);
            }

            _batches.Clear();
            var groups = new Dictionary<(Sprite, int, int), List<SpriteRenderer>>();
            for (var i = 0; i < _parts.Length; i++)
            {
                if (!IsMergeable(_parts[i].Kind)) continue;
                var r = _renderers[i];
                if (r == null) continue;
                var mergeable = _parts[i].gameObject.activeSelf && r.sprite != null && r.sprite.texture != null && Application.isPlaying;
                r.enabled = !mergeable;
                if (!mergeable) continue;
                var key = (r.sprite, r.sortingOrder, r.sortingLayerID);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<SpriteRenderer>();
                list.Add(r);
            }

            foreach (var group in groups)
                _batches.Add(BuildBatch(group.Key.Item1, group.Value));
        }

        // Ô sàn/cỏ và đoạn tường: vị trí cố định, thứ tự vẽ cố định. Trụ rào và đồ sân đổi thứ tự theo chân người nên không gộp.
        private static bool IsMergeable(FloorPartKind kind) => kind is FloorPartKind.Floor or FloorPartKind.LeftYard or FloorPartKind.WallBack or FloorPartKind.WallBackCap or FloorPartKind.WallLeft or FloorPartKind.WallLeftCap;

        private GameObject BuildBatch(Sprite sprite, List<SpriteRenderer> tiles)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            foreach (var tile in tiles)
            {
                var offset = vertices.Count;
                foreach (var v in sprite.vertices) vertices.Add(transform.InverseTransformPoint(tile.transform.TransformPoint(v)));
                uvs.AddRange(sprite.uv);
                for (var k = 0; k < sprite.vertices.Length; k++) colors.Add(tile.color);
                foreach (var tri in sprite.triangles) triangles.Add(offset + tri);
            }

            var mesh = new Mesh { name = "FloorBatch_" + sprite.name, indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            var first = tiles[0];
            var go = new GameObject("FloorBatch_" + sprite.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(first.sharedMaterial) { mainTexture = sprite.texture };
            mr.sortingLayerID = first.sortingLayerID;
            mr.sortingOrder = first.sortingOrder;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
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
