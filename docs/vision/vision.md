# Vision

> **Đọc khi:** bắt đầu tính năng mới, cần quyết định thiết kế, không chắc việc có đúng hướng không.
> **Cập nhật khi:** user đổi ý tưởng/phạm vi. Agent **không** tự sửa file này — chỉ đề xuất.

> **Đổi hướng 2026-12-23 (user duyệt, [D-024](../decisions/decisions.md), [spec tổng Kattery v2](../superpowers/specs/2026-12-23-kattery-v2-core-design.md)):** game đổi tên BunDauPeo → **Kattery** và tái thiết lõi Quán + Trận. Luật cũ trong [game-design.md](../design/game-design.md) mâu thuẫn spec tổng thì spec tổng thắng, tới khi các spec chi tiết viết lại game-design.

## Một câu mô tả

Kattery (*Kat* = cat/kitten + *-tery* của eatery) là game 2D quản lý quán ăn của mèo, kết hợp trận cờ chiến thuật theo lượt và gacha nhân vật, xoay quanh drama và trend của khách; chơi trên Android màn ngang và web, tải miễn phí, có mua trong game và quảng cáo thưởng; cần mạng, mọi tài nguyên do server giữ.

## Trải nghiệm cốt lõi

Vòng tròn (user chốt 2026-12-23): **quán sinh Coin → Coin nâng nhân vật → nhân vật đánh Trận cờ → lên cấp người chơi → mở khoá và nâng công trình → quán phục vụ nhiều khách hơn → nhiều Coin hơn.** Quán và Trận cần nhau: nhân vật lên cấp bằng lọ EXP từ Trận và Coin của quán; công trình chỉ mở và nâng được nhờ cấp người chơi (EXP từ Trận) và bản thiết kế từ ải boss.

Trong quán: công trình farm đặt tự do trên sân sản xuất nguyên liệu theo giờ thật → Inventory → Bếp nấu món hot trong ngày (tối đa 3 món) → Quầy order → khách (chỉ đến khi người chơi đang ở quán) trả Coin. Khách quen đưa đơn drama và đơn chiến đấu. Không còn AFK.

Trong trận: bàn cờ 6×6, mỗi nhân vật mang một class cờ, 3 Kĩ năng + 1 Ulti; ăn quân thì camera zoom vào 2 quân, mỗi bên tự đánh 1 đòn. Có nút Auto, AI đánh hộ (user đổi 2026-12-24, sau chơi thử 1; trước đó là không có AUTO); ải đã qua quét bằng vé. Trận cho nguyên liệu hiếm, bản thiết kế công trình và nguyên liệu thăng cấp (ải boss).

Chỉ Coin và Gem là tiền tệ; mọi vật phẩm khác là Item trong một Inventory. Luật chi tiết ở [spec tổng](../superpowers/specs/2026-12-23-kattery-v2-core-design.md) và các spec chi tiết.

## Đối tượng & nền tảng

- Đối tượng: TODO(user)
- Nền tảng: Android màn ngang trước, và web. Tải miễn phí; có mua trong game và quảng cáo thưởng ([D-007](../decisions/decisions.md)). Phải có mạng mới chơi được ([D-014](../decisions/decisions.md)). **Server giữ toàn bộ tài nguyên**: Coin, Gem, Inventory, thể lực, cấp, công trình ([D-024](../decisions/decisions.md)).

## Phong cách

- Chủ đề: mèo, drama, trend, quán ăn.
- Hình ảnh: 2D. Menu game là mặt tiền lối vào quán trong phố isometric (`ReferenceImages/title-storefront-city-isometric-en.jpg`); bấm Start, camera thu nhỏ và làm mờ 2 tường trước để thấy trong quán. Quán isometric hình thoi 16×16 cố định giữa sân 48×48 (`ReferenceImages/restaurant-layout-target-en.png`). UI hub tham khảo Princess Connect Re:Dive (mục lục ảnh ở [ui-screens.md](../references/ui-screens.md)). Hiện dùng sprite có sẵn của Unity làm placeholder. TODO(user): phong cách art cuối cùng.
- Âm thanh / tone: TODO(user)

## Trong phạm vi (bản đầu Kattery)

Phạm vi bản đầu khoanh ở [spec tổng mục 7.1](../superpowers/specs/2026-12-23-kattery-v2-core-design.md); tóm tắt:

- Item + Inventory trên server (làm đầu tiên).
- Quán + farm: công trình farm, Bếp, thực đơn 3 món hot/ngày, quầy, khách, khách quen (đơn drama, đơn chiến đấu), nội thất trang trí, thời tiết chỉ hình ảnh, ngày đêm theo giờ Việt Nam. Xây/nâng công trình theo cấp người chơi + bản thiết kế + thời gian; tăng tốc bằng Gem hoặc quảng cáo.
- Trận cờ 6×6: xếp quân trong 2 hàng đầu, 3 Kĩ năng + 1 Ulti, ăn quân zoom, quét bằng vé; 1 chương 10 ải, ải 10 là boss.
- Kho nhân vật và gacha; nâng sao (tối đa 5★); cấp nhân vật tốn lọ EXP (ba cỡ) và Coin, trần 20/30/40/50…, vượt trần bằng nguyên liệu thăng cấp (bản demo tới 40).
- Cấp người chơi: EXP từ Trận, mở khoá công trình.
- Shop gộp (shop build + shop nạp chính).
- Online đã có giữ lại: đăng nhập (ẩn danh, Google Play Games trên Android), Nhiệm vụ, Hộp quà, Hồ sơ ([spec Online](../superpowers/specs/2026-11-13-online-design.md)).
- Mua trong game (gói Gem, thẻ tháng, gói tân thủ, gói nhân vật khởi đầu) và quảng cáo thưởng: làm sau; luật ở [game-design.md](../design/game-design.md#kiếm-tiền).
- Đổi tên hiển thị + mã gói Android sang Kattery trước khi lên CH Play công khai; giữ namespace, server, repo.

## Bản demo itch.io

Kế hoạch demo cũ ([D-019](../decisions/decisions.md), [D-020](../decisions/decisions.md): điểm dừng cấp 20, 2 chương × 10 màn, quán mở rộng) **xét lại sau khi có Kattery v2**.

## Ngoài phạm vi (chưa làm)

- AFK; mở rộng quán quá 8×8.
- Mini game khách quen (tạm bỏ); khách iconic/sự kiện (chốt ở spec Quán).
- Cốt truyện mới của user (2026-12-26): Cát, thành phố mèo Thread City chia theo quận; phần mở đầu có trong demo. Bản Péo và Đại Hội Đấu Bếp vẫn lỗi thời.
- Hệ nguyên tố, trang bị.

## Tiêu chí "xong" của bản đầu

Chơi trọn một vòng trên máy, sau khi tắt và mở lại vẫn giữ tiến độ:

1. Quay gacha và nhận nhân vật.
2. Thu farm, nấu 1 món hot, bán cho khách lấy Coin.
3. Đặt đội lên bàn cờ, thắng 1 ải, nhận nguyên liệu hiếm.
4. Xây hoặc nâng 1 công trình.
5. Tắt game, mở lại: farm đã chạy theo giờ, tài nguyên còn nguyên (server giữ).
