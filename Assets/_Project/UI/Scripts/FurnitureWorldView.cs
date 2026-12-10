using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunDauPeo.UI
{
    // Dựng món nội thất trong thế giới theo FurnitureService.Layout: mỗi món là mặt trên hình bình hành + mặt trước chữ nhật + mặt bên phải (hình tạm, tô màu Tint).
    // Chỉ dựng lại khi bố cục đổi (event Changed), không làm gì mỗi khung.
    public class FurnitureWorldView : MonoBehaviour
    {
        public const int MaxTables = 8;
        // Số thứ tự vẽ = −40 × y thế giới của tâm dấu chân, cùng thang với người (RestaurantView).
        private const float OrderPerWorldY = -40f;

        // Hình tạm đã vẽ sẵn cho mỗi món (tìm theo FurnitureDefinition.Id), một hình cho mỗi hướng xoay; thay ở Inspector bằng ảnh thật được.
        // Quy ước ảnh: rộng đúng hộp bao dấu chân (w·Rộng ô + h·Shear), đáy ảnh = đáy hộp bao, phần thừa phía trên là chiều cao món; pivot giữa.
        [System.Serializable]
        public class FurnitureArt
        {
            public string Id;
            public Sprite Rot0;
            public Sprite Rot1;
        }

        // Mặt bàn cao bao nhiêu trong ảnh bàn (đĩa đặt ở độ cao này); đổi ảnh bàn thì chỉnh số này.
        public const float TableTopHeight = 0.5f;

        // Món chưa có hình riêng: khối từ hình vuông trắng (Square_PH), tô màu Tint, cao BlockHeight.
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Sprite _dishSprite;
        [SerializeField] private FurnitureArt[] _art = System.Array.Empty<FurnitureArt>();

        private readonly RestaurantSpots _spots = new();
        private readonly GameObject[] _dishes = new GameObject[MaxTables];
        private readonly List<GameObject> _pieces = new();
        private FurnitureService _service;

        public RestaurantSpots Spots => _spots;

        // Đĩa của bàn `table` (null nếu bàn chưa có): bật khi có khách đang ăn.
        public GameObject Dish(int table) => table >= 0 && table < _dishes.Length ? _dishes[table] : null;

        private void OnEnable()
        {
            try
            {
                _service = ServiceLocator.Get<RestaurantService>().Furniture;
            }
            catch (System.InvalidOperationException)
            {
                _service = null;
            }

            if (_service == null) return;
            _service.Changed += Resync;
            Resync();
        }

        private void OnDisable()
        {
            if (_service != null) _service.Changed -= Resync;
            _service = null;
        }

        private void Resync() => Sync(_service.Layout());

        // Trượt món `index` (vị trí trong layout vừa Sync) từ lệch `offset` về chỗ của nó trong `seconds` (món bay của nháp); chỉ là hình, không đổi bố cục.
        public void Slide(int index, Vector2 offset, float seconds)
        {
            _slide = null;
            if (index < 0 || index >= _pieces.Count || offset.sqrMagnitude < 1e-6f || seconds <= 0f) return;
            _slide = _pieces[index].transform;
            _slideOffset = offset;
            _slideLeft = seconds;
            _slideTotal = seconds;
            _slide.localPosition = offset;
        }

        private Transform _slide;
        private Vector2 _slideOffset;
        private float _slideLeft, _slideTotal;

        private void Update()
        {
            if (_slide == null) return;
            _slideLeft -= Time.unscaledDeltaTime;
            var t = Mathf.Clamp01(_slideLeft / _slideTotal);
            _slide.localPosition = _slideOffset * (t * t * (3f - 2f * t));
            if (_slideLeft <= 0f) _slide = null;
        }

        public void Sync(IReadOnlyList<PlacedFurniture> layout)
        {
            foreach (var piece in _pieces)
            {
                if (Application.isPlaying) Destroy(piece);
                else DestroyImmediate(piece);
            }

            _pieces.Clear();
            _slide = null;
            System.Array.Clear(_dishes, 0, _dishes.Length);
            for (var i = 0; i < layout.Count; i++) Build(layout[i]);
            if (_service != null) _spots.Rebuild(layout, _service.MainSize, _service.YardDepth, _service.MainRows);
            else _spots.Rebuild(layout);
        }

        private void Build(PlacedFurniture placed)
        {
            var def = placed.Def;
            var size = placed.Size;
            var tint = def.Tint;
            var height = def.BlockHeight;
            var lift = new Vector2(0f, height);
            var cAxis = GridMath.CAxis;
            var rAxis = GridMath.RAxis;
            var root = new GameObject(PieceName(placed));
            root.transform.SetParent(transform, false);
            var group = root.AddComponent<SortingGroup>();
            group.sortingOrder = Mathf.RoundToInt(GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f).y * OrderPerWorldY);

            var art = ArtFor(placed);
            if (art != null)
            {
                // Ảnh rộng đúng hộp bao dấu chân, đáy ảnh = đáy hộp; phần thừa phía trên là chiều cao món.
                var box = GridMath.FootprintBounds(placed.Col, placed.Row, size.x, size.y);
                var piece = new GameObject("Art");
                piece.transform.SetParent(root.transform, false);
                piece.transform.localPosition = new Vector3(box.center.x, box.yMin + art.bounds.size.y / 2f, 0f);
                var artRenderer = piece.AddComponent<SpriteRenderer>();
                artRenderer.sprite = art;
                artRenderer.sortingOrder = 2;
                lift = new Vector2(0f, def.Kind == FurnitureKind.Table ? TableTopHeight : height);
            }

            var corner = GridMath.CellToWorld(placed.Col, placed.Row) + lift;
            if (art == null) IsoShapes.Face(root.transform, "Top", _sprite, corner, cAxis * size.x, rAxis * size.y, tint, 2);
            if (art == null && height > 0f)
            {
                var down = new Vector2(0f, -height);
                // Mặt trước chữ nhật dưới cạnh trước của mặt trên; mặt bên phải dưới cạnh phải (hình xiên theo r; cạnh trái quay lưng về người xem).
                IsoShapes.Face(root.transform, "Front", _sprite, GridMath.CellToWorld(placed.Col, placed.Row + size.y) + lift, cAxis * size.x, down, Shade(tint, 0.75f));
                IsoShapes.Face(root.transform, "SideRight", _sprite, GridMath.CellToWorld(placed.Col + size.x, placed.Row) + lift, rAxis * size.y, down, Shade(tint, 0.6f));
            }

            if (def.Kind == FurnitureKind.Table && placed.Index >= 0 && placed.Index < MaxTables)
            {
                // Đĩa nằm giữa mặt bàn.
                var dish = new GameObject("Dish_PH_40x24");
                dish.transform.SetParent(root.transform, false);
                var center = GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f) + lift;
                dish.transform.localPosition = center;
                var renderer = dish.AddComponent<SpriteRenderer>();
                renderer.sprite = _dishSprite;
                renderer.color = new Color(0.95f, 0.95f, 0.95f);
                renderer.sortingOrder = 3;
                dish.SetActive(false);
                _dishes[placed.Index] = dish;
            }

            _pieces.Add(root);
        }

        private Sprite ArtFor(PlacedFurniture placed)
        {
            foreach (var entry in _art)
                if (entry != null && entry.Id == placed.Def.Id) return (placed.Rotation & 1) == 0 ? entry.Rot0 : entry.Rot1;
            return null;
        }

        private static string PieceName(PlacedFurniture placed) => placed.Def.Kind switch
        {
            FurnitureKind.Kitchen => "Kitchen",
            FurnitureKind.Cashier => "Counter",
            FurnitureKind.Table => $"Table{placed.Index}",
            _ => $"{placed.Def.Id}_{placed.Index}_PH_{placed.Size.x * 100}x{placed.Size.y * 100}",
        };

        private static Color Shade(Color color, float factor) => new(color.r * factor, color.g * factor, color.b * factor, color.a);
    }
}
