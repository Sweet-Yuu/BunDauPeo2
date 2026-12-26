# Spec Kattery v2 phần 3: Quán + farm

> **Trạng thái:** **user duyệt 2026-12-24** ảnh mô phỏng [2026-12-24-kattery-restaurant-farm-mockup.html](2026-12-24-kattery-restaurant-farm-mockup.html) (bản 5, khung A–L) và spec này: "Duyệt và tôi bổ sung thêm…". Phần bổ sung nằm ở mục 3.7 và 3.9; lời đầy đủ ở Phụ lục.
> **Đọc trước:** [spec tổng](2026-12-23-kattery-v2-core-design.md) mục 2, 3, 5 · [spec Item](2026-12-23-kattery-item-inventory-design.md) · [spec Trận](2026-12-24-kattery-chess-battle-design.md) mục 5.4, 5.5, 8 · [bản bố cục quán 16×16, sân 48×48](2026-12-23-kattery-restaurant-layout-mockup.html).
> Ghi "(user)" là lời user; "(đề xuất 🎨)" là phần Designer tự điền, user sửa được. Mọi con số sửa được trong Inspector.

## 1. Mục đích

Thay quán tự chạy + AFK bằng vòng: **farm ra nguyên liệu → Bếp nấu 3 món hot hôm nay → món lên quầy → khách mua → Coin → nâng nhân vật và công trình**. Người chơi ghé khoảng 3 lần mỗi ngày (user: farm đầy sau "Khoảng 4 giờ").

**Trong phạm vi:** 4 công trình, xây/nâng/tăng tốc, Bếp, quầy, khách, thực đơn theo ngày, câu cá, bán cá, 1 mèo khách có nhiệm vụ + nhiệm vụ ẩn, tầng 2, chế độ Xây, trang trí quán và sân, thời tiết, ngày đêm, lệnh server.

**Ngoài phạm vi:** hướng dẫn người mới (spec Menu), Shop gộp, thăng cấp nhân vật, tầng 3 (mở bằng Gem), quảng cáo (cần SDK), mini game cho Trại sữa và Vườn trà, truyện tải xuống rồi tự xoá sau 3 ngày, nội dung truyện (user tự viết).

**Không được phép thành ra:** chỉnh giờ máy ra thêm nguyên liệu hay Coin; phải canh game liên tục mới có tiền; đang chơi mà chờ mạng mỗi lần khách mua.

## 2. Các cách đã cân nhắc

| Câu hỏi | Cách | Được / mất | Chọn |
|---|---|---|---|
| Ai tính giờ farm, nấu, xây | A. Server lưu mốc giờ, mỗi lệnh tự tính bù tới hiện tại | Không cần tác vụ nền, tắt game vẫn đúng, đổi giờ máy vô tác dụng | ✔ |
| | B. Máy tính, server kiểm khoảng hợp lý | Ít lệnh, nhưng gian lận được | |
| | C. Server chạy tác vụ định giờ cho từng người chơi | Chính xác từng giây, tốn tiền và phức tạp vô ích | |
| Khách mua món | A. Máy diễn khách, gom số món đã bán gửi định kỳ; server chỉ trả Coin cho món có thật trên quầy | Mượt, không chờ mạng; gian lận tối đa là bán nhanh hơn | ✔ |
| | B. Mỗi khách một lệnh server | Chậm, tốn lượt gọi | |
| Màn quán | A. Dựng màn mới cạnh màn cũ, xong thì cũ vào `old/` | Màn cũ chạy được tới lúc thay; đúng cách user chọn cho v2 | ✔ |
| | B. Sửa dần `RestaurantSimulation` và `RestaurantView` | Luật cũ (dây chuyền, kiên nhẫn, chất lượng) dính vào mọi chỗ | |

## 3. Luật chơi

### 3.1 Công trình

Bốn công trình, **mỗi loại đúng 1 cái** (user), chiếm 4×4 ô, tên tạm. Vào game chưa có gì. Cấp mở dưới đây sửa 2026-12-26 theo [spec hành trình](2026-12-26-kattery-demo-journey-design.md) mục 8.1; Bếp xây 3 giây, ba farm tặng 10 nguyên liệu ở lần xây đầu (mục 6.2).

| Công trình | Ra | Xây: cấp người chơi, Coin, thời gian | Lên cấp 2 | Lên cấp 3 |
|---|---|---|---|---|
| Bếp | món | 4 · 0 · 3 giây | 14 · 3.000 | 22 · 6.000 |
| Ao cá | Cá | 5 · 0 · 1 phút | 15 · 2.000 | 24 · 4.000 |
| Trại sữa | Sữa | 6 · 0 · 1 phút | 16 · 2.000 | 26 · 4.000 |
| Vườn trà | Trà | 7 · 200 · 5 phút | 17 · 2.000 | 28 · 4.000 |

- **Sản lượng farm** cấp 1/2/3: 20/30/40 nguyên liệu mỗi 4 giờ. Kho của công trình cũng 20/30/40, đầy thì ngừng.
- **Thu:** chạm bong bóng. Vào Inventory tới trần 300 nguyên liệu (thay số tạm 50); phần không vừa ở lại công trình.
- **Nâng:** tuần tự từng cấp. Cần cấp người chơi, Coin, bản thiết kế (cấp 2: 1 bản, cấp 3: 2 bản). Mất 4 giờ, rồi 8 giờ. Nâng được nhiều cái cùng lúc; **đang nâng thì không cho sản lượng** (user).
- Bấm Nâng lúc còn nguyên liệu thì game thu trước; Inventory không đủ chỗ thì không nâng. Bếp còn mẻ thì chưa nâng được. Quầy vẫn bán khi Bếp đang nâng.
- **Tăng tốc:** 1 Gem cho mỗi 3 phút còn lại, làm tròn lên, có hộp xác nhận. Nút quảng cáo ẩn.
- **Bản thiết kế:** 2 Item dùng chung (`item_blueprint_2`, `item_blueprint_3`), rơi ở ải 1-10. Spec tổng ghi 8 loại, nhưng thưởng ải là cố định nên 8 loại sẽ rơi cùng lúc, không thêm lựa chọn nào.
- Đặt tự do ngoài vành cấm (user), không thu lại được, kéo đổi chỗ miễn phí, không xoay.

### 3.2 Món, Bếp, quầy

| Món | Loại | Nguyên liệu mỗi phần | Giá |
|---|---|---|---|
| Trà sữa mèo | thường | Sữa + Trà | 30 |
| Súp kem cá | thường | Cá + Sữa | 30 |
| Cá nướng lá trà | thường | Cá + Trà | 30 |
| Matcha latte triệu view | trend | Sữa + Matcha hảo hạng | 60 |
| Sushi trứng cá muối | trend | Cá + Trứng cá muối | 60 |
| Trà kem matcha | trend | Trà + Matcha hảo hạng | 60 |

- **Mỗi ngày 3 món: 2 thường + 1 trend** (user), đổi lúc 0 giờ Việt Nam, mọi người giống nhau, suy ra từ số ngày nên không cần lưu. Trend hai ngày liền không trùng.
- **Bếp:** 3 chỗ nấu song song, mỗi mẻ 1 món, 30 phút, tối đa 10/15/20 phần theo cấp Bếp.
- Mẻ xong **tự ra quầy**. Quầy chứa tổng 40/60/80 phần theo cấp Bếp; đầy thì phần còn lại nằm chờ trong Bếp và giữ chỗ nấu.
- **0 giờ:** mọi món trên quầy và trong Bếp, kể cả mẻ đang nấu, đổi thành **70%** Coin theo giá ngày đó và gửi vào Hộp quà (user: "chuyển hóa thành coin rồi gửi người chơi, nhưng chỉ nhận được 70%"). Áp dụng cả khi đang mở game. Món luôn thuộc đúng 1 ngày nên vắng nhiều ngày cũng chỉ có 1 thư.

### 3.3 Khách thường

- Khách chỉ đến khi mở game; tắt game "Không bán" (user).
- Khoảng 3 giây một khách, tối đa 12 khách trong quán. Vào cửa → quầy → gọi 1 phần của một món đang có → **có Coin ngay lúc gọi được** (user) → còn ghế thì ngồi một lúc, hết ghế thì ra về. Chỗ ngồi chỉ để ngắm.
- Quầy hết món: khách hiện "…", ngồi chơi hoặc đi ra. Không phạt. Biển "Hết món" bấm vào mở Bếp.
- **Tránh đồ đạc** (user): khách tìm đường vòng qua đồ. Không còn đường thì hiện "?" khoảng 1,5 giây rồi đi xuyên qua.
- **Làm mờ** (user): đồ che mèo thì mờ còn 40%, kể cả đồ cố định. Ngoại lệ: khách ngồi đúng bàn mình và mèo thu ngân sau quầy không làm mờ, nếu không bàn nào có khách cũng mờ.
- **Thứ tự đè** (user): vật ở hàng dưới màn hình đè vật ở hàng trên, tính từ góc dưới trái đổ lên.

### 3.4 Câu cá và bán cá

- Câu ở Ao cá, 5 lượt miễn phí mỗi ngày, đặt lại lúc 0 giờ. Không liên quan số Cá tự ra để nấu (user). Ao đang nâng vẫn câu được.
- Kiểu **giữ dây** (user): giữ tay thì vùng xanh đi lên, thả thì rơi; giữ cá trong vùng tới khi thanh đầy, khoảng 15 giây. Thanh cạn hoặc bỏ giữa chừng thì mất lượt.
- **Độ hiếm:** Thường 65%, Hiếm 28%, Huyền thoại 7%; trong một độ hiếm thì chia đều. Cá hiếm hơn chạy nhanh hơn. Trong lúc câu chỉ thấy bóng cá.
- Bản đầu 5 con, tên tạm: Cá bạc, Cá rô (Thường) · Cá koi, Cá nóc (Hiếm) · Cá vàng (Huyền thoại). Thêm cá là thêm asset, không sửa code (user: "sau này làm nhiều cá hơn").
- **Bán cá:** Thường 20 Coin, Hiếm 60 Coin. Mỗi ngày một con khác nhau trong nhóm Thường + Hiếm được giá ×3. Huyền thoại không bán.
- Cá câu được không tính vào trần nguyên liệu.
- Màu viền theo độ hiếm dùng chung cho mọi ô vật phẩm trong Kho đồ.

### 3.5 Mèo khách quen

- Không xuất hiện ngẫu nhiên. Đủ cấp (con đầu: cấp 8) thì tới quán **3 phút sau khi mở game** (user), ở lại tới khi tắt game. Dấu "!" trên đầu và một dòng trong 🔔.
- Mỗi con **5 nhiệm vụ và 5 mẩu truyện** (user), làm lần lượt, tiến trình lưu trên server.
- Hai kiểu nhiệm vụ: **giao vật phẩm** và **đơn chiến đấu** (một ải riêng ngoài chương, spec Trận 5.5). Bản đầu cả 5 nhiệm vụ của con đầu **tạm đòi 10 Sữa**, user thay sau trong Inspector; đơn chiến đấu làm sẵn nhưng chưa gán.
- Quà tạm mỗi nhiệm vụ: 100 Gem, 3 vé quét, 1 mẩu truyện.
- **Nhiệm vụ ẩn** (user: cá huyền thoại "là mở ra một chương truyện ẩn"): xong 5 nhiệm vụ và trong Kho đồ có con cá Huyền thoại mà mèo khách đó tìm thì hiện "!" vàng; giao 1 con thì mở chương truyện ẩn. Không báo trước, trừ câu gợi ý ở màn Bán cá.
- **Truyện:** màn visual novel toàn màn hình, dùng `StoryScript` và `StoryPlayback` đang có. Chữ là chỗ trống để user viết. Bản đầu đóng sẵn trong game (user).
- 3 khách quen cũ, điểm thân thiết, mini game và khách sự kiện vào `old/`.

### 3.6 Đặt đồ, tầng, camera

- **Quán 16×16, sân 48×48** theo bản bố cục đã duyệt: quầy (1,6)–(1,9), 12 bộ bàn, thang 3×3, cửa và thảm, lối khách. Các thứ này cố định.
- **Cấm đặt** trong nhà: ô đồ cố định, chân thang (0,3)–(2,3) ở mọi tầng (user), ô cửa. Cấm đặt ngoài sân: vành 3 ô quanh quán và lối khách.
- **Chế độ Xây** có 3 tab. Công trình: chỉ hiện cái chưa xây, đặt xong thẻ biến mất. Trang trí sân, Nội thất: danh sách **chính là kho**, đặt thì trừ, thu về thì cộng (user). Đồ trang trí xoay được.
- 4 món trang trí sân (tên và giá tạm): Bụi hoa 200, Ghế đá 300, Cây xanh 400, Đèn đường 600; mua qua lệnh `BuyFurniture` đang có. Tối đa 100 món trên sân.
- **Tầng 2** mở bằng 10.000 Coin (user: "Tầng 2 dùng coin còn từ tầng 3 sau này là gem"). Chỉ để trang trí, khách không lên.
- **Tường và sàn** là lớp nền riêng, đổi bằng một "bộ nền" (user). Bản đầu 1 bộ, chưa có nút đổi.
- **Camera:** thu nhỏ tối đa vừa cả quán (user), vuốt để đi quanh sân, dừng ở mép sân. Kéo công trình tới mép màn thì camera trượt theo.

### 3.7 Thời tiết và ngày đêm

- **Ngày đêm đổi từ từ như ngoài đời** (user), theo giờ Việt Nam và chạy liên tục: treo máy cũng thấy trời sáng dần, tối dần, không cần mở lại game. Sáng hẳn 6:30–17:00; hoàng hôn 17:00–19:00 ngả cam rồi tối; đêm 19:00–5:00; bình minh 5:00–6:30.
- **Thời tiết ngẫu nhiên, học Minecraft** (user): nắng, mát hoặc mưa, độ dài mỗi đợt cũng ngẫu nhiên. Mưa kéo dài 10–20 phút, nắng hoặc mát 10–150 phút (đúng khoảng của Minecraft bản Java). Không có hai đợt mưa liền nhau.
- Thời tiết chuyển dần trong 30 giây: trời xám đi trước, mưa thưa rồi mới dày; tạnh thì ngược lại. Không bật tắt đột ngột.
- Chuỗi thời tiết của một ngày sinh từ số ngày nên không cần lưu: tắt mở lại vẫn đúng cơn mưa đó, và **màn Menu với quán luôn cùng trời**. Mọi người chơi giống nhau. Chỉ là hình, không ảnh hưởng luật.
- Mưa và đêm thì cả cảnh tối đi, mưa rơi lên cả quán. **Quán có một đèn lớn chiếu từ trên xuống**: vùng sáng ấm trải rộng khắp sàn, hơi dịu ở mép, hắt nhẹ ra sân, không có điểm chói (user: "giảm nhẹ độ sáng và dàn đều ra chứ không hội tụ, giống như một cái đèn đang chiều từ trên xuống"). Mỗi công trình và đèn đường có một đèn nhỏ cùng kiểu. Đèn sáng dịu nhịp nhàng rất nhẹ, chu kỳ khoảng 4 giây.

### 3.8 Nhiệm vụ và quà đầu game

- `new_afk` đổi thành "Nấu mẻ đầu tiên", `new_upgrade` thành "Nâng công trình đầu tiên"; mở khoá cả hai, vẫn 50 Gem. Cần 2 bộ đếm mới ở server.
- Người chơi mới có 10 Cá, 10 Sữa, 10 Trà để nấu ngay.

### 3.9 Nối với màn Menu

User: "vì màn menu chuyển cảnh sang quán nên hai bên phải cùng thời tiết và ngày đêm. Chuyển cảnh hãy học hỏi god of war để biết cách chuyển cảnh mượt mà và vẫn nạp giữ liệu."

Điều học từ God of War: máy quay không cắt cảnh, việc nạp giấu sau một hành động có thật trong cảnh. Màn Menu, chuyển động camera và cảnh che lúc nạp thuộc **spec Menu**; spec này lo phần quán để làm được việc đó:

- **Một nguồn trời chung** (`SkyClock`) tạo từ lúc Boot, mọi màn đọc cùng một giá trị.
- **Quán nạp ngầm được** trong lúc Menu vẫn chạy, dựng rải qua nhiều khung hình nên không khựng, báo `Ready` khi xong cả hình lẫn dữ liệu server.
- **Camera quán nhận tiếp** đúng vị trí và độ zoom của camera Menu rồi trượt về chỗ của mình, không cắt.
- Thanh và nút của quán chỉ hiện sau khi camera tới nơi.
- Yêu cầu chuyển cho spec Menu: chưa `Ready` thì kéo dài hành động trong cảnh (ví dụ mèo đẩy cửa chậm hơn), không hiện màn hình nạp; mạng lỗi thì camera lùi về mặt tiền rồi mới báo.

## 4. Cân bằng Coin

Mô phỏng 2026-12-24, chưa phải người thật chơi. Giả định: mỗi trận thắng cho 3 nguyên liệu hiếm, bán hết món, chưa tính bán cá.

| Kiểu chơi | Coin/ngày: đầu → về sau | Nâng hết công trình | Cả 6 mèo cấp 20 |
|---|---|---|---|
| 2 lần/ngày, 100 thể lực | 2.400 → 3.600 | ngày 44 | ngày 42 |
| 3 lần/ngày, 200 thể lực | 4.000 → 7.200 | ngày 22 | ngày 26 |
| 4 lần/ngày, 350 thể lực | 5.800 → 9.600–13.200 | ngày 13 | ngày 17 |

| Coin cần | Số |
|---|---|
| 6 mèo từ cấp 1 tới 20 | 125.400 (20.900 mỗi con) |
| 4 công trình tới cấp 3 | 27.200 |
| Tầng 2 | 10.000 |

- Lên cấp người chơi thưởng tổng 41.800 Coin tới cấp 20 (luật cũ, giữ).
- Bán cá thêm khoảng 130 Coin/ngày, tới 380 nếu để dành đúng ngày được giá.
- Cấp mèo luôn sát cấp người chơi nên vòng chơi không kẹt. Sau khi cả đội cấp 20 thì Coin dư: tiêu vào tầng 2, trang trí, rồi Thăng cấp.
- **Điểm yếu biết trước:** từ cấp 3 tới cấp 8 không có công trình mới để xây hay nâng. Giai đoạn này có câu cá và mèo khách (cấp 5).

## 5. Kiến trúc

Lớp mới mang tiền tố `Cafe` để sống cạnh lớp cũ `Restaurant*` tới khi thay xong.

### 5.1 Luật thuần (`Assets/_Project/Rules/new/Cafe/`, server và máy dùng chung)

| File | Việc |
|---|---|
| `CafeData.cs` | Dữ liệu trong `GameData.Cafe`: công trình, món, cá, mèo khách, các số chung |
| `CafeState.cs` | Phần quán trong `ServerState.Cafe` (mục 5.2) |
| `CafeRules.cs` | `Settle(state, data, now)` và luật xây, nâng, thu, nấu, bán |
| `MenuRules.cs` | 3 món hot và con cá được giá từ số ngày |
| `FishingRules.cs` | Lượt câu, bốc cá, bán cá |
| `GuestRules.cs` | Nhiệm vụ mèo khách |

Lệnh: `ServerHandlers.Cafe.cs`, `.Fishing.cs`, `.Guests.cs`. Mỗi hàm mỏng: gọi `Settle`, kiểm, đổi state.

**`Settle` là chỗ duy nhất tính thời gian**, chạy đầu mọi lệnh quán và lúc `Bootstrap`:
1. Công trình tới hạn: lên cấp, bắt đầu tính sản lượng từ **lúc xong việc**, không phải lúc mở game.
2. Sang ngày mới (`MissionRules.DayIndex`): món của ngày cũ thành thư 70%, dọn quầy và 3 chỗ nấu.
3. Mẻ tới hạn: đưa ra quầy theo thứ tự xong trước, tới trần quầy.

Gọi hai lần liên tiếp cùng một giờ phải cho cùng kết quả. Giờ lùi (server lệch) thì coi như chưa trôi, không trừ gì.

### 5.2 State trên server

Thêm một field `Cafe` vào `ServerState`, state cũ thiếu field thì nhận giá trị rỗng, không tăng `CurrentVersion`:

- `Buildings`: Id, Level (0 = đang xây lần đầu), `AnchorUtcTicks`, `Stored`, `JobTargetLevel`, `JobEndUtcTicks`.
- `CookSlots`: DishId, Count, EndUtcTicks · `Counter`: món và số phần · `DishDay`.
- `FishDay`, `FishUsed`, `FishTicket`, `FishItemId`.
- `Guests`: GuestId, QuestsDone, HiddenDone · `UnlockedFloors`.

`RewardMail` thêm `Coin` và `Dishes` (chỉ để hiện dòng "Matcha latte ×6"). `Clone()` và `ServerStateTests.Clone_IsDeep_ForEveryListField` phải phủ hết.

**Vị trí** công trình và đồ trang trí nằm ở `PlayerSave.Home` (mới), máy giữ như nội thất hiện nay: chỉ là hình, server không cần. Server có công trình mà máy mất vị trí thì đặt vào ô mặc định của công trình đó.

### 5.3 Lệnh

| Lệnh | Tham số | Từ chối khi |
|---|---|---|
| `BuildBuilding` | id | đã có công trình, thiếu cấp, Coin |
| `UpgradeBuilding` | id, cấp đích | cấp đích ≠ cấp hiện tại + 1, đang bận, thiếu cấp/Coin/bản thiết kế/chỗ chứa, Bếp còn mẻ |
| `SpeedUpBuilding` | id, Gem đã xác nhận | hết việc, thiếu Gem, giá thật cao hơn giá đã xác nhận |
| `CollectBuilding` | id | chưa có gì, Inventory đầy |
| `CookDish` | chỗ nấu, món, số phần | chỗ nấu đang bận, món không hot hôm nay, thiếu nguyên liệu, Bếp chưa xong |
| `SellDishes` | danh sách món + số | — (cắt theo số thật trên quầy) |
| `FishStart` | — | hết lượt, chưa có Ao |
| `FishFinish` | vé, câu được hay không | vé sai hoặc đã dùng |
| `SellFish` | cá, số | thiếu cá, Huyền thoại |
| `DeliverQuest` | mèo khách, nhiệm vụ thứ mấy | không phải nhiệm vụ hiện tại, thiếu đồ, chưa thắng ải |
| `UnlockFloor` | tầng | đã mở, thiếu Coin |

Thêm lệnh dev `DevSkipCafeTime(giây)`: lùi mọi mốc giờ của quán, để thử mà không phải chờ 4 giờ.

**Đơn chiến đấu:** `EnterStage` chỉ cho vào ải ngoài chương khi ải đó đúng là nhiệm vụ hiện tại của một mèo khách. Thắng thì `ClearedStages` ghi như mọi ải, rồi người chơi nhận quà bằng `DeliverQuest`; `CompleteStage` không phải sửa. Ải ngoài chương mang cờ `OffChapter` trong dữ liệu ải (ô "ngoài chương" của asset), không vào chương và không chắn màn sau; chưa gán cho nhiệm vụ nào thì luôn khoá. Quét ải mèo khách cũng khoá khi ải không còn là nhiệm vụ hiện tại.

**`SellDishes` thay `ReportRestaurantCoin`.** Máy cộng Coin hiển thị ngay khi khách gọi món, gom lại và gửi mỗi 15 giây, trước mọi lệnh khác của quán, khi rời quán và khi game bị đưa xuống nền. Server trả Coin theo số phần có thật và giá server tự tính. Mất mạng thì gửi lại; tắt ngang trước khi gửi thì món vẫn còn trên quầy, không mất gì. Vài giây quanh 0 giờ có thể nhận 70% thay vì đủ giá; chấp nhận.

**Lệnh đến trễ không chạy hai lần** nhờ chỗ chung ở `CommandRunner.Run`, làm ở phiên Trận T-c (user đồng ý ở kênh 👑: "Thêm vào T-c"): server nhớ 64 `RequestId` gần nhất, lệnh cũ đến trễ trả `AlreadyDone`, máy coi là đã xong và nạp lại state. Che mọi lệnh ghi, gồm cả `BuyFurniture` và gacha, nên lệnh của quán không cần tham số chặn riêng.

`SellDishes` cũng chiếm chỗ trong 16 mã: lúc chỉ ngắm quán thì 16 mã ≈ 4 phút (15 giây một lần); lúc bấm liên tục thì ngắn hơn, vì trước mỗi lệnh có thể thêm một lần bán. Đổi nhịp gửi thì phải kiểm lại số mã nhớ.

**Chống gian lận:** giờ và thưởng đều do server quyết. Hai điều chấp nhận: sửa game thì bán hết quầy ngay (vẫn chỉ bằng số món đã nấu) và luôn "câu được" (tối đa 5 cá/ngày).

Tăng `Version` và `MinProtocolVersion` thêm 1 so với bản Trận đã phát hành.

### 5.4 Phần máy

| Phần | Việc | Ghi chú |
|---|---|---|
| `CafeService` | Gửi lệnh, giữ bản sao state, chạy `Settle` tại chỗ để vẽ đồng hồ | Dùng `ServerTime`, `CommandGate` |
| `DishSaleQueue` | Gom món đã bán, gửi `SellDishes` | Theo cách `RestaurantCoinQueue` |
| `CustomerFlow` (C# thuần) | Khách: sinh, xếp hàng, gọi món, ngồi, về | Thay `RestaurantSimulation` |
| `GuestPath` (C# thuần) | Tìm đường trên lưới 16×16 (BFS) | Tính lại khi đổi bố cục |
| `CafeLayout` | Luật đặt đồ: quán 16×16, 2 tầng, sân 48×48 | Thay `FurnitureLayout` (lưới 10×10) |
| `FishingGame` (C# thuần) | Mô phỏng giữ dây theo từng bước thời gian | Số ở `FishingConfig` |
| `SkyRules` (C# thuần), `SkyClock` | Từ giờ hiện tại ra độ sáng, sắc cam, mây, mưa | Ở `Core/`, dùng chung Menu và quán; số ở `SkyConfig` |
| `SkyLight` | Áp màu trời và đèn lên cảnh, cập nhật mỗi giây (10 lần/giây khi thời tiết đang đổi) | Mỗi cảnh một cái |

**Dữ liệu Inspector:** `BuildingDefinition` (4), `MenuDishDefinition` (6), `GuestDefinition`, `FishingConfig`, `CafeConfig` (các số chung), `SkyConfig`, `CafeSkin` (bộ nền), `ItemDefinition` thêm độ hiếm và giá bán, `ItemGroup.Fish = 7`. `GameDataBuilder` xuất và kiểm lỗi: Id trùng, món thiếu nguyên liệu, cấp thiếu, ít hơn 2 món thường hoặc 1 món trend.

**Thứ tự đè:** giữ cách đang có (`SortingGroup`, thứ tự theo y của chân), dùng một hàm chung cho mèo và đồ. Vật dài hơn rộng từ 2 ô trở lên tách theo ô (quầy 1×4 thành 4 phần); bộ bàn tách 3 phần: ghế sau, bàn, ghế trước.

**Ánh sáng:** hai lớp, không dùng đèn 2D thật của URP để nhẹ máy.
1. Màu tối: đổi `color` của sprite và màu nền camera. Ngoài sân tối nhiều; quán và công trình tối ít hơn vì có đèn.
2. Quầng đèn: ảnh sáng mềm (`LampGlow_PH`, kiểu cộng màu) đặt trên cùng của cảnh, dưới bong bóng và nút. Quán 1 ảnh theo hình thoi, mỗi công trình và đèn đường 1 ảnh nhỏ.

Mưa vẽ trên cùng, phủ cả quán. Object `SkyTint` trong bảng L của ảnh mô phỏng không cần dựng, vì màu tối đổi thẳng trên sprite.

**Chữ:** mọi chữ qua bảng Localization `UiText`; tên món, công trình, cá, mèo khách là khoá. Câu truyện ở bảng `Story`.

### 5.5 Tốc độ trên điện thoại

- Nền sân là 1 sprite lặp, không tạo object cho 2.304 ô. Lưới ô chỉ hiện ở chế độ Xây và cũng là 1 sprite lặp.
- Tối đa 12 khách, 5 nhân vật, 100 món ngoài sân; khách dùng lại object. Hình cùng khu vào chung sprite atlas.
- Kiểm tra làm mờ 10 lần mỗi giây, chỉ với đồ ở gần. `Update` không cấp phát bộ nhớ (bài học L-044).
- Đo trên máy Android thật, sân đủ 100 món và 12 khách: không chậm hơn bản quán hiện nay. Chậm hơn thì dừng và báo user.

## 6. Code và asset cũ

Dời khi màn mới chạy và user đã chơi thử, theo D-025 (kèm `.meta`, asmdef `.Old`, `BDP_OLD`).

| Vào `old/` | Giữ và sửa |
|---|---|
| `RestaurantSimulation`, `RestaurantRunner`, `RestaurantProfile`, `RestaurantSpots`, `FurnitureLayout`, `IncomeCalculator`, `HygieneModel`, `RestaurantQuality`, `Quality*` | `FurnitureService`, `GridMath`, `FurnitureCatalog`, `FurnitureDefinition` |
| `UpgradeService`, `Upgrade*`, `UpgradeCardView`, `UpgradeTestPanel`, `QualityPopup` | Cách kéo, xoay, thu của `PlaceController`, `PlaceMode`; cách zoom, kéo của `RestaurantCamera` (chép sang lớp mới rồi bản cũ vào `old/`) |
| `IconicDirector`, `IconicCustomerDefinition`, `IconicConfig`, `AffinityService`, `EventDirector`, `EventPopup`, 3 mini game | `StoryScript`, `StoryPlayback`, `StoryPlayerPopup` (đổi sang toàn màn hình), Hồ sơ khách |
| `WeatherCurve`, `WeatherService` (mưa có hại) | Hiệu ứng mưa của `WeatherView` |
| `RestaurantCoinQueue`, `ServerHandlers.RestaurantLegacy`, lệnh và field `ReportRestaurantCoin`, `VacuumRobotView` | `CustomerBubble`, `WalkPose`, `WorldAnchor`, `CastPanel` |
| Nội thất có chức năng: bàn, bếp, thu ngân, quầy lạnh, robot hút bụi, chổi, chuông… | Nội thất trang trí |

- User chốt "Giữ đồ trang trí, kho riêng": đồ trang trí không nằm trong Inventory.
- Bố cục cũ là lưới 10×10 nên không còn hợp lệ: lần nạp đầu, đồ trang trí đã đặt **trở về kho**, không mất món nào.
- Xoá `ItemCatalog_Dev_PH` khi Item thật đã có.
- Nút Reset Save Data phải xoá cả state quán lẫn vị trí (D-005).

## 7. Màn hình

Theo ảnh mô phỏng: A màn quán · B hết món, làm mờ, chặn lối · B2 bộ nền · C sân · D, D2 công trình · D3–D5 câu và bán cá · E Hot hôm nay · E2 thư món thừa · F Bếp · G, G2 chế độ Xây · H–H3 mèo khách · I truyện · J tầng 2 · K thời tiết. Bảng L là tên object tạm `_PH`.

- Nút Xây có chấm đỏ khi xây hoặc nâng được một công trình; nút Hot có chấm đỏ khi sang ngày mới.
- Thiếu mạng: đồng hồ và khách vẫn chạy, nút gửi lệnh báo lỗi mạng theo cách đang có.

## 8. Sửa tài liệu

- Đã sửa cùng spec này: spec tổng (mục 2, 5, 7.1, 8), `vision.md`, D-024, `roadmap.md` (quán 16×16, sân 48×48, bỏ ô đất cố định, bỏ nâng quầy và thêm bàn, 2 bản thiết kế); spec tổng mục 6.1 thêm yêu cầu chuyển cảnh và trời chung cho spec Menu.
- Sửa khi code xong: `design/game-design.md`, luồng màn, `project/structure.md`, sơ đồ Archify trong `docs/diagrams/`, `graphify update .`.

## 9. Rủi ro

| Rủi ro | Cách xử lý |
|---|---|
| Quán và Trận cùng sửa `ServerState`, `GameData`, `ServerProtocol` | Code quán chỉ bắt đầu khi luồng Trận xong |
| Số cân bằng sai khi chơi thật | Mọi số trong Inspector; dừng cho user chơi thử sớm, có lệnh tua giờ |
| Bản nền cũ và mới cùng tồn tại, màn quán nặng | Dời cũ vào `old/` ngay sau lần chơi thử, không để tới cuối |
| Bán món gửi mỗi 15 giây làm tăng lượt gọi server | Chỉ gửi khi có bán; mở quán 10 phút khoảng 40 lượt. Đo ở bản thử, chỉnh số giây nếu cần |
| Nhiệm vụ tạm quá dễ: xong cả 5 trong một ngày, nhận 500 Gem | Chỉ là nội dung tạm; user thay trước khi phát hành |
| Nạp quán làm khựng cảnh Menu | Dựng rải khung hình, đo khung dài nhất trên máy thật (mục 3.9) |
| Khách đứng kẹt khi đồ đặt kín | Luật "?" rồi đi xuyên; có test bố cục kín |

## 10. Kiểm thử (ước lượng)

| Nhóm | Số test | Trọng tâm |
|---|---|---|
| Luật quán (EditMode) | ~55 | `Settle` qua 0 giờ, vắng nhiều ngày, giờ lùi, nâng xong lúc tắt game, quầy đầy, 70% |
| Câu cá, mèo khách, thực đơn | ~30 | tỉ lệ với seed cố định, lượt/ngày, nhiệm vụ ẩn, trend không lặp |
| Lệnh | ~15 | luật từ chối của từng lệnh; `SellDishes` trễ không trả hai lần. Phần chặn trễ chung test ở kế hoạch Trận Task 7 |
| Phần máy thuần | ~35 | `CustomerFlow`, `GuestPath`, `FishingGame`, `DishSaleQueue`, luật đặt đồ |
| Trời: ngày đêm, thời tiết | ~15 | đổi liên tục không nhảy bậc, qua 0 giờ, mưa 10–20 phút, hai nơi đọc ra cùng trời |
| Màn hình, builder, dữ liệu | ~25 | đủ khoá chữ, kiểm lỗi `GameDataBuilder`, thứ tự đè |
| Server module | ~8 | các lệnh mới qua module thật |
| PlayMode | ~3 | xây → thu → nấu → bán; chế độ Xây; nhiệm vụ mèo khách |

## 11. Để lại cho sau

Truyện tải xuống và tự xoá sau 3 ngày · mini game Trại sữa, Vườn trà · tầng 3 bằng Gem · đổi bộ nền trong game · quảng cáo tăng tốc · thêm cá, thêm mèo khách.

## Phụ lục: lời user bổ sung khi duyệt (2026-12-24)

"Duyệt và tôi bổ sung thêm, vì màn menu chuyển cảnh sang quán nên hai bên phải cùng thời tiết và ngày đêm. Chuyển cảnh hãy học hỏi god of war để biết cách chuyển cảnh mượt mà và vẫn nạp giữ liệu. Nếu trường hợp có người treo máy thì ngày đêm cũng phải từ từ thay đổi y như ngoài đời chứ không phải tắt đi bật lại máy mới hiện. Còn thời tiết là ngẫu nhiên. Về phần này thì học hỏi minecraft"

Nguồn số Minecraft: [trang wiki Thunderstorm](https://minecraft.wiki/w/Thunderstorm/ED) (mưa 12.000–24.000 tick, tạnh 12.000–180.000 tick; 20 tick = 1 giây).
