using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunDauPeo.UI
{
    // Dựng món nội thất trong thế giới theo FurnitureService.Layout: mỗi món là mặt trên hình bình hành + mặt trước chữ nhật + mặt bên trái (hình tạm, tô màu Tint).
    // Chỉ dựng lại khi bố cục đổi (event Changed), không làm gì mỗi khung.
    public class FurnitureWorldView : MonoBehaviour
    {
        public const int MaxTables = 8;
        // Số thứ tự vẽ: hàng giữa món × 20, cùng thang với người (RestaurantView: y × 40, y = −hàng × 0,5).
        private const float OrderPerRow = 20f;

        // Hình vuông tạm (UISprite) cho mọi mặt.
        [SerializeField] private Sprite _sprite;
        [SerializeField] private Sprite _dishSprite;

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
            _spots.Rebuild(layout);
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
            group.sortingOrder = Mathf.RoundToInt((placed.Row + size.y / 2f) * OrderPerRow);

            var corner = GridMath.CellToWorld(placed.Col, placed.Row) + lift;
            IsoShapes.Face(root.transform, "Top", _sprite, corner, cAxis * size.x, rAxis * size.y, tint, 2);
            if (height > 0f)
            {
                var down = new Vector2(0f, -height);
                // Mặt trước chữ nhật dưới cạnh trước của mặt trên; mặt bên trái dưới cạnh trái (hình xiên theo r).
                IsoShapes.Face(root.transform, "Front", _sprite, GridMath.CellToWorld(placed.Col, placed.Row + size.y) + lift, cAxis * size.x, down, Shade(tint, 0.75f));
                IsoShapes.Face(root.transform, "SideLeft", _sprite, corner, rAxis * size.y, down, Shade(tint, 0.6f));
            }

            if (def.Kind == FurnitureKind.Table && placed.Index >= 0 && placed.Index < MaxTables)
            {
                // Đĩa nằm giữa mặt bàn.
                var dish = new GameObject("Dish_PH_40x24");
                dish.transform.SetParent(root.transform, false);
                var center = GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f) + lift;
                dish.transform.localPosition = center;
                dish.transform.localScale = new Vector3(0.4f / _dishSprite.bounds.size.x, 0.24f / _dishSprite.bounds.size.y, 1f);
                var renderer = dish.AddComponent<SpriteRenderer>();
                renderer.sprite = _dishSprite;
                renderer.color = new Color(0.95f, 0.95f, 0.95f);
                renderer.sortingOrder = 3;
                dish.SetActive(false);
                _dishes[placed.Index] = dish;
            }

            _pieces.Add(root);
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
