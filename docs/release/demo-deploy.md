# Checklist deploy `demo` (bản web demo online, việc của user)

> **Đọc khi:** chuẩn bị đăng bản demo itch.io (D-020) hoặc đổi server sau khi demo đã chạy.
> **Cập nhật khi:** quy trình deploy hay cấu hình môi trường `demo` đổi.
> **Hướng dẫn từng bước cho user (itch.io, OAuth, GitHub Pages, build, thử): [web-publish-manual](web-publish-manual.md).** File này là checklist ngắn của riêng môi trường `demo`.

Bản web (WebGL) chạy online ở môi trường UGS riêng `demo`; dữ liệu demo tách hẳn `production` và `development`, không chuyển sang bản điện thoại. 🔨 không deploy và không tạo môi trường; mọi bước dưới cần user cho phép/tự làm. Cùng quy trình với [production-deploy](production-deploy.md), chỉ đổi tên môi trường.

## 1. Tạo và bật dịch vụ (Unity Dashboard, project BunDauPeo)

- [ ] Tạo môi trường `demo` (kiểm giới hạn số môi trường của gói trước).
- [ ] Ở `demo`: Authentication bật **Anonymous** và **Custom ID** (đăng nhập itch.io, D-021); bật **Cloud Save**; bật **Cloud Code**. **Không** cần Username/Password (web không còn tên + mật khẩu), Google không cần.
- [ ] Service account `bdp-itch-issuer-demo` (vai trò **Player Authentication Token Issuer**, không vai trò khác) và hai secret `UGS_SA_KEY_ID`, `UGS_SA_KEY_SECRET` trong **Secret Manager**, cho phép Cloud Code đọc. Không lưu giá trị ở đâu ngoài Secret Manager.
- [ ] OAuth app itch.io + trang trung gian GitHub Pages; điền `ItchConfig.ClientId`/`RedirectUri` (công khai) rồi deploy module và build lại: [web-publish-manual](web-publish-manual.md) bước A, B, D.
- [ ] Xem hạn mức (MAU, số lệnh Cloud Code) trước khi đăng công khai.
- [ ] (Tuỳ chọn) Custom data `gifts/list` ở `demo` nếu demo có quà; thiếu khoá thì 🔨 kiểm ListGifts trả rỗng.

## 2. Deploy module lên `demo`

- [ ] Module phải dựng từ nhánh đã gộp mọi thay đổi `ServerState`/`Rules` (bài học ExpPotion, ClaimedGiftIds); `GameData.json` xuất lại bằng ServerDataExport nếu danh sách màn/chương đổi.
- [ ] `dotnet test ServerModule/BunDauPeoServer.sln` xanh.
- [ ] Editor → Project Settings → Services đặt môi trường `demo` (chỉ để deploy), Deployment Window deploy `Assets/_Project/Online/Cloud/BunDauPeoServer.ccmr`, kiểm module có mặt ở `demo`, rồi đặt lại `development` (D-013); `git status` không có file cấu hình môi trường đổi.
- [ ] Lệnh `Dev*` không chạy ở `demo` (chỉ `development`): kiểm một lệnh trả `DevOnly`.

## 3. Thử

- [ ] Build WebGL, mở thử: đăng nhập ẩn danh, một lệnh Cloud Code, F5 giữ tiến trình, Xoá tài khoản (Bootstrap nguội ~19 s lần đầu), rồi **đăng nhập itch.io** và các mục thử ở [web-publish-manual](web-publish-manual.md) mục G.
- [ ] Thử trong iframe itch.io (trang nháp) trước khi đăng.

## 4. Sau khi demo chạy

- Mỗi lần đổi server (ServerState/Rules/GameData) phải deploy cả `development`, `demo` (và `production` khi có), giữ khớp phiên bản.
- Xoá dữ liệu demo: Dashboard xoá từng người chơi, hoặc xoá/tạo lại môi trường `demo` (chưa kiểm Dashboard làm gì khi xoá môi trường).
