using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Một công trình trên sân và bong bóng của nó trên HUD (khung C). Chưa xây thì cả hai ẩn. CafeView gọi Refresh mỗi khi quán đổi (mỗi giây).
    public class BuildingView : MonoBehaviour
    {
        [SerializeField] private BuildingDefinition _definition;
        [SerializeField] private SpriteRenderer _body;
        [SerializeField] private SpriteRenderer _scaffold;
        [SerializeField] private Button _bubble;
        [SerializeField] private Image _bubbleBack;
        [SerializeField] private Image _bubbleIcon;
        [SerializeField] private Text _bubbleText;

        public string Id => _definition.Id;
        public Button Bubble => _bubble;
        public Vector3 BubblePoint => new(transform.position.x, _body.bounds.max.y, 0f);
        public int Order => _body.sortingOrder;
        public Bounds Bounds => _body.bounds;
        // Công trình chưa xây đang cầm trong chế độ Xây: hiện hình cấp 1, không bong bóng.
        public bool Preview { get; set; }

        public bool Hit(Vector2 world)
        {
            var bounds = _body.bounds;
            return gameObject.activeSelf && world.x >= bounds.min.x && world.x <= bounds.max.x && world.y >= bounds.min.y && world.y <= bounds.max.y;
        }

        // cell: ô góc trên của dấu chân. Hình đặt trong object theo quy ước đáy ảnh = góc trước, nên chỉ dời gốc.
        public void PlaceAt(Vector2Int cell)
        {
            const int size = BuildingDefinition.Size;
            transform.position = CafeLayout.ToWorld(cell.x + size, cell.y + size);
            var order = CafeSorting.OrderOf(CafeLayout.ToWorld(cell.x + size * 0.5f, cell.y + size * 0.5f));
            _body.sortingOrder = order;
            _scaffold.sortingOrder = order + 1;
        }

        public void Refresh(CafeService cafe, ItemLookup items)
        {
            var state = cafe.Building(Id);
            var shown = state != null || Preview;
            if (gameObject.activeSelf != shown) gameObject.SetActive(shown);
            if (state == null)
            {
                _body.sprite = _definition.ImageOf(1);
                _body.enabled = true;
                _scaffold.enabled = false;
                ShowBubble(false);
                return;
            }

            var busy = state.JobTargetLevel > 0;
            _body.sprite = _definition.ImageOf(state.Level);
            _body.enabled = state.Level > 0;
            _scaffold.enabled = busy;
            if (busy)
            {
                SetBubble(null, CafeViewText.Clock(SecondsUntil(cafe, state.JobEndUtcTicks)), false);
                return;
            }

            if (_definition.Kind == BuildingKind.Kitchen)
            {
                var next = NextDish(cafe);
                if (next == null) ShowBubble(false);
                else if (next.EndUtcTicks <= cafe.UtcNow.Ticks) SetBubble(null, UiText.Get("cafe.slot_wait"), true);
                else SetBubble(null, CafeViewText.Clock(SecondsUntil(cafe, next.EndUtcTicks)), false);
                return;
            }

            var ready = cafe.Ready(Id);
            if (ready == 0) ShowBubble(false);
            else SetBubble(IconOf(items), CafeViewText.Number(ready), ready >= _definition.Levels[state.Level - 1].Capacity);
        }

        private Sprite IconOf(ItemLookup items)
        {
            var item = items?.Find(_definition.ItemId);
            return item != null ? item.Icon : null;
        }

        // Mẻ xong sớm nhất.
        private static CookSlot NextDish(CafeService cafe)
        {
            CookSlot next = null;
            foreach (var slot in cafe.State.CookSlots)
                if (slot.DishId != "" && (next == null || slot.EndUtcTicks < next.EndUtcTicks)) next = slot;
            return next;
        }

        private static double SecondsUntil(CafeService cafe, long endTicks) => (endTicks - cafe.UtcNow.Ticks) / (double)System.TimeSpan.TicksPerSecond;

        private void SetBubble(Sprite icon, string text, bool full)
        {
            var palette = UiPalette.Current.Cafe;
            _bubbleBack.color = full ? palette.BubbleFull : palette.Bubble;
            _bubbleIcon.sprite = icon;
            _bubbleIcon.enabled = icon != null;
            // Không icon thì chữ dùng cả bong bóng.
            _bubbleText.rectTransform.offsetMin = new Vector2(icon != null ? _bubbleIcon.rectTransform.sizeDelta.x + 8f : 6f, 0f);
            _bubbleText.text = text;
            ShowBubble(true);
        }

        private void ShowBubble(bool show)
        {
            if (_bubble.gameObject.activeSelf != show) _bubble.gameObject.SetActive(show);
        }
    }
}
