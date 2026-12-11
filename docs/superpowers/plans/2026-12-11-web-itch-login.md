# Online, đăng nhập itch.io tuỳ chọn trên bản web (D-021): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để tick khi xong. **Kế hoạch không có bước commit** (chỉ 📋 Thư ký commit).

**Goal:** Người chơi bản web (itch.io, UGS `demo`) vẫn bấm Play là vào ẩn danh; có nút tuỳ chọn **Đăng nhập itch.io** để tiến độ gắn với tài khoản itch.io (giữ khi đổi máy/trình duyệt). Web không còn UI tên + mật khẩu; điện thoại không đổi.

**Architecture:**
- Server: hàm module mới `ItchLogin(protocolVersion, code, verifier)`: Cloud Code đổi mã OAuth (code + PKCE, không client secret) lấy token itch.io, gọi `/profile` lấy `user.id`, thu hồi token, rồi dùng **service account (Secret Manager) + Token Exchange + UGS Custom ID** (`externalId = "itch:<id>"`, kèm access token người chơi hiện tại) để gắn danh tính vào **chính người chơi UGS đang đăng nhập**; danh tính đã có chủ khác thì trả `Switch` kèm token của chủ. Khoá Protected `itch` = `{id, username}`.
- Máy: `IItchAuthorizer` (OAuth qua popup + `.jslib` + trang trung gian tĩnh), `IAccountService` thêm `LinkItchAsync`/`SignInItchAsync`, tái dùng `AccountFlow`/`AccountSwitcher`/hộp Chuyển tài khoản của đợt 3; web `Available = { Itch }`.
- **Không đổi** `ProtocolVersion`/`MinProtocolVersion` (3/3), không `CommandCode` mới, không field `PlayerSave` mới (D-005).

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI (hình có sẵn), Test Framework, CLI `unity`; UGS Authentication (Custom ID), Cloud Code module .NET 8 (`ServerModule/`), Secret Manager (dịch vụ UGS có sẵn trong project); **không thêm package**; một file `.jslib` và một trang HTML tĩnh (mã dự án).

**Spec:** [web-itch-login-design](../specs/2026-12-11-web-itch-login-design.md) (user duyệt 2026-12-11), ảnh mô phỏng [web-itch-login-mockup](../specs/2026-12-11-web-itch-login-mockup.html). "Spec 6.2" là mục của spec này.

## Trước khi bắt đầu (user)

1. **Spec + ảnh mô phỏng đã duyệt 2026-12-11**, 7 câu đã chốt (spec mục 11); **xếp sau đợt Hình-1** (👑 giữ khoá Unity, chưa có hạn cứng). **Task 2 (web chỉ ẩn danh) không phụ thuộc phần dưới**, có thể làm ngay sau duyệt.
2. **Việc user cho Task 1/3/7** (hướng dẫn từng bước: [spec mục 15](../specs/2026-12-11-web-itch-login-design.md)) (🔨 không làm và không có quyền; không lưu bí mật nào vào repo, chat hay docs):
   - itch.io: đăng ký **OAuth app** (tên "BunDauPeo Web"; `redirect_uri` = địa chỉ trang trung gian hoặc `urn:ietf:wg:oauth:2.0:oob`), gửi `client_id` cho 🔨 (công khai).
   - Đặt trang trung gian `Web/itch-callback/callback.html` lên HTTPS (đã chốt GitHub Pages, spec 5) — sau Task 6.
   - UGS Dashboard, môi trường `development` (thử) rồi `demo`: bật **Custom ID**; tạo **service account** vai trò **Player Authentication Token Issuer**; lưu `key id` và `secret` vào **Secret Manager** tên `UGS_SA_KEY_ID`, `UGS_SA_KEY_SECRET` và **cho phép Cloud Code đọc**. Một service account riêng cho `demo`.
   - `demo`: **Username/Password KHÔNG cần bật** (đổi so với [demo-deploy](../../release/demo-deploy.md) hiện tại).
3. **Deploy module lên `development` rồi `demo` cần user cho phép riêng** trong kênh 🔨 (Task 1 Step 3, Task 7 Step 2). `production` **không** thuộc kế hoạch.
4. Khoá Unity theo 👑 CEO cho từng phiên có Unity (mục "Chia phiên").

## Global Constraints

- Không sửa/xoá tay `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`. **Không sửa tay `.unity`/`.asset`**: scene đổi bằng builder trong `ProjectSetup` rồi Rebuild. Di chuyển file bằng `AssetDatabase.MoveAsset`.
- **Git: worker không commit, không push.** Không để lẫn `.agents/`, `.vscode/`, `ServerModule/**/bin/`, `ServerModule/**/obj/`, ảnh chụp ngoài `docs/`, thay đổi `Settings.json` môi trường UGS, 3 dòng `m_BuildTarget: WebGL` trong `ProjectSettings.asset` (L-068).
- **Không bí mật trong repo, log, Console, chat, docs:** service account key, token itch.io, session/id token UGS. Module **không bao giờ log** secret/token/response của `ItchLogin`. `client_id` và `redirect_uri` là công khai (hằng trong `BunDauPeo.Rules/ItchConfig.cs`; để trống đến khi user đưa, mã chạy trả `Unavailable` khi trống).
- **Server là bản chính:** máy gửi **chỉ** `code`+`verifier`; server không nhận `user.id`/tên/token từ máy; `client_id`, `redirect_uri` cố định phía server.
- **D-005:** không field `PlayerSave` mới; Reset vẫn xoá toàn bộ dữ liệu game, luôn hỏi xác nhận, **giữ** liên kết itch.io. Dữ liệu lưu mới chỉ qua `PlayerSave`/`SaveService` (tên itch.io nằm ở khoá Cloud Save `itch`, không phải save game).
- **`ProtocolVersion` 3, `MinProtocolVersion` 3 giữ.** Không `CommandCode` mới. Mọi thay đổi module **chỉ thêm** (hàm mới + tham số giữ-khoá của Reset có mặc định cũ); đợt 3/4/5 chạy y nguyên khi bỏ cả đợt.
- **Điện thoại không đổi:** `Available`, hộp chọn cách, Google, tên + mật khẩu, thư ghim như cũ khi `WebDemo.IsWeb` sai. Test dùng tham số `isWeb` tường minh (L-068).
- Không `.Result`/`.Wait()`/`Thread` (chạy cả WebGL). Mọi lệnh lỗi không đổi gì; hàm tài khoản không ném (trả `AccountStatus`).
- **UI:** chỉ hình có sẵn của Unity, `Image`; tên object mới `<Tên>_PH_<rộng>x<cao>` theo spec 8.2; **chỉ 16:9, 1920×1080**; nền mờ hộp che cả thanh dưới; không `Button` mới giao dải y 0–120 ngoài thanh dưới. **Ảnh mô phỏng đã duyệt trước khi dựng UI** (Task 5).
- **Chữ:** mọi khoá đúng spec 3.2, có bản `En`, trong `UiText.Online.cs`; không chuỗi tiếng Việt trong code UI; kiểm bề rộng hộp bản Anh dài nhất (L-039).
- Test: không `[TestCase]` (L-012); "cài đặt sai nào vẫn qua test này" (L-006); lệnh có tiền/save/danh tính có ca "dịch vụ ngoài ném lỗi" (L-003); PlayMode bấm qua raycast `UiDriver.Click` (L-036); Setup/Rebuild xong mới chạy test (L-037); sau mỗi lượt build WebGL đưa target về Android rồi mới chạy test đầy đủ (L-068).
- Gọi UGS thật chỉ qua build/Editor đã đăng nhập (L-038); Task 1 thử trong build WebGL, không từ Editor mở bằng CLI.
- Code theo [code-style](../../guides/code-style.md). Sau mỗi task: Console không lỗi compile/warning mới; `git status --short` chỉ có file của task.

### Lệnh dùng chung

Kiểm `unity status` **thành một lệnh riêng** trước mọi lệnh batch (L-020). Lệnh batch cần Editor **đóng**.

```bash
unity test . --mode EditMode --output ../../bdp_BunDauPeo/tests.xml --timeout 600 -- -logFile ../../bdp_BunDauPeo/tests.log
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.RebuildRestaurantScene -logFile ../../bdp_BunDauPeo/rebuild.log
dotnet test ServerModule/BunDauPeoServer.sln
```

Build WebGL và Local test theo [unity-workflow](../../guides/unity-workflow.md) (mục WebGL / mẫu trang `PROJECT:BunDauPeoWeb`, L-067).

## Review Focus

Danh tính và token là phần dễ sai nhất; review kỹ theo thứ tự:

1. **Server không tin máy:** `ItchLogin` không dùng bất kỳ id/tên/token nào từ tham số ngoài `code`/`verifier`; `redirect_uri`, `client_id` hằng; verifier sai định dạng bị từ chối trước khi gọi mạng. Dò `grep` toàn module: không `Log*` nào có `code`, `verifier`, `token`, `secret`, response.
2. **Chiếm tài khoản:** hai người chơi cùng itch id; `Switch` chỉ trả token cho người **đã qua OAuth đúng itch id đó**; Huỷ bỏ token không lưu; không `ForceLink`; mã dùng lại/hết hạn → `InvalidCode`.
3. **Mất trả lời giữa chừng:** UGS đã liên kết mà khoá `itch` chưa ghi (hoặc máy mất trả lời): lần sau `ItchLogin` trả `Linked` và vá khoá; máy `RefreshAsync` rồi coi như thành công (giống đợt 3 `LinkAsync`).
4. **Reset/Xoá:** Reset giữ liên kết và khoá `itch` (test), Xoá tài khoản xoá khoá và người chơi, đăng nhập itch.io lại sau xoá cho một người chơi **mới** (kiểm thật, spec 6.2).
5. **Điện thoại không đổi:** `Available`, hộp chọn, `LinkAccountMailSource`, Google/tên + mật khẩu qua test cũ (không sửa test cũ để cho qua).
6. **Trình duyệt:** `postMessage` kiểm `origin`+`source`+`state`; `verifier`/`state` chỉ trong bộ nhớ; trang trung gian xoá query, không script ngoài; `window.open` không bị chặn trong cú bấm.

## Điều hướng agent

Đọc: spec này (mục 4–8), [online-3-design](../specs/2026-11-21-online-3-design.md) mục 8.3, code `UgsAccountService.cs`, `IAccountService.cs`, `AccountFlow.cs`, `AccountBoxes.cs`, `TitleView.cs`, `ProfilePopup.cs`, `MenuView.cs`, `GameBootstrap.cs` (dòng tạo `UgsAccountService`), `ServerModule/BunDauPeoServer/ServerModule.cs`, `StateStore.cs`, `docs/release/demo-deploy.md`. Lesson: `Grep "#process" docs/lessons/lesson.md` (L-020, L-036, L-037, L-038, L-067, L-068 đã nêu), `#ui`, `#script`, `#build`. (`#online`/`#security` chưa có trong sổ bài học.)

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 Thử rủi ro | module thử (nhánh bỏ), build WebGL nháp, **không** commit mã thử |
| 2 Web ẩn danh | `UgsAccountService`, `GameBootstrap`, `AccountBoxes`, `ProfilePopup`, tests |
| 3 Server | `ServerModule/**`, `Rules/ItchConfig.cs`, `Rules/ItchRules.cs`, `StateStore.cs`, dotnet tests |
| 4 Client lõi | `Core/IAccountService`, `IItchAuthorizer`, `Online/UgsAccountService`, `Core/LocalAccountService`, `UI/AccountFlow`, EditMode tests |
| 5 UI | `AccountBoxes`, `TitleView`, `ProfilePopup`, `MenuView`, `UiText.Online.cs`, scene builder, PlayMode tests, ảnh chụp |
| 6 Cầu nối + trang trung gian | `Online/Plugins/WebGL/ItchBridge.jslib`, `Online/Scripts/ItchBridge*.cs`, `Web/itch-callback/callback.html` |
| 7 Thử thật + docs | build WebGL, `demo`, `docs/release/demo-deploy.md`, streams, decisions |

Độc lập chạy song song được: **Task 2** (client, chỉ web) và **Task 3** (server, không Unity) không chung file → hai subagent/phiên cùng lúc được. Task 4 cần Task 3 xong phần giao diện DTO (`ItchLoginResponse`) nhưng viết được song song nếu chốt DTO trước (spec 6.1). Task 5–6 cần Task 4.

## Chia phiên 🔨 (đề xuất, ước lượng theo thang giờ làm việc của agent, gồm test; không gồm thời gian user làm việc ngoài)

| Phiên | Task | Model/effort (agent-routing) | Ước lượng | Khoá Unity |
|---|---|---|---|---|
| **O6-spike** | 1 | Opus high | ~2 giờ + chờ user (Dashboard, itch.io, deploy) | có (build WebGL) |
| **O6-a** (server) | 3 | Opus high | ~4–5 giờ | không (dotnet, deploy cần cho phép) |
| **O6-b** (client) | 2, 4, 5 | Sonnet high | ~6–8 giờ (Task 2 ~1 giờ, Task 4 ~2–3, Task 5 ~3–4) | có |
| **O6-c** (cầu nối + thử thật) | 6, 7 | Sonnet high | ~4 giờ + chờ user (itch.io trang nháp) | có |

Tổng ~16–19 giờ agent; thời gian thật phụ thuộc user làm Dashboard/itch.io/hosting. O6-b Task 2 làm **đầu tiên** (không chờ ai). O6-a và O6-b chạy **song song** sau duyệt (không chung file; chỉ chung DTO nên chốt `ItchLoginResponse` trước); O6-spike chạy **trước hết phần còn lại cần xác nhận** (nếu Custom ID không chạy thì spec đổi sang B, dừng và hỏi 🧭).

**Dừng và hỏi 🧭** khi: Task 1 cho thấy Custom ID/Secret Manager/HTTP ngoài không chạy (cần đổi sang phương án B hoặc bỏ tính năng), `window.open` không dùng được, hoặc cần thêm dịch vụ chưa chốt (hosting).

---

## Task 1: Thử rủi ro trên môi trường thật (cắt riêng được? **không**, trước khi tin spec)

Mục tiêu: biến các dòng "chưa xác minh" (spec 4.3, 6.2) thành đã/không. Mã thử là nháp, **không giao** (xoá khi xong); chỉ báo kết quả.

- [ ] **Step 1 (user):** làm mục 2 "Trước khi bắt đầu" cho `development`: Custom ID, service account, secret, `client_id`; một trang trung gian tạm (có thể file `callback.html` thô ở GitHub Pages) hoặc `oob`.
- [ ] **Step 2:** module thử trong nhánh bỏ: `Probe` hàm gọi (a) `api.itch.io/oauth/token` với mã giả → nhận `invalid_grant` (chứng minh HTTP ra ngoài chạy được), (b) `GetSecret` đọc `UGS_SA_KEY_ID` (không in ra), (c) Token Exchange v1 và v2, (d) Custom ID sign-in thử `externalId = "itch:test"` có và không kèm `accessToken` của người chơi, lặp lại lần hai cho **hai người chơi khác nhau** (xung đột trả gì), (e) xoá người chơi rồi gọi lại `externalId` cũ (có giải phóng không). **Chỉ ghi kết quả (mã lỗi, có/không), không ghi token.**
- [ ] **Step 3 (user cho phép deploy `development`):** deploy module thử; gọi từ build WebGL nháp.
- [ ] **Step 4:** bản WebGL nháp (một nút): `window.open` từ cầu nối trong iframe thật của **trang nháp itch.io** (Chrome, Firefox, Safari/Edge nếu có), kiểm opener của trang trung gian sau itch.io (COOP), SHA-256 + số ngẫu nhiên trong WebGL, `ProcessAuthenticationTokens` sau `SignOut`.
- [ ] **Step 5:** viết kết quả vào `docs/superpowers/specs/2026-12-11-web-itch-login-design.md` mục 4.3/6.2: đổi mỗi dòng "chưa xác minh" thành **đã xác minh/không** kèm ngày. Mã thử xoá. Chỉ sửa **dòng trạng thái**, không đổi hướng; cần đổi hướng thì dừng hỏi 🧭.
- Xong khi: mọi dòng "chưa xác minh" có đáp án; báo 🧭 nếu cần đổi hướng.

## Task 2: Web chỉ ẩn danh, bỏ UI tên + mật khẩu (độc lập, làm đầu tiên)

**Files:** `Online/Scripts/UgsAccountService.cs`, `Boot/Scripts/GameBootstrap.cs` (dòng tạo `UgsAccountService`), `UI/Scripts/AccountBoxes.cs`, `UI/Scripts/ProfilePopup.cs`, `Core/Scripts/UiText.Online.cs`, `Tests/AccountFlowTests.cs` (+ test mới).

- [x] **Step 1:** test đỏ trước: web (`isWeb` bật) → `IAccountService.Available` rỗng, Hồ sơ **không** hiện nút Liên kết, dòng Tài khoản hiện `account.web_anonymous`; điện thoại (`isWeb` tắt) giữ `{ UserPass }`/Google như cũ.
- [x] **Step 2:** `UgsAccountService` thêm tham số `allowUserPass` (mặc định `true` để điện thoại/test cũ không đổi); web truyền `false`. `ProfilePopup.RefreshAccount`: web ẩn nút khi không có cách nào; hiện dòng `account.web_anonymous` ("Ẩn danh · chỉ lưu trên trình duyệt này", spec 3.2 + 7.4 phương án A). `TitleView._accountButton` ẩn khi `Available` rỗng (web). `LinkAccountMailSource` tắt trên web.
- [x] **Step 3:** chữ `account.web_anonymous` có bản Anh (`UiTextTests`, `HardcodedTextTests`).
- [x] **Step 4:** EditMode + PlayMode xanh (đưa target về Android trước, L-068); Xoá tài khoản trên web vẫn có (không đổi).
- Xong khi: build WebGL không còn nút tên + mật khẩu ở Tiêu đề/Hồ sơ; điện thoại y nguyên. **Đây là bản tối thiểu của D-021 nếu mọi thứ sau bị cắt.**

## Task 3: Server `ItchLogin` (module, Rules, test dotnet)

**Files:** `Rules/ItchConfig.cs`, `Rules/ItchRules.cs`, `ServerModule/BunDauPeoServer/ItchAuth.cs`, `ServerModule.cs` (thêm hàm), `StateStore.cs` (`DeleteAllAsync` có tham số khoá giữ), `ServerModule/BunDauPeoServer.Tests/*`.

- [ ] **Step 1 (DTO trước, báo 🧭 để O6-b dùng):** `ItchLoginResponse { Status, Username, IdToken, SessionToken }`, `ItchLoginStatus { Linked, Switch, InvalidCode, Unavailable, ClientTooOld }` (**thêm cuối**, giá trị số cố định; spec 6.1), `ItchConfig { ClientId, RedirectUri, AuthorizeUrl }`.
- [ ] **Step 2: test đỏ** (`dotnet test`, giao diện giả `IItchApi`, `IAuthIssuer`, `ISecrets`): (a) mã đúng → `Linked`, ghi khoá `itch` `{id, username}`; (b) `invalid_grant` → `InvalidCode`, **không** gọi UGS; (c) danh tính đã thuộc người khác → `Switch` kèm token của chủ; (d) cùng người chơi gọi lại → `Linked` (idempotent, vá khoá `itch` nếu thiếu); (e) `verifier` sai định dạng (RFC 7636: 43–128 ký tự `[A-Za-z0-9-._~]`) bị từ chối **trước** khi gọi mạng; (f) `protocolVersion` < Min → `ClientTooOld`; (g) dịch vụ ngoài ném lỗi/timeout ở từng bước → `Unavailable`, không ghi gì dở; (h) giới hạn 1 lần/5 giây; (i) thu hồi token itch.io được gọi (cả khi `Switch`); (j) response/log không chứa token itch.io (ca "bắt chuỗi log").
- [ ] **Step 3: cài đặt** `ItchAuth`: kiểm đầu vào → đổi mã (`POST api.itch.io/oauth/token`) → `GET /profile` → thu hồi → đọc secret → Token Exchange → Custom ID (kèm `ctx.AccessToken` rồi dự phòng không kèm khi xung đột, đúng kết quả Task 1) → ghi khoá Protected `itch`. `HttpClient` dùng chung, timeout 4 giây mỗi lời gọi (module chạy tối đa 15 giây). `redirect_uri`/`client_id` lấy từ `ItchConfig`; **trống thì `Unavailable`**.
- [ ] **Step 4:** `ResetPlayer(recreate=true)` **giữ** khoá `itch` (`DeleteAllAsync` nhận tập khoá giữ, mặc định rỗng; Xoá tài khoản `recreate=false` xoá hết). Test: Reset giữ, Xoá không giữ, **bản điện thoại (không có khoá `itch`) y nguyên**.
- [ ] **Step 5 (dự phòng, chỉ làm nếu Task 1 cho thấy xoá người chơi không giải phóng `externalId`):** hàm `ItchUnlink` gọi trước Xoá tài khoản trên web; ghi chú trong báo cáo.
- [ ] **Step 6:** `dotnet test ServerModule/BunDauPeoServer.sln` xanh; đo số test. **Deploy `development`/`demo` cần user cho phép riêng**: dừng, hỏi user; 🔨 không deploy ngầm. Kiểm `grep` log (Review Focus 1).
- Xong khi: dotnet xanh; DTO chốt; module chưa deploy (hoặc deploy khi user cho phép).

## Task 4: Client lõi (giao diện, dịch vụ tài khoản, PKCE, luật `AccountFlow`)

**Files:** `Core/Scripts/IAccountService.cs` (`AccountMethod.Itch`, `AccountStatus.Blocked`, `Failed` thêm cuối), `Core/Scripts/IItchAuthorizer.cs`, `Core/Scripts/Pkce.cs`, `Online/Scripts/UgsAccountService.cs`, `Core/Scripts/LocalAccountService.cs`, `UI/Scripts/AccountFlow.cs`, `Boot/Scripts/GameBootstrap.cs`, tests.

- [x] **Step 1: test đỏ:** `Pkce` (challenge khớp vector RFC 7636 phụ lục B; verifier 43–128 ký tự hợp lệ; `state` ≥ 16 byte và khác mỗi lần); `AccountFlow.LinkAsync(Itch)` → `Ok`/`Conflict`/`Cancelled`/`Blocked`/`Failed`/`Offline`; xung đột + `hasProgress` sai (máy mới) → chuyển luôn không hỏi; xung đột + có tiến độ → hỏi, `Huỷ` không gọi gì thêm; lỗi **không đổi người chơi**; `LocalAccountService` giả đủ các nhánh (kể cả "mất trả lời rồi đã liên kết" như `UgsAccountService`); `IItchAuthorizer` giả.
- [x] **Step 2:** `UgsAccountService`: `LinkItchAsync`: bảo đảm khởi tạo + đã đăng nhập (ẩn danh nếu chưa, như Tiêu đề), `AuthorizeAsync` → gọi module `ItchLogin` → `Linked` (RefreshAsync đọc khoá `itch`, `Changed`) hoặc `Switch` (giữ token trong dịch vụ, trả `Conflict`); `SignInItchAsync`: `SignOut(false)` rồi `ProcessAuthenticationTokens` bằng token đã giữ (không OAuth lần hai; lỗi khôi phục như `SignInAsync`: đăng nhập ẩn danh lại). Token `Switch` **chỉ trong bộ nhớ**, bỏ khi Huỷ/đổi người/quá 2 phút. `RefreshAsync` đọc khoá Protected `itch` thêm tên `itch.io · <tên>`. Web: `Available = { Itch }`.
- [x] **Step 3:** `UgsErrors.MapAccount` ánh xạ lỗi itch (`InvalidCode`→`Failed`, `Unavailable`→`Failed`/`Offline` theo nguyên nhân). Không log token/code.
- [x] **Step 4:** EditMode xanh (số test ghi trong báo cáo); điện thoại không đổi (test cũ nguyên).
- Xong khi: luật chạy hết bằng giả; chưa có UI, chưa có trình duyệt.

## Task 5: UI (hộp itch.io, Tiêu đề, Hồ sơ, Menu, chữ), ảnh mô phỏng đã duyệt

**Files:** `UI/Scripts/AccountBoxes.cs`, `TitleView.cs`, `ProfilePopup.cs`, `MenuView.cs`, `Core/Scripts/UiText.Online.cs`, scene builder `ProjectSetup`, `Tests/PlayMode/*`.

- [x] **Step 1:** [ảnh mô phỏng](../specs/2026-12-11-web-itch-login-mockup.html) user đã duyệt 2026-12-11; nếu 🔨 phải đổi bố cục khác ảnh thì hỏi user trước.
- [x] **Step 2: test đỏ PlayMode** (web giả, `UiDriver.Click`): Tiêu đề có nút itch.io mở hộp Giới thiệu; Tiếp tục → Chờ (giả `IItchAuthorizer` hoàn tất) → Chuyển (hộp có tên); Hồ sơ ẩn danh có nút, đã đăng nhập hiện tên, không nút; Menu đã đăng nhập có Đăng xuất + hộp xác nhận; Xoá tài khoản có dòng itch.io; điện thoại (web tắt) **không có nút itch.io**, hộp chọn cách như cũ.
- [x] **Step 3:** dựng `ItchBox_PH_900x520` (+ biến thể 900×700 có ô dán, ô dán **ẩn** tới Task 6), `MenuItchLogoutBtn_PH_700x100`; bỏ qua hộp chọn cách khi `Available` chỉ có Itch; chữ spec 3.2 (bản Anh, bề rộng).
- [x] **Step 4:** `Capture1080` từng màn mới (VI + EN) ra `D:/bdp_BunDauPeo/shots/`, so ảnh mô phỏng; lệch bố cục thì hỏi user (không tự chấp nhận). Màn mới 1920×1080, không dải y 0–120 ngoài thanh dưới.
- [x] **Step 5:** EditMode + PlayMode xanh; Console sạch; `UiTextTests`/`HardcodedTextTests` xanh; điện thoại không đổi.
- Xong khi: UI chạy bằng giả; chưa có popup trình duyệt thật.

## Task 6: Cầu nối trình duyệt và trang trung gian (cắt riêng được: ô dán)

**Files:** `Online/Plugins/WebGL/ItchBridge.jslib`, `Online/Scripts/ItchBridge.cs` (bản WebGL + bản Editor giả), `Web/itch-callback/callback.html`, tests EditMode cho phần C# thuần (phân tích message, kiểm `state`, hết thời gian).

- [x] **Step 1: test đỏ:** phân tích message (đúng `type`, `state`, `origin`; sai `state` bị bỏ; `error=access_denied` → `Cancelled`; hết 5 phút → `Timeout`; `window.open` trả null → `Blocked`; dán mã hợp lệ/không).
- [x] **Step 2:** `ItchBridge.jslib` theo spec 8.3 (một `pointerup`, `window.open`, `message` listener kiểm `origin`+`source`+`state`); chỉ biên dịch khi `UNITY_WEBGL && !UNITY_EDITOR`. Bản WebGL của `IItchAuthorizer` dùng `Pkce` (Task 4) tạo `verifier`/`state`, dựng URL từ `ItchConfig`.
- [x] **Step 3:** `callback.html` (≤ ~40 dòng, **không script ngoài**): đọc query, `history.replaceState` xoá query, `opener.postMessage({type,code,state,error}, "https://html-classic.itch.zone")`; không có opener thì hiện mã + nút Sao chép; tự đóng sau 1 giây khi gửi được. Không chứa bí mật; `client_id` không cần trong trang.
- [x] **Step 4:** ô dán (spec ảnh 2c) bật sau 20 giây chờ hoặc khi Task 1 cho thấy opener hỏng (chọn mặc định theo Task 1). Cắt nếu opener ổn trên mọi trình duyệt thử.
- [x] **Step 5:** build WebGL thử ở `localhost` (origin cho phép thêm trong bản thử): bấm được hộp, cửa sổ mở, trang trung gian gửi mã về (mã giả đủ để kiểm đường truyền); target về Android sau build. *(2026-12-11 O6-b2: build Release 21,1 MB chạy ở localhost:8000 trong pane trình duyệt của app. Đã kiểm: nút Tiêu đề, hộp, `window.open` (pane chặn popup tự động: hộp báo bị chặn đúng), PKCE/SHA-256/số ngẫu nhiên chạy trong WebGL, thư giả sai state/source/origin bị bỏ, thư đúng bị tiêu thụ và game gọi UGS `anonymous`. CHƯA kiểm: popup thật qua itch.io (opener/COOP), `postMessage` thật từ `callback.html` (chỉ kiểm nhánh không opener). Việc đó nằm ở web-publish-manual mục G.)*
- Xong khi: đường mã từ cửa sổ OAuth về game chạy trong trình duyệt thật bằng đối tượng giả phía server.

## Task 7: Thử thật trên `demo`, docs, báo cáo

- [ ] **Step 1 (user):** hoàn tất việc user mục 2 cho `demo` (Custom ID, service account riêng, secret, OAuth app, trang trung gian HTTPS); điền `ItchConfig.ClientId`/`RedirectUri` (công khai).
- [ ] **Step 2 (user cho phép deploy `demo`):** deploy theo [demo-deploy](../../release/demo-deploy.md) mục 2; `Dev*` vẫn `DevOnly`; **đặt lại môi trường `development`** và không commit `Settings.json`.
- [ ] **Step 3: thử thật** (build WebGL → trang nháp itch.io, nhiều trình duyệt): ẩn danh → Đăng nhập itch.io giữ tiến độ; F5; xoá dữ liệu trình duyệt rồi đăng nhập lại = tiến độ cũ; trình duyệt thứ hai đăng nhập cùng itch.io = hộp Chuyển (và chuyển luôn khi chưa tiến độ); Huỷ giữ nguyên; Đăng xuất; Reset giữ liên kết; Xoá tài khoản rồi đăng nhập lại cho người chơi mới; popup bị chặn → hộp lỗi; hết hạn 5 phút; mất mạng giữa chừng; điện thoại (APK) không đổi. Ghi kết quả từng mục.
- [ ] **Step 4: docs** (chỉ sửa đúng sự thật đổi): [demo-deploy](../../release/demo-deploy.md) (bỏ Username/Password; thêm Custom ID, service account, Secret Manager, OAuth app, trang trung gian, mục thử); [decisions](../../decisions/decisions.md) D-021 trạng thái (thêm "làm xong" và flow code + PKCE nếu 🧭 muốn chép); [streams/online.md](../../studio/streams/online.md) do 🧭 ghi; [ui-screens](../../references/ui-screens.md) nếu có ảnh mới; ghi bài học vào [lesson.md](../../lessons/lesson.md) **ngay** nếu có sai sót/được sửa (kể cả thêm tag `#online`/`#security` nếu dùng).
- [ ] **Step 5:** EditMode + PlayMode + dotnet xanh; đo (không áp dụng hiệu năng ngoài dung lượng build WebGL: ghi nếu đổi > 10%, `performance.md`).
- [ ] **Step 6:** báo cáo cuối kênh (mẫu `brief.md`) cho 📋 và 🧭.

## Thứ tự cắt khi trễ

Giữ: Task 2, Task 3, Task 4, Task 5 lõi (liên kết + chuyển), Task 6 (cầu nối + trang trung gian), Task 7 Step 3 mục đầu. Cắt theo thứ tự: ô dán mã (Task 6 Step 4) → tên itch.io (chỉ "itch.io", bỏ khoá `itch` hiển thị; vẫn giữ khoá nếu Reset đã dựa vào) → Đăng xuất (Task 5 Step 3) → nút ở Tiêu đề (vẫn có ở Hồ sơ); **Đăng xuất itch.io đã chốt làm**, chỉ cắt khi thật trễ (thứ tự cắt giữ nguyên theo user) → tắt thư ghim → **cả tính năng** (giữ Task 2: web vẫn chơi ẩn danh đúng D-021, chỉ chưa có cách giữ dữ liệu giữa máy; ghi rõ cho người chơi trong Hồ sơ).
