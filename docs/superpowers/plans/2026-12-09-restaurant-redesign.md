# Kế hoạch: Thiết kế lại quán (chất lượng theo mục nhỏ, nâng cấp, khách iconic + mini game, sàn mở rộng)

> **Đọc khi:** nhận việc này (chỉ sau khi user duyệt spec + ảnh mô phỏng và trả lời các câu "Cần user chốt" ở mục 15 của spec). **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-09-restaurant-redesign-design.md](../specs/2026-12-09-restaurant-redesign-design.md) · Ảnh mô phỏng: [specs/2026-12-09-restaurant-redesign-mockup.html](../specs/2026-12-09-restaurant-redesign-mockup.html)
> Kế hoạch không có bước commit: 📋 commit sau báo cáo cuối kênh.

## Trước khi bắt đầu (mọi phiên)
- Xin 👑 CEO khoá Unity (`use_worktree: false`, đường dẫn tuyệt đối). Không commit; báo 📋 và 🧭 khi xong.
- Lesson: `Grep "#ui" docs/lessons/lesson.md -A 4`, `#scene-prefab`, `#save` (nếu có), `#physics` khi đụng sàn. Luật code: [code-style.md](../../guides/code-style.md). Tên file thật tra bằng `Grep`, tên trong kế hoạch là tên theo spec.
- Dựng lại scene bằng `RestaurantSceneBuilder` trước khi chạy test; mọi task đụng `Restaurant.unity` làm **tuần tự**.
- **Chạy sau** các việc đang mở: spec UI nháp 2026-12-05 (nhóm A–D). **Nhóm E (ẩn chất lượng) của spec đó KHÔNG làm** (user chốt Q-B 2026-12-09).
- **Số liệu cân bằng** (độ bẩn, thân thiết, tần suất, sự cố, điểm/giá nội thất, giá món): lấy số trong spec làm khởi điểm trong config; sau khi 🔨 mô phỏng, báo **một bảng số** cho user duyệt (user chốt 2026-12-09), không tự chốt.
- Model: Phiên 1, 2 đụng tiền/save/AFK → Opus 5.5 high; Phiên 3–5 Sonnet 5.5 high ([agent-routing.md](../../studio/agent-routing.md)). Task độc lập chạy subagent song song được (đánh dấu ⫴).
- TDD: mỗi task bắt đầu bằng test đỏ. Số cân bằng đọc từ `RestaurantConfig`/ScriptableObject, **không viết cứng trong code**.

## Chia phiên 🔨
| Phiên | Task | Nội dung | Dừng khi |
|---|---|---|---|
| 1 | 1–2 | Nền móng chất lượng + bỏ "!" + AFK mới | EditMode xanh, mô phỏng đạt, chưa đụng scene |
| 2 | 3–4 | Nâng cấp mới, mở khoá theo cấp, độ bẩn, nội thất ≈14 món, sàn mở rộng (logic + dữ liệu) | EditMode xanh |
| 2b (đã làm, bị 2c thay) | 4b–4d | Đổi sàn sang hình bình hành (GridMath, sàn/tường, lưới Build, nội thất, camera, khu ngoài trời) | EditMode xanh, ảnh 4 tỉ lệ khớp mockup 3, 9 |
| 2c | 4e–4g | **Đổi sàn sang hình chữ nhật nghiêng** (GridMath, cổng/khu/tường, nội thất, camera, sân sau) | EditMode xanh, ảnh 4 tỉ lệ khớp mockup mục 0, 9 |
| 2d | 4h–4j | **Phòng bếp và sân sau NGOÀI sàn**: vùng (zone) trong `FurnitureLayout`, `AllowedZones`, ô cột âm, `N`/`D`, sân chữ L, camera hộp bao hợp | EditMode xanh, ảnh 16:9 khớp mockup mục 0 và 9 |
| 3 | 5–6 | UI: màn Chất lượng + nút Mua, Cửa hàng lọc, popup AFK, bỏ nút Thu AFK, sàn mở rộng (view), dựng scene | ảnh 4 tỉ lệ khớp mockup, test scene xanh |
| 4 | 7–8 | Khung iconic + thân thiết + khách sự kiện (logic + view) + mini game Lật hình | EditMode + PlayMode đường chính xanh; user thử trên máy |
| 5 | 9–10 | Nối cặp + Wordle + 3 khách + hồ sơ khách + dọn dẹp + báo cáo | tất cả test xanh, đo performance |
Phiên 2c, rồi 2d **đứng trước** mọi phiên làm hình/sàn (Task 6 sàn mở rộng dựng trên sàn mới). Dừng playtest user giữa Phiên 3 và 4 (user xem UI mới trên APK trước khi dựng mini game).

## Phiên 1. Nền móng
### Task 1. Mô hình chất lượng 9 mục (logic thuần, không scene)
- [x] Test đỏ `RestaurantQualityTests`: điểm chung = trung bình các mục áp dụng; Thời tiết xấu bị bỏ khỏi mẫu số khi nắng và vào lại khi mưa; sao = `floor(điểm/20)`; mục tĩnh = Σ điểm món đã đặt (trần 100); Chuyên cần ×100 theo luật 7 ngày; Phục vụ nhanh cửa sổ 20 khách (chưa có khách = 100); điểm tối thiểu 0, tối đa 100.
- [x] Test đỏ `QualityEffectTests`: nội suy từng đoạn tại 0/50/100 đúng bảng spec 4.3 cho khách đến, kiên nhẫn, bonus Coin, tỉ lệ thuốc EXP; điểm ngoài khoảng thì kẹp.
- [x] `RestaurantQuality` viết lại: `QualityCategory` (Attendance, FastService, Hygiene, Safety, Waiting, Drinks, Entertainment, BadWeather, Decor), `QualityScore`, `QualityEffect`; `FurnitureDefinition` thêm `Category` + `QualityPoints` (giữ `DecorPoints` cho Trang trí); `RestaurantConfig` thêm bảng tác dụng (3 mốc) và các hệ số; `Validate()` kiểm.
- [x] `RestaurantSimulation`/`RestaurantRunner`: hệ số khách đến và kiên nhẫn khách thường theo điểm chung; bonus Coin + thuốc EXP chơi thật. Test: quán điểm 0/50/100 → số khách tới trong 240 phút khớp ×1,4/×1,0/×0,7 (±dung sai).
- [x] `IncomeCalculator`: thêm hệ số khách đến theo điểm lúc thoát; test "AFK < chơi thật" vẫn đúng ở 0/50/100.
- [x] `PlayerSave`: `RecentServe` (20 số); test round-trip + Reset xoá. D-005 giữ.
### Task 2. Bỏ "!" và AFK mới
- [x] Test đỏ: không còn sinh sự cố, không còn UI/Alerts "!"; mọi test sự cố cũ xoá hoặc đổi thành "không có sự cố".
- [x] Gỡ `IncidentDirector`, `IncidentDefinition`, 3 `Incident_*.asset` (cất `_Old/` bằng Unity nếu đã có tham chiếu), chấm "!" trên trạm, phần tự xử lý của nhân vật trong quán, trường điểm 10 sự cố (giữ trong `PlayerSave` đánh `[Obsolete]`). Kiểm lại `RestaurantSceneTests`, `LobbyPagesTests`, `RestaurantViewTextTests`, `SmokeLoopTests`.
- [x] Test đỏ `AfkServiceTests`: thu = `lý thuyết × _afkFixedFactor`; không còn hệ số theo chất lượng; điểm chất lượng lúc thoát đã nằm trong lý thuyết; trần 12 giờ; vắng ≥5 phút trả "báo cáo" (giây, Coin, thuốc); **tự cộng ví**; lưu lỗi vẫn cộng và trả cờ "chưa lưu được"; thời gian âm = 0; giờ server.
- [x] `AfkService`/`RestaurantService`: bỏ bước "Thu" (không còn `Collect` do người bấm), thay `ApplyOfflineReport()` gọi lúc mở game; `RestaurantConfig` thêm `_afkFixedFactor` (khởi điểm 0,3 chờ user), bỏ `_afkFactorMin/_afkFactorMax`.
- [x] Khi xong: EditMode xanh, mô phỏng 240 phút × 4 seed ở ba mức chất lượng, ghi kết quả vào báo cáo.

## Phiên 2. Nâng cấp, mở khoá, độ bẩn, nội thất, sàn mở rộng (logic + dữ liệu)
### Task 3. Nâng cấp mới và mở khoá theo cấp
- [x] Test đỏ `UpgradeServiceTests`: nâng cấp 5 cấp có `RequiredPlayerLevel` Lv 2/6/10/14/18; ô trạm Lv 6/14; chưa đủ cấp thì `UpgradeBuyStatus.LevelTooLow`; chi phí Coin ≈ 300×2^(n−1) và Material ≈ 5n; mua đủ điều kiện trừ đúng.
- [x] `UpgradeEffect` thêm **cuối enum**: `CookSpeed`, `ServeSpeed`, `CashierSpeed`, `WaitingLine`, `MenuDishes` (giá trị số ghim); `UpgradeLevelDef` thêm `RequiredPlayerLevel`; `UpgradeCatalog` thêm 3 Tốc độ, Khu chờ, nới Thực đơn mở 3 món; `RestaurantProfile` áp: thời gian gốc × hệ số, `_maxWaitingLine`, danh sách món theo cấp.
- [x] 3 `DishDefinition` mới (Dồi sụn, Thịt chân giò luộc, Lòng luộc), giá/giây nấu ở config, tên bản địa hoá; hình `_PH`.
- [x] ⫴ Test mô phỏng: Tốc độ nấu cấp 5 giảm thời gian nấu theo hệ số và tăng điểm Phục vụ nhanh; Khu chờ cấp 5 làm khách bỏ về giảm.
### Task 4. Độ bẩn, nội thất ≈14 món, sàn mở rộng
- [x] Test đỏ `HygieneTests`: D khởi đầu 20; +1,5 mỗi khách rời bàn; +1 khi mưa nếu mục Thời tiết xấu < 50; giảm theo `Σ dọn/giây` (0,05/0,15/0,10); kẹp 0..100; điểm Vệ sinh = 100 − D; offline đứng yên; Reset xoá.
- [x] `HygieneModel` (logic thuần) + `PlayerSave.RestaurantDirt`; hook vào `RestaurantSimulation` (khách rời bàn) và đồng hồ tick.
- [x] `FurnitureCatalog`: ≈14 món theo bảng spec 4.2 (mỗi mục 2 món rẻ nhất; Trang trí giữ chậu cây + kệ), `RequiredPlayerLevel`, `Category`, `QualityPoints` 40/60, giá Coin ở config (user duyệt); mỗi món có `FurnitureDefinition` + prefab `_PH` (kích thước theo spec 6.2 của spec nội thất; xoay 0°/90°).
- [x] Test đỏ `FloorSizeTests`: `FurnitureLayout.SizeFor(level) = 8 + level/5` (Lv1–4 8, Lv5 9, Lv10 10, Lv20 12, Lv40 16); `CanPlace`/`Resolve` theo kích thước; nội thất ngoài vùng mới đưa về kho, không mất; bố cục mặc định 3 bàn nằm trong 8×8; bàn thứ 4+ chỉ đặt được khi sàn đủ.
- [x] `FurnitureLayout.Size` const → hàm theo cấp; `PlayerLevelService` phát sự kiện đổi cấp để mở sàn; kiểm bộ test cũ `FurnitureServiceTests`.
- [x] Dừng: EditMode xanh; chưa đụng scene (Task 6 dựng).

## Phiên 2b. Đổi sàn sang hình bình hành (user chốt 2026-12-09)
> Chỉ bắt đầu khi user duyệt ảnh mô phỏng bản 2 (Q-R) và chốt Q-N, Q-O, Q-P (hoặc chấp nhận đề xuất `Shear` 0,25, tường kiểu garden, ngoài trời garden). Spec mục 5.5. Cần khoá Unity; chạm `Restaurant.unity` qua `RestaurantSceneBuilder`, tuần tự. Lesson: `#scene-prefab`, `#physics`, `#ui`.
### Task 4b. `GridMath` bình hành (logic)
- [x] Viết lại `GridMathTests` đỏ trước: `CellToWorld(c,r) = (c·W − r·Shear, −r·H)`; `WorldToCell` là nghịch đảo (round-trip nhiều ô, ô lẻ); `DepthKey` tăng theo `r` rồi `c`; `FloorBounds` đúng `Size·(W+Shear) × Size·H` với Size 8..16; `Shear` đọc từ một hằng/config duy nhất.
- [x] Sửa `GridMath` (thêm `Shear`), `RestaurantSpots` (spot, đường đi), `FurnitureLayout` phần dùng toạ độ thế giới nếu có; bộ test `RestaurantSpotsWanderTests`, `FurnitureUiRig`.
- [x] Chạy `RestaurantSimulation`: kết quả không đổi (logic không phụ thuộc hình học).
### Task 4c. Vẽ sàn, tường, lưới Build, nội thất
- [x] Test đỏ `RestaurantWorldSceneTests` (17 chỗ dùng `GridMath`): `FloorSurface_PH` là bình hành phủ đúng `Size×Size`; hai mép trước; tường sau dọc cạnh trên, tường trái dọc cạnh trái; cửa trên tường trái; không còn Tilemap isometric.
- [x] `RestaurantSceneBuilder.BuildFloor/BuildWalls`: dùng `IsoShapes.Face` với trục `(W,0)` và `(−Shear,−H)`; bỏ `Grid` Isometric + Tilemap `BuildGrid_PH_10x10`; lưới Build = các ô `IsoShapes.Face` (đặt tên `BuildCell_PH`, tối đa 16×16) hiện/ẩn theo Build; đo performance, nếu >ngưỡng thì gom một mesh.
- [x] `FurnitureWorldView`: hộp tạm = mặt trên + mặt trước chữ nhật + mặt bên trái; sắp thứ tự theo `DepthKey`; xoay 90° đổi dấu chân (mỗi món chừa chỗ gắn hai hình 3/4 ngang/dọc, bản tạm vẫn là hộp). `PlaceController` chọn ô bằng `WorldToCell` mới; test con trỏ giả kéo, xoay, nhấc cất.
- [x] Cất hình/prefab cũ của sàn thoi vào `_Old/` bằng Unity (luật designer 2026-11-21).
### Task 4d. Camera, khu ngoài trời, ảnh
- [x] Test `RestaurantCameraSizeTests` 4 tỉ lệ: `_floorFitWidth`/cỡ camera theo `FloorBounds` mới (rộng ≈2,5× cao); sàn 8×8, 12×12, 16×16 đều vừa khung; zoom/kéo giữ.
- [x] Khu ngoài trời `_PH` (nền, cây, hàng rào, luống vườn; không bo góc; tên `<Tên>_PH_<w>x<h>`); HUD và cột nút giữ vị trí (không đè Alerts, Menu).
- [ ] Dựng lại scene; chụp 4 tỉ lệ Lobby và Build so mockup 3 và 9; user xem trước khi sang Phiên 3. (đã dựng + chụp; chờ user xem)

## Phiên 2c. Đổi sàn sang hình chữ nhật nghiêng (thay Phiên 2b; user 2026-12-09)
> Thay sàn bình hành của Phiên 2b ([D-017](../../decisions/decisions.md), cần bản sửa ở spec Phụ lục B). Chỉ bắt đầu khi user duyệt ảnh mô phỏng mục 0 (bố cục các khu) và chốt Q-S, Q-T, Q-U, Q-V (hoặc chấp nhận đề xuất) và 👑 CEO cấp khoá Unity. Spec mục 5.6. Chạm `Restaurant.unity` qua `RestaurantSceneBuilder`, tuần tự. Lesson: `#scene-prefab`, `#physics`, `#ui`. Nhỏ hơn Phiên 2b vì mọi thứ đã đi qua `GridMath.CAxis/RAxis`.
### Task 4e. `GridMath` chữ nhật nghiêng (logic)
- [x] Viết lại `GridMathTests` đỏ trước: `CellToWorld(c,r) = (c − 0,26·r, −0,153·c − 0,585·r)`; `WorldToCell` là nghịch đảo (round-trip nhiều ô, ô lẻ, kích thước 8..16); `DepthKey = r + 0,262·c` (hàng sau nhỏ hơn, cùng hàng cột phải lớn hơn); `FloorBoundsFor(N)` rộng `1,26N`, cao `0,735N`; các hằng `TiltY`, `RowShearX`, `RowDropY` chỉ định nghĩa ở `GridMath`.
- [x] Sửa `GridMath` (bỏ `Shear`, `MaxSide`), `RestaurantSpots`, `RestaurantView.DepthOrder`, `FurnitureWorldView`/`PlaceController` nếu còn giả định dùng `Shear` hoặc `CellHeight`; bộ test `RestaurantSpotsWanderTests`, `FurnitureUiRig`.
- [x] Chạy `RestaurantSimulation`: kết quả không đổi (logic không phụ thuộc hình học).
### Task 4f. Bố cục mặc định, lối vào, cổng/cửa hông, tường
- [x] Test đỏ `FurnitureLayoutTests`/`FurnitureServiceTests`: lối vào `c ∈ [3,5), r ∈ [0,2)` và ô trước cửa bếp `c = 3, r ∈ [2,4)` bị cấm (`CanPlace` sai, `Resolve` dời); **phòng bếp `c ∈ [0,3), r ∈ [0,6)` chỉ nhận bếp/nội thất nấu** (bàn, trang trí bị từ chối; bếp ngoài phòng bị từ chối; đồ sai vùng về ô đúng vùng gần nhất, không mất); bố cục mặc định (bếp `(0,1)` xoay 90°, thu ngân `(5,0)`, 3 bàn `(4,3) (6,3) (4,5)`) hợp lệ trong 8×8, không chồng nhau, không chồng lối vào; bàn 4+ rơi sân sau (`r ≥ 6` hoặc `c ≥ 6`) khi `Resolve`; save cũ có đồ ở lối vào thì về ô trống gần nhất, không mất.
- [x] Test đỏ `RestaurantWorldSceneTests`: `FloorSurface_PH` phủ đúng `Size×Size` theo hai trục mới; tường sau dọc `r = 0` có khoảng hở cổng `c ∈ [3,5)`; tường trái dọc `c = 0` có cửa hông `r ∈ [6,8)`; **phòng bếp có `KitchenFloor_PH`, tường ngăn thấp phải (`c = 3`, hở cửa `r ∈ [2,4)`) và dưới (`r = 6`)**; hàng rào chỉ có trụ, không thanh ngang; không có tường dưới/phải; khách xuất hiện phía trên cổng và đi qua cổng.
- [x] `RestaurantSceneBuilder.BuildFloor/BuildWalls`: tường thẳng đứng dọc hai cạnh, gờ tường, `Gate_PH`, `SideDoor_PH` (ván + chuông), phòng bếp (`KitchenFloor_PH`, `WallKitchenRight`/`WallKitchenBottom` thấp ≈45% tường ngoài, `KitchenDoor_PH`), hàng rào hai bên **chỉ trụ**; hình sàn bình hành cũ cất `_Old/` bằng Unity.
- [x] `FurnitureWorldView`: hộp tạm có hai mặt nhìn thấy (hướng `+r` và `+c`); xoay 90° đổi dấu chân và mặt; `RestaurantSpots`: spot nấu phía `+c` của bếp (trong phòng), ô bưng sát cửa, thu ngân, điểm xuất hiện/đường vào cổng, **điểm trung gian qua cửa bếp `(3,3)` cho mọi đường bếp ↔ bàn/thu ngân** (test: đường nhân vật không cắt tường ngăn); Build grid tô ô phòng bếp màu khác.
### Task 4g. Camera, sân sau, ảnh
- [x] Test `RestaurantCameraSizeTests` 4 tỉ lệ: sàn 8×8, 12×12, 16×16 vừa khung; lề trên đủ thấy hàng chờ trước cổng; kéo/zoom giữ.
- [x] Sân sau `_PH` (nền cỏ, luống, cây; không bo góc); HUD và cột nút giữ vị trí (không đè Alerts, Menu).
- [~] Dựng lại scene; chụp 4 tỉ lệ Lobby và Build so mockup mục 0 và 9; user xem trước khi sang Phiên 3 (user chốt: phải xong hết phần quán mới build APK). (🔨 Phiên 2c: chỉ chụp 16:9 theo luật user 2026-12-09; chờ user xem)
> Phiên 2b (bình hành) đã làm; Phiên 2c thay hình học, không làm lại các phần không phụ thuộc hình học.

## Phiên 2d. Phòng bếp và sân sau ngoài khung sàn (user 2026-12-09, sau khi xem Phiên 2c)
> Sửa kiến trúc của Phiên 2c: bếp **không còn nằm trong sàn** (nhô ra trái, cột âm); sân sau thành khu đặt đồ **ngoài** sàn (chữ L dưới + phải, sâu `D`). Spec mục 5.6, 5.6.1 (bảng vùng, bất biến tăng trưởng, bảng tác động Phiên 2d). Chỉ bắt đầu khi user duyệt ảnh mô phỏng mục 0, 9 và chốt Q-X, Q-Y, Q-Z (hoặc chấp nhận đề xuất), và 👑 CEO cấp khoá Unity. Chạm `Restaurant.unity` qua `RestaurantSceneBuilder`, tuần tự. Lesson: `#scene-prefab`, `#ui`, `#physics`.
### Task 4h. Vùng đặt đồ (logic thuần, TDD)
- [x] Test đỏ trước: `ZoneOf(c, r, N, D)` cho ô trong Main, Kitchen (cột −3..−1, r 0..5), YardBottom, YardRight, Entrance (gồm ô trước cửa bếp `(0,[2,4))`), ngoài vùng; `CanPlace` đúng `AllowedZones` (bếp chỉ Kitchen; bàn/trang trí Main+Yard; thu ngân Main); chấp nhận `c < 0`; dấu chân không vượt mép vùng.
- [x] Bất biến tăng trưởng: với mọi cấp 1..40, bố cục hợp lệ ở cấp L vẫn hợp lệ ở cấp L+1 (`N`, `D` chỉ tăng); đồ ngoài trời trong ô vừa thành sàn chính vẫn hợp lệ.
- [x] Sửa `FurnitureLayout` (bỏ `Size`, `KitchenCols/Rows` trong sàn; thêm `Zone`, `ZoneOf`, `(N, D)`), `FurnitureCatalog.AllowedZones`, `RestaurantConfig.YardDepthForLevel(Lv) = 2 + ⌊Lv/10⌋`, `Resolve` (đồ sai vùng dời ra ô gần nhất đúng vùng, không mất), bố cục mặc định (bếp `(−3,1)` xoay 90°, 3 bàn hợp lệ). Test load save cũ (bếp trong sàn 3×6) → `Resolve` dời đúng. _(Phiên 2d: `Size` giữ 10, `MainSizeForLevel`/`YardDepthForLevel` là hàm thuần có test; N tăng theo cấp nối ở Task 6; `AllowedIn` theo `Kind`, không theo dữ liệu.)_
- [x] `GridMath.RestaurantBoundsFor(N, D)` + test (8×8 D=2 ≈ 14,6 × 7,8; ô âm round-trip).
### Task 4i. Vẽ phòng bếp ngoài, sân chữ L, Build grid, spot
- [x] `RestaurantSceneBuilder`: `KitchenFloor_PH` cột âm, tường trái `c = −3`, tường dưới thấp, tường sau kéo qua bếp, tường trái sàn chính thấp đoạn `r ∈ [0,6)` hở cửa `r ∈ [2,4)`, `KitchenDoor_PH`; sân chữ L `Yard_PH`, hàng rào chỉ trụ ở mép ngoài (không thanh ngang, không bo góc); cất `_Old/` phần tường bếp trong sàn của 2c.
- [x] Build grid vẽ ô theo vùng (màu khác); `PlaceController` chọn ô qua `ZoneOf`, `WorldToCell` cho ô âm; ngoài mọi vùng không đặt được; kiểm số ô ở N=16, D=6 (≈310) không giật, nếu giật thì gộp ô.
- [x] `RestaurantSpots`: điểm cửa bếp `(0,3)`, điểm nấu/bưng ở cột âm, điểm sân; `RestaurantSpotsWanderTests`.
### Task 4j. Camera, ảnh
- [x] `RestaurantCameraSizeTests`: 8×8 D=2 và 16×16 D=6 đều vừa khung; lề trên cho hàng chờ; kéo/zoom giữ.
- [x] Dựng lại scene; chụp 16:9 Lobby và Build so mockup mục 0 và 9; user xem trước khi sang Phiên 3.

## Phiên 3. Giao diện chất lượng
> Chỉ bắt đầu khi user đã duyệt các ảnh mô phỏng 1, 2, 8, 9 (bản 2) và Phiên 2c đã xong.
### Task 5. Màn Chất lượng, Cửa hàng lọc, popup AFK
- [x] Test đỏ: bấm thẻ sao mở màn 9 hàng (đúng tên, điểm, thanh); hàng Thời tiết xấu mờ khi nắng; nút Mua mở Build + Cửa hàng đã lọc theo mục (chip "Mục: …", bỏ chip thì thấy hết); món chưa đủ cấp mờ + "Cần Lv X"; hàng Phục vụ nhanh có nút → Nâng cấp; hàng Chuyên cần không có nút.
- [x] Test đỏ: mở game sau vắng ≥5 phút hiện popup báo cáo đúng số, đã cộng ví, bấm OK đóng; nút "Thu AFK" không còn; vắng <5 phút không hiện.
- [x] `RestaurantSceneBuilder`/`RestaurantHud`/`UiText.Restaurant`: dựng màn Chất lượng (hình tạm không bo góc, `_PH`), chip lọc ở `ShopPanel`, popup báo cáo AFK, bỏ `AfkCollect`; khoá chữ mới vi/en.
- [x] Dựng lại scene; chụp 4 tỉ lệ so mockup 1, 2, 8. _(Phiên 3: chụp 16:9 trong shots/redesign-*.png; các tỉ lệ khác chưa chụp.)_
### Task 6. Sàn mở rộng (view) + vệt bẩn + robot cảnh (dựng trên sàn chữ nhật nghiêng của Phiên 2c)
- [x] Test `RestaurantWorldSceneTests`: sàn chữ nhật nghiêng dựng theo kích thước cấp (thêm hàng phía dưới, cột bên phải = sân sau mở rộng); ô chưa mở có lớp mờ + nhãn "Lv X"; camera `_floorFitWidth` vừa sàn lớn nhất; Build vẫn đặt đúng vùng đã mở.
- [x] `RestaurantSceneBuilder.BuildFloor`: sàn co giãn/ghép theo kích thước (ghi cách chọn trong báo cáo), `FloorExpand_PH` mờ; vệt bẩn `Dirt_PH_64x32` ×3 hiện theo D (>40/60/80); robot hút bụi đi lại (object `_PH`, không tương tác).
- [x] Đo performance theo [performance.md](../../studio/performance.md) (sàn 16×16 giả lập).
- [ ] Dừng playtest user trên APK trước khi sang Phiên 4.

## Phiên 4. Iconic, thân thiết, sự kiện, mini game đầu
> Chỉ bắt đầu khi user duyệt mockup 3–7.
### Task 7. Khung khách iconic + thân thiết + sự kiện
- [x] Test đỏ `IconicDirectorTests`: sinh iconic chỉ khi sau khi ngồi còn ≥1 bàn trống; xác suất/khoảng cách theo config (đồng hồ giả `IClock`); không sinh khi rời quán/ra nền/vào trận; đếm ngược 5 phút tạm dừng và chạy đúng; hết hạn → khách đi, trừ thân thiết.
- [x] Test đỏ `AffinityTests`: 5 mức theo điểm; thắng +, thua −; không tụt dưới ngưỡng mức đã đạt; mở đoạn cốt truyện đúng mức; thưởng nhân hệ số mức; Reset xoá; round-trip save.
- [x] Test đỏ `EventGuestTests`: 3 loại, lựa chọn miễn phí mở khi mục ≥ ngưỡng; hết giờ chọn mặc định; hiệu ứng tạm (×0,8 kiên nhẫn, ×1,25 khách) hết sau 3 phút; tối đa 1 sự kiện; không có thân thiết.
- [x] `CustomerDefinition` thêm loại Iconic (`IconicCustomerDefinition`: tên, mini game id, 4 đoạn cốt truyện vi/en, thưởng, quà mức); `EventDefinition`; `IconicDirector`, `EventDirector`, `AffinityService`; `PlayerSave.Affinity`; D-005.
- [x] View: huy hiệu `IconicBadge_PH_48x48`, vòng đếm, bong bóng "Giúp", dòng Alerts "Khách quen đang đợi", popup sự kiện; Menu quán thêm "Khách quen" (hồ sơ).
### Task 8. Mini game khung + Lật hình
- [x] Test đỏ `MemoryGameTests` (logic thuần, thẻ là id hình món, không chữ): 6 cặp 4×3; ghép đúng giữ, sai úp lại; thắng khi đủ cặp trong lượt; thua khi hết lượt/hết giờ; lượt/giờ cộng theo mức thân thiết; xáo theo seed.
- [x] `IMiniGame` (trạng thái `Running/Win/Lose`, `Tick`, `Tap`), `MiniGameSession` (thời gian, thoát = thua, ra nền = tạm dừng), `MiniGameResult` → thưởng/thân thiết; popup giới thiệu/kết quả (mockup 4); màn Lật hình (`Card_PH_96x96`).
- [x] Dựng scene, PlayMode đường chính: khách iconic Cô Mai → giúp → thắng → quà + thân thiết; thua → khách đi.
- [ ] Dừng: user thử trên máy.

## Phiên 5. Hai mini game còn lại, khách, dọn dẹp
### Task 9. Nối cặp + Wordle
- [x] ⫴ Test đỏ `ConnectGameTests`: nối hợp lệ ≤3 đoạn gấp khúc (đường qua ô trống ngoài rìa); thắng khi xoá hết; không còn nước đi thì xáo (tối đa 2 lần) rồi thua; giờ cộng theo mức.
- [x] ⫴ Test đỏ `WordleTests`: chấm màu đúng (xanh/vàng/xám, chữ lặp xử lý đúng); 6 lượt; chỉ chấp nhận từ trong bộ từ hợp lệ; thắng/thua; đáp án không lặp lượt gần nhất; từ điển lấy từ ScriptableObject/TextAsset.
- [~] Bộ từ (30 đáp án xong; bộ từ hợp lệ chờ user duyệt nguồn + giấy phép): 30 đáp án (spec mục 9) + bộ từ hợp lệ; **nêu nguồn + giấy phép cho user duyệt trước khi thêm file** (Q-I, user đã duyệt 30 đáp án; còn duyệt nguồn + giấy phép bộ từ hợp lệ).
- [x] Màn hình hai trò (mockup 5); Nối cặp và Lật hình dùng `Image` hình món `_PH` (không `Text`, user chốt 2026-12-09); độ khó theo thân thiết.
### Task 10. 3 khách iconic, hồ sơ khách, dọn dẹp, tài liệu
- [x] Dữ liệu 3 khách (Cô Mai, Chú Tư, Thầy Khoa) (4 đoạn song ngữ, NHÁP chờ user duyệt) theo Phụ lục A sau khi user duyệt (Q-L), 3 đoạn cốt truyện mỗi khách (đoạn 4 nếu kịp); 3 sự kiện mẫu với lời thoại.
- [x] Màn Hồ sơ khách (mockup 6): lưới 3 khách, mức, thanh, đoạn cốt truyện khoá/mở.
- [x] Dọn: xoá phần sự cố đã `[Obsolete]` nếu an toàn, kiểm `_Old/` không bị scene trỏ tới; EditMode toàn bộ + PlayMode đường chính xanh; đo dung lượng/hiệu năng theo performance.md.
- [x] Cập nhật `game-design.md` (bỏ nhãn NHÁP, ghi "đã làm"), `screen-flow.md`, `roadmap.md`, ghi lesson nếu sai; báo cáo cuối kênh liệt kê chỗ tạm mới (hình `_PH`, số khởi điểm).

## Phiên 5c. Màn Cốt truyện
- [x] Ô Cốt truyện mở; hub (Battle lớn + Characters/Regulars/Events), trang rỗng, trang Khách quen 3 cột × 4 đoạn (Xem/Xem lại, Mới, "???" + "Mở ở <mức>"); Hồ sơ khách giữ nguyên, thêm nhãn Mới.
- [x] Popup "Cốt truyện mới!" mọi mức (xếp sau popup Kết quả); Huỷ giữ Mới + chấm đỏ + 1 dòng Alerts; "đã xem" = phát hết hoặc Skip, lưu bitmask `AffinityEntry.StorySeen` (D-005, save cũ đọc được).
- [x] EditMode 1886 + PlayMode 87 xanh; ảnh 16:9 `D:/bdp_BunDauPeo/shots/p5c-*.png`. Chưa kiểm 4:3, 16:10.

## Phiên 5d. Hiệu năng quán (web) + quà nội thất mức 4
- [x] Đo: Editor Play qua `unity command script eval` (`UnityStats`): Lv20 12×12 **~420 batch**, hầu hết là ~285 SpriteRenderer ô sàn/cỏ + tường (URP 2D không gộp sprite, mỗi cái một draw call). Cách rẻ nhất: `RestaurantFloorView` gộp ô sàn/cỏ/tường cùng ảnh và cùng thứ tự vẽ thành mesh (`FloorBatch_*`); SpriteRenderer giữ nguyên, chỉ tắt renderer. Sau: Lv20 **~104**, 10×10 118, 16×16 128 (draw call). Trụ rào (48+) và đồ sân đổi thứ tự theo chân người nên chưa gộp.
- [x] GC: mọi `Update` của script dự án 0 B/lần gọi (`PerfRestaurantTests`); ~800 B/khung còn lại là nền Editor + test runner (cảnh rỗng 822 B), build thật chưa đo.
- [x] Quà nội thất mức 4 (3 món `Furniture_gift_*`, không bán, MaxOwned 1, vào Kho khi mở đoạn 4 hoặc nhận bù khi nạp save cũ ở mức 4, `GiftGranted` chống nhận hai lần, popup nêu quà). Số điểm Trang trí 8 TẠM.

## Phiên 6 (🔨, 2026-12-10): sàn 15×10 từ Lv15 (D-020, PA1)
- [x] `FurnitureLayout`: `MainSizeForLevel` (cột: Lv<15 vuông, từ Lv15 = 15), `MainRowsForLevel` (hàng: 10 từ Lv15); `ZoneOf/CanPlace/TryRotate/TryFirstFree(Near)/Resolve` thêm tham số cuối `rows = 0` (0 = vuông, chữ ký cũ chạy nguyên); `FurnitureService.MainRows`; `GridMath.RestaurantBoundsFor(n, d, rows = 0)`; `RestaurantSpots.Rebuild(..., rows)`; `RestaurantCamera.HomeFor/DefaultSize(..., floorRows)`; `RestaurantFloorView.Apply(n, d, rows)` (ô, tường sau theo cột, tường trái theo hàng, trụ rào, đồ sân theo `FloorPart.AlongRows`); `PlaceMode`, `VacuumRobotView`, `FurnitureWorldView`.
- [x] Test: `FloorForLevel`, `ZoneOf` chữ nhật, đồ ở sân phải Lv14 giữ nguyên sau Lv15, bất biến tăng trưởng 1..40 theo cả hàng, `GridMath`, `CellKind`, camera 16:9 vừa 15×10 (sân 3 và 4), `RestaurantSpots` 234 ô.
- [x] Dựng lại scene Restaurant (đồ sân gắn cờ `AlongRows`), ảnh Lv14/15/20 (`shots/p7-*.png`), batch 15×10: 10 mesh `FloorBatch_*`. EditMode 1937/1937, PlayMode 88 xanh/0 đỏ/11 bỏ qua.

