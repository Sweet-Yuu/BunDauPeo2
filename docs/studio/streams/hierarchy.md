# 🗂️ Luồng Sắp xếp Hierarchy

> **Đọc khi:** mở 🧭 Leader Sắp xếp Hierarchy hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, test xanh, 📋 commit. Chỉ Leader luồng này ghi.

## Bây giờ

- **Việc:** làm [D-023](../../decisions/decisions.md): Hierarchy scene `Restaurant` dễ chỉnh. User chốt 2026-12-17 ("Tách mỗi màn ra prefab"): `Canvas` chia nhóm (HUD, Trang, Popup, MiniGame, Xây dựng, Lớp phủ); mỗi trang/popup/mini game lớn thành prefab riêng (sửa trong Prefab Mode); gộp cặp `XRoot` (hình) / `X` (script) thành 1 object; tên thống nhất; **giữ thứ tự vẽ** và mọi tham chiếu Inspector.
- **Spec + kế hoạch (user duyệt 2026-12-18, kênh 🎨):** [spec](../../superpowers/specs/2026-12-17-restaurant-hierarchy-design.md), [kế hoạch](../../superpowers/plans/2026-12-17-restaurant-hierarchy.md): 14 task, 4 phiên 🔨 (H-a 1–4, H-b 5–8, H-c 9–12, H-d 13–14), đều cần khoá Unity; PlayMode cần user đóng Editor ở cuối H-a, H-b, H-c. User chốt:
  1. Scene + prefab là chỗ sửa UI Quán; gỡ menu Rebuild Restaurant Scene. User cho phép mất thanh điều hướng nếu cần, nhưng cách chuyển bằng script vẫn giữ nó.
  2. `Canvas` 9 dòng (`Hud`, `Panels`, `Build`, `Pages`, `TopBar`, `Popups`, `MiniGames`, `Alerts` + `FxLayer`), nhóm theo lớp vẽ, không dời object nào.
  3. 25 màn thành prefab (`UI/Prefabs/Restaurant/<Nhóm>/`); HUD ở lại scene; 19 cặp `XRoot`/`X` lồng thành 1 dòng; giữ mọi tên cũ.
  4. **Mở rộng D-023:** hiệu ứng theo màn: 13 điểm `FxSpot`, prefab hiệu ứng là con kéo thả, code chỉ gọi `Play()`. **Người chơi thấy khác:** mưa chỉ ở Quán, dưới nút HUD; xu bay và khách đặc biệt bị bảng/trang che; hiệu ứng khác chỉ trong hộp/trang của nó. Trận giữ `FxBank`/`FxId` tới lượt Battle.
  5. Nguyên tắc "code quyết định lúc nào, Unity quyết định cái gì": chỉ ghi spec mục 10, user yêu cầu mới làm (đã báo 👑).
- **Hiện trạng (👑 đo 2026-12-17):** `Restaurant.unity` 2991 object; `Canvas` 62 con nằm phẳng; `World` có `FloorSurface_PH_tiles` 532 con, `BuildGrid_PH_tiles` 502 con (đã gọn trong cha, không cần đổi trừ khi spec thấy cần); chỉ 2 prefab instance (`LegendarySummon`, `CommonSummon`). Code tìm object theo tên/đường dẫn: ~39 chỗ lúc chạy, 5 file builder Editor, ~205 chỗ trong test → phải sửa theo.
- **Phạm vi:** chỉ `Restaurant` lần này. `Battle` làm sau khi Combat 2 Task 6 xong (Task 6 sửa scene Battle). `Title`, `Boot` đã gọn.
- **Thứ tự:** 🎨 spec + kế hoạch (kèm sơ đồ cây mới) → **user duyệt** → 🔨. Không đổi luật chơi, không đổi hình, không đổi bố cục hiển thị: người chơi không được thấy khác gì.
- **Việc của user:** phần chỉnh thanh điều hướng (ảnh `Scenes/Button/…Brown.png`, chữ to đậm, `UiPalette` NavTab trắng) đã được user cho commit 2026-12-17 trước khi bắt đầu; phải giữ nguyên sau khi tách prefab. Ảnh user để ở `Assets/_Project/Scenes/Button|Icon|Component/`: không di chuyển nếu user chưa đồng ý.
- **Nhánh:** `user/temp` (checkout chung `D:\Unity\BunDauPeo`). Không tạo nhánh mới. 📋 commit lên `user/temp`.
- **Khoá Unity:** 👑 chuyển từ ⚔️ Combat 2 sang luồng này 2026-12-17 (user: deploy Combat 2 đang kẹt lỗi mạng đăng nhập Unity, "làm sắp xếp trước"). Leader cấp tiếp cho 🔨, trả 👑 khi xong để Combat 2 làm tiếp. Editor BunDauPeo đang mở sẵn (port 7800, không do luồng này mở): 🔨 dùng Editor đó qua `unity` CLI; muốn `unity close` thì hỏi user trước (user có thể đang chỉnh). Editor chưa đăng nhập Unity (403) không ảnh hưởng luồng này.
- **Không đụng:** `Assets/_Project/Scenes/New Animator Controller.controller`, `.vscode/`, `test-results.xml`; 3 file build tự đổi (`ProjectSettings.asset`, `UniversalRP.asset`, URP GlobalSettings) chỉ báo, không hoàn nguyên (L-080); không chạy menu dựng lại scene; không sửa tay `.meta`.

## Nhật ký

- 2026-12-17 — 👑 mở luồng theo D-023, chuyển khoá Unity từ Combat 2.
- 2026-12-17 — 🧭 mở kênh (local_1f3e55e3), kiểm commit thanh điều hướng `f04d3f9` đã lên `origin/user/temp`. Mở 🎨 spec + kế hoạch (local_d1ce6f73, checkout chung, chỉ docs): spec `specs/2026-12-17-restaurant-hierarchy-design.md`, kế hoạch `plans/2026-12-17-restaurant-hierarchy.md`. Chờ user duyệt spec trong kênh 🎨.
- 2026-12-18 — 🎨 xong: user duyệt spec + kế hoạch (68 checkbox, 14 task). 🧭 ghi roadmap, đề xuất phiên 🔨 H-a (Task 1–4).
- 2026-12-18 — User mở 🔨 H-a (local_0c204229), khoá Unity cấp cho phiên này. 👑 bổ sung D-023 (`cefe611`).
- 2026-12-18 — H-a đo số gốc: 2 EditMode đỏ sẵn do `f04d3f9` (NavBar cao 130 ≠ 120; `Common.Accent` đổi màu). User chọn sửa kỳ vọng 2 test theo giá trị mới (không đổi `HubNav.BarHeight`, không đụng scene/asset). Editor lúc đó đang đóng, H-a chạy batch.
- 2026-12-18 — H-a xong Task 1–4 (chưa commit, đã báo 📋): E0 = 2105 → 2110 (2109 đạt, 1 skip, 0 đỏ); PlayMode 132 (121 đạt, 11 skip) = P0; 2 snapshot `diff` rỗng, chạy lại không đổi byte. Lệch: `GachaView.OnDisable` chỉ trả chủ ẩn thanh khi `scene.isLoaded` (L-084); user cho chạy batch `unity run -executeMethod` trong kênh 🔨. 🧭 kiểm: 20/20 checkbox Task 1–4 tick, roadmap cập nhật. Khoá Unity về 🧭 (Editor đóng). **Trước H-b:** bước so ảnh không ổn định (26/41 ảnh khác chỉ do hoạt ảnh) → 🎨 sửa bước kiểm trong kế hoạch.
- 2026-12-18 — 📋 commit H-a `bb0346a` + `6a0af59`. 🎨 sửa bước so ảnh (Task 1, 8, 14; spec 12.3): chụp sau 2 lần, chỉ tính điểm ảnh a == b mà khác gốc, ngưỡng = mức nhiễu ảnh Tiêu đề; snapshot `diff` vẫn là kiểm chính. 🧭 đề xuất 🔨 H-b (Task 5–8).
- 2026-12-18 — 📋 commit `90fad5f` + `76ceac3`. User mở 🔨 H-b (local_86a6fb05), khoá Unity cấp cho phiên này.
- 2026-12-18 — H-b xong Task 5–8 (chưa commit, đã báo 📋): 25 prefab ở `UI/Prefabs/Restaurant/<Nhóm>/`, gỡ menu Rebuild Restaurant Scene; EditMode 2112 (2111 đạt, 1 skip, 0 đỏ) = E0+7, PlayMode 132 = P0; snapshot `diff` rỗng sau Task 5, 6, 7, chạy lại không đổi byte. 🧭 kiểm: 18/18 checkbox Task 5–8, 25 prefab, 0 chỗ `RebuildRestaurantScene`. So ảnh: 13/41 ảnh vượt mức nhiễu; 🧭 tự xem ảnh Lịch sử Gacha, Hồ sơ: bố cục giống hệt, chỉ khác nhịp popup + khách đi → chấp nhận H-b; 🎨 sửa lại tiêu chí so ảnh cho Task 14. Khoá Unity về 🧭 (Editor đóng).
- 2026-12-18 — 📋 commit H-b `c845309` + `679fca0`. 🎨 sửa so ảnh lần 2 (Task 8, 14; spec 12.3): bỏ chấm điểm ảnh; snapshot `diff` là cổng đạt; ảnh chụp 1 lần, ghép `compare/` (gốc | sau | vùng khác) để 🔨 ghi lý do và 🧭 soát bằng mắt. Lesson "ảnh UI có hoạt ảnh không chấm theo điểm ảnh" giao 🔨 H-c ghi. 🧭 đề xuất 🔨 H-c (Task 9–12).
- 2026-12-18 — 📋 commit `9805cb2` + `835c5fc`. User mở 🔨 H-c (local_ce785537), khoá Unity cấp cho phiên này. H-c báo PlayMode 133 (122 đạt, 11 skip, 0 đỏ); đang dừng chờ user playtest hiệu ứng.
- 2026-12-18 — User playtest trong kênh H-c: "Đã xem, ổn". 📋 commit H-c `b5fa6fc` (30 file): `FxSpot` + `IFxPlayable`, 13 điểm hiệu ứng (4 scene, 9 trong 7 prefab), code Quán bỏ `Fx.Burst*`, L-085. EditMode 2116 (2115 đạt, 1 skip), PlayMode 133 (122 đạt, 11 skip), 0 đỏ. 🧭 kiểm: 19/20 checkbox Task 9–12 (còn ô "Hết Phiên H-c. Dừng playtest" chưa tick, giao H-d tick). Lệch: `FxSpot._playOnEnable`; `PlayChildren/StopChildren` public. Lỗi nhỏ biết trước: hộp Lên cấp mở lại khi đang mờ dần thì hiệu ứng không chạy lại (chưa sửa). Khoá Unity về 🧭. 🧭 đề xuất 🔨 H-d (Task 13–14).
