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

## Rủi ro

- Nhiều test PlayMode (SmokeLoop 41 khớp) bấm qua thanh/menu cũ: sửa nhiều, dễ sót; chạy PlayMode đủ trước khi báo.
- Phần vào/ra chế độ Xây dựng của 🔨 chưa commit: cần commit trước khi làm tiếp để khỏi xung đột file `RestaurantSceneBuilder`.
- `WeatherBadge` ở 4:3 chưa được thử trên máy thật.
