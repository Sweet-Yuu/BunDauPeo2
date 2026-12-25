# Sổ ý tưởng

> **Đọc khi:** muốn biết ý tưởng nào đang bàn, để sau hay đã bỏ; trước khi đề xuất tính năng mới.
> **Cập nhật khi:** user thêm, sửa, hoãn hay bỏ một ý tưởng. Kênh 🎨 Game designer giữ file này. Ý đã chốt thành luật thì chép sang [game-design.md](game-design.md).

Mỗi ý ghi ngày và người đề xuất. Luồng màn ở [screen-flow.md](screen-flow.md).

Ý đã chốt và chuyển sang làm, nên rời sổ này: **phạm vi online**, **Nhiệm vụ** (đảo lại quyết định 2026-11-03 bỏ nhiệm vụ ngày/tuần), **Hộp quà**, **Hồ sơ online** (ID ở Online đợt 1, tài khoản Google ở đợt 3) **dòng Thông báo "phần thưởng chưa nhận"** (đợt 4) và **Nâng cấp nhân vật bằng Coin** (**Đã làm** 2026-11-21: thành cấp nhân vật, tốn thuốc EXP + Coin; xem [game-design](game-design.md#cấp-người-chơi-và-cấp-nhân-vật), [spec](../superpowers/specs/2026-11-21-character-level-design.md)). User chốt 2026-11-13 trong [spec Online](../superpowers/specs/2026-11-13-online-design.md); luật ở [game-design](game-design.md), màn ở [screen-flow](screen-flow.md).

## Đang bàn

- **Thiết kế lại quán** (user, 2026-12-09; 🎨 viết [spec nháp](../superpowers/specs/2026-12-09-restaurant-redesign-design.md), [kế hoạch](../superpowers/plans/2026-12-09-restaurant-redesign.md), [mô phỏng](../superpowers/specs/2026-12-09-restaurant-redesign-mockup.html)). Chất lượng 9 mục nhỏ, bỏ "!", khách iconic + mini game + thân thiết, khách sự kiện, nâng cấp theo cấp người chơi, sàn mở rộng. Đợi user duyệt spec và ảnh; **để sau**: Tìm điểm khác, Nối màu, cổng nguyên liệu Lv21–40, két tiền kiểu chiến thuật, art isometric thật. Đề xuất sửa `vision.md` hai chỗ (spec mục 12).

- **Menu quán, Build gọn, sàn liền** (user, 2026-12-05; 🎨 viết [spec nháp](../superpowers/specs/2026-12-05-restaurant-menu-floor-design.md)). Một nút Menu quán mở Xây dựng / Nhân viên (Xếp nhân vật) / Nâng cấp; Build chỉ Cửa hàng + Kho; bỏ "giữ nội thất"; sàn một mặt liền, lưới chỉ ở Build. `TODO(user)`: nhãn "Nhân viên" hay "Xếp nhân vật"?
- **Xong ở món và Xong ở thanh Build** (user, 2026-12-04; 🎨 viết [spec nháp](../superpowers/specs/2026-12-04-build-done-design.md)). Xong nổi cạnh món = xong món này (bỏ chọn, ở lại Xây dựng); Xong hàng dưới = chốt cuối, thoát. Hiện cả hai cùng thoát. `TODO(user)`: Xong ở món chỉ bỏ chọn (A, đề xuất) hay có nháp + Huỷ (B)?
- **Mua thể lực trong Shop** (user, 2026-11-09). Ngược luật hiện tại ([D-008](../decisions/decisions.md), [Thể lực](game-design.md#thể-lực)). `TODO(user)`: mua bằng Gem hay tiền thật, giá, giới hạn mỗi ngày.
- **Mua Coin trong Shop** (user, 2026-11-09): nút + ở Coin. `TODO(user)`: giá, có làm lệch vòng lặp "quán kiếm Coin" không.
- **Đổi giá nâng cấp quán sang chỉ Material** (user, 2026-11-11: "nâng cấp nhân vật bằng Coin, quán bằng Material"): việc cân bằng riêng, chưa làm. Phần "nâng cấp nhân vật bằng Coin" đã chuyển thành **Đã làm** (xem dòng đầu mục này): Coin là chi phí phụ của cấp nhân vật ([spec](../superpowers/specs/2026-11-21-character-level-design.md)). Giá quán hiện vẫn Coin + Material ([spec đợt B mục 11](../superpowers/specs/2026-11-11-ui-hub-b-design.md)).

## Để sau
- **Rung máy điện thoại khi trúng đòn nặng** (🎨 đề xuất, 2026-12-25): ngoài [spec game feel Trận cờ](../superpowers/specs/2026-12-25-kattery-chess-game-feel-design.md). Làm thì dùng chung nút "Rung và chớp"; web không có.
- **Cuộn/trang danh sách nhân vật khi catalog > 12** (🎨 Designer, 2026-12-04): lưới 4×3 giữ 12 ô cố định, hôm nay catalog có 6 nhân vật; làm khi số nhân vật sở hữu vượt 12.
- **Trang bị** (🎨 Nhân vật, 2026-11-21): sau 31/12. Ô trang bị trên panel nhân vật (có trong `character-upgrade.png`, đợt cấp nhân vật không lấy). Dùng quy tắc chi phí chung "chi phí chính + Coin phụ" ([spec Cấp nhân vật mục 2.4](../superpowers/specs/2026-11-21-character-level-design.md)). `TODO(user)`: nguồn trang bị, số ô, có cần server giữ không.
- **Nâng skill** (🎨 Nhân vật, 2026-11-21): sau 31/12. Chi phí chính là nguyên liệu skill, Coin là phụ (cùng quy tắc), trần có thể theo cấp nhân vật. `TODO(user)`: nguyên liệu lấy từ đâu, số bậc skill.
- **"Nâng tối đa" nhiều cấp một lần và chỗ tiêu mảnh dư ở 5★** (🎨 Nhân vật, 2026-11-21): ngoài phạm vi đợt cấp nhân vật.

- **Thành tựu** (user, 2026-11-21, ảnh `hub-missions-title.jpg`): tab thứ ba của Nhiệm vụ, nhận quà khi đạt thành tựu. Không thuộc Online đợt 3; làm sau.
- **Hệ thống cấp nhân vật và trang bị** (user, 2026-11-21, ảnh `character-upgrade-*.jpg`): nâng Lv bằng EXP, kỹ năng, nâng nhanh bằng trang bị lắp sẵn. Chưa có spec; Nhiệm vụ "Nâng lv" khoá "Sắp có" tới khi làm.
- **Google ID token riêng, Unity Player Accounts, Facebook** (🎨, user 2026-11-21): thêm cách đăng nhập khác; user chọn dùng chung một nút Google (qua Play Games) cho đợt 3. Google ID token cần plugin bên thứ ba. Sau 31/12.
- **Vẽ lại quán theo tilemap** (user, 2026-11-21, ảnh `restaurant-layout-target-en.png`): cất hình quán hiện tại vào `old`, vẽ lại theo cách tile map để dễ thay ảnh, hạn chế số hình. Ngoài luồng Online, chờ 👑 CEO chia luồng.
- **Mở khoá nhân vật người dân thân mềm theo chapter** (🎨 đề xuất, user chốt để ngoài 2026-11-26). Ngoài [spec Nhiều chương](../superpowers/specs/2026-11-26-multi-chapter-design.md). Tặng thẳng khi clear chapter cần lệnh server mới (chạm luật server/dữ liệu có giá trị); thưởng mảnh nhân vật ở màn thủ lĩnh dùng được đường thưởng có sẵn. `TODO(user)`: chọn cách khi spec Cốt truyện chốt người dân nào là nhân vật gacha.

- **Thông báo tin từ server** (🎨, user đồng ý 2026-11-09). Bỏ khỏi bản 31/12 (user chốt 2026-11-13), vẫn để sau.
- **Hội (Clan)** (🎨, user đồng ý 2026-11-09). Sau 31/12 (user chốt 2026-11-13); nút tròn chưa dựng.
- **Xếp hạng, PvP** (user, 2026-11-13): sau 31/12.
- **Chế độ khác ngoài Chương chính** (🎨, 2026-11-09; user chốt tên ô 2026-11-12): 4 ô khoá "Sắp có" ở màn Chọn chế độ là **Khó, Sự kiện, Thử thách, Đấu trường**. Chưa thiết kế luật cho ô nào. Đấu trường giữ khoá tới khi làm xếp hạng/PvP (sau 31/12).
- **Nạp tiền và quảng cáo thưởng** (user chốt 2026-11-13): sau 31/12, bản 31/12 không có tiền thật ([game-design](game-design.md#kiếm-tiền)). Hai ý "mua thể lực / mua Coin trong Shop" ở trên đi cùng việc này.
- **Banner sự kiện và gói mua** ở bên trái Lobby (🎨, 2026-11-09). Chỗ banner đã giữ, banner đầu trỏ Gacha.
- **Nút góc màn Tiêu đề**: ngôn ngữ, xoá cache, hỗ trợ (🎨, user đồng ý 2026-11-09).
- **Bước đặt tên lúc mới vào game** (🎨, 2026-11-12): hiện chỉ sửa tên trong Hồ sơ (nhiệm vụ tân thủ "Đặt tên" ở Online đợt 3 nhắc người chơi). Bàn cùng luồng hướng dẫn lần đầu chơi.
- **Nội thất mở rộng** (🎨, user duyệt phạm vi 2026-11-23): bán nội thất, Bộ cài sẵn (có ở mức đầy đủ của [spec](../superpowers/specs/2026-11-23-restaurant-tilemap-furniture-design.md)), nhiều tầng, nội thất treo tường, thêm nhiều món, tab loại ở Cửa hàng, khách tìm đường quanh nội thất. Bản 31/12 chỉ có chậu cây và kệ.

## Bỏ

- **Guildhouse** (🎨, user đồng ý 2026-11-09): Quán đã là Lobby.
- **Cấp và EXP người chơi** trên thanh trên (🎨, user đồng ý 2026-11-09): game không có cấp người chơi.
- **Nhân vật lớn và bong bóng thoại ở Lobby** (🎨, 2026-11-09, suy ra từ việc user chọn Quán là nền Lobby): chỗ đó là quán.
- **Nội thất có hiệu ứng sản xuất vật phẩm theo giờ** (🎨, 2026-11-22, từ ảnh `restaurant-furniture-effects.jpg`): game này dùng điểm trang trí cho Chất lượng quán, không có sản xuất vật phẩm. Bỏ để không trùng AFK.
- **Xếp nhân vật đứng trong phòng theo tầng** (🎨, 2026-11-22, từ ảnh `restaurant-character-placement.jpg`): nhân vật đứng theo vai ở màn Nhân viên cũ. Bỏ; thay bằng popup Xếp nhân vật (2026-12-04).
