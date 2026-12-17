# ⚔️ Luồng Combat 2 (Ẩm Chiến)

> **Đọc khi:** mở 🧭 Leader Combat 2 hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, test xanh, 📋 commit. Chỉ Leader Combat 2 ghi.

## Bây giờ

- **Việc:** làm Combat 2 (Ẩm Chiến), user duyệt 2026-12-01: bố cục hàng ngang, Aura theo hàng, Nội Tại, Chọn Lõi, 3 wave = 3 sao, vai Sát Thủ. User chốt 2026-12-17 làm ngay sau D-022 bước 1–4.
- **Spec + kế hoạch (chưa ở `user/temp`):** trên nhánh `docs/combat-aura-spec` (4 commit từ `2233dc2`): `59c521c` spec [2026-11-30-combat-aura-design](../../superpowers/specs/2026-11-30-combat-aura-design.md) + [kế hoạch](../../superpowers/plans/2026-11-30-combat-aura.md), `8a7e8d1` sửa Task 8 theo review Online, `547b103` game-design + vision, `0f5210c` ảnh mô phỏng duyệt. Đưa vào `user/temp` bằng cherry-pick (📋 làm); xung đột thì hỏi user.
- **Phải soát lại trước khi code:** kế hoạch viết 2026-11-30, TRƯỚC [D-022](../../decisions/decisions.md). Từ đó `user/temp` đã có Localization (chữ vào String Table, `UiText`/`LocalizedText` là lớp mỏng), DOTween + `UiTween`/`UiTuning`/`PopupMotion`, bảng màu `UiPalette`, luật "Không hard code…" ở [code-style.md](../../guides/code-style.md). Kế hoạch sửa theo những thứ này; số test dự kiến tính lại từ mốc EditMode 2054, PlayMode 132.
- **Nhánh:** `user/temp` (checkout chung `D:\Unity\BunDauPeo`). Không tạo nhánh mới. 📋 commit lên `user/temp`. Merge/xoá nhánh chỉ khi user bảo.
- **Khoá Unity:** 👑 cấp cho 🧭 Combat 2 #1 (2026-12-17); Leader cấp tiếp cho 🔨 của luồng, trả 👑 khi xong. Sau mỗi lần build web trả Editor về Android (L-068).
- **Server:** Combat 2 đụng server (`BunDauPeoServer`). Deploy (`demo` hay môi trường nào khác) chỉ khi user cho phép rõ ràng.
- **Không đụng:** file user để ngoài commit (`Assets/_Project/Scenes/New Animator Controller.controller`, `.vscode/`, `test-results.xml`); 3 file build tự đổi (`ProjectSettings.asset`, `UniversalRP.asset`, URP GlobalSettings) chỉ báo, không hoàn nguyên (L-080); không chạy menu `Rebuild Title Scene`; không đăng itch.io (demo hoãn, user 2026-12-17).

## Nhật ký

- 2026-12-17 — 👑 mở luồng sau khi 🧱 Nền UI trả khoá (D-022 bước 1–4 xong, `668cdc5`).
- 2026-12-17 — 🧭 Combat 2 #1 (local_6c90bd21…) mở. Nhờ 📋 cherry-pick 4 commit spec (merge-tree sạch). Mở 🎨 soát kế hoạch sau D-022 (local_87eb8e39…, checkout chung, chỉ docs); chờ user duyệt bản sửa rồi mới mở 🔨.
- 2026-12-17 — 📋 cherry-pick xong, push `user/temp` (0a7253b, 986d8c1, 067029e, 68c8e8d); Leader kiểm `origin/user/temp` khớp.
- 2026-12-17 — 🎨 soát xong (chưa commit): kế hoạch + spec sửa theo D-022, dự kiến +122 EditMode (~2176), +2 PlayMode (~134), +1 dotnet. Phát hiện: ảnh mô phỏng "đã duyệt" không có file (chặn Task 6); 16/20 màn có 1–2 wave (Task 5 thêm bước bù wave); deploy Task 8 sẽ đưa luôn đăng nhập itch (`878c270`) lên server. Chờ user duyệt bản sửa + 3 dữ liệu tạm (a) wave bù = lặp wave cuối, (b) `StarRounds` = 15, (c) vẽ lại ảnh mô phỏng.
- 2026-12-17 — User duyệt bản sửa ("Duyệt cả bản sửa", kênh 🎨; Leader kiểm transcript) + chốt "dữ liệu để mở" (số tạm chỉnh bằng Inspector/Localization Tables). Dự kiến +123 EditMode (~2177), +2 PlayMode (~134), +1 dotnet. 🎨 gửi 📋 commit kế hoạch + spec. Bước kế: 🔨 Phiên 1 (Task 1–3, +37 EditMode → 2091). Trước Task 6 phải mở 🎨 vẽ lại ảnh mô phỏng; Task 8 (server) trước Task 5–6, deploy xin user từng môi trường.
