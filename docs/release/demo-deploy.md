# Checklist deploy `demo` (bản web demo online, việc của user)

> **Đọc khi:** chuẩn bị đăng bản demo itch.io (D-020) hoặc đổi server sau khi demo đã chạy.
> **Cập nhật khi:** quy trình deploy hay cấu hình môi trường `demo` đổi.

Bản web (WebGL) chạy online ở môi trường UGS riêng `demo`; dữ liệu demo tách hẳn `production` và `development`, không chuyển sang bản điện thoại. 🔨 không deploy và không tạo môi trường; mọi bước dưới cần user cho phép/tự làm. Cùng quy trình với [production-deploy](production-deploy.md), chỉ đổi tên môi trường.

## 1. Tạo và bật dịch vụ (Unity Dashboard, project BunDauPeo)

- [ ] Tạo môi trường `demo` (kiểm giới hạn số môi trường của gói trước).
- [ ] Ở `demo`: Authentication bật **Anonymous** và **Username/Password**; bật **Cloud Save**; bật **Cloud Code**. Google không cần (ẩn trên web).
- [ ] Xem hạn mức (MAU, số lệnh Cloud Code) trước khi đăng công khai.
- [ ] (Tuỳ chọn) Custom data `gifts/list` ở `demo` nếu demo có quà; thiếu khoá thì 🔨 kiểm ListGifts trả rỗng.

## 2. Deploy module lên `demo`

- [ ] Module phải dựng từ nhánh đã gộp mọi thay đổi `ServerState`/`Rules` (bài học ExpPotion, ClaimedGiftIds); `GameData.json` xuất lại bằng ServerDataExport nếu danh sách màn/chương đổi.
- [ ] `dotnet test ServerModule/BunDauPeoServer.sln` xanh.
- [ ] Editor → Project Settings → Services đặt môi trường `demo` (chỉ để deploy), Deployment Window deploy `Assets/_Project/Online/Cloud/BunDauPeoServer.ccmr`, kiểm module có mặt ở `demo`, rồi đặt lại `development` (D-013); `git status` không có file cấu hình môi trường đổi.
- [ ] Lệnh `Dev*` không chạy ở `demo` (chỉ `development`): kiểm một lệnh trả `DevOnly`.

## 3. Thử

- [ ] Build WebGL, mở thử: đăng nhập ẩn danh, một lệnh Cloud Code, F5 giữ tiến trình, liên kết tên + mật khẩu, Xoá tài khoản (Username/Password trên WebGL chưa từng thử; Bootstrap nguội ~19 s lần đầu).
- [ ] Thử trong iframe itch.io (trang nháp) trước khi đăng.

## 4. Sau khi demo chạy

- Mỗi lần đổi server (ServerState/Rules/GameData) phải deploy cả `development`, `demo` (và `production` khi có), giữ khớp phiên bản.
- Xoá dữ liệu demo: Dashboard xoá từng người chơi, hoặc xoá/tạo lại môi trường `demo` (chưa kiểm Dashboard làm gì khi xoá môi trường).
