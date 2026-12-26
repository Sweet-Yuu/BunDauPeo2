using System;
using System.Text;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bếp (khung F): 3 chỗ nấu bên trái, chọn món hot hôm nay và số phần bên phải.
    public class KitchenPopup : MonoBehaviour, IHubOverlay
    {
        [Serializable]
        public class SlotRow
        {
            public Button Button;
            public Image Frame;
            public Image Picture;
            public Text Name;
            public Text Status;
            public GameObject BarRoot;
            public Image Bar;
        }

        [Serializable]
        public class DishPick
        {
            public Button Button;
            public Image Frame;
            public Image Picture;
            public Text Name;
            public Text Price;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Text _title;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private SlotRow[] _slots;
        [SerializeField] private Text _counterLine;
        [SerializeField] private Text _pickTitle;
        [SerializeField] private DishPick[] _picks;
        [SerializeField] private Text _needLine;
        [SerializeField] private Button _minus;
        [SerializeField] private Button _plus;
        [SerializeField] private Slider _slider;
        [SerializeField] private Text _countText;
        [SerializeField] private Text _sumLine;
        [SerializeField] private Button _cookButton;
        [SerializeField] private Text _cookLabel;
        [SerializeField] private Text _message;

        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;
        private Inventory _inventory;
        private string _kitchenId;
        private string _dishId = "";
        private int _slot;
        private int _count;
        // Người chơi chưa tự chỉnh số phần: luôn để tối đa.
        private bool _useMax = true;
        private bool _sending;

        // Bấm "Nâng cấp": CafeView mở khung D của Bếp.
        public event Action<string> UpgradeRequested;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config) || !ServiceLocator.TryGet(out _inventory))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
            _upgradeButton.onClick.AddListener(AskUpgrade);
            for (var i = 0; i < _slots.Length; i++)
            {
                var slot = i;
                _slots[i].Button.onClick.AddListener(() => PickSlot(slot));
            }

            for (var i = 0; i < _picks.Length; i++)
            {
                var pick = i;
                _picks[i].Button.onClick.AddListener(() => PickDish(pick));
            }

            _minus.onClick.AddListener(Less);
            _plus.onClick.AddListener(More);
            _slider.onValueChanged.AddListener(SetCount);
            _cookButton.onClick.AddListener(Cook);
            _cafe.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            _upgradeButton.onClick.RemoveListener(AskUpgrade);
            foreach (var slot in _slots) slot.Button.onClick.RemoveAllListeners();
            foreach (var pick in _picks) pick.Button.onClick.RemoveAllListeners();
            _minus.onClick.RemoveListener(Less);
            _plus.onClick.RemoveListener(More);
            _slider.onValueChanged.RemoveListener(SetCount);
            _cookButton.onClick.RemoveListener(Cook);
            _cafe.Changed -= Refresh;
            _cafe = null;
        }

        // dishId: món chọn sẵn (nút Nấu ở bảng Hot); trống thì giữ món đang chọn.
        public void Open(string kitchenId, string dishId = "")
        {
            if (_cafe == null || _cafe.Building(kitchenId) is not { Level: > 0 }) return;
            _kitchenId = kitchenId;
            if (dishId != "") _dishId = dishId;
            _useMax = true;
            _slot = Mathf.Max(0, _cafe.State.CookSlots.FindIndex(s => s.DishId == ""));
            _message.text = "";
            PopupMotion.Open(_root);
            Refresh();
        }

        public void Close() => PopupMotion.Close(_root);

        private void AskUpgrade()
        {
            Close();
            UpgradeRequested.SafeInvoke(_kitchenId);
        }

        private void PickSlot(int slot)
        {
            _slot = slot;
            Refresh();
        }

        private void PickDish(int index)
        {
            if (index >= _cafe.HotDishes.Count) return;
            _dishId = _cafe.HotDishes[index];
            _useMax = true;
            Refresh();
        }

        private void Less() => SetCount(_count - 1);
        private void More() => SetCount(_count + 1);

        private void SetCount(float value)
        {
            _count = Mathf.RoundToInt(value);
            _useMax = false;
            Refresh();
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            var kitchen = _cafe.Building(_kitchenId);
            // Reset, hoặc Bếp vừa bắt đầu nâng cấp.
            if (kitchen == null || kitchen.Level == 0 || kitchen.JobTargetLevel > 0)
            {
                Close();
                return;
            }

            var level = _config.Building(_kitchenId).Levels[kitchen.Level - 1];
            var hot = _cafe.HotDishes;
            // Sang ngày thì món đang chọn có thể không còn hot.
            if (hot.Count > 0 && !Contains(hot, _dishId)) _dishId = hot[0];

            _title.text = UiText.Format("cafe.popup_title", _config.Building(_kitchenId).DisplayName, kitchen.Level);
            for (var i = 0; i < _slots.Length; i++) RefreshSlot(i);
            var counter = BuildingPopup.CounterTotal(_cafe);
            _counterLine.text = UiText.Format(counter >= level.CounterCap ? "cafe.counter_full" : "cafe.counter", counter, level.CounterCap);
            for (var i = 0; i < _picks.Length; i++) RefreshPick(i);
            RefreshOrder(level);
        }

        private void RefreshSlot(int index)
        {
            var row = _slots[index];
            var palette = UiPalette.Current.Cafe;
            var slot = _cafe.State.CookSlots[index];
            var cooking = slot.DishId != "";
            row.Frame.color = index == _slot ? palette.Selected : palette.Unselected;
            row.Picture.enabled = cooking;
            row.BarRoot.SetActive(cooking);
            if (!cooking)
            {
                row.Name.text = UiText.Format("cafe.slot_empty", index + 1);
                row.Status.text = "";
                return;
            }

            var dish = _config.Dish(slot.DishId);
            row.Picture.sprite = dish != null ? dish.Image : null;
            row.Name.text = UiText.Format("cafe.slot_name", dish != null ? dish.DisplayName : slot.DishId, slot.Count);
            var left = (slot.EndUtcTicks - _cafe.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond;
            row.Status.text = left > 0 ? UiText.Format("cafe.left", CafeViewText.Clock(left)) : UiText.Get("cafe.slot_wait");
            row.Bar.fillAmount = Mathf.Clamp01(1f - (float)(left / Mathf.Max(1, _cafe.CookSecondsOf(slot))));
        }

        private void RefreshPick(int index)
        {
            var pick = _picks[index];
            var hot = _cafe.HotDishes;
            var dish = index < hot.Count ? _config.Dish(hot[index]) : null;
            pick.Button.gameObject.SetActive(dish != null);
            if (dish == null) return;
            var palette = UiPalette.Current.Cafe;
            pick.Frame.color = dish.Id == _dishId ? palette.Selected : palette.Unselected;
            pick.Picture.sprite = dish.Image;
            pick.Name.text = dish.DisplayName;
            pick.Price.text = UiText.Format("cafe.coin", CafeViewText.Number(dish.Price));
        }

        private void RefreshOrder(BuildingLevelData level)
        {
            var free = _cafe.State.CookSlots[_slot].DishId == "";
            var dish = _cafe.Data.Dishes.Find(d => d.Id == _dishId);
            var max = dish == null ? 0 : CafeViewText.MaxPortions(dish, level.Portions, _inventory.Count);
            _count = _useMax ? max : Mathf.Clamp(_count, Mathf.Min(1, max), max);

            _pickTitle.text = UiText.Format(free ? "cafe.pick_title" : "cafe.pick_busy", _slot + 1);
            _needLine.text = dish == null ? "" : UiText.Format("cafe.needs", Ingredients(dish, true));
            _slider.minValue = Mathf.Min(1, max);
            _slider.maxValue = Mathf.Max(1, max);
            _slider.SetValueWithoutNotify(_count);
            _slider.interactable = max > 1;
            _minus.interactable = _count > 1;
            _plus.interactable = _count < max;
            _countText.text = $"{_count}/{level.Portions}";
            _sumLine.text = dish == null ? "" : UiText.Format("cafe.cook_sum", CafeViewText.Duration(_cafe.State.CookedEver ? _cafe.Data.CookSeconds : _cafe.Data.FirstCookSeconds), CafeViewText.Number(dish.Price * _count));
            var locked = dish is { Trend: true } ? FeatureGate.LockedHint(FeatureRules.Trend) : "";
            _cookLabel.text = locked != "" ? locked : !free ? UiText.Get("cafe.slot_busy") : max == 0 ? UiText.Get("cafe.cook_short") : UiText.Format("cafe.cook", _count);
            _cookButton.interactable = locked == "" && free && _count > 0 && !_sending;
        }

        // "Sữa 1 (có 34) + Trà 1 (có 22)"; thẻ ở bảng Hot không cần số đang có.
        private string Ingredients(DishData dish, bool withStock) => IngredientLine(dish, _items, withStock ? _inventory : null);

        internal static string IngredientLine(DishData dish, ItemLookup items, Inventory stock)
        {
            var line = new StringBuilder();
            foreach (var need in dish.Ingredients)
            {
                if (line.Length > 0) line.Append(" + ");
                var name = InventoryText.NameOf(items?.Find(need.Id), need.Id);
                line.Append(stock == null ? $"{name} {need.Count}" : UiText.Format("cafe.needs_item", name, need.Count, CafeViewText.Number(stock.Count(need.Id))));
            }

            return line.ToString();
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<string> list, string id)
        {
            for (var i = 0; i < list.Count; i++)
                if (list[i] == id) return true;
            return false;
        }

        private async void Cook()
        {
            if (_sending || _count < 1) return;
            _sending = true;
            _message.text = "";
            try
            {
                var code = await _cafe.CookDish(_slot, _dishId, _count);
                if (this != null && code is { } answer)
                {
                    if (answer is CommandCode.Ok or CommandCode.AlreadyDone)
                    {
                        // Sang chỗ trống kế tiếp để nấu tiếp ngay.
                        var next = _cafe.State.CookSlots.FindIndex(s => s.DishId == "");
                        if (next >= 0) _slot = next;
                        _useMax = true;
                    }
                    else _message.text = CafeViewText.ErrorLine(answer);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            _sending = false;
            if (this != null && _cafe != null) Refresh();
        }
    }
}
