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
