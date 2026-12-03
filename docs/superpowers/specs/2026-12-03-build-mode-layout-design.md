# Màn quán: bố cục "Xây dựng" (bỏ RestaurantBar, Quản lý, menu)

> **Đọc khi:** làm lại bố cục Lobby và chế độ Xây dựng của màn quán sau playtest máy thật Xiaomi (2026-12-03).
> **Cập nhật khi:** user đổi bố cục, hoặc 🔨 phát hiện chỗ đụng thiếu.
> Kế hoạch: [plans/2026-12-03-build-mode-layout.md](../plans/2026-12-03-build-mode-layout.md). Nền: [spec nội thất](2026-11-23-restaurant-tilemap-furniture-design.md) (đã làm Task 1–4). Không đổi luật game; chỉ đổi cách bố trí nút.

Ảnh mô phỏng: user duyệt 2026-12-03 ở kênh 🎨 · Vẽ lại quán (4 tỉ lệ 16:9, 16:10, 4:3, 20:9 tai thỏ, hai trạng thái Lobby và Xây dựng). Ảnh nằm trong phiên đó, chưa lưu file; mô tả dưới đây là bản chính, mơ hồ thì hỏi 🧭.

## Bố cục

**Lobby (không ở chế độ Xây dựng):**
- Bỏ `RestaurantBar` (thanh gập), nút **Quản lý** và menu của nó. Không còn cờ mở/đóng thanh.
- Cột nút bên phải, từ trên xuống: **Xây dựng**, **Nhân viên**, **Thu AFK** (Xây dựng nằm ngoài Lobby cũ, là nút riêng; hai nút sau giữ chức năng cũ, chỉ đổi chỗ).
- Giữ nguyên: Avatar, thanh tài nguyên, InfoBar, Banner, `WeatherBadge`, hai nút tròn Nhiệm vụ/Thư (+ Shop) góc phải dưới, thanh điều hướng dưới.
- `WeatherBadge` ở 4:3 không đủ chỗ: thu thành một hàng riêng dưới InfoBar (hoặc ẩn nếu vẫn đè); 16:9, 16:10, 20:9 giữ chỗ cũ.

**Chế độ Xây dựng** (🔨 đã làm phần vào/ra: giữ để vào, ẩn HUD/nhân vật/khách, thẻ thông tin món ở mép phải, zoom camera, chưa commit):
- Ẩn toàn bộ HUD Lobby **và thanh điều hướng dưới**.
- Hiện lưới ô trên sàn thoi.
- Hàng nút dưới màn: **[Cửa hàng] [Kho] [Nâng cấp]** + **[Xong]** (thoát chế độ). Góc phải: thẻ món đang chọn; "Trang trí n/20" như spec nội thất.
- Mọi thứ nằm trong safe area (tai thỏ).

## Lưới 10×10 (user quyết 2026-12-03: 5 nhân viên đi lại nên quán to hơn)

- `FurnitureLayout.Size` 8 → **10**: 100 ô (+56%), dùng được 96 (trừ 4 ô cửa lobby). Camera zoom ra ~15% (`RestaurantConfig` cỡ 3.4 → ~3.9) để sàn chiếm nhiều màn hơn trước một chút; đồ vật hiện nhỏ hơn ~13%.
- **Mở rộng về phía người xem:** thêm ô ở c ≥ 8 và r ≥ 8. Gốc (0,0), cửa ở (0,5)–(1,6), hai tường sau và `RestaurantSpots.DoorCell` (0,5; 5,5) không đổi. Tường sau dài ra theo `Size`.
- **Save cũ:** đồ đã đặt lưu theo (c,r) trong 0..7 nên vẫn đúng chỗ; chỉ phép kiểm biên đổi. Thêm test: save bố cục 8×8 cũ nạp xong không đổi vị trí, và đặt được ở ô c/r 8..9. Ô trang trí, giới hạn chậu/kệ (5 mỗi loại), `DecorMax` 20: giữ nguyên, không đổi kinh tế.
- Chỗ đụng: `FurnitureLayout.cs` (`Size`), `GridMath.cs` (`FloorBounds`), `FurnitureDefinition.cs` (kiểm Width/Height ≤ Size), `PlaceMode.cs` (`InsideFloor`, kẹp), `RestaurantSpots.cs` (điểm ngoài ô mặc định), `RestaurantSceneBuilder.cs` (vòng tô gạch 264-265, tường 303-307), `RestaurantConfig` camera, `FurnitureLayoutTests`/`GridMathTests`/`PlaceControllerTests` và test scene có số 8.
- Đặt trong C, **Task 1 riêng, làm trước** hàng nút Xây dựng (cùng file builder). Bố cục UI C đã duyệt không đổi; chỉ lưới hiển thị to hơn. Ảnh lưới 10×10 chưa vẽ: 🔨 chụp ảnh sau khi làm cho user xem.

## Ba điều mình tự quyết (user đã duyệt chung với ảnh)

1. Nút **Nhân viên** nằm dưới Xây dựng (cột phải), không vào menu.
2. Thanh điều hướng dưới **ẩn** khi ở chế độ Xây dựng.
3. `WeatherBadge`: hàng riêng hoặc ẩn ở 4:3.

## Chỗ đụng (đã kiểm trên origin/feature/restaurant-tilemap, đếm số dòng khớp, không phải số test)

| Chỗ | Việc |
|---|---|
| `UI/Scripts/RestaurantBarView.cs` | xoá (8 khớp) |
| `UI/Scripts/ManageMenu.cs` + `Tests/ManageMenuTests.cs` (16) | xoá menu; việc Nhân viên/Thu AFK chuyển sang nút trực tiếp |
| `Core/Scripts/RestaurantBarPref.cs` + `Tests/RestaurantBarPrefTests.cs` (5) | xoá |
| `Core/Scripts/PlayerSave.cs` (`RestaurantBarOpen`), `Boot/Scripts/GameSession.cs` (`SetRestaurantBarOpen`, 2), `Boot/Scripts/OnlineStartup.cs` (`RestaurantBarPref`, 1), `Core/Scripts/PlayerProfile.cs` (1) | bỏ field và đường ghi. **D-005:** save cũ còn khoá `RestaurantBarOpen` trong JSON: `JsonUtility` bỏ qua khoá lạ, thêm test đọc save cũ; Reset vẫn ghi đè cả `PlayerSave` nên không cần xoá riêng; ghi vào `docs/decisions` nếu D-005 liệt kê cờ này |
| `Editor/RestaurantSceneBuilder.cs` (16 khớp: `ManageMenu_PH_430x290`, `WireManageMenu`, `BuildButton` ~dòng 997, `RestaurantBarToggle_PH_60x160`, `RestaurantBar_PH_180x320`, WeatherBadge `(988,-108)` 380×68, nút tròn hub) | dựng cột Xây dựng/Nhân viên/Thu AFK, hàng nút Xây dựng, bỏ bar và menu, chỉnh WeatherBadge |
| `UI/Scripts/PlaceController.cs` (1) | đường vào/ra Xây dựng, ẩn thanh dưới |
| Test: `LobbySceneTests` (11), `RestaurantSceneTests` (8), `GameSessionTests` (11), `PlaceControllerTests` (3), `FurnitureUiRig` (2), `PlayMode/SmokeLoopTests` (41) | sửa theo bố cục mới; 🔨 đếm số test thực sự vỡ (nghi ~33) và ghi vào báo cáo |
| `docs/design/screen-flow.md` (3), `docs/project/structure.md` (2), `docs/roadmap.md` (1), `docs/studio/streams/content.md` (1) | cập nhật khi xong (🔨/🧭); tài liệu lịch sử `history.md` và spec cũ giữ nguyên |

## Chỗ tạm (_PH)

Luật hình tạm (user 2026-12-03, `CLAUDE.md` + `docs/guides/unity-workflow.md` "UI và hình tạm"): mọi hình, âm thanh, hiệu ứng tạm là object/asset trong Unity, thay được qua Inspector; **không** sinh lúc chạy bằng code (Sprite.Create, Texture2D, AudioClip.Create, GL/OnGUI, mesh tự tạo); script Editor dựng rồi lưu vào scene/asset thì được. Báo cáo cuối kênh liệt kê chỗ tạm mới.

| Việc | Tên | Kích thước | Ghi chú |
|---|---|---|---|
| Lưới 10×10 | (không tên mới) | | dùng lại tile sàn và tường có sẵn, builder tô thêm hai hàng/cột; không thêm hình |
| Chế độ Xây dựng | `BuildGridCell_PH_128x64` | 128×64 | ô lưới trên sàn thoi, là Tilemap/Sprite lưu trong scene (không dựng bằng GL/LineRenderer lúc chạy) |
| Cột phải Lobby | `BuildEnterBtn_PH_220x90`, `StaffBtn_PH_220x90`, `AfkCollectBtn_PH_220x90`, `AfkDot_PH_28x28` | như tên | nút Image + Text, hình vuông có sẵn của Unity; chấm đỏ AFK gắn nút Thu AFK |
| Hàng dưới Xây dựng | `BuildShopBtn_PH_240x90`, `BuildStorageBtn_PH_240x90`, `BuildUpgradeBtn_PH_240x90`, `BuildDoneBtn_PH_240x90` | như tên | như trên |

Kích thước là đề xuất; 🔨 chỉnh theo `BuildButton` hiện có và ghi con số thật vào báo cáo.

## Rủi ro

- Nhiều test PlayMode (SmokeLoop 41 khớp) bấm qua thanh/menu cũ: sửa nhiều, dễ sót; chạy PlayMode đủ trước khi báo.
- Phần vào/ra chế độ Xây dựng của 🔨 chưa commit: cần commit trước khi làm tiếp để khỏi xung đột file `RestaurantSceneBuilder`.
- `WeatherBadge` ở 4:3 chưa được thử trên máy thật.
