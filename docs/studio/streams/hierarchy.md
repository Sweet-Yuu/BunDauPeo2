# 🗂️ Luồng Sắp xếp Hierarchy

> **Đọc khi:** mở 🧭 Leader Sắp xếp Hierarchy hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, test xanh, 📋 commit. Chỉ Leader luồng này ghi.

## Bây giờ

- **Việc:** làm [D-023](../../decisions/decisions.md): Hierarchy scene `Restaurant` dễ chỉnh. User chốt 2026-12-17 ("Tách mỗi màn ra prefab"): `Canvas` chia nhóm (HUD, Trang, Popup, MiniGame, Xây dựng, Lớp phủ); mỗi trang/popup/mini game lớn thành prefab riêng (sửa trong Prefab Mode); gộp cặp `XRoot` (hình) / `X` (script) thành 1 object; tên thống nhất; **giữ thứ tự vẽ** và mọi tham chiếu Inspector.
- **Hiện trạng (👑 đo 2026-12-17):** `Restaurant.unity` 2991 object; `Canvas` 62 con nằm phẳng; `World` có `FloorSurface_PH_tiles` 532 con, `BuildGrid_PH_tiles` 502 con (đã gọn trong cha, không cần đổi trừ khi spec thấy cần); chỉ 2 prefab instance (`LegendarySummon`, `CommonSummon`). Code tìm object theo tên/đường dẫn: ~39 chỗ lúc chạy, 5 file builder Editor, ~205 chỗ trong test → phải sửa theo.
- **Phạm vi:** chỉ `Restaurant` lần này. `Battle` làm sau khi Combat 2 Task 6 xong (Task 6 sửa scene Battle). `Title`, `Boot` đã gọn.
- **Thứ tự:** 🎨 spec + kế hoạch (kèm sơ đồ cây mới) → **user duyệt** → 🔨. Không đổi luật chơi, không đổi hình, không đổi bố cục hiển thị: người chơi không được thấy khác gì.
- **Việc của user:** phần chỉnh thanh điều hướng (ảnh `Scenes/Button/…Brown.png`, chữ to đậm, `UiPalette` NavTab trắng) đã được user cho commit 2026-12-17 trước khi bắt đầu; phải giữ nguyên sau khi tách prefab. Ảnh user để ở `Assets/_Project/Scenes/Button|Icon|Component/`: không di chuyển nếu user chưa đồng ý.
- **Nhánh:** `user/temp` (checkout chung `D:\Unity\BunDauPeo`). Không tạo nhánh mới. 📋 commit lên `user/temp`.
- **Khoá Unity:** 👑 chuyển từ ⚔️ Combat 2 sang luồng này 2026-12-17 (user: deploy Combat 2 đang kẹt lỗi mạng đăng nhập Unity, "làm sắp xếp trước"). Leader cấp tiếp cho 🔨, trả 👑 khi xong để Combat 2 làm tiếp.
- **Không đụng:** `Assets/_Project/Scenes/New Animator Controller.controller`, `.vscode/`, `test-results.xml`; 3 file build tự đổi (`ProjectSettings.asset`, `UniversalRP.asset`, URP GlobalSettings) chỉ báo, không hoàn nguyên (L-080); không chạy menu dựng lại scene; không sửa tay `.meta`.

## Nhật ký

- 2026-12-17 — 👑 mở luồng theo D-023, chuyển khoá Unity từ Combat 2.
