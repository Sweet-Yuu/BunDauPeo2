# Màn Quán: Menu chung, Build gọn, sàn liền (NHÁP, chờ user duyệt)

> **Đọc khi:** làm nút Menu quán, thanh Build, gỡ "giữ nội thất", hoặc sàn quán. **Cập nhật khi:** user duyệt hoặc đổi.
> Ảnh mô phỏng: [2026-12-05-restaurant-menu-floor-mockup.html](2026-12-05-restaurant-menu-floor-mockup.html) (4 tỉ lệ; **chưa duyệt**). Kế hoạch: [plans/2026-12-05-restaurant-menu-floor.md](../plans/2026-12-05-restaurant-menu-floor.md).
> Chung đợt với [nút Xong của Build](2026-12-04-build-done-design.md). Luật cũ chưa đổi trong `game-design.md`/`screen-flow.md` cho tới khi user duyệt.

Lời user (2026-12-05): "Làm cho tôi một nút menu chung, khi ấn vào sẽ hiện build, nhân viên và nâng cấp. Build chỉ có kho với cửa hàng thôi và cũng bỏ chức năng giữ nội thất là sẽ vào build đi. Sàn nhà của quán thì vẫn chơi theo lưới nhưng tôi muốn một cái mặt sàn hẳn hoi chứ không phải các ô vuông".

## 1. Hiện trạng (đúng như code)

- Cột nút phải của HUD quán (`LobbyHud`): Alerts, **Xây dựng** (`BuildButton`, ô 0), Thu AFK (ô 1); nút mắt ở bên trái Alerts.
- Hàng nút Xây dựng `BuildRow_PH_1100x110` (5 ô): Cửa hàng, Kho, **Xếp nhân vật** (`CastButton`), **Nâng cấp** (`UpgradeButton`), Xong. Tức Xếp nhân vật và Nâng cấp chỉ mở được khi đang ở Build.
- "Giữ nội thất": giữ tay 0,5 giây lên một món ngoài Build thì vào Build và chọn món (`RestaurantCamera.TickLongPress` → `PlaceController.LongPress` → `PlaceMode.LongPress`).
- Sàn: `Grid/Floor` là Tilemap 100 ô `Tile_FloorA/B` xen hai màu (`FloorColor`/`FloorColorAlt`, phóng 6%), nên thấy ô vuông; `BuildGrid_PH_10x10` là Tilemap thứ hai chỉ bật ở Build (ô nhỏ hơn 13% tạo đường lưới). Hai tường sau là `IsoShapes.Face` lưu trong scene.
- Nhãn hiện tại: `cast.button` = "Xếp nhân vật" / "Arrange". Từ 2026-12-04 docs đã bỏ khái niệm "Nhân viên" (nay là nhân vật trong quán).

## 2. Hành vi mới

### 2.1 Nút Menu quán
- `BuildButton` đổi thành **`MenuButton`** (110×110, tròn, cùng ô 0 của cột phải, giữ khoảng `ColumnGap`). Alerts, mắt, Thu AFK giữ vị trí, không đè.
- Bấm: mở **danh sách dọc 3 mục** ngay bên trái cột (`MenuList_PH_300x312`, mục 300×96 cách 12), đỉnh ngang đỉnh nút Menu (y 140), dưới nút mắt (mắt y 20..110) nên không đè. Bấm lại nút Menu, bấm ngoài danh sách, hay chọn một mục thì đóng.
- Ba mục (theo thứ tự): **Xây dựng** (vào Build như `BuildButton` cũ), **Nhân viên** (mở popup Xếp nhân vật, cast ≤ 5), **Nâng cấp** (mở trang Nâng cấp).
- Lúc ở Build: nút Menu và danh sách ẩn (thanh Build thế chỗ), như `BuildButton` cũ.
- Cùng đợt phải xác minh (🔨): hai panel Xếp nhân vật và Nâng cấp mở được khi **không** ở Build (HUD/thanh dưới/sự cố xử lý như popup Xếp nhân vật hiện tại: chặn sinh "!" mới, đồng hồ sự cố, ẩn thanh dưới nếu là trang kín màn).
- Tên nút: dễ trùng ô **Menu** của thanh dưới (Ngôn ngữ, Reset). Nhãn đề xuất **"Menu quán"** (cỡ chữ nhỏ trong nút tròn); mơ hồ thì dùng icon ☰ tạm. 🔨 không tự đổi.
- Dễ chạm: mỗi mục 300×96 ≥ 90 như nút Build row; chạm nền ngoài chỉ đóng, không chuyển camera.

### 2.2 Build gọn
- Hàng dưới còn **Cửa hàng · Kho · Xong**: `BuildRow_PH_660x110`, ba ô 200×90 cách 220. Xếp nhân vật và Nâng cấp **rời khỏi** hàng này (chỉ còn ở Menu).
- Xong hàng dưới = chốt cuối, thoát Build (chi tiết ở spec nút Xong; Xong nổi cạnh món chỉ bỏ chọn).

### 2.3 Gỡ "giữ nội thất" (hậu quả)
- Muốn dời, xoay, cất nội thất thì phải vào Build (Menu → Xây dựng, hoặc Mua và đặt / Đặt từ popup như cũ). Chạm hoặc giữ món ngoài Build không làm gì.
- Gỡ: `PlaceMode.LongPress`, `PlaceController.LongPress`, `RestaurantCamera.IWorldPointer.LongPress`, `RestaurantCamera.TickLongPress`, `LongPressSeconds`, cờ `_pressing`/`_longFired` nếu không còn dùng.
- Test phải đổi (`PlaceControllerTests.cs`): xoá `LongPress_OnPiece_EntersPlaceMode_AndSelectsIt`, `LongPress_OnEmptyFloor_StaysOut`, `Camera_LongPress_FiresOnce…`, `Camera_LongPress_CancelledByDrag`; bài ở dòng ~269 vào Build bằng `Enter()` rồi chạm; bỏ `LongPresses`/`LongPress` ở con trỏ giả (dòng ~338). Thêm test: ngoài Build, chạm món không vào Build.

### 2.4 Sàn liền
- Lưới **logic** giữ nguyên: 10×10, `GridMath`, `FurnitureLayout.Size`, vị trí nội thất đã lưu. Chỉ đổi hiển thị.
- Thay `Grid/Floor` (Tilemap 100 ô) bằng **một** object `FloorSurface_PH_1280x640` trong `World`: một mặt thoi phủ trọn 10×10 (rộng 10 × `CellWidth`, cao 10 × `CellHeight`, tức 10×5 đơn vị thế giới, bằng 1280×640 px lúc ở 128 px/đơn vị), dựng bằng `IsoShapes.Face` (hình `UISprite` có sẵn, như hai tường) và **lưu trong scene** bởi `RestaurantSceneBuilder`; không sinh lúc chạy. Màu phẳng `FloorColor`, `sortingOrder` -1000.
- **Viền/mép sàn:** hai mặt đứng dày 22 px (0,17 đơn vị) dưới hai cạnh trước, hai màu nâu đậm hơn, `FloorEdgeLeft_PH`, `FloorEdgeRight_PH` (cùng cách dựng), cho cảm giác tấm sàn thật; hai tường sau giữ nguyên.
- **Thay hình sau:** `FloorSurface_PH_1280x640` có `SpriteRenderer`, thay `Sprite` ở Inspector bằng hình sàn thật 1280×640 hình thoi (gỗ, gạch…) mà không đụng code. User có hình tham khảo sàn (gỗ/gạch) thì cho vào `ReferenceImages/restaurant-floor-*.png`.
- **Lưới ô chỉ ở Build:** `BuildGrid_PH_10x10` (Tilemap, `Tile_BuildGrid` đã có) giữ nguyên, chỉ bật ở Build, đè lên mặt sàn liền; có thể giảm alpha 0,32 → 0,25 nếu rối. Không đụng chỗ này nếu ảnh chụp thấy đủ rõ.
- Không phá nội thất: Grid, ô (c,r), `GridMath.CellToWorld`, thứ tự vẽ món (≥ -5), tường (-5), ô xanh/đỏ và viền vàng của `PlaceController` không đổi.
- Test: `RestaurantWorldSceneTests` đang tìm `Floor`/`Tile_Floor*`: đổi sang kiểm `FloorSurface_PH_1280x640` phủ đúng khối 10×10 (cạnh trùng `GridMath.CellToWorld(0,0)`…`(10,10)`) và `Grid` còn khớp `GridMath`.

## 3. Câu hỏi cho user

1. Xong ở món chỉ bỏ chọn (A, đề xuất) hay có nháp + Huỷ (B)? (câu của [spec nút Xong](2026-12-04-build-done-design.md))
2. Mục thứ hai trong Menu ghi **"Nhân viên"** (chữ bạn dùng) hay **"Xếp nhân vật"** (như docs, nội dung đúng là popup xếp nhân vật vào quán)? Đề xuất: **"Xếp nhân vật"**, vì docs đã bỏ khái niệm nhân viên 2026-12-04.

## 4. Chỗ đụng

| File | Việc |
|---|---|
| `RestaurantSceneBuilder.cs` | `BuildFloor` → `FloorSurface` + hai mép; `BuildButton` → `MenuButton` + `MenuList_PH_300x312`; `BuildRow` 3 ô; `CastButton`/`UpgradeButton` chuyển vào danh sách Menu (hiện nằm trong `buildRow`, dòng ~640, ~711) |
| `PlaceController.cs`, `PlaceMode.cs`, `RestaurantCamera.cs` | gỡ giữ nội thất; Menu → `Enter()` |
| script mới nhỏ `RestaurantMenu` (hoặc trong `PlaceController`) | mở/đóng danh sách, ẩn lúc Build, gọi `CastPanel.Open`, `UpgradeTestPanel.Open` |
| `UiText.Furniture.cs`/`UiText.Restaurant.cs` | thêm khoá `restaurant.menu`, giữ `furniture.build`, `cast.button`, `restaurant.upgrade` |
| `PlaceControllerTests`, `RestaurantWorldSceneTests`, `LobbyPagesTests`, `FurnitureUiRig` | theo mục 2.3 và 2.4; `LobbyPagesTests` có dùng Cast, kiểm lại |
| `docs/design/screen-flow.md` (cột nút phải, hàng nút Xây dựng, Chế độ đặt), `game-design.md` (mục Nội thất, dòng 50 "popup Xếp nhân vật mở từ thanh Xây dựng") | sửa sau khi user duyệt |

## 5. Hình tạm

| Chỗ | Tên | Cỡ |
|---|---|---|
| Nút Menu | `MenuButton` (đổi từ `BuildButton`) | 110×110, `Image` tròn có sẵn |
| Danh sách | `MenuList_PH_300x312`, ba mục `MenuItem*_PH_300x96` | như tên |
| Sàn liền | `FloorSurface_PH_1280x640` | 1280×640 (10×5 đơn vị) |
| Mép sàn | `FloorEdgeLeft_PH`, `FloorEdgeRight_PH` | dày 22 px (0,17 đơn vị) |
| Hàng Build | `BuildRow_PH_660x110` | 660×110 |
