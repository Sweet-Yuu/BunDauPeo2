using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.Rendering;

namespace BunDauPeo.UI
{
    public enum CafeBubble { None, Dish, NoDish, Lost, Mark }

    // Một con mèo trong quán (khách, thu ngân, mèo khách): đứng đúng ô, dáng đi, bong bóng trên đầu (khung A, B).
    // Bong bóng là sprite trong thế giới chứ không phải UI: 12 khách đi liên tục mà không bắt Canvas vẽ lại.
    public class CustomerView : MonoBehaviour
    {
        // Bong bóng nằm trên mọi đồ đạc nhưng dưới Canvas.
        public const int BubbleOrder = 9000;
        private const float PixelToWorld = 0.01f;

        [SerializeField] private SortingGroup _group;
        [SerializeField] private Transform _figure;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _bubble;
        [SerializeField] private SpriteRenderer _dish;
        [SerializeField] private Sprite _dishBubble;
        [SerializeField] private Sprite _noDishBubble;
        [SerializeField] private Sprite _lostBubble;
        // Mèo khách có việc để giao.
        [SerializeField] private Sprite _markBubble;

        private float _face = 1f;
        private string _dishId = "";

        // Id khách đang hiện, 0 = trống.
        public int CustomerId { get; private set; }
        public int Order => _group.sortingOrder;
        public Bounds Bounds => _body.bounds;

        public static CafeBubble BubbleOf(CafeCustomer customer)
        {
            if (customer.State == CafeCustomerState.Confused) return CafeBubble.Lost;
            if (customer.State == CafeCustomerState.Ordering && customer.FoundNothing) return CafeBubble.NoDish;
            return customer.DishId != "" && customer.State != CafeCustomerState.Sitting ? CafeBubble.Dish : CafeBubble.None;
        }

        public void Take(int customerId, Sprite cat)
        {
            CustomerId = customerId;
            _dishId = "";
            _body.sprite = cat;
            Say(CafeBubble.None, null);
            gameObject.SetActive(true);
        }

        public void Release()
        {
            CustomerId = 0;
            gameObject.SetActive(false);
        }

        public void Stand(Vector2 foot)
        {
            transform.position = foot;
            var order = CafeSorting.OrderOf(foot);
            if (_group.sortingOrder != order) _group.sortingOrder = order;
        }

        // Cột tăng thì sang phải màn hình, hàng tăng thì sang trái.
        public void Face(Vector2Int direction)
        {
            var right = direction.x - direction.y;
            if (right != 0) _face = right > 0 ? 1f : -1f;
        }

        public void Pose(float lift, bool walking, float time)
        {
            var pose = walking ? WalkPose.At(time) : WalkPose.Idle;
            var squash = walking ? WalkPose.Squash(pose.Lift) : WalkPose.Breathe(time);
            _figure.localPosition = new Vector3(0f, lift + pose.Lift * PixelToWorld, 0f);
            _figure.localRotation = Quaternion.Euler(0f, 0f, pose.Angle);
            _figure.localScale = new Vector3(_face * squash.X, squash.Y, 1f);
        }

        // Tra hình món chỉ khi món đổi.
        public void Say(CafeCustomer customer, CafeConfig config)
        {
            var bubble = BubbleOf(customer);
            if (bubble == CafeBubble.Dish && _dishId != customer.DishId)
            {
                _dishId = customer.DishId;
                var dish = config.Dish(_dishId);
                _dish.sprite = dish != null ? dish.Image : null;
            }

            Say(bubble, _dish.sprite);
        }

        // Dấu "!" của mèo khách; nhiệm vụ ẩn thì nhuộm vàng đậm.
        public void Mark(bool shown, bool hidden)
        {
            Say(shown ? CafeBubble.Mark : CafeBubble.None, null);
            _bubble.color = hidden ? UiPalette.Current.Cafe.HiddenQuest : Color.white;
        }

        public bool Hit(Vector2 world)
        {
            var bounds = _body.bounds;
            return world.x >= bounds.min.x && world.x <= bounds.max.x && world.y >= bounds.min.y && world.y <= bounds.max.y;
        }

        private void Say(CafeBubble bubble, Sprite dish)
        {
            var shown = bubble != CafeBubble.None;
            if (_bubble.gameObject.activeSelf != shown) _bubble.gameObject.SetActive(shown);
            if (!shown) return;
            var back = bubble switch
            {
                CafeBubble.Dish => _dishBubble,
                CafeBubble.NoDish => _noDishBubble,
                CafeBubble.Lost => _lostBubble,
                _ => _markBubble,
            };
            if (_bubble.sprite != back) _bubble.sprite = back;
            var showDish = bubble == CafeBubble.Dish && dish != null;
            if (_dish.enabled != showDish) _dish.enabled = showDish;
        }
    }
}
