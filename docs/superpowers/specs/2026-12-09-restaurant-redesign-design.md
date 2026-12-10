# Spec: Thiết kế lại quán (chất lượng theo mục nhỏ, nâng cấp, khách iconic + mini game, sàn mở rộng)

> Ngày: 2026-12-09 (bản 2 cùng ngày: sàn bình hành + ô Pikachu là hình) · Trạng thái: **user đã chốt Q-A…Q-M theo đề xuất; ảnh mô phỏng bản 1 CHƯA duyệt (sàn thoi sai ý), bản 2 chờ duyệt** · Luồng: Nội dung game (🧭 #1) · Tác giả: 🎨 Designer (Quán)
> Kế hoạch: [plans/2026-12-09-restaurant-redesign.md](../plans/2026-12-09-restaurant-redesign.md) · Ảnh mô phỏng: [2026-12-09-restaurant-redesign-mockup.html](2026-12-09-restaurant-redesign-mockup.html)
> Nhãn trong file này: **[user chốt]** = user đã nói rõ (4 đợt hỏi 2026-12-09); **[đề xuất]** = 🎨 đề xuất, user chưa duyệt chi tiết; **[Cần user chốt]** = còn mở, gom ở mục 13.
> Quy ước số: mọi con số là **khởi điểm**, đặt trong config/ScriptableObject, chỉnh được trong Inspector; 🔨 mô phỏng cân bằng lại trước khi chốt.

## 1. Mục tiêu

Quán là lối chơi chủ chốt ngang chiến đấu **[user chốt]**: phải giống một quán bún đậu mắm tôm ngoài đời (phục vụ, vệ sinh, an toàn, nước uống, giải trí, chỗ chờ, mưa gió, khách quen và khách quậy) và có thăng tiến mở khoá liên tục để không chán. Trục thăng tiến chính là **cấp người chơi**; điều kiện mở khoá và nhân hệ số thuộc cấp người chơi, không thuộc cấp quán **[user chốt]**.

Phạm vi bản 31/12 và phần để sau: mục 11.

## 2. Những gì user đã chốt (2026-12-09)

1. Chất lượng quán gồm các **mục nhỏ**; mỗi mục thang 100; **điểm chung = trung bình các mục**; 20 điểm = 1 sao như cũ. Mục: Chuyên cần, Phục vụ nhanh, Vệ sinh, An toàn, Khu chờ/Tiện nghi, Nước uống, Giải trí, Thời tiết xấu, Trang trí. Nắng thì **bỏ Thời tiết xấu khỏi mẫu số** (không trừ oan).
2. Mỗi mục nhỏ có **nút → Cửa hàng/Build** lọc đúng loại nội thất của mục.
3. Chất lượng quyết định **khách đến** và **kiên nhẫn của khách thường**, cộng **bonus thưởng chơi thật** (Coin mỗi khách + tỉ lệ rơi thuốc EXP, không áp Gem). Dạng đường thẳng theo điểm (bảng mục 4.3).
4. **Bỏ hẳn dấu "!"** và Xử lý sự cố; chỉ còn mini game bấm tay.
5. Quán **vẫn tự chạy**; mini game của khách iconic là phần chơi tay có thưởng/phạt. Khách iconic chỉ xuất hiện khi người chơi ở màn quán.
6. **Hai kiểu khách đặc biệt**: **iconic** (khách quen có cốt truyện, độ thân thiết, mini game) và **sự kiện** (đòi nợ, chê quán, giả trang đối thủ; popup lựa chọn, không mini game).
7. Mini game theo danh sách của user: Pikachu (nối cặp), Lật hình, Tìm điểm khác, Wordle 6 lượt, Nối màu (Flow). **Bản 31/12 làm 3**: Lật hình, Nối cặp, Wordle (tiếng Anh, từ 5 chữ, ~90 giây chấp nhận). Hoãn Tìm điểm khác, Nối màu.
8. Iconic: đếm ngược giờ thật ~5 phút, chỉ chạy khi ở màn quán; hết hạn thì khách bỏ đi và **trừ thân thiết**. Không giới hạn số iconic; chống kẹt: chỉ sinh iconic nếu sau khi ngồi vẫn còn ≥1 bàn trống cho khách thường.
9. Độ thân thiết 5 mức (Lạ → Quen → Thân → Thân thiết → Tri kỷ); thắng cộng, thua/bỏ đi trừ nhưng **không tụt dưới sàn mức đã mở** (cốt truyện đã xem không khoá lại). Mỗi mức từ Quen mở 1 đoạn cốt truyện và tăng thưởng. Khách thân hơn thì trò **dễ hơn một chút** (thêm giờ/lượt).
10. AFK: bỏ hệ số theo chất lượng (hệ số cố định, gợi ý 0,3); tắt game thì tính ngầm; mở game (vắng ≥5 phút) hiện popup báo cáo, **tự cộng vào ví**, bấm OK; trần 12 giờ; lưu lỗi vẫn báo "chưa lưu được"; **bỏ nút Thu AFK** trên quán.
11. Nâng cấp quán: nhanh hơn, nhiều món hơn, tiện nghi hơn (bảng mục 5). Điều kiện cấp người chơi **Lv 2/6/10/14/18**; chi phí Coin ≈ 300×2^(n−1), Material ≈ 5n.
12. Quán mở rộng: sàn khởi điểm **8×8**, **mỗi 5 cấp thêm 1 hàng + 1 cột**; Lv20 = 12×12 (mốc 31/12), Lv40 = 16×16. Ô/tường chưa mở hiện **mờ** để người chơi thấy mục tiêu.
13. Cổng cấp 21–40: nguyên liệu **loại mới** rơi ở chapter cao; **làm sau 31/12**; 31/12 chỉ bật mốc ≤20; trần cấp nhân vật giữ 20.
14. **Vệ sinh có độ bẩn động** (tăng theo khách, giảm nhờ robot/dọn dẹp); công thức mục 4.4 là đề xuất để user chốt.
15. **Hình ảnh quán** — **bản mới nhất (user 2026-12-09, thay mục này bên dưới): sàn hình CHỮ NHẬT nghiêng theo `restaurant-layout-catmart-shell-en.webp`, cổng vào phía trên, khu nấu bên trái, dưới và phải là sân sau không tường (mục 5.6)**. Bản trước (sửa sau khi xem ảnh mô phỏng bản 1): quán giống ảnh `restaurant-layout-catmart-en.webp` (user gửi 2026-12-09, thay ba ảnh garden/farm/sea đã xoá): sàn là **hình bình hành xiên nhẹ, đáy nằm ngang** (không phải hình thoi 45° / isometric 2:1), có **tường sau và tường trái**, quán nằm trong **khu ngoài trời** (hàng rào, vườn, cây; hoặc biển) bao quanh; nội thất vẽ góc nhìn 3/4 từ trên xuống; HUD và cột nút như ảnh đó. Việc này **thay quyết định 2026-11-21 (sàn hình thoi)**: cần 👑 CEO ghi vào `decisions.md` khi user duyệt bản này. Chi tiết và tác động: mục 5.5. Hình tạm theo luật dự án (mục 10).
16. **Mini game Nối cặp (Pikachu)**: ô là **hình** (icon bún, đậu, chả, rau, mắm…, mỗi loại một hình và màu), không phải chữ **[user chốt 2026-12-09]**; áp dụng luôn cho Lật hình (thẻ là hình món, không chữ) **[đề xuất]**.

## 3. Rà hiện trạng: hệ mới xung đột với luật nào

| Luật hiện hành (game-design.md) | Hệ mới | Cách xử lý |
|---|---|---|
| Chất lượng 3 phần 40/40/20 (Chuyên cần, Xử lý sự cố, Trang trí), chỉ ảnh hưởng AFK | 9 mục thang 100, trung bình, ảnh hưởng chơi thật | **Thay.** Chuyên cần thành mục nhỏ (×100); Trang trí thành mục nhỏ (trần 100); Xử lý sự cố **bỏ** vì không còn "!" |
| Sự cố "!" 8 s kịp / 20 s trễ, tối đa 1, 60–120 s, trạm đứng yên | Bỏ | **Bỏ.** Xoá `IncidentDirector`, 3 `Incident_*.asset`, UI "!"; cái "!" cũ thành: bàn bẩn → độ bẩn Vệ sinh; còn lại thành khách sự kiện (popup) và iconic (mini game) |
| Nhân vật trong quán tự xử lý sự cố | Không còn sự cố | Nhân vật trong quán chỉ còn đi lại làm cảnh. Câu **[đã chốt Q-A 2026-12-09 theo đề xuất; câu gốc]**: nhân vật trong quán có thêm tác dụng gì không (vd robot Vệ sinh cần nhân vật đứng cạnh?). Đề xuất: không, giữ đơn giản |
| AFK = lý thuyết × hệ số chất lượng 0,1→0,5; nút Thu AFK; popup phải bấm Thu | Hệ số cố định; tự cộng; popup báo cáo; bỏ nút | **Sửa** (mục 7). Thu nhập lý thuyết `IncomeCalculator` phải nhân hệ số khách đến theo chất lượng lúc thoát, để vẫn "AFK < chơi thật" |
| Thời tiết: mưa 10 phút, khách thưa một nửa, "không ảnh hưởng chất lượng" | Mục Thời tiết xấu chỉ tính khi mưa | **Sửa dòng "không ảnh hưởng chất lượng"**; mưa vẫn thưa một nửa khách, chồng với hệ số chất lượng |
| "Nâng cấp ô trạm hiện KHÔNG đổi thu nhập" (chờ user quyết) | Thêm Tốc độ nấu/bưng/thu | Giữ nguyên: nút cổ chai vẫn là khách đến, nên tốc độ chỉ giúp **Phục vụ nhanh** (điểm chất lượng) và kiên nhẫn; thu nhập tăng gián tiếp qua chất lượng. Đã nêu để user nhớ |
| Spec UI nháp 2026-12-05, **Nhóm E (điểm 9): tạm ẩn UI chất lượng** | Hệ mới thay UI chất lượng | **Đề xuất bỏ Nhóm E** (không làm ẩn rồi lại dựng lại). Nếu spec này chưa được duyệt kịp, 🔨 vẫn làm nhóm E rồi hệ mới bật lại. **[đã chốt Q-B 2026-12-09 theo đề xuất; câu gốc]** |
| Vision: "quán gần như tự chạy" | Quán tự chạy, có sự kiện cần tay | **Đổi vision.md** một câu (mục 12); user chốt phương án A đợt 1 |
| Vision: "Cấp nhân vật (chưa thiết kế)" ở Ngoài phạm vi | Đã có, lỗi thời | Ngoài phạm vi spec này; nhắc 📋/CEO sửa riêng |
| Lưới nội thất 8×8 trong spec 2026-11-23 | Code hiện `FurnitureLayout.Size = 10` (10×10) | Spec mới dùng **10×10 là hiện trạng**, thang mới khởi điểm 8×8 → rủi ro mục 5.4 |
| Sàn **hình thoi** isometric 2:1 (quyết định 2026-11-21) rồi **bình hành đáy ngang** (D-017, Phiên 2b) | Sàn **hình chữ nhật nghiêng** theo `restaurant-layout-catmart-shell-en.webp` (user 2026-12-09: bình hành làm hình vẽ không đều); cổng trên, khu nấu trái, sân sau dưới/phải | **Đổi lần nữa.** Công thức, bố trí, tác động và chi phí: mục 5.6; kế hoạch "Phiên 2c" đứng trước phần hình/sàn mở rộng; D-017 cần bản sửa (Phụ lục B) |

## 4. Chất lượng quán theo mục nhỏ

### 4.1 Điểm chung và sao
`Điểm chung = trung bình cộng điểm các mục đang áp dụng` (0–100). Sao = `floor(điểm / 20)`, hiển thị 5 sao (giữ cách hiện hôm nay). Thời tiết xấu chỉ áp dụng khi đang mưa **[user chốt]**; mục Chuyên cần luôn áp dụng.

### 4.2 Chín mục
| Mục | Cách tính 0–100 | Nội thất / nút Mua → | Mở ở cấp |
|---|---|---|---|
| Chuyên cần | 100 × trung bình 7 ngày trọn vẹn gần nhất của min(1, thời gian ở màn quán / 5 phút); hôm nay không tính (giữ nguyên luật cũ ×100 thay vì ×40) | không mua; không có nút | luôn |
| Phục vụ nhanh | đo từ mô phỏng: % khách trong **20 khách gần nhất** có chờ món < 50% kiên nhẫn; chưa có khách = 100 **[đề xuất]** | không mua; nút → trang Nâng cấp (ô bưng, Tốc độ) | luôn |
| Vệ sinh | `100 − độ bẩn` (mục 4.4) **[user chốt: động]** | chổi + thùng rác (25 điểm "dọn"), robot hút bụi (50), máy rửa bát (25) | Lv2 / Lv10 / Lv20 |
| An toàn | tĩnh: tổng điểm món đã đặt, trần 100 | chuông báo 25, camera 35, robot bảo vệ 40 | Lv4 / Lv5 / Lv16 |
| Khu chờ / Tiện nghi | tĩnh | ghế chờ 30, nhà vệ sinh 40, khu chờ lớn 30 | Lv5 / Lv10 / Lv18 |
| Nước uống | tĩnh | tủ nước/bình trà đá 40, quầy nước lạnh 60 | Lv2 / Lv14 |
| Giải trí | tĩnh | loa/TV 40, karaoke 60 | Lv7 / Lv12 |
| Thời tiết xấu | tĩnh, **chỉ khi mưa** | chỗ để ô 25, khay lau khăn 25, chậu rửa chân 25, bồn rửa tay 25 | Lv3 / Lv4 / Lv6 / Lv8 |
| Trang trí | tổng điểm trang trí đang đặt, trần 100 (trước là trần 20) | chậu cây, kệ (đã có) + món mới sau | Lv1 |

Điểm các món trong bảng là **[đề xuất]** (tổng mỗi mục đạt đúng 100 khi mua đủ). "Mở ở cấp" = cấp người chơi tối thiểu để mua món (Cửa hàng hiện mờ + dòng "Cần Lv X" khi chưa đủ).
Bản 31/12 làm **mỗi mục 2 món rẻ nhất, ≈14 món** (mục 11); điểm mỗi món ở bản 31/12 nâng lên để 2 món vẫn đạt 100: món 1 = 40, món 2 = 60 **[đề xuất]**; khi thêm món sau, điểm chia lại (dữ liệu, không đổi code).

### 4.3 Tác dụng của điểm chung **[user chốt, duyệt nguyên bảng]**
Nội suy tuyến tính từng đoạn qua 3 mốc:

| Điểm | Khoảng cách khách đến | Kiên nhẫn khách thường | Bonus Coin mỗi khách | Tỉ lệ rơi thuốc EXP |
|---|---|---|---|---|
| 0 | ×1,4 (thưa) | ×0,7 | +0% | 3% |
| 50 | ×1,0 | ×1,0 | +10% | 3,3% |
| 100 | ×0,7 (dày) | ×1,3 | +25% | 3,75% |

- Kiên nhẫn chỉ áp **khách thường**; iconic và sự kiện có đếm ngược riêng.
- Không áp Gem. Chồng với mưa (đến thưa một nửa) và Biển hiệu (nhân thêm).
- `IncomeCalculator` thêm hệ số khách đến này để thu nhập lý thuyết khớp mô phỏng.
- Đổi nội thất có hiệu lực **ngay** cho chơi thật; AFK dùng điểm lúc thoát (mục 7).

### 4.4 Độ bẩn (Vệ sinh) **[đề xuất, Q-C: số do 🔨 mô phỏng rồi báo bảng để user duyệt]**
- `Độ bẩn D ∈ [0, 100]`, 0 là sạch; **điểm Vệ sinh = 100 − D**. Khởi đầu D = 20.
- **Nguồn tăng**: mỗi khách ăn xong rời bàn: `+1,5`; khi mưa mỗi khách vào: `+1` thêm (giày ướt) **trừ khi** mục Thời tiết xấu ≥ 50 (có khăn/chậu rửa chân). Khách sự kiện "chê quán" có thể cộng thêm (mục 6.4). Số trong `RestaurantConfig`.
- **Nguồn giảm** (mỗi giây, cộng dồn): chổi + thùng rác `0,05`, robot hút bụi `0,15`, máy rửa bát `0,10`. Không có món nào thì D chỉ tăng, tới trần 100 (điểm Vệ sinh = 0, không thấp hơn).
- Cân bằng gợi ý: ~4 khách/phút ≈ +6/phút; robot 0,15×60 = −9/phút nên có robot thì quán sạch dần; chỉ có chổi (−3/phút) thì D tăng dần về một mức cân bằng (~50). 🔨 mô phỏng lại.
- **Hiển thị**: (1) dòng Vệ sinh trong màn chất lượng có thanh; (2) trên sàn hiện vệt bẩn là object `Dirt_PH_64x32` (tối đa 3 vết, hiện lần lượt khi D > 40, 60, 80), robot hút bụi đi lại làm cảnh (một object di chuyển đơn giản). Không bấm được, không "!".
- **Offline**: D đứng yên khi tắt app (không phạt, không thưởng); AFK dùng điểm Vệ sinh lúc thoát.
- Lưu: `PlayerSave.RestaurantDirt` (float), `Reset` xoá.

### 4.5 Phục vụ nhanh
Cửa sổ trượt 20 khách gần nhất, mỗi khách ghi `chờ món / kiên nhẫn gốc`; điểm = 100 × tỉ lệ khách có tỉ số < 0,5. Lưu 20 số vào save để mở lại không về 100 **[đề xuất]**; phương án rẻ hơn: không lưu, về 100 mỗi lần mở app **[đã chốt Q-D 2026-12-09 theo đề xuất; câu gốc, đề xuất: lưu]**.

### 4.6 Màn "Chất lượng" (thay QualityPopup/InfoBar)
Bấm thẻ sao (như hôm nay) mở màn: 9 hàng (tên, thanh 0–100, điểm, nút Mua/Nâng cấp), tổng điểm + 5 sao + bảng tác dụng hiện tại (khách đến ×, kiên nhẫn ×, bonus +%). Hàng Thời tiết xấu mờ + chữ "Chỉ tính khi mưa" lúc nắng. Hàng Chuyên cần có chữ "hôm nay chưa tính". Ảnh mô phỏng mục 1.

## 5. Nâng cấp quán, mở khoá, sàn mở rộng

### 5.1 Cây nâng cấp **[user chốt, duyệt nguyên bảng]**
| Nhóm | Nâng cấp | Cấp | Hiệu ứng |
|---|---|---|---|
| Nhanh hơn | Tốc độ nấu / Tốc độ bưng / Tốc độ thu tiền (3 loại **mới**) | 5 | thời gian gốc ×0,9 / 0,8 / 0,7 / 0,6 / 0,5, nhân với chỉ số nhân vật như cũ |
| Nhiều món hơn | Thực đơn mở món (mở rộng Thực đơn) | 3 món | Lv6 Dồi sụn, Lv12 Thịt chân giò luộc, Lv18 Lòng luộc (tên **[đề xuất]**; giá và giây nấu 🔨 mô phỏng, user duyệt) |
| Tiện nghi hơn | Khu chờ (**mới**) | 5 | hàng chờ tối đa 4 → 6, 8, 10, 12, 14 |
| Giữ | Bàn (3→8), ô nấu/bưng/thu (1→3), Biển hiệu, Thực đơn (giá) | như cũ | thêm điều kiện cấp người chơi |

- **Điều kiện cấp người chơi** cho nâng cấp 5 cấp: cấp 1..5 mở ở **Lv 2/6/10/14/18**. Nâng cấp 2–3 cấp (ô trạm): cấp 1 mở ở Lv 6, cấp 2 mở ở Lv 14 **[đề xuất]**.
- Chi phí: Coin ≈ 300 × 2^(n−1), Material ≈ 5n (n là số cấp đích) như đường cong sáu nâng cấp cũ; mọi cấp tốn cả hai.
- Nâng cấp ô trạm vẫn không đổi thu nhập (nút cổ chai vẫn là khách đến); Tốc độ giúp điểm Phục vụ nhanh và kiên nhẫn.
- Món mới cần thêm `DishDefinition` + tên món trong bản địa hoá; hình món tạm `_PH`.

### 5.2 Mốc theo cấp người chơi (≤ Lv20, bản 31/12)
| Lv | Mở |
|---|---|
| 1 | Bàn/bếp/thu ngân cơ bản, chậu cây, kệ, sàn 8×8 |
| 2 | Tốc độ cấp 1; chổi + thùng rác (Vệ sinh); tủ nước (Nước uống) |
| 3 | Chỗ để ô (Thời tiết xấu) |
| 4 | Khay lau khăn (Thời tiết xấu); chuông báo (An toàn) |
| 5 | Camera (An toàn); ghế chờ (Khu chờ); **sàn 9×9** |
| 6 | Món mới 1 (Dồi sụn); chậu rửa chân; ô trạm cấp 1; nâng cấp 5 cấp: cấp 2 |
| 7 | Loa/TV (Giải trí) |
| 8 | Bồn rửa tay (Thời tiết xấu) |
| 10 | Robot hút bụi; nhà vệ sinh; nâng cấp 5 cấp: cấp 3; **sàn 10×10** |
| 12 | Karaoke; món mới 2 (Thịt chân giò luộc) |
| 14 | Quầy nước lạnh; nâng cấp 5 cấp: cấp 4; ô trạm cấp 2 |
| 15 | **sàn 15 cột × 10 hàng** (phần thêm bên phải; D-020, 2026-12-10) |
| 16 | Robot bảo vệ |
| 18 | Khu chờ lớn; món mới 3 (Lòng luộc); nâng cấp 5 cấp: cấp 5 |
| 20 | Máy rửa bát tự động; sàn vẫn 15×10 (demo dừng Lv20) |
Các mốc chưa ghi (Lv9, 11, 13, 17, 19) chỉ có mở rộng cấp nhân vật; có thể dồn thêm nội thất sau, **[đã chốt Q-E 2026-12-09 theo đề xuất; câu gốc: có muốn mỗi cấp đều mở gì đó không?]** (đề xuất: không bắt buộc ở 31/12).

### 5.3 Sàn mở rộng **[user chốt]**
`Kích thước = 8 + floor(cấp người chơi / 5)` mỗi cạnh, từ Lv0..: Lv1–4 8×8, Lv5–9 9×9, Lv10–14 10×10, Lv15–19 11×11, Lv20–24 12×12, …, Lv40 16×16. Ô chưa mở hiện **mờ** (một lớp trong suốt phủ phần sàn/tường chưa mở) kèm nhãn "Lv X" trên mép. Hằng `FurnitureLayout.Size` thành hàm theo cấp.
> **Đổi bởi D-020 (2026-12-10, user chốt phương án 1, 🔨 đã làm):** Lv1–14 vuông như trên; **từ Lv15 sàn 15 cột × 10 hàng** (`FurnitureLayout.MainSizeForLevel` = cột, `MainRowsForLevel` = hàng; Lv20 và sau đó không mở thêm). Cột/hàng/sân chỉ tăng nên đồ đã đặt vẫn hợp lệ; ô sân phải Lv14 (c ∈ [10,13)) thành sàn chính. Cổng `c ∈ [3,5)`, bếp, cửa hông, tường trái không đổi; tường sau dài ra theo cột. Save không đổi định dạng. Chi tiết: [demo-stop-points](2026-12-10-demo-stop-points-design.md) mục 1.

### 5.4 Rủi ro khi đổi 10×10 → 8×8 (làm sau Phiên 2b)
- Save hiện có nội thất ngoài 8×8: `Resolve` đưa về **kho**, không mất; game chưa phát hành nên chấp nhận. Người chơi đã ≥Lv10 thì 10×10 vẫn đúng như cũ.
- **Bố cục mặc định** dùng ô tới `(6,7)`: nằm trong 8×8 nhưng sát mép; 🔨 kiểm lại bàn 4..8 (ô `(6,1)`, `(0,0)`…) khi sàn nhỏ: bàn nào chưa vừa thì ở kho, chỉ hiện khi mua nâng cấp Bàn và sàn đủ.
- **Chi phí hình sàn mở rộng**: `FloorSurface_PH_1280x640` hiện phủ 10×10; phải đổi thành sàn dựng theo kích thước (một mặt liền hoặc ghép tile) và camera/`_floorFitWidth` tính lại. Đề xuất giữ "một mặt liền" bằng object co giãn theo kích thước, vẫn `_PH`, không bo góc. 🔨 xác nhận cách nào rẻ nhất ở Task 4.
- Kiểm hiệu năng theo [performance.md](../../studio/performance.md): 16×16 = 256 ô, lưới ô chỉ hiện ở Build.

### 5.5 (ĐÃ BỊ 5.6 THAY, giữ làm lịch sử) Đổi sàn sang hình bình hành đáy ngang
**Hình học đề xuất**: ô `(c, r)`: `x = c·CellWidth − r·Shear`, `y = −r·CellHeight` (r tăng xuống phía trước, mỗi hàng dịch sang **trái** một đoạn `Shear`). Giữ `CellWidth = 1`, `CellHeight = 0,5`; **`Shear = 0,25`** (tỉ lệ xiên dx/dy = 0,5, đo từ ảnh garden: cạnh trái lệch ~105 px trên 200 px chiều cao; góc cạnh trái ≈ 27° so với phương dọc) **[Cần user chốt Q-N]**. Cạnh trên (hàng 0) và cạnh dưới nằm ngang; tường sau chạy dọc cạnh trên, tường trái dọc cạnh trái (xiên); cửa trên tường trái (như hôm nay) **[Cần user chốt Q-O: tường theo ảnh nào]**; khu ngoài trời quanh quán: nền xanh, vài cây, hàng rào và luống vườn `_PH` (ảnh garden), biển/ san hô là biến thể để sau **[Cần user chốt Q-P]**.

**Hiện trạng đã đọc (2026-12-09)**: ô ↔ thế giới đều đi qua `GridMath` (`CellToWorld`, `WorldToCell`, `DepthKey`, `FloorBounds`; hằng `CellWidth`, `CellHeight`) nên phép biến đổi là hai hàm affine, đổi một chỗ. Nơi dùng: `RestaurantSceneBuilder` (7), `RestaurantSpots` (5), `FurnitureWorldView` (4), `PlaceController` (5), `PlaceMode` (1), `RestaurantView` (2); test: `GridMathTests` (13), `RestaurantWorldSceneTests` (17), `FurnitureUiRig`, `LobbySceneTests`, `RestaurantCameraSizeTests`, `RestaurantSpotsWanderTests`. `IsoShapes.Face` đã nhận hai trục bất kỳ nên vẽ được bình hành mà không đổi.

**Tác động và việc cho 🔨 (ước ~1 phiên 🔨 Sonnet high, ~3 task; chưa đo)**:
| Hạng mục | Thay đổi |
|---|---|
| `GridMath` | `CellToWorld` = `(c·W − r·Shear, −r·H)`; `WorldToCell` = nghịch đảo ma trận 2×2; `DepthKey` = `r` (hàng xa vẽ trước), hoà thì `c` tăng; `FloorBounds` rộng `Size·(W+Shear)`, cao `Size·H`; thêm hằng `Shear`. Viết lại 13 test `GridMathTests` |
| Vẽ sàn/tường | `FloorSurface_PH` và hai mép là bình hành (dùng `IsoShapes.Face` với trục `(W,0)` và `(−Shear,−H)`); tường sau = hình chữ nhật dọc cạnh trên, tường trái = hình bình hành dọc cạnh trái; cửa dời theo; `RestaurantSceneBuilder.BuildFloor/BuildWalls` |
| Lưới Build | `Grid` Isometric của Unity **không biểu diễn được bình hành xiên** (chỉ thoi hoặc chữ nhật): bỏ Tilemap `BuildGrid_PH_10x10`, thay bằng các ô `IsoShapes.Face` (tối đa 16×16 = 256 object; gom thành một mesh nếu đo performance không đạt) hiện/ẩn theo Build; ô xanh/đỏ khi kéo đặt vẫn do `PlaceController` |
| Nội thất | `FurnitureWorldView` vẽ hộp tạm: mặt trên bình hành + **mặt trước chữ nhật** + mặt bên trái (thay hai mặt bên isometric); thứ tự vẽ `(r + cao) × OrderPerCell`; xoay 90° đổi dấu chân và đổi hình (mỗi món cần hai hình 3/4: hướng ngang và hướng dọc; bản tạm vẫn là hộp) |
| Nhấc/đặt | `PlaceController` chọn ô bằng `WorldToCell` mới; kéo, xoay, nhấc cất giữ cùng luật; sửa test con trỏ giả |
| Người, spot | `RestaurantSpots`, `RestaurantView.DepthOrder`: spot đổi sang bình hành, thứ tự vẽ theo `y` (ổn định hơn isometric) |
| Camera | `_floorFitWidth`, kích cỡ camera theo `FloorBounds` mới (rộng hơn cao: `Size·1,25 : Size·0,5` ≈ 2,5 : 1); test tỉ lệ `RestaurantCameraSizeTests` 4 tỉ lệ |
| Khu ngoài trời | nền, cây, hàng rào, luống vườn là object `_PH` (không bo góc), thay được qua Inspector; không cuộn camera ra ngoài vùng này |
| Cất `_Old/` | hình sàn thoi, tường, tile isometric cũ cất vào `_Old/` bằng Unity, vẽ lại từ đầu, scene không trỏ `_Old/` (luật designer 2026-11-21) |
**Rủi ro**: nhiều test khớp vị trí điểm ảnh/toạ độ sẽ đỏ hàng loạt (sửa theo công thức mới, không đoán); sorting 3/4 cần xem bằng mắt trên 4 tỉ lệ; đã chạy `RestaurantSimulation` thì không đổi (logic không phụ thuộc hình học). **Thứ tự**: làm Phiên 2b **trước** Task 6 (sàn mở rộng) và mọi phiên hình, vì sàn mở rộng dựng trên hình này.

### 5.6 Sàn hình chữ nhật nghiêng (**user chốt 2026-12-09**, thay 5.5: hướng, Q-S số đo từ ảnh, Q-T sàn vuông, Q-U vị trí các khu, Q-V cửa hông chỉ làm cảnh; kèm 2 sửa: phòng bếp riêng + hàng rào chỉ trụ)
**Lý do user**: sàn bình hành khiến hình vẽ không đều. Mẫu: `ReferenceImages/restaurant-layout-catmart-shell-en.webp`: sàn là **hình chữ nhật** nhìn xiên (cạnh trên nghiêng xuống-phải, cạnh trái nghiêng xuống-trái), tường gỗ sau + trái có gờ, **cổng Catmart ở tường sau**, **cửa hông** (ván gỗ + chuông) ở tường trái, hàng rào hai bên. **Bố cục user chốt**: cổng vào phía TRÊN (tường sau), khu nấu ăn phía TRÁI (tường trái), phía DƯỚI và PHẢI là **sân sau, không tường**.

**Số đo từ ảnh** (ảnh 1344×768; 4 góc sàn ≈ TL (368,165), TR (1150,285), BR (990,645), BL (205,530)): cạnh trên (782, +120 xuống), cạnh trái (−163, +365). Coi ô là hình vuông trên mặt đất xoay một góc `ψ` rồi nhìn nghiêng với hệ số co dọc `p`: `tanψ·p = 0,153`, `tanψ/p = 0,447` ⇒ `ψ ≈ 14,7°`, `p ≈ 0,585`. Tỉ lệ cạnh sàn trong ảnh ≈ 1,25 : 1 (xấp xỉ 10 cột × 8 hàng).

**Công thức ô ↔ thế giới đề xuất** (`GridMath`, một chỗ duy nhất; chuẩn hoá `CellWidth = 1`):
- Trục: `CAxis = (1, −0,153)` (đi sang phải thì thấp dần), `RAxis = (−0,26, −0,585)` (đi xuống hàng kế thì dịch sang trái và xuống). Hằng: `CellWidth = 1`, `TiltY = 0,153`, `RowShearX = 0,26`, `RowDropY = 0,585`.
- `CellToWorld(c, r) = (c·1 − r·0,26, −c·0,153 − r·0,585)`.
- `WorldToCell(x, y)`: nghịch đảo ma trận 2×2 `[[1, −0,26], [−0,153, −0,585]]` (định thức ≈ −0,625 ≠ 0, nghịch đảo ổn định); test round-trip.
- `DepthKey(c, r) = −y / RowDropY = r + 0,262·c` (hàng sau vẽ trước; cùng hàng thì cột phải vẽ sau); không còn hệ số `MaxSide`.
- `FloorBoundsFor(N)` (sàn vuông N×N): rộng `1,26·N` (x ∈ [−0,26N, N]), cao `0,735·N` (y ∈ [−0,735N, 0]); tỉ lệ rộng : cao ≈ 1,71 (gần 16:9, **tốt hơn** bình hành 2,5 : 1: sàn hiện to hơn trên màn).
- `IsoShapes.Face` vẫn dùng được (nhận hai trục bất kỳ); `GridMath.CAxis/RAxis` đã là điểm duy nhất vẽ ô nên sàn, ô lưới Build, mép, nội thất đổi theo hai hằng này.

**Bố trí các khu (đề xuất, sàn khởi điểm 8×8; ảnh mô phỏng mục 0)**:
| Khu | Vị trí ô `(c, r)` | Ghi chú |
|---|---|---|
| Cổng vào (khoảng hở tường sau) | `c ∈ [3, 5)` tại `r = 0` (giữa tường sau) | cổng gỗ `Gate_PH`, bảng "Catmart" đổi tên quán sau; khách xuất hiện phía trên cổng, đi xuống |
| Lối vào (ô cấm đặt đồ) | `c ∈ [3, 5), r ∈ [0, 2)`; **thêm ô trước cửa bếp** `c = 0, r ∈ [2, 4)` (trên sàn chính, sát cửa) | thay "sảnh cửa" cũ; `CanPlace` cấm, `Resolve` dời đồ cũ |
| **Phòng bếp** (phòng riêng, **NGOÀI sàn**, user chốt 2026-12-09) | **nhô ra TRÁI sàn chính**: `c ∈ [−3, 0), r ∈ [0, 6)` (3 cột × 6 hàng, **cố định**; ô cột âm, sàn chính 8×8 giữ nguyên 64 ô); tường bao riêng: tường sau liền với tường sau sàn chính, tường trái cao ở `c = −3`, tường dưới thấp ở `r = 6`; phía sàn chính là tường trái của sàn (thấp, cắt lửng) hở **cửa** `r ∈ [2, 4)` | bếp neo `(−3, 1)` xoay 90° (dấu chân 1×3, `c = −3`, `r ∈ [1, 4)`); ô đứng nấu phía `+c` của bếp; ô bưng sát cửa; chi tiết mục 5.6.1 |
| Thu ngân | sát tường sau bên phải cổng: neo `(5, 0)` xoay 0° (2×1) | khách trả tiền rồi ra cổng |
| Khu khách ăn (bàn) | sàn chính `c ∈ [0, N)`; 3 bàn khởi điểm `(4,3)`, `(6,3)`, `(4,5)` (bàn 2×1; chừa ô trước cửa bếp); bàn 4+ ưu tiên sân sau | mặc định chỉ 3 bàn; còn lại do `Resolve` (ô trống đầu tiên, quét ưu tiên sân sau) |
| **Sân sau** (**NGOÀI sàn**, không tường, user chốt 2026-12-09) | chữ L bao **dưới và phải** sàn chính, sâu `D` ô: dải dưới `r ∈ [N, N+D), c ∈ [0, N+D)`; dải phải `c ∈ [N, N+D), r ∈ [0, N)`; `D = 2` ở 8×8 | bàn ngoài trời, chậu cây, giải trí; **mép sàn chính mở thẳng ra sân (không cửa, không tường)**; hàng rào chỉ trụ ở mép ngoài (`c = N+D` và `r = N+D`); sân lớn dần theo cấp (mục 5.6.1) |
| Cửa hông | tường trái sàn chính, `r ∈ [6, 8)` (ngay dưới phòng bếp) | ván gỗ + chuông `SideDoor_PH`; **chỉ làm cảnh** ở 31/12 (để dành lối shipper) **[user chốt Q-V]** |
| Hàng chờ | phía trên cổng, ngoài tường | camera chừa lề trên để thấy hàng chờ |
Với sàn lớn hơn 8×8 cổng (`g0 = 3`), phòng bếp (3×6, cột âm) và cửa hông giữ nguyên toạ độ; chỉ sàn chính và sân sau lớn dần (cổng lệch trái dần khi sàn rộng, chấp nhận để khỏi dời đồ khi lên cấp). Các toạ độ mặc định chỉ là điểm khởi đầu của `Resolve`, người chơi di chuyển nội thất tự do ngoài lối vào.

#### 5.6.1 Phòng bếp và sân sau NGOÀI khung sàn (**user chốt 2026-12-09**, thay bản "bếp trong sàn"; kiến trúc là 🎨 quyết, ba điểm hỏi lại Q-X, Q-Y, Q-Z)
User thấy Phiên 2c (commit 52356ba): mọi thứ bó trong sàn vuông, bếp ăn mất ô. Chốt: **(1)** phòng bếp là phòng riêng nhô ra **trái** sàn chính, sàn chính không mất ô nào cho bếp; **(2)** sân sau (dưới và phải) là khu đặt đồ **ngoài** sàn quán, có lưới riêng, lớn dần theo cấp. Quyết định "bếp trong sàn" cũ và Q-T "sàn vuông, một lưới" được nới như dưới đây.

**Kiến trúc (🎨 quyết, phương án A): MỘT hệ toạ độ ô `(c, r)` chung, chia thành các vùng (zone)**. Gốc `(0,0)` vẫn là góc trên-trái sàn chính nên mọi toạ độ cũ (cổng, bàn, thu ngân) giữ nguyên. Phòng bếp dùng **cột âm**. Không dùng nhiều lưới rời, không dời gốc.
| Vùng | Ô `(c, r)` (N = cạnh sàn chính, D = độ sâu sân) | Đặt được |
|---|---|---|
| `Main` sàn chính | `c ∈ [0, N), r ∈ [0, N)` | bàn, thu ngân, trang trí, nội thất chất lượng |
| `Kitchen` phòng bếp | `c ∈ [−3, 0), r ∈ [0, 6)` (cố định) | **chỉ** bếp + nội thất nấu |
| `YardBottom` sân dưới | `r ∈ [N, N+D), c ∈ [0, N+D)` | bàn ngoài trời, trang trí, giải trí |
| `YardRight` sân phải | `c ∈ [N, N+D), r ∈ [0, N)` | như trên |
| `Entrance` lối vào | `c ∈ [3, 5), r ∈ [0, 2)` và `c = 0, r ∈ [2, 4)` (trước cửa bếp) | cấm đặt |
Ô ngoài mọi vùng (ví dụ cột âm dưới phòng bếp, góc trên-phải ngoài sân) **không đặt được**. Mỗi món trong `FurnitureCatalog` có danh sách vùng cho phép (`AllowedZones`, dữ liệu): bếp ∈ {`Kitchen`}; bàn, trang trí ∈ {`Main`, `YardBottom`, `YardRight`}; nội thất chất lượng ∈ vùng nó có nghĩa (camera an ninh, tủ nước… `Main`/`Yard`); thu ngân ∈ {`Main`}.
**Bất biến tăng trưởng (khoá để khỏi mất đồ khi lên cấp)**: `N` và `D` chỉ tăng. Khi `N` tăng 1, hàng/cột mới của sàn lấy từ chính sân (vì `D ≥ 1`), mép ngoài sân lùi ra 1: hợp của `Main ∪ Yard` chỉ lớn lên, mọi ô đã đặt vẫn hợp lệ. Đồ ngoài trời nằm trong ô vừa thành sàn chính vẫn hợp lệ (bàn, trang trí cho phép cả hai vùng).

**Phòng bếp**: 3 cột × 6 hàng cố định (đủ bếp 1×3 + 3 ô nấu + 3 ô bưng + đường đi; tối đa 3 ô trạm). Tường sau liền với tường sau sàn chính; tường trái `c = −3` cao; tường dưới `r = 6` thấp (cắt lửng ≈ 45%); phía sàn chính là tường trái của sàn, **thấp ở đoạn `r ∈ [0, 6)`** để thấy bên trong và hở **cửa** `r ∈ [2, 4)` (`KitchenDoor_PH`). Sàn phòng khác màu `KitchenFloor_PH`. Ô trước cửa phía sàn chính `(0, [2,4))` cấm đặt để người đi qua. Nhân vật/nhân viên đi qua cửa (điểm trung gian `(0, 3)`) vào ô nấu/bưng; `RestaurantSpots` thêm điểm trung gian qua cửa cho đường bếp ↔ bàn/thu ngân. Khách không vào bếp. Mở rộng bếp theo cấp: hỏi lại Q-X.
**Sân sau**: không tường, mép sàn chính mở thẳng ra sân; nền cỏ `Yard_PH`, lưới riêng (ô nhạt hơn) trong chế độ Xây dựng; hàng rào chỉ trụ `Fence_PH` ở mép ngoài. Chiều sâu `D = 2` ở 8×8 và **tăng 1 ô mỗi 10 cấp người chơi** (`D = 2 + ⌊Lv/10⌋`, tối đa 6 ở Lv40, đề xuất; hỏi lại Q-Y), song song với sàn chính tăng 1 hàng + 1 cột mỗi 5 cấp (mục 5.3). Cây và bụi ngoài rào là nền cảnh, không phải ô đặt.
**Cửa/lối ra sân**: không cần cửa: sàn chính mở thẳng ra sân ở mép dưới và phải (khách, nhân viên đi bộ qua mép). Cửa hông (`r ∈ [6, 8)` tường trái) vẫn chỉ làm cảnh (Q-V).
**Camera và hộp bao**: `FloorBoundsFor` thành `QuarterBoundsFor(N, D)` = hộp bao **hợp** của sàn chính, phòng bếp, sân; kích thước 8×8, D=2 ≈ **14,6 × 7,8** đơn vị ô (rộng × cao, gồm bếp và sân; thấp nhất khi `N` nhỏ, cao nhất khi N=16 D=6). Camera chừa lề trên cho hàng chờ và tường cao; kéo/zoom giữ. Quán trông **nhỏ hơn** trên màn ở 8×8 (ô ≈ 0,76 so với bản 2c) vì thêm bếp và sân vào khung; chấp nhận, đổi lại không mất ô sàn.
**Build grid**: ô `BuildCell_PH` vẽ cho cả ba vùng đặt (Main, Kitchen, Yard), màu khác nhau (Kitchen cam nhạt, Yard xanh lục nhạt, Entrance đỏ nhạt); số ô tối đa ≈ 64 + 18 + (D=6, N=16: 16·6 + 22·6 ≈ 230) ≈ **310**, chấp nhận được với `Image`; nếu chậm thì gộp ô thành mảng (🔨 quyết).
**Save đồ đã đặt**: save là `(c, r, rotation)` số nguyên, **cho phép âm**; không đổi định dạng. `Resolve` dời đồ sai vùng (ví dụ bếp save cũ nằm trong sàn 3×6, bàn trong phòng bếp) ra ô đúng vùng gần nhất, không mất; save dev cũ bị dời một lần (game chưa phát hành). Reset Save Data xoá hết như D-005.
**Hàng rào (user chốt 2026-12-09)**: chỉ **cột/trụ**, **bỏ thanh nằm ngang**; hình tạm `Fence_PH_<w>x<h>` là trụ vuông.

**(ĐÃ LÀM ở 52356ba, bị Phiên 2d sửa ở phần bếp/sân) Tác động và việc cho 🔨 (kế hoạch Phiên 2c; ước 0,5–1 phiên Sonnet high, chưa đo; **nhỏ hơn Phiên 2b** vì 2b đã tham số hoá mọi thứ qua `GridMath.CAxis/RAxis`)**:
| Hạng mục | Thay đổi |
|---|---|
| `GridMath` | đổi hằng/công thức như trên; viết lại `GridMathTests` (công thức, round-trip, `DepthKey`, `FloorBoundsFor` 8..16) |
| Sàn, mép, tường, phòng bếp | `BuildFloor`/`BuildWalls`: thêm `KitchenFloor_PH`, tường ngăn thấp `WallKitchenRight` (hở cửa `r ∈ [2,4)`) và `WallKitchenBottom`, `KitchenDoor_PH`; tường sau = mặt thẳng đứng dọc cạnh `r = 0` (đáy `CAxis·N`, cao `WallHeight`), tường trái = mặt thẳng đứng dọc cạnh `c = 0` (đáy `RAxis·N`); gờ tường; **cổng** trên tường sau và **cửa hông** trên tường trái (`r ∈ [6,8)`) thay cửa trái cũ; không có tường dưới/phải |
| Nội thất | `FurnitureWorldView`: hộp tạm = mặt trên + hai mặt nhìn thấy (hướng `+r` và hướng `+c`), đều là hình bình hành theo `CAxis`/`RAxis`; thứ tự theo `DepthKey`; xoay 90° đổi dấu chân và hướng mặt (mỗi món sau này cần hai hình 3/4) |
| Lưới Build, nhấc/đặt | ô `BuildCell_PH` đổi theo hai trục; `PlaceController` chọn ô qua `WorldToCell` mới; test con trỏ giả |
| Người, spot | `RestaurantSpots`: điểm xuất hiện phía trên cổng, đường đi vào cổng, spot nấu phía `+c` của bếp, thu ngân; `RestaurantSpotsWanderTests` |
| Bố cục mặc định, lối vào, phòng bếp | `FurnitureLayout` bảng mặc định, vùng `Kitchen/Entrance/Main`, `CanPlace` cấm lối vào + ô trước cửa bếp + đồ sai vùng, `Resolve`; `FurnitureServiceTests` và test bố cục mặc định (3 bàn hợp lệ trong 8×8 và không chồng lối vào) |
| Camera | `RestaurantCameraSizeTests` 4 tỉ lệ: lề trên thêm cho hàng chờ; sàn 8×8..16×16 vừa khung; kéo/zoom giữ |
| Khu ngoài trời | cây, hàng rào hai bên (**chỉ trụ, bỏ thanh ngang**), sân sau (nền cỏ + luống) `_PH`; không bo góc |
| Cất `_Old/` | hình/prefab sàn bình hành 2b cất `_Old/` bằng Unity; vẽ lại từ đầu |
**Rủi ro**: test toạ độ đỏ hàng loạt (viết lại theo công thức mới); save dev cũ có đồ nằm ở lối vào/khu mới thì `Resolve` dời (không mất, game chưa phát hành); sorting nhìn xiên cần xem bằng mắt 4 tỉ lệ; cổng ở tường sau làm khách chui qua tường nên cần thứ tự vẽ khách/tường đúng. **Thứ tự**: Phiên 2c làm trước Phiên 3 và Task 6 (sàn mở rộng).

**Tác động và việc cho 🔨 (kế hoạch Phiên 2d: bếp ngoài sàn + sân sau ngoài sàn; ước 1 phiên Sonnet high, chưa đo)**:
| Hạng mục | Thay đổi |
|---|---|
| Vùng và `FurnitureLayout` | bỏ `Size = 10`/`KitchenCols/Rows` trong sàn; thêm `enum Zone { Main, Kitchen, YardBottom, YardRight, Entrance, None }` và `ZoneOf(c, r, N, D)`; `CanPlace/TryRotate/TryFirstFree/Resolve/DefaultSlot` nhận `(N, D)` thay `Size`, kiểm vùng ∈ `AllowedZones` của món; cho phép `c < 0`; bếp mặc định `(−3, 1)` xoay 90° |
| `FurnitureCatalog` | thêm `AllowedZones` (dữ liệu) cho từng món |
| `GridMath` | thêm `RestaurantBoundsFor(N, D)` (hợp sàn + bếp + sân), bỏ/đổi `FloorBoundsFor`; `CellToWorld/WorldToCell` giữ (đã chạy với cột âm); test thêm ô âm, round-trip cột âm |
| Công thức `N`, `D` | `RestaurantConfig`: `FloorSizeForLevel(Lv)` (đã có) + `YardDepthForLevel(Lv) = 2 + ⌊Lv/10⌋` (Q-Y); `FurnitureService` đưa `N, D` cho layout; test: tăng cấp không làm đồ đã đặt thành sai vùng (bất biến tăng trưởng) |
| Sàn/tường/sân (`RestaurantSceneBuilder`) | phòng bếp ra ngoài: sàn `KitchenFloor_PH` ở cột âm, tường trái `c = −3`, tường dưới thấp; tường sau kéo qua phòng bếp; tường trái sàn chính thấp đoạn `r ∈ [0,6)` hở cửa; sân chữ L `Yard_PH` (hai tứ giác) + hàng rào trụ ở mép ngoài; bỏ tường bếp trong sàn của 2c |
| Build grid, `PlaceController` | vẽ ô `BuildCell_PH` theo vùng (màu khác); `WorldToCell` cho phép ô âm; chạm ngoài mọi vùng = không đặt; chọn ô qua `ZoneOf` |
| `RestaurantSpots` | điểm trung gian cửa bếp `(0, 3)`; điểm nấu/bưng ở cột âm; khách/nhân viên đi ra sân qua mép sàn (điểm sân) |
| Camera | dùng `RestaurantBoundsFor(N, D)`; `RestaurantCameraSizeTests` 4 tỉ lệ 8×8 D=2 .. 16×16 D=6 |
| Save | `PlayerSave` giữ `(c, r, rot)` int, âm hợp lệ; test load save cũ (bếp/bàn nằm sai vùng) → `Resolve` dời, không mất |
**Rủi ro**: test 2c đỏ hàng loạt (toạ độ bếp trong sàn); Build grid ~310 ô ở cấp cao (xem hiệu năng); thứ tự vẽ bếp/tường thấp/khách cần xem bằng mắt; chạy trước Phiên 3.

## 6. Khách

### 6.1 Khách thường
Giữ 3 loại (Normal, Gourmet, Hurry); kiên nhẫn × hệ số chất lượng (mục 4.3). Khách đến ngẫu nhiên như cũ, nhân hệ số chất lượng và Biển hiệu.

### 6.2 Khách iconic **[user chốt phần chính]**
- **Là gì**: khách quen có câu chuyện, một tính cách, một mini game riêng, điểm thân thiết riêng. Có huy hiệu nổi trên đầu (object `IconicBadge_PH_48x48`) và tên.
- **Xuất hiện**: chỉ khi người chơi ở màn quán (không sinh khi vào trận, ra nền, mở popup toàn màn tính như ở quán; chi tiết dừng đếm ngược ở 6.2.2). **Tỉ lệ theo từng khách đến (user chốt 2026-12-10):** mỗi khách đến quán bốc một lần: 10% iconic, 20% sự kiện, còn lại khách thường (`IconicConfig.IconicChance/EventChance`, thay bộ đếm giờ riêng và mốc 5 phút cũ). 10% iconic nhân hệ số thân thiết (`AffinityMultipliers`, trung bình các khách chưa ngồi; **[TEMP]**), chọn khách theo cùng trọng số; chỉ khi sau khi ngồi còn ≥ 1 bàn trống. Chất lượng phục vụ đã đổi tần suất khách đến chung (`QualityEffect.ArrivalInterval`) nên tự kéo theo cả hai loại.
- **Chống kẹt quán** **[user chốt]**: chỉ sinh iconic mới nếu sau khi ngồi vẫn còn ≥1 bàn trống cho khách thường (bàn khởi điểm 3 → tối đa 2 iconic cùng lúc; tăng theo số bàn).
- **Vòng đời**: đến → ngồi bàn (như khách thường, nhưng **không gọi món thường**, chờ người chơi) → hiện bong bóng "Giúp" → người chơi bấm → popup giới thiệu → mini game → kết quả. Khách chiếm bàn đó tới khi giải quyết hoặc hết giờ **[user chốt]**: bàn bị mất và kiên nhẫn của khách thường ngoài hàng chờ vẫn chạy.

#### 6.2.1 Thắng / thua
- **Thắng**: nhận quà (Coin + thuốc EXP, nhân hệ số mức thân thiết) + cộng điểm thân thiết; khách ăn như bình thường rồi trả tiền (Coin món × hệ số mức); bàn trả.
- **Thua hoặc hết giờ**: khách bỏ đi, **trừ điểm thân thiết** (không tụt dưới sàn mức đã mở), không quà. **Một ván thua là bỏ đi luôn**; đếm ngược 5 phút là hạn để **bắt đầu** ván **[đề xuất, đã chốt Q-F 2026-12-09 theo đề xuất; câu gốc: có cho chơi lại ván trong lúc còn giờ không?]**.
- **Thoát giữa ván** (nút Thoát, hoặc app ra nền): đề xuất ra nền = tạm dừng ván; nút Thoát = **thua** có hộp xác nhận.

#### 6.2.2 Đếm ngược "bắt đầu" **[user chốt cơ chế, số đề xuất]**
- Giờ thật, **5 phút** (config); chỉ chạy khi người chơi ở màn quán (Lobby không popup toàn màn); rời quán, ra nền, vào trận, mở popup toàn màn thì **tạm dừng**; không chạy offline.
- Tắt hẳn app khi iconic đang ngồi: khách biến mất, **không phạt thân thiết** **[đề xuất]** (tránh phạt oan; không lưu khách iconic đang ngồi vào save).
- Hiển thị: vòng đếm trên huy hiệu + dòng "Khách quen đang đợi" ở Alerts (không dấu "!").

### 6.3 Độ thân thiết **[user chốt cấu trúc, số đề xuất]**
| Mức | Tên | Điểm tối thiểu | Hệ số thưởng | Mở khi lên mức |
|---|---|---|---|---|
| 0 | Lạ | 0 | ×1,0 | — |
| 1 | Quen | 30 | ×1,2 | cốt truyện đoạn 1 + quà một lần (Coin) |
| 2 | Thân | 80 | ×1,5 | đoạn 2 + quà một lần (Material) |
| 3 | Thân thiết | 160 | ×2,0 | đoạn 3 + quà một lần (thuốc EXP) |
| 4 | Tri kỷ | 280 | ×2,5 | đoạn 4 (kết) + nội thất trang trí độc quyền (đã làm Phiên 5d: Cô Mai chậu hoa, Chú Tư mũ bảo hiểm, Thầy Khoa bảng chữ; `FurnitureDefinition.StoryGift`, không bán, vào Kho khi mở đoạn 4, cờ `AffinityEntry.GiftGranted`, nêu trong popup "Cốt truyện mới!"; điểm Trang trí 8 là số TẠM chờ user duyệt) |
- Thắng `+10`, thua/bỏ đi `−8`; điểm không tụt dưới ngưỡng của **mức đã đạt** (sàn mức). 3 trận thắng liên tiếp lên Quen; về Tri kỷ cần ~28 thắng, dùng để cân thời gian chơi.
- Độ khó theo thân thiết **[user chốt hướng, số đề xuất]**: mức cao hơn thì thêm giờ/lượt: Lật hình +2 lượt lật mỗi mức; Nối cặp +6 giây mỗi mức; Wordle +10 giây mỗi mức (6 lượt cố định theo luật Wordle).
- Cốt truyện khách: văn bản ngắn (3–4 câu mỗi đoạn, tiếng Việt, song ngữ theo `Language` của game) trong ScriptableObject khách; xem lại ở **Hồ sơ khách** (màn mới, mục 8). Nội dung 3 khách mẫu: 🎨 đề xuất dàn ý ở Phụ lục A; câu chữ cuối do user duyệt.

### 6.4 Khách sự kiện **[user chốt cơ chế; 3 loại, ngưỡng 50]**
Không mini game; **popup 2–3 lựa chọn**, mỗi lựa chọn có chi phí và kết quả; lựa chọn **miễn phí mở khi mục liên quan ≥ 50 điểm** (ngưỡng trong config); **đếm ngược 1–2 phút**, hết giờ thì chọn mặc định (lựa chọn xấu nhất). Không chiếm bàn (đứng ở cửa); cũng chỉ tạm dừng khi rời màn quán như iconic. Tần suất: 20% mỗi khách đến (xem 6.2), tối đa 1 cùng lúc, cách khách iconic ≥ 1 phút. Lựa chọn miễn phí mờ kèm dòng "Cần {mục} đạt {n}" khi chưa đủ điểm; lựa chọn trả phí kiểm Coin.

| Loại | Mục | Lựa chọn (đề xuất) |
|---|---|---|
| Đòi nợ | An toàn | 1) Trả tiền: tốn Coin = 3 phút thu nhập lý thuyết, khách đi. 2) **Nhờ bảo vệ** (mở khi An toàn ≥ 50): miễn phí, khách đi. 3) Lờ đi (mặc định khi hết giờ): miễn phí nhưng khách quậy: độ bẩn +10 và kiên nhẫn khách thường ×0,8 trong 3 phút |
| Chê quán | Vệ sinh | 1) Mời nước xin lỗi: tốn 1 phút thu nhập. 2) **Dọn ngay** (mở khi Vệ sinh ≥ 50): miễn phí, độ bẩn −20. 3) Mặc kệ (mặc định): khách đến ×1,25 (thưa hơn) trong 3 phút |
| Giả trang đối thủ | Phục vụ nhanh | 1) Tặng món: tốn 2 phút thu nhập. 2) **Phục vụ ưu tiên** (mở khi Phục vụ nhanh ≥ 50): miễn phí, thưởng nhỏ bằng 1 phút thu nhập vì "đánh bại" đối thủ. 3) Mặc kệ (mặc định): kiên nhẫn khách thường ×0,8 trong 3 phút |
Tên sự kiện, lời thoại và con số trên là **[đề xuất]** (Q-G: số do 🔨 mô phỏng rồi báo bảng để user duyệt). Khách sự kiện không có thân thiết. Ảnh mô phỏng mục 7.

## 7. AFK mới **[user chốt]**
- Vào nền hoặc tắt app: lưu `thu nhập lý thuyết/giây` (đã nhân hệ số khách đến theo **điểm chất lượng lúc thoát**) như cách "chốt lúc thoát" hiện nay.
- Mở game, vắng **≥ 5 phút**: popup **báo cáo** "Rời X giờ Y phút · Thu Y Coin (+Z thuốc EXP) · Tối đa 12 giờ"; **tự cộng ví**; bấm OK đóng. Quá 12 giờ thì phần dư mất (như trần cũ); báo "Đã đạt tối đa 12 giờ".
- Thu = `thu nhập lý thuyết × hệ số cố định` (gợi ý **0,3**, config `_afkFixedFactor`; **đã chốt Q-H 2026-12-09 theo đề xuất; câu gốc**). Thuốc EXP: 500 Coin = 1 như cũ.
- Lưu không được: Coin vẫn vào ví, popup báo "chưa lưu được dữ liệu", lưu lại lần sau (luật cũ giữ).
- Bỏ nút "Thu AFK" ở cột phải và `AfkCollect` trên quán; mục `Alerts` còn dòng AFK? **[đề xuất]**: bỏ, vì không còn gì để thu.
- Giờ server như Online; khách iconic/sự kiện **không** xảy ra khi AFK.
- Tính theo `AfkService` hiện có: đổi `hệ số theo chất lượng` thành hằng và đổi bước "thu" thành "tự cộng"; không đổi mô hình lưu cốt lõi.

## 8. Giao diện và luồng màn

Hình tạm theo luật dự án (mục 10). Thanh nút phải hiện nay: Alerts / Menu / (Thu AFK sẽ bỏ).
| Màn/popup | Mở từ | Nội dung |
|---|---|---|
| **Chất lượng** | bấm thẻ sao (như cũ) | 9 mục, nút Mua/Nâng cấp từng mục, bảng tác dụng (mục 4.6) |
| **Cửa hàng (lọc)** | nút Mua ở mục chất lượng → vào Build + Cửa hàng đã lọc theo mục; có chip "Mục: Vệ sinh" để bỏ lọc | như `restaurant-furniture-shop.jpg` + dòng "Cần Lv X" cho món chưa mở |
| **Khách iconic trên quán** | tự | huy hiệu + vòng đếm ngược trên khách; bong bóng "Giúp" |
| **Giới thiệu ván** | bấm "Giúp" | ảnh khách, tên, mức thân thiết, luật 1 dòng, phần thưởng, nút Chơi / Để sau (Để sau = không phạt, đếm ngược vẫn chạy) |
| **Mini game** | từ popup trên | màn kín ngoài thanh trên (giờ, lượt); nút Thoát (xác nhận); Lật hình / Nối cặp / Wordle |
| **Kết quả** | cuối ván | Thắng: quà, thanh thân thiết + hiệu ứng lên mức; Thua: khách bỏ đi, thanh thân thiết giảm; nút Đóng |
| **Hồ sơ khách** | nút mới trong Menu quán ("Khách quen") | lưới 3 khách; panel chi tiết: mức, thanh, 4 đoạn cốt truyện (khoá/mở) |
| **Popup sự kiện** | tự (khách ở cửa) | tên sự kiện, 2–3 lựa chọn (chi phí/kết quả), đồng hồ 1–2 phút |
| **Popup báo cáo AFK** | mở game sau ≥5 phút | báo cáo + OK (mục 7) |
| **Sàn mở rộng** | luôn | ô chưa mở hiện mờ + nhãn "Lv X" |
Các số mục của ảnh mô phỏng (file mockup quán): 1 Chất lượng, 2 Cửa hàng lọc, 3 Khách iconic, 4 Giới thiệu/Kết quả, 5 Ba mini game, 6 Hồ sơ khách, 7 Sự kiện, 8 Báo cáo AFK, 9 Sàn mở rộng.
Menu quán thêm mục **Khách quen**; thứ tự **[đề xuất]**: Xây dựng, Xếp nhân vật, Nâng cấp, Khách quen. Cập nhật [screen-flow.md](../../design/screen-flow.md) (đã sửa trong lượt này). Ảnh tham khảo sẵn dùng cho khung popup/danh sách: `restaurant-furniture-shop.jpg`, `restaurant-character-placement.jpg`; mini game không có ảnh tham khảo, dùng mô phỏng HTML; user thấy sai ý thì xin ảnh một lần.

### 8.1 Màn Cốt truyện và popup mở khoá **[đề xuất 2026-12-10, user duyệt ảnh trước khi 🔨 làm]**
Ảnh mô phỏng: [2026-12-10-story-hub-mockup.html](2026-12-10-story-hub-mockup.html) (mục 10–13); bố cục theo `ReferenceImages/story-hub-en.png` (user gửi 2026-12-10).
- **Vào từ đâu**: ô **Cốt truyện** của thanh dưới (ô thứ 3, đang khoá "Sắp có"; đề xuất mở khoá khi dựng màn này). Panel kín màn như Nhân vật/Màn chơi; đổi tab thanh dưới thì thoát. Trang con có nút **Quay lại** về màn Cốt truyện.
- **Màn Cốt truyện**: tiêu đề trên-trái, thanh tài nguyên giống các panel khác, MỘT thẻ lớn **Màn đánh** + BA thẻ nhỏ **Nhân vật** (spin-off), **Khách quen**, **Sự kiện** (khoá "Sắp có"). Mỗi thẻ: ảnh `_PH`, tên, mô tả ngắn, chip trạng thái. Nền mờ + chỗ cho ảnh nhân vật lớn (`StoryBG_PH_1920x1080`).
- **Trạng thái các thẻ**: Màn đánh và Nhân vật: chip "Chưa có nội dung", bấm mở trang rỗng (lần này chưa có dữ liệu; stage kind Story vẫn dùng `StoryPlaceholderPopup`). Sự kiện: khoá, bấm hiện "Sắp có". Khách quen: "n / 12 đoạn đã mở" + dấu đỏ **Mới** khi còn đoạn chưa xem.
- **Trang Khách quen**: 3 cột (Cô Mai, Chú Tư, Thầy Khoa), mỗi cột: chân dung, tên, mức thân thiết, thanh, 4 đoạn (tên đoạn đề xuất ở Phụ lục A: Cô Mai: Quên ví / Mùi mắm tôm / Góc phố của mẹ / Chậu hoa tặng quán; Chú Tư: Thách ăn hết mẹt / Chuyện chở khách đêm / Chuyến xe đầu tiên / Mũ bảo hiểm; Thầy Khoa: Chữ đố mỗi bữa / Tiếc học trò cũ / Cuốn sổ từ vựng / Bảng chữ; tên chữ cuối do user duyệt). Đoạn mở: nút **Xem lại** (đã xem) hoặc **Xem** + dấu **Mới** (chưa xem); đoạn khoá: mờ, "???", ghi "Mở ở <mức>"; khách chưa gặp: dấu hỏi, cả 4 khoá. Xem = `StoryPlayerPopup.Play(StoryScript)`.
- **Popup "Cốt truyện mới!"**: khi khách iconic **lên mức** có mở đoạn (Quen, Thân, Thân thiết, Tri kỷ theo 6.3), hiện trên màn quán **sau khi đóng popup Kết quả** (không chồng hai popup; nhiều đoạn cùng lúc thì lần lượt). Nội dung: chân dung, "Bạn vừa mở khoá một cốt truyện mới", "<Khách> · Đoạn n: <tên>", hai nút **Xem** (phát bằng `StoryPlayerPopup`, xong về quán) và **Huỷ** (đóng, xem sau). Đoạn mở **luôn lưu** (ở `PlayerSave`, dữ liệu mức/đoạn đã mở như đã làm Phiên 5) dù chọn gì; Huỷ thì đoạn vẫn "chưa xem" → dấu **Mới** ở thẻ Khách quen và chấm đỏ trên ô Cốt truyện, kèm một dòng trong Alerts ("Cốt truyện mới: … bấm để xem").
- **Đã xem**: phát hết hoặc bấm Bỏ qua trong `StoryPlayerPopup` = đã xem (bỏ dấu Mới); Xem lại không đổi gì. Cần thêm cờ "đã xem" mỗi đoạn trong save (int bitmask mỗi khách).
- **Hồ sơ khách** (Menu quán → Khách quen, đã làm Phiên 5) **giữ nguyên**, dùng chung dữ liệu; hai nơi cùng gọi `StoryPlayerPopup`.
- **Hình tạm** `_PH`, không bo góc (trừ hình tròn chân dung): `StoryBG_PH_1920x1080`, `StoryCardBig_PH_520x360`, `StoryCardSmall_PH_380x170`, `StoryNewBadge_PH_90x50`.

## 9. Mini game (bản 31/12 làm 3)
Mọi trò: màn kín, thanh trên có tên khách + đồng hồ/lượt, nút Thoát (xác nhận), kết quả Thắng/Thua; dữ liệu màn trong ScriptableObject; logic thuần tách khỏi view (`IMiniGame` trả `Win/Lose/Running`), có thể test EditMode.

| # | Trò | Khách (chủ đề) | Luật thắng / thua | Thời lượng | Làm | 31/12 |
|---|---|---|---|---|---|---|
| 1 | **Lật hình** | **Cô Mai bán hoa hay quên món**: "khách hay quên mình gọi gì" | lật thẻ **hình món** ghép đủ 6 cặp (lưới 4×3) trong giới hạn lượt lật (14 lượt + 2/mức); thua khi hết lượt hoặc hết giờ | ~40 s | DỄ | ✅ |
| 2 | **Nối cặp** (Pikachu) | **Chú Tư xe ôm ăn khoẻ**: "ghép hết mẹt" | xoá hết cặp **hình giống nhau** (ô là icon bún, đậu, chả, rau, mắm…) nối bằng đường ≤3 đoạn gấp khúc trên lưới 8×6; thua khi hết giờ; không có nước đi thì xáo (tối đa 2 lần) | ~60 s (+6 s/mức) | VỪA | ✅ |
| 3 | **Wordle** (tiếng Anh) | **Thầy Khoa giáo làng đố chữ** | đoán từ 5 chữ trong 6 lượt (xanh/vàng/xám); thua khi hết lượt hoặc hết giờ | ~90 s (+10 s/mức) | VỪA | ✅ |
| 4 | Tìm điểm khác | khách soi hoá đơn | tìm 5 điểm khác giữa 2 hình bàn ăn; sai >3 lần thua | 45 s | KHÓ (mỗi màn cặp hình) | sau |
| 5 | Nối màu (Flow) | thợ điện/thợ nước sửa quán | nối cặp cùng màu không cắt nhau, phủ lưới | ~90 s | KHÓ/ĐẮT (mỗi màn phải kiểm giải được) | sau |

- **Hình tạm** (user chốt 2026-12-09: ô Nối cặp là **hình**, không chữ): Lật hình và Nối cặp dùng **`Image` không `Text`**: mỗi loại món là một `Image` hình có sẵn của Unity (vuông, tròn, tam giác…) đổi màu/hình khác nhau (`Tile_Bun_PH_96x96`, `Tile_Dau_PH_96x96`, `Tile_Cha_PH_96x96`, `Tile_Rau_PH_96x96`, `Tile_Mam_PH_96x96`, …), thay được qua Inspector bằng icon món thật sau; mặt sau thẻ `Card_PH_96x96`; Wordle là ô chữ vuông (chữ là nội dung trò). Không bo góc.
- **Danh sách từ Wordle (đề xuất, 30 đáp án chủ đề quán, Cần user duyệt)**: SAUCE, SPICE, CHILI, LEMON, MANGO, PEACH, GRAPE, BREAD, TABLE, PLATE, SPOON, KNIFE, CHAIR, STOVE, BASIL, PASTE, FRIED, SALTY, SWEET, TASTY, SPICY, CRISP, FRESH, BROTH, SNACK, DRINK, WATER, TOAST, STEAK, BACON. Danh sách **từ hợp lệ khi đoán** (không phải đáp án) cần bộ từ 5 chữ cái tiếng Anh thông dụng (~2–3 nghìn từ) lấy từ nguồn giấy phép dùng được; 🔨 nêu nguồn, user duyệt giấy phép trước khi thêm file dữ liệu **[Q-I đã chốt 2026-12-09: 30 đáp án duyệt; nguồn + giấy phép bộ từ hợp lệ 🔨 nêu, user duyệt]**. Mỗi lượt khách chọn đáp án ngẫu nhiên không trùng lượt gần nhất.
- **Độ khó theo thân thiết**: mục 6.3. Số trên là **[đề xuất]**.
- Wordle 90 s **[user chốt chấp nhận]**.

## 10. Hình ảnh quán (isometric) và hình tạm
- **Phong cách** **[user chốt 2026-12-09]**: theo ảnh `restaurant-layout-catmart-en.webp` (thay ba ảnh garden/farm/sea, user 2026-12-09): sàn bình hành đáy ngang, tường sau + tường trái, khu ngoài trời bao quanh, nội thất vẽ 3/4 từ trên xuống (mục 5.5). `restaurant-room-isometric-en.jpg` không còn là mẫu sàn. Bản 31/12 vẫn dùng hình tạm; **art thật để sau** (mục 11).
- **Luật hình tạm**: chỉ hình có sẵn của Unity, `Image` component; **không bo góc** (UISprite bo góc bị user chê, dùng `Image` không sprite cho khối chữ nhật); không sinh hình lúc chạy; mọi hình/âm/hiệu ứng tạm là object/asset đặt tên `<Tên>_PH_<rộng>x<cao>`, thay được qua Inspector. Ví dụ mới: `IconicBadge_PH_48x48`, `Dirt_PH_64x32`, `Card_PH_96x96`, `FloorExpand_PH_*` (mờ), mỗi nội thất mới `Furn_<Tên>_PH_*`.
- **Sàn mở rộng**: mục 5.3–5.5 (dựng trên sàn bình hành, sau Phiên 2b).
- Mọi hình cũ bị thay (nếu có, vd sự cố `!`) cất `_Old/` theo luật designer 2026-11-21; scene/prefab đang dùng không trỏ `_Old/`.

## 11. Phạm vi theo giai đoạn **[user chốt bảng MVP vs sau]**
| Có 31/12 (MVP) | Để sau |
|---|---|
| 9 mục chất lượng, tính điểm, màn xem + nút Mua; tác dụng khách đến/kiên nhẫn/bonus; **bỏ "!" và Xử lý sự cố**; AFK tính ngầm + popup tự cộng, bỏ nút Thu AFK; Vệ sinh động | AFK nâng cao, két tiền |
| Nâng cấp mới (Tốc độ, Khu chờ), mở món, mở khoá theo cấp ≤20 | Cổng nguyên liệu Lv21–40, trần cấp nhân vật >20 |
| **Đổi sàn sang bình hành (Phiên 2b)** + sàn mở rộng 8×8 → 12×12 | Sàn tới 16×16 (Lv21–40); biến thể ngoài trời biển |
| 3 mini game (Lật hình, Nối cặp, Wordle) + 3 khách iconic + thân thiết 5 mức (3 đoạn cốt truyện mẫu mỗi khách tối thiểu; đoạn 4 nếu kịp) | Tìm điểm khác, Nối màu, iconic thứ 4+ |
| Khách sự kiện 3 loại | thêm loại sự kiện |
| ≈14 nội thất `_PH` | nội thất còn lại, art thật isometric |
Cắt khi trễ (từ dưới lên): đoạn cốt truyện 4 → Wordle (giữ Lật hình + Nối cặp) → mở khoá sàn mở rộng (giữ 10×10 cố định) → Vệ sinh động (về tĩnh) → khách sự kiện → hồ sơ khách → ... **không cắt**: bỏ "!" + 9 mục + AFK mới (nền móng).

## 12. Cập nhật tài liệu khác (🎨 đã sửa bản nháp trong lượt này, **chờ user duyệt cuối**)
- `design/game-design.md` mục Quán + AFK + Thời tiết: ghi nhãn "NHÁP 2026-12-09, chờ duyệt" và trỏ về spec này.
- `design/screen-flow.md`: màn mới ở bảng "Các màn".
- `design/ideas.md`: hạng mục "Đang bàn".
- **`vision/vision.md`: user cho phép sửa hai chỗ (Q-J, 2026-12-09), 🎨 đã sửa**: (1) câu "gần như tự chạy" thêm khách quen (mini game) và khách sự kiện; (2) mục Ngoài phạm vi bỏ "Cấp nhân vật (chưa thiết kế)", Trong phạm vi thêm cấp người chơi/nhân vật. Kèm một chữa theo hệ quả (bỏ "!" và Q-A): câu "họ tự đi lại trong quán và giúp xử lý sự cố" thành "họ tự đi lại trong quán". Còn chờ user duyệt cuối.

## 13. Dữ liệu, save, server
- **D-005**: dữ liệu lưu mới chỉ qua `PlayerSave`/`SaveService`; máy giữ (server/tiền không đổi). Trường mới (tên **[đề xuất]**): `RestaurantDirt` (float), `RecentServe` (20 số), `Affinity` (danh sách `{customerId, points, highestLevelReached, storySeen}`), `IconicLastSpawn` (thời điểm, chống lặp), `QualityDay…` (giữ nguyên số liệu Chuyên cần 7 ngày đã có). **Reset Save Data xoá toàn bộ** các trường này (đúng luật cứng); test Reset phải đếm các trường mới.
- Trường cũ về sự cố (điểm 10 sự cố gần nhất): bỏ khỏi logic; giữ trường trong class để save cũ nạp được, không dùng (`[Obsolete]`), xoá ở dọn dẹp sau.
- Khách iconic đang ngồi, đếm ngược, popup sự kiện, ván mini game đang chơi: **không lưu**.
- Nâng cấp mới thêm vào `UpgradeCatalog`; `UpgradeEffect` thêm giá trị **ở cuối** (`CookSpeed`, `ServeSpeed`, `CashierSpeed`, `WaitingLine`, `MenuDishes`) vì enum lưu dạng số.
- Cấp người chơi lấy từ `PlayerSave` hiện có (`PlayerLevelService`); trần 20 giữ (cổng 21–40 để sau).

## 14. Kiểm thử (tóm tắt, chi tiết ở kế hoạch)
- Logic thuần EditMode: trung bình chất lượng (bỏ Thời tiết khi nắng), nội suy tác dụng 0/50/100, độ bẩn tăng/giảm/trần, Phục vụ nhanh cửa sổ 20, Chuyên cần ×100, AFK ngầm + trần 12 giờ + tự cộng + lưu lỗi, thân thiết (cộng/trừ/sàn mức), chống kẹt (≥1 bàn trống), đếm ngược tạm dừng, ba mini game (thắng/thua/hết giờ), sự kiện (lựa chọn mở theo ngưỡng), `Resolve` sàn đổi kích thước, Reset.
- Mô phỏng `RestaurantSimulation`: quán 3 bàn, chất lượng 0/50/100 → số khách/giờ; kiểm "AFK < chơi thật" và không kẹt khi 2 iconic ngồi.
- PlayMode/ảnh 4 tỉ lệ: màn Chất lượng, popup mini game, sàn mở rộng.

## 15. Câu hỏi: đã chốt và còn mở
**User chốt 2026-12-09 theo đề xuất** (qua 🧭): Q-A nhân vật trong quán chỉ làm cảnh · Q-B bỏ Nhóm E (ẩn chất lượng) của spec UI 2026-12-05 · Q-D lưu 20 khách gần nhất · Q-E mỗi cấp không bắt buộc mở gì · Q-F thua = bỏ đi luôn, ra nền = tạm dừng · Q-H hệ số AFK cố định 0,3 · Q-I 30 đáp án Wordle (🔨 nêu nguồn + giấy phép bộ từ hợp lệ, user duyệt trước khi thêm file) · Q-J sửa `vision.md` hai chỗ · Q-L ba khách Cô Mai, Chú Tư, Thầy Khoa (đoạn nối `story-core.md` cần Designer Cốt truyện duyệt).
**Số liệu, user chốt cách làm: 🔨 mô phỏng cân bằng rồi báo BẢNG SỐ để user duyệt sau** (số đề xuất là khởi điểm trong config): Q-C độ bẩn · Q-G sự kiện · Q-K thân thiết, tần suất iconic/sự kiện, đếm ngược · Q-M điểm và giá nội thất.
**Còn mở (hình ảnh quán, đổi sàn, 2026-12-09)**:
| Mã | Câu | Đề xuất |
|---|---|---|
| Q-N (đã vượt bởi Q-S) | Góc xiên của sàn bình hành: `Shear` = bao nhiêu? | 0,25 (dx/dy = 0,5, ≈27° so với phương dọc, đo từ ảnh garden); hay giống ảnh farm/sea hơn? |
| Q-O | Tường: lấy kiểu ảnh nào? garden: tường sau có cửa kính + tường trái thấp; farm: tường trái cao bằng gỗ + mái hiên; sea: gần như không tường | garden |
| Q-P | Khu ngoài trời bản 31/12 | garden: nền xanh + cây + hàng rào + luống vườn `_PH`; biển để sau |
| Q-R | Ảnh mô phỏng bản 2 (sàn bình hành, Pikachu là hình) | đã vượt: Phiên 2b 🔨 đã làm sàn bình hành; thay bằng sàn chữ nhật nghiêng (Q-S…Q-V) |
| Q-W | Phòng bếp: chỉ nhận bếp + nội thất nấu, bàn/trang trí không vào? | đồng ý (Đ.X) |
| Q-X | Phòng bếp cố định 3×6 ở 31/12 hay mở rộng theo cấp? | cố định, mở rộng để sau |
| Q-Y | Quy tắc lớn dần của sân sau (ngoài sàn)? | (A, đề xuất) sàn chính 8→16 mỗi 5 cấp như cũ, sân sâu `D = 2 + ⌊Lv/10⌋` (2→6); (B) sàn cố định 8×8, chỉ sân lớn; (C) xen kẽ |
| Q-Z | Bàn ngoài trời khi trời mưa? | (A, đề xuất) 31/12 không khác biệt, thời tiết chỉ tác động qua mục chất lượng Thời tiết xấu; (B) không dùng được nếu không có mái |
| Q-S (user chốt 2026-12-09) | Số đo nghiêng: lấy từ ảnh catmart-shell (`ψ ≈ 14,7°`, co dọc 0,585; `CAxis = (1, −0,153)`, `RAxis = (−0,26, −0,585)`) | đồng ý lấy số đo; hoặc nghiêng nhẹ hơn cho dễ nhìn |
| Q-T (nới 2026-12-09: sàn chính vẫn vuông, bếp/sân là vùng riêng ngoài sàn, mục 5.6.1) | Sàn vuông N×N (đã chốt 8×8 → 16×16, mở rộng thêm 1 hàng + 1 cột mỗi 5 cấp) hay chữ nhật như ảnh (≈ 10 cột × 8 hàng, `Size` thành `Cols × Rows`, Lv40 ≈ 18×16)? | giữ vuông (ít đổi code, `FurnitureLayout.Size` giữ int) |
| Q-U | Vị trí khu (bảng mục 5.6): cổng giữa tường sau, thu ngân bên phải cổng, bếp dọc tường trái, bàn ở giữa, bàn 4+ ưu tiên sân sau, sân sau mở rộng xuống/phải, hàng chờ phía trên cổng | đồng ý |
| Q-V | Cửa hông trên tường trái (ván gỗ + chuông) dùng làm gì? | chỉ làm cảnh ở 31/12, để dành lối shipper |

## 16. Rủi ro
- Nhiều thứ đụng tiền và save (AFK, IncomeCalculator, PlayerSave): dùng Opus 5.5 high cho 🔨 các task đó ([agent-routing](../../studio/agent-routing.md)).
- Đổi mô hình chất lượng đụng nhiều test (`RestaurantQuality`, `IncidentDirector`, `RestaurantSceneTests`, `LobbyPagesTests`, `SmokeLoopTests`).
- Sàn mở rộng cần đổi cách dựng sàn (mục 5.4) và **đổi sang hình bình hành trước** (mục 5.5, Phiên 2b): nhiều test toạ độ đỏ hàng loạt, sorting 3/4, camera rộng hơn cao, lưới Build thay bằng object.
- Khối lượng mini game + 3 khách + cốt truyện lớn so với 31/12: đã có thứ tự cắt (mục 11).
- Cổng Lv21–40 chưa có số, không làm trước 31/12; dữ liệu thang mở rộng chỉ ghi sẵn.

## Phụ lục A. Dàn ý 3 khách iconic mẫu **[đề xuất, nháp]**
| Khách | Mini game | Tính cách | Dàn ý 4 đoạn |
|---|---|---|---|
| **Cô Mai** (bán hoa chợ) | Lật hình | hay quên, tốt bụng | 1) quên ví, hứa trả sau; 2) quên cả tên món, nhớ mùi mắm tôm hồi nhỏ; 3) kể mẹ từng bán bún đậu ở đúng góc phố này; 4) tặng chậu hoa trang trí độc quyền |
| **Chú Tư** (xe ôm) | Nối cặp | ăn khoẻ, nói to, ngoài thô trong mềm | 1) thách ăn hết mẹt; 2) kể chuyện chở khách đêm; 3) từng chở Péo?/nhân vật lúc mới tới (liên kết cốt truyện chung, user duyệt); 4) tặng mũ bảo hiểm trang trí |
| **Thầy Khoa** (giáo làng về hưu) | Wordle (EN) | nghiêm nhưng thích đố | 1) đố một chữ mỗi lần ăn; 2) tiếc học trò cũ; 3) bí mật cuốn sổ từ vựng; 4) tặng bảng chữ trang trí |
Đoạn nối với `story-core.md` (thế giới Threat City) do 🧭/Designer Cốt truyện duyệt để không lệch cốt truyện chung.

## Phụ lục B. Bản sửa D-017 đề xuất (để 👑 CEO ghi vào `decisions.md` khi user duyệt; 🎨 không sửa file đó)
```
### D-017 — Sàn quán: hình chữ nhật nghiêng (thay hình thoi isometric và hình bình hành) (2026-12-09)
- Bối cảnh: spec tilemap 2026-11-23 chọn sàn hình thoi (Tilemap `Grid` Isometric); D-017 bản đầu (2026-12-09) đổi sang hình bình hành đáy ngang; sau khi thấy bản vẽ, user nhận sàn bình hành làm hình vẽ không đều và chọn hình chữ nhật nghiêng theo ảnh `ReferenceImages/restaurant-layout-catmart-shell-en.webp` (2026-12-09, qua 🧭 Nội dung game #1).
- Quyết định (user chốt 2026-12-09, gồm Q-S…Q-V): sàn là hình chữ nhật nhìn xiên; **phòng bếp riêng 3×6 ô nằm NGOÀI sàn, nhô ra bên trái (cột −3..−1), tường riêng, một cửa thông sang sàn chính; sân sau chữ L (dưới + phải) NGOÀI sàn, sâu D ô, đặt được bàn ngoài trời và trang trí, lớn dần theo cấp; MỘT hệ toạ độ ô chia vùng (Main, Kitchen, YardBottom, YardRight, Entrance), mỗi món có `AllowedZones`; `N` và `D` chỉ tăng nên đồ đã đặt luôn hợp lệ** (user chốt 2026-12-09); hàng rào chỉ trụ, không thanh ngang; `GridMath` (một chỗ duy nhất): `CellToWorld(c, r) = (c·1 − r·0,26, −c·0,153 − r·0,585)`, `CAxis = (1, −0,153)`, `RAxis = (−0,26, −0,585)`, `DepthKey = r + 0,262·c`; số đo lấy từ ảnh (user duyệt Q-S). Cổng vào ở tường sau (phía trên), khu nấu bên tường trái, dưới và phải là sân sau không tường; sàn chính mở rộng 1 hàng + 1 cột mỗi 5 cấp (lấn vào sân), sân sâu thêm 1 ô mỗi 10 cấp (đề xuất Q-Y). Lưới Build giữ ô `IsoShapes.Face` (không Tilemap).
- Lý do / đánh đổi: hình vẽ đều hơn bình hành, tỉ lệ sàn gần 16:9; phải viết lại công thức và test `GridMath`, tường, cổng, bố cục mặc định, spot, camera (🔨 Phiên 2c, 2d); hình sàn bình hành cất `_Old/`; quán trên màn nhỏ hơn vì khung gồm bếp và sân.
- Trạng thái: Accepted (khi user duyệt mục 5.6 spec thiết kế lại quán). Thay D-017 bản bình hành; thay phần hình sàn ở mục 6 spec tilemap 2026-11-23.
```
