# Thiết kế game

> **Đọc khi:** làm hoặc sửa gameplay (gacha, quán, combat, nâng cấp, AFK), cân bằng số liệu.
> **Cập nhật khi:** user chốt hoặc đổi một luật chơi. Ý tưởng tổng ở [vision](../vision/vision.md); kiến trúc code ở [structure](../project/structure.md).

Mục ghi *khởi điểm* là giá trị tạm để bắt đầu cân bằng, đặt trong ScriptableObject để chỉnh không cần sửa code.

## Tiền tệ

| Loại | Nguồn | Dùng để |
|---|---|---|
| Coin | Khách trả tiền ở quán, lên cấp người chơi, quà khách quen; **server giữ** | Nâng cấp nhân vật, mua nội thất |
| Item | Thưởng màn chơi, Hộp quà; server giữ, vào Kho đồ tới trần, phần dư vào thư | Công thức, nguyên liệu, mảnh nhân vật… theo [spec Item](../superpowers/specs/2026-12-23-kattery-item-inventory-design.md) |
| Gem | Thưởng màn chơi; [Nhiệm vụ](#nhiệm-vụ) (Online đợt 3); Hộp quà trong Hộp thư (Online đợt 4; loại quà: Gem, Coin, Item); sau 31/12: mua trong game, quảng cáo thưởng ([Kiếm tiền](#kiếm-tiền)) | Quay gacha |

**Kattery v2 (2026-12-23):** đã bỏ Material, thuốc EXP và AFK; 6 nâng cấp quán cũ ngừng bán (cấp đã mua vẫn có tác dụng). Coin, Item, EXP và cấp nhân vật do server giữ, máy chỉ chép lại ([spec Item](../superpowers/specs/2026-12-23-kattery-item-inventory-design.md)).

**Kho đồ và thư vượt trần** (user chốt 2026-12-23, [spec Item](../superpowers/specs/2026-12-23-kattery-item-inventory-design.md) 6.2–6.3): tổng nguyên liệu trong Kho có trần (*khởi điểm* `IngredientCap` = 50, số tạm); đồ không tính trần (mảnh, vé…) luôn vào hết. Thưởng vượt trần không mất: phần dư gom **một** thư "Kho đầy: thưởng còn giữ" trong Hộp quà, không hết hạn. Nhận thư thì cộng tới trần, phần chưa vào được ở lại thư. Kho đồ mở từ icon ở màn quán. Cấp nhân vật chỉ tốn Coin, trần Lv20 (`CoinPerTargetLevel` = 100, số tạm).

**Online** (user chốt 2026-11-13, [spec Online](../superpowers/specs/2026-11-13-online-design.md)): phải có mạng mới chơi được. Từ Online đợt 2, Gem, nhân vật, mảnh, nâng sao, gacha, thể lực, vào trận và thưởng màn do **server** tính và ghi (chống gian lận mức 2). Quán vẫn mô phỏng trên máy; Coin quán gộp 30 giây rồi báo server cộng (có trần). Coin, Item, cấp người chơi và cấp nhân vật do server giữ từ Kattery v2 (2026-12-23), sớm hơn mốc sau 31/12 của [D-016](../decisions/decisions.md).

## Nhân vật

- Có được từ gacha. Mỗi nhân vật có một class cờ, chỉ số trận cờ (Máu, Tấn công, Chí mạng; bỏ Thủ và Tốc độ, user chốt 2026-12-24) và chỉ số quán (nấu, phục vụ, thu ngân; hiện không đổi tiền). **Không còn khái niệm "nhân viên"** (user chốt 2026-12-04, [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)): nhân vật của người chơi tự đi vào quán để ngắm, người chơi chọn ai vào (tối đa 5, user chốt 2026-12-04). Họ chỉ có một chức năng trong quán: xử lý sự cố/tình huống.
- Độ hiếm: R, SR, SSR.
- Một nhân vật có thể vừa ở đội chiến đấu vừa ở trong quán (user chốt 2026-12-03, thay luật "chỉ ở một nơi"). Đưa vào đội hay vào quán không gỡ họ khỏi bên kia.
- **Danh sách nhân vật** (user chốt 2026-12-04, [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)): icon là ảnh nhân vật, viền màu độ hiếm, một dòng chữ ở đáy icon (mặc định tên; user bổ sung 2026-12-04); **chấm đỏ chỉ khi nhân vật đủ mảnh nâng sao** (nâng level không có chấm; user chốt 2026-12-04, đảo chấm level), hiện trên icon và trên tab Nhân vật của thanh nav (không đưa vào Alerts). Lưới **4 icon mỗi hàng**, icon kéo rộng ngang để lấp hàng (user chốt 2026-12-04, [spec đợt 2](../superpowers/specs/2026-12-04-ui-round2-design.md)). Nút Lọc hai tab: tab 1 sắp xếp theo rarity, ngày nhận, tên, level, nâng sao được (kèm lọc rarity và "chỉ nâng sao được"); tab 2 chọn thông tin trên icon (tên, level hoặc sao). Tuỳ chọn lưu trong `PlayerSave`, Reset xoá.
- **Đội hình trận cờ** (user chốt 2026-12-24, thay luật đội 5 người và 3 hàng vị trí): tối đa 6 chỗ, Hậu chiếm 2 chỗ và tối đa 1, bắt buộc đúng 1 Vua và ít nhất 1 quân khác, không trùng nhân vật. Người chơi tự xếp quân vào 2 hàng của mình và thấy sẵn quân địch. Quán vẫn tối đa 5 người, không đổi.
- **Class cờ** (user chốt 2026-12-24, thay 5 class cũ): Vua, Hậu, Xe, Tượng, Mã, Tốt; quyết định cách đi. Đặt trong `CharacterDefinition` cùng Máu, Tấn công, Chí mạng cấp 1, 3 Kĩ năng, 1 Ulti và phong cấp. Mỗi class có khoảng chỉ số chuẩn trong `ChessConfig`: nhân vật ngoài khoảng chỉ bị cảnh báo ở Inspector.
- Game mới được cấp sẵn một ít tiền và vài nhân vật, chỉ một lần.
- **Nhân vật trùng** (user chốt 2026-10-31): quay ra nhân vật đã có thì nhận **mảnh** của nhân vật đó, không đổi kho nhân vật. Số mảnh theo độ hiếm, *khởi điểm* R/SR/SSR đều **1**, đặt trong banner SO. Mảnh nằm trong save (qua `Roster`) và bị Reset Save Data xoá. Màn Gacha chỉ hiện số mảnh nhận được ở mỗi lượt, chưa có màn kho.
- **Số sao khởi điểm** (user chốt 2026-10-31): mỗi nhân vật có số sao khởi điểm 1..5 đặt trong `CharacterDefinition`, mẫu R = 1, SR = 2, SSR = 3, chỉnh riêng từng nhân vật.
- **Nâng sao** (user chốt 2026-11-08, [spec](../superpowers/specs/2026-11-08-star-up-design.md)): tiêu mảnh của chính nhân vật đó, mỗi lần 1 sao, tối đa 5★. Giá theo sao đích, không theo độ hiếm, *khởi điểm* lên 2★/3★/4★/5★ tốn **2/4/6/8** mảnh, đặt trong `StarConfig`. Mỗi sao đã nâng (trên sao khởi điểm) cộng **10%** chỉ số gốc vào Máu và Tấn công (*khởi điểm*); Chí mạng và chỉ số quán không đổi (user chốt 2026-12-24). Đã 5★ thì mảnh vẫn được cộng và để dành, chưa có chỗ tiêu. Nâng ở màn Nhân vật. Reset Save Data xoá sao đã nâng cùng mảnh.
- Cấp nhân vật: xem mục [Cấp người chơi và cấp nhân vật](#cấp-người-chơi-và-cấp-nhân-vật). Chưa thiết kế: chỗ tiêu mảnh dư ở 5★; trang bị và nâng skill (sau 31/12, ghi ở [ý tưởng](ideas.md)).

## Cấp người chơi và cấp nhân vật

User chốt 2026-11-21 ([spec](../superpowers/specs/2026-11-21-character-level-design.md), [D-016](../decisions/decisions.md)). Số tính lại 2026-12-26 cho bản demo theo [spec hành trình](../superpowers/specs/2026-12-26-kattery-demo-journey-design.md) mục 5; nằm trong `LevelConfig`, sửa bằng Inspector.

- **Cấp người chơi:** tối đa **30**. EXP người chơi = **thể lực đã trừ khi vào trận thành công** (màn đánh 10; màn cốt truyện không tốn thể lực nên không cho EXP; thua hay bỏ cuộc vẫn tính vì thể lực đã trừ). EXP mỗi bậc đọc từ bảng `_expToNext` (10, 10, 10, 40, 60, 80, 100, 120, 140, rồi `180 + 20 × (cấp − 10)`; tổng 7.970); đủ EXP ở cấp tối đa thì bỏ phần dư. Lên cấp nhận **`200 × cấp mới` Coin** cho từng cấp đạt được và **lọ EXP** (cấp 2–10: 1 lọ vừa, 11–20: 2 lọ vừa, 21–30: 1 lọ lớn; không có Gem). Thanh Lv + EXP hiện ở màn Nhân vật, và popup khi lên cấp ghi Coin, lọ được thưởng và thứ vừa mở.
- **Cấp nhân vật:** mọi nhân vật bắt đầu Lv1, trần **20 → 30 → 40**, không phụ thuộc cấp người chơi. Lên cấp T cần `20 × T` EXP từ **lọ EXP** (nhỏ 20, vừa 100, lớn 500) và 3 Coin mỗi EXP; server kiểm, trừ và giữ EXP dư. Vượt trần bằng **thăng cấp**: 20 → 30 tốn 1 Đá thăng cấp I + 2.000 Coin (mở khi thắng 1-10), 30 → 40 tốn 1 Đá II + 5.000 Coin. Màn hiện tại mỗi lần bấm nâng 1 cấp; màn bỏ nhiều lọ và nút Thăng cấp làm ở phiên H-b. Nút mờ kèm lý do khi thiếu lọ, thiếu Coin hoặc đã tới trần.
- **Chỉ số** (user chốt 2026-12-24, bỏ Thủ và Tốc độ): Máu và Tấn công cộng dồn phần trăm với sao: `gốc × (100 + 10 × lầnNângSao + 2 × (cấp − 1)) / 100` (làm tròn nửa lên), màn Nhân vật hiện đúng số quân cờ có khi vào trận; Chí mạng và chỉ số quán không đổi. Cấp hiệu lực = `min(cấp đã lưu, cấp người chơi, 20)`, nên chỉ số không bao giờ vượt trần.
- **Mở khoá tính năng** ([spec hành trình](../superpowers/specs/2026-12-26-kattery-demo-journey-design.md) mục 3): bảng ở `Core/Data/new/FeatureUnlockConfig.asset`, theo cấp người chơi hoặc theo màn đã thắng; server tự từ chối lệnh của tính năng chưa mở. Nút chưa mở thì tối, bấm vào báo cách mở (`FeatureGate`, `GateButton`); vừa mở thì có chấm đỏ tới lần bấm đầu.
- **Người chơi mới** có Cát (Vua) và nữ chính (Mã, tên tạm); hai con này không có trong gacha.
- **Quy tắc chi phí chung:** cấp tốn lọ EXP và Coin; sao tốn mảnh (Item nhóm Fragment).
- **Nơi lưu:** EXP người chơi và cấp nhân vật nằm ở **server** (`ServerState`); `PlayerSave` chỉ giữ bản chép. Reset Save Data xoá hết.
- **Giao diện:** màn Nhân vật là danh sách thẻ (có nhãn Lv); bấm thẻ mở panel chi tiết có hai tab **Cấp** (xem trước → sau, nút Nâng cấp) và **Sao** (nâng sao như cũ), mũi tên ‹ › chuyển nhân vật, nút Quay lại.

## Quán
> **ĐÃ LÀM (Phiên 1–5c, 2026-12-10; 5c: ô Cốt truyện mở, hub Battle/Characters/Regulars/Events, popup "Cốt truyện mới!" mọi mức, cờ đã xem `AffinityEntry.StorySeen`: khách đến bốc 10% iconic / 20% sự kiện / 70% thường; cốt truyện khách quen là `StoryScript` phát bằng `StoryPlayerPopup`, xem lại ở Hồ sơ khách; số cân bằng và câu chữ cốt truyện còn chờ user duyệt):** [spec thiết kế lại quán](../superpowers/specs/2026-12-09-restaurant-redesign-design.md) thay phần Chất lượng (3 phần 40/40/20 → 9 mục nhỏ thang 100, điểm chung = trung bình, ảnh hưởng khách đến, kiên nhẫn khách thường và bonus thưởng chơi thật), **bỏ hẳn sự cố "!"** và việc nhân vật trong quán tự xử lý sự cố, thêm khách iconic (mini game, độ thân thiết) và khách sự kiện, nâng cấp Tốc độ/Khu chờ/mở món theo cấp người chơi, sàn mở rộng 8×8 → 16×16 theo cấp, **và đổi sàn từ hình thoi → hình bình hành → hình chữ nhật nghiêng theo `restaurant-layout-catmart-shell-en.webp` (user chốt 2026-12-09; cổng trên, khu nấu trái, sân sau dưới/phải; spec mục 5.6, thay quyết định 2026-11-21)**. Ba khách quen đã có: Cô Mai (Lật hình), Chú Tư (Nối cặp), Thầy Khoa (Wordle tiếng Anh), kèm Hồ sơ khách quen. Dòng cũ về Chất lượng và Sự cố bên dưới mâu thuẫn spec thì spec thắng.

- Tự chạy: khách đến ngẫu nhiên, nhân vật trong quán tự đi lại; người chơi chọn ai vào quán (popup "Xếp nhân vật" mở từ **Menu quán**, user chốt 2026-12-05, theo ảnh Princess Connect) và mua nâng cấp. Có nút mắt Ẩn/Hiện HUD ở **trên-phải, cạnh Alerts** để ngắm quán (user thêm 2026-12-04, đổi chỗ cùng ngày). **HUD quán** (user chốt 2026-12-04, [spec đợt 2](../superpowers/specs/2026-12-04-ui-round2-design.md)): thanh level người chơi cạnh avatar; Thể lực/Coin/Gem hiện icon + số (Vật liệu chỉ hiện ở trang Nâng cấp, user chốt 2026-12-05), giữ nút `+` để mua (user duyệt 2026-12-04); ngay dưới thanh level là thanh chất lượng chỉ có 5 sao (+ cảnh báo, thu nhập), không còn dòng Phục vụ/Bỏ về/Chất lượng X/100 (số đó chỉ xem trong popup Chất lượng). **Kho** của chế độ Xây dựng chỉ liệt kê món đã sở hữu. **Toàn màn immersive** trên Android: game tự ẩn thanh trạng thái và thanh điều hướng, vuốt mép mới hiện tạm (user thêm 2026-12-04). **Khung nhìn mặc định** to hơn (cỡ camera 3,3 ở màn rộng, user duyệt 2026-12-04). Không còn nút/trang Nhân viên (user chốt 2026-12-04, [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)).
- Có hình: khách và nhân vật đi lại trong quán. Logic tách khỏi hình.
- Vẫn chạy khi người chơi đang đánh trận.
- **Bố cục màn quán** (user chốt 2026-11-01, **đổi 2026-11-21: sàn hình thoi**): ba ảnh `ReferenceImages/restaurant-layout-*` cho vườn, HUD và cột nút; sàn là **hình thoi 10×10 ô**, một mặt sàn liền (`FloorSurface_PH_1280x640`, thay hình được; lưới ô chỉ hiện ở Build, user chốt 2026-12-05), hai tường sau, camera kéo được, mẫu `restaurant-room-isometric-en.jpg`. Bàn, bếp, thu ngân đứng trên lưới, di chuyển và xoay được. Chi tiết: [spec Vẽ lại quán + Nội thất](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md) (đã làm, nhánh `feature/restaurant-tilemap`); [spec Restaurant mục 5.1](../superpowers/specs/2026-11-01-restaurant-design.md#51-màn-quán-restaurantunity) là hiện trạng tới khi làm xong.
- **Nội thất** (user chốt 2026-11-21..23, [spec](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md), đã làm Task 1–4): mua bằng **Coin** ở Cửa hàng (Mua cất kho / Mua và đặt), cất ở Kho, đặt/xoay/cất trên lưới 8×8 bằng cách kéo trên sàn. Mỗi món trang trí có điểm; tổng điểm món đang đặt (trần 20) là một phần của Chất lượng quán. Bản 31/12 chỉ có hai món thử (chậu cây, kệ); không bán lại, không bộ cài sẵn (mức đầy đủ), không nhiều tầng. Nút **Quản lý** gộp Nhân viên, Nâng cấp, Cửa hàng, Kho. Server giữ danh sách nội thất đã mua (tổng số từng món, `FurnitureBought`); máy chép lại, không tự cộng (Kattery v2, spec Item 7.3).
- **Dây chuyền** (user chốt 2026-11-01): khách vào, ngồi bàn, **nấu**, **phục vụ** bưng ra, ăn (không cần ai), **thu ngân** thanh toán, về. Thời gian một việc = thời gian gốc × 100 / (100 + chỉ số), chỉ số chỉ làm nhanh hơn, không đổi giá món. Mỗi trạm khởi điểm 1 ô, bàn khởi điểm 3 (nâng cấp tăng). Trạm không có nhân viên chạy ở tốc độ gốc (chỉ số 0), không dừng (user chốt 2026-12-03, [spec](../superpowers/specs/2026-12-03-staff-auto-design.md)).
- **Kiên nhẫn:** hai lần chờ có hạn (từ lúc đến tới khi có món; từ lúc ăn xong tới khi trả tiền xong). Quá hạn thì khách bỏ về **không trả tiền**.
- **Quán không có người** thì trạm chạy tốc độ gốc, không đứng yên (user chốt 2026-12-03). Không có "chủ quán làm thay". Nhân vật trong quán vẫn có thể ở đội chiến đấu cùng lúc. **Cân bằng thu nhập (user chấp nhận 2026-12-04):** nhân vật trong quán chỉ giúp tự xử lý sự cố; thu nhập, chỉ số và số người trong quán không đổi tiền (nút cổ chai là khách đến, đã đo bằng mô phỏng thật, xem mục AFK). Nâng cấp ô trạm hiện KHÔNG đổi thu nhập (chờ user quyết giữ hay bỏ).
- **Nâng cấp** (**ĐÃ NGỪNG BÁN từ Kattery v2, 2026-12-23**: cấp đã mua vẫn có tác dụng, Material đã bỏ; phần dưới giữ để tra lại) (user chốt 2026-11-01): sáu loại, mọi cấp tốn cả Coin và Material, không có điều kiện cần có trước: Bàn (5 cấp, 3 → 8), ba loại ô trạm nấu/phục vụ/thu ngân (2 cấp mỗi loại, 1 → 3; trước gọi là ô nhân viên), Biển hiệu (5 cấp, khách đến nhanh hơn), Thực đơn (5 cấp, giá món cao hơn). Số khởi điểm ở [spec Restaurant](../superpowers/specs/2026-11-01-restaurant-design.md#34-sáu-nâng-cấp-mẫu). UI nâng cấp hoàn chỉnh do người khác làm, `TODO(user)` gửi mô tả; công thức nấu ăn và đồ trang trí là ý tưởng chưa thiết kế, `TODO(user)`.
- **Chất lượng quán** (user chốt 2026-11-01): thang 100 điểm, 20 điểm là 1 sao, chỉ ảnh hưởng AFK, không ảnh hưởng tiền khi chơi thật. Gồm ba phần: Chuyên cần và Xử lý sự cố mỗi phần tối đa 40 điểm, Trang trí tối đa 20 điểm (user chốt 2026-11-21 khi thêm nội thất; trước đó hai phần 50 + 50; 🔨 chưa làm):
  - **Chuyên cần:** 40 × trung bình của **7 ngày trọn vẹn gần nhất** (hôm qua trở về trước) của min(1, thời gian ở màn quán trong ngày / 5 phút). Vì Lobby là màn quán và các màn khác là popup phủ lên quán ([luồng màn](screen-flow.md)), "ở màn quán" là **mọi lúc trong game trừ trong trận**; app vào nền thì không tính (user chốt 2026-11-09). **Hôm nay không được tính**, nên chơi hôm nay chỉ tăng chất lượng từ ngày mai. Vắng ngày thứ 2 mới bắt đầu giảm, tối đa sau 7 ngày. Kiểu quest tuần: quà AFK thấp là cái giá của việc không chăm.
  - **Trang trí:** tổng điểm trang trí của nội thất đang đặt trên sàn, tối đa 20 (mục Nội thất ở trên).
  - **Xử lý sự cố:** 40 × trung bình điểm của 10 sự cố gần nhất (kịp 1, trễ 0,5, bỏ lỡ 0, chưa có 0).
> **Đổi tên 2026-12-04:** mọi chỗ dưới đây ghi "nhân viên" nay hiểu là **nhân vật trong quán** (luật không đổi, chỉ bỏ khái niệm và màn Nhân viên; [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)).
- **Sự cố** (user chốt 2026-11-01): chỉ xuất hiện khi người chơi đang ở màn quán, tối đa 1 sự cố cùng lúc, cách nhau khoảng 60–120 giây. Biểu tượng "!" trên một trạm, bấm một lần để xử lý: trong 8 giây là kịp, trong 20 giây là trễ, quá là bỏ lỡ. Chưa xử lý thì trạm đó đứng yên. **Đổi 2026-12-03: quán có ≥1 nhân viên thì sự cố tự được xử lý sau một độ trễ ngắn hơn 8 giây (nhiều nhân viên thì nhanh hơn, tính là "kịp"); người chơi vẫn bấm để xử lý ngay. Quán 0 nhân viên: chỉ người chơi xử lý được. Không còn điều kiện "vai đó có người"** ([spec](../superpowers/specs/2026-12-03-staff-auto-design.md)). Mở popup toàn màn (Gacha, Nhân vật, bản đồ…) **vẫn sinh sự cố**, nhưng đồng hồ 8/20 giây chỉ chạy khi đang ở Lobby không có popup; trạm đó đứng yên tới khi xử lý; sự cố hiện trong nút Thông báo (user chốt 2026-11-09, thay luật "mở popup thì không sinh sự cố mới"). Ngoại lệ: trang Nhân viên, Nâng cấp, Chất lượng của quán và popup thu AFK vẫn **chặn sinh** sự cố mới như cũ (user chốt 2026-11-09, [spec UI hub](../superpowers/specs/2026-11-09-ui-hub-design.md)). Vào trận là rời màn quán. Rời màn quán hoặc app vào nền khi sự cố đang chạy thì sự cố bị huỷ, không tính điểm, trạm mở lại. Loại sự cố có lựa chọn xử lý để dành làm sau.
- **Thời tiết** (user chốt 2026-11-21, [spec](../superpowers/specs/2026-11-21-weather-design.md), đã làm, chờ merge): chỉ có mưa, chỉ có hại. Mưa kéo dài **10 phút** theo giờ thật (ra nền, tắt app vẫn tính) và làm khách đến thưa một nửa; không ảnh hưởng AFK, sự cố, chất lượng. Quay mưa mỗi 5 phút đang chơi; xác suất theo thời gian **chơi liên tục** (cộng thời gian ở tiền cảnh): dưới 15 phút 0%, 15–90 phút 5%, 90–180 phút tăng dần lên 15%, từ 180 phút cộng 15% mỗi lần quay, trần 90%. Ra nền từ 10 phút trở lên hoặc mưa tạnh thì tính lại từ 0. Trạng thái lưu ở `PlayerSave` (máy giữ).

## AFK

> **ĐÃ BỎ (Kattery v2, 2026-12-23):** vắng mặt không còn cộng gì; code nằm trong `old/`, không biên dịch. Phần dưới giữ để tra lại.
> **ĐÃ LÀM (Phiên 3, chờ user duyệt số):** user muốn bỏ hệ số chất lượng trên AFK (hệ số cố định, gợi ý 0,3), mở game vắng ≥5 phút hiện popup báo cáo và tự cộng ví, bỏ nút Thu AFK; trần 12 giờ giữ. Chi tiết: mục 7 của [spec thiết kế lại quán](../superpowers/specs/2026-12-09-restaurant-redesign-design.md). Nếu luật dưới đây mâu thuẫn mục 7 của spec thì spec thắng.

Quán gần như tự động, nên AFK phải **kém hơn chơi thật**, để người không vào game không có tài nguyên ngang người cày.

- **Khi nào tích:** từ lúc app vào nền hoặc tắt đến khi mở lại. Trong game thì quán chạy thật, không tích AFK.
- **Trần:** 12 giờ tích lũy. Đầy thì dừng, **phải thu thập mới tích tiếp**.
- **Chưa thu thập mà thoát lại:** phần cũ vẫn giữ, tích tiếp đến khi đủ 12 giờ tổng cộng.
- **Chỉ cho Coin.** Material và Gem chỉ đến từ chiến đấu.
- **Tỉ lệ** (user chốt 2026-11-01, thay hệ số 0,3 cố định cũ): AFK/giây = **thu nhập lý thuyết** × **hệ số theo chất lượng**. Hệ số chạy liên tục từ **0,1** (0 điểm) đến **0,5** (100 điểm), *khởi điểm*, đặt trong `RestaurantConfig` cùng với số giờ tối đa. Hệ số tối đa luôn nhỏ hơn tỉ lệ thu nhập thật so với lý thuyết, nên AFK luôn thấp hơn chơi thật.
- **Thu nhập lý thuyết** là cận trên của mô phỏng, tính bằng công thức nút cổ chai từ nhân viên và nâng cấp ([spec 4.2](../superpowers/specs/2026-11-01-restaurant-design.md#42-thu-nhập-lý-thuyết-incomecalculator-hàm-tĩnh-thuần)), không ngẫu nhiên. **Chốt lúc thoát game**, nên không lách được bằng cách xếp nhân viên giỏi ngay trước khi thu thập. Quán không có nhân viên: trạm chạy tốc độ gốc, không còn bằng 0; đã tính lại (2026-12-03): cận trên nút cổ chai bị giới hạn bởi tốc độ khách đến nên **không đổi theo số nhân viên (0–5)**; chỉ khác là người chơi chưa xếp nhân viên giờ cũng kiếm đủ và tích AFK (trước đây 0). Đã đo bằng mô phỏng thật (2026-12-03, `RestaurantSimulation` 240 phút × 4 seed, 0/1/3/5 nhân viên, chỉ số 0/20/50, cấp khởi điểm và tối đa): đạt 100% cận trên (khởi điểm 5616 Coin/giờ, tối đa 14278 Coin/giờ), khách bỏ về 0%. Nút cổ chai luôn là khách đến, nên chỉ số và số nhân viên không đổi thu nhập; nhân viên chỉ giúp tự xử lý sự cố. **User chấp nhận 2026-12-04.** Ghi nhớ: nâng cấp ô trạm hiện KHÔNG đổi thu nhập (chờ user quyết giữ hay bỏ).
- **Hệ số chất lượng tính lúc thu thập**, không phải lúc thoát. Nhờ vậy vắng nhiều ngày thì quà giảm (xem Chuyên cần ở mục Quán).
- **Thu thập:** người chơi tự bấm, tiền vào ví và bộ đếm về 0. Mở lại màn quán sau khi vắng từ 5 phút thì hiện popup thu thập; nút "Thu AFK" còn trên màn quán khi có Coin chờ. Thu mà lưu không được thì Coin vẫn vào ví nhưng người chơi được báo "chưa lưu được dữ liệu" (ở popup lẫn nút), game thử lưu lại ở lần lưu sau. Bấm thẻ sao ở màn quán mở popup chất lượng (chuyên cần 7 ngày, hôm nay, sự cố, hệ số AFK).
- **Đồng hồ:** thời gian âm (đồng hồ bị lùi) tính là 0. Từ Online đợt 1, AFK tính theo **giờ server**, nên chỉnh giờ máy không lách được (user chốt 2026-11-13, [spec Online](../superpowers/specs/2026-11-13-online-design.md)). Trước đó, chỉnh đồng hồ tiến để gian lận được chấp nhận, vì có trần 12 giờ.
- **Quán chưa kiếm tiền khi thoát** (thu nhập bằng 0) thì thời gian vắng không tính vào trần, để không bị kẹt ở trần mà không có gì để thu.

Save cần lưu: thời điểm hoạt động cuối, thu nhập lý thuyết mỗi giây lúc thoát, số giây đã tích, số Coin lý thuyết đang chờ (chưa nhân hệ số chất lượng), cùng thời gian có mặt từng ngày và điểm 10 sự cố gần nhất cho chất lượng. Triển khai trong [spec Restaurant](../superpowers/specs/2026-11-01-restaurant-design.md).

## Chiến đấu

**Trận cờ 6×6** (user chốt 2026-12-24, thay chiến đấu theo lượt cũ và Combat 2; [D-024](../decisions/decisions.md)). Luật, bảng chiêu và số đầy đủ ở [spec Trận cờ](../superpowers/specs/2026-12-24-kattery-chess-battle-design.md); nhịp đòn và cutscene ở [spec game feel](../superpowers/specs/2026-12-25-kattery-chess-game-feel-design.md). Code chiến đấu cũ nằm trong `old/`, không biên dịch.

- **Lượt:** người chơi đi trước. Mỗi nước chọn 1 quân và làm đúng 1 việc: đi, ăn, dùng 1 chiêu, hoặc nhập thành (nút riêng). Hết nước đi thì tự qua lượt.
- **Ăn quân:** bên ăn đánh trước, bên kia đánh trả nếu còn sống và không choáng. Hạ được thì chiếm ô, không hạ được thì về ô cũ. Máu không tự hồi trong trận.
- **Chiêu:** mỗi quân 3 Kĩ năng và 1 Ulti, không có nội tại. Hồi chiêu đếm theo số nước của bên mình; đầu trận Kĩ năng sẵn sàng, Ulti chờ 2 nước. Chiêu sát thương đánh thẳng, không bị đánh trả.
- **Sát thương:** `Tấn công × % chiêu × % tấn công × % nhận × 1,5 nếu chí mạng`, tối thiểu 1, chỉ dùng số nguyên để điện thoại, web và server ra cùng một số.
- **Thắng/thua:** thắng khi hạ Vua địch; thua khi mất Vua hoặc hết **50 lượt**. Không có sao theo màn, không có đợt quái.
- **Phe địch:** mỗi màn xếp riêng. Máu, Tấn công, Chí mạng của từng quân địch gõ thẳng ở `StageDefinition`, không theo khoảng class (user chốt 2026-12-25). AI có mức Dễ, Vừa, Khó.
- **Công cụ trong trận:** Auto và x2 (nhớ cho trận sau), tạm dừng, bỏ cuộc (tính thua, không hoàn thể lực).
- **Chống gian lận:** thắng thì máy gửi các nước đã đi, server chơi lại cả trận rồi mới trao thưởng. Trận đang đánh không được lưu: thoát giữa trận là bỏ trận.
- **Thưởng:** mỗi màn có thưởng cố định (mỗi lần thắng) và thưởng một lần (lần thắng đầu). Màn đã qua quét được bằng vé quét.

## Màn chơi

(user chốt 2026-11-02)

- MVP có **1 chương: 5 màn đánh và 2 màn cốt truyện** (7 màn), chia thành 3 chapter seed (3 + 3 + 1 màn, chapter cuối là trận thủ lĩnh). Màn mở theo thứ tự; màn đã clear luôn mở.
- **Màn cốt truyện** không thưởng, không tốn thể lực; hiện còn là nút giữ chỗ (bấm Tiếp tục là clear). Hội thoại thật (Chương 1: Péo, Hợp chất X, phe địch toàn tôm, boss Tôm Chúa) đã có spec, user chốt 2026-11-21: chiếu hội thoại rồi clear; thoại trước/sau ở một số trận đánh (1-5) chỉ tự chiếu một lần, thoại trước chiếu sau khi vào trận (thể lực đã trừ); xem lại ở ô Cốt truyện. Spec Cốt truyện: xem nhánh `docs/cot-truyen-spec`.
- Vào một màn đánh cần: màn đã mở, đủ thể lực, đội hình hợp lệ (xem [Nhân vật](#nhân-vật)). Thể lực bị trừ ngay khi vào, xem [Thể lực](#thể-lực).
- **Nhiều chương/chapter** (user chốt 2026-11-26, đã làm Task 1–4 trên `feature/chapters`: [spec](../superpowers/specs/2026-11-26-multi-chapter-design.md)): màn nhóm thành **chapter** (mỗi chapter một tiêu đề, một map, có thể hơn 5 nút), kết bằng một **trận thủ lĩnh**; chapter quãng nghỉ chỉ có màn truyện. Bản đồ là một màn duy nhất, người chơi đổi chapter bằng banner ◀ ▶ "Chương X · Chapter Y" ở góc trái dưới. Chapter sau mở khi màn cuối chapter trước clear (cùng luật mở theo thứ tự, không thưởng riêng khi clear chapter, không field save mới, server không đổi). Bản 31/12 cần tối thiểu 2–3 chapter của Chương 0. Mở khoá nhân vật thân mềm theo chapter: để sau ([ideas](ideas.md)).
- Chưa làm: độ khó Hard, tự tiến màn tiếp theo.

## Thể lực

(user chốt 2026-11-03, theo master plan mục 20.7, thay luật 2026-11-02; [D-008](../decisions/decisions.md). Luật mới so với [vision](../vision/vision.md), `TODO(user)` cập nhật vision)

- Tối đa **100**, hồi **1 điểm mỗi 5 phút theo giờ server** (từ Online đợt 1; trước đó theo giờ máy; user chốt 2026-11-13), **kể cả khi tắt game** (từ 0 lên đầy mất 8 giờ 20). Đầy thì không tích thêm. **Ngoại lệ (user chốt 2026-11-21, Online đợt 3):** thưởng Nhiệm vụ (nhận thể lực theo khung giờ) cộng thẳng được **vượt 100, tối đa 999**; đang từ 100 trở lên thì không hồi thêm, trừ khi vào trận kéo xuống dưới 100 thì hồi lại như thường.
- Mỗi màn đánh tốn **10**, kể cả màn boss; màn cốt truyện tốn 0.
- **Trừ một lần ngay khi vào trận hợp lệ**, và lưu ngay. Thua, bỏ cuộc, tắt app giữa trận đều **không hoàn**. "Thử lại" sau khi thua là một lần vào mới, trừ lại. Chỉ trừ sau khi mọi kiểm tra (màn, mở khoá, đội, cấu hình) đã qua, nên bị từ chối vào thì không mất thể lực. Nếu không lưu được thì không vào trận và không mất thể lực.
- Nút DEV "Đánh thử màn cờ" (panel Cài đặt) vào thẳng, không trừ thể lực và không có thưởng.
- Không mua thể lực bằng Gem, không có vật phẩm hồi thể lực. Nguồn thể lực khác hồi tự nhiên: thưởng Nhiệm vụ (khung giờ ngày).
- Đồng hồ chạy lùi thì không hồi và không mất thể lực. Từ Online đợt 1 tính theo giờ server, chỉnh giờ máy không đổi được thể lực; từ đợt 2 server trừ thể lực khi vào trận.
- Reset Save Data đưa thể lực về đầy.

## Gacha

- Banner có chi phí Gem cho 1 lượt và 10 lượt, tỉ lệ theo độ hiếm, ngưỡng đảm bảo. MVP có **1 banner**; bộ đếm đảm bảo lưu theo Id banner nên thêm banner sau không đổi save.
- Roll trên **server** từ Online đợt 2 (user chốt 2026-11-13, [spec Online](../superpowers/specs/2026-11-13-online-design.md)); trước đó roll trên máy. Server trừ Gem, trao nhân vật hoặc mảnh, ghi bộ đếm đảm bảo và lịch sử. Thiếu Gem thì không quay và không đổi gì; mất mạng giữa lúc quay cũng không đổi gì.
- Số *khởi điểm* (user chốt 2026-10-31), đặt trong banner SO: tỉ lệ **R 70 / SR 25 / SSR 5**; **100 Gem** một lượt, **900 Gem** mười lượt. Trong cùng độ hiếm, mọi nhân vật của banner có xác suất như nhau.
- **Đảm bảo SSR:** lượt thứ **50** kể từ SSR gần nhất chắc chắn ra SSR. Đếm theo từng banner, quay lẻ hay quay 10 đều tính từng lượt, về 0 khi ra SSR (kể cả trúng tỉ lệ thường), lưu trong save. Không soft pity. Ngưỡng 0 là tắt.
- **Đảm bảo quay 10:** lượt thứ 10 mà chưa có SR trở lên thì ra SR hoặc SSR (theo tỉ lệ SR:SSR). Bật/tắt trong banner.
- **Quay không đổi trạng thái dở dang:** banner sai cấu hình (ví dụ chi phí 0, độ hiếm có tỉ lệ mà không có nhân vật) bị từ chối thay vì thành lượt quay miễn phí. Roll xong mới trừ Gem, rồi mới trao nhân vật hoặc mảnh và lưu một lần. Trong một lần quay 10, bản thứ hai của cùng nhân vật đã là bản trùng.
- **Luồng hiển thị** (user chốt 2026-10-31): bấm Quay → cutscene thường 3,5 giây (chạm để bỏ qua) → từng nhân vật hiện lần lượt (artwork, tên, số sao, lóe sáng; chạm để sang nhân vật kế) → trang tổng. SSR luôn đứng cuối, mỗi SSR có cutscene riêng 2,6 giây **không bỏ qua được**, rồi lóe sáng như nhân vật khác. Quay 10 có nút Bỏ qua: tới SSR đầu tiên, hoặc tới trang tổng nếu không có SSR. Quay 1 cũng có trang tổng (1 icon). Trang tổng của Quay 10 là lưới 5 + 5 icon hiện lần lượt, có nút OK.
- **Quay tiếp:** không còn popup (user chốt 2026-12-03). Ngay tại màn kết quả tổng có hai nút: Cancel (trái, về trang roll) và Pull again (phải; user xác nhận lại 2026-12-04, bản code từng đặt ngược, kèm giá Gem, quay lại cùng số lượt vừa quay). Không đủ Gem thì nút Pull again xám và có dòng cảnh báo phía trên hàng nút.
- **Lịch sử quay** (user chốt 2026-12-04, [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)): 100 **lượt** gần nhất (mỗi nhân vật rút ra là một lượt; cũ hơn bị xoá, mới vào đầu), hiện **10 lượt/trang, tối đa 10 trang**, mỗi dòng giờ + ngày, rarity tô màu rarity, tên nhân vật. Lưu qua `PlayerSave`/`SaveService` (D-005), Reset Save Data xoá hết. Trang roll có nút Lịch sử mở popup chỉ đọc, mới nhất ở trang 1. Màn kết quả tổng (Total) neo hai nút ở đáy để nội dung không che nút.
- **Lượt quay miễn phí** (user chốt 2026-11-21, Online đợt 3): mỗi ngày (00:00 giờ Việt Nam theo giờ server) có **1 lượt Quay ×1 miễn phí**, chỉ ở banner được đánh dấu (hiện chỉ có 1 banner). Vẫn tính vào bộ đếm đảm bảo, lịch sử và việc ngày "Quay gacha 1 lần". Nút Quay ×1 đổi thành "Quay miễn phí" tới khi dùng.
- Nhân vật trùng thành mảnh: xem mục [Nhân vật](#nhân-vật). Thiết kế đầy đủ: [spec Gacha](../superpowers/specs/2026-10-31-gacha-design.md).

## Nhiệm vụ

(user chốt 2026-11-13, đổi 2026-11-21; Online đợt 3, [spec con đợt 3](../superpowers/specs/2026-11-21-online-3-design.md), [spec Online mục 5.10](../superpowers/specs/2026-11-13-online-design.md); đảo lại quyết định 2026-11-03 không lấy nhiệm vụ ngày/tuần của master plan.) Danh sách và thưởng là số *khởi điểm*, đặt trong `MissionCatalog` (SO), user sẽ thêm việc sau.

- **Nhiệm vụ ngày**, làm mới **00:00 giờ Việt Nam (UTC+7)** theo giờ server, giống nhau cho mọi người, server đếm: **Thắng 5 trận** ở chế độ bất kỳ (20 Gem), **Quay gacha 1 lần** (20 Gem; lượt miễn phí cũng tính), **Nâng lv một nhân vật** (khoá "Sắp có": game chưa có cấp nhân vật), **Nhận thể lực 00:00–12:00** và **Nhận thể lực 12:00–24:00** (mỗi khung nhận một lần, **100 thể lực**). Mỗi ngày tối đa 40 Gem + 200 thể lực.
- **Nhiệm vụ tân thủ**, một lần, hiện theo thứ tự, làm trước cũng tính, tổng **750 Gem**: Liên kết tài khoản (100), Đặt tên trong Hồ sơ (50), Xếp 1 nhân viên (50), Thắng màn đánh đầu tiên (100), Quay gacha lần đầu (50), Mua nâng cấp quán đầu tiên (50, đang khoá), Thu AFK lần đầu (50, đang khoá), Nâng sao một nhân vật (100), Thắng 10 màn đánh khác nhau, không tính màn cốt truyện (200). **User chốt 2026-12-04: bỏ "Xếp 1 nhân viên" vì hết khái niệm nhân viên, tổng còn 700 Gem.**
- **Nhận:** server trao thưởng, kiểm chưa nhận và đủ mục tiêu. Việc do máy báo (tên, nâng cấp, AFK, liên kết tài khoản) thì server tin số của máy nhưng giữ giới hạn một lần mãi mãi. **Nhận hết** theo tab đang mở.
- **Thể lực nhận thêm có thể vượt 100, tối đa 999**; phần dư mất, và khi lượt nhận làm mất phần nào thì hộp xác nhận hỏi lại trước khi nhận (user chốt 2026-11-21).
- Mở từ nút tròn Nhiệm vụ ở Lobby ([luồng màn](screen-flow.md)). Dòng chưa đủ có nút **Đi tới** (đã nhận thì nút xám, không bấm được). Reset Save Data xoá toàn bộ tiến độ và lượt nhận.
- **Chưa làm:** thanh mốc thưởng (user bỏ 2026-11-21), tab Thành tựu ([ideas](ideas.md#để-sau)).

## Hồ sơ người chơi

### Luật đổi tên

User chốt 2026-12-03.

- Tên tối đa 12 ký tự. **Lần đầu đổi miễn phí**; sau mỗi lần đổi thành công phải chờ **30 ngày** mới đổi lại. Đổi sang đúng tên đang dùng, hoặc tên rỗng, không tính và không khoá.
- Mốc "đổi tên lần cuối" lưu ở `PlayerSave.NameChangedUtcTicks` (ticks UTC, 0 = chưa từng). Save cũ đã có tên nhưng chưa có mốc được một lần đổi miễn phí. Giờ máy lùi không mở khoá (mốc ở tương lai khoá đủ 30 ngày). Dùng giờ server như AFK.
- **Chỉ chặn ở máy**: tên không nằm trong state server nên đổi giờ máy lách được; server không đổi. Reset Save Data xoá mốc cùng tên (D-005).

## Kiếm tiền

(user duyệt hướng 2026-11-02, [D-007](../decisions/decisions.md); chưa có spec. **Nạp tiền và quảng cáo làm sau 31/12**, bản 31/12 không có tiền thật, user chốt 2026-11-13, [spec Online](../superpowers/specs/2026-11-13-online-design.md))

- Game tải miễn phí. Năm nguồn thu: **gói Gem**, **thẻ tháng**, **gói tân thủ**, **gói nhân vật khởi đầu**, **quảng cáo thưởng** (xem quảng cáo để nhận Gem).
- Luật hiện hành không đổi: thể lực không mua được bằng Gem ([Thể lực](#thể-lực)); gacha giữ nguyên số khởi điểm.
- `TODO(user)`, chốt trong spec riêng: nội dung và giá từng gói (số Gem mỗi gói; thẻ tháng nhận bao nhiêu Gem mỗi ngày; gói nhân vật khởi đầu gồm mấy nhân vật; gói tân thủ khác gói nhân vật khởi đầu ở đâu); quảng cáo thưởng cho bao nhiêu Gem mỗi lượt và tối đa mấy lượt mỗi ngày.
- `TODO(user)`: Reset Save Data có xoá quyền lợi đã mua hay không. [D-005](../decisions/decisions.md) đang nói xoá toàn bộ, trong khi quyền lợi mua gắn với tài khoản cửa hàng và thường khôi phục được.
- Chống gian lận: đã chốt **mức 2** ở Online (Gem, gacha và mọi thứ sinh ra Gem hay nhân vật nằm trên server, user chốt 2026-11-13). Khi có tiền thật thì xét lại có cần mức cao hơn không.
- Giá và tỉ lệ mua trong sheet master plan (tab *Giả định KD*) chỉ là ước lượng để dự báo doanh thu 2027, không phải luật chơi.
