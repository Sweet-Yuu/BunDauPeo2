# Spec: sửa UI sau khi test APK 88257c4 (NHÁP, chờ phiên mới)

Ngày: 2026-12-05. Nguồn: user test APK `88257c4` (Menu icon, Build gọn, sàn liền, Xong ở món) trên Xiaomi và nêu 9 điểm dưới đây.
Trạng thái: **nháp**. Chưa có ảnh mô phỏng nào được duyệt; theo luật dự án, UI phải có ảnh mô phỏng được user duyệt trước khi 🔨 làm (xem `docs/guides/unity-workflow.md`).
Ảnh tham khảo ("Mota" của user nay nằm ở `ReferenceImages/`, mục lục `docs/references/ui-screens.md`):
`restaurant-furniture-shop.jpg`, `restaurant-furniture-storage.jpg`, `restaurant-furniture-menu.jpg`, `restaurant-furniture-myset.jpg`, `restaurant-furniture-bulk-store.jpg`, `restaurant-furniture-effects.jpg`, `restaurant-character-placement.jpg`, `hub-home.jpg`, `hub-home-annotated-en.png`, `gacha-banner.jpg`.

## Cách chạy

- 🎨 Designer: đọc spec này, xem ảnh tham khảo, làm **một ảnh mô phỏng cho mỗi nhóm đổi giao diện** (A, B, C, D, E dưới đây) rồi hỏi user duyệt. Hỏi user các câu "Cần user chốt".
- 🔨 Kỹ thuật: làm tuần tự các nhóm (cùng `Restaurant.unity`, một khoá Unity), mỗi nhóm có test xanh ở 4 tỉ lệ (16:9, 16:10, 20:9, 4:3). `RebuildRestaurantScene` cần user duyệt trực tiếp trong phiên 🔨 (Editor đóng).
- Luật chung vẫn áp dụng: hình tạm chỉ dùng hình có sẵn của Unity, tên `_PH_<w>x<h>`, thay được qua Inspector, không sinh bằng code lúc chạy; không đổi hướng game.

## Nhóm A. Hình tạm không bo góc (điểm 1)

- **Vấn đề:** hình tạm vẽ bằng `UISprite` (hình dựng sẵn của Unity có góc bo), phóng to nên viền mờ và bo, nhìn xấu (đã thấy ở sàn, tường, nút, panel).
- **Hướng đề xuất:** dùng `Image` không gán sprite (hình chữ nhật vuông góc, màu phẳng) cho khối chữ nhật; chỉ dùng hình tròn/tam giác có sẵn khi thật sự cần. Rà mọi chỗ builder đang gán `UISprite`/`IsoShapes.Face` làm nền.
- **Cần user chốt:** chỉ sửa màn Quán + Build/Kho/Cửa hàng/Xếp nhân vật/Nâng cấp, hay toàn game? (Mặc định đề xuất: toàn bộ UI do builder dựng, vì cùng một nguyên nhân.)
- **Test:** không còn `Image` dạng chữ nhật dùng sprite bo góc; ảnh chụp 4 tỉ lệ để user xem.

## Nhóm B. Kho và Cửa hàng (điểm 2, 3)

- **Lỗi (điểm 2):** món đã có trong quán, khi người chơi cất ra (Cất kho) thì không xuất hiện trong Kho. Cần tìm nguyên nhân (nghi `FurnitureService`/`FurnitureLayout`/`PlayerSave`: cất kho không cộng lại số lượng vào kho, hoặc Kho chỉ liệt kê món mua mà bỏ qua món đã từng đặt). Luật dữ liệu: chỉ đi qua `PlayerSave`/`SaveService` ([D-005](../../decisions/decisions.md)). Viết test chứng minh lỗi trước, rồi sửa gốc.
- **Tab phân loại (điểm 3):** Kho và Cửa hàng đều có các tab phân loại riêng, bố cục giống `restaurant-furniture-shop.jpg`, `restaurant-furniture-storage.jpg`, `restaurant-furniture-menu.jpg`. Phân loại theo `FurnitureKind` đang có; nhãn tab song ngữ qua `UiText`.
- **Cần user chốt:** danh sách tab (đề xuất lấy theo `FurnitureKind` hiện có và xem ảnh để khớp), có tab "Tất cả" hay không, và có làm "Bộ của tôi" (`restaurant-furniture-myset.jpg`) / "Cất hàng loạt" (`restaurant-furniture-bulk-store.jpg`) / "Hiệu ứng" (`restaurant-furniture-effects.jpg`) ngay hay để sau (đề xuất: để sau).

## Nhóm C. Thanh nút của món (điểm 4)

- Các nút của món đang chọn (Xoay, Huỷ đặt, Cất kho, và Xong/Huỷ của nháp) đổi thành **icon** (hình dựng từ hình có sẵn, `_PH`, thay được qua Inspector).
- Thanh nút **tự căn chỉnh**: món nào không có nút nào đó (vd không cất kho được, không xoay được) thì thanh co lại và căn giữa, không để lỗ trống; nếu sau này thêm nút thì thanh tự giãn ra. Nút mới chỉ cần thêm vào danh sách, không sửa toạ độ tay.
- Giữ luật đã duyệt: Xong ở món theo phương án B (spec `2026-12-04-build-done-design.md`).
- **Test:** thanh có 2, 3, 4, 5 nút đều nằm gọn trong màn ở 4 tỉ lệ và nút cách đều.

## Nhóm D. Xếp nhân vật, Nâng cấp, nav, alert, banner (điểm 5, 6, 7, 8)

- **Điểm 5:** màn Xếp nhân vật và Nâng cấp đang bị thanh nav che. Cho chúng nằm trọn trên thanh nav (đưa vào nhóm `IHubFullScreen` như Mail/Missions hoặc chừa vùng an toàn). Màn Xếp nhân vật làm **giống `restaurant-character-placement.jpg` nhất có thể** (bố cục, vị trí khung nhân vật, nút). Giữ luật: tối đa 5 nhân vật (`RestaurantCast.MaxCast`), không có "nhân viên".
- **Điểm 6:** nút Alert phải **che lên** (hiện trên) các màn Mission, Mail, Shop, không bị chúng che. Gồm cả dấu "!" sự cố nổi trên Menu (đã làm) nếu cùng lớp.
- **Điểm 7:** các banner Gacha, nói đúng là banner hot/sự kiện, chuyển sang **bên phải hàng nút xếp ngang ở phía trên**. Câu này còn mơ hồ (hàng nút nào, màn nào); xem `gacha-banner.jpg` và `hub-home-annotated-en.png`.
- **Điểm 8:** thanh nav (dưới) làm **nhỏ gọn lại** giống nav của lobby trong `hub-home.jpg`. Nhớ ảnh hưởng tới `FitWidthScale`, `HubNav.NavBarCovered`, `PageFrame`, các builder trang, và 4 test tỉ lệ.
- **Cần user chốt:** điểm 7 (hàng nút nào, banner nằm ở màn nào); mức nhỏ của nav (cao bao nhiêu so với hiện tại; đề xuất đo từ `hub-home.jpg`).

## Nhóm E. Ẩn chất lượng quán (điểm 9)

- Tạm **ẩn** mọi giao diện "chất lượng quán" (thanh/ô/chữ hiển thị chất lượng, thông báo liên quan) ở màn Quán và nơi khác. **Không xoá logic** (`RestaurantService`, `RestaurantConfig`, `IncidentDirector` giữ nguyên), chỉ tắt phần hiển thị bằng một chỗ bật/tắt duy nhất (cờ trong `RestaurantConfig` hoặc object `_PH` tắt đi trong scene) để sau này bật lại.
- Các file đang nhắc chất lượng: `RestaurantHud.cs`, `RestaurantViewText.cs`, `UiText.Restaurant.cs`, `RestaurantSceneBuilder.cs`, và các test tương ứng (`RestaurantSceneTests`, `LobbyPagesTests`, `RestaurantViewTextTests`, `SmokeLoopTests`). Test cần sửa theo: ẩn thì test kiểm "không hiện", không xoá.
- **Cần user chốt:** ẩn luôn việc chất lượng ảnh hưởng thu nhập/khách hay chỉ ẩn hiển thị? (Đề xuất: chỉ ẩn hiển thị, logic giữ.)

## Thứ tự và chia phiên đề xuất

1. 🎨 làm ảnh mô phỏng nhóm A, B, C, D, E (cùng một phiên, user duyệt từng ảnh). Hỏi user các điểm "Cần user chốt".
2. 🔨 phiên 1: nhóm E (nhỏ), nhóm B phần **lỗi Kho** (điểm 2, test-first, không cần ảnh).
3. 🔨 phiên 2: nhóm A rồi nhóm C.
4. 🔨 phiên 3: nhóm B tab phân loại, nhóm D (nav nhỏ gọn đi trước, rồi Xếp nhân vật/Nâng cấp, alert, banner).
5. Mỗi phiên: 📋 commit, user "build APK" thì D build.
