# Spec: Điểm dừng của bản demo (sàn 10×15, 10 màn mỗi chương + cốt truyện màn, chững ở cấp 20)

> **Trạng thái:** nháp chờ user duyệt (🎨 viết 2026-12-10 theo giao việc của 🧭 Nội dung game #1). Chưa giao 🔨, không đụng code, không commit.
> **Nguồn:** [D-020](../../decisions/decisions.md) (điểm dừng, chững, đổi quán, cốt truyện), [D-019](../../decisions/decisions.md), mục "Bản demo itch.io" trong [vision.md](../../vision/vision.md).
> **Ảnh mô phỏng:** [2026-12-10-demo-stop-mockup.html](2026-12-10-demo-stop-mockup.html) (A sàn, B1/B2 cốt truyện màn, C chững). Chỉ 16:9. Hình tạm `_PH`, không bo góc. User duyệt ảnh trước khi 🔨 làm UI.
> **Spec liên quan:** [thiết kế lại quán](2026-12-09-restaurant-redesign-design.md) (5.2, 5.3, 5.6.1, 8.1); [âm thanh + FX](2026-12-10-audio-fx-design.md); [danh sách hình thật](2026-12-10-art-replacement-list-design.md).

## 0. Tóm tắt các điểm user cần quyết
1. ✅ **Sàn 10×15: user chốt phương án 1** (2026-12-10): sàn chính chữ nhật `Cols × Rows`, Lv15 = 15 cột × 10 hàng; **cổng giữ nguyên** `c ∈ [3,5)`; bếp/tường trái không đổi. Chi tiết mục 1.
2. **Demo = 2 chương × 10 màn đánh = 20 màn, 20 đoạn truyện tạm** (user chốt 2026-12-10, qua 🧭). 20 đoạn là **dữ liệu tạm, sẽ thay hoàn toàn sau** (D-020).
3. ✅ **Cốt truyện màn**: mở khi thắng màn lần đầu, popup Xem/Huỷ, lưu "đã xem" ở `PlayerSave` (user chốt theo đề xuất). 20 câu tạm: [nháp 20 đoạn](2026-12-10-battle-story-lines-draft.md), chờ user duyệt chữ.
4. **Chững cấp 20**: phần lớn đã có sẵn trong code (mục 3); chỉ cần ghi rõ chữ hiển thị.
Câu hỏi đầy đủ và thứ tự 🔨 ở mục 5, 6.

## 1. Quán: sàn 10×15 từ cấp 15
### 1.1 Hiện trạng (đọc từ code, 🔨 xác nhận khi làm)
- Sàn chính hiện theo cấp: `FurnitureLayout.MainSizeForLevel(level) = min(16, 8 + ⌊level/5⌋)` (Lv1–4 8×8, Lv5–9 9×9, Lv10–14 10×10, Lv15–19 11×11, Lv20–24 12×12), sân sâu `YardDepthForLevel = 2 + ⌊level/10⌋` (Lv10–19: 3, Lv20: 4). Spec thiết kế lại quán 5.2/5.3.
- Đã khớp D-020 tới Lv14 ("từ 10×10"). Chỗ lệch: D-020 muốn **Lv15 = 10×15** (150 ô), công thức hiện cho 11×11 (121 ô); Lv20 hiện cho 12×12 (144 ô).
- Mọi nơi dùng **một số n** cho cả cột và hàng: `ZoneOf(c, r, n, d)`, `CanPlace/TryRotate/TryFirstFree(Near)/Resolve/DefaultSlot`, `FurnitureService.MainSize` (6 chỗ gọi), `GridMath.RestaurantBoundsFor(n, d)`, `RestaurantCamera.HomeFor/DefaultSize(floorSize, yardDepth)`, `RestaurantFloorView.Apply(n, d)` (ô sàn, sân, `FloorBatch`), `RestaurantSpots.Rebuild(layout, n, d)`, `PlaceMode` (`InsideFloor`, `edge = n + d`), `VacuumRobotView` (`MainSize`).
### 1.2 Va chạm và 3 phương án (🎨 **không tự chọn**; user chọn)
| | Phương án | Cách làm | Hợp D-020 | Công sửa |
|---|---|---|---|---|
| **1 (đề xuất)** | Sàn chính **chữ nhật** `Cols × Rows` | Lv1–14 như cũ (`Cols = Rows = N`); **từ Lv15: `Cols = 15`, `Rows = 10`** (và giữ tới Lv20+) | **Đúng nguyên văn** | trung bình: thay `n` bằng `(cols, rows)` ở các chỗ liệt kê mục 1.3 |
| 2 | Mở hai bước | Lv15: 10×12 → Lv20: 10×15 (nhịp 5 cấp, thưởng mở rộng thứ hai ở cấp tối đa) | Lệch (đạt 10×15 ở Lv20, không phải Lv15); số 12 là đề xuất | như phương án 1 + một mốc |
| 3 | Giữ vuông | Lv15: 11×11, Lv20: 12×12 | **Trái D-020** (nêu để so sánh) | không sửa code |
Số ô: PA1 150 ô ở Lv15 (to hơn 11×11 = 121 ô một chút, và bằng cỡ 12×12 = 144 ô của Lv20 cũ).
### 1.3 Phương án 1: cái gì phải sửa (chưa đo công; ước ≈ 1 phiên Sonnet high)
| Hạng mục | Thay đổi |
|---|---|
| Hình học khu | `ZoneOf(c, r, cols, rows, d)`: `Main` = `c ∈ [0,cols), r ∈ [0,rows)`; `YardBottom` = `r ∈ [rows, rows+d), c ∈ [0, cols+d)`; `YardRight` = `c ∈ [cols, cols+d), r ∈ [0, rows)`; `Kitchen`, `Entrance` **không đổi** (bếp nằm ở cột âm, cổng `c ∈ [3,5)`, cửa hông `r ∈ [7,9)` đều ở mép trái/trên nên không phụ thuộc `cols`) |
| `FurnitureLayout` / `FurnitureService` | `MainSizeForLevel` → `FloorForLevel(level)` trả `(Cols, Rows)`; `MainSize` → `Floor`; giữ overload `(n, d)` cũ = `(n, n, d)` để test cũ chạy; `CanPlace/TryRotate/TryFirstFree(Near)/Resolve/DefaultSlot` nhận `(cols, rows, d)` |
| Bất biến tăng trưởng | `Cols`, `Rows`, `D` chỉ tăng theo cấp ⇒ đồ đã đặt luôn hợp lệ (kể cả lúc nhảy Lv14→15: ô sân phải cũ `c ∈ [10,13)` thành sàn chính, bàn/trang trí cho phép cả hai vùng). Test mọi cấp 1..40 |
| `GridMath` | `RestaurantBoundsFor(cols, rows, d)`; `RestaurantBounds` hằng; `GridMathTests` thêm hộp chữ nhật |
| `RestaurantFloorView` | `N` → `Cols, Rows`; vòng dựng ô sàn/sân và `RebuildBatches` (`FloorBatch`; số ô vài trăm, dưới giới hạn mesh); lớp **mờ báo trước** ("Lv X") đổi từ "1 hàng + 1 cột" sang "5 cột bên phải" ở Lv10–14 (ảnh A khung 1) |
| Tường (`RestaurantSceneBuilder.BuildWalls`) | tường sau dài theo `Cols` (thêm đoạn `WallBackSeg_PH`; dạng ghép 🔨 xác nhận); tường trái theo `Rows` (**không đổi** vì hàng vẫn 10); phòng bếp, cổng, cửa hông giữ chỗ cũ |
| `RestaurantSpots`, `VacuumRobotView` | `Rebuild(layout, cols, rows, d)`; điểm đi/bàn/hàng chờ/robot theo hình chữ nhật |
| `PlaceMode` / `PlaceController` | `InsideFloor`, `edge` theo `cols+d`/`rows+d`; lưới Build tô ô 150 + sân |
| Camera | `HomeFor/DefaultSize(cols, rows, d)`; so sánh `_floorN` thành so sánh cả `(cols, rows, d)` |
| Cổng và đồ gắn | **đề xuất giữ cổng `c ∈ [3,5)` và thu ngân** (không đụng đồ đã đặt, không dời đường khách); cổng lệch trái trên tường sau dài 15 ô, **chấp nhận** (đã chấp nhận ở 5.6 cho sàn lớn). Bàn mới `DefaultSlot`: ưu tiên ô sàn chính gần quầy, nên các cột mới sẽ đầy dần |
| Hình | không cần hình mới (sàn lát lặp, tường thêm đoạn); khi thay hình thật, thêm đoạn tường sau vào danh sách ([art spec](2026-12-10-art-replacement-list-design.md)) |
| Save | **không đổi định dạng** (vị trí `(c, r, rot)`); `Cols/Rows` tính từ cấp, không lưu |
| Test phải đổi | `FurnitureLayoutTests`, `FurnitureServiceTests`, `GridMathTests`, `PlaceControllerTests`, `RestaurantSpotsWanderTests`, `RestaurantCameraSizeTests` (chỉ 16:9 theo luật user 2026-12-09), `RestaurantWorldSceneTests`, `LobbySceneTests`, `FurnitureUiRig`, thêm `FloorForLevelTests` |
### 1.4 Camera (tính từ công thức hộp bao ở khung 16:9, **chưa đo trong Unity**)
| Mốc | Hộp bao rộng × cao (đơn vị ô) | Tỉ lệ cỡ hiển thị so với Lv10 |
|---|---|---|
| Lv10–14: 10×10, D=3 | 19,4 × 10,0 | 1,00 |
| Lv15 PA1: 10×15, D=3 | 24,4 × 10,8 | ≈ 0,93 |
| Lv15 PA3: 11×11, D=3 | 20,6 × 10,8 | ≈ 0,93 |
| Lv20 PA1: 10×15, D=4 | 25,6 × 11,6 | ≈ 0,87 |
| Lv20 PA3: 12×12, D=4 | 23,2 × 12,3 | ≈ 0,82 |
Ở 16:9 chiều **cao** là giới hạn nên PA1 không làm quán nhỏ hơn PA3 ở Lv15 và nhỉnh hơn ở Lv20. Kéo/zoom giữ nguyên, mặc định vẫn thu cả sàn.

## 2. Trận: mỗi chương 10 màn đánh + cốt truyện màn
> **Trạng thái đợt 3 (🔨, 2026-12-10):** dữ liệu 20 màn + 2 chương + boss `Enemy_RatChief` (3 loại quái cũ + boss mới, số tạm) đã vào `ProjectSetup`; mô phỏng cân bằng ở `Tests/BalanceSimulationTests` (Explicit, ra `shots/balance-demo.txt`); `GameData.json` chờ xuất (cần duyệt lệnh `unity run`), **chưa deploy server**. Cốt truyện màn (2.3) thuộc đợt 4.

### 2.1 Hiện trạng
3 chương (`ch0_1..ch0_3`), 7 màn: `st_1_story1`, `st_1_1`, `st_1_2` | `st_1_story2`, `st_1_3`, `st_1_4` | `st_1_5` (boss `Enemy_RatKing`). 4 loại quái (`Fly`, `Rat`, `Roach`, `RatKing`). Dữ liệu sinh từ bảng `StageTable`/`ChapterTable` trong `Editor/ProjectSetup.cs`; server đọc `ServerModule/BunDauPeoServer/GameData.json` (xuất bởi `ServerDataExport`); tiến trình = `ClearedStages` (server giữ, Protected). Màn Story: `StageKind.Story`, `CompleteStoryAsync`, `StoryPlaceholderPopup`. Trong assets mission không thấy tham chiếu id màn (🔨 grep lại `MissionCatalog` và test).
### 2.2 Cấu trúc đề xuất
- **Chương**: **2 chương** (user chốt), giữ id `ch0_1`, `ch0_2` và tên đã có ("Tỉnh dậy ở Threat City", "Kho mắm có khách lạ"); bỏ `ch0_3` ("Thủ lĩnh giáp xác") khỏi demo. Mỗi chương **10 màn đánh** (tổng **20 màn**), id `st_<chương>_<màn>` (`st_1_1…st_1_10`, `st_2_1…st_2_10`), tên hiển thị `n-k`. **Bỏ** `st_1_story1/2` và dòng `Cốt truyện` trong `ChapterTable`; xoá asset `Stages/st_1_story*.asset` bằng Unity.
- **Boss: mỗi chương một boss ở màn 10** (user chốt 2026-12-10). Chương 2 dùng `Enemy_RatKing` (Chuột Chúa) có sẵn. **Chương 1 chưa có boss**, hai phương án (user chọn, mục 5 câu 4):
  - **B1 (đề xuất): dùng lại quái sẵn có làm boss** — một asset quái mới `Enemy_RatChief` (thủ lĩnh chuột) sao từ `Enemy_Rat`, **tăng HP/ATK/DEF** và to hơn, cờ boss, đổi tên/màu; kỹ năng dùng lại `EnemySkill_Claw`/`Roar`. Ưu: không thêm hình, không thêm kỹ năng, làm nhanh, dễ cân bằng; nhược: nhìn giống chuột thường (khác bằng kích thước, màu, thanh máu boss). Số chỉ số **không đoán**: 🔨 mô phỏng rồi đưa user bảng cân bằng.
  - **B2: quái boss mới** — `Enemy_<Tên>` mới + hình `_PH` riêng (`EnemyBoss1_PH_<w>x<h>`, kích thước theo `BattleUnitView`, 🔨 xác nhận) + kỹ năng riêng nếu muốn. Ưu: boss khác biệt hẳn; nhược: thêm hình (mà hình thật còn phải vẽ, xem [art spec](2026-12-10-art-replacement-list-design.md) mục Quái), thêm kỹ năng/cân bằng, lâu hơn.
  Dữ liệu quái hiện có chỉ 4 loại (`Fly`, `Rat`, `Roach`, `RatKing`).
- **Cân bằng** (đợt quái, Material/Gem, thể lực 10 mỗi màn như hiện): **không đoán số**; 🔨 chạy mô phỏng (như `RestaurantSimulation`) rồi đưa user bảng, quy trình "số cân bằng tạm" đã dùng trước. Chỉ 4 loại quái nên độ khó tăng bằng số lượng/đợt.
- **Bản đồ**: 10 nút mỗi chương (🔨 xác nhận bố cục zíc-zắc mặc định vừa 16:9; `_nodePositions` tuỳ chọn).
- **Id mới có thể trùng nghĩa cũ**: `st_1_3` cũ thuộc chương 2. Save thử nghiệm cũ sẽ lệch tiến trình ⇒ **đề xuất Reset** khi nâng (game chưa phát hành; nếu đã có người chơi thật, hỏi user trước).
### 2.3 Cốt truyện màn
- **Mở**: thắng màn lần đầu (`StageId ∈ ClearedStages`, dữ liệu server đã có, **không thêm field mở**). **Đã xem**: field mới `PlayerSave.StageStorySeen` (`List<string>` id màn đã xem; mặc định rỗng; Reset xoá, D-005 luật 1–2; id lạ giữ nguyên; save cũ đọc ra rỗng). Không cần đổi server.
- **Nội dung**: mỗi màn một `StoryScript` (kiểu đã có), **20 đoạn tạm, mỗi đoạn 1–2 câu** vi + en (**dữ liệu tạm, sẽ thay hoàn toàn bằng cốt truyện thật**; D-020), thư mục `Combat/Data/Stories/`, tên `StageStory_st_1_1`…; gắn vào `StageDefinition` qua trường `_story`. Câu chữ: 🎨 soạn 20 đoạn, user duyệt.
- **Popup**: khi thắng màn **lần đầu**, đưa một mục vào hàng chờ; **hiện khi về Bản đồ** (trận ở scene riêng, về xong mới hiện), dùng lại `StoryUnlockPresenter` + `StoryPlayerPopup`: "Cốt truyện mới! · Chương 1 · Màn 1-3", nút **Xem** (phát, xong đánh dấu đã xem) / **Huỷ** (đóng, xem sau). `StoryUnlock` hiện có `(CustomerId, Index)`; cần tổng quát hoá (thêm biến thể màn) hoặc hàng chờ thứ hai (🔨 chọn). Hàng chờ chỉ trong bộ nhớ như khách quen; đóng game trước khi popup hiện thì vẫn còn dấu Mới ở Story hub. Đánh lại màn không hiện popup.
- **Story hub**: thẻ lớn "Màn đánh" hiện "n / 20 đoạn" + dấu Mới; bấm vào trang B1 (chương bên trái, 10 đoạn bên phải: Xem / Xem lại / khoá "Qua màn 1-n"). Chấm đỏ ô Cốt truyện tính cả đoạn màn chưa xem.
### 2.4 Dữ liệu, test, mission phải đổi (danh sách 🔨 làm theo)
| Hạng mục | Việc |
|---|---|
| `ProjectSetup.cs` `StageTable`/`ChapterTable`, `BossStageIds` | sinh 20 dòng (2 chương × 10), bỏ dòng Story và `ch0_3` |
| Assets `Combat/Data/Stages`, `Chapters`, `StageCatalog`, `ChapterCatalog` | dựng lại; xoá `st_1_story*` |
| `ServerModule/.../GameData.json` + `ServerDataExport` | xuất lại và deploy (mọi bản online, D-020) |
| `StageDefinition` | thêm `_story` (`StoryScript`) |
| `PlayerSave` | `StageStorySeen`; `SaveServiceTests`: đọc save cũ, Reset |
| `StoryUnlock*` / `StoryUnlockPresenter` / `StoryHubView` / `StoryRegularsPage`-kiểu | biến thể màn, trang B1, thẻ Màn đánh, chấm đỏ |
| Code Story cũ | giữ `StageKind.Story`, `CompleteStoryAsync`, `StoryPlaceholderPopup` (không dùng trong demo; dọn khi có cốt truyện thật) để khỏi đổi nhiều test |
| Test cần cập nhật | `ChapterSeedTests` (danh sách id), `ProjectSetupTests` (dòng ~622, seed), test bản đồ/`StageSelectSceneTests`, `PanelPagesTests` (còn `StoryPlaceholderPopup`), test mission/thông báo nếu tham chiếu màn; thêm test: thắng lần đầu mở đoạn, thắng lại không enqueue lại, Huỷ giữ dấu Mới, Xem đánh dấu đã xem |
| Mission | grep `MissionCatalog`/test tìm mission "qua màn"; đổi nếu có |

## 3. Chững ở cấp 20
### 3.1 Hiện trạng code (đã làm sẵn)
`LevelConfig.MaxPlayerLevel = 20`; `PlayerLevelService.AddExp` kẹp EXP ở mức tối đa (**EXP dư bị bỏ**, thưởng lên cấp chỉ khi lên cấp); EXP người chơi sinh từ thể lực đã tiêu (`CombatService`: `AddExp(StaminaCost)`) nên ở Lv20 chỉ không cộng thêm. Cấp nhân vật bị chặn bởi `min(cấp người chơi, MaxPlayerLevel)`. Coin, Material, Gem, thuốc EXP từ màn **vẫn nhận bình thường** (không qua `AddExp`).
### 3.2 Bảng điểm khoá
| Chỗ | Người chơi thấy | Lưu gì | Việc |
|---|---|---|---|
| Lên cấp | thanh cấp hiện **"Lv 20 · MAX"** (🔨 kiểm hiện trạng `PlayerLevelBarView` khi `IsMaxLevel`), không còn "EXP tới cấp sau"; hộp kết quả **không hiện dòng EXP** (ảnh C khung 1) | `PlayerExp` đã kẹp (không field mới) | kiểm/chỉnh chữ; test kết quả trận ở Lv20 |
| Nâng cấp mới, nội thất mới | **không có gì để khoá**: cây nâng cấp 5 cấp xong ở Lv18, máy rửa bát ở Lv20; không thêm thẻ khoá giả. Đề xuất **không** làm "teaser" trong Cửa hàng (hỏi user nếu muốn) | không | không |
| Màn mới | sau chương 2 (cuối demo) hiện thẻ **"Chương 3 · Sắp có"** xám, không bấm được (ảnh C khung 2), kèm dòng "Bản demo dừng ở đây" | không | thẻ khoá trên bản đồ |
| Sàn | dừng ở 10×15 (không có cấp > 20) | không | không |
| Gacha | vẫn quay; nhân vật dừng ở 6 con; trùng thì thành mảnh như hiện tại | như cũ | không |
| Khách quen | 3 khách, mỗi khách tới **Tri kỷ** (4 đoạn) là hết; ở Tri kỷ vẫn chơi mini game nhận quà lặp, điểm không tăng thêm (🔨 kiểm cap hiện tại) | `AffinityEntry` như cũ | kiểm |
| Cốt truyện | chỉ số đoạn có (12 khách + 20 màn); không thẻ "Sắp có" thêm ngoài Sự kiện | không | không |
| Thông báo lần đầu đạt Lv20 | **tuỳ chọn**: popup nhỏ một lần "Bạn đã đạt cấp tối đa của bản demo; vẫn nhận Coin và vật phẩm" | cờ một lần (`PlayerSave.DemoCapNoticeSeen`) hoặc không popup | hỏi user (đề xuất có) |
Giới hạn do **client** giữ (🔨 kiểm: nếu server có tính EXP/cấp thì kẹp ở server): người chơi sửa save được là chấp nhận ở bản test (D-018).

## 4. Phụ thuộc và rủi ro
- Sàn 10×15 độc lập với trận; hai việc cùng chạm builder scene (`RestaurantSceneBuilder`, Story hub) nên **làm tuần tự**.
- Đổi id màn làm lệch save thử nghiệm cũ (mục 2.2).
- Mọi bản online (D-020): `GameData.json` đổi thì phải deploy server cùng lúc, nếu không client/server lệch danh sách màn.
- Camera, tường, spot cần xem bằng mắt ở 16:9 (ảnh từ bản web).

## 5. Câu hỏi chờ user (mỗi câu có đề xuất)
1. ✅ **Đã chốt:** phương án 1 (sàn 15 cột × 10 hàng từ Lv15).
2. ✅ **Đã chốt:** cổng giữ nguyên `c ∈ [3,5)`.
3. ✅ **Đã chốt (user 2026-12-10):** 2 chương, 20 màn (`st_1_1…st_1_10`, `st_2_1…st_2_10`), 20 đoạn truyện tạm; bỏ `ch0_3`, giữ tên hai chương cũ (theo đề xuất).
4. **Boss chương 1** (user đã chốt mỗi chương một boss; chương 2 = `RatKing`): **B1 dùng lại quái sẵn có tăng chỉ số** (đề xuất) hay **B2 quái boss mới + hình `_PH`**? Mục 2.2.
5. ✅ Câu 5–10 **user chốt theo đề xuất**. Việc còn lại: **user duyệt chữ 20 đoạn** ở [file nháp](2026-12-10-battle-story-lines-draft.md) (dữ liệu tạm).
6. **Popup cốt truyện màn** chỉ lần thắng đầu, hiện khi về Bản đồ? Đề xuất: đúng như vậy.
7. **Save cũ**: id màn mới đổi nghĩa, chấp nhận Reset save thử nghiệm? Đề xuất: chấp nhận (chưa phát hành).
8. **Thẻ "Sắp có"** cho chương sau chương cuối và dòng "Bản demo dừng ở đây": đồng ý? Đề xuất: đồng ý.
9. **Popup thông báo cấp tối đa** (một lần khi đạt Lv20)? Đề xuất: có.
10. **Teaser trong Cửa hàng** (ô "Sắp có" cho món ngoài demo)? Đề xuất: không.

## 6. Thứ tự 🔨 dự kiến (ước, chưa đo; khoá Unity 👑 giữ)
| Đợt | Nội dung | Điều kiện |
|---|---|---|
| T2 Sàn 15×10 (phương án 1) | mục 1.3 | **đủ điều kiện làm ngay** (user chốt phương án + cổng; ảnh A là mẫu; user vẫn xem ảnh bản web sau khi làm); làm **trước** vì độc lập |
| T1 Trận 2×10 màn | bảng dữ liệu 20 màn, bỏ màn truyện và `ch0_3`, boss mỗi chương (chương 1 theo câu 4), `GameData.json`, mô phỏng cân bằng, bản đồ 10 nút | **chờ câu 4** (boss chương 1: B1/B2) |
| T3 Cốt truyện màn | `StageStorySeen`, `_story`, hàng chờ + popup, trang B1, thẻ Màn đánh, chấm đỏ, nhập 20 đoạn | sau T1; user duyệt ảnh B1/B2 và **chữ 20 đoạn** |
| T4 Chững | chữ MAX, ẩn dòng EXP, thẻ "Sắp có", popup cấp tối đa | sau T1, nhỏ; gộp với T3 nếu tiện |
Chạy tuần tự vì chung builder scene. Âm thanh/FX và thay hình thật (hai spec trước) chạy song song được ở các phần không đụng builder.

> **Đợt 4 (code xong, chưa commit):** 20 `StageStory_*` (chữ nháp), `StageDefinition.Story`, `PlayerSave.StageStorySeen` + `DemoCapNoticeSeen`, `StageProgressService` (HasStory/IsStoryNew/MarkStorySeen/QueueStoryPopup), popup qua `StoryUnlockPresenter`, `StoryBattlePage`, thẻ `DemoEndCard` trên bản đồ, chữ "Lv 20 MAX", bỏ dòng EXP ở kết quả khi đủ cấp. Ảnh: `D:/bdp_BunDauPeo/shots/d4-*.png`.
