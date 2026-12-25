# Trận cờ: game feel (Kattery v2)

> **Trạng thái:** user duyệt 2026-12-25 ("Duyệt spec"). Demo và mức hiệu ứng đã duyệt cùng ngày.
> **Demo:** [bấm được](2026-12-25-kattery-chess-game-feel-mockup.html) (so "Hiện nay" với "Đề xuất"). **Spec gốc:** [Trận cờ](2026-12-24-kattery-chess-battle-design.md) mục 6. **Kế hoạch:** [một phiên 🔨](../plans/2026-12-25-kattery-chess-game-feel.md).

## 1. Mục tiêu

User: "cùng lắm thì game feel combat đang thiếu sức sống". Làm cho đòn đánh có lực và mèo có cá tính, chỉ bằng phần trình diễn. Luật chơi, kết quả trận, `Rules/`, server và dữ liệu trận giữ nguyên.

**User chốt 2026-12-25, nguyên văn:** "Để cho bạn biết thì không có thời gian mặc định cho đánh, dùng chiêu và ulti tức có con thi triển nhanh có con thi triển chậm, không vấn đề. Hiệu ứng theo đề xuất mức vừa".

Từ đó: hiệu ứng dùng mức **Vừa**, và mỗi mèo, mỗi chiêu, mỗi Ulti có nhịp riêng. Giới hạn cũ "cảnh phóng to 1,5 giây" bỏ.

**Vì sao trận hiện nay thiếu lực** (đọc từ code): khung ảnh đánh chỉ bắt đầu chạy đúng lúc trừ máu, nên hình vung chân hiện khoảng 0,12 giây sau khi máu đã mất. Hai mèo đứng yên tại chỗ suốt cảnh, đòn thường và đòn hạ Vua trông như nhau.

## 2. Nhịp riêng

### 2.1 Đánh thường, theo mèo

Hai số trên mỗi `CharacterDefinition`: **lấy đà** và **lao tới** (giây). Số khởi đầu là đề xuất 🎨 theo tính cách từng class, sửa trong Inspector.

| Mèo | Lấy đà | Lao tới | Đòn thường | Hạ gục (cả đi vào ô) |
|---|---|---|---|---|
| Mã | 0,12 | 0,05 | 0,88 | 1,30 |
| Tốt | 0,16 | 0,06 | 0,93 | 1,35 |
| Hậu | 0,20 | 0,07 | 0,98 | 1,40 |
| Tượng | 0,22 | 0,08 | 1,01 | 1,43 |
| Xe | 0,26 | 0,09 | 1,06 | 1,48 |
| Vua | 0,28 | 0,10 | 1,09 | 1,51 |
| *Hiện nay* | | | *1,50* | *2,30* |

Đánh trả dùng nhịp của mèo đánh trả, lấy đà nhân 0,7. Cả cảnh có đánh trả dài 1,21–1,59 giây, trung bình 1,41 (nay 1,50). Hai mèo chậm cùng ra chí mạng thì tới 1,67 giây.

### 2.2 Chiêu và Ulti, theo chiêu

Hai số trên mỗi `ChessSkillDefinition`: **thi triển** (từ lúc bắt đầu tới lúc trúng) và **dải Ulti** (chỉ Ulti).

| Nhóm | Chiêu: thi triển (giây) |
|---|---|
| Đi chuyển | Lùi bước, Lướt đôi, Lượn chéo, Lướt thẳng, Phi thẳng, Bước ngang: 0,20 |
| Đánh | Thọc 0,25 · Đâm xuyên 0,30 · Đạp 0,30 · Húc 0,40 |
| Hỗ trợ | Rình mồi 0,30 · Lá chắn 0,30 · Khí thế 0,35 · Che chắn 0,40 · Hiệu triệu 0,45 · Hồi máu 0,45 · Thủ thành 0,50 · Nguyền 0,50 |

| Ulti | Dải | Thi triển |
|---|---|---|
| Cú vồ cuối | 0,8 | 0,25 |
| Không bỏ cuộc | 0,9 | 0,45 |
| Hiệu lệnh | 0,9 | 0,45 |
| Bão kiếm | 1,0 | 0,50 |
| Càn quét | 1,0 | 0,60 |
| Cơn thịnh nộ | 1,1 | 0,60 |
| Thánh quang | 1,1 | 0,70 |

Nay mọi chiêu là 0,40 và dải là 1,0. Trung bình chiêu thường còn 0,32. Ulti chậm nhất dài hơn nay 0,4 giây khi chỉ trúng một quân, nhưng trúng ba quân thì ngắn hơn vì các đòn chỉ cách nhau 0,10 giây (nay 0,45).

### 2.3 Một số chỉnh chung

`Pace` (mặc định 1) nhân vào mọi thời gian của trận, kể cả lúc địch nghĩ. Thấy cả trận chậm hay nhanh quá thì sửa một số này: 0,8 là ngắn đi 20%.

Mọi số nhịp là dữ liệu trình diễn: **không** xuất ra `GameData`, không đổi chữ ký dữ liệu trận.

## 3. Diễn biến từng tình huống

Giây ở x1. "Trúng" là lúc đòn chạm; mọi thứ ở dòng "Trúng" xảy ra cùng một khung hình.

### 3.1 Cảnh phóng to (đánh thường)

| Lúc | Việc |
|---|---|
| 0 → 0,22 | Phóng to từ bàn cờ |
| 0,14 | Người đánh lùi 46 px, nhún 10%, khung Attack 1 |
| + lấy đà | Lao 390 px, khung Attack 2, tiếng vung |
| + lao tới = **Trúng** | Trừ máu, số bật, hiệu ứng, tiếng trúng, rung; hai mèo **khựng** |
| hết khựng | Người trúng nhuộm đỏ, bật lùi trong 0,12 rồi về trong 0,22; người đánh về chỗ trong 0,20 |
| hết khựng + 0,08 | Vệt máu nhạt rút trong 0,24 |
| hết khựng + 0,13 | Nếu có đánh trả: bên kia lấy đà, lặp lại như trên |
| đòn cuối hết khựng + giữ | Đóng cảnh. Giữ 0,50; hạ gục 0,55; hạ Vua 0,85 |

**Bốn bậc lực** (đề xuất 🎨):

| | Thường | Chí mạng | Hạ gục | Hạ Vua |
|---|---|---|---|---|
| Khựng (giây) | 0,07 | 0,11 | 0,14 | 0,20 |
| Rung ngang (px / giây) | 5 / 0,15 | 14 / 0,22 | 20 / 0,28 | 28 / 0,40 |
| Bật lùi (px) | 44 | 78 | bay 170, cao 90, trong 0,30 giây | bay 150, cao 150, trong 0,46 giây |
| Hiệu ứng (lần) | 1,50 | 1,83 | 2,16 | 2,49, thêm `FxQueenBlast` |
| Cỡ số (px) và màu | 76 vàng | 100 cam | 100 cam | 104 cam |
| Thêm | | "CHÍ MẠNG!" nằm trên số | khung Down, khói lúc rơi | máy quay đẩy 1,08, một chớp trắng 45% tắt trong 0,20 |

- Số bật từng chữ cách nhau 0,03 giây, mỗi chữ từ 1,7 lần về 1 trong 0,13 giây. Chí mạng trở lên: chữ trắng 0,08 giây rồi ra cam.
- Rung 11 lần mỗi giây, yếu dần về 0.
- Hạ gục diễn trọn trong cảnh phóng to. Đóng cảnh thì quân đó đã mất khỏi bàn, người thắng nhảy vào ô.
- Người đánh chết vì bị đánh trả cũng ngã trong cảnh, theo bậc Hạ gục hoặc Hạ Vua.

### 3.2 Trên bàn cờ

| Tình huống | Việc |
|---|---|
| Đi quân (0,30 như nay) | Nhấc cung cao 26 px, đáp xuống nhún 13% trong 0,13 giây kèm bụi và tiếng bước. Phần nhún chồng lên nhịp sau, không bắt chờ |
| Đứng yên | Thở 2,5 khung/giây, mỗi quân lệch nhịp (nay 8 khung/giây, cả bàn cùng nhịp) |
| Chọn quân | Nhún rồi nảy 13 px trong 0,28 giây, vòng chân thu từ 1,35 về 1 |
| Dùng chiêu | Tên chiêu trên đầu mèo tới hết thi triển + 0,4 giây; vòng vàng toả dưới chân; ngả sau 55% thời gian thi triển, bật tới 25%; khung Cast trải đều theo thi triển |
| Chiêu trúng | Số, đỏ, bật lùi 45% so với cảnh phóng to; rung nửa mức Thường, chí mạng nửa mức Chí mạng |

### 3.3 Ulti

| Lúc | Việc |
|---|---|
| 0 → 36% cutscene | **Lấy đà**: nền tím tối, tia xoay, sao hút vào mèo, máy quay tiến gần |
| 36 → 66% | **Cận mặt**: nền màu class, vệt tốc độ, mặt mèo gần kín màn; chớp trắng 0,14 lúc cắt cảnh |
| 66 → 100% | **Tung chiêu**: mèo nhảy vào bên trái, hoạt ảnh của chiêu bên phải, tên chiêu dập từ 1,7 về 1 |
| cuối cutscene − 0,30 | Bàn cờ (dưới chân quân) tối tím `#2C165C`, 74%, trong 0,20 |
| cuối cutscene − 0,12 | Trắng dần để cắt về bàn cờ |
| cuối cutscene | Một chớp trắng 40%, tắt trong 0,22 |
| + thi triển | Trúng lần lượt, cách nhau 0,10; rung mức Chí mạng ở đòn đầu và mỗi đòn chí mạng |
| đòn cuối + 0,05 | "Tổng N" vàng, 54 px, ở mép trên bàn, 0,8 giây, chỉ khi trúng từ 2 quân; không bắt chờ |
| hết việc cuối của Ulti + 0,25 | Bàn sáng lại trong 0,25 |

- User yêu cầu 2026-12-25 (sau khi duyệt spec): dải chéo 0,8–1,1 giây thay bằng cutscene toàn màn hình theo đoạn 52,8–61 giây của video tham khảo. User chốt cùng ngày: mỗi con một chất riêng, nên mỗi mèo có prefab cutscene và thư mục ảnh riêng, không dùng chung file; thay bằng prefab tự làm cũng được ([cách thay](../../guides/asset-setup-manual.md)). Độ dài đặt ở `Seconds` của prefab: Cú vồ cuối 1,9; Không bỏ cuộc 2,2; Hiệu lệnh 2,3; Càn quét 2,4; Bão kiếm 2,5; Thánh quang và Cơn thịnh nộ 2,7. Demo: [mockup cutscene](2026-12-25-kattery-ulti-cutscene-mockup.html). Số dải ở mục 2.2 không còn dùng.
- Tắt "Rung và chớp" thì cutscene không chớp trắng.
- Người chơi tắt cutscene thì bỏ cutscene và chớp, giữ phần còn lại.
- Hồi máu nhiều quân (Thánh quang) cũng cách nhau 0,10, số xanh, không rung, không có "Tổng".
- Chiêu hạ gục trên bàn: khựng 0,14 rồi ngã và mờ như nay. Ulti còn đòn sau thì không chờ con đang ngã.

## 4. Tắt rung và chớp

- Nút **"Rung và chớp: Bật/Tắt"** trong hộp Tạm dừng của trận (hình ở cuối demo). Hộp cao từ 420 lên 530 px. Chỉ hiện khi tạm dừng, không hiện ở hộp hết trận.
- Lưu qua `BattleSettings` như x2 và Auto, mặc định Bật, Reset Save Data đưa về Bật.
- Tắt thì không rung, không chớp, không đẩy máy quay. Khựng, bật lùi, số vẫn còn. Mỗi tình huống có nhiều nhất một chớp.
- Đặt trong trận vì Menu đã kín chỗ và đây là lúc người chơi thấy khó chịu.

## 5. Tạm dừng và x2

Tư thế trong cảnh phóng to và độ rung **tính từ thời gian trận** mà `ChessEventPlayer.Tick` đưa vào, không tự chạy theo giờ thật. x2 thì mọi thứ còn nửa. Khung ảnh (`FramePlayer`) nay vẫn chạy khi tạm dừng; sửa để đứng theo. Không dùng `Time.timeScale`, không dùng `Fx.Shake` cho trận cờ (nó chạy theo giờ thật).

## 6. Dùng lại gì, thêm gì

**Dùng lại:** toàn bộ khung `Art/new/Battle/Cat` và `Fx`, mọi tiếng `Chess*`, DOTween qua `UiTween`, `FramePlayer`. Không thêm gói, không cần bộ ảnh mới.

**Object thêm** (Image hoặc Text, thay được trong Inspector): `DuelHpBarTrail`, `PieceHpTrail`, `CastRing_PH_138x36`, `SkillName_PH_300x56` (chữ 30), `BoardTint_PH_900x900`, `TotalText_PH_400x80`, `HitFlash_PH_1920x1080`, `ShakeButton_PH_740x90`.

**Chữ mới (vi / en):** `chess.total` "Tổng {0}" / "Total {0}"; `chess.shake_on` "Rung và chớp: Bật" / "Shake & flash: On"; `chess.shake_off` "Rung và chớp: Tắt" / "Shake & flash: Off".

**Số chỉnh:** nhóm mới `UiTuning.ChessFeel`. Màu mới trong `UiPalette.Chess`: vệt máu `#FFF3B0`, nhuộm trúng đòn `#FF6A5A`, số nặng `#FF8A3C`, tối bàn `#2C165C`.

**Để sau:** rung máy điện thoại (ghi ở [ideas](../../design/ideas.md)).

## 7. Đạt khi

1. Hình vung chân, trừ máu, số và tiếng trúng cùng một khung hình.
2. Thời gian đo bằng `Tick` đúng bảng 2.1 và 2.2, sai không quá một khung (0,02 giây).
3. Thời gian trung bình của 36 cặp đánh có đánh trả ≤ 1,50 giây (nay 1,50).
4. Tạm dừng 1 giây giữa chiêu: ảnh trước và sau giống hệt. x2: nửa thời gian.
5. Tắt "Rung và chớp": bàn cờ và cảnh phóng to không lệch px nào, không có chớp.
6. Hết mỗi nước, mọi quân đúng ô, đúng máu, không méo, bàn không lệch.
7. Chạy lại các nước đã ghi ra đúng checksum như trước; chữ ký dữ liệu trận không đổi.
8. Trận ≥ 30 khung/giây trên điện thoại (ngưỡng ở [performance](../../studio/performance.md)); mỗi đòn không thêm rác bộ nhớ theo từng khung.
9. User chơi thử và thấy đòn đánh có lực hơn.

## 8. Nguồn

Lấy đà dài, vung 1–2 khung, giữ khung chạm lâu: [Fire Emblem GBA, blog phân tích khung hình](https://lost-worlds.neocities.org/blog/2024/10/20/fire-emblem-animation/). Hai bên cùng khựng: [Aztez](https://aztez.com/?p=8443). Người đánh trượt tới, người trúng trượt lùi, ít hình vẫn đủ: [Cattenburg](https://honestdan.itch.io/cattenburg/devlog/197385/adding-juice-to-combat-in-cattenburg). Cảnh phóng to dài thì xem nhiều sẽ chán: [Lost Eidolons](https://oceandrive.studio/2023/11/17/the-fast-paced-combat-in-lost-eidolons-veil-of-the-witch/). Rõ ràng hơn đẹp: [Into the Breach](https://gamedeveloper.com/design/-i-into-the-breach-i-dev-on-ui-design-sacrifice-cool-ideas-for-the-sake-of-clarity-every-time-).

Số bật từng chữ, nhuộm đỏ, tên chiêu trên đầu, tối bàn, "Tổng": nhịp và bố cục của [Princess Connect! Re:Dive](https://www.youtube.com/watch?v=OfSVaEQsSpI) (user gửi; 🧭 đo khung hình, 🎨 chưa tự xem). Không chép hình, tiếng, chữ.

Bốn bậc lực, số nhịp từng mèo và từng chiêu: đề xuất 🎨, không có nguồn.
