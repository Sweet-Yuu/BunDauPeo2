using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bán cá (khung D5): con được giá hôm nay đứng đầu với giá đã nhân; cá Huyền thoại không bán, chỉ có câu gợi ý.
    public class FishSellPopup : MonoBehaviour, IHubOverlay
    {
        public readonly struct Row
        {
            public readonly string Id;
            public readonly long Count, BasePrice, Price;
            public readonly bool Hot;

            public Row(string id, long count, long basePrice, bool hot, int multiplier)
            {
                Id = id;
                Count = count;
                BasePrice = basePrice;
                Hot = hot;
                Price = hot ? basePrice * multiplier : basePrice;
            }

            public bool CanSell => BasePrice > 0;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _closeButtons;
        [SerializeField] private Text _nextLine;
        [SerializeField] private RectTransform _list;
        [SerializeField] private FishSellRowView _rowTemplate;
        [SerializeField] private Text _message;

        private readonly List<FishSellRowView> _rows = new();
        private CafeService _cafe;
        private ItemLookup _items;
        private Inventory _inventory;
        private bool _sending;

        public bool IsOpen => PopupMotion.IsShown(_root);

        // Con được giá trước, rồi theo thứ tự danh mục; con không bán được chỉ hiện khi đang có, để câu gợi ý không lộ trước.
        public static List<Row> Rows(CafeData data, string hotFish, Func<string, long> have)
        {
            var rows = new List<Row>();
            foreach (var fish in data.Fish)
            {
                var count = have(fish.ItemId);
                if (fish.SellCoin <= 0 && count == 0) continue;
                var hot = fish.ItemId == hotFish;
                rows.Insert(hot ? 0 : rows.Count, new Row(fish.ItemId, count, fish.SellCoin, hot, data.HotFishMultiplier));
            }

            return rows;
        }

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _inventory))
            {
                _cafe = null;
                return;
            }

            ServiceLocator.TryGet(out _items);
            foreach (var button in _closeButtons) button.onClick.AddListener(Close);
            _cafe.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (_cafe == null) return;
            foreach (var button in _closeButtons) button.onClick.RemoveListener(Close);
            _cafe.Changed -= Refresh;
            _cafe = null;
        }

        public void Open()
        {
            if (_cafe == null) return;
            _message.text = "";
            PopupMotion.Open(_root);
            Refresh();
        }

        public void Close() => PopupMotion.Close(_root);

        private void Refresh()
        {
            if (!IsOpen) return;
            _nextLine.text = UiText.Format("cafe.fish_next", CafeViewText.Duration(MissionRules.UntilNextDay(_cafe.UtcNow).TotalSeconds));
            var rows = Rows(_cafe.Data, _cafe.HotFish, _inventory.Count);
            while (_rows.Count < rows.Count)
            {
                var view = Instantiate(_rowTemplate, _list);
                view.SellButton.onClick.AddListener(() => Sell(view.Id));
                _rows.Add(view);
            }

            for (var i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < rows.Count);
                if (i < rows.Count) _rows[i].Show(rows[i], _items?.Find(rows[i].Id), !_sending);
            }
        }

        // Mỗi lần bấm bán một con: con được giá có thể để dành.
        private async void Sell(string id)
        {
            if (_sending) return;
            _sending = true;
            _message.text = "";
            try
            {
                var code = await _cafe.SellFish(id, 1);
                if (this != null && code is { } refused && refused is not (CommandCode.Ok or CommandCode.AlreadyDone)) _message.text = CafeViewText.ErrorLine(refused);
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
