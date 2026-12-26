using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.UI
{
    public enum BuildTab { Buildings = 0, Yard = 1, Indoor = 2 }

    // Một thẻ của danh sách. Count: số món còn trong kho; công trình luôn 1.
    public readonly struct BuildCard
    {
        public readonly string Id;
        public readonly int Count;

        public BuildCard(string id, int count)
        {
            Id = id;
            Count = count;
        }
    }

    // Chế độ Xây của quán mới (spec Quán 3.6, khung G và G2), không phụ thuộc hình: một món đang cầm là bản nháp, chỉ Xong (Confirm) mới ghi vào bố cục.
    // Bố cục do máy giữ nên dời đồ không gửi lệnh nào; chỉ xây công trình mới hỏi server.
    public sealed class BuildMode
    {
        private readonly CafeService _cafe;
        private readonly CafeConfig _config;
        private readonly FurnitureCatalog _catalog;
        private readonly List<BuildCard> _cards = new();
        private BuildingDefinition _building;
        private FurnitureDefinition _decor;
        private Vector2Int _cell;

        public BuildMode(CafeService cafe, CafeConfig config, FurnitureCatalog catalog)
        {
            _cafe = cafe ?? throw new ArgumentNullException(nameof(cafe));
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _catalog = catalog != null ? catalog : throw new ArgumentNullException(nameof(catalog));
        }

        public event Action Changed;

        public BuildTab Tab { get; private set; }
        public CafeArea Area { get; private set; } = CafeArea.Yard;
        // Ô giữa màn hình: món mới hiện ở chỗ trống gần đây nhất.
        public Vector2Int Focus { get; set; } = new(CafeLayout.YardSize / 2, CafeLayout.YardSize / 2);

        public bool Holding => _building != null || _decor != null;
        public string HeldBuilding => _building != null ? _building.Id : "";
        public FurnitureDefinition HeldDecor => _decor;
        // Vị trí của món đang cầm trong home.Placed; -1 khi là món mới hoặc công trình.
        public int HeldIndex { get; private set; } = -1;
        public int Rotation { get; private set; }
        public RectInt Cells => CellsAt(_cell);
        public bool Valid { get; private set; }
        public bool CanRotate => _decor != null;
        public bool CanStore => _decor != null && HeldIndex >= 0;
        // Đang hỏi "xây thật không": công trình không thu lại được.
        public bool Asking { get; private set; }
        public bool Sending { get; private set; }
        // Câu trả lời từ chối của lần xây gần nhất.
        public CommandCode? Refused { get; private set; }
        // Lần đặt, dời hay thu gần nhất chưa ghi được xuống đĩa.
        public bool SaveFailed { get; private set; }
        public Task Building { get; private set; } = Task.CompletedTask;

        // Vào chế độ Xây: tab Công trình, nhìn ra sân.
        public void Open()
        {
            PinBuildings();
            ShowTab(BuildTab.Buildings);
        }

        // Công trình chưa xây, hoặc món còn trong kho của khu đó.
        public IReadOnlyList<BuildCard> Cards()
        {
            _cards.Clear();
            if (Tab == BuildTab.Buildings)
            {
                foreach (var building in _config.Buildings)
                    if (_cafe.Building(building.Id) == null) _cards.Add(new BuildCard(building.Id, 1));
                return _cards;
            }

            var place = Tab == BuildTab.Yard ? FurniturePlace.Yard : FurniturePlace.Indoor;
            foreach (var item in _catalog.Items)
            {
                if (item == null || item.IsFunctional || item.Place != place) continue;
                var count = _cafe.InStorage(item.Id);
                if (count > 0) _cards.Add(new BuildCard(item.Id, count));
            }

            return _cards;
        }

        public void ShowTab(BuildTab tab)
        {
            Drop();
            Tab = tab;
            if (tab != BuildTab.Indoor) Area = CafeArea.Yard;
            else if (Area == CafeArea.Yard) Area = CafeArea.Floor1;
            Changed.SafeInvoke();
        }

        public void ShowArea(CafeArea area)
        {
            Drop();
            Area = area;
            if (area != CafeArea.Yard) Tab = BuildTab.Indoor;
            else if (Tab == BuildTab.Indoor) Tab = BuildTab.Yard;
            Changed.SafeInvoke();
        }

        // Cầm món mới từ thẻ.
        public void Pick(string id)
        {
            if (Sending) return;
            Drop();
            var building = _config.Building(id);
            if (building != null && _cafe.Building(id) == null)
            {
                _building = building;
                _cell = CafeLayout.SpotOf(_cafe.Home, building, _catalog);
            }
            else if (_catalog.TryGet(id, out var decor) && !decor.IsFunctional && _cafe.InStorage(id) > 0)
            {
                _decor = decor;
                _cell = CafeLayout.Nearest(_cafe.Home, Area, new Vector2Int(decor.Width, decor.Height), Clamp(Focus), _catalog);
            }

            Check();
        }

        // Cầm món trang trí đã đặt.
        public void Select(int placedIndex)
        {
            if (Sending || placedIndex < 0 || placedIndex >= _cafe.Home.Placed.Count) return;
            Drop();
            var placed = _cafe.Home.Placed[placedIndex];
            if (placed.Area == (int)Area && _catalog.TryGet(placed.DefId, out var decor))
            {
                _decor = decor;
                HeldIndex = placedIndex;
                Rotation = placed.Rotation % 2;
                _cell = new Vector2Int(placed.Col, placed.Row);
            }

            Check();
        }

        public void SelectBuilding(string id)
        {
            if (Sending || Area != CafeArea.Yard || _cafe.Building(id) == null) return;
            Drop();
            _building = _config.Building(id);
            if (_building != null) _cell = CafeLayout.SpotOf(_cafe.Home, _building, _catalog);
            Check();
        }

        // cell: ô góc trên của dấu chân. true khi đặt được ở đó.
        public bool Drag(Vector2Int cell)
        {
            if (!Holding || Sending || Asking) return false;
            cell = Clamp(cell);
            if (cell == _cell) return Valid;
            _cell = cell;
            Check();
            return Valid;
        }

        public void Rotate()
        {
            if (!CanRotate) return;
            Rotation = 1 - Rotation;
            _cell = Clamp(_cell);
            Check();
        }

        // true khi đã ghi, hoặc đã gửi lệnh xây. Công trình mới: lần đầu chỉ hỏi lại, lần hai mới xây.
        public bool Confirm()
        {
            if (!Holding || Sending || !Valid) return false;
            if (_building != null && _cafe.Building(_building.Id) == null)
            {
                if (!Asking)
                {
                    Asking = true;
                    Changed.SafeInvoke();
                    return false;
                }

                Building = BuildAsync(_building.Id);
                return true;
            }

            if (_building != null) SetSpot(_building.Id, _cell);
            else
            {
                var placed = new HomePlacement { DefId = _decor.Id, Area = (int)Area, Col = _cell.x, Row = _cell.y, Rotation = Rotation };
                if (HeldIndex >= 0) _cafe.Home.Placed[HeldIndex] = placed;
                else _cafe.Home.Placed.Add(placed);
            }

            Saved();
            return true;
        }

        // Đang hỏi thì chỉ thôi hỏi; còn lại bỏ bản nháp, món cũ vẫn ở chỗ cũ.
        public void Cancel()
        {
            if (Sending) return;
            if (Asking) Asking = false;
            else Drop();
            Changed.SafeInvoke();
        }

        public void Store()
        {
            if (!CanStore) return;
            _cafe.Home.Placed.RemoveAt(HeldIndex);
            Saved();
        }

        private void Saved()
        {
            var saved = _cafe.SaveHome();
            Drop();
            SaveFailed = !saved;
            Changed.SafeInvoke();
        }

        // Ghi chỗ trước khi gửi: tắt game giữa chừng thì công trình vẫn hiện đúng nơi đã chọn. Không xây được thì gỡ, kẻo chỗ trống bị chặn vô hình.
        private async Task BuildAsync(string id)
        {
            SetSpot(id, _cell);
            _cafe.SaveHome();
            Asking = false;
            Refused = null;
            Sending = true;
            Changed.SafeInvoke();
            CommandCode? code = null;
            try
            {
                code = await _cafe.BuildBuilding(id);
            }
            finally
            {
                Sending = false;
                if (_cafe.Building(id) != null) Drop();
                else
                {
                    _cafe.Home.Buildings.RemoveAll(s => s.BuildingId == id);
                    _cafe.SaveHome();
                    Refused = code;
                }

                Changed.SafeInvoke();
            }
        }

        // Công trình xây từ trước khi có chế độ Xây chưa có chỗ lưu: ghi lại chỗ đang hiện để đồ đặt sau không đẩy nó đi.
        // Chỗ giữ cho công trình chưa xây là của lần xây bị tắt game giữa chừng: bỏ, kẻo đất đó bị chặn vô hình.
        private void PinBuildings()
        {
            _cafe.Home.Buildings.RemoveAll(s => _cafe.Building(s.BuildingId) == null);
            foreach (var building in _config.Buildings)
                if (_cafe.Building(building.Id) != null) SetSpot(building.Id, CafeLayout.SpotOf(_cafe.Home, building, _catalog));
        }

        private void SetSpot(string id, Vector2Int cell)
        {
            _cafe.Home.Buildings.RemoveAll(s => s.BuildingId == id);
            _cafe.Home.Buildings.Add(new BuildingSpot { BuildingId = id, Col = cell.x, Row = cell.y });
        }

        private void Drop()
        {
            _building = null;
            _decor = null;
            HeldIndex = -1;
            Rotation = 0;
            Valid = false;
            Asking = false;
            Refused = null;
            SaveFailed = false;
        }

        private void Check()
        {
            if (_building != null) Valid = CafeLayout.CanPlace(_cafe.Home, CafeArea.Yard, Cells, -1, _catalog, _building.Id);
            else if (_decor != null)
                Valid = CafeLayout.CanPlaceDecor(_cafe.Home, new HomePlacement { DefId = _decor.Id, Area = (int)Area, Col = _cell.x, Row = _cell.y, Rotation = Rotation },
                    _decor, HeldIndex, _catalog, _config.MaxYardDecor);
            Changed.SafeInvoke();
        }

        private RectInt CellsAt(Vector2Int cell)
        {
            if (_building != null) return new RectInt(cell.x, cell.y, BuildingDefinition.Size, BuildingDefinition.Size);
            if (_decor == null) return new RectInt(cell.x, cell.y, 1, 1);
            return CafeLayout.CellsOf(new HomePlacement { Col = cell.x, Row = cell.y, Rotation = Rotation }, _decor);
        }

        private Vector2Int Clamp(Vector2Int cell)
        {
            var size = CellsAt(cell).size;
            var area = CafeLayout.SizeOf(Area);
            return new Vector2Int(Mathf.Clamp(cell.x, 0, area - size.x), Mathf.Clamp(cell.y, 0, area - size.y));
        }
    }
}
