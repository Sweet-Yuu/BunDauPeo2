# Luồng màn

> **Đọc khi:** làm UI hub, thêm màn mới, nối các màn với nhau, viết spec có chuyển màn.
> **Cập nhật khi:** user đổi cách đi giữa các màn, thêm hay bỏ một màn. Kênh 🎨 Game designer giữ file này.

Bàn với user và **user duyệt ngày 2026-11-09** (kênh 🎨). Ảnh tham khảo: [ui-screens.md](../references/ui-screens.md). Ý tưởng chưa chốt ở [ideas.md](ideas.md).

Trạng thái: **có** = đã có trong game · **mới** = user chốt, chưa làm · **khoá** = có nút nhưng hiện "Sắp có" · **sau** = để sau, chưa hiện.

**UI hub đã xong** cả ba đợt: A khung ([spec](../superpowers/specs/2026-11-09-ui-hub-design.md)), B bố cục Lobby ([spec](../superpowers/specs/2026-11-11-ui-hub-b-design.md)), C Tiêu đề, Chọn chế độ, Thông báo, Hồ sơ ([spec](../superpowers/specs/2026-11-12-ui-hub-c-design.md), PR #17, 2026-11-13). Chỗ spec khác file này đã chép vào các mục dưới (mục 11 của mỗi spec).

**Online** ([spec](../superpowers/specs/2026-11-13-online-design.md), user duyệt 2026-11-13) chia bốn đợt, nhãn dưới đây: **O1** nền (đăng nhập, cổng mạng, ID, Reset trên server, Xoá tài khoản), **O2** logic server, **O3** liên kết tài khoản (Google, tên đăng nhập + mật khẩu) + Nhiệm vụ + Hộp thư (thư ghim) + quay miễn phí ([spec con O3](../superpowers/specs/2026-11-21-online-3-design.md), user chốt 2026-11-21, chờ duyệt bản viết), **O4** quà trong Hộp thư + hai dòng Thông báo.

## Cấu trúc (user chốt 2026-11-09)

1. **Lobby = màn quán.** Quán chạy thật, chiếm cả màn hình, vuốt để kéo xem quanh quán (hai chiều, dừng ở mép, không zoom).
2. **Các màn khác, trừ Trận và Tiêu đề, là panel kín màn phủ lên Lobby**, bật/tắt trong `Restaurant.unity`. Bản build có Boot, Title, Restaurant, Battle. Quán vẫn chạy bên dưới. Thanh dưới vẫn hiện để đổi mục. Bấm mục Quán thì về Lobby.
3. **Trận là màn riêng.** Không có thanh dưới, không có Menu, không có nút Thông báo. Đánh xong hay bỏ cuộc, bấm Quay lại thì về Lobby, panel bản đồ mở sẵn.
4. **Nút Thông báo nằm trên mọi panel và trang của hub** (trừ lúc thanh dưới ẩn). Có **chấm đỏ** khi có ít nhất một việc, không hiện số. Bấm vào hiện danh sách việc, bấm một dòng thì tới đúng chỗ ([mục dưới](#nút-thông-báo)).
5. **Phải có mạng mới chơi được** (O1, user chốt 2026-11-13, đổi vision). Tiêu đề: chạm → "Đang kết nối…" → Lobby. Ba hộp mạng (mục [Hộp mạng](#hộp-mạng)).

6. **Nút mở dần** ([spec hành trình](../superpowers/specs/2026-12-26-kattery-demo-journey-design.md) 3.3): nút chưa mở vẫn hiện nhưng tối; bấm vào hiện dòng `LockedToast_PH_500x84` ("Mở ở cấp 4", "Thắng 2-10 để mở"). Từ đầu có Màn chơi, Menu, Thông báo; cấp 2 Nhân vật, Kho, Cốt truyện; cấp 3 Gacha, Đội hình ở sảnh; cấp 4 Xây, Hot, Nhiệm vụ, Shop. Trang Đội hình trước trận không khoá.

**Trang và hộp:** màn cốt truyện giữ chỗ, Nâng cấp, Chất lượng, Nhiệm vụ (O3), Hộp thư (O3) là **trang kín màn**, nút **Quay lại** ở góc trên-trái, thanh dưới vẫn hiện. **Ngoại lệ che cả thanh dưới** (user chốt 2026-12-04): Nhiệm vụ và Hộp thư phủ tới mép dưới, thanh dưới và nút Thông báo ẩn (trang đánh dấu `IHubFullScreen`; thanh tài nguyên vẫn hiện); thoát bằng nút Quay lại của trang. Đội hình trận cờ cũng là `IHubFullScreen` và ẩn luôn thanh tài nguyên. Gacha (Shop) **giữ thanh dưới** (user chốt lại 2026-12-04, bỏ nút Quay lại dưới-trái); danh sách Nhiệm vụ và Hộp thư kéo tới cách chân trang/mép dưới 20–40. Bấm ô khác của thanh thì trang đang mở đóng như khi bấm Quay lại. **Giữ cỡ hộp**, nền mờ che cả thanh: thông tin màn (1500×840), hộp xác nhận (quay tiếp, Reset, Xoá tài khoản), popup thu AFK, Lịch sử quay, hộp mạng. Hai ngoại lệ của luật "trang mới kín màn" (L-033, user chốt 2026-11-12): danh sách Thông báo là hộp thả xuống dưới nút, Hồ sơ là hộp giữa màn rộng 78% (16:9) đến 92% (4:3), cao 800.

## Sơ đồ

```mermaid
flowchart TD
  Boot --> Title["Tiêu đề (có)"] -->|chạm → Đang kết nối… (O1)| Lobby
  Title -.->|lỗi mạng (O1)| NoNet["Hộp Không kết nối được: Thử lại"]
  subgraph Hub["Restaurant.unity: Lobby = quán + thanh dưới 6 ô + panel kín màn"]
    Lobby["Quán / Lobby (có)"]
    Chars["Nhân vật (có)"]
    Story["Cốt truyện (khoá)"]
    Stages["ô Màn chơi"] --> Mode["Chọn chế độ (có)"] -->|Chương chính| Map["Bản đồ (có)"]
    Map -->|Quay lại| Mode
    Gacha["Gacha (có)"] --> History["Lịch sử quay (có, hộp)"]
    Menu["Menu (có)"]
  end
  Map --> Info["Thông tin màn (có, hộp)"] -->|Xếp đội hình| Team["Đội hình (có)"] -->|Vào trận| Battle["Trận cờ (có, scene riêng)"]
  Info -->|Quét: 1 vé + thể lực, nhận thưởng cố định| Info
  Lobby -->|nút Đội hình| Team
  Map --> StoryStage["Màn cốt truyện giữ chỗ (có)"]
  Battle -->|Rời trận: về Lobby, bản đồ mở sẵn| Map
  Lobby -.->|Shop, nút +| Shop["Shop (khoá)"]
  Lobby -->|avatar| Profile["Hồ sơ, hộp (có; ID O1, Google O3)"]
  Lobby -.->|nút tròn| Missions["Nhiệm vụ (mới, O3)"]
  Lobby -.->|nút tròn, hình phong thư| Mail["Hộp thư (mới, O3: thư ghim; O4: quà)"]
  Title -.->|nút Đăng nhập bằng tài khoản (O3)| Pick["Hộp chọn cách + tên/mật khẩu (O3)"]
  Profile -.->|Liên kết tài khoản (O3)| Pick
  Notify["Nút Thông báo, hộp thả xuống (có)"] -->|bấm dòng| Lobby
  Menu --> Lang["Ngôn ngữ Việt ↔ Anh (có)"]
  Menu --> Cutscene["Cutscene Ulti: Luôn hiện / 1 lần mỗi mèo mỗi ngày / Không hiện (có)"]
  Menu --> Reset["Reset dữ liệu + xác nhận (có)"]
  Menu -.-> DelAcc["Xoá tài khoản + xác nhận (O1)"] -.->|Xoá| Title
  Menu -->|chỉ bản dev| Dev["Panel DEV (có)"]
  Dev -->|Đánh thử màn cờ| Battle
```

## Các màn

| Màn | Mở từ | Quay về | Ảnh `ReferenceImages/` | Trạng thái |
|---|---|---|---|---|
| Tiêu đề | Boot, mỗi lần mở app (không hiện khi về từ trận, đổi ngôn ngữ, Reset, quay lại từ nền) | chạm → Lobby | `title-touch-to-start.jpg` | có: scene `Title`, "Bun Dau Peo" trong `Logo_PH_900x300`, "Chạm để bắt đầu", số phiên bản, không có nút góc (O3 thêm nút nhỏ **Đăng nhập bằng tài khoản** dưới dòng chạm, mở hộp chọn cách; cảnh báo mất tiến độ ẩn danh). O1: chạm → chữ đổi thành "Đang kết nối…" → đăng nhập → Lobby; hộp "Tài khoản đang dùng ở máy khác" cũng đưa về đây |
| **Màn mới của quán (đã làm Phiên 1–5)** | Chất lượng (thẻ sao, 9 mục + nút Mua/Nâng cấp), Cửa hàng lọc theo mục, huy hiệu + "Giúp" trên khách iconic, giới thiệu ván / mini game / kết quả, ô Cốt truyện (Phiên 5c: hub thẻ Battle lớn + Characters/Regulars/Events; Battle, Characters → trang "Chưa có nội dung"; Events khoá "Sắp có"; Regulars = 3 cột khách × 4 đoạn, Xem/Xem lại, nhãn Mới, hàng khoá "???" + "Mở ở <mức>"; chấm đỏ ở ô và 1 dòng Alerts khi còn đoạn chưa xem), popup "Cốt truyện mới!" (Xem / Huỷ, xếp sau popup Kết quả mini game), Hồ sơ khách (Menu quán → Khách quen: thẻ 3 khách + chi tiết mức/thanh/4 đoạn truyện), màn Lật hình / Nối cặp / Wordle (khung chung: tên khách, giờ, lượt, Thoát có xác nhận, kết quả), popup sự kiện, popup báo cáo AFK (thay nút Thu AFK), sàn mở rộng ô mờ | Quay lại → Lobby | — (dùng [mô phỏng](../superpowers/specs/2026-12-09-restaurant-redesign-mockup.html)) | đã dựng; ảnh 16:9 `D:/bdp_BunDauPeo/shots/p5-*.png`, chờ user duyệt; chi tiết ở [spec](../superpowers/specs/2026-12-09-restaurant-redesign-design.md) mục 8 |
| Lobby (quán) | ô **Quán**; về từ Trận | — | `hub-home-annotated-en.png`, `restaurant-layout-*` | có: sàn thoi 10×10 liền (`FloorSurface_PH_1280x640`, lưới ô chỉ hiện ở Build) + camera thế giới kéo được + bố cục hub; cột nút phải Alerts / Menu quán (một cột, cách nhau `ColumnGap`), nút mắt Ẩn/Hiện HUD góc dưới-trái, chế độ Xây dựng (nội thất) với hàng nút dưới Cửa hàng / Kho / Xong ([spec](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md)) ([mục dưới](#bố-cục-lobby-user-duyệt-ảnh-mô-phỏng-bản-2-2026-11-09)) |
| Thanh dưới 6 ô | mọi màn trừ Trận, Tiêu đề | — | `hub-home-annotated-en.png` | có: `NavBar_PH_1920x120`, 6 ô `NavTab*_PH_320x120`, ô đang mở tô nổi. Ẩn trong cutscene, lộ, tổng của Gacha |
| Xếp nhân vật, Nâng cấp, Chất lượng | Xếp nhân vật: `CastButton`, mục thứ hai của Menu quán (popup giữa màn, tối đa 5, Cancel/Done); Nâng cấp: `UpgradeButton`, mục thứ ba của Menu quán (ảnh `restaurant-furniture-*`); cả hai mở được khi không ở Build; Chất lượng: bấm `InfoBar` | Quay lại → Lobby | `restaurant-character-placement.jpg` (Xếp nhân vật) | có, trang kín màn. Ba trang này vẫn chặn sinh sự cố ([game-design](game-design.md#quán)). Xếp nhân vật: lưới thẻ chọn/bỏ chọn, người ở đội chiến đấu vẫn chọn được; Nâng cấp lưới thẻ có nút Mua |
| Nhân vật | ô **Nhân vật**; dòng "đủ mảnh" của Thông báo | ô khác của thanh | `character-list-en.png`, `character-upgrade.png` | có, panel kín màn |
| Cốt truyện | ô **Cốt truyện** (ô thứ 3 của thanh dưới; **đề xuất** mở khoá ngay khi có nội dung khách quen, thay trạng thái "Sắp có") | ô khác của thanh | `story-hub-en.png` (bố cục), [mô phỏng](../superpowers/specs/2026-12-10-story-hub-mockup.html) | **đề xuất 2026-12-10, chờ user duyệt ảnh**: panel kín màn, thẻ lớn Màn đánh + 3 thẻ nhỏ Nhân vật / Khách quen / Sự kiện (khoá); thẻ Khách quen → trang 3 khách × 4 đoạn (Xem / Xem lại / Mới / khoá); chấm đỏ trên ô khi còn đoạn Mới. Popup "Mở khoá cốt truyện mới" (Xem / Huỷ) hiện trên quán khi khách lên mức. Hiện tại (đến khi dựng): ổ khoá, bấm hiện "Sắp có" |
| Chọn chế độ | ô **Màn chơi** (bấm lại luôn về đây); dòng "Thể lực đầy" | ô khác của thanh | `quest-mode-select.jpg` | có: thẻ "Chương chính" (→ Bản đồ) và 4 ô tối, không ổ khoá: **Khó** (mở khi thắng 2-10), **Sự kiện, Thử thách, Đấu trường** ("Sắp có") |
| Bản đồ màn | Chọn chế độ → Chương chính; về từ Trận thì mở sẵn | **Quay lại** → Chọn chế độ | `quest-stage-map*.jpg` | có, panel kín màn. **Nhiều chapter (user chốt 2026-11-26, đã làm, [spec](../superpowers/specs/2026-11-26-multi-chapter-design.md)):** không thêm màn danh sách; banner góc trái dưới có ◀ ▶ ghi "Chương X · Chapter Y" + tiêu đề, chapter khoá hiện "???" và ô "Clear chapter… để mở"; map kéo ngang khi chapter dài; trận thủ lĩnh là nút tròn viền vàng cuối chapter; về từ Trận mở chapter của màn vừa chơi. Mũi tên hiện đang là chữ `<` `>`; banner nằm trên thanh dưới (cách thanh 24 px), mở lại Bản đồ luôn tính lại chapter chứa màn NEXT |
| Thông tin màn | bấm một nút màn đánh trên bản đồ | X → Bản đồ | khung L của `superpowers/specs/2026-12-24-kattery-chess-battle-mockup.html` | có, hộp 1500×840: cấp đề xuất, thể lực, địch, Thưởng cố định, Thưởng một lần (mờ khi đã nhận), nút Quét và Xếp đội hình |
| Đội hình | Xếp đội hình ở thông tin màn; nút Đội hình ở cột nút phải của Lobby | Quay lại → nơi mở, bỏ phần xếp chưa lưu | khung A, A2 của mockup trên | có, trang kín màn. Kéo thả, hoặc bấm mèo rồi bấm ô; giữ để xem thông tin. Mở từ màn thì có địch và nút Vào trận, mở từ Lobby thì nút Lưu. |
| Màn cốt truyện giữ chỗ | bấm một nút màn cốt truyện | Tiếp tục / Quay lại → Bản đồ | — | có, trang kín màn |
| Trận cờ | Đội hình → Vào trận; DEV "Đánh thử màn cờ" | Rời trận → Lobby, bản đồ mở sẵn ở chương vừa đánh | khung B–F, I, M–T của mockup trận cờ | có (`ChessBattle`), không có thanh. Giữ nút chiêu hoặc icon trạng thái để xem mô tả; nút Auto, x2 nhớ cho trận sau; hộp Tạm dừng có nút "Rung và chớp: Bật/Tắt" (cũng nhớ); Ulti có cutscene toàn màn hình (lấy đà, cận mặt, tung chiêu; mỗi mèo một prefab riêng) theo Menu → Cutscene. Vào trận là rời quán, sự cố bị huỷ. Server trừ thể lực khi vào; thắng thì server chơi lại các nước rồi mới trao thưởng. Màn thắng/thua đầy đủ ở Task 12 |
| Gacha | ô **Gacha**; banner Gacha ở Lobby | thanh dưới (ô Quán về Quán; thanh chỉ ẩn khi cutscene/lộ/tổng) | `gacha-*` | có, panel kín màn, banner kín panel. Lịch sử quay là hộp tối viền sáng, 10 lượt/trang, tối đa 10 trang (100 lượt, mới nhất ở trang 1; mỗi dòng giờ máy `HH:mm dd/MM/yyyy`, rarity tô màu, tên nhân vật; id lạ hiện "?" và "-"). Màn kết quả tổng nằm trong khung co theo màn, hai nút neo đáy: Pull again (trái, kèm giá Gem; thiếu Gem thì xám + dòng cảnh báo, không trừ Gem) và Cancel (phải), user chốt 2026-12-04; chữ ô trùng "+N mảnh", không còn popup Quay tiếp (user chốt 2026-12-03). O2: roll trên server, nút mờ + vòng chờ tới khi server trả. O3: mỗi ngày 1 lượt **Quay miễn phí** (nút Quay ×1 đổi chữ tới khi dùng), chỉ banner hiện tại |
| Shop | nút tròn Shop; nút + của Thể lực, Coin, Gem | — | — (thiếu) | khoá ("Sắp có"); nạp tiền và quảng cáo làm sau 31/12 |
| Menu | ô **Menu**, mở trên panel đang đứng | Đóng → panel đang đứng; bấm ô khác → ô đó | — (thiếu) | có, panel kín màn: Ngôn ngữ (đổi xong vẫn ở đúng ô, Menu vẫn mở; game mới và sau Reset là **tiếng Anh**), Reset dữ liệu, **Xoá tài khoản** (O1, dưới Reset), DEV (chỉ bản dev), Đóng |
| Hộp Reset dữ liệu | Menu → Reset | Huỷ → Menu; Xoá hết → Lobby như game mới | — | có, hộp ([D-005](../decisions/decisions.md)). O1: câu xác nhận thêm "Xoá cả dữ liệu trên máy chủ. Tài khoản và liên kết vẫn giữ."; Reset giữ ID người chơi; mất mạng thì không xoá gì; server đã xoá mà máy không ghi được file thì báo "Reset chưa xong" |
| Hộp Xoá tài khoản | Menu → nút **Xoá tài khoản** (ngay dưới Reset, cùng cỡ, chữ đỏ) | Huỷ → Menu; Xoá → về **Tiêu đề**, chạm vào là người chơi mới | — | đang làm, O1 (nhánh `feature/online-1`, ảnh `online1-delete-account*.png`): hộp xác nhận đỏ "Xoá vĩnh viễn tài khoản và mọi dữ liệu, kể cả liên kết Google. Không lấy lại được.", nút [Xoá] [Huỷ]. Đường xoá trong app theo luật Google Play |
| Hồ sơ | bấm avatar | Đóng → Lobby | — (thiếu) | có, **hộp giữa màn cao 800, rộng 78% ở 16:9, 84% ở 16:10, 92% ở 4:3** (neo kéo giãn, dung sai 2%; nền ngoài tối alpha 0,85; trong safe area): cột trái là avatar lớn, **tên dạng chữ + icon bút** (bấm bút mở hộp con đổi tên: ô nhập tối đa 12 ký tự, Xác nhận, Huỷ, dòng "Còn N ngày" hoặc "Đổi tên miễn phí, sau đó cách 30 ngày…"; rỗng thì tên hiện "Người chơi" / "Player"), dòng **Tài khoản**, báo lỗi lưu, và **góc dưới trái: "ID: <PlayerId>" + icon sao chép không chữ** ("Đã chép" 2 giây). Cột phải: lưới nhân vật đang sở hữu để đổi avatar (cuộn, số cột theo bề rộng: 7 ở 16:9, 6 ở 4:3), dưới là hàng hai nút **Link account** (luồng thật: hộp chọn Google / tên đăng nhập + mật khẩu; tắt khi đã liên kết, dòng Tài khoản ghi "Đã liên kết: …") và **Gift code** (chưa có luồng: bấm ra "Sắp có", `TODO(user)`). Luật đổi tên: [game-design](game-design.md#luật-đổi-tên). Reset xoá tên, avatar và mốc đổi tên |
| Nhiệm vụ | nút tròn Nhiệm vụ ở Lobby; dòng Đi tới của việc tân thủ | Quay lại → Lobby | `hub-missions.png`, `hub-missions-daily.jpg`, `hub-missions-normal.jpg` | mới, O3, trang kín màn: tab Ngày / Tân thủ (số đỏ = số dòng nhận được); mỗi dòng nhãn, tên, thanh tiến độ, thưởng, nút **Đi tới** (chưa đủ) → **Nhận** (đủ) → **Đã nhận** (xám, tắt); việc khung giờ có "Chưa tới giờ"/"Đã lỡ"; việc khoá "Sắp có". Hàng dưới: Còn lại hh:mm (tab Ngày), Hoàn thành x/y, **Nhận hết** theo tab. Nhận thể lực chạm trần 999 thì hộp xác nhận. Không có thanh mốc, không tab Thành tựu. Luật ở [game-design](game-design.md#nhiệm-vụ); ảnh mô phỏng ở [spec con O3 mục 8.1](../superpowers/specs/2026-11-21-online-3-design.md) chờ user duyệt |
| Hộp thư | nút tròn Hộp thư (hình phong thư) ở Lobby; O4: dòng "quà chưa nhận" của Thông báo | Quay lại → Lobby | `hub-mailbox-en.png`, `restaurant-layout-target-en.png` (nút) | mới, O3, trang kín màn: danh sách thư trái, nội dung phải, Đính kèm, Nhận, **Nhận hết**, **Xoá đã đọc**, "Số lượng x/500", dấu ghim, chấm chưa đọc. O3 chỉ có **thư ghim "Liên kết tài khoản"** (không xoá được, biến mất sau khi liên kết, nút Liên kết). O4 thêm **thư quà từ server** (đính kèm, hạn, Nhận, Nhận hết; đã nhận thì mờ; chấm đỏ nút khi có thư chưa đọc hoặc quà chưa nhận; ảnh mô phỏng ở [spec con O4 mục 6](../superpowers/specs/2026-11-25-online-4-design.md)). Ảnh mô phỏng ở [spec con O3 mục 8.2](../superpowers/specs/2026-11-21-online-3-design.md) |
| Panel DEV | Menu → DEV | Đóng | — | có: Quà thử, Đánh thử màn cờ (chọn màn, đội, nút Kiểm trận cờ), Hồi thể lực, +Coin, +Gem, +Item, Thời tiết (Gọi mưa, Hết mưa, Tua +30 phút, Quay ngay + dòng trạng thái), Ngôn ngữ, Reset, Đóng |
| Hội | — | — | — | sau 31/12, nút tròn chưa dựng |
| Thông báo tin từ server | — | — | — | bỏ khỏi bản 31/12 ([ideas](ideas.md#để-sau)) |

Mỗi panel chỉ hiện loại tiền nó dùng (user chốt 2026-11-09 và 2026-11-11). Lobby hiện đủ 3 loại; bản đồ và thông tin màn hiện Thể lực (Đội hình ẩn cả thanh); Gacha (trang roll) hiện Gem; Shop hiện Thể lực, Coin, Gem; **Nhân vật hiện Coin** (nâng cấp nhân vật tốn gì đang bàn ở [ideas](ideas.md#đang-bàn)); **Nâng cấp quán hiện Coin** (mục này đã ẩn khỏi Menu quán); Nhân viên, Chất lượng, Cốt truyện, màn cốt truyện giữ chỗ, Menu, Hồ sơ không hiện; hộp che thanh nên không cần. Trong cutscene và màn lộ của Gacha thì ẩn thanh dưới và nút Thông báo.

## Hộp mạng

O1, user chốt 2026-11-13; đang làm trên nhánh `feature/online-1` (ảnh `online1-title-connecting*.png`, `online1-connect-failed*.png`). Cả ba dùng chung một hộp `OnlineBox_PH_900x420`, vẽ trên mọi màn, kể cả thanh dưới và nút Thông báo.

| Hộp | Khi nào | Nút |
|---|---|---|
| Không kết nối được | ở Tiêu đề, một bước đăng nhập lỗi | **Thử lại** (chạy lại từ bước lỗi). Chưa xong thì không vào được game |
| Mất kết nối | giữa game: lệnh server lỗi vì mạng, đẩy save lỗi quá 30 giây, hay chờ server quá 10 giây | **Thử lại**. Hộp chặn mọi chạm; quán vẫn chạy phía sau |
| Tài khoản đang dùng ở máy khác | máy khác vừa đăng nhập cùng tài khoản (máy đăng nhập sau thắng) | **Về màn Tiêu đề** (bỏ thay đổi chưa đẩy, đăng nhập lại) |
| Cần cập nhật (O2) | bản game quá cũ so với server: ở Tiêu đề khi đăng nhập, hay giữa game khi gửi lệnh bất kỳ | **không có nút**: "Bản game này đã cũ. Hãy cập nhật lên bản mới nhất để chơi tiếp." Chưa có nút mở cửa hàng |

**Màn chờ** (O2, user duyệt 2026-11-16, [spec con O2 mục 7.1](../superpowers/specs/2026-11-16-online-2-design.md)). Lệnh server do người chơi bấm (Quay ×1/×10, Vào trận, Kết quả trận, Nâng sao, Nhận, nút DEV gọi server) bật một lớp trong suốt chặn chạm toàn màn, kể cả thanh dưới và nút Thông báo, nằm dưới hộp mạng. Màn không tối đi. Sau 0,5 giây mới hiện ô vuông trắng xoay `WaitSpinner_PH_64x64` và chữ "Đang gửi…" `WaitLabel_PH_400x60` ở giữa màn; trả lời sớm hơn thì không nháy gì. Quá 10 giây hoặc lỗi mạng thì tắt lớp chờ, mở hộp Mất kết nối; Thử lại gửi lại đúng lượt đó.

## Bố cục Lobby (user duyệt ảnh mô phỏng bản 2, 2026-11-09)

Dựng ở UI hub đợt B, nút Thông báo ở đợt C. Khung 1920×1080, kích thước ghi trong tên là cỡ thật. Phòng quán lệch phải 155 px để banner không che quầy. Quán vẽ 2.5D: đồ có chiều cao và bóng; người có thân, đầu, bóng, đi thì nhún và đung đưa; bàn có đĩa khi khách ăn; khách chờ món có bóng "...", chờ trả tiền có đồng xu.

```
[Avatar] [Thể lực 80/100 + | Coin + | Gem +]                 [Báo •]
         [★ chất lượng · ≈ Coin/giây · Phục vụ]
[Banner                                                            ]  [Xây dựng]
 → Gacha]        QUÁN ĐANG CHẠY, FULL MÀN, VUỐT KÉO                [Ẩn HUD 👁]
                                                                     [Thu AFK]
                                                      (Nhiệm vụ O3) (Hộp thư O3) (Shop)
[ Quán | Nhân vật | Cốt truyện (khoá) | Màn chơi | Gacha | Menu ]
```

| Vùng | Tên object | Ghi chú |
|---|---|---|
| Avatar trên-trái | `Avatar_PH_140x140` | bấm mở Hồ sơ |
| Thanh tài nguyên | `ResourceBar_PH_1120x76` | một thanh: Thể lực x/100 (kèm "+1 sau m:ss" khi chưa đầy), Coin, Gem ở Quán (user bỏ Vật liệu khỏi Quán 2026-12-05). Thể lực, Coin, Gem có nút + mở Shop ("Sắp có") |
| Thanh chất lượng | `InfoBar` (tên cũ, 800×68, một hàng) | sao chất lượng, Coin/giây, bộ đếm. Chỉ ở Lobby; bấm mở Chất lượng |
| Thẻ thời tiết | `WeatherBadge_PH_380x68` | một hàng riêng dưới thông báo AFK, thẳng cột `InfoBar` (x 180, y 252; cột nút phải chiếm mép phải nên ở 4:3 không còn chỗ cùng hàng `InfoBar`); "Mưa · còn m:ss". Chỉ hiện khi mưa, không bấm được |
| Lớp phủ mưa | `WeatherTint_PH` | xanh lam alpha 0,28 kín khung quán, dưới mọi HUD, không chặn chạm. Chỉ hiện khi mưa |
| Nút Thông báo trên-phải | `AlertBtn_PH_110x100` | chấm đỏ khi còn thưởng chưa nhận (nhiệm vụ, quà); hộp tối đa 2 dòng |
| Banner trái | `BannerGacha_PH_360x200` | "Gacha / Quay ngay", bấm mở ô Gacha, đặt ở `(20, 340)`. Chấm trang làm khi có nhiều banner |
| Cột nút phải | `AlertBtn_PH_110x100` (Alerts), `MenuButton` (110×110, sát mép phải, từ trên xuống, mỗi nút cách đáy nút trước `ColumnGap` = 20, neo trên-phải) | **Alerts**, **Menu quán** (mở danh sách bên dưới). Dưới nữa: `InventoryButton_PH_110x110` (Kho đồ), `FormationButton_PH_110x110` (**Đội hình**). Không còn `RestaurantBar`, nút Quản lý, menu Quản lý và cờ `RestaurantBarOpen` (save cũ còn khoá thừa vẫn nạp được). Xa nút Nhiệm vụ/Thư (≤ y 490) và nút Thông báo (≥ y 960) |
| Menu quán | `RestaurantMenu` (trong `LobbyHud`): `MenuButton` (biểu tượng 3 gạch `MenuIcon_PH_44x36`, chữ "Menu" tắt nhưng còn cho test) + `MenuList_PH_300x312` (nằm trong lớp `WorldDrag` để dấu "!" sự cố nổi trên danh sách; đóng lúc đầu; bên trái cột, đỉnh ngang đỉnh nút Menu, dưới nút mắt) + `MenuBlocker` (chặn chạm ngoài) | Ba mục 300×96 cách 12: `BuildButton` (Xây dựng, vào Build), `CastButton` (Xếp nhân vật), `UpgradeButton` (Nâng cấp). Bấm lại nút Menu, bấm ngoài, hay chọn một mục thì đóng; chạm ngoài chỉ đóng, không dời camera. Ở Build thì ẩn cùng HUD |
| Kho đồ (Kattery v2, user chốt 2026-12-23) | `InventoryButton_PH_110x110` (kèm `InventoryFullDot_PH_24x24`) ở cột nút phải màn quán, **dưới nút mắt**; **không còn trong Menu quán** | `InventoryPanel` (popup, `InventoryOverlay`): năm tab Tất cả/Nguyên liệu/Nâng cấp/Mảnh/Khác (`InventoryPopup_PH_1500x860`), lưới thẻ Item, bộ đếm trần "n/50" đỏ khi đầy | Bấm ngoài hoặc nút đóng | Item vượt trần **không mất**: phần dư nằm thư "Kho đầy: thưởng còn giữ" trong **Hộp quà** (Hộp thư), nhận được khi kho còn chỗ; màn kết quả trận ghi "N vật phẩm vào Hộp quà vì kho đầy". Id Item lạ hiện tên Id + icon xám ở tab Khác. Server giữ cả danh sách nội thất đã mua; máy chỉ chép |
| Hàng nút Xây dựng | `BuildRow_PH_660x110` (gốc `Canvas`, ngoài `LobbyHud`, dưới giữa, tắt lúc đầu) | `FurnitureShopButton`, `FurnitureStorageButton`, `PlaceDoneButton` (Xong): ba ô 200×90 cách 220. Chỉ hiện lúc ở chế độ Xây dựng cùng lưới ô `BuildGrid_PH_10x10` |
| Cửa hàng, Kho nội thất | `FurnitureShopRoot`, `FurnitureStorageRoot` (hộp giữa 1200×800, dim bấm được) | Lưới thẻ 2×2: hình tạm, tên, "+N điểm · sở hữu x/5" (Kho: "×m trong kho"), giá Coin; Cửa hàng có **Mua cất kho** / **Mua và đặt**, Kho có **Đặt** (xám khi hết Coin, đủ 5 hoặc kho trống). Chân hộp: "Đã đặt: n · Trang trí x/20", Coin, Đóng. Là hộp nổi (`IHubOverlay`), đóng khi bấm ô khác của thanh dưới |
| Chế độ đặt nội thất | `PlaceController` (trong `LobbyHud`), `PlaceControls_PH`, `PlaceInfoBar_PH_800x68`, `PlaceGhost` (trong World) | Vào từ Mua và đặt / Đặt (popup đóng, món chọn sẵn) hoặc Menu quán → Xây dựng (không chọn món; user bỏ "giữ nội thất" 2026-12-05). Dời, xoay, cất món chỉ làm trong Build, chạm hay giữ món ngoài Build không làm gì. Lúc đặt không sinh sự cố mới, và đồng hồ của sự cố đang chạy đứng yên (kể cả khi có nhân viên, như panel che quán ở `HubNav`; user chấp nhận 2026-12-03), nên không bị Missed oan. Xoay không hợp lệ: món giữ nguyên, ô đỏ. Mua/Đặt tự thử xoay 90° trước khi báo hết chỗ; lưu lỗi thì hộp ở lại hiện báo lỗi. **Xong ở món (phương án B, user duyệt 2026-12-05):** chạm món để chọn thì món đó là NHÁP (chưa lưu); kéo, xoay, chạm ô khác chỉ đổi nháp (ô xanh hợp lệ / đỏ), chạm bất kỳ ô nào trong sàn (kể cả chỗ món khác) thì món đang chọn bay tới đó (~0,15 giây, không đổi chọn; chạm chính nó hoặc ngoài sàn thì không làm gì). Bốn nút nổi Xoay · Cất kho (ẩn với bàn, bếp, thu ngân; lưu ngay) · Huỷ (món về chỗ cũ, bỏ chọn) · Xong (lưu một lần, bỏ chọn; xám khi nháp đỏ) 120×90 neo trên món, lật xuống dưới món khi sát đỉnh màn (`PlaceController.FlipBelow`). Xong ở hàng nút dưới (`BuildRow_PH_660x110`) là lối thoát cuối: lưu nháp hợp lệ rồi thoát; bị chặn (xám) khi món đang đỏ. Kéo ngoài món thì dời camera. Ẩn cả HUD Lobby lẫn thanh dưới, hiện lưới ô `BuildGrid_PH_10x10` (Tilemap trong `Grid`, ô thoi 0,92 ô sàn, đè lên sàn liền). Thanh trên "Trang trí x/20 · ≈ +N nếu đặt" thay `InfoBar`; dấu "!" ẩn. Mở trang khác (hub tắt `LobbyHud`) hoặc Reset Save Data thì tự thoát |
| Hàng nút tròn | `HubRoundBtnShop_PH_110x110` | có Shop (khoá). Thêm **Nhiệm vụ** (O3) và **Hộp thư** (O3, hình phong thư, thay Hộp quà). Hội chưa dựng, Thông báo tin bỏ |
| Thanh dưới | `NavTab<Ô>_PH_320x120` × 6 trong `NavBar_PH_1920x120` | Quán · Nhân vật · Cốt truyện (khoá) · Màn chơi · Gacha · Menu |

> **Đã làm 2026-12-05 (🔨):** Xong ở món theo [spec](../superpowers/specs/2026-12-04-build-done-design.md). **Nháp 2026-12-05:** nút Menu quán thay nút Xây dựng ở cột phải, Build chỉ Cửa hàng/Kho/Xong, bỏ giữ nội thất, sàn một mặt liền ([spec](../superpowers/specs/2026-12-05-restaurant-menu-floor-design.md)).

Bỏ từ ảnh: cấp và EXP người chơi, Mana, nhân vật lớn và bong bóng thoại, 4 icon nhỏ trên-phải, Guildhouse, Story tách khỏi bản đồ, Clan và Announcement dạng cũ.

## Nút Thông báo

Có từ UI hub đợt C. Bấm thì hiện hộp thả xuống dưới nút, nền mờ che thanh dưới, bấm nền mờ thì đóng. Mỗi loại việc một dòng, theo thứ tự (user chốt 2026-11-09, đích sửa 2026-11-12, hai dòng cuối 2026-11-13):

| Dòng | Bấm thì |
|---|---|
| Sự cố đang chờ | về Lobby, kéo khung quán cho "!" ra giữa màn |
| Quán chưa có nhân vật (trạm chạy tốc độ gốc, sự cố không tự xử lý) | vào Xây dựng, mở Xếp nhân vật |
| Thể lực đầy | mở Chọn chế độ |
| Nhân vật đủ mảnh nâng sao | mở Nhân vật, chọn sẵn người đầu tiên đủ mảnh |
| Phần thưởng nhiệm vụ chưa nhận (O4) | mở Nhiệm vụ, tab Ngày nếu có thưởng, không thì Tân thủ |
| Quà chưa nhận (O4) | mở Hộp thư, chọn thư quà đầu tiên chưa nhận |

## Luật đổi theo luồng màn

- **Sự cố khi mở popup** và **chuyên cần**: user chốt 2026-11-09, ở [game-design mục Quán](game-design.md#quán).
- **Online**, Nhiệm vụ, giờ server, Gem trên server: user chốt 2026-11-13, ở [game-design](game-design.md#tiền-tệ).
- **Thể lực mua được trong Shop**: còn bàn, ngược [D-008](../decisions/decisions.md), xem [ideas](ideas.md#đang-bàn).

Luật làm UI (ảnh mô phỏng duyệt trước, tên `<Tên>_PH_<rộng>x<cao>`, trang mới kín màn) ở [unity-workflow, UI và hình tạm](../guides/unity-workflow.md#ui-và-hình-tạm).

## Ảnh còn thiếu

User thả vào `ReferenceImages/` theo tên gợi ý, agent cập nhật [ui-screens.md](../references/ui-screens.md).

| Màn | Cần ảnh gì | Tên gợi ý |
|---|---|---|
| Shop | trang shop chính: các ô gói, giá, ô xem quảng cáo nhận Gem | `shop-main.jpg` |
| Menu | popup hoặc trang menu: danh sách mục, nút đóng | `menu-popup.jpg` |
| Cài đặt | trang cài đặt: ngôn ngữ, âm thanh | `menu-settings.jpg` |
| Hồ sơ | popup hồ sơ người chơi: avatar, tên, ID, liên kết tài khoản | `profile-popup.jpg` |
| Cốt truyện | danh sách chương hoặc đoạn đã xem (đã dựng Phiên 5c theo [mô phỏng](../superpowers/specs/2026-12-10-story-hub-mockup.html), ảnh `ReferenceImages/story-hub-en.png`) | `story-list.jpg` |

## Câu còn chờ user

- Thể lực mua trong Shop bằng gì, giá, giới hạn mỗi ngày.
- Luồng lần đầu chơi (hướng dẫn) chưa bàn. Đặt tên hiện chỉ có trong Hồ sơ (bút đổi tên) (nhiệm vụ tân thủ "Đặt tên" ở O3 nhắc người chơi làm), chưa có bước đặt tên lúc mới vào game.
