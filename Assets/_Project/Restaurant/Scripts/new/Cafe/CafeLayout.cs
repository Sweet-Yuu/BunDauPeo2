using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    public enum CafeArea { Floor1 = 0, Floor2 = 1, Yard = 2 }

    // Bố cục cố định và luật đặt đồ của quán mới (spec Quán 3.6). Ô (0,0) là góc trên của khu; cột đi xuống phải, hàng đi xuống trái.
    public static class CafeLayout
    {
        public const int FloorSize = 16, YardSize = 48;
        // Bộ bàn 2 ô: ghế sau + nửa bàn, nửa bàn + ghế trước.
        public const int SeatsPerTable = 2;
        // Vành trống quanh quán, tính bằng ô sân.
        private const int Ring = 3;

        // Góc trên của quán trên sân.
        public static readonly Vector2Int FloorOrigin = new(24, 16);
        public static readonly RectInt Stairs = new(0, 0, 3, 3);
        public static readonly RectInt StairsFoot = new(0, 3, 3, 1);
        public static readonly RectInt Counter = new(1, 6, 1, 4);
        // Mèo thu ngân đứng sau quầy.
        public static readonly RectInt Staff = new(0, 6, 1, 4);
        public static readonly Vector2Int CashierCell = new(0, 7);
        public static readonly RectInt Door = new(15, 7, 1, 2);
        // Lối khách, theo ô sân.
        public static readonly RectInt GuestLane = new(40, 23, 8, 2);
        private static readonly RectInt KeepOut = new(FloorOrigin.x - Ring, FloorOrigin.y - Ring, FloorSize + Ring * 2, FloorSize + Ring * 2);

        public static readonly IReadOnlyList<Vector2Int> Tables = MakeTables();

        private static Vector2Int[] MakeTables()
        {
            var tables = new List<Vector2Int>();
            foreach (var y in new[] { 2, 5, 10, 13 })
                foreach (var x in new[] { 5, 9, 13 })
                    tables.Add(new Vector2Int(x, y));
            return tables.ToArray();
        }

        // Góc trên của ô sân (col, row) trong thế giới: một ô rộng 1 đơn vị, cao nửa đơn vị. Tâm ô thì cộng 0,5 vào cả hai.
        public static Vector2 ToWorld(float col, float row) => new((col - row) * 0.5f, -(col + row) * 0.25f);

        // Ngược của ToWorld, còn số lẻ; và ô chứa điểm đó.
        public static Vector2 ToCells(Vector2 world) => new(world.x - world.y * 2f, -world.x - world.y * 2f);
        public static Vector2Int ToCell(Vector2 world) => Vector2Int.FloorToInt(ToCells(world));

        // Góc trên của khu trên sân: hai tầng vẽ chồng đúng một chỗ.
        public static Vector2Int OriginOf(CafeArea area) => area == CafeArea.Yard ? Vector2Int.zero : FloorOrigin;

        // Tâm ô (cell.x, cell.y) của sàn quán; nhận số lẻ cho mèo đang đi.
        public static Vector2 FloorToWorld(Vector2 cell) => ToWorld(FloorOrigin.x + cell.x + 0.5f, FloorOrigin.y + cell.y + 0.5f);

        // Ghế sau ở ô đầu, ghế trước ở ô sau.
        public static Vector2Int SeatCell(int table, int seat) => Tables[table] + new Vector2Int(seat, 0);

        public static int SizeOf(CafeArea area) => area == CafeArea.Yard ? YardSize : FloorSize;

        // Ô không bao giờ đặt đồ được: đồ cố định, chân thang (mọi tầng), cửa; ngoài sân là vành quanh quán và lối khách.
        public static bool IsFixed(CafeArea area, Vector2Int cell)
        {
            if (area == CafeArea.Yard) return InKeepOut(cell);
            if (Stairs.Contains(cell) || StairsFoot.Contains(cell)) return true;
            return area == CafeArea.Floor1 && (Door.Contains(cell) || IsFurnished(cell));
        }

        public static bool InKeepOut(Vector2Int yardCell) => KeepOut.Contains(yardCell) || GuestLane.Contains(yardCell);

        private static bool IsFurnished(Vector2Int cell)
        {
            if (Counter.Contains(cell) || Staff.Contains(cell)) return true;
            for (var i = 0; i < Tables.Count; i++)
                if (Tables[i].y == cell.y && cell.x >= Tables[i].x && cell.x < Tables[i].x + SeatsPerTable) return true;
            return false;
        }

        public static RectInt CellsOf(HomePlacement p, FurnitureDefinition def) =>
            p.Rotation % 2 == 0 ? new RectInt(p.Col, p.Row, def.Width, def.Height) : new RectInt(p.Col, p.Row, def.Height, def.Width);

        public static RectInt CellsOf(BuildingSpot spot) => new(spot.Col, spot.Row, BuildingDefinition.Size, BuildingDefinition.Size);

        // ignoreIndex: món đang kéo trong home.Placed, -1 khi đặt mới; ignoreBuilding: công trình đang kéo. Món mà danh mục không còn thì bỏ qua.
        public static bool CanPlace(HomeState home, CafeArea area, RectInt cells, int ignoreIndex, FurnitureCatalog catalog, string ignoreBuilding = null)
        {
            var size = SizeOf(area);
            if (cells.width < 1 || cells.height < 1 || cells.xMin < 0 || cells.yMin < 0 || cells.xMax > size || cells.yMax > size) return false;
            for (var y = cells.yMin; y < cells.yMax; y++)
                for (var x = cells.xMin; x < cells.xMax; x++)
                    if (IsFixed(area, new Vector2Int(x, y))) return false;

            for (var i = 0; i < home.Placed.Count; i++)
                if (i != ignoreIndex && home.Placed[i].Area == (int)area && catalog.TryGet(home.Placed[i].DefId, out var def) && CellsOf(home.Placed[i], def).Overlaps(cells))
                    return false;
            if (area != CafeArea.Yard) return true;
            foreach (var spot in home.Buildings)
                if (spot.BuildingId != ignoreBuilding && CellsOf(spot).Overlaps(cells)) return false;
            return true;
        }

        // Luật của một món trang trí: đúng khu, sân chưa đủ số món, ô còn trống.
        public static bool CanPlaceDecor(HomeState home, HomePlacement p, FurnitureDefinition def, int ignoreIndex, FurnitureCatalog catalog, int maxYardDecor)
        {
            var area = (CafeArea)p.Area;
            if (def.IsFunctional || def.Place == FurniturePlace.Yard != (area == CafeArea.Yard)) return false;
            if (area == CafeArea.Yard)
            {
                var count = 0;
                for (var i = 0; i < home.Placed.Count; i++)
                    if (i != ignoreIndex && home.Placed[i].Area == p.Area) count++;
                if (count >= maxYardDecor) return false;
            }

            return CanPlace(home, area, CellsOf(p, def), ignoreIndex, catalog);
        }

        // Món còn trong kho của quán mới: tổng đang có trừ số đã đặt ở mọi khu. Chỗ đặt của quán cũ (lưới 10×10) không tính nên mọi món cũ về kho.
        public static int InStorage(FurnitureState owned, HomeState home, string defId)
        {
            var count = owned.Owned.Find(o => o.DefId == defId).Count;
            foreach (var p in home.Placed)
                if (p.DefId == defId) count--;
            return Mathf.Max(0, count);
        }

        // Chỗ đã lưu; chưa có thì ô mặc định, bị chiếm thì ô trống gần nhất.
        public static Vector2Int SpotOf(HomeState home, BuildingDefinition def, FurnitureCatalog catalog)
        {
            foreach (var spot in home.Buildings)
                if (spot.BuildingId == def.Id) return new Vector2Int(spot.Col, spot.Row);

            return Nearest(home, CafeArea.Yard, new Vector2Int(BuildingDefinition.Size, BuildingDefinition.Size), def.DefaultCell, catalog);
        }

        // Chỗ trống gần `from` nhất đặt vừa `size`; hết chỗ thì trả lại chính `from`.
        public static Vector2Int Nearest(HomeState home, CafeArea area, Vector2Int size, Vector2Int from, FurnitureCatalog catalog)
        {
            var best = from;
            var bestDistance = int.MaxValue;
            for (var y = 0; y <= SizeOf(area) - size.y; y++)
                for (var x = 0; x <= SizeOf(area) - size.x; x++)
                {
                    var distance = (new Vector2Int(x, y) - from).sqrMagnitude;
                    if (distance >= bestDistance || !CanPlace(home, area, new RectInt(x, y, size.x, size.y), -1, catalog)) continue;
                    best = new Vector2Int(x, y);
                    bestDistance = distance;
                }

            return best;
        }

        // Lưới 16×16 cho GuestPath: ô có đồ là chặn. Ghế cũng chặn, khách chỉ bước vào đúng ghế mình.
        public static void FillBlocked(HomeState home, FurnitureCatalog catalog, bool[] blocked)
        {
            for (var i = 0; i < blocked.Length; i++)
            {
                var cell = new Vector2Int(i % FloorSize, i / FloorSize);
                blocked[i] = Stairs.Contains(cell) || IsFurnished(cell);
            }

            foreach (var p in home.Placed)
            {
                if (p.Area != (int)CafeArea.Floor1 || !catalog.TryGet(p.DefId, out var def)) continue;
                var cells = CellsOf(p, def);
                for (var y = Mathf.Max(0, cells.yMin); y < Mathf.Min(FloorSize, cells.yMax); y++)
                    for (var x = Mathf.Max(0, cells.xMin); x < Mathf.Min(FloorSize, cells.xMax); x++)
                        blocked[y * FloorSize + x] = true;
            }
        }
    }
}
