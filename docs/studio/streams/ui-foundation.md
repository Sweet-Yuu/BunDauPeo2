# 🧱 Luồng Nền UI

> **Đọc khi:** mở 🧭 Leader Nền UI hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, test xanh, 📋 commit. Chỉ Leader Nền UI ghi.

## Bây giờ

- **Việc:** làm [D-022](../../decisions/decisions.md) theo đúng thứ tự: (1) Localization → (2) hộp chọn lần đầu ở Tiêu đề (chỉ Android) + DOTween → (3) sửa hard code theo danh sách user duyệt (luật ở [code-style.md](../../guides/code-style.md) mục "Không hard code…").
- **Nhánh:** `user/temp` (checkout chung `D:\Unity\BunDauPeo`). Không tạo nhánh mới, không về `feature/restaurant-tilemap`. 📋 commit lên `user/temp`. Merge/xoá nhánh chỉ khi user bảo.
- **Khoá Unity:** 👑 cấp cho luồng 2026-12-16; Leader cấp tiếp cho 🔨 của luồng, trả 👑 khi xong. Không chạy song song (Localization đụng mọi màn), nên 🎨 cũng làm trong checkout chung.
- **Spec bước 1:** [localization-design](../../superpowers/specs/2026-12-16-localization-design.md) (user duyệt 2026-12-16), [kế hoạch](../../superpowers/plans/2026-12-16-localization.md) 6 task, 2 phiên: L-a Task 1–3, L-b Task 4–6. User chốt: Addressables đi kèm, thoại truyện chuyển luôn, ba bảng UI/Names/Story (key UI giữ `khu.tên`), `UiText`/`LocalizedText` giữ làm lớp mỏng.
- **Spec bước 2:** [title-first-run-design](../../superpowers/specs/2026-12-16-title-first-run-design.md) + ảnh mô phỏng (user duyệt 2026-12-16), [kế hoạch](../../superpowers/plans/2026-12-16-title-first-run.md) 6 task: T-a Task 1–3 (Opus high, đụng save), T-b Task 4–6 (Sonnet high). KHÔNG chạy `TitleSceneBuilder` (xoá art user). Dự kiến cuối: EditMode 2035, PlayMode 123, 0 đỏ.
- **Bước kế:** 🔨 T-a; rồi T-b; rồi user playtest bước 1 + 2, build + đăng lại demo itch.io (gồm font `17d3183`).
- **Không đụng:** file user để ngoài commit (`Assets/Settings/UniversalRP.asset`, `ProjectSettings/UnityConnectSettings.asset`, `Assets/Resources/PerformanceTest*`, `.vscode/`, `test-results.xml`); Combat 2; deploy server.

## Các bước

| # | Việc | Ghi chú | Trạng thái |
|---|---|---|---|
| 1 | Localization: chuyển hết `UiText.*.cs` (~529 dòng, 14 file trong `UI/Scripts/Text/`) + `_displayNameEn`… của ScriptableObject sang String Table (vi, en), xoá bảng chữ trong code | Giữ đúng `PlayerSave.Language`, nút đổi ngôn ngữ, Reset Save. Package Localization user đã chốt (D-022), ghi `tech-stack`. Key `account.guestplay_btn` user đã thêm (`UiText.Online.cs`, `Title.unity`) | code + review xong (`f3a0377`, `5e07786`, sửa review `a48ddb5`); chờ user playtest |
| 2 | Tiêu đề Android: lần đầu chạm → hộp "Đăng nhập bằng tài khoản / Chơi dưới dạng khách"; lần sau vào thẳng, nút Liên kết tài khoản góc trên phải cạnh nút tắt tiếng. Web giữ D-021 | Ảnh mô phỏng user duyệt trước. Thay bản test trong `TitleView.Enter`; giữ animation/âm thanh của user (`4f00853`: `AnimationTitle`, `PlaySoundOnEnter`, ảnh `UI/Art/*Title*`); `AccountBoxes` thành prefab. Chỗ không rõ thì hỏi user | spec + ảnh duyệt, 🔨 T-a kế |
| 3 | DOTween thay hết hiệu ứng UI viết tay; thông số trong SO hiệu ứng | DOTween ở `Assets/Plugins/Demigiant` | chờ bước 2 |
| 4 | Hard code (thêm từ review bước 1: nhãn `Ultimate` cứng ở `BattleSceneBuilder.cs:271`, `"OK!"`/`line.Type.ToString()` ở `CombatViewText.cs`; `HardcodedTextTests` chỉ bắt chữ có dấu): (a) `AccountBoxes`, `OnlineOverlay`, `WaitOverlay` → prefab; (b) màu cố định ~10 view → SO bảng màu UI; (c) thời gian/độ mạnh hiệu ứng, số bố cục → SO; (d) `DevOverlay` cuối | Số cân bằng trong Restaurant/Combat/IconicConfig đã ổn | chờ bước 3 |

Xong mỗi bước: test EditMode/PlayMode xanh theo kế hoạch, ảnh chụp 16:9 cho UI, báo cáo cuối kênh gửi 📋 và 👑.

## Nhật ký

- 2026-12-16 — 👑 mở luồng, 🧭 Nền UI #1 (`local_eccbe79d-a26f-47c4-a752-6fcb682aefb2`). Tạo group sidebar `🧱 BunDauPeo · Nền UI` (👑 tách Leader và xếp vào).
- 2026-12-16 — Mở 🎨 Nền UI · Spec Localization (`local_fbb05c30-9046-49d1-a1d7-c12ee5641f3f`, checkout chung, chỉ docs): spec `2026-12-16-localization-design.md` + kế hoạch `2026-12-16-localization.md`.
- 2026-12-16 — 🎨 xong spec + kế hoạch Localization, user duyệt (`2b56933`). Mở 🔨 Nền UI · Localization (Task 1–3) (`local_19dc2982-09ae-4516-98d6-98c0835d1e92`).
- 2026-12-16 — Test gốc đỏ sẵn do wip Tiêu đề của user (`4f00853`, hộp thử không có hành động): EditMode 2008/2011 (2 `TitleSceneTests`, 1 skip), PlayMode qua Title đỏ (vd. `MailPlayTests` 10/10). 🧭 chốt: không sửa Title ở bước 1 (để bước 2); PlayMode đo trước/sau cùng bản vá tạm `_ = ConnectAsync()`, hoàn nguyên ngay, không vào diff. Số gốc: EditMode 2008/2011 (đỏ 2, bỏ qua 1), PlayMode 93/111 (đỏ 7, bỏ qua 11, đo với vá tạm).
- 2026-12-16 — 🔨 L-a cài Localization 1.5.14 + Addressables 2.9.1, viết `GameText` + test; dừng giữa Task 1 vì auto mode chặn lệnh (asmdef + `LocalizationMigration` + batch), chờ user duyệt trong kênh 🔨. Cây chưa compile, chưa commit. Khác kế hoạch: `GameText` gắn tạm selector đọc `GameLanguage` lúc khởi tạo.
- 2026-12-16 — 🔨 L-a xong Task 1–3 (checkbox đã tick): EditMode 2022/2025 (+13 task, +1 stub Addressables; 2 đỏ sẵn Tiêu đề, 1 skip), PlayMode 94/112 (+1; đúng 7 đỏ sẵn, 11 skip), vá tạm đã hoàn nguyên. Lệch kế hoạch: 22 dòng trống chủ ý ở Names/Story (test cho phép, UI cấm trống); selector locale tạm khi Play (L-074). Gửi 📋.
- 2026-12-16 — 🔨 L-b xong Task 4–6 + nút "Bỏ qua" (`5e07786`): EditMode 2012/2015 (−12 test cũ thay bằng test bảng, +2), PlayMode 95/113 (đúng 7 đỏ sẵn). WebGL 21,0 → 32,4 MB: art/âm Tiêu đề của user +10,2, code ≤ 1,1, bảng 0,05 (không tính Tiêu đề: +5%). APK dev 65,0 MB. Phát hiện ngoài phạm vi: WebGL mất dấu tiếng Việt (font, có từ bản web 11/12, L-075), 🔨 treo thẻ đề xuất. Khoá Unity về luồng. Đang: review cuối bước 1 bằng subagent (dừng giữa chừng vì hết hạn mức API, chạy tiếp sau 14:40). Việc nhỏ cho phiên 🔨 sau review: thêm `AddressableAssetsData/Android.meta`, `WebGL.meta` vào `.gitignore` (meta thư mục build Addressables, 👑 hỏi).
- 2026-12-16 — User mở phiên 🔨 "Sửa mất dấu tiếng Việt trên bản WebGL" (`local_3acdb4ed-d6a4-47d2-8f90-71c931fd3987`, L-075); 🧭 cấp khoá Unity, trả về luồng khi xong.
- 2026-12-16 — Review cuối bước 1 (subagent Opus high): 0 Critical. Important: (1) web có thể treo ở Boot nếu Addressables không trả về (`GameText.cs` `Done()`, `GameBootstrap.cs:149-163`) → timeout rồi vẫn vào Tiêu đề; (2) PlayMode không bắt lỗi thứ tự nạp trên WebGL vì Editor tự nạp đồng bộ → cờ đếm lần nạp đồng bộ. Minor: selector tạm có thể sót khi thoát Play; test cho phép ô trống quá rộng (chỉ `.speaker`/`.summary`); 2 test tự kiểm chính nó; 92 `.asset` còn ô chữ cũ (reserialize); meta thư mục build Addressables. Đưa sang bước 4: `Ultimate` (`BattleSceneBuilder.cs:271`), `"OK!"` + `line.Type.ToString()` (`CombatViewText.cs:26,94`). Kết luận: đủ playtest Editor/Android; web sửa (1) trước khi lên itch. Thẻ 🔨 sửa review chờ phiên font trả khoá.
- 2026-12-16 — Phiên sửa font WebGL xong (`17d3183`, L-075, thêm L-076 PopupSound): EditMode 2014/2017, PlayMode 95/113 (đỏ sẵn), WebGL Release 32,4 → 32,7 MB, Android chưa thử. Trả khoá; 🧭 cấp khoá cho 🔨 Sửa sau review (`local_c32890ea-1a2e-4a5e-b74d-e50dbdc52f09`). Vá tạm PlayMode phải bỏ comment CẢ HAI dòng trong `TitleView.Enter`.
- 2026-12-16 — 🔨 Sửa sau review xong (chờ 📋 commit): Boot chờ bảng tối đa 15 s (Inspector `GameBootstrap` trong `Boot.unity`; không dùng `Task.Delay` vì WebGL không chạy), bộ đếm đọc chữ sớm có test, selector tạm gỡ khi thoát Play, test ô trống/lùi tiếng Việt kiểm thật, `.gitignore` 2 meta Addressables, 92 `.asset` reserialize (user duyệt), L-077. EditMode 2017/2020, PlayMode 96/114 (đỏ sẵn). WebGL Development local vào Tiêu đề, đủ dấu; quá hạn mới thử bằng test. Khoá về luồng.
- 2026-12-16 — User chọn "Làm bước 2 rồi thử" (playtest bước 1 + 2 một lần). Mở 🎨 Nền UI · Hộp lần đầu ở Tiêu đề (`local_bfca1e70-d6ac-42f9-880b-0f025ba884db`, checkout chung, chỉ docs + ảnh mô phỏng).
- 2026-12-16 — 👑 chuyển lời user (nguyên văn "Gộp sau bước 2"): playtest bước 1 gộp với bước 2; sau playtest build + đăng lại demo itch.io (gồm font `17d3183`).
- 2026-12-16 — 🎨 xong spec + ảnh + kế hoạch bước 2, user duyệt. User chốt: nút góc "Tài khoản" (liên kết hoặc đổi tài khoản); lần đầu = chưa có file save; Reset → dấu `PlayerSave.ShowFirstRunBox` để hộp hiện lại; giữ nút đóng; vùng chạm cả màn hình; cả bộ `AccountBoxes` thành prefab; không nén asset Tiêu đề. Phát hiện lỗi sẵn: nút "Tên đăng nhập…" đè Huỷ 60 px (sửa Task 3). Sau bước 2: bỏ `AccountBoxes` khỏi bước 4(a). Đề xuất thẻ 🔨 T-a.
