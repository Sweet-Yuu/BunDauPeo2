# Spec con: Online, đăng nhập itch.io tuỳ chọn trên bản web (D-021)

> Quyết định gốc: [D-021](../../decisions/decisions.md) (user chốt 2026-12-11). Nền: [online-3-design](2026-11-21-online-3-design.md) mục 8.3 (khung tài khoản), [D-014](../../decisions/decisions.md), [D-020](../../decisions/decisions.md), [demo-deploy](../../release/demo-deploy.md). Ảnh mô phỏng: [web-itch-login-mockup](2026-12-11-web-itch-login-mockup.html). Kế hoạch: [web-itch-login](../plans/2026-12-11-web-itch-login.md).
> "Đợt 3 mục x" là mục của spec con đợt 3. **Trạng thái: user đã duyệt 2026-12-11** (mục 11 ghi các điều đã chốt).

## 1. Mục tiêu

Bản web (itch.io, UGS môi trường `demo`) giữ nguyên "bấm Play là vào chơi" (ẩn danh). Người chơi **tuỳ chọn** bấm **Đăng nhập itch.io** để tiến độ gắn với tài khoản itch.io của họ, giữ khi đổi máy/trình duyệt/xoá dữ liệu trình duyệt. Không đăng nhập thì chơi ẩn danh, không cam kết lưu. Bản web **không còn** liên kết tên + mật khẩu; bản điện thoại **không đổi**.

Thành công khi:
1. Web: mở game, bấm Play, chơi được mà không phải đăng nhập gì (đã đúng từ `b25d175`, không được làm hỏng).
2. Web: ẩn danh có tiến độ → Đăng nhập itch.io lần đầu → tiến độ **giữ nguyên**, giờ thuộc tài khoản itch.io.
3. Máy/trình duyệt khác: Đăng nhập itch.io → thấy đúng tiến độ đó.
4. Server xác minh danh tính itch.io (không tin máy); mã/token itch.io không bao giờ nằm trong save, log hay repo.
5. Điện thoại: không đổi hành vi (Google/tên + mật khẩu, `ProtocolVersion` 3/3).

**Ngoài phạm vi:** đăng nhập itch.io trên Android; gộp hai tiến độ; gỡ liên kết riêng (chỉ có Đăng xuất / Xoá tài khoản); chạy trong itch.io app (app tự cấp API key, không cần OAuth, để sau); mua bán qua itch.io.

## 2. Phương án đã xét và đề xuất

| | Làm gì | Đánh giá |
|---|---|---|
| **A (đề xuất)** | OAuth itch.io (code + PKCE) → Cloud Code xác minh → **UGS Custom ID** gắn itch user id vào chính người chơi UGS | Người chơi UGS giữ nguyên ID (Cloud Save, `state`, session không đổi); đổi máy = đăng nhập vào đúng người chơi đó. Cần service account + Secret Manager (mục 4). |
| B | Lưu bảng `itchUserId → playerId` trong Cloud Save, đăng nhập trên máy mới = **sao chép** dữ liệu sang người chơi ẩn danh mới | Không cần service account. Nhưng mỗi máy là một người chơi UGS khác, hai bản dữ liệu song song, phải chọn bản "chính" mỗi lần, xoá tài khoản phải dọn nhiều người chơi, dễ mất/đè dữ liệu. **Không đề xuất.** |
| C | Dùng nhà cung cấp OpenID Connect của UGS | itch.io không cấp ID token OIDC (tài liệu OAuth của itch.io chỉ có access token API key); **không khả thi**. |

UGS **không có** nhà cung cấp itch.io sẵn (đúng như D-021). Custom ID là đường chính thức cho "hệ danh tính của riêng mình" ([Custom ID sign-in](https://docs.unity.com/en-us/authentication/platform-signin/custom-id)). Phương án B chỉ làm nếu lượt thử Task 1 chứng minh A không chạy (mục 4.6).

## 3. Luồng người chơi (mục 1 của brief)

### 3.1 Chữ và nơi đặt (chỉ bản web, `WebDemo.IsWeb`)

| Nơi | Ẩn danh | Đã đăng nhập itch.io |
|---|---|---|
| Tiêu đề | "Chạm để bắt đầu" + nút nhỏ **Đăng nhập itch.io** (nút `TitleAccountBtn` có sẵn, đổi chữ; ẩn lúc "Đang kết nối…") | Không có nút |
| Hồ sơ, dòng Tài khoản | "Tài khoản: Ẩn danh · chỉ lưu trên trình duyệt này" + nút **Đăng nhập itch.io** | "Tài khoản: itch.io · <tên>" , không nút |
| Menu | Xoá tài khoản (có sẵn) | thêm **Đăng xuất itch.io** (hộp xác nhận); Xoá tài khoản thêm 1 dòng về itch.io |

- **Bỏ hẳn** trên web: nút tên + mật khẩu, hộp chọn cách (chỉ còn một cách nên bỏ qua hộp chọn, mở thẳng hộp itch.io), Google (đã ẩn). Điện thoại giữ nguyên mọi thứ.
- Ba cách vào hộp itch.io (Tiêu đề, Hồ sơ) đều giống nhau; sau đăng nhập từ Tiêu đề thì vào game như chạm; từ Hồ sơ thì về Tiêu đề **chỉ khi phải đổi người chơi** (mục 6.2), còn liên kết trên cùng người chơi chỉ làm mới dòng Tài khoản.
- Hộp itch.io có 3 trạng thái (ảnh 2a–2d): Giới thiệu → Chờ (có dự phòng dán mã) → lỗi. Lỗi: bị chặn cửa sổ, hết thời gian (5 phút), itch.io từ chối/Huỷ, mất mạng, lỗi server/xác minh. Mọi lỗi **không đổi gì** (như `IAccountService` đợt 3).
- Không nhắc nhở/ép đăng nhập (D-021: tuỳ chọn). Một dòng chữ trong Hồ sơ là đủ; không thư ghim nhắc liên kết trên web (đợt 3 `LinkAccountMailSource` bỏ trên web, xem mục 8.3).

### 3.2 Chữ mới (bảng `UiText`, mỗi khoá có bản Anh, D-012; kiểm bề rộng hộp bản Anh dài nhất, L-039)

| Khoá | Tiếng Việt | English |
|---|---|---|
| `account.itch_btn` | Đăng nhập itch.io | Sign in with itch.io |
| `account.itch_title` | Đăng nhập bằng itch.io | Sign in with itch.io |
| `account.itch_intro` | Cửa sổ itch.io sẽ mở để bạn cho phép game xem tên tài khoản. Tiến độ hiện tại được giữ lại cho tài khoản itch.io của bạn. | A new itch.io window opens so you can allow the game to see your account name. Your current progress is kept for your itch.io account. |
| `account.itch_continue` / `account.itch_reopen` | Tiếp tục / Mở lại cửa sổ | Continue / Reopen window |
| `account.itch_waiting_title` / `account.itch_waiting` | Đang chờ itch.io… / Hoàn tất ở cửa sổ itch.io vừa mở, rồi quay lại đây. | Waiting for itch.io… / Finish in the itch.io window that just opened, then come back here. |
| `account.itch_paste_hint` / `account.itch_paste_btn` / `account.itch_paste_ph` | Nếu trang itch.io hiện một mã, dán vào đây: / Xác nhận mã / Dán mã vào đây | If the page shows a code, paste it here: / Confirm code / Paste code here |
| `account.itch_verifying` | Đang xác minh… | Verifying… |
| `account.itch_err_blocked` | Trình duyệt đã chặn cửa sổ. Hãy cho phép cửa sổ bật lên cho trang này rồi thử lại. | The browser blocked the window. Allow pop-ups for this page and try again. |
| `account.itch_err_timeout` | Hết thời gian chờ. Thử lại nhé. | Timed out. Please try again. |
| `account.itch_err_denied` | Bạn đã không cho phép trên itch.io. | You did not allow access on itch.io. |
| `account.itch_err_failed` | itch.io hoặc server chưa xác minh được. Thử lại sau. | Could not verify with itch.io or the server. Try again later. |
| `account.web_anonymous` | Ẩn danh · chỉ lưu trên trình duyệt này | Anonymous · saved on this browser only |
| `account.itch_linked` | itch.io · {0} | itch.io · {0} |
| `account.itch_conflict_body` | Chuyển sang tiến độ của itch.io "{0}"? Tiến độ ẩn danh hiện tại sẽ mất. | Switch to the progress of itch.io "{0}"? Your current anonymous progress will be lost. |
| `menu.itch_logout` / `menu.itch_logout_title` / `menu.itch_logout_body` | Đăng xuất itch.io / Đăng xuất itch.io? / Trình duyệt này sẽ bắt đầu một lượt chơi ẩn danh mới. Tiến độ itch.io vẫn được giữ: đăng nhập lại là có lại. | Sign out of itch.io / Sign out of itch.io? / This browser will start a new anonymous run. Your itch.io progress is kept: sign in again to get it back. |
| `account.delete_itch_note` | Tài khoản itch.io của bạn không bị ảnh hưởng. | Your itch.io account is not affected. |

Khoá cũ (`account.conflict_title`, `common.cancel`…) dùng lại. Chữ hộp Chuyển tài khoản: web dùng `account.itch_conflict_body`, điện thoại giữ `account.conflict_body`.

## 4. Đăng nhập chạy thế nào khi game chạy trong iframe itch.io (mục 2 của brief)

### 4.1 Đã xác minh (2026-12-11)

| Điều | Nguồn / cách kiểm |
|---|---|
| itch.io có hai luồng OAuth: **code + PKCE (khuyên dùng cho tích hợp mới)** và implicit (còn hỗ trợ, "New integrations should use the authorization code flow"). Code flow: **không có client secret**, PKCE bắt buộc; code dùng một lần, hết hạn sau 10 phút; đổi lấy access token bằng `POST https://api.itch.io/oauth/token`. | [itch.io/docs/api/oauth](https://itch.io/docs/api/oauth) (đọc trực tiếp). **Khác giả định ban đầu của D-021 (implicit)**: đề xuất dùng code + PKCE vì token không đi qua trình duyệt (xem 4.4). D-021 không ghi cứng flow nên không phải đổi quyết định. |
| Scope nhỏ nhất `profile:me` → `GET https://api.itch.io/profile` trả `user.id` (số), `username`, `display_name`. Access token OAuth là "API key", **không hết hạn**, không refresh; có thể thu hồi bằng `POST /oauth/revoke` (chỉ cần `client_id`). | [itch.io/docs/api/oauth](https://itch.io/docs/api/oauth), [server-side API](https://itch.io/docs/api/serverside) |
| `redirect_uri` phải **khớp cài đặt OAuth app** và là "một trang bạn tự phục vụ"; nên là HTTPS; trang callback không được chứa JavaScript bên thứ ba; dùng `state` làm nonce. Có thể đặt `urn:ietf:wg:oauth:2.0:oob`: itch.io hiện trang có mã để người chơi **sao chép/dán**, không cần trang riêng. | cùng trang OAuth |
| Không có API JavaScript để game biết ai đang chơi: `static.itch.io/api.js` chỉ có `attachBuyButton` và `getGameData`. Chỉ khi chạy trong **itch.io app** mới có API key qua app manifest. | [itch.io/docs/api/javascript](https://itch.io/docs/api/javascript), trang OAuth (mục Games and native applications) |
| Game HTML5 chạy trong iframe trỏ tới `https://html-classic.itch.zone/html/<id>/index.html`; **thẻ iframe không có thuộc tính `sandbox`** (kiểm 3 trang game bất kỳ ngày 2026-12-11), chỉ có `allow="autoplay; fullscreen *; …"`. Nghĩa là `window.open` (popup/tab mới) **được phép** nếu gọi từ thao tác bấm của người dùng. | Tài liệu itch.io [HTML5](https://itch.io/docs/creators/html5) mô tả iframe nhưng **không nói gì về popup**; kết luận này là **quan sát** thẻ iframe thật, có thể đổi → Task 1 kiểm lại trong trang nháp của chính game. |
| Trang đăng nhập của itch.io không cho nhúng trong iframe (`X-Frame-Options: sameorigin`, bài đăng cộng đồng). Vì vậy OAuth **phải ở cửa sổ/tab cấp cao nhất**, không nhúng. | [itch.io/post/2004020](https://itch.io/post/2004020) (nguồn không chính thức) |
| Tài liệu itch.io khuyên **không dùng web view nhúng** cho game native (người chơi không thấy thanh địa chỉ, mất đăng nhập, trình quản lý mật khẩu hỏng): popup/tab trình duyệt thật đúng tinh thần này. | trang OAuth, mục Games and native applications |

### 4.2 Đề xuất: popup/tab mới, không chuyển trang

- Chuyển trang (`window.top.location`) **bị loại**: bỏ game giữa chừng, mất phiên, và game trong iframe cross-origin không đọc được kết quả từ URL của trang cha.
- Mở **tab/cửa sổ mới** bằng `window.open` ngay trong cú bấm **Tiếp tục** của hộp (mục 3.1 ảnh 2a). Lý do cho hộp 2 bước: trình duyệt chỉ cho `window.open` khi có thao tác người dùng; Unity WebGL xử lý bấm ở khung hình kế tiếp nên cần cầu nối JS (`.jslib`) gọi `window.open` trong sự kiện `pointerup` kế tiếp (cách Unity tự dùng cho `Application.OpenURL`; **chưa xác minh** trên Safari/Firefox/mobile, Task 1).
- Cửa sổ itch.io là cấp cao nhất nên dùng cookie đăng nhập itch.io của chính người chơi (bên thứ nhất, không dính chặn cookie bên thứ ba). Người chơi chưa đăng nhập itch.io thì đăng nhập ngay trong cửa sổ này; đã đăng nhập thì chỉ bấm **Cho phép**.
- Người chơi mở game ngoài iframe (xem trực tiếp `html-classic.itch.zone`, hoặc itch.io app): cùng luồng (popup vẫn mở được). Itch.io app: để sau (mục 1).

### 4.3 Chưa xác minh (phải thử, Task 1)

1. `window.opener` của trang trung gian còn dùng được sau khi đi qua trang itch.io (nếu itch.io đặt `Cross-Origin-Opener-Policy` thì opener bị cắt) → nếu bị cắt, **dán mã** (ảnh 2c) thành luồng chính.
2. `window.open` từ cầu nối JS không bị chặn trên Chrome, Firefox, Safari, Edge (desktop) trong iframe itch.io thật.
3. Một OAuth app có nhận **nhiều** `redirect_uri` không (tài liệu chỉ nói "the Authorization Callback URL"; coi là **một**).
4. `crypto`/SHA-256/số ngẫu nhiên an toàn của .NET chạy được trong WebGL IL2CPP (nếu không: tính bằng `crypto.getRandomValues` + `SubtleCrypto` trong `.jslib`).

## 5. Trang trung gian, hạ tầng và việc của user (mục 3 của brief)

- **Phương án chính (đề xuất):** một **trang HTML tĩnh** `callback.html` (~30 dòng JS, không thư viện ngoài, không bên thứ ba) đặt trên HTTPS. Trang: đọc `code`, `state`, `error` từ query; **xoá query khỏi thanh địa chỉ** (`history.replaceState`); `window.opener.postMessage({type,code,state}, "https://html-classic.itch.zone")`; nếu không có opener thì hiện mã để dán; rồi tự đóng. Mã trong query là mã một lần, **vô dụng nếu không có `code_verifier`** nằm trong bộ nhớ game, nên lộ lịch sử trình duyệt không nguy hiểm. Bản mẫu nằm trong repo (`Web/itch-callback/callback.html`, 🔨 viết ở Task 6, không chứa bí mật).
- **Chỗ đặt trang (đã chốt: GitHub Pages):** itch.io **không** phục vụ trang JS tuỳ ý ở URL ổn định (game HTML5 nằm dưới đường dẫn có id upload, đổi mỗi lần upload; **chưa xác minh** id có đổi không, nên không dựa vào). Cần **một chỗ HTTPS tĩnh**; đề xuất **GitHub Pages** (miễn phí, user đã dùng GitHub). Đây là **dịch vụ ngoài mới** (không phải package, nhưng là hạ tầng mới): **user đã chốt GitHub Pages** (mục 11 dòng 2).
- **Phương án dự phòng không cần hạ tầng (không chọn; chỉ khi GitHub Pages dùng không được và user đồng ý lại):** đặt `redirect_uri = urn:ietf:wg:oauth:2.0:oob`: itch.io tự hiện mã, người chơi **sao chép và dán** vào ô của game (ảnh 2c thành bước chính). Không cần trang riêng, nhưng thêm thao tác cho người chơi. Với code flow thì mã dán vô hại. Vẫn cần OAuth app. Hai phương án khác nhau chỉ ở `redirect_uri` và việc ô dán trở thành bước chính.
- **Việc user làm, tóm tắt (từng bước ở mục 15)** (🔨 không làm, không có quyền; Dashboard/itch.io là việc user): (1) đăng ký **OAuth app** trên itch.io (tên "BunDauPeo Web", `redirect_uri` = địa chỉ trang trung gian hoặc oob) và đưa `client_id` (công khai, không phải bí mật; **itch.io không cấp client secret** cho code flow) cho 🔨; (2) đặt trang trung gian lên HTTPS; (3) ở UGS `demo` (rồi `development` để thử): bật **Custom ID**, tạo **service account** vai trò **Player Authentication Token Issuer**, lưu key id + secret vào **Secret Manager** và cho Cloud Code đọc (mục 6.1). Không bí mật nào vào repo/docs/log (luật hình thức).

## 6. Server: xác minh token, gắn danh tính (mục 4 của brief)

### 6.1 Luồng (phương án A)

```
Game (web)                       Trang trung gian            Cloud Code module              itch.io / UGS
 1. tạo verifier + state (ngẫu nhiên), challenge = base64url(sha256(verifier))
 2. window.open(itch.io/user/oauth?client_id&scope=profile:me&redirect_uri&response_type=code
                &code_challenge&code_challenge_method=S256&state)  ───────────────►  người chơi bấm Cho phép
 3.                        ◄── redirect_uri?code&state ── itch.io
 4. trang trung gian postMessage(code,state) ► game (kiểm origin, state)
 5. game gọi ItchLogin(code, verifier)  (đã đăng nhập UGS ẩn danh, mang access token của người chơi)
 6.                                             POST api.itch.io/oauth/token (code, verifier, client_id, redirect_uri)
 7.                                             GET  api.itch.io/profile → user.id, username
 8.                                             (huỷ token: POST /oauth/revoke; token không được lưu)
 9.                                             Token Exchange (service account từ Secret Manager)
10.                                             Sign in with Custom ID, externalId = "itch:<user.id>",
                                                kèm access token người chơi hiện tại → liên kết
11. ◄──────────────── { Status: Linked } | { Status: Switch, idToken, sessionToken, username } | lỗi
```

- **Xác minh ở server:** máy chỉ gửi `code` + `verifier`; server tự đổi token và tự gọi `/profile`. Máy **không** gửi và server **không** tin user id, username, token từ máy. `redirect_uri` và `client_id` là hằng cố định phía server (không nhận từ máy).
- **Danh tính = `user.id` số của itch.io** (username đổi được nên không dùng làm khoá). `externalId = "itch:" + user.id`.
- **Status** của `ItchLogin`: `Linked` (người chơi hiện tại nay là chủ danh tính; ID người chơi giữ nguyên, tiến độ giữ nguyên); `Switch` (danh tính đã thuộc người chơi khác: server trả `idToken`+`sessionToken` của người đó để máy dùng **nếu người chơi xác nhận**, mục 7.2); lỗi: `InvalidCode` (itch.io từ chối mã/verifier), `Unavailable` (itch.io/UGS lỗi), `ClientTooOld`.
- **Idempotent:** gọi lại sau mất trả lời (đã liên kết cùng người chơi) trả `Linked`, không lỗi.
- **Tên hiển thị:** module ghi khoá Cloud Save lớp Protected `itch` = `{id, username}` (cùng cách khoá `state`); máy đọc để hiện "itch.io · <tên>". Reset **giữ** khoá này (Reset giữ danh tính); Xoá tài khoản xoá cả khoá (UGS xoá cả người chơi). Tên có thể cũ nếu người chơi đổi tên itch.io; chấp nhận, làm mới ở lần đăng nhập kế (cắt được: chỉ hiện "itch.io", mục 12).
- Giới hạn tần suất: một người chơi tối đa 1 lần `ItchLogin`/5 giây (đếm trong khoá `itch`/bộ nhớ module); module giới hạn thời gian chạy 15 giây ([giới hạn Cloud Code](https://docs.unity.com/en-us/cloud-code/modules/reference/limits)): 3 lời gọi ngoài (đổi mã, profile, UGS) phải có timeout 4 giây mỗi cái.

### 6.2 Điều tài liệu UGS xác nhận và chưa xác nhận

| Điều | Trạng thái |
|---|---|
| Custom ID: backend dùng **service account** (vai trò Player Authentication Token Issuer) + [Token Exchange API](https://services.docs.unity.com/docs/service-account-auth/) để lấy token tạm, rồi gọi `…/authentication/server/custom-id` với `externalId`, nhận `idToken` + `sessionToken`; máy dùng `AuthenticationService.ProcessAuthenticationTokens`. Client không được tự xin token (UGS không kiểm được ID). SDK tối thiểu 3.1.0 (đang dùng 3.8.1). | **Đã xác minh** ([Custom ID sign-in](https://docs.unity.com/en-us/authentication/platform-signin/custom-id)) |
| **Liên kết người chơi có sẵn**: kèm `accessToken` của người chơi hiện tại trong lời gọi `custom-id` thì danh tính gắn vào người chơi đó (ID giữ nguyên). | **Đã xác minh** (cùng trang, mục "Linking an existing player") |
| Module Cloud Code đọc được Secret Manager qua `gameApiClient.SecretManager.GetSecret(ctx, "…")`; cần gói `Com.Unity.Services.CloudCode.Apis` ≥ 0.0.21 (module đang dùng 0.0.27); secret phải được cho phép Cloud Code truy cập; Cloud Code **cache secret tới 5 phút**. | **Đã xác minh** ([Retrieve secrets in Cloud Code modules](https://docs.unity.com/en-us/services/secret-manager/tutorials/integrations/cloud-code/modules)) |
| Module gọi dịch vụ ngoài bằng HTTP client. Không thấy tài liệu về danh sách host cho phép hay giới hạn riêng ngoài thời gian 15 giây. | Cho phép **đã xác minh** ([tổng quan modules](https://docs.unity.com/en-us/cloud-code/modules/overview)); **không có danh sách cấm/cho phép nào được ghi** → Task 1 gọi thật `api.itch.io` từ module trên `development`. |
| Phiên bản endpoint Token Exchange (`/auth/v1/…` hay `/auth/v2/…`): các trang tài liệu ghi khác nhau. | **Chưa xác minh**, 🔨 đọc trang hiện hành và thử ở Task 1. |
| Khi `externalId` **đã gắn** người chơi khác mà ta kèm `accessToken`: UGS trả lỗi xung đột? Hay bỏ qua token và trả người chơi kia? | **Chưa xác minh**. Thiết kế dự phòng: gọi **kèm** token; nếu lỗi xung đột thì gọi **không kèm** để lấy token của chủ danh tính (`Switch`). Nếu UGS luôn trả người chủ danh tính khi trùng, `Switch` chỉ cần so `playerId` trong `idToken` với người gọi. |
| Xoá người chơi UGS (`DeleteAccountAsync`) giải phóng `externalId` để lần sau đăng nhập tạo người chơi mới. | **Chưa xác minh** (Task 1). Nếu không giải phóng: người chơi xoá tài khoản rồi đăng nhập itch.io lại sẽ gặp danh tính trỏ tới người đã xoá → lỗi; khi đó Xoá tài khoản trên web phải gọi `ItchUnlink` trước (thêm hàm, Task 3 dự phòng). |

### 6.3 Rủi ro bảo mật và cách giảm (đã tự soát luật #security của dự án; tag `#online`/`#security` chưa có trong `lesson.md`, nên không có bài học để áp)

| Rủi ro | Giảm |
|---|---|
| **Khoá service account lộ** = ai có cũng tạo token cho **bất kỳ** người chơi (chiếm mọi tài khoản). | Chỉ trong Secret Manager (cho phép Cloud Code), không trong repo, `GameData.json`, log, hằng số, Console; module không bao giờ log secret hay token; một service account **riêng cho môi trường demo**, xoay khoá khi nghi ngờ; vai trò tối thiểu (chỉ Token Issuer); đây là rủi ro lớn nhất, user đã chấp nhận (mục 11 dòng 3). |
| **Token itch.io lộ** (URL hash, history, log, extension). | Dùng **code + PKCE**: token itch.io **không bao giờ** tới trình duyệt; chỉ code một lần (vô dụng thiếu verifier) nằm ở URL; server **thu hồi** token ngay sau `/profile` và không lưu. (Implicit sẽ đặt token thật vào hash, đúng điều itch.io cảnh báo; **không chọn**.) |
| **Login CSRF / ghép mã** (kẻ xấu đưa mã của họ cho nạn nhân). | `state` ngẫu nhiên + `verifier` chỉ nằm trong bộ nhớ game; mã của kẻ khác không đổi được vì verifier không khớp. Game kiểm `state` và `event.origin` của message. |
| **Giả `postMessage`**. | Trang trung gian gửi tới **một origin cố định** (`html-classic.itch.zone`; thêm `http://localhost:*` chỉ trong bản thử); game kiểm `event.origin` đúng origin trang trung gian đã đăng ký và `event.source` là cửa sổ do chính nó mở. |
| **Server bị lừa** (máy gửi user id giả). | Server không nhận user id từ máy; chỉ tin kết quả `/profile` của chính nó. |
| **Chiếm tài khoản qua danh tính itch.io** (ai kiểm soát tài khoản itch.io thì vào được tiến độ). | Chấp nhận (tài khoản itch.io của họ, có 2FA của itch.io); không ép liên kết (như đợt 3: không `ForceLink`). |
| **Lạm dụng** (spam `ItchLogin`). | Giới hạn 1 lần/5 giây/người chơi; mỗi lần cần mã itch.io hợp lệ do người chơi duyệt. |
| Trang trung gian bị thay nội dung (hosting bị chiếm). | Trang không giữ bí mật; kẻ chiếm trang chỉ lấy được mã vô dụng thiếu verifier. Giữ trang không có JS ngoài, HTTPS. |

### 6.4 Lệnh, giao thức, bản điện thoại, môi trường (mục 9 của brief)

- Thêm **một** hàm module `ItchLogin(protocolVersion, code, verifier)` (không phải lệnh game: không `CommandCode` mới, không `SessionId`, không đụng `ServerState`). Hàm đặt trong `ServerModule` mới `ItchAuth.cs` (logic đổi mã/xác minh viết thuần trong `Rules`/lớp tách có giao diện giả để `dotnet test` không chạm mạng).
- **`ProtocolVersion` 3 và `MinProtocolVersion` 3 giữ nguyên.** Lý do: không đổi lệnh/DTO hiện có; hàm mới chỉ **thêm**; APK cũ không bao giờ gọi. Ghi `protocolVersion` trong lời gọi chỉ để module từ chối bản dưới Min như mọi lệnh (`ClientTooOld`).
- **Điện thoại:** không đổi. Module triển khai lên `development`/`demo`/`production` cùng nhau giữ khớp phiên bản (D-020); `production` chỉ thêm hàm mà không bật Custom ID (không ai gọi).
- **`demo` (👑 đã tạo, ID `0c9e350a-b2ad-49da-8c2c-964cc3b7a041`, chưa bật gì):** **Username/Password nay KHÔNG cần bật**. Cần bật ở `demo`: Anonymous, **Custom ID**, Cloud Save, Cloud Code; service account + Secret Manager (mục 5). `development` cũng cần Custom ID + secret riêng để thử trước khi lên `demo`.
- **Deploy module cần user cho phép riêng**: 🔨 không deploy; theo [demo-deploy](../../release/demo-deploy.md) mục 2 (đặt môi trường rồi trả `development`, không commit `Settings.json`).
- [demo-deploy](../../release/demo-deploy.md) cần sửa: bỏ "Username/Password" khỏi mục 1 và 3; thêm mục Custom ID + service account + OAuth app + trang trung gian (Task 7).

## 7. Dữ liệu ẩn danh ↔ tài khoản itch.io (mục 5, 6, 7 của brief)

### 7.1 Lần đầu đăng nhập itch.io (tiến độ ẩn danh → tài khoản)

- Người chơi ẩn danh P có tiến độ; itch.io **chưa có** người chơi: server gắn danh tính vào **chính P** (`Linked`). **Không sao chép gì**: ID người chơi, Cloud Save, `state` giữ nguyên, nên không có bước "chuyển dữ liệu". Khác điều nhiều người tưởng: đây là lý do chọn A.
- Khoá phiên SDK trong trình duyệt (`PlayerPrefs`) giữ nguyên; `RefreshAsync` đọc khoá `itch` và dòng Hồ sơ đổi.

### 7.2 itch.io đã có tiến độ (đổi máy/xoá trình duyệt) — user chốt "giữ bên nào"

- Danh tính đã thuộc người chơi Q khác. `ItchLogin` trả `Switch` kèm token của Q. UI dùng **hộp Chuyển tài khoản có sẵn của đợt 3** (ảnh 3): **Chuyển** = bỏ người chơi ẩn danh hiện tại (mất tiến độ ẩn danh), đăng nhập Q rồi về Tiêu đề; **Huỷ** = giữ nguyên người chơi hiện tại (token của Q bỏ, không lưu).
- Nếu người chơi hiện tại **chưa có tiến độ** (`hasProgress` sai, ví dụ máy mới): **chuyển luôn, không hỏi** (đợt 3 `AccountFlow.NeedsLoseWarning` đã có luật này).
- **Đề xuất: bên itch.io luôn thắng**, chỉ có hai lựa chọn Chuyển/Huỷ; **không** có "ghi đè tiến độ itch.io bằng tiến độ ẩn danh" và **không** có gộp. Lý do: ghi đè là thao tác huỷ dữ liệu thật từ một phiên ẩn danh; phù hợp đợt 3 (hộp Chuyển tài khoản) và đơn giản; muốn "giữ bản ẩn danh" thì Huỷ rồi chơi tiếp ẩn danh (mất liên kết với itch.io của lần này). Muốn có "ghi đè" thì phải làm thành một việc riêng sau (user đã chốt chỉ Chuyển/Huỷ, mục 11 dòng 4; muốn ghi đè thì mở việc mới).
- Người bỏ lại: người chơi ẩn danh bị bỏ trở thành **dữ liệu mồ côi** trên server (UGS không cho máy xoá người chơi khác). Chấp nhận; demo dọn bằng xoá/tạo lại môi trường hoặc xoá từng người chơi trên Dashboard.
- Chuyển người chơi bằng `ProcessAuthenticationTokens` cần SDK ở trạng thái đã đăng xuất (đã có mẫu `SignOut(false)` trong `UgsAccountService.SignInAsync`); thử ở Task 1. Lỗi giữa chừng khôi phục như hiện tại (đăng nhập ẩn danh lại bằng token cũ).

### 7.3 Xoá tài khoản và Reset

- **Reset Save Data** (D-005, nút luôn hỏi xác nhận): **không đổi**; server xoá dữ liệu game và tạo game mới, **giữ người chơi, giữ liên kết itch.io** (giống Reset giữ ID và tên đăng nhập ở đợt 3). Lệnh ResetPlayer (`recreate=true`) phải **không xoá khoá `itch`** (nó hiện xoá mọi khoá lớp Protected, `StateStore.DeleteAllAsync`): thêm tham số "khoá cần giữ" (Task 3, có test).
- **Xoá tài khoản:** đường `AccountDeleter` có sẵn xoá dữ liệu rồi xoá người chơi UGS (xoá cả danh tính Custom ID, nếu giả định ở 6.2 đúng), xoá bản đệm, về Tiêu đề. Hộp xác nhận thêm dòng `account.delete_itch_note`. Tài khoản itch.io của người chơi **không bị đụng** (ta không lưu token, nên không có gì để thu hồi).
- **Đăng xuất itch.io** (cắt được, mục 12): xoá token phiên SDK (`SignOut(clearSessionToken: true)`), về Tiêu đề; chạm lại thì thành một người chơi ẩn danh **mới**. Tiến độ itch.io còn trên server, đăng nhập lại là có.

### 7.4 "Ẩn danh không lưu dữ liệu" (mục 7 của brief) — user chốt

| | Hành vi | Hệ quả |
|---|---|---|
| **A (đề xuất)** | Giữ như hiện tại: phiên ẩn danh lưu trong trình duyệt (IndexedDB, `PlayerPrefs` token): F5, đóng/mở lại **cùng trình duyệt** vẫn tiếp tục. Mất khi xoá dữ liệu trình duyệt/chế độ riêng tư/đổi máy. UI nói thẳng "chỉ lưu trên trình duyệt này". | Không có việc mới; bản demo có điểm dừng nội dung nên mất tiến độ khi F5 là rất bực. Đúng "không cam kết lưu" của D-021 (chỉ không *cam kết*). Đã kiểm F5 giữ tiến trình ở L-067 / D-020. Dữ liệu người chơi bỏ đi tích lại trên `demo`: theo dõi hạn mức MAU và dung lượng Cloud Save (xem Dashboard trước khi đăng công khai). |
| B | Mỗi lần mở trang là người chơi mới | Mỗi F5 tạo một người chơi UGS (đốt MAU/hạn mức nhanh, dễ bị lạm dụng), người chơi mất tiến độ khi lỡ F5. **Không đề xuất.** |
| C | Như A nhưng server dọn người chơi ẩn danh không hoạt động N ngày | Hợp lý về dung lượng, nhưng thêm việc server/lịch; **để sau** khi biết hạn mức thật. |

## 8. Client (không phải mã, chỉ ranh giới)

### 8.1 Phần Core/Online

- `AccountMethod` thêm `Itch`; `AccountStatus` thêm `Blocked` (cửa sổ bị chặn) và `Failed` (itch.io/server không xác minh được), **thêm cuối** (không đổi số cũ). `IAccountService` thêm `LinkItchAsync()` (nối hoặc trả `Conflict` kèm tên itch.io qua `AccountResult`/thuộc tính) và `SignInItchAsync()` (hoàn tất đổi người chơi bằng token `Switch` đã giữ trong dịch vụ; **không** mở OAuth lần hai).
- `IItchAuthorizer` (Core, giao diện): `Task<ItchAuthResult> AuthorizeAsync()` → `{code, verifier}` hoặc `Cancelled/Blocked/Timeout`. Bản WebGL (Online) dùng `ItchBridge.jslib` + lớp C#; Editor/test dùng giả. `UgsAccountService(environment, google, itch)`: web truyền `itch`, **không** truyền `google`, và `Available = { Itch }` (không `UserPass`; điện thoại giữ `{ Google?, UserPass }`). `LocalAccountService` thêm hai hàm cho test.
- Tên hằng cấu hình: `ItchConfig.ClientId`, `RedirectUri`, `AuthorizeUrl` trong `BunDauPeo.Rules` (dùng chung với module; **không bí mật**).

### 8.2 UI (`AccountBoxes`, `TitleView`, `ProfilePopup`, `MenuView`)

- Một hộp mới `ItchBox_PH_900x520` (và biến thể 900×700 có ô dán) trong `AccountBoxes`, ba trạng thái như ảnh 2. Hộp chọn cách (`AccountBox_PH_900x520`) **bỏ qua** khi `Available` chỉ có một cách. Tên object mới theo `_PH_<w>x<h>`; hình chỉ dùng hình có sẵn của Unity (tuân luật hình tạm).
- `TitleView._accountButton` (có sẵn): web đổi chữ, mở thẳng hộp itch.io. `ProfilePopup.RefreshAccount`: web hiện `account.web_anonymous` hoặc `account.itch_linked`, nút hiện khi ẩn danh. `MenuView`: thêm nút `MenuItchLogoutBtn_PH_700x100` chỉ khi đã đăng nhập itch.io (hộp xác nhận kiểu hộp 900×420).
- `LinkAccountMailSource` (thư ghim nhắc liên kết, đợt 3): **tắt trên web** (nhắc đã nằm ở Hồ sơ; D-021 tuỳ chọn). Nếu thư vẫn bật thì nút Liên kết của thư mở hộp itch.io (cắt dòng này nếu rườm).
- Layout: chỉ 16:9, 1920×1080; hộp giữ cỡ cố định như hộp xác nhận (nền mờ che cả thanh dưới); không `Button` mới nào giao dải y 0–120 ngoài thanh dưới (như kế hoạch đợt 4).

### 8.3 Cầu nối trình duyệt (`Assets/_Project/Online/Plugins/WebGL/ItchBridge.jslib`)

Một file `.jslib` (mã dự án, không phải package/ảnh): `ItchBridge_Open(url)` (đăng ký `pointerup` một lần rồi `window.open(url,"_blank")`, trả về cờ bị chặn), `ItchBridge_Listen()` (một listener `message` kiểm `origin`/`source`/`state`, đẩy kết quả vào hàng đợi C# qua `SendMessage` hoặc đọc theo khung), `ItchBridge_Close()`. Tất cả chỉ biên dịch khi `UNITY_WEBGL && !UNITY_EDITOR`; trình biên dịch Editor dùng bản giả.

## 9. Ảnh mô phỏng (mục 8 của brief)

[2026-12-11-web-itch-login-mockup.html](2026-12-11-web-itch-login-mockup.html): khung 1920×1080 (chỉ 16:9), hình tạm `_PH`, viền đỏ là chỗ đổi. Gồm: Tiêu đề (chưa/đã đăng nhập), hộp itch.io (giới thiệu, chờ, chờ có ô dán, lỗi chặn cửa sổ), hộp Chuyển tài khoản có tên itch.io, Hồ sơ (ẩn danh, đã đăng nhập), Menu (ẩn danh, đã đăng nhập, hộp Đăng xuất, hộp Xoá tài khoản thêm dòng), cửa sổ itch.io và trang trung gian (ngoài game). **User đã duyệt ảnh 2026-12-11** (luật ảnh mô phỏng) nên 🔨 được dựng UI. Hiện trạng Hồ sơ/Menu/Tiêu đề vẽ **ước lượng** (không có ảnh chụp thật trong tay): 🔨 chụp màn thật `Capture1080` ở Task 5 và so; lệch bố cục thì hỏi user.

## 10. Test (mục 9 của brief)

- **dotnet** (`dotnet test ServerModule/BunDauPeoServer.sln`, không chạm mạng; giao diện giả cho itch.io, Token Exchange, Custom ID): đổi mã đúng/sai (`invalid_grant`), `/profile` trả id, `Linked`/`Switch`/idempotent, verifier sai định dạng bị từ chối, giới hạn tần suất, **module không trả/ghi token itch.io**, Reset giữ khoá `itch`, `ClientTooOld`. Ca "dịch vụ ngoài ném lỗi" cho mỗi bước (không để nửa vời: đã liên kết UGS mà chưa ghi khoá `itch` thì lần sau tự vá).
- **EditMode:** `AccountFlow` với `Itch` (liên kết/xung đột/không có tiến độ chuyển luôn/huỷ), `LocalAccountService` itch giả, chữ mới có bản Anh (`UiTextTests`, `HardcodedTextTests`), `ServerChoice`/`Available` theo `isWeb` tường minh (L-068), PKCE: challenge khớp mẫu RFC 7636, `state` đủ dài và khác mỗi lần.
- **PlayMode (chỉ 16:9, qua `UiDriver.Click`):** web giả (`isWeb` bật): Tiêu đề có nút itch.io; Hồ sơ ẩn danh/đã đăng nhập; hộp itch.io Giới thiệu → Chờ → Huỷ; hộp Chuyển; Menu Đăng xuất; điện thoại (web tắt) **không đổi**. Sau mỗi lượt build WebGL đưa target về Android trước khi chạy test (L-068).
- **Thử thật (Task 1 và Task 7, cần user):** trình duyệt thật + trang nháp itch.io + `development`/`demo`: mục 4.3 và 6.2 từng điểm "chưa xác minh", kèm F5, hai trình duyệt khác nhau, xoá dữ liệu trình duyệt rồi đăng nhập lại, Xoá tài khoản rồi đăng nhập lại, Reset.

## 11. Đã chốt (user duyệt 2026-12-11, kênh 👑, chuyển qua 🧭 Online #1)

| # | Chốt |
|---|---|
| 1 | Hướng: **code + PKCE**, **mở tab/cửa sổ mới**, **Custom ID (phương án A)**, và ảnh mô phỏng |
| 2 | Trang trung gian đặt trên **GitHub Pages** |
| 3 | Chấp nhận **khoá service account trong Secret Manager** (rủi ro 6.3 dòng 1); user tự tạo và xoay khoá theo mục 15, không có bí mật nào trong docs |
| 4 | Itch.io đã có tiến độ: **chỉ Chuyển/Huỷ** (không ghi đè, không gộp) |
| 5 | Ẩn danh = **A**: giữ trong trình duyệt khi F5 (mục 7.4) |
| 6 | **Có** Đăng xuất itch.io |
| 7 | Thời hạn: chưa có hạn cứng; xếp **sau đợt Hình-1** (👑 giữ khoá Unity); thứ tự cắt mục 12 giữ nguyên |

**Chênh nhỏ so với D-021:** bối cảnh D-021 nói implicit flow; spec dùng **code + PKCE** (tài liệu itch.io khuyên, token không qua trình duyệt). 👑 ghi vào D-021; spec chỉ nhắc ở đây.

## 12. Thứ tự cắt khi trễ (đề xuất)

Giữ tới cùng: **Task 2 (web chỉ ẩn danh, bỏ UI tên + mật khẩu)**, Task 3 (server), Task 4–5 lõi (liên kết + chuyển). Cắt theo thứ tự: ô dán mã dự phòng (nếu Task 1 cho thấy opener ổn) → tên itch.io (chỉ hiện "itch.io") → Đăng xuất → nút ở Tiêu đề (vẫn đăng nhập được từ Hồ sơ; máy mới chưa có tiến độ chuyển luôn) → thư ghim → cả tính năng (web vẫn chạy ẩn danh theo D-021, người chơi chỉ chưa có cách giữ dữ liệu giữa máy).

## 13. Tự soát với các quyết định

- **D-014** (online, server giữ Gem/gacha…, save máy chỉ là bản đệm, không đè lên server): không đổi; `ItchLogin` không đụng save, không thêm cách ghi từ máy. Phiên bản/Min giữ.
- **D-016** (cấp nhân vật phía máy): không liên quan; không đụng `PlayerSave`. **Không thêm field `PlayerSave`** (D-005): tên itch.io nằm ở khoá Cloud Save riêng.
- **D-018** (web offline `LocalGameServer`): đã hết hiệu lực khi D-020 chạy; spec này không dựa vào nó. Editor mặc định vẫn Local: itch.io chỉ thật trên WebGL build, test dùng giả.
- **D-020** (mọi bản online; demo tách môi trường; "web hiện lại tên + mật khẩu" bị D-021 thay): khớp; dữ liệu demo vẫn không sang điện thoại (itch id gắn người chơi `demo`, không dùng ở `production`); không có "hộp demo đã kết thúc" quay lại.
- **D-021:** đủ 5 ý (vào ngay ẩn danh; itch.io tuỳ chọn; không đăng nhập không cam kết; bỏ tên + mật khẩu trên web; điện thoại giữ). **Chênh nhỏ** với bối cảnh D-021: flow là code + PKCE chứ không implicit (tài liệu itch.io khuyên; 👑 ghi vào D-021, mục 11).
- **Reset** (CLAUDE.md luật cứng): giữ nguyên, luôn hỏi xác nhận, xoá toàn bộ dữ liệu *game*; danh tính không phải dữ liệu game (như đợt 3).
- **Hình tạm / UI:** chỉ hình có sẵn của Unity, `Image`, `_PH_<w>x<h>`; không thêm file ảnh; `.jslib` là mã.
- **Không bí mật vào repo:** client id công khai; secret chỉ ở Secret Manager.

## 14. Nguồn đã đọc (2026-12-11)

[itch.io OAuth](https://itch.io/docs/api/oauth), [server-side API](https://itch.io/docs/api/serverside), [JavaScript API](https://itch.io/docs/api/javascript), [HTML5 games](https://itch.io/docs/creators/html5), thẻ iframe của 3 trang game itch.io; UGS: [Custom ID](https://docs.unity.com/en-us/authentication/platform-signin/custom-id), [Secret Manager trong Cloud Code modules](https://docs.unity.com/en-us/services/secret-manager/tutorials/integrations/cloud-code/modules), [giới hạn Cloud Code](https://docs.unity.com/en-us/cloud-code/modules/reference/limits), [tổng quan modules](https://docs.unity.com/en-us/cloud-code/modules/overview), [Admin authentication / Token Exchange](https://services.docs.unity.com/docs/service-account-auth/).

## 15. Việc của user, từng bước (👑 gửi user khi tới bước; **không dán bí mật nào vào chat, docs hay repo**)

Tên menu trên Dashboard/itch.io có thể khác bản hiện hành: không thấy thì theo tài liệu của dịch vụ. Thứ tự A → B → C → D; cuối cùng chỉ đưa cho 🔨 hai giá trị công khai (cuối mục).

**A. Chốt tên trang trung gian trước** (OAuth app cần đúng địa chỉ): repo GitHub **công khai** tên gợi ý `bundaupeo-itch-callback`; địa chỉ sẽ là `https://<tên-github>.github.io/bundaupeo-itch-callback/callback.html`. Đổi tên repo về sau phải sửa OAuth app.

**B. Đăng ký OAuth app trên itch.io** (tài khoản itch.io của user, mục OAuth applications trong cài đặt người dùng; [tài liệu](https://itch.io/docs/api/oauth)):
1. Tên `BunDauPeo Web`; Redirect URI (Authorization callback) = địa chỉ ở bước A, **chính xác từng ký tự**.
2. Lưu rồi chép **Client ID** (công khai, đưa cho 🔨). Luồng này **không có client secret**; nếu thấy ô secret thì đừng gửi cho ai.

**C. Trang trung gian trên GitHub Pages** (sau khi 🔨 xong Task 6 và có `Web/itch-callback/callback.html`):
1. Tạo repo công khai theo bước A, thêm file `callback.html` (chép nguyên từ repo game, không chứa bí mật).
2. Repo → Settings → Pages → Source: nhánh `main`, thư mục gốc; đợi vài phút.
3. Mở địa chỉ ở bước A: phải thấy trang "Xong! Đang quay lại game…" (không có cửa sổ mở nó thì hiện chỗ dán mã). Báo 🔨 khi mở được.

**D. UGS Dashboard: làm cho `development` trước (🔨 thử ở Task 1), rồi lặp lại cho `demo`:**
1. Authentication → Identity providers → thêm **Custom ID** ([tài liệu](https://docs.unity.com/en-us/authentication/platform-signin/custom-id)).
2. **Service account** (cấp tổ chức, mục Service accounts): tạo mới, tên gợi ý `bdp-itch-issuer-<môi-trường>` (**mỗi môi trường một cái**); gán cho project BunDauPeo vai trò **Player Authentication Token Issuer**, **không** vai trò nào khác; tạo **key**: Unity chỉ hiện `key id` và `secret` **một lần**, chép thẳng sang bước 3, không lưu file/ảnh chụp/chat.
3. **Secret Manager:** tạo hai secret đúng tên `UGS_SA_KEY_ID` và `UGS_SA_KEY_SECRET` (🔨 đọc theo tên), dán giá trị vừa tạo, **cho phép Cloud Code đọc** từng secret ([tài liệu](https://docs.unity.com/en-us/services/secret-manager/tutorials/integrations/cloud-code/modules)). Secret có tách theo môi trường hay không chưa xác minh: nhìn Dashboard, khác thì báo 🔨.
4. Ở `demo`: bật Anonymous, Custom ID, Cloud Save, Cloud Code. **Không** cần Username/Password.
5. Cho phép 🔨 deploy module lên `development` (Task 1/3), sau đó `demo` (Task 7), mỗi lần trong kênh 🔨.

**E. Xoay khoá** (khi nghi lộ hoặc có người rời dự án): tạo key mới cho service account, cập nhật hai secret (Cloud Code cache secret tới 5 phút, đợi), thử một lần đăng nhập itch.io, **rồi** xoá key cũ. Nghi lộ thì xoá key cũ ngay (đăng nhập itch.io tạm hỏng, chơi ẩn danh vẫn bình thường).

**Giá trị công khai đưa cho 🔨:** Client ID itch.io và địa chỉ trang trung gian. Mọi thứ khác ở lại trong Dashboard.
