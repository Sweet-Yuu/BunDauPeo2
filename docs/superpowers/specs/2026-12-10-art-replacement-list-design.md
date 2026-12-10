# Spec: Danh sách hình thật thay hình tạm (`_PH`) cho bản demo

> **Trạng thái:** nháp chờ user duyệt và chọn nguồn (🎨 viết 2026-12-10 theo giao việc của 🧭 Nội dung game #1, 👑 CEO duyệt thứ tự). Chưa giao 🔨. Chưa tải hay tạo file ảnh nào.
> **Phạm vi:** bản demo itch.io phải đủ hình ([D-018](../../decisions/decisions.md)). Khung 1920×1080 (chỉ 16:9). Tài liệu tiếng Việt, tên file/đối tượng tiếng Anh theo quy ước `_PH` ([unity-workflow.md](../../guides/unity-workflow.md)).
> **Cách đọc:** mục 1 = nguồn hình (user chọn); mục 2 = cách thay; mục 3 = hình quán (59 file PNG có sẵn + phần chưa có); mục 4 = nhân vật, khách, mini game, truyện; mục 5 = UI; mục 6 = thứ tự ưu tiên; mục 7 = việc cho 🔨; mục 8 = câu hỏi.
> **Số file PNG hiện có:** đếm thực tế **59** trong `Assets/_Project/Art/Restaurant/` (🧭 nêu 60). Mọi hình UI khác đang là `Image` dùng hình có sẵn của Unity (không có file).

## 1. Nguồn hình (**user chọn**; chưa tải gì)
| Lựa chọn | Mô tả | Ưu | Nhược |
|---|---|---|---|
| **A. User tự vẽ hoặc mua/thuê** | 🎨 giao bảng tên file + kích thước đích ở các mục sau; user (hoặc người nhờ) giao PNG | đúng phong cách mong muốn, giấy phép thuộc user | tốn thời gian/tiền; **hỏi user** ngân sách và hạn |
| **B. Gói miễn phí giấy phép rõ ràng** | ví dụ các gói icon/UI/nhân vật của Kenney (CC0), mục CC0 của OpenGameArt và itch.io; phải **user duyệt từng gói** (tên, link, giấy phép) | miễn phí, có nhanh | phong cách không đồng nhất; phần nội thất isometric đúng góc nghiêng của game này khó có sẵn; CC-BY phải ghi công (`docs/release/credits.md`) |
| **C. Agent làm PNG tạm đẹp hơn bằng script** | mở rộng `tools/gen_restaurant_art.py` (vẽ vector phẳng, nét sắc, đúng kích thước), lưu thành PNG `_PH` | đúng kích thước ngay, không phụ thuộc ai, thay 1-1 | vẫn là hình tạm, kém hơn hình họa sĩ; số lượng nhiều thì tốn công |
**Đề xuất 🎨:** C cho phần P1 (quán, tiêu đề, thanh dưới) để demo trông trọn vẹn sớm; A hoặc B cho nhân vật, khách iconic và icon theo ý user; **các hình cắt từ ảnh catmart phải thay trước khi đăng demo công khai** (mục 2.1). Không dùng hình tạo bằng công cụ AI nếu user không chủ động chọn (điều khoản/bản quyền chưa kiểm).

## 2. Cách thay hình
- **Hình PNG quán (59 file):** thả file mới vào `Assets/_Project/Art/Restaurant/`. `RestaurantArtImporter` nhập thành Sprite 192 px/đơn vị, Bilinear, pivot giữa. **Giữ đúng kích thước pixel** thì không phải sửa gì; khác kích thước thì kích thước trong thế giới đổi theo, 🔨 chỉnh hằng ở `RestaurantSceneBuilder`/`GridMath` (nên tránh).
- **Hình UI (179 đối tượng `_PH`):** kéo Sprite vào ô `Source Image` của `Image` trong Inspector. **Rủi ro cần 🔨 kiểm**: các `SceneBuilder` dựng lại scene và có thể **ghi đè sprite đã gán** khi chạy lại. Đề xuất cách thay bền: file hình thật đặt ở `Assets/_Project/Art/UI/<Tên không có đuôi _PH>.png` (ví dụ `BannerGacha.png`); builder ưu tiên file này nếu có, không thì dùng hình tạm; nhập bằng importer `UiArtImporter`. Một đợt nhỏ cho 🔨 (mục 7, đợt Hình-1) rồi user chỉ việc thả file đúng tên.
- **Kiểu 9-slice** cho khung/nút co giãn (hộp, thanh): hình thật phải kèm viền 9-slice; 🎨/🔨 ghi border khi giao hình (không có bo góc theo luật mockup tạm, hình thật có thể bo).
- Đặt tên: hình thật **không** còn `_PH`; hình tạm cũ xoá sau khi user thay hết (luật dự án).

### 2.1 Cảnh báo bản quyền (**cần user quyết trước khi đăng demo công khai**)
4 hình `Cat_Bunny/Cow/Mush/Siamese_PH_*` được **cắt từ ảnh tham khảo catmart** (user cho phép dùng tạm 2026-12-09, [ui-screens.md](../../references/ui-screens.md)). Demo trên itch.io là công khai. Tôi **không thể xác nhận** quyền dùng các hình đó. Đề xuất: thay bằng hình của user/gói có giấy phép (nguồn A hoặc B) trước khi đăng; nếu user vẫn muốn đăng bản có hình cắt thì đó là quyết định của user.

## 3. Hình quán
### 3.1 Công thức kích thước nội thất
Ô đo 192 px; chiều rộng ảnh = `192 × (w + 0,26 × h)` (w, h là dấu chân của hướng đó; xoay 90° thì đổi chỗ w và h). Phần đáy hình (mặt trên của khối) cao `192 × (0,153·w + 0,585·h)` px; **chiều cao tổng của ảnh = mặt đáy + chiều cao món**, chiều cao món do hình quyết định (món hiện có: bàn thêm 119 px, quầy thu ngân 182, bếp 202, cây 230, kệ 259). Ảnh phải neo đáy khớp mặt đáy ô; chốt chiều cao từng món khi vẽ (**hỏi user** nếu cần quy tắc chung).

### 3.2 59 file PNG hiện có
Ưu tiên: P0 = hình đầu tiên người chơi thấy và dễ bị chê nhất; P1 = quán; P2 = chi tiết; P3 = công cụ (có thể giữ `_PH`). Dạng ghép chính xác của từng ô sàn/tường (lặp hay đặt đúng chỗ) do 🔨 ghi lại khi giao hình (**chưa kiểm ở đây**).
| File | Kích thước (px) | Là gì | Màn | Ưu tiên | Ghi chú |
|---|---|---|---|---|---|
| `BushBlue_PH_182x164.png` | 182×164 | Bụi cây ngoài sân | Quán | P2 |  |
| `BushPink_PH_182x164.png` | 182×164 | Bụi cây ngoài sân | Quán | P2 |  |
| `BushViolet_PH_182x164.png` | 182×164 | Bụi cây ngoài sân | Quán | P2 |  |
| `Cat_Bunny_PH_109x152.png` | 109×152 | Nhân vật/khách trong quán (cắt từ ảnh tham khảo, XEM MỤC 2.1) | Quán | P0 | **bản quyền**: cắt từ ảnh catmart (user cho tạm 2026-12-09) |
| `Cat_Cow_PH_147x152.png` | 147×152 | Nhân vật/khách trong quán (cắt từ ảnh tham khảo, XEM MỤC 2.1) | Quán | P0 | **bản quyền**: cắt từ ảnh catmart (user cho tạm 2026-12-09) |
| `Cat_Mush_PH_152x152.png` | 152×152 | Nhân vật/khách trong quán (cắt từ ảnh tham khảo, XEM MỤC 2.1) | Quán | P0 | **bản quyền**: cắt từ ảnh catmart (user cho tạm 2026-12-09) |
| `Cat_Siamese_PH_148x152.png` | 148×152 | Nhân vật/khách trong quán (cắt từ ảnh tham khảo, XEM MỤC 2.1) | Quán | P0 | **bản quyền**: cắt từ ảnh catmart (user cho tạm 2026-12-09) |
| `Coin_PH_38x38.png` | 38×38 | Đồng xu (khách trả tiền) | Quán | P1 |  |
| `Dirt_PH_64x32.png` | 64×32 | Vệt bẩn | Quán | P2 |  |
| `Dish_PH_77x46.png` | 77×46 | Đĩa món trên bàn | Quán | P1 |  |
| `DoorPath_PH_307x134.png` | 307×134 | Lối đi trước cổng | Quán | P1 |  |
| `FencePost_PH_27x108.png` | 27×108 | Trụ hàng rào | Quán | P2 |  |
| `FloorTileBack_PH_256x150.png` | 256×150 | Sàn quán (ô lát) | Quán | P1 |  |
| `FloorTileCorner_PH_256x150.png` | 256×150 | Sàn quán (ô lát) | Quán | P1 |  |
| `FloorTileLeft_PH_256x150.png` | 256×150 | Sàn quán (ô lát) | Quán | P1 |  |
| `FloorTile_PH_256x150.png` | 256×150 | Sàn quán (ô lát) | Quán | P1 |  |
| `FlowerBlue_PH_119x107.png` | 119×107 | Hoa ngoài sân | Quán | P2 |  |
| `FlowerPink_PH_119x107.png` | 119×107 | Hoa ngoài sân | Quán | P2 |  |
| `FlowerViolet_PH_119x107.png` | 119×107 | Hoa ngoài sân | Quán | P2 |  |
| `Furniture_cashier_r0_PH_434x353.png` | 434×353 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_cashier_r1_PH_292x436.png` | 292×436 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_kitchen_r0_PH_626x402.png` | 626×402 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_kitchen_r1_PH_342x568.png` | 342×568 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_plant_r0_PH_242x372.png` | 242×372 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_plant_r1_PH_242x372.png` | 242×372 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_shelf_r0_PH_434x430.png` | 434×430 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_shelf_r1_PH_292x513.png` | 292×513 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_table_r0_PH_434x290.png` | 434×290 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `Furniture_table_r1_PH_292x373.png` | 292×373 | Nội thất (mỗi hướng một ảnh) | Quán, Xây dựng | P1 | đổi kích thước theo công thức mục 3.1 |
| `GardenBed_PH_461x115.png` | 461×115 | Luống hoa sân | Quán | P2 |  |
| `Gate_PH_442x404.png` | 442×404 | Cổng vào (tường sau) | Quán | P1 |  |
| `GrassTile_PH_256x150.png` | 256×150 | Nền cỏ sân sau | Quán | P1 |  |
| `GridEntrance_PH_242x142.png` | 242×142 | Ô lưới chế độ Xây dựng (công cụ) | Xây dựng | P3 | công cụ, có thể giữ `_PH` |
| `GridKitchen_PH_242x142.png` | 242×142 | Ô lưới chế độ Xây dựng (công cụ) | Xây dựng | P3 | công cụ, có thể giữ `_PH` |
| `GridMain_PH_242x142.png` | 242×142 | Ô lưới chế độ Xây dựng (công cụ) | Xây dựng | P3 | công cụ, có thể giữ `_PH` |
| `GridYard_PH_242x142.png` | 242×142 | Ô lưới chế độ Xây dựng (công cụ) | Xây dựng | P3 | công cụ, có thể giữ `_PH` |
| `KitchenDoor_PH_119x228.png` | 119×228 | Cửa phòng bếp | Quán | P1 |  |
| `KitchenFloor_PH_876x762.png` | 876×762 | Sàn phòng bếp | Quán | P1 |  |
| `Shadow_PH_96x33.png` | 96×33 | Bóng dưới người/đồ | Quán | P2 |  |
| `SideDoor_PH_100x378.png` | 100×378 | Cửa hông (cảnh) | Quán | P2 |  |
| `SidePath_PH_484x283.png` | 484×283 | Lối đi bên hông | Quán | P2 |  |
| `Square_PH_64x64.png` | 64×64 | Hình vuông dùng chung (hạt, ô) | Quán/Fx | P3 | công cụ, có thể giữ `_PH` |
| `StatusBubble_PH_96x79.png` | 96×79 | Bong bóng trạng thái khách | Quán | P1 |  |
| `TreeDark_PH_288x403.png` | 288×403 | Cây ngoài rào | Quán | P2 |  |
| `TreeLight_PH_288x403.png` | 288×403 | Cây ngoài rào | Quán | P2 |  |
| `VacuumRobot_PH_48x48.png` | 48×48 | Robot hút bụi | Quán | P2 |  |
| `WallBackCap_PH_18x217.png` | 18×217 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallBackLeft_PH_1158x391.png` | 1158×391 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallBackSeg_PH_198x244.png` | 198×244 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenBottom_PH_582x192.png` | 582×192 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenLeft_PH_323x879.png` | 323×879 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenRight0_PH_73x206.png` | 73×206 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenRight1_PH_73x206.png` | 73×206 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenRight4_PH_73x206.png` | 73×206 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallKitchenRight5_PH_73x206.png` | 73×206 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallLeftCap_PH_26x212.png` | 26×212 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallLeftLintel_PH_123x276.png` | 123×276 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallLeftSeg_PH_73x317.png` | 73×317 | Tường quán (sau, trái, bếp) | Quán | P1 |  |
| `WallLeftTop_PH_73x206.png` | 73×206 | Tường quán (sau, trái, bếp) | Quán | P1 |  |

### 3.3 Nội thất chưa có hình (hiện là khối màu theo `_tint`)
5 món có hình (bàn, thu ngân, bếp, cây, kệ). **15 món còn lại** là khối màu, mỗi món cần **2 hình** (hướng `r0` và `r1`; món 1×1 thì hai hướng giống nhau nhưng vẫn đặt đủ hai file hoặc dùng chung một file, 🔨 chốt). Cột kích thước: rộng chính xác theo công thức, chiều cao `?` do hình quyết. Cột "Mặt đáy" là chiều cao phần đáy.
| File (đích) | Món | Dấu chân | Mở ở | Rộng r0 / r1 | Mặt đáy r0 / r1 |
|---|---|---|---|---|---|
| `Furniture_alarm_bell_r0_PH_242x?` / `_r1_PH_242x?` | Chuông báo động | 1×1 | Lv 4 | 242 / 242 | 142 / 142 |
| `Furniture_broom_r0_PH_242x?` / `_r1_PH_242x?` | Chổi và thùng rác | 1×1 | Lv 2 | 242 / 242 | 142 / 142 |
| `Furniture_camera_r0_PH_242x?` / `_r1_PH_242x?` | Camera an ninh | 1×1 | Lv 5 | 242 / 242 | 142 / 142 |
| `Furniture_cold_bar_r0_PH_434x?` / `_r1_PH_292x?` | Quầy lạnh | 2×1 | Lv 14 | 434 / 292 | 171 / 254 |
| `Furniture_gift_flower_pot_r0_PH_242x?` / `_r1_PH_242x?` | Chậu hoa (quà cấp 4, Cô Mai) | 1×1 | Lv 0 | 242 / 242 | 142 / 142 |
| `Furniture_gift_helmet_r0_PH_242x?` / `_r1_PH_242x?` | Mũ bảo hiểm (quà cấp 4, Chú Tư) | 1×1 | Lv 0 | 242 / 242 | 142 / 142 |
| `Furniture_gift_word_board_r0_PH_242x?` / `_r1_PH_242x?` | Bảng chữ (quà cấp 4, Thầy Khoa) | 1×1 | Lv 0 | 242 / 242 | 142 / 142 |
| `Furniture_karaoke_r0_PH_434x?` / `_r1_PH_292x?` | Karaoke | 2×1 | Lv 12 | 434 / 292 | 171 / 254 |
| `Furniture_robot_vacuum_r0_PH_242x?` / `_r1_PH_242x?` | Robot hút bụi | 1×1 | Lv 10 | 242 / 242 | 142 / 142 |
| `Furniture_toilet_r0_PH_434x?` / `_r1_PH_292x?` | Nhà vệ sinh | 2×1 | Lv 10 | 434 / 292 | 171 / 254 |
| `Furniture_towel_tray_r0_PH_242x?` / `_r1_PH_242x?` | Khay khăn | 1×1 | Lv 4 | 242 / 242 | 142 / 142 |
| `Furniture_tv_speaker_r0_PH_242x?` / `_r1_PH_242x?` | TV và loa | 1×1 | Lv 7 | 242 / 242 | 142 / 142 |
| `Furniture_umbrella_stand_r0_PH_242x?` / `_r1_PH_242x?` | Giá ô | 1×1 | Lv 3 | 242 / 242 | 142 / 142 |
| `Furniture_waiting_chairs_r0_PH_434x?` / `_r1_PH_292x?` | Ghế chờ | 2×1 | Lv 5 | 434 / 292 | 171 / 254 |
| `Furniture_water_cooler_r0_PH_242x?` / `_r1_PH_242x?` | Tủ nước | 1×1 | Lv 2 | 242 / 242 | 142 / 142 |
Ba **quà cấp 4** (`gift_*`, nhận khi khách iconic lên Tri kỷ, không mua) cần hình đẹp hơn cả vì là phần thưởng cuối cốt truyện khách.

## 4. Nhân vật, khách, mini game, cốt truyện (chưa có hình)
Số lượng theo dữ liệu hiện có. Kích thước lấy từ tên `_PH` của đối tượng UI đang dùng; chỗ ghi "hỏi" là chưa có kích thước thiết kế, **hỏi user/🔨**, không đoán.
| Nhóm | Số lượng | Hình cần | Kích thước (px) | Ưu tiên | Ghi chú |
|---|---|---|---|---|---|
| Nhân vật chơi (`char_bun_la`, `char_cha_com`, `char_dau_phu`, `char_long_doi`, `char_mam_tom`, `char_nem_chua`) | 6 | chân dung thẻ 130/150; ảnh chi tiết `DetailPortrait_PH_640x440`; avatar hồ sơ `ProfileAvatar_PH_240x240`, `AvatarFace_PH_100x100`; thân trong trận (hỏi); người đi trong quán (`CastWalker_PH_69x119` hoặc kiểu `Cat_*`) | 130×130, 150×150, 640×440, 240×240, 100×100, 69×119 | P2 (nhân vật), P0 (người trong quán) | cùng một nhân vật cần nhiều cỡ; thống nhất một bản vẽ gốc rồi cắt |
| Khách thường (`Customer_Normal`, `_Hurry`, `_Gourmet`) | 3 | người trong quán, hiện dùng chung `Cat_*` | như `Cat_*` (109–152 px) | P0 | thay cùng đợt với `Cat_*` (mục 2.1) |
| **Khách iconic** (Cô Mai, Chú Tư, Thầy Khoa) | 3 | người trong quán; `IconicChip_PH_220x130`, `GuestCard_PH_420x230`, `IconicBadge_PH_48x48`; `StoryPortrait_PH_420x560`, `StoryCharacter_PH_420x420`, `StoryUnlockPortrait_PH_170x170`; chân dung khung mini game (hỏi) | như bên | P0 (người trong quán), P1 (portrait) | mỗi khách ≥ 6 hình |
| Quái (`Enemy_Fly`, `_Rat`, `_RatKing`, `_Roach`) | 4 | thân trong trận | hỏi (hiện là hình hình học trong `BattleUnitView`) | P2 | boss `RatKing` lớn hơn |
| Món ăn (`Dish_*`: bún đậu mắm tôm, chả cốm, dồi sụn, lòng luộc, nem chua rán, thịt chân giò luộc) | 6 | icon món cho thẻ nâng cấp/bàn; đĩa trên bàn `Dish_PH_77x46` | icon hỏi; đĩa 77×46 | P1 | |
| Ô mini game: Lật hình | 6 cặp = 6 hình món + mặt sau `Card_PH_96x96` | `Tile_<Món>_PH_96x96` | 96×96 | P1 | cùng bộ icon món ở dòng trên nếu dùng chung |
| Ô mini game: Nối cặp | `ConnectKinds` loại (số loại đọc từ `RestaurantConfig` lúc giao: 🔨 xác nhận) | icon món 96×96, lưới 8×6 | 96×96 | P1 | dùng chung bộ icon Lật hình |
| Wordle | — | không cần hình (ô chữ vuông) | — | — | |
| Cốt truyện | nền `StoryBG_PH_1920x1080`, thẻ `StoryCardBig_PH_520x360`, 3 thẻ nhỏ (hỏi cỡ), 12 đoạn khách (`Story_mai_1..4`, `Story_tu_1..4`, `Story_khoa_1..4`): nền hội thoại + chân dung | 1920×1080, 520×360, 420×560 | P1 | 12 đoạn có thể dùng chung 3 nền + 3 chân dung nếu user đồng ý (**hỏi user**) |
| Màn chơi | `MapBackground_PH` (bản đồ), 3 chương (`ch0_1`..`ch0_3`) `ChapterBanner_PH_620x120`, 7 màn (`st_1_1`..`st_1_story2`), nút chương `88×88`, 4 ô khoá chế độ `440×260` | như bên | P2 | |
| Gacha | `GachaBanner_PH_1920x1080`, `BannerGacha_PH_360x200`, hiệu ứng lật | như bên | P2 | |
| Tiêu đề | `Logo_PH_900x300`, nền | 900×300, 1920×1080 | **P0** | |
| Kỹ năng (`Skill_*` 4 + `EnemySkill_*` 2) | 6 | icon kỹ năng (hỏi cỡ) | hỏi | P2 | |

## 5. Hình UI (179 đối tượng `_PH`, theo màn)
Danh sách đầy đủ, lấy tự động từ các `SceneBuilder`/script UI (không gồm 59 file PNG). Tên kèm cỡ gốc 1920×1080. Nhóm theo màn và ưu tiên.
**Quán** (P1, 26 đối tượng): `AvatarFace_PH_100x100`, `Avatar_PH_140x140`, `BannerGacha_PH_360x200`, `BarTrack_PH_480x24`, `BuildRow_PH_660x110`, `BuyButton_PH_210x80`, `CastBox_PH_1200x760`, `CastCard_PH_130x150`, `CastTick_PH_36x36`, `CastWalker_PH_69x119`, `EyeIris_PH_26x26`, `EyeWhite_PH_56x56`, `HubRoundBtnShop_PH_110x110`, `HudToggleButton_PH_90x90`, `Icon_PH_120x120`, `MenuIconBar_PH_44x6`, `MenuIcon_PH_44x36`, `MenuList_PH_300x420`, `PlaceCancelButton_PH_120x90`, `PlaceControls_PH`, `PlaceFloatDoneButton_PH_120x90`, `PlaceInfoPanel_PH_380x240`, `PlayerLevelBar_PH_260x76`, `ShopLock_PH_40x48`, `WeatherBadge_PH_380x68`, `WeatherTint_PH`

**Thanh dưới, Menu, Hồ sơ, Thông báo, thanh tài nguyên** (P1, 43 đối tượng): `AvatarCell_PH_120x120`, `AvatarCircle_PH_120x120`, `AvatarSelected_PH_136x136`, `DeleteAccountBox_PH_900x420`, `DeleteNoBtn_PH_340x110`, `DeleteYesBtn_PH_340x110`, `Lock_PH_40x48`, `MenuCloseBtn_PH_300x90`, `MenuDeleteAccountBtn_PH_700x100`, `MenuDevBtn_PH_700x100`, `MenuLanguageBtn_PH_700x100`, `MenuPanel_PH_1920x1080`, `MenuResetBtn_PH_700x100`, `NameEditBtn_PH_70x70`, `NameInput_PH_560x90`, `NavBar_PH_1920x120`, `NavTabCharacters_PH_320x120`, `NavTabGacha_PH_320x120`, `NavTabMenu_PH_320x120`, `NavTabRestaurant_PH_320x120`, `NavTabStages_PH_320x120`, `NavTabStory_PH_320x120`, `NotifyBox_PH_640x560`, `NotifyBtn_PH_110x100`, `NotifyDot_PH_28x28`, `NotifyRow_PH_600x100`, `ProfileAvatar_PH_240x240`, `ProfileBox_PH_1500x800`, `ProfileGiftBtn_PH_460x80`, `ProfileIdCopyBtn_PH_56x56`, `ProfileLinkBtn_PH_460x80`, `RenamePanel_PH_760x460`, `ResCoin_PH_175x76`, `ResGem_PH_175x76`, `ResMaterial_PH_175x76`, `ResPlus_PH_44x44`, `ResStamina_PH_175x76`, `ResetConfirm_PH_800x420`, `ResetNoBtn_PH_340x110`, `ResetYesBtn_PH_340x110`, `ResourceBar_PH_700x76`, `StoryTabDot_PH_22x22`, `TabDot_PH_22x22`

**Tiêu đề** (P1, 2 đối tượng): `Logo_PH_900x300`, `TitleAccountBtn_PH_480x90`

**Cốt truyện** (P2, 5 đối tượng): `StoryBG_PH_1920x1080`, `StoryCardBig_PH_520x360`, `StoryCharacter_PH_420x420`, `StoryUnlockBox_PH_800x540`, `StoryUnlockPortrait_PH_170x170`

**Gacha** (P2, 7 đối tượng): `FreeLeftText_PH_300x50`, `GachaBanner_PH_1920x1080`, `GachaHistoryBox_PH_1200x800`, `GachaPanel_PH_1920x1080`, `HistoryNextButton_PH_90x60`, `HistoryPrevButton_PH_90x60`, `HistoryRow_PH_1100x48`

**Khách iconic/mini game** (P2, 9 đối tượng): `Card_PH_96x96`, `GuestCard_PH_420x230`, `HelpButton_PH_140x56`, `IconicBadge_PH_48x48`, `IconicChip_PH_220x130`, `Portrait_PH_130x130`, `Portrait_PH_150x150`, `StoryNewBadge_PH_90x50`, `StoryPortrait_PH_420x560`

**Màn chơi** (P2, 16 đối tượng): `ChapterBanner_PH_620x120`, `ChapterLabel_PH`, `ChapterLockedPanel_PH`, `ChapterNext_PH_88x88`, `ChapterPrev_PH_88x88`, `ChapterProgress_PH`, `ChapterTitle_PH`, `MapBackground_PH`, `MapScroll_PH`, `ModeLockedArena_PH_440x260`, `ModeLockedChallenge_PH_440x260`, `ModeLockedEvent_PH_440x260`, `ModeLockedHard_PH_440x260`, `ModeMain_PH_820x560`, `ModeSelectPanel_PH_1920x1080`, `StageMapPanel_PH_1920x1080`

**Nhân vật** (P2, 24 đối tượng): `CharBackBtn_PH_260x90`, `CharNextBtn_PH_90x140`, `CharPrevBtn_PH_90x140`, `CharactersPanel_PH_1920x1080`, `DetailPortrait_PH_640x440`, `DetailRoot_PH_1920x1080`, `EmptyResetBtn_PH_320x90`, `FilterBox_PH_900x640`, `FilterButton_PH_160x60`, `FilterCloseBtn_PH_70x70`, `FilterDoneBtn_PH_260x80`, `FilterResetBtn_PH_260x80`, `FilterTabIconBtn_PH_400x70`, `FilterTabSortBtn_PH_400x70`, `LabelBar_PH`, `LevelTabBtn_PH_320x90`, `LevelUpBtn_PH_760x110`, `LevelUpOkBtn_PH_320x100`, `LevelUpPopupBox_PH_900x560`, `OrderAscChip_PH_200x56`, `OrderDescChip_PH_200x56`, `StarTabBtn_PH_320x90`, `UpgradableChip_PH_300x56`, `UpgradeDot_PH_22x22`

**Chờ lệnh** (P3, 2 đối tượng): `WaitLabel_PH_400x60`, `WaitSpinner_PH_64x64`

**Hộp thư** (P3, 11 đối tượng): `Envelope_PH_56x40`, `Flap_PH_26x26`, `MailAttachChip_PH_220x70`, `MailAttach_PH_1000x120`, `MailBtn_PH_300x90`, `MailClaimAll_PH_280x80`, `MailDeleteRead_PH_280x80`, `MailDetail_PH_1100x720`, `MailItem_PH_600x120`, `MailList_PH_620x720`, `MailToast_PH_760x80`

**Nhiệm vụ** (P3, 15 đối tượng): `HubRoundBtnMail_PH_110x110`, `HubRoundBtnMissions_PH_110x110`, `MailBody_PH_56x40`, `MailDot_PH_28x28`, `MailFlap_PH_26x26`, `MissionBar_PH_520x26`, `MissionBtn_PH_220x90`, `MissionClaimAll_PH_380x100`, `MissionFooter_PH_1500x80`, `MissionLock_PH_40x48`, `MissionReward_PH_150x80`, `MissionRow_PH_1500x170`, `MissionTab_PH_300x80`, `MissionTag_PH_150x44`, `MissionsIcon_PH_44x52`

**Chế độ Xây dựng (PlaceController)** (P2, 2 đối tượng): `Cells_PH`, `Outline_PH`

**Mạng (ẩn trên web)** (P4, 2 đối tượng): `OnlineBox_PH_900x420`, `OnlineRetryBtn_PH_340x110`

**Tài khoản (ẩn trên web)** (P4, 15 đối tượng): `AccountBox_PH_900x520`, `AccountCancelBtn_PH_300x80`, `AccountGoogleBtn_PH_700x90`, `AccountUserPassBtn_PH_700x90`, `ConfirmCancelBtn_PH_340x100`, `ConfirmLoseBox_PH_900x420`, `ConfirmOkBtn_PH_340x100`, `ConflictBox_PH_900x420`, `ConflictCancelBtn_PH_340x100`, `ConflictSwitchBtn_PH_340x100`, `CredentialActionBtn_PH_380x90`, `CredentialBox_PH_900x620`, `CredentialCancelBtn_PH_300x90`, `CredentialPass_PH_700x80`, `CredentialUser_PH_700x80`

**Icon cần thêm (chưa có đối tượng riêng, hiện là chữ):** 6 icon thanh dưới (Quán, Nhân vật, Cốt truyện, Màn chơi, Gacha, Menu) nên có (P1); 4 icon tài nguyên (Thể lực, Coin, Gem, Material; hiện `ResStamina/ResCoin/ResGem/ResMaterial_PH_175x76` là thanh, icon riêng P1); 9 icon mục chất lượng (`QualityCategory`: Chuyên cần, Phục vụ nhanh, Vệ sinh, An toàn, Khu chờ, Nước uống, Giải trí, Thời tiết xấu, Trang trí) (P1); 11 icon nâng cấp (`Upgrade_up_*`) (P2); icon thời tiết (nắng, mưa) (P2). Cỡ icon **hỏi user** (đề xuất 96×96 chung để tiết kiệm).

## 6. Thứ tự ưu tiên (theo màn người chơi thấy trước trong demo)
1. **Tiêu đề**: logo + nền (P0).
2. **Quán**: người đi lại (`Cat_*` + khách thường + 3 iconic), tường, sàn, cổng, bàn/bếp/thu ngân (P0–P1).
3. **Thanh dưới + thanh tài nguyên + nút cột phải**: icon (P1).
4. **Xây dựng/Cửa hàng**: 15 món nội thất, ô lưới (P1).
5. **Mini game và khách iconic**: ô món, chân dung (P1).
6. **Cốt truyện**: nền, thẻ, chân dung (P1–P2).
7. **Nhân vật, Màn chơi, Trận, Gacha**: chân dung, bản đồ, quái (P2).
8. Nhiệm vụ, Thư, Menu, hộp chung (P3). Tài khoản/Mạng ẩn trên web nên P4 (không cần cho demo).

## 7. Việc cho 🔨 (đề xuất, chưa đo)
| Đợt | Nội dung | Dừng khi |
|---|---|---|
| Hình-1 | cơ chế thả file thật: `UiArtImporter` + builder ưu tiên `Art/UI/<Tên>.png`; kiểm builder có ghi đè sprite đã gán không; 9-slice; test: có file thật thì dùng, không có thì dùng tạm | EditMode xanh; thả 1 ảnh thử thấy đổi |
| Hình-2 | (nếu user chọn nguồn C) mở rộng script tạo PNG tạm cho P0–P1 (nội thất 30 hình, Tiêu đề, icon thanh dưới/tài nguyên/chất lượng, ô món) | ảnh 16:9 bản web khớp |
| Hình-3 | nhận hình thật từ user (nguồn A/B), nhập, kiểm kích thước/9-slice, chụp ảnh so sánh | user duyệt ảnh |
Mỗi đợt kết thúc bằng ảnh 16:9 chụp từ bản web.

## 8. Câu hỏi chờ user (mỗi câu có đề xuất)
1. **Nguồn hình** (mục 1): A / B / C? Đề xuất: C cho P1 ngay, A hoặc B cho nhân vật/khách iconic.
2. **Hình cắt từ ảnh catmart** (4 `Cat_*`): thay trước khi đăng demo công khai? Đề xuất: **có** (rủi ro bản quyền).
3. **Phong cách hình thật** (isometric phẳng như hình tạm, hay khác): **hỏi user**; 🎨 không đoán.
4. **Chiều cao nội thất** (mục 3.1): để họa sĩ/nguồn tự quyết theo món (đề xuất) hay đặt chung một quy tắc?
5. **Cốt truyện 12 đoạn**: dùng chung 3 nền + 3 chân dung cho cả khách (đề xuất, ít hình) hay mỗi đoạn một cảnh?
6. **Icon**: cỡ chung 96×96 (đề xuất)?
