# 🚀 Luồng Phát hành

> **Đọc khi:** mở 🧭 Leader Phát hành hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, PR merge. Chỉ Leader Phát hành ghi.

## Bây giờ

- **Spec:** [release-prep-design](../../superpowers/specs/2026-11-16-release-prep-design.md), [kế hoạch](../../superpowers/plans/2026-11-16-release-prep.md) 6 task, bản nháp chữ [drafts](../../release/drafts.md), checklist [production-deploy](../../release/production-deploy.md).
- **Đã xong:** R1 (Task 1–4) merge vào `main` (PR #19, `8779098`): AAB/APK release, ký từ biến `BDP_*`, target API 36, D-015 (Proposed).
- **Bước kế:** R2 (Task 5–6: icon, AAB v1 ký khoá upload) chỉ mở khi có U3 (khoá upload) và U7 (icon PNG). Unity một kênh một lúc nên xin CEO khoá, xếp xen với Online. Sau mỗi đợt Online: phiên R3 ngắn (`versionCode` +1) khi user deploy module mới lên `production`.
- **Kiểm hiệu năng** (user yêu cầu 2026-11-16): trước thử kín (≤ 10/12) mở một phiên 🔨 "Kiểm hiệu năng" đo trên điện thoại thật theo [performance.md](../performance.md), cần U9. R2 ghi dung lượng AAB đầu tiên vào Sổ đo.
- **Mốc** (user chốt 2026-11-16): itch.io giữa T12; thử kín Play ~12–13/12 (hạn cứng 15/12); công khai đầu T1/2027. Đường găng: tài khoản Play (trước 30/11) → 12 người opt-in → 14 ngày.
- **Chờ user:** email hỗ trợ, tài khoản Play (25 USD), U3 khoá upload, U5 deploy `production`, U7 icon PNG + feature graphic + ảnh store, U9 thử save trên điện thoại, 15–20 người thử, duyệt D-015.

## Bản web itch.io (user chốt 2026-12-04)

- **Luật:** demo, không cập nhật, chơi được bằng chuột; ẩn trên web Liên kết tài khoản (kể cả thư nhắc liên kết) và Xoá tài khoản; giữ "Sắp có", đổi tên, Reset Save Data; hộp "Cần cập nhật" thành "Bản demo đã kết thúc" (UiText hai ngôn ngữ). Chi tiết ở [board.md](../board.md) mục "Bản web itch.io".
- **User đổi 2026-12-10 (qua 👑, D-018, board "Bản web test"):** test trên web thay APK; bản web chạy **offline** bằng `LocalGameServer` (`ServerChoice` trả null khi `UNITY_WEBGL`). Chỉ khi web đạt chỉ tiêu demo và user chơi thử duyệt mới chuyển online. Điều kiện "chỉ build khi đủ tính năng" (2026-12-04) bị thay: user đã yêu cầu build bản test. Bản test không đăng công khai (itch.io để riêng tư nếu tải lên).
- **Bước 1 (đang làm):** 🎨 `design-web-demo` sửa spec + kế hoạch `2026-12-04-web-demo-trial` theo luật offline (bỏ kiểm UGS; thêm kiểm save F5/đóng tab/Reset, AFK khi tab ở nền, mục "Chỉ tiêu demo", đo khung/batch, ≤ 50 MB nén). **User duyệt spec 2026-12-10** (gồm Chỉ tiêu demo, khung 1280×720; spec ở nhánh `claude/web-demo-spec-dfa77e`, `6c5f50f`). Bước kế: xin 👑 khoá Unity, rồi giao 1 phiên 🔨 build.
- **Bước 2:** bản demo cuối, chỉ sau khi PR #27 + Vẽ lại quán merge vào `main` và user cho phép deploy `production`. Sổ đo ghi dung lượng (≤ 50 MB nén).
- **Dừng hỏi user (khi chuyển online):** UGS không chạy trên WebGL, thêm package, ẩn/bỏ thêm phần nào, deploy server.

## Nhật ký

- 2026-12-11 — Lượt thử UGS trên WebGL ĐẠT (🔨, nhánh `feature/web-ugs-trial`, môi trường `development`, pane trình duyệt app, chưa Chrome thật): Auth ẩn danh, Cloud Save đọc/ghi, Cloud Code (Bootstrap, ListGifts, GachaFreePull) đều 200, không lỗi CORS, F5 giữ tiến trình. Lưu ý: Bootstrap lần đầu 18,9 s (cold start), sau ~0,35 s. Patch `ServerChoice.cs` + test chưa commit (`web-ugs-trial.patch` ở thư mục ghi chú chung). Editor target Android; khoá trả 👑. Còn lại để bật online web: môi trường `demo` + deploy, UI liên kết tên/mật khẩu + Xoá tài khoản, thử Username/Password trên WebGL, iframe itch.io (cần phép), Release + đo dung lượng.
- 2026-12-10 — D-020 bổ sung (user): dữ liệu demo tách hẳn bản chính thức, demo KHÔNG dùng `production`; web phải có mạng; web hiện lại liên kết tên + mật khẩu và nút Xoá tài khoản (Google vẫn ẩn); demo 2 chương 20 màn. Lượt thử UGS trên WebGL (`development`) đã soạn brief, chờ khoá Unity từ 👑. Môi trường demo chính thức do 🧭 Online đề xuất.
- 2026-12-10 — User chốt D-020: mọi bản online nếu không cản trở. Bản web demo sẽ chuyển từ `LocalGameServer` sang UGS sau khi 🧭 Online kiểm UGS trên WebGL đạt (thay D-018). Demo có điểm dừng (quán cấp 20, trận theo số chương user chọn); tới điểm dừng vẫn chơi và nhận Coin/đồ. Luồng web vẫn nghỉ tới khi nội dung đủ chỉ tiêu.
- 2026-12-10 — User chốt D-019: KHÔNG đăng bản web test hiện tại. Demo itch.io chỉ đăng khi đủ hình, âm thanh, nội dung theo Chỉ tiêu demo; demo vẫn offline (D-018). Bản online điện thoại (UGS, CH Play) là tinh chỉnh sau góp ý người chơi demo. Luồng web nghỉ tới khi 🧭 Nội dung game báo đủ chỉ tiêu; lúc đó xin khoá qua 👑 để build bản demo.
- 2026-12-10 — User chốt BỎ việc sửa chữ hộp Reset trên web ("không cần thiết"); xoá khỏi việc treo. Nhánh web đã merge (`b9d4b62`). Luồng web hết việc cần khoá Unity; chờ user quyết bước kế (đăng itch.io hay làm tiếp nội dung).
- 2026-12-10 — User chốt test web xong, ổn; "Bỏ qua, merge luôn": 📋 merge `feature/web-demo` vào `feature/restaurant-tilemap`. **Việc treo trước khi đăng itch.io:** sửa chữ hộp Reset trên web (bỏ nhắc server/tài khoản); cần khoá Unity + 1 phiên 🔨.
- 2026-12-10 — 🔨 build web xong (`d8a0ab2`, nhánh `feature/web-demo`, Release 21,0 MB ≤ 50 MB). Leader tự đo trong trình duyệt app: ~150 fps, save giữ sau F5, menu ẩn tài khoản, console sạch. **User tự test trên Chrome: fps ~144 gần như không tụt (đạt ≥ 30), chuột OK, AFK tab nền OK và hiện phần nhận.** Còn treo: chiến đấu, Reset + F5, chữ hộp Reset còn nhắc server/tài khoản (sửa ở đợt sau test).
- 2026-12-10 — User duyệt spec web test offline; xin 👑 khoá Unity cho 🔨 build.
- 2026-12-10 — Mở lại luồng web theo D-018 (offline trước); giao 🎨 sửa spec + kế hoạch.
- 2026-12-04 — 🧭 Phát hành #1 mở (bản web itch.io), giao 🎨 spec + kế hoạch build thử web. User đổi: chỉ build khi game đủ tiến độ hoặc user yêu cầu; khoá Unity đã trả; luồng nghỉ.

- 2026-11-16 — Chuyển sang luồng của mô hình mới. R1 đã merge. Chưa mở Leader: chờ U3/U7.
