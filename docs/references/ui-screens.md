# Ảnh tham khảo UI và màn chơi

> **Đọc khi:** thiết kế hoặc làm một màn hình, layout UI, hoặc viết spec có màn hình.
> **Cập nhật khi:** thêm, đổi tên hoặc xoá ảnh trong `ReferenceImages/`.

`ReferenceImages/` chứa ảnh chụp layout và các màn mà user muốn hướng đến, gồm Princess Connect Re:Dive, Epic Seven (`battle-result-*`, `story-*`) và Fate/Grand Order (`battle-skill-select-*`). Mở đúng ảnh của màn đang làm (`Glob "ReferenceImages/battle-*"`), không cần xem hết.

## Quy tắc

- **Thiếu ảnh thì hỏi user:** cần tham khảo một màn mà bảng dưới không có thì nói rõ cần ảnh gì. User sẽ gửi.
- **Đặt tên:** `<nhóm>-<màn>[-chi-tiết].<đuôi>`, chữ thường, tiếng Anh, nối bằng `-`. Thêm `-en` nếu chữ trong ảnh là tiếng Anh. Agent được đổi tên cho dễ tìm; đổi tên hoặc thêm ảnh thì cập nhật bảng dưới.
- **Chỉ tham khảo:** học bố cục và luồng màn hình. Không đưa ảnh vào `Assets/` hay build, không sao chép art. **Ngoại lệ (user nới riêng 2026-12-09):** các chú mèo trong `restaurant-layout-catmart-en.webp` được cắt làm hình tạm của nhân vật/khách trong quán (`Cat_<Tên>_PH_<w>x<h>`, script `tools/gen_cats.py`); bản thật do user thay sau. UI vẫn theo mục "UI và hình tạm" của [unity-workflow.md](../guides/unity-workflow.md).
- **Luật chơi không lấy từ ảnh:** ảnh có nhiều thứ game này chưa có hoặc không làm (hệ nguyên tố, trang bị, EXP người chơi, clan, nạp tiền). Phạm vi theo [vision](../vision/vision.md), luật theo [game-design](../design/game-design.md).

## Danh sách

| Nhóm | File (trong `ReferenceImages/`) | Xem gì |
|---|---|---|
| Vào game | `title-touch-to-start.jpg` | Màn tiêu đề: logo, "Touch To Start", nút menu góc trên |
| Vào game | `title-storefront-city-isometric-en.jpg` | **Kattery v2** (user gửi 2026-12-23): menu game là mặt tiền lối vào quán trong phố isometric, nhân vật mèo/thú nhỏ; chỉ lấy bố cục và góc nhìn. Bấm Start: camera thu nhỏ, mờ 2 tường trước, thấy trong quán ([spec tổng Kattery v2](../superpowers/specs/2026-12-23-kattery-v2-core-design.md)) |
| Hub | `hub-home-annotated-en.png` | **Xem trước:** màn chính có nhãn tiếng Anh cho từng vùng và 7 mục thanh điều hướng dưới |
| Hub | `hub-home.jpg` | Màn chính bản không nhãn, bố cục tương tự |
| Quest | `quest-mode-select.jpg` | Chọn chế độ: thẻ lớn "Main Quest", các chế độ phụ có khoá |
| Quest | `quest-stage-map.jpg` | Bản đồ màn: các điểm nối nhau, sao, khoá, NEXT, độ khó |
| Quest | `quest-stage-map-small-en.jpg` | Bản đồ màn, ảnh nhỏ, có chữ tiếng Anh |
| Quest | `quest-stage-info-popup.jpg` | Popup một màn: quái, vật phẩm, phần thưởng, nút vào trận |
| Quest | `quest-team-select-popup.jpg` | Popup chọn đội 5 người: lưới nhân vật, hàng đội hiện tại |
| Chiến đấu | `battle-skill-select-en.png` | **Cách chọn chiêu cần theo:** icon chiêu của từng nhân vật, nút Attack, tên và máu quái. Ảnh chỉ có 3 nhân vật, game này có 5 |
| Chiến đấu | `battle-wave.jpg` | **Bố trí 5 nhân vật cần theo:** wave, 5 chân dung có thanh máu và năng lượng, nút SET/AUTO/tốc độ. Nhân vật trong ảnh đứng đè nhau, game này thì không (xem [game-design](../design/game-design.md#chiến-đấu)) |
| Chiến đấu | `battle-wave-small.jpg` | Như trên, ảnh nhỏ, bối cảnh khác |
| Chiến đấu | `battle-boss.png` | Trận boss: thanh máu boss, tên và cấp, biểu tượng hiệu ứng |
| Chiến đấu | `battle-pause-popup.jpg` | Popup tạm dừng: tình trạng đội, cài đặt trận, tiếp tục, bỏ cuộc |
| Kết quả trận | `battle-result-clear-en.webp` | Thắng: hiệu ứng CLEAR, 3 sao, nhiệm vụ màn và phần thưởng |
| Kết quả trận | `battle-result-rewards-mvp-en.webp` | Trang thưởng: MVP, đội, vật phẩm nhận được, nút Confirm |
| Kết quả trận | `battle-result-stats-popup-en.webp` | Popup thống kê sát thương và hồi máu của từng nhân vật |
| Kết quả trận | `battle-result-failed-en.webp` | Thua: gợi ý cách mạnh hơn, nút Leave, Lobby, Try again |
| Gacha | `gacha-banner.jpg` | Màn banner: danh sách banner, nút quay 1 và 10 lượt kèm giá, số dư |
| Gacha | `gacha-reveal-character.webp` | Lúc mở từng nhân vật: artwork lớn, tên, số sao |
| Gacha | `gacha-result-10.jpg` | Kết quả 10 lượt: lưới 2 × 5, nút OK |
| Nhân vật | `character-list-en.png` | Danh sách nhân vật: thẻ artwork có sao, lọc Front/Middle/Back, sắp xếp |
| Nhân vật | `character-upgrade.png` | Nâng cấp nhân vật: nhân vật ở giữa, tab chức năng, chỉ số |
| Quán | `restaurant-layout-catmart-en.webp` | **Ảnh tham khảo chính cho màn quán và phong cách vẽ** (user gửi 2026-12-09, thay ba ảnh `restaurant-layout-garden/farm/sea-en.webp` đã xoá): sàn bình hành đáy ngang, tường sau + tường trái, khu ngoài trời bao quanh (vườn, hàng rào), nội thất vẽ 3/4 từ trên xuống, màu pastel phẳng, viền mảnh, đổ bóng nhẹ, nhân vật dễ thương. Bố cục HUD cũ (thẻ tiền trên-trái, cột nút phải): [spec Restaurant mục 5.1](../superpowers/specs/2026-11-01-restaurant-design.md#51-màn-quán-restaurantunity) |
| Quán | `restaurant-layout-catmart-shell-en.webp` | **Khung tường + sàn mới cần vẽ theo (user gửi 2026-12-09, ĐANG HOLD chờ hồi usage)**: sàn là **hình chữ nhật** nghiêng kiểu isometric (không còn hình bình hành đáy ngang; user nhận sàn bình hành khiến hình vẽ không đều), tường sau + tường trái gỗ có gờ, cổng Catmart ở tường sau. Hướng: cổng vào ở phía TRÊN, khu nấu ăn ở phía TRÁI, phía DƯỚI và PHẢI là sân sau. Thay D-017 khi user chốt; cần 🎨 đổi `GridMath` (hình chữ nhật nghiêng) trước khi vẽ lại |
| Quán | `restaurant-room-isometric-en.jpg` | **(2026-12-09, user: sàn theo ảnh `restaurant-layout-catmart-en.webp`, hình bình hành đáy ngang, không còn hình thoi; ảnh này chỉ còn tham khảo phong cách nội thất, chờ user duyệt cuối)** Phòng isometric có nhân vật đi lại. ~~Lại là mẫu cho hình thoi của sàn~~ (user chốt 2026-11-21, thay quyết định 2026-11-01 ở dòng này); vẫn lấy vườn, HUD, cột nút từ ảnh Catmart. Trong game gốc đây là Guildhouse |
| Quán · Nội thất | `restaurant-furniture-menu.jpg` | **Xem trước.** Phòng isometric có tường sau-trái và sau-phải; menu nổi lưới 3 cột (Cửa hàng, Kho, Hiệu ứng, Bộ cài sẵn, Cất tất cả, Xếp nhân vật…) mở từ nút MENU; nút chọn tầng bên trái. User chốt 2026-11-22: lấy cách mở menu nội thất và các popup dưới đây (user chốt 2026-11-21: sàn hình thoi). Không lấy tầng, BGM, Game table, quà, hiệu ứng sản xuất |
| Quán · Nội thất | `restaurant-furniture-shop.jpg` | Cửa hàng nội thất: tab loại, thẻ món (tên, hình, giá Coin), hai nút **Mua cất kho** / **Mua và đặt**; đếm "đã đặt / chỗ kho" ở góc dưới. Không lấy món giới hạn thời gian |
| Quán · Nội thất | `restaurant-furniture-storage.jpg` | Kho: thẻ món có số lượng ×N, nút **Bán** / **Đặt**, tab loại, sắp xếp, đếm "đã đặt / chỗ kho". Bán không có ở món đặc biệt |
| Quán · Nội thất | `restaurant-furniture-bulk-store.jpg` | Hộp xác nhận cất tất cả: số đã đặt, số trong kho, ô chọn loại, cảnh báo đỏ không hoàn tác |
| Quán · Nội thất | `restaurant-furniture-myset.jpg` | Bộ cài sẵn: nhiều ô lưu bố cục (xoá, đổi tên, lưu bố cục hiện tại, áp dụng). Có thể để sau |
| Quán · Nội thất | `restaurant-furniture-effects.jpg` | Danh sách nội thất có hiệu ứng (sản xuất vật phẩm theo giờ). Chỉ tham khảo bố cục danh sách; hiệu ứng của game này là điểm trang trí |
| Quán · Nội thất | `restaurant-character-placement.jpg` | Chọn nhân vật đứng trong phòng theo tầng. **Mẫu cho popup "Xếp nhân vật vào quán"** (user chốt 2026-12-04, [spec](../superpowers/specs/2026-12-04-staff-removal-alerts-list-gacha-design.md)): lưới icon + dấu tick + hàng "đang ở quán" + Cancel/Done; không lấy tab tầng |
| Hub | `hub-missions.png` | **Màn Nhiệm vụ cần theo** (user gửi 2026-11-21, Princess Connect): tab Daily/Normal, mỗi dòng có nhãn loại, mô tả, thanh Status, ô thưởng, nút Challenge; dưới có Deadline (giờ còn lại), Completion Status 0/9, nút Receive All. Nhân vật lớn bên trái không lấy. Đã nhận: nút xám, không bấm được (user nói) |
| Hub | `hub-missions-daily.jpg` | Nhiệm vụ, tab Daily (user gửi 2026-11-21): dòng Quest 0/10 nút Challenge, dòng đã đủ nút Receive sáng; dưới có Deadline (giờ còn lại) và Completion Status 0/5, nút Receive All |
| Hub | `hub-missions-normal.jpg` | Nhiệm vụ, tab Normal (tân thủ): dòng đã đủ nút Receive sáng, dòng chưa đủ nút Challenge trắng; Completion Status 2/12 |
| Hub | `hub-missions-title.jpg` | Nhiệm vụ, tab thứ ba: nhận quà **thành tựu** (user giải thích 2026-11-21). **Chưa làm**, để sau ([ideas](../design/ideas.md#để-sau)) |
| Hub | `hub-mailbox-en.png` | **Hộp thư cần theo** (game khác): danh sách thư bên trái (biểu tượng phong thư, tiêu đề cắt, người gửi, dấu ghim/ngôi sao, chấm đỏ chưa đọc), nội dung thư bên phải (tiêu đề, người gửi, ngày, nội dung, Attachments, nút Claim), dưới trái Quantity 2/500, Claim All, Delete Read. **Cũng là ảnh chuẩn cho thư quà của Online đợt 4** (user chốt 2026-11-25: không cần ảnh `hub-presents-popup.jpg`, Hộp quà nằm trong Hộp thư) |
| Quán | `restaurant-layout-target-en.png` | **Quán user muốn vẽ lại** (2026-11-21): phòng nhà gỗ hai tầng, nền tile, nhân vật chibi. Đồng thời là ảnh nút **Hộp thư** ở Lobby (góc phải dưới, hình hòm thư, nhãn Claim All). Việc vẽ lại quán: [spec](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md) |
| Nhân vật | `character-upgrade-level.jpg` | Tab Lv nâng cấp nhân vật: Lv, thanh EXP, danh sách vật phẩm EXP (trống thì báo "không có"). **Chưa làm**, cho nhiệm vụ "Nâng lv" |
| Nhân vật | `character-upgrade-skill.jpg` | Tab nâng cấp kỹ năng: dòng kỹ năng, Lv, Mana tốn, nút nâng, khoá theo Rank |
| Nhân vật | `character-upgrade-memory-piece.jpg` | Tab "tài năng": thanh mảnh 0/30, Mana tốn, nút bật. Cùng loại với nâng sao bằng mảnh |
| Nhân vật | `character-upgrade-confirm.jpg` | Hộp xác nhận nâng nhanh: **lắp sẵn trang bị đã có để nâng cùng lúc** (user giải thích 2026-11-21); chưa làm |
| Nhân vật | `character-cat-style.jpg` | **Phong cách nhân vật Kattery v2** (user gửi 2026-12-24): mèo nét đen dày, thân trắng, mắt chấm. Mọi nhân vật sau này theo phong cách này |
| Nhân vật | `character-cat-walk-01.png` … `-04.png` | **Hình thật của user**, 4 khung đi bộ của mèo đeo nơ (2800×2800, thân đang trong suốt, khung 02 và 04 giống nhau). Được đưa vào game, khác các ảnh tham khảo còn lại |
| Cốt truyện | `story-dialogue-en.webp` | Hội thoại: nhân vật lớn, khung thoại, nút Skip. Cốt truyện sẽ làm sau MVP ([vision](../vision/vision.md)) |
| Cốt truyện | `story-hub-en.png` | **Bố cục màn Cốt truyện cần theo** (user gửi 2026-12-10, Princess Connect): tiêu đề trên-trái, MỘT thẻ lớn nằm ngang ở trên, BA thẻ nhỏ cùng hàng bên dưới (ảnh nhân vật + tên + mô tả ngắn), nền mờ, thanh tab dưới. Chỉ lấy bố cục, không lấy chữ Nhật/art. Mô phỏng: [story-hub-mockup](../superpowers/specs/2026-12-10-story-hub-mockup.html) |
| Hướng dẫn | `tutorial-02-…-en.jpg` … `tutorial-10-…-en.jpg` | **Hướng dẫn người mới của Princess Connect** (cắt từ [video YouTube](https://www.youtube.com/watch?v=SJoW-dfwC2Y) bản tiếng Anh, 2026-12-26), số theo thứ tự luồng. 02, 04, 10: nhân vật dẫn đường đứng giữa, khung thoại dưới, nền tối. 03: chỉ sáng đúng ô cần bấm trong trận. 05–09: nền tối, **chỉ sáng một chỗ được bấm** kèm mũi tên vàng; nút chưa mở có ổ khoá |

User đã gửi đủ ảnh cho các màn hiện biết (2026-11-01). Các phần khác của quán (xếp nhân vật, nâng cấp, AFK) không có ảnh: agent đề xuất phương án tối ưu trong spec Restaurant, user duyệt.

HUD quán đợt 2 (thanh Lv cạnh avatar, tài nguyên icon + số, sao chất lượng, nút mắt cạnh Alerts), Kho, zoom, danh sách 4 cột, chấm đỏ và nút Gacha Total chưa có ảnh tham khảo riêng: dùng mô phỏng [2026-12-04-ui-round2-mockup.html](../superpowers/specs/2026-12-04-ui-round2-mockup.html). User thấy sai ý thì xin ảnh một lần (gợi ý tên `restaurant-hud-<nhóm>-en.jpg`), không đoán lần hai.
