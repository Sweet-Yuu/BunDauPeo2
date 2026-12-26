using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Câu cá và bán cá (spec Quán 3.4). Thêm cá = thêm Item nhóm Fish rồi thêm một dòng ở Fish, không sửa code.
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Fishing Config")]
    public class FishingConfig : ScriptableObject
    {
        [Header("Lượt và giá (server)")]
        [SerializeField] private int _turnsPerDay = 5;
        [Tooltip("Con cá được giá trong ngày bán gấp mấy lần.")]
        [SerializeField] private int _hotMultiplier = 3;
        [Tooltip("Tỉ lệ Thường, Hiếm, Huyền thoại.")]
        [SerializeField] private int[] _weights = { 65, 28, 7 };
        [Tooltip("Sell Coin 0 = không bán được.")]
        [SerializeField] private FishData[] _fish = Array.Empty<FishData>();

        [Header("Giữ dây (độ dài thanh = 1, thời gian tính bằng giây)")]
        [SerializeField] private float _zoneSize = 0.3f;
        [SerializeField] private float _pull = 2.4f;
        [SerializeField] private float _gravity = 1.8f;
        [Tooltip("Thanh vàng đầy lên mỗi giây khi cá ở trong vùng xanh. Bắt đầu ở một nửa, nên 0,034 là khoảng 15 giây.")]
        [SerializeField] private float _fillPerSecond = 0.034f;
        [SerializeField] private float _drainPerSecond = 0.051f;
        [Tooltip("Tốc độ cá theo độ hiếm: Thường, Hiếm, Huyền thoại.")]
        [SerializeField] private float[] _fishSpeed = { 0.35f, 0.5f, 0.7f };

        public int TurnsPerDay => _turnsPerDay;
        public int HotMultiplier => _hotMultiplier;
        public IReadOnlyList<int> Weights => _weights;
        public IReadOnlyList<FishData> Fish => _fish;
        public float ZoneSize => _zoneSize;
        public float Pull => _pull;
        public float Gravity => _gravity;
        public float FillPerSecond => _fillPerSecond;
        public float DrainPerSecond => _drainPerSecond;
        public IReadOnlyList<float> FishSpeed => _fishSpeed;
    }
}
