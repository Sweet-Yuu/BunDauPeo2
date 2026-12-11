# Hướng dẫn đăng bản web lên itch.io (có đăng nhập itch.io), từng bước cho user

> **Đọc khi:** đăng bản web lần đầu, hoặc cập nhật bản web / đổi server sau khi đã đăng.
> **Cập nhật khi:** quy trình build, deploy `demo`, cấu hình itch.io hoặc trang trung gian đổi.
> Gộp từ [demo-deploy](demo-deploy.md) (checklist môi trường `demo`) + [spec itch.io mục 15](../superpowers/specs/2026-12-11-web-itch-login-design.md) + lệnh build WebGL. Quyết định gốc: D-020, D-021.

**Bạn không cần biết lập trình.** Làm tuần tự A → H. Tên nút/menu của itch.io, GitHub, Unity Dashboard có thể khác chút so với chữ dưới đây (họ hay đổi giao diện): không thấy đúng chữ thì tìm mục gần nghĩa nhất, hoặc xem tài liệu của dịch vụ; nhờ 🧭 Online #1 nếu kẹt.

**Quy tắc an toàn (đọc kỹ):**
- **Không bao giờ** dán `secret` của service account, token itch.io hay mật khẩu vào chat, file trong repo, ảnh chụp màn hình. Chỗ duy nhất giữ khoá là **Secret Manager** trên Unity Dashboard (bước C).
- Chỉ có **hai giá trị công khai** bạn được ghi vào mã: `Client ID` của itch.io và địa chỉ trang trung gian (bước A, B).
- Làm trên môi trường **`demo`**. **Không** đụng `production` (bản điện thoại).

**Hai kiểu việc trong hướng dẫn này:**
- Phần **làm** (A–F, H): bấm theo số.
- Phần **thử** (G): danh sách thử trước khi gửi link cho người chơi. Vài mục là "chưa xác minh" (chưa ai thử thật vì cần tài khoản của bạn): kết quả thử quyết định bản web đăng nhập itch.io có chạy hay không, nên **đừng bỏ qua G**.

## Tóm tắt thứ tự

| Bước | Việc | Làm ở đâu |
|---|---|---|
| A | Trang game itch.io (nháp) + đăng ký OAuth app | itch.io |
| B | Trang trung gian trên GitHub Pages | GitHub |
| C | Môi trường `demo`: bật dịch vụ, service account, secret | Unity Dashboard |
| D | Điền hai giá trị công khai vào mã, deploy module lên `demo` | Unity Editor + file mã |
| E | Build WebGL Release, nén zip | Terminal |
| F | Upload lên itch.io, công khai/riêng | itch.io |
| G | Danh sách thử | Trình duyệt |
| H | Lần sau cập nhật bản mới | — |

---

## A. itch.io: trang game và OAuth app

### A1. Tạo trang game (nháp, chưa công khai)

1. Đăng nhập itch.io → menu tên bạn góc trên phải → **Dashboard** → **Create new project**.
2. **Title:** `BunDauPeo` (hoặc tên bạn muốn). **Kind of project:** chọn **HTML**.
3. **Uploads:** bấm **Upload files**, chọn file zip ở bước E (chưa có thì bỏ qua, quay lại sau bước E). Sau khi upload xong, tích ô **This file will be played in the browser**.
4. **Embed options** (mục khung chơi trong trang):
   - **Viewport dimensions:** nhập **1920** (rộng) × **1080** (cao). Game chỉ đúng khung 16:9.
   - Bật **Fullscreen button** (nút toàn màn hình).
   - Mục chọn kiểu nhúng: giữ **Embed in page** (khung chơi nằm trong trang).
5. **Visibility & access:** chọn **Draft** (chỉ bạn thấy) khi đang thử. Để người khác thử mà chưa công khai: chọn **Restricted** (cần link kín/mật khẩu).
6. Bấm **Save**. Ghi lại địa chỉ trang game (dạng `https://<tên-bạn>.itch.io/<tên-game>`).

### A2. Chốt địa chỉ trang trung gian (cần trước khi đăng ký OAuth app)

Trang trung gian (bước B) có địa chỉ cố định:

`https://<tên-GitHub-của-bạn>.github.io/bundaupeo-itch-callback/callback.html`

Ví dụ GitHub của bạn tên `abc` thì địa chỉ là `https://abc.github.io/bundaupeo-itch-callback/callback.html`. **Ghi lại chính xác từng ký tự**; đổi tên repo ở bước B về sau là phải sửa lại cả OAuth app lẫn mã (D4).

### A3. Đăng ký OAuth app

1. Trên itch.io: menu tên bạn → **Settings** → mục **OAuth applications** (nếu không thấy, xem [tài liệu itch.io OAuth](https://itch.io/docs/api/oauth)).
2. Tạo mới: **Name:** `BunDauPeo Web`. **Redirect URI / Authorization callback URL:** dán địa chỉ ở A2.
3. Lưu, rồi chép **Client ID** (là chuỗi công khai, không phải bí mật).
4. Luồng này **không có client secret**. Nếu trang hiện ô secret thì **đừng chép cho ai**.

> **Mục thử (G7):** itch.io chỉ ghi "một" Authorization callback URL. Mã đăng nhập dùng **một** địa chỉ. Nếu bạn muốn thử máy bàn ở `localhost` thì phải đăng ký thêm một OAuth app thử riêng, hoặc tạm đổi địa chỉ; trong hướng dẫn này không cần.

---

> **Rủi ro đã chấp nhận cho bản demo.** Mã đăng nhập itch.io được gửi về địa chỉ `html-classic.itch.zone`. Địa chỉ này có thể là chung cho mọi game HTML5 trên itch.io, nên một game khác trên itch.io (do người xấu làm) về lý thuyết có thể lừa người chơi bấm đăng nhập rồi chiếm tài khoản game của họ. Ta chấp nhận vì bản demo không có tiền thật. Trước khi làm bản có tiền thật, phải cho game chạy ở một địa chỉ riêng (xem D-021). Mục G5b cho cách kiểm host này có chung thật không.

## B. GitHub Pages: trang trung gian

File trang đã có sẵn trong repo game: `D:\Unity\BunDauPeo\Web\itch-callback\callback.html` (không chứa bí mật; chỉ nhận mã đăng nhập từ itch.io rồi chuyển về game).

1. Đăng nhập GitHub → dấu **+** góc trên phải → **New repository**.
2. **Repository name:** `bundaupeo-itch-callback` (đúng tên ở A2). Chọn **Public**. Bấm **Create repository**.
3. Trong repo mới: **uploading an existing file** (hoặc **Add file → Upload files**). Kéo file `callback.html` ở trên vào, bấm **Commit changes**. (Tên file phải đúng `callback.html`, nằm ở thư mục gốc repo.)
4. Repo → **Settings** → **Pages** (cột trái). **Source:** *Deploy from a branch*. **Branch:** `main`, thư mục `/ (root)` → **Save**. Đợi 1–3 phút.
5. Mở địa chỉ ở A2 trong trình duyệt. **Đạt:** thấy chữ "Không có mã. Hãy đăng nhập từ trong game." (vì bạn mở trực tiếp, chưa có mã). Không mở được thì đợi thêm hoặc kiểm tên repo/tên file.

---

## C. Unity Dashboard: môi trường `demo`

Môi trường `demo` đã tạo (ID `0c9e350a-b2ad-49da-8c2c-964cc3b7a041`) nhưng **chưa bật gì**. Mở Dashboard (cloud.unity.com; bạn tự đăng nhập) → project **BunDauPeo** → chọn môi trường **`demo`** (không phải `development`, không phải `production`).

1. **Authentication** → bật **Anonymous**.
2. **Authentication** → **Identity providers** → thêm **Custom ID** ([tài liệu](https://docs.unity.com/en-us/authentication/platform-signin/custom-id)).
3. **Không** bật Username/Password (bản web không dùng nữa).
4. Bật **Cloud Save** và **Cloud Code**.
5. **Service account** (cấp tổ chức, mục *Service accounts* của Unity Dashboard):
   1. Tạo mới tên `bdp-itch-issuer-demo` (mỗi môi trường một cái riêng).
   2. Gán cho project BunDauPeo **đúng một vai trò:** **Player Authentication Token Issuer**. Không vai trò nào khác.
   3. Tạo **key**. Unity chỉ hiện `key id` và `secret` **một lần duy nhất**: để cửa sổ mở, sang bước 6 dán thẳng. **Không** lưu ra file, **không** chụp ảnh, **không** gửi chat.
6. **Secret Manager**: tạo **hai** secret, đúng tên (code đọc theo tên này, sai một ký tự là hỏng):
   - `UGS_SA_KEY_ID` = giá trị `key id`
   - `UGS_SA_KEY_SECRET` = giá trị `secret`

   Mỗi secret bật cho phép **Cloud Code** đọc ([tài liệu](https://docs.unity.com/en-us/services/secret-manager/tutorials/integrations/cloud-code/modules)). Lỡ làm mất khoá thì tạo key mới (service account → Keys) và cập nhật lại hai secret.
7. Xem hạn mức (MAU, số lệnh Cloud Code) trong Dashboard trước khi công khai.

> **Mục thử (G8):** chưa rõ Secret Manager có tách theo môi trường hay dùng chung. Nhìn Dashboard: nếu secret dùng chung giữa môi trường thì báo 🧭 Online #1 (service account `demo` và `development` sẽ dùng chung khoá, khác dự định).

**Xoay khoá** (khi nghi lộ hoặc có người rời dự án): tạo key mới cho service account → cập nhật hai secret (Cloud Code cache secret tối đa 5 phút, đợi) → thử một lần đăng nhập itch.io (G1) → **rồi** xoá key cũ. Nghi lộ thì xoá key cũ ngay (đăng nhập itch.io tạm hỏng, chơi ẩn danh vẫn bình thường).

---

## D. Điền giá trị công khai và deploy module lên `demo`

### D1. Chỗ nhập `ClientId` và `RedirectUri` (chỉ có hai chỗ này)

Mở file `D:\Unity\BunDauPeo\Assets\_Project\Rules\ItchConfig.cs` bằng Notepad hoặc VS Code. Có hai dòng (dòng 7 và 8):

```
public const string ClientId = "";
public const string RedirectUri = "";
```

Điền giữa hai dấu ngoặc kép:
- Dòng 7 `ClientId`: Client ID ở A3.
- Dòng 8 `RedirectUri`: địa chỉ trang trung gian ở A2 (chính xác từng ký tự, giống hệt cái đã nhập ở OAuth app).

Ví dụ sau khi điền (giá trị minh hoạ):
```
public const string ClientId = "aBcDeF123";
public const string RedirectUri = "https://abc.github.io/bundaupeo-itch-callback/callback.html";
```
Giữ nguyên dòng 9 `AuthorizeUrl`. Lưu file.

**Để trống thì sao:** game web vẫn chạy ẩn danh bình thường, chỉ **không có nút Đăng nhập itch.io** (không lỗi).
**Sau khi sửa file này bạn phải làm cả hai:** (D3) deploy module lại (server đọc cùng hai giá trị này) **và** (E) build web lại. Quên một trong hai thì đăng nhập itch.io báo lỗi.

### D2. Trước khi deploy

- [ ] Nhờ 🧭 Online #1 xác nhận `dotnet test ServerModule/BunDauPeoServer.sln` xanh và `GameData.json` khớp (đã xuất lại nếu danh sách màn/chương đổi).

### D3. Deploy (bạn tự làm, đây là chỗ duy nhất đẩy lên server thật)

Theo [demo-deploy](demo-deploy.md) mục 2:
1. Mở Unity Editor (project BunDauPeo).
2. **Project Settings → Services**: đặt môi trường là **`demo`** (chỉ để deploy).
3. Mở **Deployment Window**, chọn `Assets/_Project/Online/Cloud/BunDauPeoServer.ccmr`, bấm **Deploy**.
4. Kiểm trên Dashboard (môi trường `demo`): module `BunDauPeoServer` có mặt.
5. **Đặt lại môi trường Editor về `development`** (D-013).
6. `git status` **không** được có file cấu hình môi trường đổi. Có thì báo 📋/🧭, đừng commit.

Lệnh `Dev*` không chạy ở `demo` (chỉ `development`): thử một lệnh `Dev*` phải trả `DevOnly`.

### D4. Đổi tên repo trang trung gian về sau

Phải sửa: OAuth app (A3), `RedirectUri` (D1), rồi D3 + E lại.

---

## E. Build WebGL Release và nén zip

> Build WebGL **đổi target của Unity Editor** thành WebGL. Sau đó phải đưa về Android (E4), nếu không test và build Android sai (L-068).

1. **Đóng hẳn Unity Editor.** Mở Terminal (PowerShell) ở thư mục `D:\Unity\BunDauPeo`.
2. Chạy (mất ~10 phút, in ra nhiều dòng; chờ tới khi xong):

```powershell
unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.BuildRelease --output-path ../../bdp_BunDauPeo/web/release --log-file ../../bdp_BunDauPeo/web/build-release.log --timeout 5400 --no-tail
```

3. **Đạt khi:** lệnh kết thúc không báo lỗi, file `D:\bdp_BunDauPeo\web\build-release.log` có dòng `BuildWebGLRelease OK` kèm tổng MB (≤ 50 MB nén), và thư mục `D:\bdp_BunDauPeo\web\release` có `index.html`. Không đạt: gửi 20 dòng cuối của file log cho 🧭 Online #1.
4. **Đưa Editor về Android** (bắt buộc, sau mỗi lần build web):

```powershell
unity run . -- -buildTarget Android -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyBuildSettings
```

   Rồi mở `git status`: nếu `ProjectSettings/ProjectSettings.asset` bị đổi (dòng `m_BuildTarget: WebGL`), báo 📋/🧭 gỡ 3 dòng đó, đừng commit.
5. **Nén zip** (file `index.html` phải nằm ở **gốc** của zip, không nằm trong thư mục con):

```powershell
Compress-Archive -Path D:\bdp_BunDauPeo\web\release\* -DestinationPath D:\bdp_BunDauPeo\web\bundaupeo-web.zip -Force
```

   Mở zip kiểm: thấy `index.html`, thư mục `Build`, `TemplateData` ngay ở ngoài cùng.

**Thử nhanh trên máy trước khi upload (tuỳ chọn):**
```powershell
python -m http.server 8000 --directory D:\bdp_BunDauPeo\web\release
```
Mở `http://localhost:8000`. Bản `callback.html` thật (đã đưa lên GitHub Pages) **chỉ** gửi mã về `html-classic.itch.zone`, nên ở `localhost` đăng nhập itch.io sẽ không tự nhận mã (vẫn dán mã tay được). Muốn thử tự nhận mã ở máy bàn: dùng file `Web\itch-callback\callback.localtest.html` (thêm `localhost:8000` và `127.0.0.1:8000`), **KHÔNG đưa file này lên GitHub Pages**; phải tạm đưa nó thành `callback.html` ở một repo thử riêng và đăng ký OAuth app thử riêng. Nhớ rằng game web nối thẳng môi trường `demo` thật (bước C, D phải xong). Kết quả cuối cùng (G) vẫn phải kiểm ở trang itch.io thật.

---

## F. Upload lên itch.io, công khai hoặc riêng

1. itch.io → Dashboard → game của bạn → **Edit game**.
2. **Uploads:** xoá file zip cũ (nếu có), **Upload files** chọn `D:\bdp_BunDauPeo\web\bundaupeo-web.zip`, đợi xong, tích **This file will be played in the browser**.
3. Kiểm **Embed options** như A1 (1920 × 1080, Fullscreen button).
4. **Save**. Mở trang game ở chế độ xem trước (nút **View page**) và chơi thử ngay (xem G).
5. **Chỉ khi G đã đạt:** đổi **Visibility & access** sang **Public** (công khai) hoặc **Restricted** (riêng, gửi link/mật khẩu cho người được mời) → **Save**.
6. Gửi link cho người chơi.

---

## G. Danh sách thử trước khi gửi người chơi

Thử trên **trang itch.io của game** (nháp/riêng), bằng Chrome trước. Mỗi mục ghi: làm gì → thấy gì thì **đạt** → không đạt thì báo ai. **Báo = 🧭 Online #1**, kèm: tên mục, trình duyệt, ảnh chụp màn hình (đừng chụp thanh địa chỉ lúc có mã `code=`, và không gửi token).

### G0. Nền tảng (làm trước)

1. Mở trang game → bấm Play. **Đạt:** vào Tiêu đề, chạm bắt đầu thì vào quán, chơi được; có nút **Đăng nhập itch.io** ở Tiêu đề. **Không đạt:** không có nút → `ClientId`/`RedirectUri` chưa điền hoặc quên build lại (D1, E); không vào được game → báo, kèm có Dashboard `demo` bật đủ Anonymous/Cloud Save/Cloud Code chưa.
2. Bấm F5. **Đạt:** vẫn là tiến độ cũ (ẩn danh giữ trong trình duyệt).

### G1. Đăng nhập itch.io lần đầu giữ tiến độ

**Làm:** chơi một chút để có tiến độ (ví dụ tiêu một ít tiền) → Hồ sơ (bấm avatar) → **Đăng nhập itch.io** → **Tiếp tục** → cửa sổ itch.io mở, đăng nhập itch.io nếu được hỏi → **Cho phép** (Authorize).
**Đạt:** cửa sổ tự đóng sau ~2 giây, hộp trong game đóng, dòng Tài khoản đổi thành **itch.io · &lt;tên itch.io&gt;**, **tiến độ vẫn nguyên**, nút đăng nhập biến mất.
**Không đạt → báo:**
- Hộp báo "Trình duyệt đã chặn cửa sổ" → mục G4.
- Cửa sổ itch.io mở nhưng **không tự đóng**, hiện mã dài + nút **Sao chép** → bình thường nếu itch.io cắt liên kết giữa hai cửa sổ: bấm Sao chép, quay lại game, **đợi 20 giây** cho ô dán hiện, dán mã, **Xác nhận mã**. Nếu cách này đạt thì báo "mở cửa sổ OK nhưng mã không tự về, phải dán" (mục "opener" ở G5).
- Báo "itch.io hoặc server chưa xác minh được": báo ngay, kèm giờ thử (để tra log server). Đây là chỗ các mục "chưa xác minh" của server (G6) hay hỏng.

### G2. Đổi máy / xoá dữ liệu trình duyệt

**Làm:** (a) mở trang game ở **trình duyệt thứ hai** (hoặc cửa sổ ẩn danh) → Tiêu đề → **Đăng nhập itch.io** → Tiếp tục → Cho phép. (b) Ở trình duyệt đầu, xoá dữ liệu trang rồi làm lại.
**Đạt:** máy mới chưa có tiến độ thì **vào thẳng tiến độ itch.io** (không hỏi); ra Tiêu đề rồi vào quán thấy tiến độ ở G1. Nếu máy mới đã có tiến độ ẩn danh thì hiện hộp **Chuyển tài khoản** nêu tên itch.io: **Chuyển** → về Tiêu đề, vào lại thấy tiến độ itch.io; **Huỷ** → giữ nguyên tiến độ ẩn danh, không đổi gì.
**Không đạt → báo:** vào ra người chơi mới/trống dù đã đăng nhập đúng tài khoản itch.io.

### G3. Đăng xuất, Reset, Xoá tài khoản

1. Menu → **Đăng xuất itch.io** → xác nhận. **Đạt:** về Tiêu đề; chạm bắt đầu là người chơi **mới** (tiến độ trống); đăng nhập itch.io lại thì có lại tiến độ cũ.
2. Đã đăng nhập itch.io → Menu → **Reset dữ liệu** (xác nhận). **Đạt:** tiến độ về như game mới, **vẫn đăng nhập itch.io** (Hồ sơ vẫn hiện tên).
3. Menu → **Xoá tài khoản** (hộp có dòng "Tài khoản itch.io của bạn không bị ảnh hưởng"). **Đạt:** về Tiêu đề, chạm thì thành người chơi mới trống; **đăng nhập itch.io lại cho ra người chơi mới (không phải tiến độ cũ, không lỗi)**.
   - **Không đạt → báo** (mục G6-xoá): đăng nhập itch.io sau khi xoá báo lỗi, hoặc ra lại tiến độ cũ.

### G4. Cửa sổ bị chặn / không mở

**Làm:** Chrome → biểu tượng chặn cửa sổ bật lên trên thanh địa chỉ (hoặc cài đặt trang) → **chặn** cửa sổ bật lên cho trang game → Đăng nhập itch.io → Tiếp tục.
**Đạt:** hộp báo "Trình duyệt đã chặn cửa sổ…" và nút **Mở lại cửa sổ**; cho phép cửa sổ bật lên rồi bấm Mở lại → chạy bình thường. Thử cả Firefox, Edge, Safari nếu có.
**Không đạt → báo:** trình duyệt nào, cửa sổ **không mở dù chưa chặn** (đây là mục "window.open trong iframe itch.io" chưa xác minh).

### G5. Mục "chưa xác minh" phía trình duyệt (cần thử thật, báo 🧭)

| # | Làm gì | Đạt khi | Không đạt thì |
|---|---|---|---|
| 1 | G1 ở Chrome, Firefox, Edge, Safari (có cái nào thử cái đó) | cửa sổ itch.io **mở được ngay khi bấm Tiếp tục** (không bị chặn) trong khung game itch.io | báo trình duyệt nào bị chặn (có thể phải đổi cách mở cửa sổ) |
| 2 | G1: sau **Cho phép**, xem cửa sổ có **tự đóng** và game có nhận mã không | tự đóng, game nhận mã ngay | báo "opener bị cắt" (itch.io có thể đặt chính sách cắt liên kết giữa cửa sổ); ô dán 20 giây là cách dự phòng, báo xem nó có đủ dùng không |
| 3 | G1 trên **điện thoại** (trình duyệt di động) | mở được và quay lại được | báo (bản web trên điện thoại không bắt buộc) |
| 4 | Mở game, bấm Đăng nhập itch.io | game mở cửa sổ (nghĩa là tạo mã PKCE trong trình duyệt chạy được: SHA-256 và số ngẫu nhiên) | không có cửa sổ và không có hộp lỗi chặn → báo kèm ảnh Console (F12, tab Console) |
| 5 | (OAuth app) xem cài đặt app có nhận được **nhiều** Redirect URI không | chỉ cần biết: ghi "một / nhiều" | không cần làm gì nếu chỉ một; thử máy bàn dùng `callback.localtest.html` (xem E), không đưa lên GitHub Pages |

### G5b. `html-classic.itch.zone` có dùng chung giữa các game không (rủi ro đã chấp nhận, D-021)

**Làm:** tạo **hai** trang game nháp khác nhau trên itch.io (ví dụ game thật và một trang thử tên khác), mỗi trang up một bản HTML5 bất kỳ (kể cả bản này) và mở bằng Play. Ở mỗi trang bấm F12 → Console, gõ `location.origin` rồi Enter, ghi lại kết quả. Ở trang 1 gõ `localStorage.setItem('x','1')`; ở trang 2 gõ `localStorage.getItem('x')`.
**Thấy gì thì kết luận gì:**
- Hai `location.origin` **giống nhau** (đều `https://html-classic.itch.zone`) hoặc trang 2 đọc được `'1'`: host **dùng chung** → rủi ro ở "Rủi ro đã chấp nhận" đúng thật. Vẫn chấp nhận cho demo; trước bản có tiền thật phải chạy ở địa chỉ riêng.
- `location.origin` **khác nhau** (mỗi game một địa chỉ) và trang 2 đọc ra `null`: host không chung → rủi ro nhẹ hơn; báo để sửa lại ghi chú.
**Báo:** 🧭 Online #1, kèm hai giá trị `location.origin` và kết quả `localStorage` (không gửi token hay mã `code=`). Xong thì xoá hai trang nháp thử.

### G6. Mục "chưa xác minh" phía server (O6-a), cần thử thật trên `demo`

Chính các điều này do 🧭 Online #1 ghi là chưa kiểm vì cần Dashboard/itch.io thật. Làm G1–G3 bình thường; **báo ngay** nếu thấy đúng triệu chứng:

| Điều chưa xác minh | Triệu chứng nếu sai | Báo |
|---|---|---|
| Địa chỉ/tên trường của itch.io (`api.itch.io`: đổi mã, lấy profile) | G1 báo "chưa xác minh được" dù mọi thứ khác đúng; mã luôn bị từ chối | 🧭 |
| Token Exchange của UGS (phiên bản v1/v2 đường dẫn) | G1 báo lỗi xác minh sau khi itch.io cho phép | 🧭 |
| Custom ID **kèm token người chơi hiện tại** để liên kết đúng người đang chơi | G1: sau đăng nhập ra người chơi **mới/trống** thay vì giữ tiến độ | 🧭 |
| Custom ID báo xung đột (409) khi danh tính đã thuộc người khác | G2: máy có tiến độ ẩn danh đăng nhập itch.io đã có chủ → không hiện hộp Chuyển mà báo lỗi | 🧭 |
| **Xoá người chơi giải phóng `externalId`** | G3 bước 3: đăng nhập itch.io lại sau Xoá tài khoản bị lỗi hoặc ra tiến độ cũ | 🧭 (cần thêm hàm `ItchUnlink`, đã có dự phòng trong kế hoạch) |
| Secret Manager đọc được hai secret, Cloud Code được phép đọc | G1 báo "chưa xác minh được" ngay cả khi itch.io cho phép | 🧭 (kiểm lại bước C6) |
| Giới hạn 1 lần/5 giây trong bộ nhớ module | bấm Xác nhận liên tục báo lỗi | không cần báo |
| itch.io trả 4xx thì coi như mã sai (`InvalidCode`) | mã đã dùng hoặc hết hạn → báo "chưa xác minh được" (đúng) | không cần báo |

### G7. Mất mạng và hết giờ

- Đang chờ ở hộp itch.io, **tắt mạng** rồi hoàn tất ở cửa sổ itch.io: **đạt** khi hiện hộp mất kết nối, **Thử lại** làm tiếp được, không đổi gì.
- Mở hộp rồi **đợi hơn 5 phút**: **đạt** khi hiện "Hết thời gian chờ. Thử lại nhé." và nút Mở lại cửa sổ.
- Ở cửa sổ itch.io bấm **Deny/Từ chối** (không cho phép): **đạt** khi hiện "Bạn đã không cho phép trên itch.io."

### G8. Môi trường và dữ liệu

- Dashboard `demo` → Authentication/Cloud Save: sau các lần thử thấy người chơi tăng (đúng). Xoá bớt người chơi thử khi dọn.
- Điện thoại (bản APK `production`) **không đổi**: chỉ mở kiểm nhanh nếu bạn có bản mới (D-021: điện thoại giữ nguyên).

---

## H. Lần sau: cập nhật bản mới

1. Nhờ 🧭/📋 xác nhận code đã gộp, `dotnet test ServerModule/BunDauPeoServer.sln` xanh.
2. **Server đổi** (ServerState, Rules, GameData, `ItchConfig`): làm lại **D3** (deploy module lên `demo`) **trước**, và `development` nếu có, để giữ khớp phiên bản (D-020). Chỉ đổi giao diện/client thì không cần deploy.
3. Làm lại **E** (build, đưa Editor về Android, nén zip).
4. **F**: Uploads xoá zip cũ, upload zip mới, tích **played in the browser**, Save. Người chơi tải lại trang là có bản mới (xoá bộ nhớ đệm trình duyệt nếu vẫn thấy bản cũ).
5. Chạy lại G0–G1 (nhanh).
6. Cần dọn dữ liệu người chơi thử: Dashboard xoá từng người chơi, hoặc xoá/tạo lại môi trường `demo` (chưa kiểm Dashboard làm gì khi xoá môi trường).
