# Hướng dẫn thay hình, âm thanh và chữ truyện bằng tay trong Unity

> **Cho ai:** user không phải lập trình viên, tự làm trong Unity Editor. **Soạn:** 🎨 Designer, 2026-12-11, theo yêu cầu của user (qua 👑 và 🧭). **Đường dẫn và tên field đã đối chiếu với code ngày soạn** (commit sau `8117ea8`, sàn 15×10, 20 màn). Chỗ ghi **"🔨 kiểm"** là chưa chắc, nhờ kênh Kỹ thuật xác nhận, đừng đoán.
> **Phạm vi:** chỉ tài liệu. Chưa tải hay tạo file hình/âm nào. Nguồn hình/âm do user chọn (xem [danh sách hình thật](../superpowers/specs/2026-12-10-art-replacement-list-design.md) mục 1 và [âm thanh + FX](../superpowers/specs/2026-12-10-audio-fx-design.md) mục 8). Không lấy hình/âm không rõ giấy phép; gói CC-BY phải ghi công vào `docs/release/credits.md`.
> **Commit do 📋 Thư ký làm**, không phải user hay agent khác.

## Mục lục
- Phần 1: Báo cáo "cần những gì" (hình, âm thanh, chữ truyện)
- Phần 2: Hướng dẫn từng bước (a hình, b âm thanh và hiệu ứng, c chữ truyện, d kiểm, e cảnh báo)
- Đọc **mục 2.0 và 2.5 (cảnh báo) trước khi làm bất cứ gì**.

---

## Checklist trước khi đăng demo (tick từng dòng)
**Hình BẮT BUỘC**
- [ ] 4 hình mèo `Cat_*` (Bunny, Cow, Mush, Siamese) trong `Assets/_Project/Art/new/Restaurant/` đã thay bằng hình có bản quyền rõ; bản cũ đã xoá qua Unity (mục 2.1)
- [ ] Các hình khác ở mục 1.1, 1.2 ghi "BẮT BUỘC" đã thay (thiếu thì demo vẫn chạy bằng hình tạm, nhưng không đạt chỉ tiêu D-019)
- [ ] Mọi hình/âm lấy từ nguồn ngoài đã ghi công trong `docs/release/credits.md`

**Âm thanh BẮT BUỘC** (mục 1.3)
- [ ] 4 bài nhạc nền (title, restaurant, mini game, battle) gán vào ô `Tracks` của `SoundBank_PH`
- [ ] Mọi tiếng ghi "BẮT BUỘC" ở bảng 1.3 đã gán vào slot (ví dụ ui_click, ui_deny, coin_pay, level_up, battle_win, gacha_pull)
- [ ] Đã nghe thử trong Play, dung lượng web ≤ 50 MB (mục 2.4)

**Truyện**
- [ ] 20 đoạn truyện màn đánh đã đọc và sửa nếu cần (mục 2.3), cả Vi lẫn En

**Cuối cùng**
- [ ] Chạy mục 2.4 (kiểm) một lượt, rồi nhờ 📋 commit

---

# PHẦN 1. BÁO CÁO: CẦN NHỮNG GÌ

## 1.0 Con số đếm lại từ thư mục thật (2026-12-11)
| Loại | Số | Ở đâu | Ghi chú |
|---|---|---|---|
| File PNG `_PH` của thế giới quán | **59** | `Assets/_Project/Art/new/Restaurant/` | bảng 1.1 |
| Prefab hiệu ứng `Fx*_PH` | **14** (+ 1 bảng `FxBank_PH.asset`) | `Assets/_Project/Art/new/Fx/` | mục 1.4 |
| Bảng âm thanh `SoundBank_PH.asset` | **1** (54 slot tiếng động + 4 slot nhạc nền, **tất cả đang trống**) | `Assets/_Project/Audio/` | mục 1.3 |
| Đối tượng UI có tên `_PH_<rộng>x<cao>` | khoảng **174** tên (đếm trong code dựng scene; chưa đếm tên ghép bằng biến) | trong scene, đang dùng hình có sẵn của Unity; **hình thật thả vào `Assets/_Project/Art/new/UI/`** (đã có, sau Hình-1) | mục 1.2 |
| Truyện màn đánh | **20** asset | `Assets/_Project/Combat/Data/new/Stories/` | mục 1.5 |
| Truyện khách quen | **12** asset | `Assets/_Project/Restaurant/Data/new/Stories/` | mục 1.5 |
Số `_PH` trong các spec cũ (59 PNG, 179 đối tượng UI) lệch nhẹ so với bây giờ vì code đã đổi; bảng này là số thật.

**Cách hiểu cột "Ưu tiên":**
- **BẮT BUỘC** = thiếu thì không nên đăng demo (bản quyền hoặc [D-019](../decisions/decisions.md) "đủ hình, âm thanh").
- **Nên có** = làm cho demo trông trọn vẹn; thiếu vẫn chạy bằng hình tạm.
- **Tuỳ / Giữ `_PH` được** = chi tiết nhỏ hoặc hình công cụ.
**"Đủ" đến mức nào là user quyết** (chỉ tiêu cuối do user duyệt); bảng dưới là đề xuất của 🎨.

## 1.1 Hình thế giới quán: 59 file PNG
Định dạng: **PNG nền trong (alpha)**, màu sRGB, không nén thêm. Kích thước ghi trong tên file là cỡ hình tạm; **hình thật nên giữ đúng số px này** (hệ thống lấy 192 px = 1 ô). Khác kích thước thì món to/nhỏ theo, nên tránh (🔨 kiểm trước khi đổi).

**4 hình mèo `Cat_*` (kiểm bằng tìm file thật: đúng 4 file)**, **BẮT BUỘC thay** vì cắt từ ảnh tham khảo catmart (bản quyền chưa rõ; demo đăng công khai):
| File đích hiện tại | px | Dùng ở đâu | Ưu tiên |
|---|---|---|---|
| `Cat_Bunny_PH_109x152.png` | 109×152 | người đi lại trong quán (`RestaurantView._cats`) | BẮT BUỘC |
| `Cat_Cow_PH_147x152.png` | 147×152 | như trên | BẮT BUỘC |
| `Cat_Mush_PH_152x152.png` | 152×152 | như trên; cũng là hình mẫu của khách (`Templates`) | BẮT BUỘC |
| `Cat_Siamese_PH_148x152.png` | 148×152 | như trên | BẮT BUỘC |
Mỗi con quay mặt trái/phải bằng cách lật hình nên **vẽ một hướng, đứng thẳng, gốc ở chân**. Bốn con dùng chung cho nhân vật chơi, 3 khách thường và 3 khách iconic (chọn theo id).

Toàn bộ 59 file (xếp theo tên):
| File đích hiện tại | px | Là gì | Ưu tiên |
|---|---|---|---|
| `BushBlue_PH_182x164.png` | 182x164 | Bụi cây sân | Nên có |
| `BushPink_PH_182x164.png` | 182x164 | Bụi cây sân | Nên có |
| `BushViolet_PH_182x164.png` | 182x164 | Bụi cây sân | Nên có |
| `Cat_Bunny_PH_109x152.png` | 109x152 | Người đi lại trong quán (nhân vật, khách thường, khách iconic dùng chung 4 con mèo) | BẮT BUỘC (bản quyền) |
| `Cat_Cow_PH_147x152.png` | 147x152 | Người đi lại trong quán (nhân vật, khách thường, khách iconic dùng chung 4 con mèo) | BẮT BUỘC (bản quyền) |
| `Cat_Mush_PH_152x152.png` | 152x152 | Người đi lại trong quán (nhân vật, khách thường, khách iconic dùng chung 4 con mèo) | BẮT BUỘC (bản quyền) |
| `Cat_Siamese_PH_148x152.png` | 148x152 | Người đi lại trong quán (nhân vật, khách thường, khách iconic dùng chung 4 con mèo) | BẮT BUỘC (bản quyền) |
| `Coin_PH_38x38.png` | 38x38 | Đồng xu khi khách trả | Nên có |
| `Dirt_PH_64x32.png` | 64x32 | Vệt bẩn | Tuỳ |
| `Dish_PH_77x46.png` | 77x46 | Đĩa món trên bàn | Nên có |
| `DoorPath_PH_307x134.png` | 307x134 | Lối đi trước cổng | Nên có |
| `FencePost_PH_27x108.png` | 27x108 | Trụ hàng rào | Tuỳ |
| `FloorTileBack_PH_256x150.png` | 256x150 | Ô sàn quán (4 biến thể: thường, Back, Corner, Left) | Nên có |
| `FloorTileCorner_PH_256x150.png` | 256x150 | Ô sàn quán (4 biến thể: thường, Back, Corner, Left) | Nên có |
| `FloorTileLeft_PH_256x150.png` | 256x150 | Ô sàn quán (4 biến thể: thường, Back, Corner, Left) | Nên có |
| `FloorTile_PH_256x150.png` | 256x150 | Ô sàn quán (4 biến thể: thường, Back, Corner, Left) | Nên có |
| `FlowerBlue_PH_119x107.png` | 119x107 | Hoa sân | Nên có |
| `FlowerPink_PH_119x107.png` | 119x107 | Hoa sân | Nên có |
| `FlowerViolet_PH_119x107.png` | 119x107 | Hoa sân | Nên có |
| `Furniture_cashier_r0_PH_434x353.png` | 434x353 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_cashier_r1_PH_292x436.png` | 292x436 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_kitchen_r0_PH_626x402.png` | 626x402 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_kitchen_r1_PH_342x568.png` | 342x568 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_plant_r0_PH_242x372.png` | 242x372 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_plant_r1_PH_242x372.png` | 242x372 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_shelf_r0_PH_434x430.png` | 434x430 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_shelf_r1_PH_292x513.png` | 292x513 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_table_r0_PH_434x290.png` | 434x290 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `Furniture_table_r1_PH_292x373.png` | 292x373 | Nội thất (5 loại × 2 hướng r0/r1: bàn, bếp, quầy thu ngân, cây, kệ) | Nên có |
| `GardenBed_PH_461x115.png` | 461x115 | Luống hoa | Tuỳ |
| `Gate_PH_442x404.png` | 442x404 | Cổng vào | Nên có |
| `GrassTile_PH_256x150.png` | 256x150 | Nền cỏ sân | Nên có |
| `GridEntrance_PH_242x142.png` | 242x142 | Ô lưới chế độ Xây dựng (công cụ) | Giữ _PH được |
| `GridKitchen_PH_242x142.png` | 242x142 | Ô lưới chế độ Xây dựng (công cụ) | Giữ _PH được |
| `GridMain_PH_242x142.png` | 242x142 | Ô lưới chế độ Xây dựng (công cụ) | Giữ _PH được |
| `GridYard_PH_242x142.png` | 242x142 | Ô lưới chế độ Xây dựng (công cụ) | Giữ _PH được |
| `KitchenDoor_PH_119x228.png` | 119x228 | Cửa phòng bếp | Nên có |
| `KitchenFloor_PH_876x762.png` | 876x762 | Sàn phòng bếp | Nên có |
| `Shadow_PH_96x33.png` | 96x33 | Bóng dưới người/đồ | Tuỳ |
| `SideDoor_PH_100x378.png` | 100x378 | Cửa hông | Tuỳ |
| `SidePath_PH_484x283.png` | 484x283 | Lối bên hông | Tuỳ |
| `Square_PH_64x64.png` | 64x64 | Hình vuông trắng dùng chung (công cụ) | Giữ _PH được |
| `StatusBubble_PH_96x79.png` | 96x79 | Bóng nói trạng thái khách | Nên có |
| `TreeDark_PH_288x403.png` | 288x403 | Cây lớn ngoài sân | Tuỳ |
| `TreeLight_PH_288x403.png` | 288x403 | Cây lớn ngoài sân | Tuỳ |
| `VacuumRobot_PH_48x48.png` | 48x48 | Robot hút bụi | Tuỳ |
| `WallBackCap_PH_18x217.png` | 18x217 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallBackLeft_PH_1158x391.png` | 1158x391 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallBackSeg_PH_198x244.png` | 198x244 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenBottom_PH_582x192.png` | 582x192 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenLeft_PH_323x879.png` | 323x879 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenRight0_PH_73x206.png` | 73x206 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenRight1_PH_73x206.png` | 73x206 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenRight4_PH_73x206.png` | 73x206 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallKitchenRight5_PH_73x206.png` | 73x206 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallLeftCap_PH_26x212.png` | 26x212 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallLeftLintel_PH_123x276.png` | 123x276 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallLeftSeg_PH_73x317.png` | 73x317 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |
| `WallLeftTop_PH_73x206.png` | 73x206 | Tường (sau, trái, bếp, nắp, lanh-tô) | Nên có |

**Nội thất:** chỉ **5 loại** (`table`, `kitchen`, `cashier`, `plant`, `shelf`) có hình PNG. **15 món còn lại** (tổng 20 asset `Furniture_*.asset`) đang là **khối màu**; **đã có ô hình** (Hình-1): thả `Furniture_<id>_r0.png` (và `_r1.png` khi xoay) vào `Assets/_Project/Art/new/Restaurant/`, `<id>` là mã trong tên asset (`alarm_bell`, `broom`, `camera`, `cold_bar`, `gift_flower_pot`, `gift_helmet`, `gift_word_board`, `karaoke`, `robot_vacuum`, `toilet`, `towel_tray`, `tv_speaker`, `umbrella_stand`, `waiting_chairs`, `water_cooler`), rồi nhờ 🔨 dựng lại scene Quán. Thiếu file thì vẫn là khối màu (đúng cho từng hướng).
Công thức kích thước hình nội thất: rộng = `192 × (w + 0,26 × h)` px (w, h là dấu chân của hướng đó, xoay 90° đổi chỗ w và h); cao do hình quyết định.

## 1.2 Hình UI (trong scene, khoảng 174 đối tượng)
Mọi nút, khung, thanh, ô thanh dưới, ô tài nguyên... đang là `Image` dùng hình có sẵn của Unity, tên dạng `NavTabGacha_PH_320x120` (320×120 là kích thước thiết kế ở khung **1920×1080**). **Không có file** để thay; muốn thay phải gán Sprite vào ô `Source Image` của từng đối tượng.
**Chỗ bền để thả hình UI thật: `Assets/_Project/Art/new/UI/`** (Hình-1 đã làm). Đặt file `<Tên>.png` với `<Tên>` là phần trước `_PH_` của tên đối tượng (ví dụ đối tượng `NavTabGacha_PH_320x120` ↔ `NavTabGacha.png`; giữ cả tên `NavTabGacha_PH_320x120.png` cũng được, tên thật được ưu tiên). Khi 🔨 dựng lại scene, mọi Image trùng tên tự nhận hình, **không mất** ở các lần dựng sau. Image UI để màu trắng nên **hình thật giữ nguyên màu gốc** (các màu nhuộm ảnh UI cũ đã bỏ khỏi code và `UiPalette`; độ trong suốt giữ nguyên); thiếu file thì vẫn dùng hình tạm như cũ. Dựng lại scene Tiêu đề sẽ ghi đè sprite chỉnh tay: nhờ 🧭 trước.

**Kho đồ (Kattery v2, thẻ Item dựng bằng builder):** thẻ `Assets/_Project/UI/Prefabs/new/Inventory/ItemCard_PH_150x170.prefab` (icon `ItemIcon_PH_84x84`), popup `Assets/_Project/UI/Resources/new/InventoryPanel.prefab` (`InventoryPopup_PH_1500x860`, `ItemInfoIcon_PH_200x200`), nút mở `InventoryButton_PH_110x110` ở màn quán (dưới nút mắt, không còn trong Menu). Icon từng Item **không** thay trong prefab mà gán vào ô `Icon` của `ItemDefinition` (xem "Thêm Item mới" dưới); khung, tab, nút thay như mục 1.2 (`Art/new/UI/<Tên>.png`). Ba prefab `Item_Coin/Gem/Stamina` (và `Item_Material/ExpPotion`) đã chuyển vào `UI/Prefabs/old/Items/`. Không chạy lại `InventoryPrefabBuilder.Build` sau khi đã gán ảnh thủ công: builder ghi đè lại prefab.

**Thêm Item mới (quy trình, spec Item 5.3):**
1. Tạo `ItemDefinition` (menu `BunDauPeo/Items/Item Definition`) trong `Assets/_Project/Items/Data/new/Items/`, đặt Id/nhóm/khoá chữ, gán icon (hoặc ảnh tạm `_PH`), rồi kéo vào `ItemCatalog` (`Items/Data/new/ItemCatalog.asset`).
2. Thêm 3 khoá Localization (`vi` + `en`): tên, mô tả, nguồn "Nhận từ".
3. Chạy `Tools/BunDauPeo/Export Server Data` (validate chặn lỗi, ghi `GameData.json`); test `CommittedJson_*` phải xanh.
4. Deploy module server (user/👑 làm, không phải 🔨). Bản game cũ chưa có Item mới vẫn chạy: máy gặp Id lạ thì hiện tên Id + icon xám ở tab Khác, không lỗi.

**Sửa số liệu quán mới (Kattery v2):** mở `Assets/_Project/Restaurant/Data/new/Cafe/CafeConfig.asset` và các asset cạnh nó (công trình, món, mèo khách), sửa số trong Inspector, rồi chạy `Tools/BunDauPeo/Export Server Data`. Chạy lại `CafeDataSetup.Run` không ghi đè số đã sửa.
Nhóm đáng làm trước (ưu tiên đề xuất; cỡ px = cỡ thiết kế 1920×1080, PNG nền trong, 9-slice cho khung/nút co giãn):
| Nhóm | Đối tượng chính (tên → px) | Ưu tiên |
|---|---|---|
| Tiêu đề | `Logo_PH_900x300`; `TitleAccountBtn_PH_480x90` (ẩn trên web); nền Tiêu đề (🔨 kiểm tên đối tượng) | **BẮT BUỘC logo** (hình đầu tiên người chơi thấy) |
| Thanh dưới (6 ô) | `NavBar_PH_1920x120`; `NavTab{Restaurant,Characters,Story,Stages,Gacha,Menu}_PH_320x120` | Nên có |
| Tài nguyên | `ResourceBar_PH_700x76`; `ResStamina/ResCoin/ResGem_PH_175x76`; `ResPlus_PH_44x44` | Nên có |
| Quán | `PlayerLevelBar_PH_260x76`, `WeatherBadge_PH_380x68`, `BuildRow_PH_660x110`, `BuyButton_PH_210x80`, `MenuIcon_PH_44x36`... | Nên có |
| Cốt truyện | `StoryBG_PH_1920x1080`, `StoryCardBig_PH_520x360`, `StoryCharacter_PH_420x420`, `StoryPortrait_PH_420x560`, `StoryUnlockBox_PH_800x540`, `StoryUnlockPortrait_PH_170x170`, `StoryNewBadge_PH_90x50`, `StoryTabDot_PH_22x22` | Nên có |
| Gacha | `GachaBanner_PH_1920x1080`, `BannerGacha_PH_360x200`, `GachaHistoryBox_PH_1200x800`... | Nên có |
| Nhân vật | `DetailPortrait_PH_640x440`, `CharactersPanel_PH_1920x1080`, bộ nút lọc... | Nên có |
| Màn chơi | `MapBackground_PH`, `ChapterBanner_PH_620x120`, `ModeMain_PH_820x560`, `ModeLocked*_PH_440x260`, `ChapterNext/Prev_PH_88x88`, `DemoEndCard_PH_620x120` (thẻ "Sắp có") | Nên có |
| Hộp thư, Nhiệm vụ, Menu, Hồ sơ | nút/khung 300×90, 700×100, hộp 900×420... | Tuỳ |
| Tài khoản, Mạng | `Account*`, `Credential*`, `Online*` | **Không cần** (ẩn trên bản web) |
| Âm thanh (mới) | `AudioMuteBtn_PH_110x110` (nút loa góc Tiêu đề), `AudioMuteBtn_PH_220x56`, `AudioSection_PH_700x210`, `MusicSlider`/`SfxSlider` (thanh trượt) | Nên có |
Danh sách đầy đủ từng tên: [spec hình thật mục 5](../superpowers/specs/2026-12-10-art-replacement-list-design.md) (đã lấy tự động từ code; có thể lệch vài tên mới).
**Icon chưa có đối tượng riêng (hiện là chữ):** 6 icon thanh dưới, 4 icon tài nguyên, 9 icon mục chất lượng, 11 icon nâng cấp, icon thời tiết (đề xuất cỡ chung 96×96; **hỏi user** chốt cỡ).

## 1.2b Hình nằm trong asset dữ liệu (bền, không mất khi dựng lại scene)
| Cái gì | Số | Field gán | Đang là |
|---|---|---|---|
| Nhân vật chơi (`Characters/Data/Characters/char_*.asset`) | 6 | `Portrait` (thẻ, chi tiết), `Battle Sprite` (trong trận) | hình có sẵn của Unity |
| Khách thường (`Restaurant/Data/Customer_*.asset`) | 3 | `Sprite` | hình có sẵn của Unity |
| Khách iconic (`Restaurant/Data/Iconic_CoMai/ChuTu/ThayKhoa.asset`) | 3 | `Sprite` | trống |
| Món ăn (`Restaurant/Data/Dish_*.asset`) | 6 | `Icon` | (🔨 kiểm) |
| Nâng cấp (`Restaurant/Data/Upgrade_up_*.asset`) | 11 | `Icon` | (🔨 kiểm) |
| Chiêu trận cờ (`Characters/Data/new/ChessSkills/ChessSkill_*.asset`) | 25 | `Icon`, `Effect` (hoạt ảnh), `Sound` | hình và tiếng tạm `_PH` |
| Chương (`Combat/Data/Chapters/ch0_1.asset`, `ch0_2.asset`) | 2 | `Map Sprite` | (🔨 kiểm) |
| Popup truyện, chân dung từng dòng (xem mục 1.5) | theo dòng | `Portrait` của từng dòng thoại | trống: popup dùng chân dung `_PH` |
Gán vào đây là **an toàn** (mục 2.5). Kích thước đề xuất: chân dung thẻ 130–150 px, chi tiết 640×440, trận (hỏi 🔨), icon 96×96.

## 1.3 Âm thanh: cần cho `SoundBank_PH`
Định dạng: **OGG (Vorbis) hoặc WAV**; tiếng động **mono**, 44,1 kHz; nhạc nền **stereo OGG**. Tổng dung lượng nén của bản web phải ≤ 50 MB cả game ([unity-workflow.md](unity-workflow.md)); 🔨 sẽ báo phần còn lại cho âm thanh sau khi đo (đề xuất: SFX tổng ≤ 3 MB, mỗi bài nhạc ≤ 2 MB, **hỏi user** nếu không đủ).
Tổng: **54 tiếng động** (1 không dùng: `auto_toggle*` chưa có điểm gắn trong code, bỏ qua) + **4 bài nhạc**. Mỗi tiếng 1 clip tối thiểu (ô `Clips` nhận nhiều clip để biến thể: `ui_click`, `coin_pay`, `hit_light`, `card_flip` nên có 2–3 biến thể).
| Nhóm | Tên slot (tiếng động) | Độ dài | Ưu tiên |
|---|---|---|---|
| Giao diện | ui_click, ui_deny, ui_back, ui_confirm, tab_switch, popup_open, popup_close, notify_new | 0,05–0,4 s | BẮT BUỘC: ui_click, ui_deny; nên có: còn lại |
| Quán | customer_arrive (chuông cửa nhẹ), coin_pay, serve_good, serve_bad, iconic_arrive (chuông đặc biệt), iconic_leave, event_guest | 0,2–1,5 s | BẮT BUỘC: coin_pay, iconic_arrive; nên có: còn lại |
| Quán (vòng lặp) | rain_loop (tiếng mưa) | 4–8 s, **lặp khớp đầu-cuối**; slot đã bật Loop | Nên có |
| Nâng cấp, nội thất, quà | upgrade_buy, furniture_buy, furniture_place, furniture_pickup, quality_star, afk_report, reward_claim | 0,2–1 s | BẮT BUỘC: upgrade_buy; nên có: còn lại |
| Nhạc ngắn (jingle, hạ nhạc nền khi phát) | level_up, story_unlock, mg_win, mg_lose, battle_win, battle_lose | 1–3 s | BẮT BUỘC: level_up, story_unlock, mg_win, mg_lose, battle_win, battle_lose |
| Cốt truyện/khách quen | affinity_up | 0,5–1,5 s | Nên có |
| Mini game chung | mg_start, mg_timer_warn (tích tắc 10 giây cuối) | 0,2–1 s | Nên có |
| Lật hình | card_flip, card_match, card_mismatch | 0,1–0,5 s | BẮT BUỘC: cả 3 |
| Nối cặp | tile_pick, tile_connect, tile_shuffle | 0,1–0,6 s | BẮT BUỘC: cả 3 |
| Wordle | key_tap, row_submit, letter_hit, letter_near, letter_miss | 0,05–0,5 s | BẮT BUỘC: key_tap, row_submit, letter_hit; nên có: letter_near, letter_miss |
| Trận | battle_start, hit_light, hit_heavy, heal, unit_down, boss_roar, auto_toggle* | 0,1–1,5 s | BẮT BUỘC: battle_start, hit_light, unit_down; nên có: hit_heavy, heal, boss_roar |
| Gacha | gacha_pull, gacha_reveal_low, gacha_reveal_mid, gacha_reveal_top | 0,5–2 s | BẮT BUỘC: gacha_pull, ba reveal |
| **Nhạc nền** (slot `Tracks`) | `bgm_title_PH` (Tiêu đề), `bgm_restaurant_PH` (Quán và mọi trang hub), `bgm_mini_game_PH` (3 mini game), `bgm_battle_PH` (trận, boss dùng chung) | mỗi bài ≥ 30 s, **lặp khớp đầu-cuối** (nhạc nền luôn lặp, không cần tick Loop) | **BẮT BUỘC** cả 4 |
Quy tắc nhạc ngắn: khi phát các jingle trên, nhạc nền tự hạ còn 40% (ô `Duck` đã bật sẵn). Tên slot đúng: `ui_click_PH`, `ui_deny_PH`... (đổi chữ hoa thành chữ thường gạch dưới). Bản đầy đủ từng cue: [spec âm thanh mục 3](../superpowers/specs/2026-12-10-audio-fx-design.md).
Lưu ý bản web: trình duyệt chặn âm thanh tới khi người chơi chạm lần đầu; game đã xử lý (không phải việc của bạn).

## 1.4 Hiệu ứng (FX), 14 prefab `Fx*_PH`
Đang là hạt ô vuông màu, **chạy được ngay**, không bắt buộc thay. Thay bằng hình hạt đẹp hơn (nên có) hoặc giữ nguyên. Danh sách: `FxCoinBurst`, `FxLevelUp`, `FxStoryUnlock`, `FxUpgrade`, `FxPlacePuff`, `FxIconicArrive`, `FxHit`, `FxHeal`, `FxDown`, `FxConfetti`, `FxGachaRevealLow/Mid/Top`, `FxRain` (thư mục `Assets/_Project/Art/new/Fx/`). Hình hạt nên là PNG nền trong nhỏ (≈ 16–64 px, một hình dùng chung được).

## 1.5 Chữ truyện
| Cái gì | Số | Ở đâu | Trạng thái |
|---|---|---|---|
| Truyện màn đánh (mở sau mỗi màn thắng lần đầu) | 20 (1 câu vi + 1 câu en) | `Combat/Data/Stories/StageStory_st_<chương>_<màn>.asset` | **bản nháp tạm**, user sửa/duyệt; nháp gốc: [battle-story-lines-draft.md](../superpowers/specs/2026-12-10-battle-story-lines-draft.md) |
| Truyện khách quen (Cô Mai, Chú Tư, Thầy Khoa, mỗi người 4 đoạn) | 12 | `Restaurant/Data/Stories/Story_<mai\|tu\|khoa>_<1-4>.asset` | có chữ, user sửa được |
Chân dung nhân vật khi nói: gán ở từng dòng (mục 2.3); không gán thì hiện chân dung tạm.

---

# PHẦN 2. HƯỚNG DẪN TỪNG BƯỚC

## 2.0 Chuẩn bị (làm một lần)
1. Mở dự án: Unity Hub → chọn dự án `D:\Unity\BunDauPeo` → mở. **Chỉ một người mở dự án một lúc** (hỏi 🧭/👑 khoá Unity đang ai giữ, xem [board.md](../studio/board.md)); không mở trong lúc agent đang build/test.
2. Làm quen 4 cửa sổ: **Project** (phía dưới trái, danh sách file), **Hierarchy** (cây đối tượng của scene), **Inspector** (bên phải, thuộc tính của thứ đang chọn), **Game/Scene** (giữa). Không thấy thì: menu **Window ▸ General ▸ …**.
3. Mở thư mục trên Project: bấm vào mũi tên trước tên thư mục (`Assets ▸ _Project ▸ …`), hoặc gõ tên vào ô tìm kiếm của Project (có biểu tượng kính lúp).
4. Lưu: sau mỗi nhóm việc bấm **File ▸ Save Project** (Ctrl+S chỉ lưu scene đang mở).
5. Trước khi bắt đầu việc lớn: nhờ 📋 commit mốc sạch (để quay lại được nếu hỏng).
6. **Không bao giờ** mở, sửa, xoá file `.meta` (file cùng tên đuôi `.meta` cạnh mỗi file). Unity tự tạo. Đổi tên/xoá/di chuyển file **chỉ làm trong cửa sổ Project của Unity** (không làm trong Explorer), trừ bước "ghi đè file cùng tên" ở mục 2.1 B.

## 2.1 (a) Thay hình thế giới quán (59 PNG, kể cả 4 mèo)
**Hình đặt ở:** `Assets/_Project/Art/new/Restaurant/`. Thư mục này có trình nhập tự động (`RestaurantArtImporter`) nên **bạn không phải chỉnh Import Settings**; nó tự đặt: Texture Type = Sprite (2D and UI), Pixels Per Unit = **192**, Filter Mode = Bilinear, Compression = None, Generate Mip Maps tắt, pivot giữa, Alpha Is Transparency bật.

**Cách A: ghi đè file cùng tên, giữ nguyên tên có `_PH`.** Vẫn dùng được. Từ Hình-1, lệnh dựng scene tìm **tên thật trước** (`Cat_Mush.png`) rồi mới tới `Cat_Mush_PH_*.png`; thiếu cả hai mới báo lỗi "Missing art".
1. Chuẩn bị file PNG mới, đặt tên **y hệt** file cũ (ví dụ `Cat_Mush_PH_152x152.png`); khung hình **đúng px** như trong tên, nền trong.
2. Mở Explorer tới `D:\Unity\BunDauPeo\Assets\_Project\Art\Restaurant\`, kéo file mới vào, chọn **Replace the file in the destination** (thay file, giữ nguyên file `.meta` của nó, không chạm `.meta`).
3. Quay lại Unity, chờ thanh nhỏ "Importing..." ở góc dưới xong (vài giây).
4. Trên Project chọn file vừa thay, nhìn **Inspector** xem hình xem trước đã đổi và dòng "Pixels Per Unit = 192". Đúng là xong.
5. Làm lần lượt từng nhóm (4 mèo trước), kiểm ở mục 2.4 sau mỗi nhóm nhỏ để lỗi dễ tìm.

**Cách B (đề xuất từ Hình-1): đặt tên bỏ `_PH`.** Thả `Cat_Mush.png` (đúng tên gốc, không kích thước) vào `Art/Restaurant/` (Unity nhập đúng 192 px/đơn vị); nhờ 🔨 dựng lại scene Quán thì hình thật thay `_PH`. Xoá file `_PH` cũ trong Unity (chuột phải ▸ Delete) sau khi kiểm xong. Tên phải đúng tên gốc (phần trước `_PH_`) trong bảng 1.1. Hình thật nên giữ đúng px trong tên cũ, không thì món to/nhỏ khác.

**Riêng 4 mèo `Cat_*`:** vẽ/đặt hình đứng thẳng, **gốc ở chân, cao ≈ 152 px, rộng ≈ 109–152 px**. Kích thước khác nhiều thì mèo to/nhỏ khác trước (🔨 kiểm hệ số `size` trong `RestaurantSceneBuilder.BuildPerson`). Tên đủ 4 con (`Cat_Mush`, `Cat_Bunny`, `Cat_Cow`, `Cat_Siamese`); **giữ đủ 4**, lệnh dựng đọc đúng 4 tên này.

**Nội thất:** mỗi loại 2 file (`_r0` ngang, `_r1` xoay). Tên và công thức cỡ ở mục 1.1. 15 món còn lại **chưa gán được hình bằng tay** (🔨 kiểm).

### 2.1b Hình trong asset dữ liệu (nhân vật, khách, món, nâng cấp, kỹ năng, chương)
Các hình này đặt **bất kỳ đâu**, đề nghị `Assets/_Project/Art/new/Portraits/`, `Art/new/Icons/`... (tạo thư mục: chuột phải trong Project ▸ **Create ▸ Folder**).
1. Kéo file PNG từ Explorer thả vào cửa sổ **Project**, vào thư mục đó. Unity nhập, tự tạo `.meta`.
2. Chọn file vừa nhập. Ở **Inspector** đặt: **Texture Type = Sprite (2D and UI)**; **Sprite Mode = Single**; **Pixels Per Unit = 100** (hình UI/chân dung, không phụ thuộc cỡ thế giới); **Mesh Type = Full Rect**; **Filter Mode = Bilinear**; **Compression = None** (hình nhỏ, nét) hoặc *Normal Quality* nếu hình to; **Generate Mip Maps** tắt; **Alpha Is Transparency** bật. Bấm **Apply** (nút dưới Inspector).
3. Mở asset đích trên Project (đường dẫn ở bảng 1.2b), vd `Assets/_Project/Characters/Data/new/Characters/char_bun_la.asset`. Inspector hiện các ô. Kéo file hình từ Project thả vào ô **Portrait** (và **Battle Sprite**). Hoặc bấm vòng tròn nhỏ bên phải ô, chọn hình trong hộp "Select Sprite".
4. **File ▸ Save Project**.
**Khung 9-slice** (nút/khung co giãn): chọn hình ▸ Inspector ▸ **Sprite Editor** ▸ kéo 4 đường xanh lá để đặt viền ▸ Apply. Cần khi hình thật là khung có bo/viền.

### 2.1c Hình UI (làm trong `Art/new/UI`; scene Quán gán tay được)
1. Chuẩn bị PNG nền trong, đúng cỡ thiết kế (px trong tên đối tượng, khung 1920×1080); khung/nút co giãn nên làm 9-slice (mục 2.1b).
2. Đặt tên `<Tên>.png` (`<Tên>` = phần trước `_PH_` của đối tượng, bảng 1.2) rồi kéo vào `Assets/_Project/Art/new/UI/` trong cửa sổ Project. Unity tự đặt Sprite, 100 px/đơn vị, nét, nén thường; **đừng chỉnh Import Settings** (viền 9-slice đặt trong Sprite Editor thì được, trình nhập không đụng).
3. Quán: không cần dựng lại, mở `Restaurant.unity` hoặc prefab màn trong `UI/Prefabs/new/Restaurant/` rồi gán hình (mục 2.5). Trận: nhờ 🔨 dựng lại scene (Tiêu đề hỏi 🧭). Mở scene kiểm: Image đã nhận hình, màu để trắng nên ảnh giữ màu gốc. Icon Item của Kho đồ gán vào `ItemDefinition` (mục 1.2, "Thêm Item mới"), không qua `Art/UI`.
4. Muốn một Image **giữ màu nhuộm** thì nhờ 🔨 gắn `UiArtKeepTint`.

Gán tay vào scene **Trận** vẫn mất khi dựng lại; chỉ dùng để xem thử nhanh một nút:
1. Mở scene: Project ▸ `Assets/_Project/_Scenes/Restaurant.unity` (bấm đúp). Nếu hỏi lưu scene cũ, bấm Save hoặc Don't Save.
2. Trên **Hierarchy** gõ tên đối tượng vào ô tìm (vd `NavTabGacha_PH_320x120`), bấm chọn.
3. Inspector ▸ component **Image** ▸ kéo hình thật vào ô **Source Image**. Chọn **Image Type**: Simple cho hình thường, Sliced cho khung đã 9-slice.
4. **Ctrl+S**. Ghi chú trong tin nhắn cho 🔨/📋 rằng đây là **thay thử** sẽ mất khi dựng lại.

## 2.2 (b) Thay âm thanh và hiệu ứng
### Nạp file âm
1. Thư mục `Assets/_Project/Audio/new/Sfx` (tiếng động) và `Audio/Music` (nhạc nền) đã có sẵn.
2. Kéo file `.ogg`/`.wav` từ Explorer vào đúng thư mục Project.
3. Bảng giá trị mà trình nhập tự đặt (chỉ để đối chiếu, không phải làm tay):
| | Tiếng động (`Sfx`) | Nhạc nền (`Music`) |
|---|---|---|
| **Force To Mono** | bật | tắt |
| **Load In Background** | tắt | tắt |
| **Load Type** | **Decompress On Load** (clip rất ngắn) | **Compressed In Memory** |
| **Preload Audio Data** | bật | bật |
| **Compression Format** | **Vorbis** (clip < 0,5 s có thể chọn **PCM**) | **Vorbis** |
| **Quality** | 70 | 50–70 |
| **Sample Rate Setting** | Preserve Sample Rate | Preserve Sample Rate |
**Trình nhập tự động (Hình-1):** file trong `Assets/_Project/Audio/new/Sfx/` và `Assets/_Project/Audio/new/Music/` tự nhận đúng các giá trị của bảng (mono hay không, Load Type, Vorbis, Quality 0,7 cho tiếng động và 0,6 cho nhạc, giữ Sample Rate) ngay khi thả vào; **không phải đặt tay**. Thư mục `Sfx` và `Music` đã có sẵn. Nhạc **không** dùng Streaming (bản web không phát luồng được). Chọn file để xem thử Inspector; file đã nằm sẵn trước Hình-1 thì bấm chuột phải ▸ **Reimport**.
### Gán vào `SoundBank_PH`
1. Project ▸ `Assets/_Project/Audio/SoundBank_PH.asset` ▸ chọn (một click).
2. Inspector hiện hai danh sách: **Cues** (54 dòng) và **Tracks** (4 dòng). Bấm mũi tên mở rộng từng dòng để thấy các ô: **Label** (chỉ để đọc, vd `ui_click_PH`), **Cue**, **Clips**, **Volume**, **Pitch Jitter**, **Cooldown Ms**, **Loop**, **Duck**.
3. Với mỗi tiếng: mở dòng đúng tên Label (xem bảng 1.3) ▸ mở **Clips** ▸ bấm **+** nếu danh sách trống (Size = 1) ▸ kéo clip vào **Element 0** (có nhiều biến thể thì thêm Element 1, 2...).
4. Chỉnh: **Volume** (0–1, nhỏ lại nếu to quá), **Pitch Jitter** (0–0,5, thêm độ lệch cao độ ngẫu nhiên: 0,05–0,1 cho tiếng lặp như `coin_pay`), **Cooldown Ms** (khoảng nghỉ tối thiểu giữa 2 lần phát, vd 80 cho `coin_pay`), **Loop** (chỉ `rain_loop` tick sẵn; đừng đổi), **Duck** (đã bật cho jingle).
5. **Tracks**: mở dòng `bgm_title_PH` ▸ kéo bài vào ô **Clip**; làm cho `bgm_restaurant_PH`, `bgm_mini_game_PH`, `bgm_battle_PH`. Nhạc luôn lặp; **Volume** nhỏ hơn tiếng động (đề xuất 0,5–0,7).
6. **File ▸ Save Project**. **Đừng đổi ô Cue/Id** và **đừng xoá dòng** (nếu lỡ xoá, menu **Tools ▸ BunDauPeo ▸ Ensure Sound Bank** thêm lại dòng thiếu, vẫn giữ clip đã gán).
7. Clip để trống = im lặng, không lỗi.
### Hiệu ứng (FX)
Mỗi hiệu ứng là prefab `Assets/_Project/Art/new/Fx/Fx<Tên>_PH.prefab` (nhiều hạt là `Image` con). Bảng nối id → prefab là `Assets/_Project/Art/new/Fx/FxBank_PH.asset` (14 dòng, ô **Prefab**).
- **Đổi hình hạt (đơn giản):** nhập PNG hạt như mục 2.1b ▸ bấm đúp prefab (vào chế độ Prefab) ▸ trên Hierarchy bấm vào con đầu, giữ **Shift** bấm con cuối (chọn hết hạt) ▸ Inspector ▸ **Image ▸ Source Image** kéo hình vào (sửa nhiều đối tượng cùng lúc) ▸ bấm **‹** (mũi tên quay lại) hoặc Ctrl+S để thoát và lưu.
- **Chỉnh tốc độ/độ rơi:** chọn gốc prefab ▸ component **Ui Fx Burst**: **Lifetime**, **Speed Min/Max**, **Gravity**, **Start/End Scale**, **Spread Degrees**... (có thể thử, **tối đa 30 hạt** mỗi hiệu ứng).
- **Thay cả prefab bằng cái khác:** làm prefab mới có component **Ui Fx Burst** (nhân đôi một prefab cũ bằng **Ctrl+D**, đổi tên **không còn `_PH`**) ▸ mở `FxBank_PH` ▸ kéo prefab mới vào ô **Prefab** của dòng đúng (`fx_<Tên>_PH`).
- Dòng/ô **Prefab** trống = không có hiệu ứng, không lỗi.

### Nhịp đòn đánh trong Trận cờ
Chỉ là phần nhìn: không đổi luật, không phải xuất lại `GameData`, không phải deploy. Setup chạy lại không đè số đã sửa (ô để 0 thì setup điền lại số mẫu).

| Muốn chỉnh | Mở | Ô |
|---|---|---|
| Cả trận nhanh hay chậm | `Assets/_Project/UI/Resources/new/UiTuning.asset` → Chess Feel | `Pace` (0,8 là ngắn đi 20%) |
| Một mèo đánh nhanh hay chậm | `Assets/_Project/Characters/Data/new/Characters/<mèo>.asset` | `Attack Wind Up`, `Attack Lunge` |
| Một chiêu nhanh hay chậm | `Assets/_Project/Characters/Data/new/ChessSkills/ChessSkill_<chiêu>.asset` | `Cast Seconds` |
| Khựng, rung, bật lùi, cỡ số theo bốn bậc (thường, chí mạng, hạ gục, hạ Vua) | `UiTuning.asset` → Chess Feel | `Normal`, `Crit`, `Kill`, `King` |

Bộ hoạt ảnh mèo thật: khung thứ hai của clip Attack là khung chạm (lao tới và khựng lại), khung thứ ba trở đi là lúc về chỗ.

### Cutscene Ulti: mỗi mèo một bộ riêng

Mỗi mèo có prefab riêng và thư mục ảnh riêng, không dùng chung file nào (có test canh). Thay của con này không đổi con khác.

| Thứ | Ở đâu |
|---|---|
| Prefab | `Assets/_Project/UI/Prefabs/new/Cutscenes/Cutscene_<mèo>_PH_1920x1080.prefab` |
| Ảnh | `Assets/_Project/Art/new/Battle/Ulti/<mèo>/` |
| Cutscene sau khi Tốt phong Hậu | cùng hai chỗ trên, tên có thêm `_promoted` |

- **Chỉ đổi hình:** kéo ảnh mới vào thư mục của con đó, mở prefab, thả vào ô `Picture` của `Charge` (lấy đà), `Face` (cận mặt), `Release` (tung chiêu), `Effect Frames` (hiệu ứng chiêu), hoặc vào `Image` của lớp tia, vệt, sao. Cách nhanh hơn: chép ảnh đè lên file cũ, giữ nguyên tên.
- **Đổi độ dài, màu, góc máy:** cũng trong prefab: `Seconds`, `Charge Back`, `Main Back`, `From`/`To`, `Scale From`/`Scale To`, `Face At`, `Release At`.
- **Tự làm cả hoạt cảnh:** tạo prefab UI mới, gốc gắn `Animator` và component `AnimatorCutscene`, làm chuyển động bằng cửa sổ Animation (một trạng thái), đặt `Seconds`. Rồi mở `Characters/Data/new/Characters/<mèo>.asset`, thả prefab vào ô `Ultimate Cutscene` (sau phong cấp: `Chess Promotion` → `Cutscene`). Animation Event và Particle System trong clip không chạy, vì hình đi theo giờ của trận để tạm dừng và x2 luôn đúng.
- Lớp chớp trắng tự làm thì thả vào ô `Flash Layer`, để nó tự ẩn khi người chơi tắt Rung và chớp.
- `ChessDataSetup.Run` chỉ tạo cutscene cho ô đang trống, không ghi đè prefab, ảnh hay ô đã đặt. Để trống ô rồi chạy lại là có lại bản mẫu.

### Thêm nhân vật, chiêu, màn cho Trận cờ
Cấu trúc này user chốt 2026-12-24: mọi số nằm trong asset, sửa ở Inspector, không đụng code. **Xong bước nào cũng cần 🔨 xuất lại dữ liệu server và nhờ deploy**, nếu không máy và server lệch nhau và không vào được trận.

**Nhân vật** (`Characters/Data/new/Characters/char_<tên>.asset`):
1. Nhân đôi (Ctrl+D) một nhân vật cùng class, đổi tên file. Đổi `Id` thành đúng tên file, **không đổi Id của nhân vật đã phát hành**.
2. Điền phần **Trận cờ**: `Chess Class`, `Chess Hp`, `Chess Attack`, `Chess Crit`, đúng 3 `Chess Skills`, 1 `Chess Ultimate`. Số ngoài khoảng class chỉ hiện cảnh báo vàng.
3. Gán `Portrait`, `Battle Sprite`, `Animations`, và `Ultimate Cutscene` nếu có.
4. Thêm nhân vật vào `CharacterCatalog.asset`, và vào banner gacha nếu quay ra được. Nhờ 🔨 thêm tên Việt/Anh và mảnh của nhân vật.

**Chiêu** (`Characters/Data/new/ChessSkills/ChessSkill_<tên>.asset`): nhân đôi một chiêu gần giống, đổi `Id`, `Cooldown`, `Target`, tầm, vùng, `Effects`, `Icon`, `Effect`, `Sound`. Kéo vào ô chiêu của nhân vật. Nhờ 🔨 thêm tên và mô tả Việt/Anh.

**Màn** (`Combat/Data/new/Stages/st_<chương>_<số>.asset`): điền `Recommended Level`, `Ai Level`, `Chess Enemies` (đúng 1 Vua, không đặt ở 2 hàng của người chơi; `Hp`, `Attack`, `Crit Percent` là đúng số trong trận), thưởng cố định và thưởng một lần. Màn mới phải có trong `StageCatalog` và trong một chương.

**Thay ảnh khung và tiếng:** hoạt ảnh là các `FrameClip` ở `Characters/Data/new/Animations/`: kéo ảnh mới vào danh sách khung của clip. Tiếng chiêu ở ô `Sound` của chiêu, tiếng chung ở `SoundBank_PH`. Chỉ đổi ảnh và tiếng thì không cần deploy.

## 2.3 (c) Sửa chữ truyện
### 20 đoạn truyện màn đánh
1. Project ▸ `Assets/_Project/Combat/Data/new/Stories/`. Có 20 file `StageStory_st_1_1.asset` … `StageStory_st_1_10.asset`, `StageStory_st_2_1.asset` … `StageStory_st_2_10.asset` (đúng tên theo mã màn).
2. Chọn một file ▸ Inspector hiện: **Title Vi** (tên đoạn tiếng Việt, ví dụ "Màn 1-1"), **Title En** (tiếng Anh), danh sách **Lines**.
3. Mở **Lines ▸ Element 0** (mỗi phần tử là 1 dòng thoại): **Speaker Vi/En** (người nói; để trống = người dẫn), **Text Vi** (**câu tiếng Việt**), **Text En** (**câu tiếng Anh**), **Portrait** (chân dung bên trái hộp thoại; trống = hiện chân dung tạm).
4. Sửa chữ trong ô **Text Vi/Text En** (ô nhiều dòng). Muốn thêm câu: tăng **Size** của **Lines** hoặc bấm **+**, điền thêm phần tử. **Giữ ít nhất 1 dòng** mỗi file.
5. Làm lần lượt 20 file; nháp gốc để đối chiếu: [battle-story-lines-draft.md](../superpowers/specs/2026-12-10-battle-story-lines-draft.md) (cột Tiếng Việt / English; mã màn trùng tên file).
6. **File ▸ Save Project**. Chữ truyện nằm ở **client**, không phải sửa dữ liệu server.
### 12 đoạn truyện khách quen
`Assets/_Project/Restaurant/Data/new/Stories/Story_mai_1.asset` … `Story_mai_4.asset`, `Story_tu_1..4`, `Story_khoa_1..4`. Cùng cấu trúc (Title Vi/En, Lines ▸ Text Vi/En, Speaker Vi/En, Portrait). Mỗi đoạn có thể nhiều dòng và có người nói (Cô Mai, Chú Tư, Thầy Khoa).
### Gán chân dung cho dòng thoại
Nhập hình theo mục 2.1b (đề xuất 420×560 hoặc 420×420), rồi kéo vào ô **Portrait** của dòng cần. Một chân dung có thể dùng cho nhiều dòng/đoạn.
### Đừng làm
Đừng đổi **tên file** truyện (mã màn nằm trong tên; dữ liệu màn trỏ tới asset). Đừng xoá file (đoạn thiếu làm màn thiếu truyện). Đổi chữ **không** ảnh hưởng save của người chơi (chỉ lưu "đã xem").

## 2.4 (d) Kiểm sau khi gán
Mỗi lần kiểm khoảng **2–5 phút**; kiểm sau mỗi nhóm nhỏ.
1. Menu **Tools ▸ BunDauPeo ▸ Playtest ▸ Open Boot** (mở scene khởi đầu), bấm nút **Play** (tam giác giữa trên cùng). Bấm Play lần nữa để dừng. Trước khi Play: bấm **Mute Audio** trong cửa sổ Game nếu **không** muốn nghe (tắt cờ này khi kiểm âm thanh).
2. **Hình quán / 4 mèo:** từ Tiêu đề bấm vào game ▸ vào **Quán** ▸ nhìn mèo đi lại, nền sàn/tường. Khách thường đi vào quán sau khoảng nửa phút. Mèo đứng thẳng, không bị cắt, không nổi lên khỏi mặt sàn; bấm nút **Xây dựng** xem 5 loại nội thất.
3. **Âm thanh:** Tiêu đề: nghe `bgm_title`, bấm nút loa góc trên-phải để tắt/bật tiếng. Vào Quán: nghe `bgm_restaurant`, bấm một nút nghe `ui_click`, khách trả tiền nghe `coin_pay`. Mini game (Quán ▸ khách iconic) nghe nhạc mini game và tiếng ô. Trận: Màn chơi ▸ chọn màn ▸ nghe `battle_start`, `hit_light`, `unit_down`. Gacha: quay nghe `gacha_pull`, lật nghe `gacha_reveal_*`. Menu ▸ mục **Âm thanh**: kéo thanh Nhạc/Hiệu ứng thử to nhỏ.
4. **Hiệu ứng:** thắng một màn (hạt giấy màu), lên cấp (hạt rơi quanh hộp), mua nâng cấp, đặt nội thất.
5. **Chữ truyện:** Cốt truyện ▸ thẻ **Màn đánh** (đã mở các màn bạn thắng) ▸ bấm **Xem** đọc đoạn; hoặc đánh thắng 1 màn mới, quay về Bản đồ sẽ hiện popup "Cốt truyện mới" (Xem / Huỷ). Khách quen: Cốt truyện ▸ thẻ khách (đoạn mở theo mức thân thiết).
6. **Console lỗi:** cửa sổ **Console** (Window ▸ General ▸ Console): không được có dòng **đỏ** mới. Có dòng đỏ chứa "Missing art" hoặc "NullReference" thì chụp màn hình gửi 🔨.
7. Kiểm bản web (kích thước, âm trong trình duyệt) do 🔨 build và đo; **không** việc của user.

## 2.5 (e) CẢNH BÁO (đọc kỹ)
**1. Dựng lại scene Trận cờ xoá gán tay trong scene đó.** Scene **Quán không còn lệnh dựng lại** (D-023, menu Rebuild Restaurant Scene đã xoá): gán hình tay trong `Restaurant.unity` và prefab trong `UI/Prefabs/new/Restaurant/` là **an toàn**. `ChessBattle.unity` do 🔨 dựng từ code (`ChessBattleBuilder`) khi đổi bố cục trận; **Setup Project** chỉ dựng scene nào chưa có. Lệnh **Rebuild Title Scene** đã bị xoá (D-022 bước 4, 2026-12-17): Tiêu đề có animation user tự làm mà builder không dựng; **Setup Project** chỉ dựng Tiêu đề khi chưa có scene. Mọi thứ **bạn gán tay trong scene** (hình vào `Image`/`SpriteRenderer` của đối tượng trong Hierarchy, vị trí kéo tay, chữ sửa trong scene) **mất**. Ai chạy các lệnh này: 🔨 (khi sửa tính năng) và 👑/🧭 (khi build bản web). Hỏi 🧭 trước khi gán hình trong scene; mặc định **đừng làm** (xem 2.1c).
**2. Cái gì AN TOÀN, cái gì KHÔNG:**
| Nằm ở | Ví dụ | Dựng lại scene có mất không |
|---|---|---|
| **Asset** (file `.asset`/`.png`/`.prefab` trong Project) | `SoundBank_PH.asset` (clip), `FxBank_PH.asset` + prefab `Fx*_PH`, file PNG trong `Art/Restaurant/`, `StoryScript` truyện (20 + 12), `char_*.asset` (Portrait, Battle Sprite), `Customer_*`/`Iconic_*` (Sprite), `Dish_*`/`Upgrade_*`/`ChessSkill_*` (Icon), `ch0_*.asset` (Map Sprite) | **An toàn.** Code dùng `GetOrCreateAsset` (không ghi đè asset đã có) và `AudioBuilder` ghi rõ "không bao giờ xoá clip đã gán" (🔨 kiểm lại trước khi làm hàng loạt) |
| **Scene Trận cờ** (`ChessBattle.unity`; Quán và Tiêu đề không bị dựng lại) | hình gán vào đối tượng UI `_PH`, vị trí/kích thước đối tượng UI, hình gán tay vào mèo trong scene | **MẤT** |
| **Scene trỏ tới asset** | scene giữ liên kết tới `SoundBank_PH` và `FxBank_PH` | lệnh dựng **nối lại đúng asset đó** nên clip trong asset vẫn còn |
**3. Đổi tên file `Xxx_PH_*.png`** thành `Xxx.png` (bỏ `_PH` và kích thước) là **được** từ Hình-1; sai tên gốc (gõ nhầm chữ) thì lệnh dựng không thấy file và rơi về `_PH` (hoặc báo "Missing art" nếu đã xoá `_PH`).
**4. Không sửa/xoá `.meta`.** Đổi tên, di chuyển, xoá file **trong cửa sổ Project của Unity** (chuột phải ▸ **Rename**/**Delete**, hoặc phím F2/Delete). Xoá trong Explorer để lại `.meta` mồ côi và gãy liên kết.
**5. Xoá `_PH` cũ sau khi thay:** chỉ xoá khi (a) hình thật đã thay xong hoàn toàn, (b) đã kiểm 2.4 không còn lỗi "Missing", (c) 🔨/🧭 xác nhận lệnh dựng không còn tìm tên `_PH` đó. Làm trong Unity: chọn file ▸ chuột phải ▸ **Delete**. Hình tạm sau khi thay: luật dự án là xoá (CLAUDE.md).
**6. Đặt tên đúng:** hình thật (không phải `_PH`) đặt tên tiếng Anh, không dấu cách, không dấu tiếng Việt; hình cần thế thân cùng chỗ giữ đúng tên + kích thước như mục 2.1.
**7. Đừng sửa code, đừng sửa `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`.** Chỉ mở các asset ở trên.
**8. Commit và push chỉ do 📋 Thư ký làm** (không tự `git commit`/push, không gọi kênh khác làm). Xong một nhóm việc thì báo 📋 danh sách file đã đổi (xem Project ▸ chuột phải ▸ **Show in Explorer**; hoặc nhờ 📋 chạy `git status`).
**9. Bản quyền hình/âm:** chỉ dùng thứ do chính bạn làm/mua hoặc gói có giấy phép cho phép dùng thương mại và đăng web; ghi nguồn + giấy phép vào `docs/release/credits.md` (nhờ 🎨/📋). **Không** dùng hình cắt từ game/ảnh người khác, **không** dùng hình AI tạo ra nếu chưa kiểm điều khoản.
**10. Đã làm (đợt Hình-1):** (a) thư mục `Art/UI` + trình nhập + dựng scene tự nhặt hình UI theo tên; (b) trình nhập tự động cho `Audio/Sfx` và `Audio/Music`; (c) ô hình cho 15 nội thất (`Furniture_<id>_r0/_r1.png`); (d) tên thật (`BushBlue.png`) được ưu tiên hơn `BushBlue_PH_*.png`. Sau khi thả hình vào `Art/UI` hoặc `Art/Restaurant`, **nhờ 🔨 dựng lại scene** mới thấy; hình trong asset dữ liệu (2.1b) và âm thanh thì thấy ngay.
**11. Chưa đo:** dung lượng/hiệu năng bản web khi có hình UI thật (🔨 đo sau khi user giao hình).

## 2.6 Làm theo thứ tự này (gợi ý)
1. Đọc 2.0 và 2.5. Chốt nguồn hình/âm với 🧭 (hỏi user nếu chưa).
2. **4 mèo** (BẮT BUỘC, bản quyền): mục 2.1 cách A. Kiểm 2.4 bước 2.
3. Nhạc nền 4 bài + tiếng P0 (cột "BẮT BUỘC" ở 1.3): mục 2.2. Kiểm 2.4 bước 3.
4. Chữ 20 đoạn màn đánh: mục 2.3. Kiểm 2.4 bước 5.
5. Hình quán còn lại (sàn, tường, cổng, nội thất): mục 2.1.
6. Hình nhân vật/khách/chương trong asset dữ liệu: mục 2.1b.
7. Báo 🧭 và 📋; 📋 commit.
8. Hình UI: thả vào `Art/UI` (mục 2.1c), nhờ 🔨 dựng lại scene.

## 2.7 Nguồn tham chiếu
- Hình thật chi tiết: [2026-12-10-art-replacement-list-design.md](../superpowers/specs/2026-12-10-art-replacement-list-design.md).
- Âm thanh/FX chi tiết: [2026-12-10-audio-fx-design.md](../superpowers/specs/2026-12-10-audio-fx-design.md).
- Nháp truyện: [2026-12-10-battle-story-lines-draft.md](../superpowers/specs/2026-12-10-battle-story-lines-draft.md).
- Quy ước `_PH`, lệnh Unity, dung lượng build: [unity-workflow.md](unity-workflow.md).
