# Spec tổng Kattery v2: tái thiết lõi Quán + Trận

> **Trạng thái:** **user duyệt 2026-12-23** ("Duyệt spec"). vision.md và D-024 đã sửa theo mục 9. 🎨 Nội dung game v2 · Spec tổng Kattery.
> **Sửa 2026-12-24 theo [spec Quán](2026-12-24-kattery-restaurant-farm-design.md):** quán 16×16, sân 48×48, công trình đặt tự do, 2 bản thiết kế, bỏ nâng quầy và thêm bàn. Chỗ nào hai spec khác nhau thì spec Quán đúng.
> **Loại:** spec khung. Không có kế hoạch code riêng; mỗi phần ở mục 7 có spec chi tiết + kế hoạch riêng, viết ở kênh riêng.
> **Nguồn:** brainstorm user ↔ 🧭 Nội dung game v2 #1 ngày 2026-12-23 (ghi chú Leader, mục "CHỐT TRẬN" và "CHỐT QUÁN vòng 1"), và 5 câu user trả lời trong kênh này cùng ngày. Ghi "(user chốt)" là lời user; ghi "(đề xuất 🎨)" là phần Designer tự điền, user sửa được.

## 1. Kattery là gì

**Tên:** Kattery = *Kat* (cat/kitten) + *-tery* (eatery). Thay tên BunDauPeo (user chốt 2026-12-23).

**Chủ đề:** mèo, drama, trend, quán ăn (user chốt). Không còn quán bún đậu mắm tôm.

**Một câu mô tả (đề xuất cho vision):** Kattery là game 2D quản lý quán ăn của mèo, kết hợp trận cờ chiến thuật theo lượt và gacha nhân vật, xoay quanh drama và trend của khách; chơi trên Android màn ngang và web, tải miễn phí, có mua trong game và quảng cáo thưởng; cần mạng, mọi tài nguyên do server giữ.

**Vì sao đổi (từ brainstorm):** quán cũ gần như tự chạy và AFK nên người chơi ít việc để làm; trận cũ (turn-based theo tốc độ, AUTO) ít quyết định. v2 cho người chơi một chuỗi sản xuất để chọn (farm → bếp → quầy) và một bàn cờ mà mỗi nước đi là một quyết định. Chủ đề mèo + drama nhắm nhóm người chơi của các game quán mèo và game drama (tham khảo Leader đã nghiên cứu: Cats & Soup, Cat Snack Bar, Gossip Harbor, Hay Day).

**Mục tiêu:**
- Một vòng chơi khép kín Quán ↔ Trận, mỗi bên cần bên kia (mục 2).
- Thêm vật phẩm mới chỉ bằng dữ liệu, không viết code (mục 3).
- Server kiểm soát và bảo vệ toàn bộ tài nguyên (mục 3.3).

**Không làm (non-goals) trong v2:** AFK; mở rộng quán quá 16×16; mini game khách quen (tạm bỏ); cốt truyện chương (gác lại, mục 6.2).

**Thất bại dù chạy được (anti-goals):** quán lại thành thứ tự chạy, người chơi không phải chọn gì; trận dài lê thê (lý do user bỏ màn đấu kiểu Pokemon); tài nguyên sửa được từ máy người chơi.

## 2. Vòng chơi chính

**Vòng tròn chính** (user chốt 2026-12-23, qua 🧭): "quán sinh tiền- tiền nâng nhân vật- nhân vật combat- lên cấp user - mở khóa công trình- nâng cấp công trình để quán phục vụ khách- quán sinh tiền ....". Quán và Trận phải cần nhau: thiếu một bên thì vòng đứt.

```
                 ┌──────────────► (1) QUÁN SINH COIN ───────────────┐
                 │        farm → Inventory → bếp → quầy → khách       │
                 │                                                    ▼
 (6) CÔNG TRÌNH TỐT HƠN                                    (2) COIN NÂNG NHÂN VẬT
     phục vụ nhiều khách hơn,                                  (cấp nhân vật: chỉ Coin;
     nấu nhanh/nhiều hơn → nhiều Coin hơn                      thăng cấp: + NL thăng cấp từ boss)
                 ▲                                                    │
                 │                                                    ▼
 (5) NÂNG CÔNG TRÌNH                                       (3) NHÂN VẬT ĐÁNH TRẬN CỜ
     cấp người chơi + bản thiết kế (boss)                      ải thường, ải boss
     + thời gian (tăng tốc: Gem / quảng cáo)                          │
                 ▲                                                    ▼
                 └────── (4) LÊN CẤP NGƯỜI CHƠI: mở khoá công trình ◄─┘
                         (EXP người chơi đến từ Trận)

 Nhánh phụ đổ vào vòng:  Trận → nguyên liệu hiếm (món hot) → (1)
                         Trận boss → bản thiết kế → (5); NL thăng cấp → (2)
                         Gem (nạp, nhiệm vụ, thưởng lần đầu) → gacha nhân vật mới → (3); tăng tốc → (5)
```

Vì sao mỗi bên cần bên kia:
- **Trận cần Quán:** nhân vật chỉ lên cấp bằng Coin, và Coin chỉ đến từ quán (cùng thưởng phụ).
- **Quán cần Trận:** công trình chỉ mở và nâng được khi cấp người chơi đủ, mà EXP người chơi chỉ đến từ Trận; nâng còn cần bản thiết kế ải boss; món hot cần nguyên liệu hiếm từ Trận.

Chi tiết từng khâu:

1. **Farm** (user chốt): công trình đặt tự do trên sân, ngoài vành cấm quanh quán; mỗi công trình sản xuất 1 loại nguyên liệu theo giờ thật, kể cả khi tắt game. Bấm thu → vào **Inventory** (kho chung, có giới hạn). Không còn chuyển tay giữa các kho (Leader đề xuất, user đồng ý).
2. **Bếp chế biến** (user chốt): là công trình trên ô farm, mở khoá đầu tiên. Chọn món, nấu theo giờ, món ra **Quầy order** (giới hạn).
3. **Thực đơn** (user chốt): mỗi ngày tối đa 3 **món hot** (trend), mỗi món cần ≥2 nguyên liệu; phải nấu món đó mới phục vụ được. Món trend giá cao (Leader đề xuất ×2, số chốt ở spec Quán); hiện như bảng tin mạng xã hội.
4. **Khách** (Leader đề xuất, user đồng ý): chỉ đến khi người chơi đang ở quán, gọi món có trên quầy, trả Coin. **Khách quen** đưa đơn đặc biệt mở drama; một số đưa **đơn chiến đấu** = 1 ải thiết kế riêng (user chốt).
5. **Trận** cho thứ quán không tự làm ra: **nguyên liệu hiếm** (ải thường), **bản thiết kế công trình** và **nguyên liệu thăng cấp** (ải boss), **vé quét**.
6. **Coin là chi phí duy nhất để lên cấp nhân vật** (user chốt: "tiền nâng nhân vật"; **bỏ thuốc EXP**, user chốt 2026-12-23). Vượt trần thì thêm nguyên liệu thăng cấp. Số Coin mỗi cấp chốt ở spec Thăng cấp; **Gem** quay gacha và tăng tốc xây/nâng.
7. **EXP người chơi đến từ Trận** (user chốt). Đề xuất 🎨: giữ luật hiện tại, EXP = thể lực đã trừ khi vào trận (quét cũng tính).
8. **Cấp người chơi** mở khoá công trình và cho phép nâng cấp công trình, kèm bản thiết kế ải boss (user chốt).
9. **Công trình tốt hơn → quán phục vụ nhiều khách hơn → nhiều Coin hơn** (user chốt). Chốt ở spec Quán: nâng farm = ra nhiều hơn, nâng Bếp = nhiều suất mỗi mẻ và quầy chứa nhiều hơn. Quầy và bàn không nâng, không thêm.

## 3. Tài nguyên v2

### 3.1 Bảng

| Tên | Loại | Nguồn | Dùng để | Ghi chú |
|---|---|---|---|---|
| Coin | Tiền tệ | Khách trả ở quán; lên cấp người chơi; Shop; nhiệm vụ | Nâng cấp nhân vật; xây/nâng công trình; Shop | Không còn AFK |
| Gem | Tiền tệ | Nạp; nhiệm vụ; thưởng màn lần đầu; Hộp quà | Gacha; tăng tốc xây/nâng; Shop | Giữ luật gacha hiện tại |
| Nguyên liệu farm | Item | Công trình farm | Nấu món | Mỗi công trình 1 loại |
| Nguyên liệu hiếm | Item | Ải thường (đề xuất 🎨: cả ải boss) | Nấu món hot cần nó | Cầu nối chính Trận → Quán |
| Món đã nấu | Item | Bếp | Bán ở quầy → Coin | Nằm trên quầy, giới hạn |
| Bản thiết kế công trình | Item | Ải boss | Nâng công trình | Tuần tự: bản cấp N chỉ dùng nâng lên cấp N (user chốt) |
| Nguyên liệu thăng cấp | Item | Ải boss | Thăng cấp nhân vật vượt trần 20/30/40/50… | Mỗi mốc thăng cấp một loại khác (user chốt) |
| Vé quét | Item | Chốt ở spec Trận (đề xuất 🎨: nhiệm vụ ngày + thưởng màn lần đầu) | Quét ải đã qua | Có Auto trong trận từ 2026-12-24 (user đổi), quét vẫn giữ |
| ~~Thuốc EXP~~ | — | — | — | **Bỏ** (user chốt 2026-12-23); cấp nhân vật chỉ tốn Coin |
| Mảnh nhân vật | Item (đề xuất 🎨) | Gacha ra nhân vật trùng | Nâng sao | Luật nâng sao giữ |
| Thể lực | Chỉ số tài khoản | Hồi 1/5 phút (giờ server); nhiệm vụ khung giờ | Vào trận, quét | Giữ như hiện tại (đề xuất 🎨) |
| ~~Material~~ | — | — | — | **Bỏ** (user chốt) |

### 3.2 Item và Inventory (user chốt)

- Mọi thứ không phải Coin/Gem/Thể lực là **Item**, gọi chung một loại dữ liệu; người chơi nhận được thì vào **Inventory**. Mục đích (lời user): thêm vật phẩm dễ, quản lý tốt hơn, thay đổi nhanh.
- Đề xuất 🎨 cho spec chi tiết: mỗi Item là một mục dữ liệu (id, tên qua Localization, icon, loại, giới hạn chồng). Thêm Item mới = thêm một mục dữ liệu, không sửa code. Kho nội thất hiện có (Kho của chế độ Xây dựng) là chỗ cần xem có gộp vào Inventory hay không, chốt ở spec Quán.

### 3.3 Server giữ hết (user chốt)

Lời user: "đẩy hết lên server đi, cái gì nằm trong inventory thì đẩy hết lên. Tôi muốn kiểm soát được toàn bộ tài nguyên cũng như bảo mật chúng".

- Server giữ: Coin, Gem, Inventory, thể lực, vé, nhân vật, mảnh, sao, cấp người chơi, cấp nhân vật, tiến độ ải, công trình (loại, cấp, giờ xây xong), hàng nấu và hàng sản xuất (giờ bắt đầu), số món nội thất trang trí đã mua.
- Máy chỉ giữ: cài đặt, vị trí nội thất trang trí và món được khách quen tặng, cờ đã xem, bộ nhớ đệm hiển thị.
- **Đề xuất 🎨 cách server kiểm chuỗi Quán** (để Coin không vượt số món đã nấu, dù khách đến vẫn do máy mô phỏng):
  1. Thu farm: server tính số nguyên liệu theo giờ server từ lúc bắt đầu sản xuất, cộng vào Inventory (trần kho).
  2. Nấu: server trừ nguyên liệu, ghi giờ bắt đầu; hết giờ thì món ra quầy (trần quầy).
  3. Bán: máy báo "khách mua món X"; server trừ món X trên quầy, cộng Coin theo giá hôm nay. Không có món thì từ chối.
  4. Giới hạn tốc độ bán (đề xuất 🎨): không quá số khách tối đa/phút theo cấp quán, chặn gửi dồn.
- Thưởng trận: server tính và trao (như hiện nay), gồm Item.
- Sao Combat 2 trên server (`96f1ff1`, đã push, **chưa deploy**): không deploy; xử lý ở spec Trận.
- Hệ quả lớn: Coin, quán và cấp chuyển từ máy lên server. Cấp người chơi/nhân vật lên server vốn đã là việc bắt buộc sau 31/12 ([D-016](../../decisions/decisions.md)). Chống gian lận nâng từ "mức 2" (chỉ Gem/nhân vật) lên toàn bộ tài nguyên.

## 4. Trận cờ (khung; chi tiết ở spec Trận)

> **Chi tiết và bản mới nhất: [spec Trận cờ](2026-12-24-kattery-chess-battle-design.md) (user duyệt 2026-12-24).** Bản đó đã làm xong và thay chiến đấu cũ trong game (user đồng ý sau chơi thử 2, 2026-12-25). Spec đó thay các ý sau của mục này (user chốt 2026-12-24): hồi chiêu tính theo nước của **bên mình**; **bỏ** bắt tốt qua đường; chỉ thắng khi **Vua địch chết**; **50 lượt** cố định mọi màn; Vua không có ngoại lệ đánh 2 đòn.

Tất cả dưới đây user chốt 2026-12-23 (ghi chú Leader, "CHỐT TRẬN" và vòng 2–4), trừ chỗ ghi đề xuất.

- **Bàn:** 6×6. Đặt tối đa 6 quân; bắt buộc có **Vua** (tạm = nhân vật chính). **Hậu** rất mạnh, chiếm 2 slot, tối đa 1.
- **Class cờ:** mỗi nhân vật mang một class cờ, đi theo luật cờ vua. Giữ nhập thành và bắt tốt qua đường; bỏ chiếu. Vua máu rất cao, tấn công rất yếu. Mạnh/yếu từng class: user bổ sung dần.
- **Xếp quân trước trận** (user chốt sau khi chơi spike, 2026-12-23): người chơi đặt quân chỉ trong **2 hàng đầu phía mình**, và lúc xếp đã thấy vị trí quân địch.
- **Phe địch** (user chốt, như trên): không bắt buộc 6 quân; mỗi màn thiết kế riêng (level design) sao cho người chơi cùng cấp vẫn thắng được.
- **Lượt:** theo lượt, ở map thường người chơi đi trước. Mỗi lượt chọn 1 quân, làm đúng 1 việc: đi, ăn, dùng 1 Kĩ năng, hoặc Ulti.
- **Skill:** mỗi quân 3 **Kĩ năng** (buff / debuff / di chuyển / tấn công) + 1 **Ulti**. Kĩ năng tấn công và Ulti đánh thẳng ô, không bị đánh trả. Ulti đánh vùng ô (1 ô, chữ thập, 2×2…) hoặc buff/debuff, hiện cutscene. Hồi chiêu tính theo số nước của chính quân đó (cả đi lẫn dùng skill); Ulti hồi lâu hơn Kĩ năng. Bỏ nội tại.
- **Ăn quân:** camera zoom vào 2 quân, mỗi bên tự đánh 1 đòn (bên ăn trước, bên kia đánh trả nếu còn sống); sát thương tính cả buff/debuff đã dùng. Thủ chết → bên ăn chiếm ô; thủ sống → bên ăn bật về ô cũ; bên ăn chết → ô trống. Máu không hồi trong trận.
- **Chỉ số:** HP, ATK, Crit (mở rộng sau). Bỏ Thủ, Tốc độ.
- **Thắng/thua:** thắng khi Vua địch chết hoặc Vua địch không còn quân bảo vệ. Có số nước tối đa; hết mà chưa thắng = thua. Không có sao, không có wave.
- **Có Auto** (user đổi 2026-12-24 sau chơi thử 1, thay "Không AUTO"; chi tiết ở [spec Trận cờ](2026-12-24-kattery-chess-battle-design.md) 6.3); ải đã qua quét bằng vé.
- **Ải boss** rơi bản thiết kế và nguyên liệu thăng cấp. **Đơn chiến đấu** của khách quen là ải thiết kế riêng.
- **Còn mở (spec Trận):** mạnh/yếu từng class; số nước tối đa mỗi ải; nguồn vé quét; AI địch; luật bắt Vua (vòng 2 có ý "ai bắt Vua được đánh 2 lần, so le với Vua", vòng 4 chốt mỗi bên 1 đòn: cần user xác nhận Vua có ngoại lệ không); thưởng chi tiết.
- **Spike web** (🎨 Spike Trận cờ web): user đã chơi thử, nhận xét "ý đồ đang giống như đã bàn" (2026-12-23). 5 đề xuất còn chờ user ghi ở `spike-tran-co.md` (thư mục notes chung của luồng); spec Trận chốt, spec tổng không hỏi lại.

## 5. Quán + farm (khung; chi tiết ở spec Quán)

User chốt 2026-12-23, trừ chỗ ghi đề xuất.

- **Hình:** quán isometric hình thoi, **cố định 16×16**, không mở rộng (mẫu `ReferenceImages/restaurant-layout-target-en.png`). Nằm giữa sân **48×48**; phần đất ngoài quán là farm.
- **Trong quán:** 3 thứ đặt cố định: quầy order, 12 bộ bàn ghế (mỗi bộ 1×2 ô), lối vào; thêm cầu thang 3×3. Lưới nội thất 16×16 để trang trí.
- **Công trình** (farm + bếp) đặt tự do trên sân, mỗi loại 1 cái. Cấp người chơi mở khoá công trình và cấp. Bấm vào công trình để xem nâng được không: cần đủ cấp người chơi + bản thiết kế đúng cấp. Không còn menu nâng cấp. Xây/nâng tốn thời gian (đề xuất 🎨: kèm Coin); tăng tốc bằng Gem hoặc xem quảng cáo, tối đa 2 lần quảng cáo/ngày.
- **Nhân vật trong quán:** tối đa 5, không tác động gì, chỉ để ngắm làm việc.
- **Thời tiết:** ngẫu nhiên nắng/mát/mưa, chỉ hình ảnh. **Ngày đêm** theo giờ Việt Nam.
- **Khách quen:** đơn đặc biệt mở drama (dùng lại hệ khách quen + `StoryScript` hiện có, đề xuất Leader); đơn chiến đấu. Mini game: bỏ tạm.
- **Còn mở (spec Quán):** danh sách công trình, nguyên liệu, món; số giờ, trần kho, trần quầy, giá; cách chọn 3 món hot mỗi ngày; giá món trend; cấp người chơi tối đa và mở khoá theo cấp; nhiệm vụ thay "Thu AFK lần đầu", "Mua nâng cấp quán đầu tiên"; kho nội thất gộp Inventory hay không.

## 6. Phần khác

### 6.1 Menu mặt tiền + chuyển cảnh (user chốt)

Menu game là **mặt tiền lối vào quán** trong phố isometric (`ReferenceImages/title-storefront-city-isometric-en.jpg`). Bấm Start: camera thu nhỏ dần, làm mờ tới mất 2 khung tường phía trước → thấy trong quán.

**User bổ sung 2026-12-24** (duyệt spec Quán): Menu và quán cùng thời tiết và ngày đêm; chuyển cảnh học God of War: camera không cắt, vừa chuyển vừa nạp dữ liệu, không có màn hình nạp. Phần quán đã lo ở [spec Quán mục 3.9](2026-12-24-kattery-restaurant-farm-design.md); spec Menu lo chuyển động camera và hành động che lúc nạp.

### 6.2 Cốt truyện (user chốt lại 2026-12-26)

- Cốt truyện mới của user (2026-12-26): Cát, thành phố mèo Thread City chia theo quận; phần mở đầu có trong demo. Bản Péo và Đại Hội Đấu Bếp (`story-core.md`, nhánh `docs/cot-truyen-spec`) vẫn **lỗi thời**.
- Drama đến từ đơn khách quen. Mỗi màn quest có một mẩu truyện, user viết ([spec hành trình](2026-12-26-kattery-demo-journey-design.md) mục 4.1).

### 6.3 Đổi tên (user chốt: tên hiển thị + mã gói)

- Đổi: tên app, logo, chữ trong game, trang itch, `productName` → `Kattery`, mã gói Android `com.sweetyuu.bundaupeo` → `com.sweetyuu.kattery`. **Phải xong trước khi lên CH Play công khai** (đổi sau = app mới).
- Giữ: namespace `BunDauPeo.*`, asmdef, thư mục, tên server `BunDauPeoServer`, repo. Người chơi không thấy.
- Việc liên luồng, 👑 nắm (đăng nhập Google Play Games gắn với mã gói, cần xem lại cấu hình).

### 6.4 Shop gộp (user chốt)

Gộp shop build (nội thất, công trình) và shop nạp chính thành **1 Shop**. Chi tiết ở spec Shop.

## 7. Cách dựng: lõi mới cạnh lõi cũ (user chọn 2026-12-23)

**Các cách đã cân nhắc:**

| Cách | Được | Mất | Chọn |
|---|---|---|---|
| Lõi mới cạnh cũ | Mỗi phần thử độc lập, game không vỡ giữa chừng; dùng lại phần còn giữ | Một thời gian hai bản cùng tồn tại | ✅ user chọn |
| Sửa dần code hiện có | Ít file mới | Code cũ gắn chặt luật cũ (wave, tốc độ, AFK, chất lượng): sửa nhiều, dễ sót | |
| Project Unity mới | Sạch nhất | Mất Online, UI nền, Localization, ~2100 test; tốn nhất | |

**Luật dựng:**
- Trận cờ và Quán+farm viết thành phần mới trong folder tính năng mới (luật `new/`/`old/`, [structure](../../project/structure.md)). Code/asset bị thay chuyển vào `old/` kèm `.meta` **khi phần mới chạy được**, không xoá.
- Dùng lại: nhân vật, gacha, Online/đăng nhập, UI nền (D-022), Localization, khách quen + `StoryScript`, `PlayerSave`/`SaveService` (D-005).
- **Save v2 mới, không chuyển save cũ.** Reset Save Data vẫn xoá toàn bộ, hỏi xác nhận.
- **Bước 0, trước khi code bất cứ phần nào của v2: xoá hết save cũ** (user chốt 2026-12-23): save trên server (mọi tài khoản, cả môi trường `development` lẫn `demo`/môi trường khác đang có) và save cục bộ trên máy dev/máy thử. Xoá dữ liệu server là việc không hoàn tác: kênh làm bước này nêu rõ môi trường + số tài khoản và xin user xác nhận ngay trước khi xoá. Code đọc save cũ (migration) không cần viết.
- Sơ đồ Archify (`docs/diagrams/`) và graphify cập nhật trong từng spec chi tiết khi tới giai đoạn code.

### 7.1 Phạm vi bản đầu (khoanh vùng, user yêu cầu 2026-12-23)

Bản đầu Kattery chỉ có những gì dưới đây; thứ không có trong danh sách thì chưa làm. **Số lượng nội dung là đề xuất 🎨**, user sửa; số liệu cân bằng (giờ, giá, tỉ lệ) chốt ở spec chi tiết.

**Đổi 2026-12-26 (user duyệt, [spec hành trình](2026-12-26-kattery-demo-journey-design.md)):** 3 chương 30 màn + 5 màn Khó; trần cấp người chơi 30; thăng cấp tới 40; khởi đầu Cát (Vua) + nữ chính (Mã). Bảng dưới đã sửa theo.

**Tính năng có trong bản đầu:**

| Phần | Có | Chưa có |
|---|---|---|
| Vào game | Đăng nhập (giữ), menu mặt tiền, Start → chuyển cảnh vào quán | Cốt truyện mở đầu |
| Item + Inventory | Danh mục Item, Inventory trên server, màn xem Inventory | Bán/đổi Item |
| Quán | Thoi 16×16: quầy order, bàn, lối vào; nội thất trang trí (giữ hệ cũ); khách thường; thời tiết + ngày đêm | Khách iconic/sự kiện, mini game |
| Farm + bếp | Công trình farm, Bếp, thực đơn 3 món hot/ngày, quầy | |
| Công trình | Xây/nâng theo cấp người chơi + bản thiết kế + thời gian; tăng tốc bằng Gem | Tăng tốc bằng quảng cáo thật (chỉ quảng cáo test nếu có) |
| Khách quen | Hệ cũ + 1 khách quen mẫu có 1 đơn drama + 1 đơn chiến đấu | Thêm khách quen, cốt truyện chương |
| Trận cờ | Bàn 6×6, 6 class cờ, 3 Kĩ năng + 1 Ulti, ăn quân zoom, quét bằng vé | (Auto thêm lại 2026-12-24, user) |
| Màn chơi | 3 chương 30 màn, màn 10 mỗi chương là boss; 5 màn Khó | Chương 4 trở đi |
| Nhân vật | Gacha 1 banner (giữ), nâng sao (giữ), lên cấp bằng lọ EXP và Coin, thăng cấp 20 → 30 → 40 | Mốc 40 trở lên |
| Cấp người chơi | EXP từ Trận, mở khoá công trình; trần 30 | Trần cao hơn |
| Shop | Shop gộp: nội thất, gói Gem giữ chỗ | Nạp tiền thật (sau, như D-007) |
| Online khác | Nhiệm vụ, Hộp quà, Hồ sơ (giữ; sửa việc nhắc AFK/nâng cấp quán) | |

**Danh mục Item bản đầu (đề xuất 🎨):**

| Nhóm | Số loại | Nguồn |
|---|---|---|
| Nguyên liệu farm | 3 (mỗi công trình farm 1 loại) | Farm |
| Nguyên liệu hiếm | 2 | Ải thường, ải boss |
| Món đã nấu | 6 (mỗi ngày chọn 3 làm món hot; mỗi món 2 nguyên liệu, ít nhất 2 món cần nguyên liệu hiếm) | Bếp |
| Bản thiết kế | 2 = cấp 2, cấp 3, dùng chung cho 4 công trình | Ải boss |
| Nguyên liệu thăng cấp | 3 (I: 20 → 30, II: 30 → 40, III để dành) | Ải boss, màn Khó |
| Lọ EXP | 3 (20, 100, 500 EXP) | Trận, lên cấp người chơi |
| Vé quét | 1 | Chốt ở spec Trận |
| Mảnh nhân vật | 1 mỗi nhân vật trong banner | Gacha trùng |

**Người chơi mới bắt đầu với (đề xuất 🎨):** Cát (class Vua) + nữ chính (class Mã), một ít Coin và Gem, Inventory có sẵn ít nguyên liệu để nấu món đầu tiên trong hướng dẫn. Công trình: chưa có gì; hướng dẫn cho xây **Bếp đầu tiên** (user chốt), rồi 1 công trình farm. Nhân vật trong banner hiện có được gán class cờ, mỗi class ít nhất 1 người.

### 7.2 Thứ tự làm

**Bước 0:** xoá hết save cũ (mục 7, luật dựng), xin user xác nhận ngay trước khi xoá.

**Thứ tự spec chi tiết** (mỗi cái một kênh 🎨, rồi kế hoạch, rồi 🔨). User chốt 2026-12-23: **làm Item + Inventory trước** cho chắc.

| # | Spec | Ghi chú |
|---|---|---|
| 1 | Item + Inventory + tài nguyên trên server | Nền chung cho Trận lẫn Quán (mục 3.2–3.3), dùng danh mục Item ở 7.1. Gồm bỏ Material, thuốc EXP; Coin/Gem/thể lực/Inventory/cấp trên server |
| 2 | Trận cờ | Sau khi user chơi spike web (đang làm song song, không chờ spec 1). Gồm thưởng trận, vé quét, ải boss |
| 3 | Quán + farm | Công trình, bếp, thực đơn món hot, quầy, khách, khách quen, thời tiết, ngày đêm |
| 4 | Shop gộp | |
| 5 | Menu mặt tiền + chuyển cảnh | |
| 6 | Thăng cấp nhân vật | Lên cấp bằng Coin; trần 20/30/40/50…, nguyên liệu thăng cấp mỗi mốc (bản đầu chỉ mốc 20 → 30) |
| — | Đổi tên Kattery | Liên luồng, 👑 nắm; trước CH Play công khai |

## 8. GIỮ / BỎ / ĐỔI so với hiện trạng

| Phần | Hiện trạng | v2 | Code/asset |
|---|---|---|---|
| Tên | BunDauPeo, quán bún đậu | **ĐỔI** → Kattery, quán của mèo | Tên hiển thị + mã gói (6.3) |
| Material | Thưởng màn, mua 6 nâng cấp | **BỎ** | `old/` |
| Coin | Khách + AFK, tính trên máy | **ĐỔI**: chỉ khách + thưởng; server giữ | |
| Gem, gacha, mảnh, nâng sao | Server giữ | **GIỮ** (mảnh thành Item, đề xuất 🎨); nâng sao bỏ phần cộng Thủ | |
| Thuốc EXP | Trận, lên cấp, khách 3%, AFK; chi phí chính của cấp nhân vật | **BỎ** (user chốt 2026-12-23); cấp nhân vật chỉ tốn Coin; lên cấp người chơi thưởng Coin, không còn 5 thuốc | `old/` |
| Thể lực | Server, 100, hồi 1/5 phút | **GIỮ** (đề xuất 🎨); thêm quét = thể lực + vé | |
| Nhiệm vụ, Hộp quà, Hồ sơ, đăng nhập | Server | **GIỮ**; quà Material đổi thành Item; nhiệm vụ AFK/nâng cấp quán thay | |
| AFK | Trần 12 giờ, popup thu | **BỎ** (farm chạy theo giờ thay) | `old/` |
| Quán tự chạy (dây chuyền nấu/phục vụ/thu ngân, kiên nhẫn) | Có | **ĐỔI** → farm → bếp → quầy → khách | `old/` phần bị thay |
| Sàn quán | Thoi 10×10, kế hoạch mở rộng 10×15 / 16×16 | **ĐỔI** → thoi 16×16 cố định, sân 48×48 | |
| 6 nâng cấp quán | Coin + Material | **BỎ** → nâng từng công trình (cấp + bản thiết kế + thời gian) | `old/` |
| Chất lượng quán (9 mục / 40-40-20), Chuyên cần | Có | **BỎ** | `old/` |
| Sự cố "!" | Đã bỏ ở redesign | **BỎ** | |
| Mưa (chỉ có hại) | Có | **ĐỔI** → nắng/mát/mưa chỉ hình ảnh + ngày đêm giờ VN | |
| Nội thất lưới 10×10, Kho nội thất | Có | **GIỮ** (trang trí, không còn điểm) | |
| Nhân vật trong quán ≤5 | Giúp xử lý sự cố | **ĐỔI**: chỉ để ngắm | |
| Khách quen, `StoryScript`, Hồ sơ khách | Có, kèm mini game | **GIỮ**, mini game **BỎ** tạm; thêm đơn drama, đơn chiến đấu | Mini game `old/` |
| Khách iconic / sự kiện | Có | **ĐỔI** → 1 mèo khách có 5 nhiệm vụ; khách sự kiện **BỎ** | `old/` |
| Chiến đấu turn-based theo tốc độ, đội 5, front/mid/back | Có | **BỎ** → trận cờ 6×6 | `old/` |
| Class 5 loại (đỡ đòn, đấu sĩ, hỗ trợ, xạ thủ, pháp sư, + Sát Thủ) | Có | **ĐỔI** → class cờ | |
| 3 hành động (thường/skill/ult), năng lượng | Có | **ĐỔI** → 3 Kĩ năng + 1 Ulti, hồi theo nước | |
| Chỉ số HP, Tấn công, Thủ, Tốc độ; chỉ số quán | Có | **ĐỔI** → HP, ATK, Crit; bỏ Thủ, Tốc độ, chỉ số quán | |
| Công thức sát thương | `ATK × hệ số × 100/(100+Thủ)` | **ĐỔI**: bỏ Thủ, thêm Crit (spec Trận) | |
| AUTO, x2, 60 vòng, wave | Có | **BỎ** AUTO cũ và wave (trận cờ có Auto riêng từ 2026-12-24); số nước tối đa thay 60 vòng | `old/` |
| Combat 2: Aura, Nội Tại, Chọn Lõi, 3 wave = 3 sao, Sát Thủ | Task 1–3 (`ab29e50`) có code; Task 8 server (`96f1ff1`) chưa deploy | **BỎ**, bị trận cờ thay; không deploy `96f1ff1` | `old/` |
| Màn chơi: chương/chapter, bản đồ, thủ lĩnh | Có | **GIỮ** khung chapter + ải boss; nội dung ải làm lại ở spec Trận | |
| Cấp người chơi | Trần 20, trên máy | **ĐỔI**: mở khoá công trình; lên server; trần chốt ở spec Quán | |
| Cấp nhân vật | Trần = cấp người chơi, trên máy | **ĐỔI**: trần 20/30/40/50…, thăng cấp bằng NL boss; lên server | |
| Cốt truyện (story-core, Threat City) | Có | **Gác lại**, coi là lỗi thời | Giữ tới spec Trận |
| Mini game khách quen | Có 3 | **BỎ** tạm | `old/` |
| Shop nội thất + shop nạp | Tách | **ĐỔI** → 1 Shop | |
| Kiếm tiền (gói Gem, thẻ tháng, quảng cáo thưởng) | Hướng D-007 | **GIỮ**; thêm tăng tốc bằng Gem/quảng cáo | |
| Bản demo itch.io (điểm dừng cấp 20, 2 chương × 10 màn, D-019) | Hoãn | Xét lại sau khi có v2 | |

## 9. Sửa vision và decisions (đã áp dụng sau khi user duyệt)

### 9.1 `docs/vision/vision.md`

- **Một câu mô tả:** thay bằng câu ở mục 1.
- **Trải nghiệm cốt lõi:** thay bằng vòng tròn mục 2: quán sinh Coin → Coin nâng nhân vật → nhân vật đánh Trận → lên cấp người chơi → mở khoá và nâng công trình → quán phục vụ nhiều khách hơn → nhiều Coin hơn (farm → Inventory → bếp → quầy → khách → Coin; Trận cờ cho nguyên liệu hiếm, bản thiết kế, nguyên liệu thăng cấp). Bỏ câu AFK.
- **Nền tảng:** thêm web; ghi server giữ mọi tài nguyên.
- **Phong cách:** chủ đề mèo, drama, trend; menu mặt tiền phố isometric; quán thoi isometric 16×16.
- **Trong phạm vi:** thay bằng bảng phạm vi bản đầu ở mục 7.1; cụ thể thay mục "Quán tự chạy…thu nhập AFK" và "Chiến đấu turn-based…Combat 2" bằng Quán + farm và Trận cờ; cấp nhân vật theo trần 20/30/40/50.
- **Bản demo itch.io:** ghi "xét lại sau v2".
- **Ngoài phạm vi:** thêm AFK, mở rộng quán, mini game (tạm), cốt truyện chương (gác).
- **Tiêu chí xong của MVP:** thay 5 bước bằng: (1) quay gacha; (2) thu farm, nấu 1 món hot, bán cho khách lấy Coin; (3) đặt đội lên bàn cờ, thắng 1 ải, nhận nguyên liệu hiếm; (4) xây hoặc nâng 1 công trình; (5) tắt mở lại, farm đã chạy theo giờ, tài nguyên còn nguyên (server).

### 9.2 `docs/decisions/decisions.md` — mục mới

```
### D-024 — Kattery v2: tái thiết lõi Quán + Trận, server giữ mọi tài nguyên (2026-12-23)
- Bối cảnh: user tái thiết lõi game và đổi tên BunDauPeo → Kattery (mèo, drama, trend, quán ăn), brainstorm với 🧭 Nội dung game v2 ngày 2026-12-23. Quán cũ tự chạy + AFK, trận cũ theo tốc độ + AUTO ít quyết định.
- Quyết định: (1) Trận cờ 6×6 thay chiến đấu cũ và Combat 2 (không deploy `96f1ff1`); (2) Quán thoi 8×8 cố định + farm theo giờ thật + bếp + thực đơn 3 món hot/ngày, bỏ AFK, chất lượng, 6 nâng cấp; (3) bỏ Material và thuốc EXP (cấp nhân vật chỉ tốn Coin); mọi vật phẩm là Item trong một Inventory; (4) server giữ toàn bộ tài nguyên (Coin, Gem, Inventory, thể lực, cấp); (5) đổi tên hiển thị + mã gói Android sang Kattery trước CH Play công khai, giữ namespace/server/repo; (6) dựng lõi mới cạnh lõi cũ, code bị thay vào `old/` khi bản mới chạy, save v2 mới không chuyển save cũ, và xoá hết save cũ (server + máy) trước khi code v2; (7) làm Item + Inventory trước, phạm vi bản đầu ở spec mục 7.1.
- Lý do / đánh đổi: nhiều quyết định hơn cho người chơi; thêm vật phẩm bằng dữ liệu; chống gian lận toàn bộ. Đổi lại: Coin, quán, cấp chuyển từ máy lên server (thêm việc server, mọi thao tác quán cần mạng); bỏ code Combat 2 đã làm; save cũ mất.
- Trạng thái: Accepted. Spec: docs/superpowers/specs/2026-12-23-kattery-v2-core-design.md. Thay một phần D-016 (cấp tính trên máy) và D-019/D-020 (demo, xét lại).
```

## 10. Những gì để lại cho spec chi tiết

Số liệu (giờ, giá, trần, tỉ lệ rơi), danh sách nội dung (class, công trình, nguyên liệu, món), giao diện từng màn (ảnh mô phỏng duyệt trước khi dựng), giao thức server, và các mục "Còn mở" ở mục 4, 5.

## Phụ lục: lời user trong kênh này (2026-12-23)

- Material: "Tôi nghĩ nên bỏ, còn về nguyên liệu thăng cấp thì mỗi lần thăng cấp là một nguyên liệu khác. Nếu có thể thì hãy cho nguyên liệu và vật phẩm thành Item gọi chung và để Inventory chứa chũng nếu user nhận được. Việc này giúp tôi thêm vật phẩm dễ dàng hơn, quản lý tốt hơn cũng như thay đổi nhanh hơn"
- Cốt truyện: "Gác lại, viết sau (Đề xuất)"
- Đổi tên: "Tên hiển thị + mã gói (Đề xuất)"
- Server: "đẩy hết lên server đi, cái gì nằm trong inventory thì đẩy hết lên. Tôi muốn kiểm soát được toàn bộ tài nguyên cũng như bảo mật chúng"
- Cách dựng: "Lõi mới cạnh cũ (Đề xuất)"
- Vòng tròn (qua 🧭): "quán sinh tiền- tiền nâng nhân vật- nhân vật combat- lên cấp user - mở khóa công trình- nâng cấp công trình để quán phục vụ khách- quán sinh tiền ...."
- Sau bản nháp đầu: "Bỏ thuốc exp đi, nếu muốn chắc chắn thì hãy làm items và inventory trước. Khoanh vùng sẵn game ban đầu có những gì. Trước khi làm thì hãy xóa hết save cũ đi."
