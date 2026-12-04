# Kế hoạch: Menu quán, Build gọn, sàn liền (+ nút Xong)

> **Đọc khi:** nhận việc này (chỉ sau khi user duyệt ảnh mô phỏng và trả lời hai câu hỏi). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-05-restaurant-menu-floor-design.md](../specs/2026-12-05-restaurant-menu-floor-design.md); nút Xong: [plans/2026-12-04-build-done.md](2026-12-04-build-done.md).

## Trước khi bắt đầu
- Xin 👑 CEO khoá Unity (`use_worktree: false`, đường dẫn tuyệt đối). Không commit; báo 📋 và 🧭 khi xong.
- Lesson: `Grep "#ui" docs/lessons/lesson.md -A 4`, `#scene-prefab`, `#physics` nếu đụng sàn; dựng lại scene bằng `RestaurantSceneBuilder` trước khi chạy test.
- Mọi task từ 2 trở đi chạm `Restaurant.unity` qua `RestaurantSceneBuilder`: **làm tuần tự**, một phiên 🔨 (hoặc ba phiên nối nhau), dựng lại scene một lần cuối mỗi task rồi chạy test trước khi sang task kế.

## Task 1. Gỡ "giữ nội thất" (chỉ code + test, chưa đụng scene)
- [ ] Test đỏ: ngoài Build, chạm hoặc `Tap` món không vào Build; `IWorldPointer` không còn `LongPress`.
- [ ] Gỡ `PlaceMode.LongPress`, `PlaceController.LongPress`, `RestaurantCamera.IWorldPointer.LongPress`, `TickLongPress`, `LongPressSeconds` và cờ liên quan; xoá 4 test cũ, sửa bài ~269 và con trỏ giả ở `PlaceControllerTests`.

## Task 2. Sàn liền
- [ ] Sửa test `RestaurantWorldSceneTests`: `FloorSurface_PH_1280x640` phủ đúng 10×10; `Grid` vẫn khớp `GridMath`; không còn `Tile_FloorA/B`.
- [ ] `RestaurantSceneBuilder.BuildFloor`: thay Tilemap `Floor` bằng `FloorSurface_PH_1280x640` + hai mép (`IsoShapes.Face`), giữ `Grid` và `BuildGrid_PH_10x10`; dựng lại scene.
- [ ] Chụp 4 tỉ lệ (Lobby và Build) so ảnh mô phỏng; nội thất, tường, ô xanh/đỏ vẫn đúng chỗ.

## Task 3. Menu quán + hàng Build 3 ô
- [ ] Test: bấm `MenuButton` mở danh sách 3 mục, bấm lại hoặc bấm ngoài đóng; "Xây dựng" vào Build và Menu ẩn; "Nhân viên"/"Xếp nhân vật" và "Nâng cấp" mở đúng panel khi **không** ở Build (HUD, thanh dưới, sự cố: như spec 2.1); hàng Build chỉ còn Cửa hàng, Kho, Xong.
- [ ] `RestaurantSceneBuilder`: `BuildButton` → `MenuButton`, `MenuList_PH_300x312`; `CastButton`, `UpgradeButton` sang danh sách Menu; `BuildRow_PH_660x110`; khoá chữ mới; dựng lại scene.
- [ ] Chụp 4 tỉ lệ, kiểm danh sách không đè Alerts, mắt, Thu AFK, Banner, thanh tài nguyên.

## Task 4. Nút Xong (theo plan 2026-12-04-build-done)
- [ ] Làm Task 1–3 của [plans/2026-12-04-build-done.md](2026-12-04-build-done.md) (tách Xong nổi/Xong hàng dưới, thanh nổi lật, scene) **trên hàng Build 3 ô**; bỏ qua phần dựng hàng 4 ô cũ. Phương án A hay B theo câu trả lời của user.

## Cuối
- [ ] Sửa `docs/design/screen-flow.md`, `game-design.md` cho khớp; ghi lesson nếu sai; báo cáo cuối kênh liệt kê chỗ tạm mới (mục 5 của spec).
