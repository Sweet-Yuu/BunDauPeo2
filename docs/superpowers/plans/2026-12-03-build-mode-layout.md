# Kế hoạch: bố cục Xây dựng (bỏ RestaurantBar, Quản lý, menu)

> **Đọc khi:** nhận việc này. **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-03-build-mode-layout-design.md](../specs/2026-12-03-build-mode-layout-design.md).

## Trước khi bắt đầu
- Xin 👑 CEO khoá Unity. Mở `use_worktree: false` (L-048), đường dẫn tuyệt đối (L-049).
- Cây git sạch: commit phần Xây dựng cũ của 🔨 (hold-to-enter, ẩn HUD, safe area, zoom) trước. Không đụng việc khác ngoài danh sách chỗ đụng.
- Lesson: `#ui`, `#scene-prefab`, L-047 (dựng scene lại trước khi chạy test), L-036, L-052.

## Task 1. Lưới 10×10 (làm trước; spec mục "Lưới 10×10")
- [x] Test đỏ: `FurnitureLayout.Size == 10`; save 8×8 cũ nạp không đổi vị trí; đặt được ở c/r 8..9; ô cửa vẫn chặn.
- [x] Đổi `Size`, `GridMath`, `PlaceMode`, `RestaurantSpots`, `RestaurantConfig` camera ~3.9, builder (gạch + tường); dựng lại scene; EditMode + PlayMode xanh; chụp 3 tỉ lệ cho user xem.

## Task 2. Bố cục Xây dựng (một phiên 🔨, sau Task 1)
- [x] Test đỏ ở `RestaurantSceneTests`/`LobbySceneTests`: không còn `RestaurantBar`, `ManageMenu`; cột Xây dựng/Nhân viên/Thu AFK trong safe area ở 4 tỉ lệ; WeatherBadge không đè ở 4:3; Xây dựng ẩn HUD **và thanh dưới**, hiện hàng [Cửa hàng][Kho][Nâng cấp][Xong].
- [x] Bỏ `RestaurantBarOpen` khỏi `PlayerSave`, `GameSession`, `OnlineStartup`, `PlayerProfile`; xoá `RestaurantBarPref`, `RestaurantBarView`, `ManageMenu` và test của chúng (xoá `.meta` bằng công cụ Unity). Test đọc save cũ có khoá thừa.
- [x] `RestaurantSceneBuilder`: dựng bố cục mới; nối nút Nhân viên và Thu AFK trực tiếp; sửa `PlaceController` nếu cần.
- [x] Sửa các test còn lại (liệt kê trong spec); dựng lại scene bằng builder; EditMode và PlayMode xanh.
- [x] Chụp 4 tỉ lệ hai trạng thái, đặt cạnh mô tả; đo hiệu năng theo `docs/studio/performance.md`; báo cáo 📋 + 🧭 kèm số test thực sự đổi.

## Hình tạm
Làm theo mục "Chỗ tạm (_PH)" trong spec; không sinh hình/âm thanh lúc chạy.

## Review Focus
Reset Save Data (D-005) không phụ thuộc cờ đã bỏ; không còn tham chiếu `RestaurantBar*`/`ManageMenu` trong scene, prefab, test; thanh dưới hiện lại sau khi thoát Xây dựng; không allocation trong `Update` (L-044).
