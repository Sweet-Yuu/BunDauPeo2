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
        // Chia trang khi nhiều món hơn số thẻ, và chip lọc theo mục chất lượng (spec redesign 4.6). Cả ba nhóm tuỳ chọn.
        [SerializeField] private Button _prevButton;
        [SerializeField] private Button _nextButton;
        [SerializeField] private Text _pageText;
        [SerializeField] private Button _filterChip;
        [SerializeField] private Text _filterText;

        private readonly List<FurnitureDefinition> _items = new();
        private QualityCategory? _filter;
        private int _page;
        private Wallet _wallet;

        protected RestaurantService Service { get; private set; }
        protected PlaceController Place => _place;
        protected Wallet Wallet => _wallet;
        // Toàn danh sách đã lọc (mọi trang); thẻ i của trang hiện tại là Items[PageOffset + i].
        protected IReadOnlyList<FurnitureDefinition> Items => _items;
        protected int PageOffset => _page * _cards.Length;
        public QualityCategory? Filter => _filter;
        public int Page => _page;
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
            if (_prevButton != null) _prevButton.onClick.AddListener(PrevPage);
            if (_nextButton != null) _nextButton.onClick.AddListener(NextPage);
            if (_filterChip != null) _filterChip.onClick.AddListener(ClearFilter);
            _wallet.Changed += Refresh;
            Service.Furniture.Changed += Refresh;
            for (var i = 0; i < _cards.Length; i++) HookCard(i, _cards[i]);
            _root.SetActive(false);
        }

        private void OnDisable()
        {
            if (Service == null) return;

            _openButton.onClick.RemoveListener(Open);
            _closeButton.onClick.RemoveListener(Close);
            if (_prevButton != null) _prevButton.onClick.RemoveListener(PrevPage);
            if (_nextButton != null) _nextButton.onClick.RemoveListener(NextPage);
            if (_filterChip != null) _filterChip.onClick.RemoveListener(ClearFilter);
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

        // Cấp người chơi để làm mờ món chưa mở; cửa hàng dùng.
        protected int PlayerLevel => Service.PlayerLevel.Level;

        // Gán chữ và trạng thái bấm được cho thẻ của món `def`.
        protected abstract void BindCard(FurnitureDefinition def, FurnitureCard card);

        public void Open() => OpenWith(null);

        // Mở đã lọc theo mục chất lượng (nút Mua ở màn Chất lượng).
        public void OpenFiltered(QualityCategory category) => OpenWith(category);

        private void OpenWith(QualityCategory? filter)
        {
            if (Service == null) return;

            _filter = filter;
            _page = 0;
            Say("");
            _root.SetActive(true);
            Refresh();
        }

        public void ClearFilter()
        {
            _filter = null;
            _page = 0;
            Refresh();
        }

        public void NextPage()
        {
            if (_page + 1 < PageCount) _page++;
            Refresh();
        }

        public void PrevPage()
        {
            if (_page > 0) _page--;
            Refresh();
        }

        private int PageCount => Mathf.Max(1, (_items.Count + _cards.Length - 1) / _cards.Length);

        public void Close()
        {
            if (Service == null) return;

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
            _items.AddRange(FurnitureViewText.Filter(SourceItems(), _filter));
            _page = Mathf.Clamp(_page, 0, PageCount - 1);
            if (_emptyNotice != null) _emptyNotice.SetActive(_items.Count == 0);
            for (var i = 0; i < _cards.Length; i++)
            {
                var item = PageOffset + i;
                var show = item < _items.Count;
                _cards[i].Root.SetActive(show);
                if (!show) continue;

                if (_cards[i].Icon != null) _cards[i].Icon.color = _items[item].Tint;
                BindCard(_items[item], _cards[i]);
            }

            if (_pageText != null) _pageText.text = UiText.Format("furniture.page", _page + 1, PageCount);
            if (_prevButton != null) _prevButton.interactable = _page > 0;
            if (_nextButton != null) _nextButton.interactable = _page + 1 < PageCount;
            if (_filterChip != null)
            {
                _filterChip.gameObject.SetActive(_filter != null);
                if (_filterText != null && _filter != null) _filterText.text = UiText.Format("furniture.filter_chip", RestaurantViewText.CategoryName(_filter.Value));
            }

            var furniture = Service.Furniture;
            _footerText.text = FurnitureViewText.Footer(FurnitureViewText.PlacedDecor(furniture), furniture.DecorPoints, (int)QualityScore.Max);
            _coinText.text = UiText.Format("furniture.coin", _wallet.Get(CurrencyType.Coin));
        }
    }
}
