using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Một món đang nằm trên sàn (đã qua Resolve). Rotation 0 hoặc 1.
    public readonly struct PlacedFurniture
    {
        public PlacedFurniture(FurnitureDefinition def, int index, int col, int row, int rotation)
        {
            Def = def;
            Index = index;
            Col = col;
            Row = row;
            Rotation = rotation & 1;
        }

        public FurnitureDefinition Def { get; }
        public int Index { get; }
        public int Col { get; }
        public int Row { get; }
        public int Rotation { get; }
        public Vector2Int Size => FurnitureLayout.Footprint(Def, Rotation);

        public PlacedFurniture At(int col, int row, int rotation) => new(Def, Index, col, row, rotation);
    }

    // Các vùng của một hệ toạ độ ô chung (spec Thiết kế lại quán 5.6.1): gốc (0,0) là góc trên-trái sàn chính, phòng bếp dùng cột âm.
    public enum Zone { None, Main, Kitchen, YardBottom, YardRight, Entrance }

    // Luật lưới (spec Nội thất 3 + Thiết kế lại quán 5.6.1): thuần, không giữ trạng thái, không ghi save.
    // Sàn chính Size×Size (10 hiện hành; N tăng theo cấp là việc Task 6), phòng bếp 3×6 nhô ra trái (cột âm), sân chữ L sâu YardDepth ngoài sàn.
    // N và D chỉ tăng nên hợp Main ∪ Yard chỉ lớn lên: đồ đã đặt không thành sai vùng khi lên cấp.
    public static class FurnitureLayout
    {
        public const int Size = 10;
        public const int YardDepth = 2;
        // Phòng bếp riêng ngoài sàn, c ∈ [−KitchenCols, 0), r ∈ [0, KitchenRows), cố định (user chốt Q-X).
        public const int KitchenCols = 3;
        public const int KitchenRows = 6;
        // Cửa thông phòng bếp ở tường trái sàn chính (c = 0), hàng r ∈ [KitchenDoorRow, KitchenDoorRow + 2).
        public const int KitchenDoorRow = 2;

        // Sàn chính: Lv1–14 vuông 8 + ⌊Lv/5⌋ (Lv5 9×9, Lv10 10×10); từ Lv15 chữ nhật 15 cột × 10 hàng, phần thêm bên phải (user chốt
        // 2026-12-10, D-020; demo dừng Lv20 nên không mở thêm). Sân sâu 2 + ⌊Lv/10⌋ (tối đa 6 ở Lv40) (user chốt Q-Y).
        // Cột/hàng chỉ tăng theo cấp nên đồ đã đặt không thành sai vùng.
        public const int WideFloorLevel = 15;
        public const int WideFloorCols = 15;
        public const int WideFloorRows = 10;
        public static int MainSizeForLevel(int level) => level >= WideFloorLevel ? WideFloorCols : Math.Min(16, 8 + Math.Max(0, level) / 5);
        public static int MainRowsForLevel(int level) => level >= WideFloorLevel ? WideFloorRows : MainSizeForLevel(level);
        public static int YardDepthForLevel(int level) => 2 + Math.Min(40, Math.Max(0, level)) / 10;

        public static bool InKitchen(int col, int row) => col >= -KitchenCols && col < 0 && row >= 0 && row < KitchenRows;

        // Lối vào cấm đặt: hai ô sau cổng + hai ô kế + hai ô trước cửa bếp (khớp RestaurantConfig.DoorLobby mặc định; CanPlace dùng cấu hình).
        public static bool InEntrance(int col, int row) =>
            (col >= 3 && col < 5 && row >= 0 && row < 2) || (col == 0 && row >= KitchenDoorRow && row < KitchenDoorRow + 2);

        // n = số cột sàn chính; rows = số hàng (0 = bằng n: sàn vuông, giữ chữ ký cũ cho test và chỗ gọi cũ).
        public static Zone ZoneOf(int col, int row, int n, int d, int rows = 0)
        {
            if (rows <= 0) rows = n;
            if (InEntrance(col, row)) return Zone.Entrance;
            if (InKitchen(col, row)) return Zone.Kitchen;
            if (col >= 0 && row >= 0 && col < n && row < rows) return Zone.Main;
            if (row >= rows && row < rows + d && col >= 0 && col < n + d) return Zone.YardBottom;
            if (col >= n && col < n + d && row >= 0 && row < rows) return Zone.YardRight;
            return Zone.None;
        }

        public static Zone ZoneOf(int col, int row) => ZoneOf(col, row, Size, YardDepth);

        // Món chỉ nhận ô thuộc vùng cho phép; bếp chỉ trong phòng bếp, phòng bếp chỉ nhận bếp (và nội thất nấu về sau, user chốt Q-W).
        // shortcut: theo loại món thay vì dữ liệu từng món, chuyển sang trường dữ liệu khi có nội thất chất lượng cần vùng riêng.
        public static bool AllowedIn(FurnitureDefinition def, Zone zone) => def.Kind switch
        {
            FurnitureKind.Kitchen => zone == Zone.Kitchen,
            FurnitureKind.Cashier => zone == Zone.Main,
            _ => zone == Zone.Main || zone == Zone.YardBottom || zone == Zone.YardRight,
        };

        public static Vector2Int Footprint(FurnitureDefinition def, int rotation) =>
            (rotation & 1) == 0 ? new Vector2Int(def.Width, def.Height) : new Vector2Int(def.Height, def.Width);

        // Điểm (x, y) trong dấu chân gốc rộng `width` → (y, width − x) sau xoay 90°.
        public static Vector2 RotatePoint(Vector2 point, int width, int rotation) =>
            (rotation & 1) == 0 ? point : new Vector2(point.y, width - point.x);

        // Toạ độ ô (lẻ) của một điểm đứng của món.
        public static Vector2 SpotCell(in PlacedFurniture placed, Vector2 local)
        {
            var rotated = RotatePoint(local, placed.Def.Width, placed.Rotation);
            return new Vector2(placed.Col + rotated.x, placed.Row + rotated.y);
        }

        // `ignore` = vị trí trong `layout` của món đang dời/xoay (không tính là chồng với chính nó).
        // n, d: cạnh sàn chính và độ sâu sân theo cấp (mặc định = hằng thế hệ cũ Size/YardDepth).
        public static bool CanPlace(IReadOnlyList<PlacedFurniture> layout, RestaurantConfig config, FurnitureDefinition def,
            int col, int row, int rotation, int ignore = -1, int n = Size, int d = YardDepth, int rows = 0)
        {
            var size = Footprint(def, rotation);
            for (var c = col; c < col + size.x; c++)
                for (var r = row; r < row + size.y; r++)
                    if (!AllowedIn(def, ZoneOf(c, r, n, d, rows))) return false;
            foreach (var cell in config.DoorLobby)
                if (cell.x >= col && cell.x < col + size.x && cell.y >= row && cell.y < row + size.y) return false;

            for (var i = 0; i < layout.Count; i++)
            {
                if (i == ignore) continue;
                var other = layout[i];
                var o = other.Size;
                if (col < other.Col + o.x && other.Col < col + size.x && row < other.Row + o.y && other.Row < row + size.y) return false;
            }

            return true;
        }

        // Xoay quanh neo; không hợp lệ thì giữ nguyên và trả false.
        public static bool TryRotate(List<PlacedFurniture> layout, RestaurantConfig config, int index, int n = Size, int d = YardDepth, int rows = 0)
        {
            var p = layout[index];
            var rotation = 1 - p.Rotation;
            if (!CanPlace(layout, config, p.Def, p.Col, p.Row, rotation, index, n, d, rows)) return false;
            layout[index] = p.At(p.Col, p.Row, rotation);
            return true;
        }

        // Ô hợp lệ gần tâm sàn nhất cho món mới đặt (hoà thì hàng nhỏ rồi cột nhỏ); false khi hết chỗ.
        public static bool TryFirstFreeNear(IReadOnlyList<PlacedFurniture> layout, RestaurantConfig config, FurnitureDefinition def,
            int rotation, out Vector2Int cell, int n = Size, int d = YardDepth, int rows = 0)
        {
            cell = default;
            if (rows <= 0) rows = n;
            var size = Footprint(def, rotation);
            var found = false;
            var best = float.MaxValue;
            var centre = n * 0.5f;
            var centreRow = rows * 0.5f;
            for (var row = 0; row < rows + d; row++)
            {
                for (var col = -KitchenCols; col < n + d; col++)
                {
                    if (!CanPlace(layout, config, def, col, row, rotation, -1, n, d, rows)) continue;
                    var dx = col + size.x * 0.5f - centre;
                    var dy = row + size.y * 0.5f - centreRow;
                    var distance = dx * dx + dy * dy;
                    if (distance >= best) continue;
                    best = distance;
                    cell = new Vector2Int(col, row);
                    found = true;
                }
            }

            return found;
        }

        // Ô trống đầu tiên quét theo hàng (r, rồi c).
        public static bool TryFirstFree(IReadOnlyList<PlacedFurniture> layout, RestaurantConfig config, FurnitureDefinition def,
            int rotation, out Vector2Int cell, int n = Size, int d = YardDepth, int rows = 0)
        {
            if (rows <= 0) rows = n;
            for (var row = 0; row < rows + d; row++)
            {
                for (var col = -KitchenCols; col < n + d; col++)
                {
                    if (!CanPlace(layout, config, def, col, row, rotation, -1, n, d, rows)) continue;
                    cell = new Vector2Int(col, row);
                    return true;
                }
            }

            cell = default;
            return false;
        }

        public static FurnitureSlot DefaultSlot(RestaurantConfig config, FurnitureDefinition def, int index) => def.Kind switch
        {
            FurnitureKind.Kitchen => config.KitchenDefault,
            FurnitureKind.Cashier => config.CashierDefault,
            _ => config.TableDefaults[Math.Clamp(index, 0, config.TableDefaults.Count - 1)],
        };

        // Bố cục dùng được từ save (spec 3 "Khi dữ liệu không hợp lệ"): không ghi save.
        // Thứ tự: món chức năng có vị trí lưu hợp lệ → món trang trí hợp lệ (không bị bàn mới đuổi) → món chức năng còn lại
        // (ô mặc định, rồi ô trống đầu tiên; hết chỗ thì cất bớt món trang trí đặt sau cùng). Id lạ giữ trong save, không đặt.
        // Đồ nằm ngoài sàn/sân (n, d) coi như không hợp lệ: về kho, vẫn thuộc sở hữu (spec 5.3).
        public static List<PlacedFurniture> Resolve(PlayerSave save, RestaurantConfig config, FurnitureCatalog catalog, int tableCount,
            int n = Size, int d = YardDepth, int rows = 0)
        {
            var result = new List<PlacedFurniture>();
            var kitchen = catalog.OfKind(FurnitureKind.Kitchen);
            var cashier = catalog.OfKind(FurnitureKind.Cashier);
            var table = catalog.OfKind(FurnitureKind.Table);
            var saved = save.Furniture.Placed;

            var wanted = new List<(FurnitureDefinition Def, int Index)>();
            if (kitchen != null) wanted.Add((kitchen, 0));
            if (cashier != null) wanted.Add((cashier, 0));
            if (table != null)
                for (var i = 0; i < Math.Min(tableCount, config.TableDefaults.Count); i++) wanted.Add((table, i));

            var pending = new List<(FurnitureDefinition Def, int Index)>();
            foreach (var (def, index) in wanted)
            {
                var found = saved.FindIndex(p => p.DefId == def.Id && p.Index == index);
                if (found >= 0 && CanPlace(result, config, def, saved[found].Col, saved[found].Row, saved[found].Rotation & 1, -1, n, d, rows))
                    result.Add(new PlacedFurniture(def, index, saved[found].Col, saved[found].Row, saved[found].Rotation));
                else pending.Add((def, index));
            }

            var placedCount = new Dictionary<string, int>();
            foreach (var p in saved)
            {
                if (!catalog.TryGet(p.DefId, out var def) || def.IsFunctional) continue;
                placedCount.TryGetValue(def.Id, out var count);
                if (count >= OwnedCount(save, def.Id) || !CanPlace(result, config, def, p.Col, p.Row, p.Rotation & 1, -1, n, d, rows)) continue;
                placedCount[def.Id] = count + 1;
                result.Add(new PlacedFurniture(def, count, p.Col, p.Row, p.Rotation));
            }

            foreach (var (def, index) in pending) result.Add(PlaceFunctional(result, config, def, index, n, d, rows));
            return result;
        }

        public static int OwnedCount(PlayerSave save, string id)
        {
            var count = 0;
            foreach (var owned in save.Furniture.Owned)
                if (owned.DefId == id && owned.Count > count) count = owned.Count;
            return count;
        }

        // Σ điểm của món nội thất đang đặt thuộc một mục chất lượng (mỗi loại tối đa số đã mua), trần 100. Không cấp phát: chất lượng được hỏi mỗi khung.
        // shortcut: không kiểm vị trí hợp lệ như Resolve (chỉ khác khi file save bị sửa tay), nâng lên Resolve nếu cần chính xác tuyệt đối.
        public static float PlacedPoints(PlayerSave save, RestaurantConfig config, QualityCategory category)
        {
            var placed = save.Furniture.Placed;
            var sum = 0;
            for (var i = 0; i < placed.Count; i++)
            {
                if (!config.Furniture.TryGet(placed[i].DefId, out var def) || def.IsFunctional || def.Category != category) continue;
                var earlier = 0;
                for (var j = 0; j < i; j++)
                    if (placed[j].DefId == placed[i].DefId) earlier++;
                if (earlier < OwnedCount(save, def.Id)) sum += def.PointsForCategory;
            }

            return Math.Min(100, sum);
        }

        // Σ CleaningPerSecond của món đang đặt (mỗi loại tối đa số đã mua). Không cấp phát; cùng giới hạn như PlacedPoints.
        public static double PlacedCleaning(PlayerSave save, RestaurantConfig config)
        {
            var placed = save.Furniture.Placed;
            var sum = 0.0;
            for (var i = 0; i < placed.Count; i++)
            {
                if (!config.Furniture.TryGet(placed[i].DefId, out var def) || def.IsFunctional || def.CleaningPerSecond <= 0f) continue;
                var earlier = 0;
                for (var j = 0; j < i; j++)
                    if (placed[j].DefId == placed[i].DefId) earlier++;
                if (earlier < OwnedCount(save, def.Id)) sum += def.CleaningPerSecond;
            }

            return sum;
        }

        private static PlacedFurniture PlaceFunctional(List<PlacedFurniture> result, RestaurantConfig config, FurnitureDefinition def, int index,
            int n, int d, int rows)
        {
            var slot = DefaultSlot(config, def, index);
            while (true)
            {
                if (CanPlace(result, config, def, slot.Col, slot.Row, slot.Rotation & 1, -1, n, d, rows))
                    return new PlacedFurniture(def, index, slot.Col, slot.Row, slot.Rotation);
                if (TryFirstFree(result, config, def, slot.Rotation & 1, out var cell, n, d, rows))
                    return new PlacedFurniture(def, index, cell.x, cell.y, slot.Rotation);

                var lastDecor = result.FindLastIndex(p => !p.Def.IsFunctional);
                if (lastDecor < 0) break;
                result.RemoveAt(lastDecor);
            }

            Debug.LogError($"{nameof(FurnitureLayout)}: no room for {def.Id} #{index}, using its default cell.");
            return new PlacedFurniture(def, index, slot.Col, slot.Row, slot.Rotation);
        }
    }
}
