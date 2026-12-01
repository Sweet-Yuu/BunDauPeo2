# Vision

> **Đọc khi:** bắt đầu tính năng mới, cần quyết định thiết kế, không chắc việc có đúng hướng không.
> **Cập nhật khi:** user đổi ý tưởng/phạm vi. Agent **không** tự sửa file này — chỉ đề xuất.

## Một câu mô tả

BunDauPeo là game RPG gacha 2D turn-based kết hợp quản lý quán bún đậu mắm tôm, chơi trên Android màn ngang, tải miễn phí, có mua trong game và quảng cáo thưởng; cần mạng để chơi, tiến độ lưu trên server.

## Trải nghiệm cốt lõi

Người chơi điều hành một quán bún đậu gần như tự chạy: khách đến ngẫu nhiên, ăn và trả tiền; thỉnh thoảng có khách quen có câu chuyện (giúp bằng mini game, tăng độ thân thiết) và khách sự kiện (chọn cách xử lý), và người chơi chăm quán theo các mục chất lượng (user chốt 2026-12-09, [spec](../superpowers/specs/2026-12-09-restaurant-redesign-design.md)). Nhân vật quay từ gacha vừa đi chiến đấu vừa có thể vào quán cùng lúc (tối đa 5): họ tự đi lại trong quán, quán vẫn tự chạy.

Vòng lặp chính: quán kiếm Coin → chiến đấu kiếm Material và Gem → Coin và Material mua nâng cấp tăng thu nhập quán → Gem quay nhân vật mới → mạnh hơn cả ở quán lẫn ở trận.

Người vắng mặt vẫn có thu nhập AFK nhưng thấp hơn người chơi thật. Luật chi tiết ở [game-design.md](../design/game-design.md).

## Đối tượng & nền tảng

- Đối tượng: TODO(user)
- Nền tảng mục tiêu: Android trước, màn ngang. Tải miễn phí; có mua trong game và quảng cáo thưởng (user duyệt hướng này 2026-11-02, [D-007](../decisions/decisions.md)). Phải có mạng mới chơi được (user đổi hướng 2026-11-13, [D-014](../decisions/decisions.md)).

## Phong cách

- Hình ảnh: 2D, UI hub và màn hình tham khảo Princess Connect Re:Dive. Chiến đấu turn-based: bố trí theo Princess Connect, chọn chiêu theo Fate/Grand Order, kết quả trận theo Epic Seven (ảnh trong `Mota/`, mục lục ở [ui-screens.md](../references/ui-screens.md)). Hiện dùng sprite có sẵn của Unity làm placeholder. TODO(user): phong cách art cuối cùng.
- Âm thanh / tone: TODO(user)

## Trong phạm vi (MVP)

- Kho nhân vật và gacha.
- Quán tự chạy có hình, nâng cấp quán, thu nhập AFK.
- Chiến đấu turn-based theo màn chơi: mỗi nhân vật có 1 đánh thường, 1 skill, 1 ultimate. Từ Combat 2 (user duyệt 2026-12-01): thêm Nội Tại, Chọn Lõi (lên đồ trong trận), Aura theo hàng, màn đánh có 3 wave tương ứng 3 sao.
- UI hub có thanh điều hướng dưới.
- Lưu game cục bộ.
- Online, xong trong bản 31/12 (user chốt 2026-11-09): đăng nhập (ẩn danh, Google Play Games trên Android), save trên server, Gem và gacha do server giữ, Nhiệm vụ, Hộp quà, Hồ sơ online. Phạm vi và bốn đợt ở [spec Online](../superpowers/specs/2026-11-13-online-design.md) (user duyệt 2026-11-13); không có Hội, xếp hạng, PvP, Thông báo tin trong bản 31/12. Nơi phát hành (user chốt 2026-11-16): bản 31/12 là itch.io; CH Play công khai đầu T1/2027.
- Mua trong game (gói Gem, thẻ tháng, gói tân thủ, gói nhân vật khởi đầu) và quảng cáo thưởng nhận Gem. Luật và `TODO(user)` ở [game-design.md](../design/game-design.md#kiếm-tiền).
- Cấp người chơi và cấp nhân vật (trần 20 ở bản 31/12, user chốt 2026-11-21, [D-016](../decisions/decisions.md)).
- Nhân vật trùng thành mảnh để nâng sao (tối đa 5★); nâng sao tăng HP, Tấn công, Thủ (user chốt 2026-11-08, [spec Nâng sao](../superpowers/specs/2026-11-08-star-up-design.md)).

## Bản demo itch.io (user chốt 2026-12-10, [D-019](../decisions/decisions.md), [D-020](../decisions/decisions.md))

- Đăng khi đủ hình, âm thanh, nội dung theo Chỉ tiêu demo; mọi bản (web và điện thoại) đều online theo D-014 nếu online không cản trở. Bản điện thoại phát hành sau, mở rộng và cập nhật theo từng phiên bản.
- Điểm dừng: quán dừng ở cấp người chơi 20; trận mỗi chương 10 màn, cả 10 đều đánh quái (bỏ màn truyện); đánh xong mỗi màn mở 1 chapter cốt truyện, hiện popup hỏi Xem hay Huỷ. Số chương: chờ user.
- Chững ở điểm dừng: vẫn chơi, vẫn nhận Coin và vật phẩm; chỉ khoá lên cấp, nâng cấp mới, màn mới. Nhân vật gacha, khách quen, cốt truyện dừng đúng số có trong demo.
- Quán: lên cấp 15 sàn mở rộng từ 10×10 thành 10×15, phần thêm nằm bên phải.

## Ngoài phạm vi (chưa làm)

- Hệ nguyên tố, trang bị.
- Cốt truyện dài: đang dùng cốt truyện ngắn tạm; user sẽ thay hoàn toàn, khi tính năng game hoàn thiện thì hỏi user để đưa cốt truyện mới vào ([D-020](../decisions/decisions.md)).

## Tiêu chí "xong" của MVP

Chơi trọn một vòng trên máy, sau khi tắt và mở lại vẫn giữ tiến độ:

1. Quay gacha và nhận nhân vật.
2. Chọn nhân vật vào quán (tối đa 5), trang trí, quán tự kiếm Coin.
3. Xếp đội, đánh thắng một màn, nhận Material và Gem.
4. Mua nâng cấp và thấy thu nhập tăng.
5. Tắt game, mở lại, thu thập tiền AFK.
