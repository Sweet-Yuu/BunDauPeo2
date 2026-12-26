using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Giá trị số được ghim vì SO lưu enum dưới dạng số; chỉ thêm ở cuối. Table/Kitchen/Cashier là món chức năng.
    public enum FurnitureKind { Table = 0, Kitchen = 1, Cashier = 2, Decor = 3 }

    // Chỗ đặt ở quán mới (spec Quán 3.6). Quán cũ chỉ bán và đặt món Indoor.
    public enum FurniturePlace { Indoor = 0, Yard = 1 }

    // Một ô neo mặc định: Rotation 0 hoặc 1 (×90°).
    [Serializable]
    public struct FurnitureSlot
    {
        public int Col;
        public int Row;
        public int Rotation;

        public FurnitureSlot(int col, int row, int rotation = 0)
        {
            Col = col;
            Row = row;
            Rotation = rotation;
        }
    }

    // Món chức năng có định nghĩa nhưng CoinCost = 0, MaxOwned = 0: không hiện ở Cửa hàng/Kho.
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Furniture")]
    public class FurnitureDefinition : GameDefinition
    {
        [SerializeField] private FurnitureKind _kind = FurnitureKind.Decor;
        [Tooltip("Indoor: chỉ đặt trong nhà. Yard: chỉ đặt ngoài sân của quán mới.")]
        [SerializeField] private FurniturePlace _place;
        // Dấu chân (cột × hàng) khi xoay 0°.
        [SerializeField] private int _width = 1;
        [SerializeField] private int _height = 1;
        [SerializeField] private int _decorPoints;
        // Mục chất lượng món này góp điểm (spec redesign 4.2). Decor (mặc định) góp DecorPoints; mục khác góp QualityPoints.
        [SerializeField] private QualityCategory _category = QualityCategory.Decor;
        [SerializeField] private int _qualityPoints;
        // Cấp người chơi tối thiểu để mua (spec redesign 4.2 "Mở ở cấp"); 0 = không đòi.
        [SerializeField] private int _requiredPlayerLevel;
        // Độ bẩn giảm mỗi giây khi món này đang đặt (spec 4.4): chổi 0,05, robot 0,15, máy rửa bát 0,10.
        [SerializeField] private float _cleaningPerSecond;
        [SerializeField] private long _coinCost;
        [SerializeField] private int _maxOwned = 5;
        // Quà cốt truyện khách quen (Phiên 5d): không bán ở Cửa hàng, chỉ nhận khi mở đoạn 4; MaxOwned thường là 1, CoinCost 0.
        [SerializeField] private bool _storyGift;
        [Tooltip("Hình ở quán mới (96 px = 1 ô, đáy ảnh = góc trước của dấu chân). Xoay 90° là lật ngang hình này.")]
        [SerializeField] private Sprite _picture;
        [SerializeField] private Color _tint = Color.white;
        // Chiều cao tạm để vẽ khối (đơn vị thế giới); chỉ để nhìn.
        [SerializeField] private float _blockHeight = 0.3f;
        // Điểm đứng trong dấu chân gốc (đơn vị ô, từ neo), xoay cùng món: ô nấu của bếp, chỗ đứng của thu ngân.
        [SerializeField] private Vector2[] _spots = Array.Empty<Vector2>();
        // Chỉ bếp: ô phục vụ.
        [SerializeField] private Vector2[] _serveSpots = Array.Empty<Vector2>();

        public string DisplayName => GameText.Name(this);
        public Sprite Picture => _picture;
        public FurnitureKind Kind => _kind;
        public FurniturePlace Place => _place;
        public bool IsFunctional => _kind != FurnitureKind.Decor;
        public int Width => _width;
        public int Height => _height;
        public int DecorPoints => _decorPoints;
        public QualityCategory Category => _category;
        public int QualityPoints => _qualityPoints;
        // Điểm góp vào mục Category của nó.
        public int PointsForCategory => _category == QualityCategory.Decor ? _decorPoints : _qualityPoints;
        public int RequiredPlayerLevel => _requiredPlayerLevel;
        public float CleaningPerSecond => _cleaningPerSecond;
        public long CoinCost => _coinCost;
        public int MaxOwned => _maxOwned;
        public bool StoryGift => _storyGift;
        public Color Tint => _tint;
        public float BlockHeight => _blockHeight;
        public IReadOnlyList<Vector2> Spots => _spots;
        public IReadOnlyList<Vector2> ServeSpots => _serveSpots;

        // Mỗi lỗi bắt đầu bằng tên field.
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Id)) errors.Add("Id: must not be blank");
            if (_width < 1 || _width > FurnitureLayout.Size) errors.Add($"Width: must be in [1, {FurnitureLayout.Size}]");
            if (_height < 1 || _height > FurnitureLayout.Size) errors.Add($"Height: must be in [1, {FurnitureLayout.Size}]");
            if (_decorPoints < 0) errors.Add("DecorPoints: must be >= 0");
            if (_qualityPoints < 0) errors.Add("QualityPoints: must be >= 0");
            if (_category == QualityCategory.Attendance || _category == QualityCategory.FastService) errors.Add("Category: Attendance and FastService cannot be bought");
            if (_requiredPlayerLevel < 0) errors.Add("RequiredPlayerLevel: must be >= 0");
            if (_cleaningPerSecond < 0f) errors.Add("CleaningPerSecond: must be >= 0");
            if (_coinCost < 0) errors.Add("CoinCost: must be >= 0");
            if (_maxOwned < 0) errors.Add("MaxOwned: must be >= 0");
            if (_kind == FurnitureKind.Decor && !_storyGift && _maxOwned > 0 && _coinCost < 1) errors.Add("CoinCost: a decor item for sale must cost >= 1");
            return errors;
        }
    }
}
