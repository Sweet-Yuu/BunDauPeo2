# Kattery v2: Đường đi của người chơi tới hết demo và hướng dẫn chơi

> **Trạng thái:** user duyệt bản 3 ngày 2026-12-26 ("Duyệt"), cùng ảnh mô phỏng bản 3. Kế hoạch: [2026-12-26-kattery-demo-journey](../plans/2026-12-26-kattery-demo-journey.md).
> **Đọc khi:** làm hướng dẫn người mới, mở khoá theo cấp, màn quest, lọ EXP, thăng cấp mèo.
> **Ảnh:** [ảnh mô phỏng](2026-12-26-kattery-demo-journey-mockup.html) · [sơ đồ hành trình](../../diagrams/kattery-demo-journey.html) · [kịch bản mở đầu](2026-12-26-kattery-intro-script.md) · ảnh tham khảo `ReferenceImages/tutorial-*`.

"Quest" trong lời user là nút **Màn chơi** trên thanh dưới. Chỗ ghi **(user)** là lời user đã chốt. Chỗ ghi **(đề xuất)** là số hoặc cách làm của 🎨, user sửa được lúc duyệt.

## 1. Mục đích

User: "vì game của tôi theo dạng tuyến tính và càng về sau càng mở khóa nâng cấp, tôi nghĩ chúng ta phải vạch ra đường đi từ lúc ban đầu cho người chơi cho đến lúc xong bản demo. Và chắc chắn phải có cả hướng dẫn chơi."

**Đạt được khi:**
1. Người mới đi từ màn tiêu đề tới lúc tự chơi được vòng Trận → nâng mèo → Quán mà không cần ai chỉ.
2. Mỗi cấp người chơi đầu game mở đúng một thứ, kèm lời giải thích ngắn và lợi ích của nó (user).
3. Demo đủ chơi ít nhất một tháng với người chơi khoảng 200 thể lực mỗi ngày.
4. Thêm một công trình hay tính năng mới sau này chỉ cần điền cấp mở và các bước hướng dẫn trong Inspector, không sửa code.

**Không làm trong demo:** màn đánh kiếm EXP (user: "sau này"), ải đặc biệt để nâng sao cho Cát (user: "bây giờ lượng content khá lớn"), chương 4, mèo cấp trên 40, màn báo hết demo (user: người chơi tự thấy hết nội dung), cốt truyện các chương (user tự viết; phần mở đầu đã có ở kịch bản mở đầu).

## 2. Các cách đã cân nhắc

| Chủ đề | Cách | Được | Mất | Chọn |
|---|---|---|---|---|
| Kiểu hướng dẫn | Tối nền, sáng một chỗ, mèo dẫn đường (Princess Connect) | Không bấm nhầm được, đã chứng minh ở game cùng loại | Phải gắn mã cho từng nút được chỉ | ✅ user |
| | Bảng chữ và hình tĩnh | Rẻ | Người chơi bấm qua, không nhớ | |
| Khoá màn quest | Theo cấp người chơi | Dễ kiểm nhịp | User không muốn | |
| | Địch mạnh dần, qua màn trước mới mở màn sau | Tự nhiên, sức mèo là bức tường | Phải cân địch bằng bot | ✅ user |
| Lọ EXP | Một loại, bấm là lên một cấp | Ít code | Thưởng đơn điệu | |
| | Ba cỡ, mèo có thanh EXP | Giống Princess Connect, dễ thưởng về sau | Thêm thanh EXP và chỗ chọn lọ | ✅ user |
| Bước hướng dẫn | Viết cứng từng bài trong code | Nhanh lúc đầu | Mỗi công trình mới lại sửa code | |
| | Mỗi bài là một asset, một bộ chạy chung | Thêm bài trong Inspector | Dựng bộ chạy trước | ✅ (đề xuất) |

## 3. Đường đi tổng thể

### 3.1 Bảng cột mốc

Ngày tính cho người chơi 200 thể lực mỗi ngày (20 trận). Là số mô phỏng, chưa có người thật kiểm.

| Cấp | Số trận cộng dồn | Khoảng ngày | Mở | Người chơi học | Hướng dẫn |
|---|---|---|---|---|---|
| 1 | 0 | 1 | Màn 1-1, đánh ngay trong intro | Đi quân, ăn quân | Bắt buộc |
| 2 | 1 | 1 | Quán (chỉ xem), nâng mèo bằng lọ EXP | Quán chạy như thế nào; trận cho lọ, lọ làm mèo mạnh | Bắt buộc |
| 3 | 2 | 1 | Gacha | Có thêm mèo, đưa mèo mới vào đội, nút Tự xếp | Bắt buộc |
| 4 | 3 | 1 | Bếp, Nhiệm vụ | Nấu, bán, có Coin; nhận thưởng nhiệm vụ | Bắt buộc |
| 5 | 7 | 1 | Ao cá | Nguyên liệu tự ra theo giờ | Bỏ qua được |
| 6 | 13 | 1 | Trại sữa | Hai nguyên liệu, nhiều món hơn | Bỏ qua được |
| 7 | 21 | 2 | Vườn trà | Đủ ba nguyên liệu, nấu món nào cũng được | Bỏ qua được |
| 8 | 31 | 2 | Mèo khách | Nhiệm vụ của khách và truyện | Bỏ qua được |
| 9 | 43 | 3 | Câu cá | Câu 5 lượt mỗi ngày, bán cá | Bỏ qua được |
| 10 | 57 | 3 | Món trend | Nguyên liệu hiếm từ trận, món giá gấp đôi | Bỏ qua được |
| – | thắng 1-10 | 8 | Thăng cấp mèo 20 → 30 | Dùng nguyên liệu boss | Bài cuối của hướng dẫn chung (user) |
| 11, 12 | 75, 95 | 4, 5 | Trang trí; Tầng 2 | | Bỏ qua được |
| 14, 15, 16, 17 | 141–225 | 8–12 | Cấp 2 của Bếp, Ao cá, Trại sữa, Vườn trà | Bản thiết kế 2 rơi ở boss 1-10 | Bài đầu có, sau chỉ báo |
| – | thắng **2-10** | 17 | Thăng cấp 30 → 40, **màn Khó** | | Bỏ qua được |
| 22, 24, 26, 28 | 405–687 | 21–35 | Cấp 3 của bốn công trình | | Chỉ báo |
| – | thắng **3-10** | 32 | Hết màn thường | | Không có |
| 30 | 797 | 40 | Trần cấp người chơi của demo (user) | | Không có |

### 3.2 Cấp người chơi

- Trần 30 (user). EXP bằng thể lực đã tiêu, cộng lúc vào trận, giữ nguyên luật đang chạy. Thua vẫn có EXP: ai thua 1-2 vẫn lên cấp 3; bài gacha chờ tới khi thắng 1-2 vì Xe xuất hiện sau trận đó.
- EXP cần để lên cấp kế **(đề xuất)**: cấp 1–9 là 10, 10, 10, 40, 60, 80, 100, 120, 140; từ cấp 10 trở đi là 180 + 20 × (cấp − 10). Tổng tới cấp 30 là 7.970.
- Thưởng lên cấp: 200 × cấp mới Coin (đang có), cộng lọ EXP: cấp 2–10 một lọ Vừa, 11–20 hai lọ Vừa, 21–30 một lọ Lớn **(đề xuất)**.
- Công trình cấp 2 mở từ cấp 14 chứ không sớm hơn: tới lúc đó người chơi vừa thắng 1-10 nên đã có Bản thiết kế 2 trong tay. Cấp 3 mở từ 22, sau 2-10.
- **Không** dùng cấp người chơi để khoá màn quest hay chặn cấp mèo (user).

### 3.3 Nút và tính năng chưa mở

- Nút vẫn hiện nhưng **tô tối**, không vẽ ổ khoá (user). Bấm vào hiện một dòng ngắn: "Mở ở cấp 9" hoặc "Thắng 2-10 để mở".
- Nút mở dần **(đề xuất)**: từ đầu có Màn chơi, Menu, Thông báo; cấp 2 thêm Nhân vật, Kho, Cốt truyện; cấp 3 thêm Gacha, Đội hình; cấp 4 thêm Xây, Hot, Nhiệm vụ, Shop.
- Các thẻ đang có ổ khoá ở màn Chọn chế độ cũng đổi sang tô tối. Màn khó dùng thẻ "Khó" có sẵn ở đó; ba thẻ còn lại ghi "Sắp có".
- Vừa mở thì nút sáng lại và có chấm đỏ tới lần bấm đầu.

## 4. Màn quest

### 4.1 Khung (user)

- **30 màn thường**, 3 chương × 10, mỗi màn 10 thể lực. **5 màn khó**, 1 chương, mỗi màn 20 thể lực, mở sau khi thắng 2-10.
- Bỏ mọi màn chỉ có cốt truyện. Mỗi màn có một mẩu truyện, tổng 35 mẩu, user viết.
- Truyện chạy **trước trận ở lần vào đầu tiên**, có nút Bỏ qua, xem lại được ở màn Cốt truyện **(đề xuất)**. Màn chưa có truyện thì vào thẳng Đội hình.
- Màn sau mở khi thắng màn trước. Không khoá theo cấp người chơi.

### 4.2 Cấp địch

| Chương | Cấp địch màn 1 → 10 (đề xuất, trừ boss) | Boss (user) |
|---|---|---|
| 1 | 1, 1, 2, 3, 4, 5, 7, 9, 12 | 1-10: **15** |
| 2 | 16, 17, 18, 19, 20, 21, 22, 23, 24 | 2-10: **25** |
| 3 | 26, 28, 29, 31, 32, 34, 35, 37, 38 | 3-10: **40** |
| Khó | **30, 32, 34, 36, 38** (user) | – |

Chỉ số địch nhập tay theo từng quân, số cấp chỉ để hiện. Kỹ thuật điền chỉ số rồi chỉnh bằng bot tới khi đạt bảng này **(đề xuất)**. Đo bằng đội 5 mèo **có Cát** ở đúng cấp địch, bấm Tự xếp rồi Auto:

| Màn | Tỉ lệ thắng cần đạt |
|---|---|
| 1-1 | 100%, và địch không đủ sức hạ Cát trong giới hạn lượt (user: "chắc chắn qua") |
| 1-2, 1-3 | từ 95%, đo với Cát + nữ chính ở 1-2 và Cát + nữ chính + Xe ở 1-3 |
| 1-4 → 1-7 | từ 85%, đo với Cát + nữ chính + Xe + **một** mèo R |
| Màn x-1 → x-5 còn lại | 85–95% |
| Màn x-6 → x-9 | 65–85% |
| Boss | 45–65% |
| Khó | 40–60%, đo ở cấp địch + 2 |

Số đo với địch **hiện nay** (bot tầm trung, xếp ngẫu nhiên, 100 ván, mèo cấp 1–7):

| Màn | Cát + nữ chính | thêm Xe | thêm Xe + Tượng |
|---|---|---|---|
| 1-1 | 100% | 100% | 100% |
| 1-2 | 98% | 99% | 100% |
| 1-3 | 74% | 85% | 90% |
| 1-4 | 45% | 65% | 75% |
| 1-5 | 24% | 58% | 57% |
| 1-6 | 0% | 4% | 6% |
| 1-8 | 0% | 1% | 0% |

Cát chỉ có 70 HP mà hạ được Cát là thua, trong khi mèo Vua cũ có 300 HP. Vì vậy **sức địch từ 1-3 trở đi phải giảm rõ**, không chỉ chỉnh nhẹ. Cũng đội có Xe đó mà dùng mèo Vua cũ thì 1-5 thắng 93%.

### 4.3 Thưởng

User: mặc định là Coin và 30% ra 1–2 vé quét; user tự thêm thưởng khác sau. Mỗi màn có hai danh sách sửa trong Inspector: **Cố định** và **Một lần**. Thêm danh sách thứ ba: **Ngẫu nhiên** (vật phẩm, tỉ lệ %, ít nhất, nhiều nhất), server tung.

| Màn | Cố định mỗi lần thắng (đề xuất, trừ dòng user) | Một lần, ở lần thắng đầu (đề xuất) |
|---|---|---|
| Chương 1 | 100 Coin, 3 lọ Nhỏ; từ 1-4 thêm 3 nguyên liệu hiếm (màn lẻ Matcha, màn chẵn Trứng cá muối) | 150 Gem, 2 lọ Vừa, 1 vé quét |
| Chương 2 | 200 Coin, 4 lọ Nhỏ, 3 nguyên liệu hiếm | 150 Gem, 1 lọ Lớn, 1 vé quét |
| Chương 3 | 300 Coin, 1 lọ Vừa + 1 lọ Nhỏ, 3 nguyên liệu hiếm | 150 Gem, 2 lọ Lớn, 1 vé quét |
| Khó | 600 Coin, 2 lọ Vừa + 2 lọ Nhỏ | 300 Gem, 3 lọ Lớn |
| Boss 1-10 | như chương 1, thêm 1 Thăng cấp I, 1 Bản thiết kế 2 | 500 Gem, 5 Thăng cấp I |
| Boss 2-10 | như chương 2, thêm 1 Thăng cấp II, 1 Bản thiết kế 3 | 500 Gem, 5 Thăng cấp II |
| Boss 3-10 | như chương 3, thêm 1 Thăng cấp III (user: vẫn rơi, chưa dùng được) | 500 Gem, 5 Thăng cấp III |
| Mọi màn thường | **30% ra 1–2 vé quét** (user) | |

- Bỏ thưởng 30–100 Gem mỗi lần đánh lại đang có trong dữ liệu **(đề xuất)**: Gem chỉ đến từ lần đầu, nhiệm vụ, khách quen.
- Quét nhận phần Cố định, **không** tung phần Ngẫu nhiên, để vé không tự đẻ ra vé **(đề xuất)**.
- Boss lần đầu cho 5 nguyên liệu thăng cấp để cả đội lên được ngay, đúng lúc bài hướng dẫn cuối cần.

### 4.4 Nút Tự xếp (user)

- Ở màn Đội hình, xếp đội theo đội hình bên kia. Mở cùng Gacha ở cấp 3.
- Cách làm **(đề xuất)**: chọn mèo Vua đang có (Cát) và tối đa 5 mèo mạnh nhất (nhiều nhất một Hậu); thử 40 cách đặt ngẫu nhiên, mỗi cách 6 ván ngầm bằng AI Vừa trên đúng màn đó; lấy cách thắng nhiều nhất. Người chơi vẫn kéo chỉnh lại được.
- Bản thử trên máy tính: boss 1-10 ở cấp 5 từ 5% lên 81%, mất 0,4–0,6 giây. **Chưa đo trên điện thoại.** Tính từng phần nhỏ qua mỗi khung hình (bản web không có luồng nền), tối đa 1,5 giây; hết giờ thì lấy cách tốt nhất đã có.

### 4.5 Địch trong ba màn đầu (theo truyện của user)

| Màn | Địch | Tình huống |
|---|---|---|
| 1-1 | Ba kẻ xấu, tên cầm đầu là Vua địch | Trận trong intro, nữ chính vừa tới cứu |
| 1-2 | Ba kẻ xấu và đại ca, đại ca là Vua địch | Báo thù |
| 1-3 | Tạm: đám côn đồ ở chợ, user thay sau | Đang dẫn Xe đi mua đồ thì có chuyện; Xe hết tự ti, nhút nhát và đứng lên chiến đấu |

## 5. Mèo: đội khởi đầu, lọ EXP, thăng cấp

### 5.1 Đội khởi đầu và lượt gacha đầu (user)

- Bắt đầu với **hai nhân vật truyện mới**, thay cho 5 mèo hiện nay:

| | Cát (nhân vật chính) | Nữ chính |
|---|---|---|
| Vai | "vua nhưng đội lốt tốt" (user) | Đồng nghiệp ở quán, cứu Cát, người hướng dẫn, đi cùng rất lâu (user) |
| Class | **Vua**: đi như Vua, bị hạ là thua | **Mã** (user) |
| Chỉ số khởi điểm | Bằng mèo Tốt: 70 HP, 18 Tấn công, 10% chí mạng | Tạm lấy của mèo Mã `char_cha_com` |
| Chiêu | Tạm lấy bộ chiêu Vua, **user tự thiết kế sau** | Tạm lấy bộ chiêu Mã |
| Id (đề xuất) | `char_cat` | `char_heroine` |
| Tên hiện ra | Luôn là "Cát" (user) | Tạm: "Nữ chính", user đặt sau |

- Cả hai không có trong gacha: Cát là "nhân vật độc quyền" (user), nữ chính theo cùng cách **(đề xuất)**.
- **Sao của Cát (user 2026-12-26):** trong demo Cát cố định **1 sao, không nâng được**; nút Nâng sao tối, ghi "Sắp có". Sau demo, Cát nâng sao qua **những ải đặc biệt**, không qua gacha. Nữ chính tạm khoá cùng cách **(đề xuất)**.
- Mọi chỉ số và chiêu của Cát nằm trong một asset riêng để user chỉnh trong Inspector.
- **Mèo Vua cũ (`char_long_doi`) bỏ khỏi gacha trong demo** (user), giữ asset và dữ liệu cho sau này. Mỗi đội chỉ được một Vua nên Cát luôn ở trong đội. Tài khoản thử đã có mèo này thì vẫn giữ.
- Gacha demo vì vậy còn 5 mèo: Tốt, Mã, Tượng (R), Xe (SR), Hậu (SSR). SR chỉ còn Xe, nên mọi lượt SR sau lượt đầu là mảnh Xe.
- Lượt gacha đầu ở cấp 3 miễn phí và **luôn ra Xe** (`char_mam_tom`, bậc SR): con mèo đang nợ tiền, trốn trong góc chứng kiến cả đoạn intro, rồi xuất hiện **sau 1-2** xin vào làm nhân viên quán để bù đắp (user). Xe vào đội ngay ở 1-3. Bậc "epic" user nói ứng với SR trong game. Lượt này không tính vào bảo hiểm SSR.
- Có sẵn 1.500 Gem. Sau bài gacha, nữ chính gợi ý quay 10 lần (900 Gem) trước 1-5, không bắt buộc. 86% người chơi sẽ có cả Tượng lẫn Tốt sau 10 lần, 99,8% có ít nhất một.

### 5.2 Lọ EXP ba cỡ (user)

| Lọ | EXP (đề xuất) |
|---|---|
| Nhỏ (`item_exp_s`) | 20 |
| Vừa (`item_exp_m`) | 100 |
| Lớn (`item_exp_l`) | 500 |

- Lên cấp T cần **20 × T** EXP. Mỗi EXP tốn **3 Coin**, tức 60 × T Coin mỗi cấp. Lọ là chi phí chính, Coin là phụ, đúng luật user chốt 2026-11-21.
- Vì sao hạ Coin từ 100 × T: mô phỏng cho thấy giữ giá cũ thì Coin luôn hết trước, lọ dư đống. Ở 60 × T thì lọ quyết định nhịp, Coin dư dành cho công trình.
- Nhịp với đội 5 mèo. Giả định quán kiếm 1.500 / 4.000 / 8.000 Coin mỗi ngày theo từng chương, chưa trừ Coin nâng công trình:

| Thể lực mỗi ngày | Cả đội cấp 15 | 25 | 30 | 40, thắng 3-10 |
|---|---|---|---|---|
| 100 | ngày 15 | 33 | 41 | 64 |
| 200 | 8 | 17 | 21 | **32** |
| 350 | 5 | 10 | 12 | 19 |

- **Màn Nâng cấp:** thanh EXP của mèo, ba ô lọ với nút + và −, hai nút **Tự chọn** (vừa đủ lên 1 cấp; lên nhiều nhất có thể), đều dùng lọ nhỏ trước, và nút Nâng cấp hiện tổng Coin. Thiếu Coin thì Tự chọn dừng ở mức đủ trả. EXP thừa ở lại trên thanh. Tới trần thì không bỏ thêm lọ được, phần thừa của lọ cuối mất.
- Mỗi cấp vẫn +2% HP và Tấn công, mỗi sao +10%.

### 5.3 Thăng cấp (user)

| Trần | Mở lên | Cần (đề xuất) | Nguyên liệu rơi ở |
|---|---|---|---|
| 20 | 30 | 1 Thăng cấp I + 2.000 Coin mỗi mèo | 1-10 |
| 30 | 40 | 1 Thăng cấp II + 5.000 Coin mỗi mèo | 2-10 |
| 40 | hết demo | – | 3-10 đã rơi Thăng cấp III |

Khi mèo ở trần, nút Nâng cấp đổi thành Thăng cấp. Ở cấp 40 nút tối, ghi "Cấp tối đa".

## 6. Hướng dẫn

### 6.1 Luật hiển thị (user duyệt kiểu này)

- Cả màn tối, **chỉ một chỗ sáng và bấm được**, mũi tên vàng chỉ vào.
- **Nữ chính là người hướng dẫn** (user), đứng giữa, khung thoại dưới, tối đa 3 dòng mỗi lần, bấm bất kỳ đâu để sang câu kế.
- Truyện và intro luôn có nút Bỏ qua. Bước bấm tay ở cấp 1–4, kể cả trận 1-1, **không** bỏ qua được. Từ cấp 5, mỗi bài 2–3 bước và có nút Bỏ qua.
- Cài đặt có mục **Xem lại hướng dẫn**: danh sách các bài đã qua, xem lại phần lời, không làm lại phần bấm.
- Tắt game giữa bài: mở lại thì chạy lại từ đầu **bài đó**, bước nào đã có kết quả thì nhảy qua (đã quay gacha thì không quay lại).
- Các bài bắt buộc (0–6) chạy **lần lượt theo số**, xong bài trước mới tới bài sau. Từ bài 7, bài nào đủ điều kiện thì chạy, số nhỏ trước (bài 11 chờ thắng 1-10 không được chặn bài cấp 11, 12). Người chơi lên cấp nhanh hơn thứ tự (thua mà vẫn đủ EXP) thì bài sau chờ, không chồng lên nhau.
- Mất mạng giữa bài: hiện hộp mất kết nối đang có, xong thì tiếp bước đang dở.

### 6.2 Kịch bản

Lời truyện nằm ở [kịch bản mở đầu](2026-12-26-kattery-intro-script.md), đoạn P1–P8. Lời trong ngoặc kép dưới đây là chữ tạm để giữ chỗ và đo độ dài.

| # | Lúc | Các bước |
|---|---|---|
| 0 | Mở game lần đầu | Màn tiêu đề → Android: hộp Khách / Đăng nhập như đang có; web: không → **P1** Cát giao hàng, ba kẻ xấu hỏi "Mày là ai…" → **hộp đặt tên** (user) → **P2** bị dồn ép, nữ chính tới cứu → vào thẳng **màn 1-1**, bỏ qua màn Đội hình: chạm Cát → ô đi được sáng lên → đi một nước → chạm nữ chính → ăn một quân → "Hạ tên cầm đầu là thắng" → tự chơi tiếp |
| 1 | Về quán, cấp 2 | **P3** nữ chính đưa Cát về và giải thích quán chạy như thế nào (user), 4 bước chỉ xem: "Sân, sau này có ao cá, trại sữa, vườn trà cho nguyên liệu" → "Bếp nấu món từ nguyên liệu" → "Quầy, khách gọi món ở đây" → "Có Coin thì nâng mèo và xây tiếp" |
| 2 | Ngay sau đó | **P4** (chữ tạm của 🎨, user thay sau) → sáng nút Nhân vật → Cát → Tự chọn → Nâng cấp → sáng nút **Màn chơi** |
| 3 | Màn 1-2 | Sáng thẻ Chương chính → ô 1-2 → **P5** ba kẻ xấu gọi đại ca tới báo thù (user) → Đội hình: Cát và nữ chính đã đứng sẵn, kéo Cát lùi về một ô được chỉ → Vào trận → chạm nữ chính → chạm một chiêu → chọn địch → "Cát mà bị hạ là thua, nhớ che cho cậu ấy" → tự chơi tiếp, chỉ nút Auto |
| 4 | Thắng 1-2, cấp 3 | **P6** Xe xuất hiện xin gia nhập (user) → sáng Gacha → nút Quay 1 (miễn phí) → ra Xe |
| 5 | Màn 1-3 | Sáng Màn chơi → ô 1-3 → **P7** dẫn Xe đi mua đồ thì có chuyện, Xe đứng lên chiến đấu (user) → Đội hình: sáng nút **Tự xếp**, cả ba mèo vào chỗ → Vào trận |
| 6 | Thắng 1-3, cấp 4 | **P8** dẫn Xe về quán, nữ chính chỉ việc cho nhân viên mới (user) → Xây → Bếp → đặt xuống → mở Bếp → món đầu tiên → Nấu → món ra quầy → khách đầu tiên trả Coin → sáng Nhiệm vụ → nhận thưởng → "Từ giờ cứ xem Nhiệm vụ để biết làm gì tiếp" → **hết phần bắt buộc** |
| 7 | Cấp 5, 6, 7 | Sáng Xây → Ao cá (Trại sữa, Vườn trà) → đặt xuống → một câu về lợi ích |
| 8 | Cấp 8 | Mèo khách tới ngay, không chờ 3 phút ở lần đầu → chạm "!" → xem nhiệm vụ |
| 9 | Cấp 9 | Sáng Ao cá → Câu → một lượt câu thử không tính lượt → Bán cá |
| 10 | Cấp 10 | Mở Bếp → sáng món trend → "Nguyên liệu hiếm rơi từ trận" |
| 11 | Thắng 1-10 | Sáng Nhân vật → Thăng cấp → **kết thúc hướng dẫn chung** (user) |
| 12 | Lần đầu có vé quét, cấp 11, 12, 14, thắng 2-10 | Mỗi thứ 1–2 bước |

- **1-1 nằm trong intro:** là màn 1-1 thật, tốn 10 thể lực, có EXP và thưởng như mọi màn, đánh lại được từ bản đồ. Lần đầu chỉ khác là vào thẳng từ truyện với đội Cát + nữ chính đứng sẵn. Lỡ thua hoặc tắt giữa chừng thì vào lại trận này, không xem lại intro từ đầu.
- **Bỏ qua intro:** bỏ P1 thì nhảy tới hộp đặt tên, bỏ P2 thì vào trận 1-1.
- **Đặt tên:** chỉ đổi tên tài khoản của người chơi, **không ảnh hưởng cốt truyện**: lời thoại và tên mèo luôn là Cát (user). Hộp đặt tên có chú thích (user): "Đây là tên của bạn trong game. Trong truyện, nhân vật chính vẫn là Cát." Để yên thì tên tài khoản là "Cát" (user), lưu trống và hiện theo ngôn ngữ như game đang làm (`profile.default_name`). Bản tiếng Anh dịch theo nghĩa chữ Cát (user), đề xuất "Sandy".
- Bếp mới xây xong trong 3 giây (hiện 30 giây). **Mẻ nấu đầu tiên trong đời chỉ mất 10 giây** (đề xuất), các mẻ sau vẫn 30 phút. Đổi so với ý "Xong ngay" đã nói với user: bếp không có tính năng tăng tốc nào, nên dạy một nút rồi không bao giờ thấy lại sẽ gây khó hiểu.
- Nấu mẻ đầu dùng 10 Cá, 10 Sữa, 10 Trà có sẵn nên món thường nào của ngày hôm đó cũng nấu được. Mỗi công trình farm mới xây tặng 10 nguyên liệu của nó, để cấp 4–7 không bị trống bếp.
- Lần đặt tên trong intro, kể cả để yên, không tính vào hạn đổi tên 30 ngày, và hoàn thành luôn nhiệm vụ `new_name`, nên bước 6 chắc chắn có thưởng để nhận.

### 6.3 Mục tiêu kế tiếp

Tab Nhiệm vụ là nơi chỉ việc tiếp theo, có chấm đỏ khi nhận được thưởng. Ở màn quán, một dòng nhỏ trên nút Màn chơi ghi việc gần nhất: "Còn 40 EXP để mở Câu cá", hoặc "Thắng 1-10 để thăng cấp mèo" **(đề xuất)**.

## 7. Kiến trúc

### 7.1 Server và luật chung (`Assets/_Project/Rules/new/`)

| Thứ | Đổi |
|---|---|
| `LevelingData` | `ExpBase`/`ExpPerLevel` → `List<long> ExpToNext`; thêm thưởng lọ theo khoảng cấp; `CharacterLevelCap` → `List<int> CharacterLevelCaps` (20, 30, 40); `CoinPerTargetLevel` → `ExpPerTargetLevel` 20 và `CoinPerExp` 3; bảng giá thăng cấp |
| `CharacterLevelEntry` | Thêm `Exp`, `Ascension`; save cũ đọc ra 0 |
| `ItemGroup` | Thêm `ExpPotion = 8`; `ItemData` thêm `ExpValue` |
| `RewardData` | Thêm `List<RandomReward> Random` (Id, `ChancePercent`, `Min`, `Max`) |
| `ServerState` | Thêm `List<string> TutorialsDone` |
| `FeatureUnlockData` | Mới: `Id`, `PlayerLevel`, `StageId`. Công trình vẫn giữ cấp mở trong dữ liệu công trình |
| Lệnh `LevelUpCharacter` | Nhận số lọ từng cỡ. Từ chối khi thiếu lọ, thiếu Coin, đã ở trần, hoặc bớt một lọ mà vẫn tới trần |
| `NewGame`, nhân vật | Khởi đầu `char_cat`, `char_heroine`; hai nhân vật mới có cờ "không thuộc gacha, chưa nâng sao"; banner bỏ `char_long_doi` |
| Lệnh mới | `AscendCharacter`, `TutorialPull` (một lần, ra nhân vật ghi trong dữ liệu), `FinishTutorial(id)` |
| Lệnh có sẵn | `EnterStage` và lệnh quán kiểm tra mở khoá; `CookDish` cho mẻ đầu 10 giây; `CompleteStage` tung phần Ngẫu nhiên |
| `CompleteStory`, `StageKindStory` | Thôi dùng trong quest |
| `Version`, `MinProtocolVersion` | Tăng 1 |

Server tự kiểm mở khoá, máy chỉ hiển thị. Phần Ngẫu nhiên do server tung và trả trong kết quả; gửi lại cùng `RequestId` nhận đúng kết quả cũ (cơ chế đang có).

### 7.2 Phía máy

| Thành phần | Việc |
|---|---|
| `TutorialDefinition` (asset) | Một bài: điều kiện bắt đầu, bỏ qua được không, danh sách bước (ai nói, khoá chữ, mã chỗ sáng, chờ gì) |
| `TutorialRunner` | Logic thuần, không đụng Unity: chọn bài, sang bước, nhảy bước đã có kết quả. Test bằng EditMode |
| `TutorialOverlay` | Canvas trên cùng: 4 tấm tối quanh chỗ sáng, mũi tên, mèo, khung thoại |
| `TutorialTarget` | Gắn vào nút hoặc vật trong quán, có một mã. Vật trong thế giới thì đổi khung bao sang toạ độ màn |
| `FeatureGate` | Trả "mở chưa, còn thiếu gì" cho mọi nút; `HubNav` và chế độ Xây dùng chung |
| `FormationAdvisor` | Nút Tự xếp, tính chia theo khung hình |
| `StageDefinition` | Thêm ô `StoryScript` (để trống được); `StoryPlayerPopup` đang có phát truyện |
| `PlayerSave` | Thêm danh sách màn đã xem truyện. Reset xoá như mọi dữ liệu khác (D-005) |

Chỗ sáng chưa xuất hiện sau 5 giây (màn chưa mở, sai mã) thì bỏ bước đó và ghi lỗi, **không bao giờ khoá cứng người chơi**. Một test duyệt mọi bài và báo mã không có nút tương ứng.

Theo luật dự án: hình tạm là asset `_PH`, không sinh bằng code; scene và prefab sửa bằng builder.

## 8. Ảnh hưởng tới các phần đang làm

### 8.1 Kế hoạch Quán, Task 8–17

| Task | Giữ / đổi |
|---|---|
| 8 Xây, trang trí, tầng 2 | Giữ. Trang trí mở cấp 11, Tầng 2 cấp 12; thẻ chưa mở thì tối và ghi cấp |
| 9 Đè hình, làm mờ | Giữ |
| 10 Câu cá | Giữ. Mở cấp 9; thêm một lượt câu thử của hướng dẫn |
| 11 Mèo khách | Giữ. Mở cấp **8** thay cho 5; lần đầu tới ngay |
| 12 Nhiệm vụ, chấm đỏ | Giữ. `new_name` xong từ intro; chấm đỏ dùng chung với `FeatureGate` |
| 13 Trời, đèn, mưa | Giữ |
| 14 Nạp ngầm | Giữ. **Dừng chơi thử 2** như cũ |
| 15 Đổi sang quán mới | Giữ |
| 16 Tài liệu | Thêm sơ đồ hành trình |
| 17 Đo cuối | Thêm: thời gian Tự xếp và lớp hướng dẫn trên điện thoại thật |
| Dữ liệu công trình | Cấp mở: Bếp 4/14/22, Ao cá 5/15/24, Trại sữa 6/16/26, Vườn trà 7/17/28 (đang là 1/12/17, 1/9/14, 1/10/15, 2/11/16) |

### 8.2 Trận và Kho đồ

- Trận: dữ liệu 35 màn, thưởng Ngẫu nhiên, nút Tự xếp, truyện trước trận, vào 1-1 thẳng từ intro, hai nhân vật truyện, bỏ `char_long_doi` khỏi banner. Luật cờ, AI và chiêu không đổi.
- Kho đồ: thêm nhóm Lọ EXP (3) và Thăng cấp II, III. Lọ không tính vào trần nguyên liệu.

### 8.3 Câu chữ đề nghị sửa ở tài liệu khác (chỉ sửa sau khi user duyệt)

| File | Đang ghi | Đề nghị |
|---|---|---|
| `vision.md` dòng 14 | "nhân vật chỉ lên cấp bằng Coin của quán" | "nhân vật lên cấp bằng lọ EXP từ Trận và Coin của quán" |
| `vision.md` dòng 40 | "cấp nhân vật chỉ tốn Coin, … (bản đầu mốc 20 → 30)" | "cấp nhân vật tốn lọ EXP (ba cỡ) và Coin, … (bản demo tới 40)" |
| Spec tổng 7.1 | 1 chương 10 ải, không Hard; trần cấp người chơi 20; thăng cấp chỉ 20 → 30; khởi đầu 5 mèo | 3 chương 30 màn + 5 màn Khó; trần 30; thăng cấp tới 40; khởi đầu Cát (Vua) + nữ chính (Mã) |
| `vision.md` dòng 55, spec tổng 6.2 | "Cốt truyện chương: gác lại… Threat City… lỗi thời" | "Cốt truyện mới của user (2026-12-26): Cát, thành phố mèo Thread City chia theo quận; phần mở đầu có trong demo. Bản Péo và Đại Hội Đấu Bếp vẫn lỗi thời" |
| Spec Quán 3.1, 3.5 | Cấp mở công trình; khách quen cấp 5 | Theo bảng 8.1 |
| Spec Trận 7, 8 | 10 màn; thưởng không ngẫu nhiên | Trỏ sang mục 4 của spec này |
| D-019, D-020 | Demo dừng ở cấp 20, 2 × 10 màn, thẻ hết demo | Điểm cuối là 3-10, trần 30, không có thẻ hết demo; web trước, điện thoại cập nhật sau |

### 8.4 Tài khoản thử đang có

Không viết code chuyển đổi. Tài khoản cũ giữ 5 mèo và có thể thấy bài hướng dẫn của phần đã mở; muốn thử đúng như người mới thì bấm Reset. Reset xoá cả tiến trình hướng dẫn và phần truyện đã xem.

## 9. Rủi ro

| Rủi ro | Cách giữ |
|---|---|
| Hướng dẫn kẹt, người mới không chơi được | Bỏ bước sau 5 giây, test mã nút, một test PlayMode chạy từ tài khoản mới tới hết bài 6 |
| Số ngày chỉ là mô phỏng, có thể lệch nhiều | Mọi số nằm trong Inspector; chỉnh sau lần chơi thử |
| Tự xếp chậm trên điện thoại | Giới hạn 1,5 giây, chia theo khung hình, đo ở Task 17 |
| Người chơi tắt game giữa bước cho quà | Quà và "đã xong" ghi chung một lần trên server |
| Cát 70 HP nên trận ở chương sau dễ thua đột ngột | Tự xếp đặt Cát ở chỗ an toàn; cân địch luôn đo với Cát; user chỉnh chỉ số Cát trong Inspector |
| Người quay 10 lần vẫn thiếu Tượng hoặc Tốt (14%) | 1-4 tới 1-7 cân cho đội chỉ có thêm một mèo R |
| 35 mẩu truyện chưa viết xong khi phát hành | Màn thiếu truyện vào thẳng Đội hình, không lỗi |

## 10. Kiểm thử

- **EditMode:** bảng EXP và lên nhiều cấp một lúc; dùng lọ (đủ, thiếu, tới trần, thừa); thăng cấp; thưởng Ngẫu nhiên với hạt giống cố định; `TutorialPull` chỉ một lần; mở khoá theo cấp và theo màn; `TutorialRunner` nối lại giữa chừng.
- **Server:** gửi lại cùng lệnh không nhận hai lần; máy gửi lệnh cho tính năng chưa mở thì bị từ chối.
- **Bot:** bảng tỉ lệ thắng 4.2, chạy riêng, không nằm trong bộ test nhanh.
- **PlayMode:** tài khoản mới đi tới hết bài 6; Reset rồi thấy lại intro.
- **Chơi thử:** user chơi từ đầu trên web và điện thoại thật.

## 11. Chia việc dự kiến

Kế hoạch chi tiết viết sau khi duyệt. Chỉ một phiên giữ khoá Unity một lúc.

| Phiên | Việc | Khi nào |
|---|---|---|
| H-a | Luật và server: hai nhân vật truyện, EXP, lọ, thăng cấp, thưởng, mở khoá, lượt gacha đầu | Trước Q-c |
| Q-c, Q-d | Kế hoạch Quán Task 8–14, theo cấp mở mới | |
| H-b | 35 màn, cân địch bằng bot, Tự xếp, màn Nâng cấp mới | Sau Q-d |
| Q-e | Kế hoạch Quán Task 15–17 | |
| H-c | Bộ chạy hướng dẫn, intro kèm trận 1-1, bài 0–6. **Dừng chơi thử** | Đoạn truyện nào chưa có thì dùng chữ tạm |
| H-d | Bài 7–12, xem lại hướng dẫn, truyện từng màn, kiểm cuối | |
