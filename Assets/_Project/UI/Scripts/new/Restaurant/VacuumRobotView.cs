using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Robot hút bụi (_PH, không bấm được): có món robot (CleaningPerSecond >= 0,1) đã đặt thì đi lang thang trên sàn chính, không thì ẩn.
    public class VacuumRobotView : MonoBehaviour
    {
        public const float RobotCleaning = 0.1f;
        public const float Speed = 0.7f;

        [SerializeField] private SpriteRenderer _renderer;

        private RestaurantService _service;
        private Vector2 _target;
        private System.Random _random;

        // Có món dọn dẹp đủ mạnh (robot) trong bố cục đang đặt.
        public static bool HasRobot(System.Collections.Generic.IEnumerable<PlacedFurniture> layout)
        {
            foreach (var piece in layout)
                if (piece.Def.CleaningPerSecond >= RobotCleaning) return true;
            return false;
        }

        private void OnEnable()
        {
            _random = new System.Random(7);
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
            var show = _service?.Furniture != null && HasRobot(_service.Furniture.Layout());
            if (_renderer.enabled == show) return;

            _renderer.enabled = show;
            if (show)
            {
                transform.localPosition = GridMath.CellToWorld(1.5f, 1.5f);
                _target = transform.localPosition;
            }
        }

        private void Update()
        {
            if (!_renderer.enabled) return;

            Vector2 position = transform.localPosition;
            if (position == _target)
            {
                var n = _service.Furniture.MainSize;
                var rows = _service.Furniture.MainRows;
                _target = GridMath.CellToWorld(0.5f + (float)_random.NextDouble() * (n - 1), 0.5f + (float)_random.NextDouble() * (rows - 1));
            }

            position = Vector2.MoveTowards(position, _target, Speed * Time.deltaTime);
            transform.localPosition = new Vector3(position.x, position.y, 0f);
            _renderer.sortingOrder = Mathf.RoundToInt(position.y * -40f) + 1;
        }
    }
}
