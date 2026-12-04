using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Phần chung của Cửa hàng và Kho (hộp giữa 1200×800): mở/đóng, danh sách món trang trí, chân hộp "Đã đặt · Trang trí x/20", số Coin.
    // Không đổi bố cục quán nên là IHubOverlay (HubNav vẫn đóng được khi chuyển ô).
    public abstract class FurniturePopupBase : MonoBehaviour, IHubOverlay
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _messageText;
        [SerializeField] private Text _footerText;
        [SerializeField] private Text _coinText;
        [SerializeField] private FurnitureCard[] _cards;
        [SerializeField] private PlaceController _place;
        [SerializeField] private GameObject _emptyNotice; // chỉ Kho dùng ("Kho trống"); Cửa hàng để trống

        private readonly List<FurnitureDefinition> _items = new();
        private Wallet _wallet;

        protected RestaurantService Service { get; private set; }
        protected PlaceController Place => _place;
        protected Wallet Wallet => _wallet;
        protected IReadOnlyList<FurnitureDefinition> Items => _items;
        protected FurnitureCard[] Cards => _cards;

        public bool IsOpen => _root != null && _root.activeSelf;

        protected void Say(string text) => _messageText.text = text;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                Service = ServiceLocator.Get<RestaurantService>();
                _wallet = ServiceLocator.Get<Wallet>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{GetType().Name}: {e.Message}", this);
                Service = null;
                return;
            }

            if (Service.Furniture == null) return;

            _openButton.onClick.AddListener(Open);
            _closeButton.onClick.AddListener(Close);
            _wallet.Changed += Refresh;
            Service.Furniture.Changed += Refresh;
            for (var i = 0; i < _cards.Length; i++) HookCard(i, _cards[i]);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (Service == null) return;

            Service.Incidents.SetSpawnBlocked(this, false);
            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            _wallet.Changed -= Refresh;
            if (Service.Furniture != null) Service.Furniture.Changed -= Refresh;
            foreach (var card in _cards)
            {
                card.Primary.onClick.RemoveAllListeners();
                if (card.Secondary != null) card.Secondary.onClick.RemoveAllListeners();
            }

            Service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _openButton != null && _closeButton != null && _root != null && _messageText != null && _footerText != null
                     && _coinText != null && _place != null && _cards != null && _cards.Length > 0;
            if (ok)
            {
                foreach (var card in _cards) ok &= card != null && card.Root != null && card.Name != null && card.Info != null && card.Primary != null;
            }

            if (!ok) Debug.LogError($"{GetType().Name}: a serialized reference is not assigned.", this);
            return ok;
        }

        // Nối cú bấm của thẻ thứ `index`; chạy một lần ở OnEnable.
        protected abstract void HookCard(int index, FurnitureCard card);

        // Món hiện trong hộp; Cửa hàng liệt kê mọi món trang trí, Kho chỉ món đã có.
        protected virtual List<FurnitureDefinition> SourceItems() => FurnitureViewText.DecorItems(Service.Furniture.Catalog);

        // Gán chữ và trạng thái bấm được cho thẻ của món `def`.
        protected abstract void BindCard(FurnitureDefinition def, FurnitureCard card);

        public void Open()
        {
            if (Service == null) return;

            Service.Incidents.SetSpawnBlocked(this, true);
            Say("");
            _root.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (Service == null) return;

            Service.Incidents.SetSpawnBlocked(this, false);
            _root.SetActive(false);
        }

        // Đóng hộp rồi vào chế độ đặt với món `defId` vừa thêm vào bố cục.
        protected void CloseAndPlace(string defId)
        {
            Close();
            _place.BeginPlace(defId);
        }

        protected void Refresh()
        {
            if (Service == null || !_root.activeSelf) return;

            _items.Clear();
            _items.AddRange(SourceItems());
            if (_emptyNotice != null) _emptyNotice.SetActive(_items.Count == 0);
            for (var i = 0; i < _cards.Length; i++)
            {
                var show = i < _items.Count;
                _cards[i].Root.SetActive(show);
                if (!show) continue;

                if (_cards[i].Icon != null) _cards[i].Icon.color = _items[i].Tint;
                BindCard(_items[i], _cards[i]);
            }

            var furniture = Service.Furniture;
            _footerText.text = FurnitureViewText.Footer(FurnitureViewText.PlacedDecor(furniture), furniture.DecorPoints, Mathf.RoundToInt(Service.Config.DecorMax));
            _coinText.text = UiText.Format("furniture.coin", _wallet.Get(CurrencyType.Coin));
        }
    }
}
