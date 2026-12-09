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

    // Luật lưới 10×10 (spec Nội thất 3; 8→10 theo spec Xây dựng, mở về phía người xem nên ô cũ giữ nguyên): thuần, không giữ trạng thái, không ghi save.
    public static class FurnitureLayout
    {
        public const int Size = 10;
        // Phòng bếp riêng nằm trong sàn, góc trên-trái, cố định (spec Thiết kế lại quán 5.6.1, user chốt Q-X).
        public const int KitchenCols = 3;
        public const int KitchenRows = 6;
        // Cửa thông phòng bếp: tường ngăn bên phải (c = KitchenCols), hàng r ∈ [KitchenDoorRow, KitchenDoorRow + 2).
        public const int KitchenDoorRow = 2;

        public static bool InKitchen(int col, int row) => col >= 0 && row >= 0 && col < KitchenCols && row < KitchenRows;

        // Phòng bếp chỉ nhận bếp (và nội thất nấu về sau, user chốt Q-W); bếp chỉ nằm trong phòng bếp.
        public static bool AllowedInKitchen(FurnitureDefinition def) => def.Kind == FurnitureKind.Kitchen;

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
        public static bool CanPlace(IReadOnlyList<PlacedFurniture> layout, RestaurantConfig config, FurnitureDefinition def,
            int col, int row, int rotation, int ignore = -1)
        {
            var size = Footprint(def, rotation);
            if (col < 0 || row < 0 || col > Size - size.x || row > Size - size.y) return false;
            foreach (var cell in config.DoorLobby)
                if (cell.x >= col && cell.x < col + size.x && cell.y >= row && cell.y < row + size.y) return false;
            var inRoom = Math.Max(0, Math.Min(col + size.x, KitchenCols) - col) * Math.Max(0, Math.Min(row + size.y, KitchenRows) - row);
            if (AllowedInKitchen(def) ? inRoom != size.x * size.y : inRoom > 0) return false;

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
        public static bool TryRotate(List<PlacedFurniture> layout, RestaurantConfig config, int index)
        {
            var p = layout[index];
            var rotation = 1 - p.Rotation;
            if (!CanPlace(layout, config, p.Def, p.Col, p.Row, rotation, index)) return false;
            layout[index] = p.At(p.Col, p.Row, rotation);
            return true;
        }

        // Ô hợp lệ gần tâm sàn nhất cho món mới đặt (hoà thì hàng nhỏ rồi cột nhỏ); false khi hết chỗ.
        public static bool TryFirstFreeNear(IReadOnlyList<PlacedFurniture> layout, RestaurantConfig config, FurnitureDefinition def,
            int rotation, out Vector2Int cell)
        {
            cell = default;
            var size = Footprint(def, rotation);
            var found = false;
            var best = float.MaxValue;
            const float centre = Size * 0.5f;
            for (var row = 0; row < Size; row++)
            {
                for (var col = 0; col < Size; col++)
                {
                    if (!CanPlace(layout, config, def, col, row, rotation)) continue;
                    var dx = col + size.x * 0.5f - centre;
                    var dy = row + size.y * 0.5f - centre;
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
            int rotation, out Vector2Int cell)
        {
            for (var row = 0; row < Size; row++)
            {
                for (var col = 0; col < Size; col++)
                {
                    if (!CanPlace(layout, config, def, col, row, rotation)) continue;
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
        public static List<PlacedFurniture> Resolve(PlayerSave save, RestaurantConfig config, FurnitureCatalog catalog, int tableCount)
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
                if (found >= 0 && CanPlace(result, config, def, saved[found].Col, saved[found].Row, saved[found].Rotation & 1))
                    result.Add(new PlacedFurniture(def, index, saved[found].Col, saved[found].Row, saved[found].Rotation));
                else pending.Add((def, index));
            }

            var placedCount = new Dictionary<string, int>();
            foreach (var p in saved)
            {
                if (!catalog.TryGet(p.DefId, out var def) || def.IsFunctional) continue;
                placedCount.TryGetValue(def.Id, out var count);
                if (count >= OwnedCount(save, def.Id) || !CanPlace(result, config, def, p.Col, p.Row, p.Rotation & 1)) continue;
                placedCount[def.Id] = count + 1;
                result.Add(new PlacedFurniture(def, count, p.Col, p.Row, p.Rotation));
            }

            foreach (var (def, index) in pending) result.Add(PlaceFunctional(result, config, def, index));
            return result;
        }

        public static int OwnedCount(PlayerSave save, string id)
        {
            var count = 0;
            foreach (var owned in save.Furniture.Owned)
                if (owned.DefId == id && owned.Count > count) count = owned.Count;
            return count;
        }

        // Σ điểm của món trang trí đang đặt (mỗi loại tối đa số đã mua), trần DecorMax. Không cấp phát: chất lượng được hỏi mỗi khung.
        // shortcut: không kiểm vị trí hợp lệ như Resolve (chỉ khác khi file save bị sửa tay), nâng lên Resolve nếu cần chính xác tuyệt đối.
        public static float DecorPoints(PlayerSave save, RestaurantConfig config)
        {
            var placed = save.Furniture.Placed;
            var sum = 0;
            for (var i = 0; i < placed.Count; i++)
            {
                if (!config.Furniture.TryGet(placed[i].DefId, out var def) || def.IsFunctional) continue;
                var earlier = 0;
                for (var j = 0; j < i; j++)
                    if (placed[j].DefId == placed[i].DefId) earlier++;
                if (earlier < OwnedCount(save, def.Id)) sum += def.DecorPoints;
            }

            return Math.Min(config.DecorMax, sum);
        }

        private static PlacedFurniture PlaceFunctional(List<PlacedFurniture> result, RestaurantConfig config, FurnitureDefinition def, int index)
        {
            var slot = DefaultSlot(config, def, index);
            while (true)
            {
                if (CanPlace(result, config, def, slot.Col, slot.Row, slot.Rotation & 1))
                    return new PlacedFurniture(def, index, slot.Col, slot.Row, slot.Rotation);
                if (TryFirstFree(result, config, def, slot.Rotation & 1, out var cell))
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
