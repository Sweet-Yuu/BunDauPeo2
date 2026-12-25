using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Món của Bếp mới (spec Quán 3.2). DishDefinition là món của quán cũ. Dòng "lượt thích" ở bảng Names, khoá <tên file>.post.
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Menu Dish")]
    public class MenuDishDefinition : GameDefinition
    {
        [SerializeField] private bool _trend;
        [Tooltip("Coin mỗi phần khi khách gọi; món trend đã gồm ×2.")]
        [SerializeField] private long _price;
        [SerializeField] private ItemCount[] _ingredients = Array.Empty<ItemCount>();
        [SerializeField] private Sprite _image;

        public string DisplayName => GameText.Name(this);
        public string Post => GameText.Name(this, "post");
        public bool Trend => _trend;
        public long Price => _price;
        public IReadOnlyList<ItemCount> Ingredients => _ingredients;
        public Sprite Image => _image;

        public DishData ToData() => new() { Id = Id, Trend = _trend, Price = _price, Ingredients = new List<ItemCount>(_ingredients) };
    }
}
