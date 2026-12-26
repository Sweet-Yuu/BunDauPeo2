using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Một công trình trên sân (spec Quán 3.1). Tên hiện ở bảng Names theo tên file; hình là _PH tới khi có tranh thật.
    [CreateAssetMenu(menuName = "BunDauPeo/Cafe/Building")]
    public class BuildingDefinition : GameDefinition
    {
        // Mọi công trình chiếm 4×4 ô (user).
        public const int Size = 4;
        public const int LevelCount = 3;

        [SerializeField] private BuildingKind _kind;
        [Tooltip("Chỉ farm: Id nguyên liệu nó ra.")]
        [SerializeField] private string _itemId = "";
        [Tooltip("Dòng đầu là xây lần đầu. Farm dùng Seconds Per Unit và Capacity; Bếp dùng Portions và Counter Cap.")]
        [SerializeField] private BuildingLevelData[] _levels = Array.Empty<BuildingLevelData>();
        [Tooltip("Chỉ farm: số nguyên liệu tặng ngay lúc xây lần đầu.")]
        [SerializeField] private int _firstBuildGift;
        [Header("Hình")]
        [Tooltip("Hình theo cấp; ít hình hơn số cấp thì cấp cao dùng hình cuối.")]
        [SerializeField] private Sprite[] _images = Array.Empty<Sprite>();
        [Tooltip("Giàn giáo đè lên lúc đang xây hoặc nâng.")]
        [SerializeField] private Sprite _scaffold;
        [Header("Sân")]
        [Tooltip("Góc trên của công trình trên sân 48×48 khi người chơi chưa tự đặt.")]
        [SerializeField] private Vector2Int _defaultCell;

        public string DisplayName => GameText.Name(this);
        public BuildingKind Kind => _kind;
        public string ItemId => _itemId;
        public IReadOnlyList<BuildingLevelData> Levels => _levels;
        public Sprite Scaffold => _scaffold;
        public Vector2Int DefaultCell => _defaultCell;

        public Sprite ImageOf(int level) => _images.Length == 0 ? null : _images[Mathf.Clamp(level, 1, _images.Length) - 1];

        public BuildingData ToData() => new() { Id = Id, Kind = (int)_kind, ItemId = _itemId, FirstBuildGift = _firstBuildGift, Levels = new List<BuildingLevelData>(_levels) };
    }
}
