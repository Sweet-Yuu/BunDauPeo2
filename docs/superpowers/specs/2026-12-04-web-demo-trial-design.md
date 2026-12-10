# Spec: bản web test (WebGL, offline, itch.io)

> **Đọc khi:** làm kế hoạch [web-demo-trial](../plans/2026-12-04-web-demo-trial.md), hoặc lập kế hoạch bản demo công khai.
> **Cập nhật khi:** user đổi phạm vi web hoặc phiên 🔨 báo kết quả. Soạn bởi 🎨 Phát hành; viết lại **2026-12-10** theo [D-018](../../decisions/decisions.md) (bản web chạy offline) và mục "Bản web test" trong [board.md](../../studio/board.md). **User chưa duyệt bản này** (cần duyệt cả mục 3 "Chỉ tiêu demo"). Đã cập nhật theo `origin/feature/restaurant-tilemap` db12129.

## 1. Mục tiêu

User chốt 2026-12-10: test trên **web (itch.io) thay APK**; bản web chạy **offline bằng `LocalGameServer`**, không đăng nhập, không UGS (D-018, ngoại lệ của D-014 chỉ cho web). Chỉ khi bản web đạt chỉ tiêu demo (mục 3) và user chơi thử duyệt mới chuyển dần sang online.

Bước này: 🔨 build **WebGL** (Development để kiểm, Release để đo dung lượng), mở bằng trình duyệt, kiểm các mục ở mục 7, báo "chạy / không chạy, hỏng ở đâu". Bản test dùng hình `_PH`, chưa có âm thanh. **Không** deploy server, không đụng `production`, không đăng công khai (nếu tải lên itch.io thì để **riêng tư**). Không đổi luật chơi, không đổi layout (không cần ảnh mô phỏng).

## 2. Đã chốt (user)

- 2026-12-04: **chơi được bằng chuột** (lăn chuột cuộn danh sách và zoom quán, kéo, giữ chuột thay giữ tay). **Ẩn trên web:** dòng Liên kết tài khoản (kể cả thư nhắc liên kết), nút Xoá tài khoản, nút «Đăng nhập» ở Tiêu đề. **Giữ:** nút "Sắp có", đổi tên, Reset Save Data. Hộp "Cần cập nhật" trên web đổi chữ thành "Bản demo đã kết thúc". Ẩn bằng **`UNITY_WEBGL` lúc biên dịch**.
- 2026-12-10: bản web **offline** (D-018); user **đã yêu cầu build bản test**, nên luật 2026-12-04 "chỉ build khi đủ tính năng" **không còn áp dụng** cho bản này. Khung hình **16:9 cố định**.
- Nén: Gzip + Decompression Fallback (đề xuất 2026-12-04, mục 5).

Ngoài danh sách trên **không ẩn/bỏ thêm gì**; thấy cần thì 🔨 dừng và hỏi user.

## 3. Chỉ tiêu demo (nháp 👑 ở board, chờ user duyệt)

Bản web được coi là **đạt** khi cả sáu nhóm sau xanh (user duyệt danh sách này cùng spec; phiên 🔨 hiện tại chỉ **đo và ghi**, không ép đạt):

| # | Nhóm | Tiêu chí đo được |
|---|---|---|
| 1 | Chạy được | Chrome và Edge trên PC: vào Tiêu đề → Lobby, **không lỗi đỏ** trong console suốt kịch bản mục 7 |
| 2 | Dung lượng | Bản Release **≤ 50 MB nén** (tổng các file `.gz` trong build; ngưỡng ở [performance.md](../../studio/performance.md)) |
| 3 | Khung hình | **≥ 30 fps** ổn định (Lobby/quán đứng yên và trong trận), trong Chrome trên máy PC của user |
| 4 | Chuột | Vòng chính chơi được chỉ bằng chuột (mục 7) |
| 5 | Quán đủ | 9 mục chất lượng, nâng cấp, sàn/sân theo cấp, khách quen + thân thiết + sự kiện, 3 mini game, Cốt truyện |
| 6 | Chiến đấu + còn lại | Chương/màn, đội, tự động, nâng sao, cấp; nhiệm vụ, hộp thư, quà, Reset Save Data; ẩn đúng mục tài khoản |

Nhóm 5 và 6 là tính năng trong game; bước test này chỉ **ghi dòng nào mở được/không mở được** trên web, không sửa. Hộp quà chạy offline: `LocalGameServer` đọc quà từ `gifts.json` cạnh save (`GameBootstrap`); web không có file đó nên **không có quà từ server**, ghi như hạn chế đã biết.

## 4. Mặc định cho bản test (user đổi được)

| Chỗ | Mặc định | Lý do |
|---|---|---|
| Máy chủ | WebGL dùng `LocalGameServer` (mục 6) | D-018 |
| Khung hình | **16:9 cố định: 1280×720** (`defaultScreenWidthWeb/HeightWeb`, hiện 960×600 là 16:10), mẫu trang `APPLICATION:Default`; `CanvasScaler` đang tham chiếu 1920×1080 nên không đổi UI | luật chỉ kiểm 16:9; mẫu riêng co theo cửa sổ để dành cho bản công khai |
| Màn khởi động | giữ nguyên | không đổi layout |
| Menu build | **không có mục menu**; chỉ điểm vào `-executeMethod` như [AndroidBuild.cs](../../../Assets/_Project/Editor/AndroidBuild.cs) | build trong Editor đang mở đổi target trước mặt user |
| Thư mục ra | `../../bdp_BunDauPeo/web/` (so với project), cạnh `android/` | khớp `AndroidBuild.DefaultOutput` |

## 5. Nén cho itch.io

Hiện `ProjectSettings.asset`: `webGLCompressionFormat: 0` (Brotli), `webGLDecompressionFallback: 0`.

- Unity: nén chỉ áp dụng cho **bản Release**, Development Build không nén; máy chủ phải gửi `Content-Encoding` khớp (`gzip` hoặc `br`); Decompression Fallback nhúng bộ giải nén JavaScript chạy khi trình duyệt không tự giải nén, đổi lại loader lớn hơn. Nguồn: [Unity 6, Deploy a Web application](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/deploying), [bản 6000.0](https://docs.unity3d.com/Manual/webgl-deploying.html).
- itch.io: bài cộng đồng ghi Brotli hay hỏng vì header (nhân viên itch từng khuyên dùng gzip) và itch.io từng sửa dịch vụ cho **gzip** của Unity 2020. Nguồn: [itch.io/post/5616693](https://itch.io/post/5616693), [itch.io/post/1986380](https://itch.io/post/1986380), [itch.io/post/7701199](https://itch.io/post/7701199). Các bài này cũ: hành vi hiện tại phải kiểm bằng **một lần tải lên thật** (riêng tư), việc này nằm ngoài phiên build thử (mục 8).

**Chốt đề xuất: Gzip + Decompression Fallback bật** (chạy được cả khi header sai; giá phải trả: loader lớn hơn, WebAssembly streaming không dùng được). Ghi trong `ProjectSetup.ApplyBuildSettings` ([ProjectSetup.cs](../../../Assets/_Project/Editor/ProjectSetup.cs), cùng chỗ cài đặt Android): `PlayerSettings.WebGL.compressionFormat = Gzip`, `decompressionFallback = true`, và kích thước web 1280×720. **L-040:** setter của PlayerSettings có thể ghi rác; sau khi chạy `git diff ProjectSettings` chỉ được đổi đúng các dòng định đổi (`webGLCompressionFormat`, `webGLDecompressionFallback`, `defaultScreenWidthWeb`, `defaultScreenHeightWeb`; kiểm giá trị số trong file, đừng đoán).

## 6. Máy chủ offline và ẩn theo `UNITY_WEBGL` (chỗ thật trong code)

Một cờ dùng chung, ví dụ `public static class WebDemo { public const bool IsWeb = true/false }` bằng `#if UNITY_WEBGL` trong `Assets/_Project/Core/Scripts/` (🔨 chọn tên; không rải `#if` khắp nơi). Chỗ cần đổi:

| Việc | Class / chỗ (kiểm bằng Grep ở nhánh gốc) | Cách |
|---|---|---|
| Máy chủ = Local trên web | [ServerChoice.cs](../../../Assets/_Project/Boot/Scripts/ServerChoice.cs) `Create(isEditor, useUgsInEditor, isDevelopmentBuild)`; gọi ở [GameBootstrap.cs](../../../Assets/_Project/Boot/Scripts/GameBootstrap.cs) | thêm tham số `isWeb` (mặc định `WebDemo.IsWeb`) và trả `null` khi web, để `GameBootstrap` dựng `LocalGameServer` như Editor Local (nó nạp bản đệm vào server, `Seed`). Cập nhật comment đầu file ("bản build luôn dùng UGS") và `ServerChoiceTests` (thêm ca web, cả hai giá trị) |
| Dòng Liên kết tài khoản (hồ sơ) | [ProfilePopup.cs](../../../Assets/_Project/UI/Scripts/ProfilePopup.cs) `RefreshAccount()`: `_accountText`, `_accountButton` | luôn `SetActive(false)` khi web (offline vẫn có `LocalAccountService` nên không tự ẩn) |
| Thư nhắc liên kết | [MailRule.cs](../../../Assets/_Project/Missions/Scripts/MailRule.cs) `LinkAccountMailSource`; đăng ký ở [OnlineStartup.cs](../../../Assets/_Project/Boot/Scripts/OnlineStartup.cs) (`new LinkAccountMailSource(_account)` trong danh sách `IMailSource`) | web thì không đưa nguồn này vào (thư quà `GiftMailSource` giữ). Nhánh `MailAction.LinkAccount` của `MailPage` thành mã chết, để nguyên |
| Nút Xoá tài khoản | [MenuView.cs](../../../Assets/_Project/UI/Scripts/MenuView.cs) `_deleteAccountButton` (và `_deleteConfirmRoot`) trong `OnEnable` | `SetActive(false)` khi web; `HasAllReferences` vẫn đòi tham chiếu (prefab không đổi) |
| Nút «Đăng nhập» Tiêu đề | [TitleView.cs](../../../Assets/_Project/UI/Scripts/TitleView.cs) `_accountButton` (dòng `SetActive(!_connecting && !_entering)`) | thêm `&& !WebDemo.IsWeb` |

`AccountBoxes`, `AccountFlow`, `UgsAccountService`, `UgsGameServer` không đổi (không có đường tới chúng khi web; mã Unity Services vẫn biên dịch vào build WebGL, ghi lại ảnh hưởng đến dung lượng ở mục 7). **Tiêu chí kiểm được:** logic chọn "hiện hay ẩn" và "Local hay UGS" nhận `bool isWeb` làm tham số, test EditMode kiểm cả hai giá trị; bản build web thật kiểm bằng mắt.

### Hộp "Bản demo đã kết thúc" (chuẩn bị cho bước online)

Khi **offline** `LocalGameServer` không trả `ClientTooOld` (kiểm `LocalGameServer.cs`: `ProtocolVersion < MinProtocolVersion` chỉ xảy ra khi test đổi số), nên hộp **không bao giờ hiện** trong bản test này. Vẫn làm sẵn, để bước online dùng:

- Hai khoá mới `online.demo_ended_title` / `online.demo_ended_body` ở [UiText.Online.cs](../../../Assets/_Project/UI/Scripts/Text/UiText.Online.cs), **VI và EN** (D-012). Ví dụ VI "Bản demo đã kết thúc" + "Cảm ơn bạn đã chơi thử.\nBản demo này không còn cập nhật."; EN "Demo ended" + "Thanks for playing.\nThis demo is no longer updated." (chữ do user sửa được).
- [OnlineOverlay.cs](../../../Assets/_Project/UI/Scripts/OnlineOverlay.cs) `ShowTooOld()` chọn cặp khoá theo `WebDemo.IsWeb`; không nút (như hiện tại). Các đường gọi (`OnCommandTooOld`, `MenuView` Reset, `TitleView`) đều qua `ShowTooOld` nên không cần sửa.
- Test: `UiTextTests` kiểm khoá mới có đủ hai ngôn ngữ; `HardcodedTextTests` xanh. Kiểm bằng mắt hộp này **không làm được** trên bản offline; ghi "chưa kiểm hiển thị" trong báo cáo.

## 7. Build và kiểm trong trình duyệt

Module WebGL đã cài cho `6000.3.15f1` (có `PlaybackEngines/WebGLSupport`). Script theo mẫu `AndroidBuild`: `Problems(Config)` kiểm cấu hình (scene đầu là Boot, scene trong `Assets/_Project/Scenes/`, nén Gzip, fallback bật, 16:9), `Build()` Development và `BuildRelease()`, mã thoát và dòng `OK` + dung lượng; test `WebGLBuildTests` kiểu `AndroidBuildTests`.

Chạy server tĩnh local (Development không nén nên máy chủ nào cũng được, ví dụ `python -m http.server`), mở `http://localhost:<cổng>` bằng Chrome (và Edge nếu có).

| Kiểm | Tiêu chí "xong" |
|---|---|
| Vào game offline | Từ Tiêu đề chạm vào Lobby, **không** hộp "Mất kết nối"/đăng nhập; không yêu cầu mạng sau khi trang tải xong (tắt mạng rồi chơi tiếp vẫn được) |
| Save qua F5 | Làm vài việc (đổi tên, mua nâng cấp, chọn đội), F5: tiến độ còn nguyên |
| Save qua đóng tab | Đóng tab **ngay** sau thao tác rồi mở lại: ghi nhận còn/mất (IndexedDB của trình duyệt ghi bất đồng bộ, nguy cơ mất lần ghi cuối); không vá, báo |
| Reset Save Data | Nút Reset (hỏi xác nhận) xoá **toàn bộ** (D-005); sau đó F5 và đóng/mở tab vẫn là game mới, không dữ liệu cũ quay lại (cả bản đệm trong IndexedDB và `PlayerPrefs`) |
| AFK sau khi tab ở nền | Để quán chạy, chuyển sang tab khác 2 phút rồi quay lại: Coin AFK/quán cộng theo đồng hồ (so với `OnApplicationPause`/`OnAppResume` của `GameBootstrap`), không mất tiến độ, không lỗi |
| Lăn chuột cuộn danh sách | Danh sách Characters/Hộp thư cuộn; ghi độ nhạy (nấc lăn → dịch bao nhiêu hàng) so với Editor (L-045) |
| Zoom/kéo/giữ chuột trong quán | Lăn chuột zoom; kéo dịch camera; giữ chuột thay giữ tay. Mã: [RestaurantCamera.cs](../../../Assets/_Project/UI/Scripts/RestaurantCamera.cs) (`ConvertPointerEventScrollDeltaToTicks`, `LateUpdate`); WebGL báo đơn vị cuộn khác Windows nên có thể lệch, ghi con số quan sát |
| Chuột ở các màn khác | Chạm/bấm/kéo được ở Gacha, Characters, Trận, Cốt truyện (không bắt buộc nhấn giữ bằng cảm ứng) |
| Ẩn đúng | Không thấy: Liên kết (hồ sơ), thư liên kết, Xoá tài khoản, «Đăng nhập» Tiêu đề. Còn thấy: "Sắp có", đổi tên, Reset Save Data |
| Console | Không lỗi đỏ; ghi cảnh báo đáng chú ý |
| Sao chép ID | `ProfilePopup.CopyId` (đã đánh dấu `shortcut:` cho WebGL): ghi nhận chép được hay không; không vá |

**Hiệu năng trong trình duyệt** (chỉ tiêu 3 và ngưỡng ở performance.md): đo **khung hình** bằng bộ đếm `requestAnimationFrame` chạy trong console (hoặc tab Performance của Chrome DevTools) ở Lobby/quán đứng yên 30 s, trận AUTO 30 s, Gacha reveal; ghi trung bình và khung dài nhất. **Batch:** quán đã đo khoảng **797 batch** trong Editor (vượt ngưỡng ≤ 100 của performance.md); trình duyệt không đọc được batch, nên ghi lại số Editor, so với fps đo được, và để 🧭 quyết có tối ưu quán trước bản công khai hay không (gom mesh sàn D-017, atlas). Không tự tối ưu trong phiên này.

**Dừng:** nếu WebGL không khởi động hoặc crash do mã Unity Services/Authentication kéo theo (không mong đợi vì không gọi), hoặc cần thêm package, hoặc cần ẩn thêm phần ngoài mục 2: 🔨 dừng, ghi lỗi nguyên văn, báo user và 🧭, không tự vá.

## 8. Ngoài phạm vi

Chuyển online (UGS `development` rồi `production`, merge PR #27, Combat 2-S); tải lên itch.io và kiểm header nén thật; mẫu trang **co theo cửa sổ** và ảnh bìa (mẫu trang tối thiểu `Assets/WebGLTemplates/BunDauPeoWeb` đã thêm 2026-12-10, user duyệt, chỉ để bật `autoSyncPersistentDataPath` nên save còn sau F5, xem L-067); âm thanh (autoplay sau cử chỉ đầu tiên); tối ưu batch; iOS/Safari; khoá `MinProtocolVersion` cho bản demo.

## 9. Rủi ro

1. **Save mất khi xoá dữ liệu trang** hoặc đóng tab đúng lúc ghi (D-018 đã chấp nhận cho bản test; mục 7 đo mức độ).
2. **Sửa save và đồng hồ máy** được (D-018 chấp nhận); thời gian quán/AFK theo đồng hồ trình duyệt.
3. **`Task.Delay`/luồng nền** không chạy trên WebGL một luồng; `CommandGate` đã chờ theo khung hình. Mã `await` khác dựa vào luồng nền sẽ treo: nếu treo, báo, đừng vá.
4. **Lăn chuột WebGL** đơn vị khác Windows: có thể cần chỉnh độ nhạy riêng cho web (task sau khi user duyệt số đo).
5. **Dung lượng** chưa biết (nhiều `Resources`/asset `_PH`, mã Unity Services vẫn nằm trong build); ngưỡng ≤ 50 MB nén.
6. **Hiệu năng quán** (~797 batch) có thể làm fps web < 30; kết quả của phiên này quyết định tối ưu.
