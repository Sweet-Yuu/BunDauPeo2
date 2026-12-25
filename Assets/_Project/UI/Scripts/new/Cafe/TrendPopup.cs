using System;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // "Hot hôm nay" (khung E): 3 món mọi người chơi cùng thấy, đổi lúc 0 giờ Việt Nam. "Nấu" mở Bếp với món đó chọn sẵn.
    public class TrendPopup : MonoBehaviour, IHubOverlay
    {
        [Serializable]
        public class Card
        {
            public GameObject Root;
            public Image Picture;
            public GameObject Trend;
            public Text Name;
            public Text Post;
            public Text Price;
            public Text Ingredients;
            public Text OnCounter;
            public Button Cook;
            public Text CookLabel;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Text _nextLine;
        [SerializeField] private Card[] _cards;

        private CafeService _cafe;
        private CafeConfig _config;
        private ItemLookup _items;

        public event Action<string> CookRequested;

        public bool IsOpen => PopupMotion.IsShown(_root);

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
            for (var i = 0; i < _cards.Length; i++)
            {
                var card = i;
                _cards[i].Cook.onClick.AddListener(() => Cook(card));
            }

            _cafe.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            foreach (var card in _cards) card.Cook.onClick.RemoveAllListeners();
            _cafe.Changed -= Refresh;
            _cafe = null;
        }

        public void Open()
        {
            if (_cafe == null) return;
            PopupMotion.Open(_root);
            Refresh();
        }

        public void Close() => PopupMotion.Close(_root);

        private void Cook(int index)
        {
            if (index >= _cafe.HotDishes.Count) return;
            var dish = _cafe.HotDishes[index];
            Close();
            CookRequested.SafeInvoke(dish);
        }

        private void Refresh()
        {
            if (!IsOpen) return;
            _nextLine.text = UiText.Format("cafe.trend_next", CafeViewText.Duration(MissionRules.UntilNextDay(_cafe.UtcNow).TotalSeconds));
            var kitchen = CafeView.KitchenOf(_cafe);
            var ready = kitchen is { Level: > 0, JobTargetLevel: 0 };
            for (var i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                var dish = i < _cafe.HotDishes.Count ? _config.Dish(_cafe.HotDishes[i]) : null;
                card.Root.SetActive(dish != null);
                if (dish == null) continue;
                card.Picture.sprite = dish.Image;
                card.Trend.SetActive(dish.Trend);
                card.Name.text = dish.DisplayName;
                card.Post.text = dish.Post;
                card.Price.text = UiText.Format("cafe.price", CafeViewText.Number(dish.Price));
                card.Ingredients.text = KitchenPopup.IngredientLine(dish.ToData(), _items, null);
                card.OnCounter.text = UiText.Format("cafe.on_counter", CafeViewText.Number(_cafe.CounterOf(dish.Id)));
                card.Cook.interactable = ready;
                card.CookLabel.text = UiText.Get(ready ? "cafe.cook_go" : kitchen == null ? "cafe.no_kitchen" : "cafe.kitchen_busy");
            }
        }
    }
}
