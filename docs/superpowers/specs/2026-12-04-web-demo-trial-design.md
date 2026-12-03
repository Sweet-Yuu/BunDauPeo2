# Spec: build thử web (WebGL, itch.io demo)

> **Đọc khi:** làm kế hoạch [web-demo-trial](../plans/2026-12-04-web-demo-trial.md), hoặc lập kế hoạch bản demo cuối.
> **Cập nhật khi:** user đổi phạm vi web hoặc phiên 🔨 báo kết quả. Soạn bởi 🎨 Phát hành, 2026-12-04. User chưa duyệt toàn văn; các mục "user chốt" lấy từ [board.md](../../studio/board.md) mục "Bản web itch.io" và câu trả lời trong kênh này.

> **ĐIỀU KIỆN BẮT ĐẦU BUILD (user chốt 2026-12-04, qua 👑):** chỉ giao 🔨 khi game đã đủ tính năng cần thiết ban đầu, chạy được, có đủ hình ảnh, âm thanh, hiệu ứng yêu cầu (bản web là bản test để có dữ liệu trước CH Play), hoặc khi user yêu cầu build. Chưa tới lúc đó thì để nguyên, không xin khoá Unity.

## Điều kiện bắt đầu build

User chốt 2026-12-04: **chỉ build web khi game đã đủ tính năng ban đầu, chạy được, có đủ hình ảnh, âm thanh, hiệu ứng yêu cầu**, trừ khi user yêu cầu build. Spec này viết sẵn để đó; chưa giao 🔨, chưa cần khoá Unity.

## 1. Mục tiêu

Một phiên 🔨 ngắn **build thử WebGL Development**, chạy trên server UGS `development`, mở bằng trình duyệt, để **biết sớm game có chạy trên web không**. Không phải bản demo cuối, không tải lên itch.io, không đụng `production`. Kết quả: báo cáo "chạy / không chạy, hỏng ở đâu" + dung lượng + các chỗ ẩn theo `UNITY_WEBGL` đã xong.

Không đổi luật chơi, không đổi layout (không cần ảnh mô phỏng).

## 2. Đã chốt (user, 2026-12-04)

- Demo **không cập nhật**; chơi được bằng **chuột** (lăn chuột cuộn danh sách và zoom quán, kéo, giữ chuột thay giữ tay).
- **Ẩn trên web:** dòng Liên kết tài khoản (kể cả thư nhắc liên kết), nút Xoá tài khoản, nút «Đăng nhập» ở màn Tiêu đề (user chọn trong kênh này).
- **Giữ:** nút "Sắp có", đổi tên, Reset Save Data.
- Hộp "Cần cập nhật" trên web đổi chữ thành "Bản demo đã kết thúc".
- Ẩn theo **`UNITY_WEBGL` lúc biên dịch**, không theo thời gian chạy.

Ngoài danh sách trên thì **không ẩn/bỏ gì thêm**; thấy cần thì 🔨 dừng và hỏi user.

## 3. Mặc định cho bước thử (user đổi được, không cần hỏi lại trước khi thử)

| Chỗ | Mặc định | Lý do |
|---|---|---|
| Nén | **Gzip + Decompression Fallback bật** | Mục 4 |
| Kích thước canvas / mẫu trang | giữ `defaultScreenWidthWeb/HeightWeb` 960×600 và `webGLTemplate: APPLICATION:Default` | bước thử; chọn kích thước thật khi làm bản demo cuối |
| Màn khởi động | giữ nguyên (logo Unity mặc định của bản hiện tại) | không đổi layout |
| Menu build | **Không có mục menu**; chỉ điểm vào `-executeMethod`, như `AndroidBuild` (build trong Editor đang mở đổi target trước mặt user) | khớp [AndroidBuild.cs](../../../Assets/_Project/Editor/AndroidBuild.cs) |
| Thư mục ra | `../../bdp_BunDauPeo/web/` (so với project), cạnh `android/` | khớp `AndroidBuild.DefaultOutput` |
| Máy chủ | Development Build tự chọn server `development` qua [ServerChoice.cs](../../../Assets/_Project/Boot/Scripts/ServerChoice.cs) (`isDevelopmentBuild`); bản Release sẽ trỏ `production` (không chạy ở bước thử) | không thêm cờ |

## 4. Nén cho itch.io

Hiện `ProjectSettings.asset`: `webGLCompressionFormat: 0` (Brotli) và `webGLDecompressionFallback: 0`.

Dữ kiện tra được:

- Unity: nén chỉ áp dụng cho **bản Release**, Development Build không nén; máy chủ phải gửi `Content-Encoding` khớp (`gzip` hoặc `br`); Decompression Fallback nhúng bộ giải nén JavaScript để chạy khi trình duyệt không tự giải nén, đổi lại loader lớn hơn và nạp kém hiệu quả hơn. Nguồn: [Unity 6, Deploy a Web application](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/deploying), [bản 6000.0](https://docs.unity3d.com/Manual/webgl-deploying.html).
- itch.io: bài cũ của cộng đồng ghi Brotli hay hỏng vì header (nhân viên itch từng khuyên chuyển sang gzip) và itch.io từng sửa dịch vụ để chạy **gzip** của Unity 2020. Nguồn: [itch.io/post/5616693](https://itch.io/post/5616693), [itch.io/post/1986380](https://itch.io/post/1986380), [itch.io/post/7701199](https://itch.io/post/7701199). **Các bài này cũ**; hành vi hiện tại phải kiểm bằng một lần tải lên thật (bản demo cuối, mục 8), không kiểm ở bước thử.

**Chốt đề xuất: Gzip + Decompression Fallback bật.** Gzip là đường itch.io đã sửa; fallback là lưới an toàn nếu header sai (chạy được cả khi không có `Content-Encoding`). Giá phải trả: loader lớn hơn, khởi động chậm hơn một chút, và WebAssembly streaming không dùng được khi bật fallback. Bản demo cuối thử tắt fallback nếu itch.io gửi header đúng và cần giảm thời gian tải.

Cách ghi cài đặt: `PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip` và `decompressionFallback = true`, đặt trong `ProjectSetup.ApplyBuildSettings` (cùng chỗ cài đặt Android). Lưu ý **L-040**: setter của PlayerSettings có thể ghi rác; sau khi chạy phải `git diff ProjectSettings` chỉ còn đúng hai dòng (`webGLCompressionFormat: 1`, `webGLDecompressionFallback: 1`; giá trị số kiểm lại trong file, đừng đoán).

Dung lượng đo từ **bản Release** (Development không nén nên số vô nghĩa với ngưỡng ≤ 50 MB nén của [performance.md](../../studio/performance.md)); xem Task 5.

## 5. Ẩn theo `UNITY_WEBGL` (chỗ thật trong code)

Một chỗ khai cờ dùng chung, ví dụ `public static class WebDemo { public const bool IsWeb = true/false }` bằng `#if UNITY_WEBGL` đặt trong `Assets/_Project/Core/Scripts/` (🔨 chọn tên; **không** rải `#if` khắp nơi). Chỗ cần đổi:

| Cần ẩn | Class / dòng (ở `feature/restaurant-tilemap`, kiểm lại bằng Grep ở nhánh gốc) | Cách |
|---|---|---|
| Dòng Liên kết tài khoản (hồ sơ) | [ProfilePopup.cs](../../../Assets/_Project/UI/Scripts/ProfilePopup.cs) `RefreshAccount()`: `_accountText`, `_accountButton` | luôn `SetActive(false)` khi web |
| Thư nhắc liên kết | [MailRule.cs](../../../Assets/_Project/Missions/Scripts/MailRule.cs) `LinkAccountMailSource`; đăng ký ở [OnlineStartup.cs](../../../Assets/_Project/Boot/Scripts/OnlineStartup.cs) (`new LinkAccountMailSource(_account)`) | web thì không đưa nguồn này vào danh sách `IMailSource` (thư quà `GiftMailSource` giữ). `MailPage` nhánh `MailAction.LinkAccount` thành mã chết, để nguyên |
| Nút Xoá tài khoản | [MenuView.cs](../../../Assets/_Project/UI/Scripts/MenuView.cs) `_deleteAccountButton` (và `_deleteConfirmRoot`) trong `OnEnable` | `SetActive(false)` khi web; `HasAllReferences` vẫn đòi tham chiếu (prefab không đổi) |
| Nút «Đăng nhập» Tiêu đề | [TitleView.cs](../../../Assets/_Project/UI/Scripts/TitleView.cs) `_accountButton` (dòng `SetActive(!_connecting && !_entering)`) | thêm `&& !WebDemo.IsWeb` |

`AccountBoxes`, `AccountFlow`, `UgsAccountService` không đổi (không có đường tới chúng khi web). **Tiêu chí kiểm được:** trong một test EditMode, logic chọn "hiện hay ẩn" nhận `bool isWeb` làm tham số (hàm tĩnh nhỏ), kiểm cả hai giá trị; bản build web thật được kiểm bằng mắt (Task 4).

## 6. Hộp "Cần cập nhật" thành "Bản demo đã kết thúc"

Hộp dựng bởi [OnlineOverlay.cs](../../../Assets/_Project/UI/Scripts/OnlineOverlay.cs) `ShowTooOld()` với khoá `online.too_old_title`/`online.too_old_body` trong [UiText.Online.cs](../../../Assets/_Project/UI/Scripts/Text/UiText.Online.cs) (hiện "Cần cập nhật" / "Bản game này đã cũ…").

- Thêm hai khoá mới `online.demo_ended_title` / `online.demo_ended_body` **cả tiếng Việt và tiếng Anh** (D-012). Ví dụ: VI "Bản demo đã kết thúc" + "Cảm ơn bạn đã chơi thử.\nBản demo này không còn cập nhật."; EN "Demo ended" + "Thanks for playing.\nThis demo is no longer updated." (chữ cuối do user sửa được).
- `ShowTooOld()` chọn cặp khoá theo `WebDemo.IsWeb`; không nút (như hiện tại). Hai đường gọi sẵn có (`OnCommandTooOld`, `MenuView` Reset trả `ClientTooOld`) đều đi qua `ShowTooOld` nên không cần sửa thêm.
- Test: `UiTextTests` kiểm khoá mới có đủ hai ngôn ngữ; `HardcodedTextTests` phải xanh (không chuỗi Việt viết cứng trong `UI/Scripts`).

## 7. Việc build thử và kiểm trình duyệt

Module WebGL đã cài cho `6000.3.15f1` (có `PlaybackEngines/WebGLSupport`). Build bằng `unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.Build ...` (tên class do 🔨 đặt, theo mẫu `AndroidBuild`: `Problems(Config)` kiểm cấu hình, có test như `AndroidBuildTests`).

Kiểm trong trình duyệt (server tĩnh local, ví dụ `python -m http.server` trong thư mục build; Development không nén nên máy chủ nào cũng được), mở `http://localhost:<cổng>`:

| Kiểm | Tiêu chí "xong" |
|---|---|
| Đăng nhập ẩn danh UGS | Vào được màn Tiêu đề rồi Lobby; Player ID xuất hiện trong hồ sơ; không hộp "Mất kết nối" |
| Cloud Save | Đổi tên, tải lại trang (F5): tên còn nguyên |
| Cloud Code | Một lệnh server chạy được (Reset Save Data hoặc mở rương/Gacha), trạng thái `Ok`, không `NetworkError` |
| Lăn chuột cuộn danh sách | Danh sách trong Characters/Mailbox cuộn; ghi độ nhạy (nấc quá nhanh/chậm, so với Editor) — L-045 |
| Zoom quán | Lăn chuột zoom được; kéo để dịch camera; giữ chuột thay giữ tay; độ nhạy ghi lại. Mã: [RestaurantCamera.cs](../../../Assets/_Project/UI/Scripts/RestaurantCamera.cs) (đã dùng `ConvertPointerEventScrollDeltaToTicks`, `LateUpdate`) — WebGL gửi đơn vị cuộn khác Editor/Windows nên có thể lệch |
| Console | Không lỗi đỏ; ghi cảnh báo đáng chú ý |
| Ẩn đúng | Không thấy: Liên kết (hồ sơ), thư liên kết, Xoá tài khoản, «Đăng nhập» Tiêu đề. Còn thấy: "Sắp có", đổi tên, Reset Save Data; Reset chạy được |
| Sao chép ID | Nút sao chép ID ở hồ sơ ([ProfilePopup.cs](../../../Assets/_Project/UI/Scripts/ProfilePopup.cs) `CopyId`, đã đánh dấu `shortcut:` cho WebGL): ghi nhận có chép được không; không vá |

Mở trang bằng trình duyệt trong app Claude hoặc Chrome; ghi tên trình duyệt đã thử.

**Dừng:** phần UGS nào (Authentication, Cloud Save, Cloud Code) không chạy trên WebGL → 🔨 **dừng, báo user và 🧭, không tự vá** (theo [online-design 5.13](2026-11-13-online-design.md): báo trước khi làm tiếp). Cũng dừng nếu cần thêm package hoặc ẩn thêm phần ngoài mục 2.

## 8. Ngoài phạm vi (để bản demo cuối)

Tải lên itch.io và kiểm header nén thật; chọn kích thước canvas, mẫu trang, màn khởi động, ảnh bìa; `production` deploy (U5); đưa `MinProtocolVersion` lên khi demo kết thúc; kiểm hiệu năng WebGL (khung hình, bộ nhớ) trong trình duyệt; âm thanh khởi động sau cử chỉ đầu tiên của trình duyệt (autoplay); iOS/Safari.

## 9. Rủi ro

1. **Cloud Code/Auth trên WebGL** chưa thử trong dự án (spec online mục 9, rủi ro 7): thử ngay đây.
2. **`Task.Delay` và luồng:** WebGL một luồng; `CommandGate` đã đổi sang chờ theo khung hình ([CommandGate.cs](../../../Assets/_Project/Core/Scripts/CommandGate.cs)), nhưng mã `await` khác dựa vào luồng nền sẽ treo — nếu thấy treo, báo, đừng vá.
3. **Lăn chuột WebGL** báo đơn vị khác Windows; có thể phải chỉnh độ nhạy riêng cho web (đó là task sau khi user duyệt số đo).
4. **Dung lượng**: chưa biết; ngưỡng ≤ 50 MB nén.
5. **Nhánh gốc chưa merge:** PR #27 và "Vẽ lại quán" còn ở `feature/restaurant-tilemap`; xem kế hoạch mục "Trước khi bắt đầu".
