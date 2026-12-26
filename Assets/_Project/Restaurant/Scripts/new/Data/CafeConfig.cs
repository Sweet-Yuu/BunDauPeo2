using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Mọi dữ liệu của quán mới (spec Quán 5.4): danh sách công trình, món, mèo khách và các số chung. Phần server cần thì ToData xuất ra GameData.Cafe.
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Cafe Config")]
    public class CafeConfig : ScriptableObject
    {
        [SerializeField] private BuildingDefinition[] _buildings = Array.Empty<BuildingDefinition>();
        [SerializeField] private MenuDishDefinition[] _dishes = Array.Empty<MenuDishDefinition>();
        [SerializeField] private GuestDefinition[] _guests = Array.Empty<GuestDefinition>();
        [SerializeField] private FishingConfig _fishing;
        [SerializeField] private CafeSkin _skin;

        [Header("Luật (server)")]
        [Tooltip("Tăng tốc: 1 Gem cho mỗi khoảng này còn lại, làm tròn lên.")]
        [SerializeField] private int _secondsPerGem = 180;
        [Tooltip("Món thừa lúc 0 giờ đổi được bao nhiêu % giá.")]
        [SerializeField] private int _leftoverPercent = 70;
        [SerializeField] private int _cookSlots = 3;
        [SerializeField] private int _cookSeconds = 1800;
        [Tooltip("Mẻ đầu tiên trong đời của người chơi, để bài hướng dẫn không phải chờ. 0 = như mọi mẻ.")]
        [SerializeField] private int _firstCookSeconds = 10;
        [SerializeField] private int _hotCommons = 2;
        [SerializeField] private int _hotTrends = 1;
        [Tooltip("Coin mở từng tầng, bắt đầu từ tầng 2.")]
        [SerializeField] private long[] _floorCoinCosts = { 10_000 };

        [Header("Khách và bán món (máy)")]
        [Tooltip("Gom món đã bán, gửi server mỗi khoảng này. Đổi số này thì xem lại số RequestId server nhớ (spec 5.3).")]
        [SerializeField] private float _sellFlushSeconds = 15f;
        [SerializeField] private float _guestArrivalSeconds = 180f;
        [SerializeField] private float _customerIntervalSeconds = 3f;
        [SerializeField] private int _maxCustomers = 12;
        [Tooltip("Hiện \"?\" bao lâu rồi đi xuyên qua khi bị chặn hết lối.")]
        [SerializeField] private float _confusedSeconds = 1.5f;
        [Tooltip("Khách đi được mấy ô mỗi giây.")]
        [SerializeField] private float _walkCellsPerSecond = 3f;
        [Tooltip("Đứng ở quầy bao lâu sau khi gọi món.")]
        [SerializeField] private float _orderSeconds = 1.5f;
        [Tooltip("Ngồi ngắm quán ít nhất và nhiều nhất.")]
        [SerializeField] private Vector2 _sitSeconds = new(8f, 16f);

        [Header("Trang trí và hình (máy)")]
        [Tooltip("Đồ che mèo thì mờ còn chừng này.")]
        [SerializeField, Range(0f, 1f)] private float _fadeAlpha = 0.4f;
        [SerializeField] private int _maxYardDecor = 100;

        public IReadOnlyList<BuildingDefinition> Buildings => _buildings;
        public IReadOnlyList<MenuDishDefinition> Dishes => _dishes;
        public IReadOnlyList<GuestDefinition> Guests => _guests;
        public FishingConfig Fishing => _fishing;
        public CafeSkin Skin => _skin;
        public int LeftoverPercent => _leftoverPercent;
        public float SellFlushSeconds => _sellFlushSeconds;
        public float GuestArrivalSeconds => _guestArrivalSeconds;
        public float CustomerIntervalSeconds => _customerIntervalSeconds;
        public int MaxCustomers => _maxCustomers;
        public float ConfusedSeconds => _confusedSeconds;
        public float WalkCellsPerSecond => _walkCellsPerSecond;
        public float OrderSeconds => _orderSeconds;
        public Vector2 SitSeconds => _sitSeconds;
        public float FadeAlpha => _fadeAlpha;
        public int MaxYardDecor => _maxYardDecor;

        public BuildingDefinition Building(string id) => Array.Find(_buildings, b => b != null && b.Id == id);
        public MenuDishDefinition Dish(string id) => Array.Find(_dishes, d => d != null && d.Id == id);

        // Bản chép sâu: ai sửa GameData cũng không đụng tới asset.
        public CafeData ToData()
        {
            var data = new CafeData
            {
                SecondsPerGem = _secondsPerGem, LeftoverPercent = _leftoverPercent, CookSlots = _cookSlots, CookSeconds = _cookSeconds, FirstCookSeconds = _firstCookSeconds,
                HotCommons = _hotCommons, HotTrends = _hotTrends, FloorCoinCosts = new List<long>(_floorCoinCosts),
            };
            foreach (var b in _buildings) if (b != null) data.Buildings.Add(b.ToData());
            foreach (var d in _dishes) if (d != null) data.Dishes.Add(d.ToData());
            foreach (var g in _guests) if (g != null) data.Guests.Add(g.ToData());
            if (_fishing != null)
            {
                data.FishTurnsPerDay = _fishing.TurnsPerDay;
                data.HotFishMultiplier = _fishing.HotMultiplier;
                data.FishWeights = new List<int>(_fishing.Weights).ToArray();
                data.Fish.AddRange(_fishing.Fish);
            }

            return JsonUtility.FromJson<CafeData>(JsonUtility.ToJson(data));
        }
    }
}
