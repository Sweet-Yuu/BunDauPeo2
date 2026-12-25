using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Bảng nhỏ trên HUD: 3 món hot hôm nay và số phần còn trên quầy (khung A). Bấm bảng hoặc nút Hot thì mở TrendPopup (CafeView nối).
    public class TrendBoard : MonoBehaviour
    {
        [Serializable]
        public class Row
        {
            public Text Name;
            public GameObject Trend;
            public Text Count;
        }

        [SerializeField] private Button _button;
        [SerializeField] private Row[] _rows;

        private CafeService _cafe;
        private CafeConfig _config;

        public Button Button => _button;

        private void OnEnable()
        {
            if (!ServiceLocator.TryGet(out _cafe) || !ServiceLocator.TryGet(out _config))
            {
                _cafe = null;
                return;
            }

            _cafe.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (_cafe != null) _cafe.Changed -= Refresh;
            _cafe = null;
        }

        private void Refresh()
        {
            for (var i = 0; i < _rows.Length; i++)
            {
                var dish = i < _cafe.HotDishes.Count ? _config.Dish(_cafe.HotDishes[i]) : null;
                _rows[i].Name.text = dish != null ? dish.DisplayName : "";
                _rows[i].Trend.SetActive(dish != null && dish.Trend);
                _rows[i].Count.text = dish != null ? CafeViewText.Number(_cafe.CounterOf(dish.Id)) : "";
            }
        }
    }
}
