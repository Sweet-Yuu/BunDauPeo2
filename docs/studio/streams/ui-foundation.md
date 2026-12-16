# 🧱 Luồng Nền UI

> **Đọc khi:** mở 🧭 Leader Nền UI hoặc kênh con của luồng này.
> **Cập nhật khi:** mở/xong kênh con, user chốt, test xanh, 📋 commit. Chỉ Leader Nền UI ghi.

## Bây giờ

- **Việc:** làm [D-022](../../decisions/decisions.md) theo đúng thứ tự: (1) Localization → (2) hộp chọn lần đầu ở Tiêu đề (chỉ Android) + DOTween → (3) sửa hard code theo danh sách user duyệt (luật ở [code-style.md](../../guides/code-style.md) mục "Không hard code…").
- **Nhánh:** `user/temp` (checkout chung `D:\Unity\BunDauPeo`). Không tạo nhánh mới, không về `feature/restaurant-tilemap`. 📋 commit lên `user/temp`. Merge/xoá nhánh chỉ khi user bảo.
- **Khoá Unity:** 👑 cấp cho luồng 2026-12-16; Leader cấp tiếp cho 🔨 của luồng, trả 👑 khi xong. Không chạy song song (Localization đụng mọi màn), nên 🎨 cũng làm trong checkout chung.
- **Spec bước 1:** [localization-design](../../superpowers/specs/2026-12-16-localization-design.md) (user duyệt 2026-12-16), [kế hoạch](../../superpowers/plans/2026-12-16-localization.md) 6 task, 2 phiên: L-a Task 1–3, L-b Task 4–6. User chốt: Addressables đi kèm, thoại truyện chuyển luôn, ba bảng UI/Names/Story (key UI giữ `khu.tên`), `UiText`/`LocalizedText` giữ làm lớp mỏng.
- **Bước kế:** 🔨 phiên L-b (Task 4–6), bàn giao của L-a ở thư mục ghi chú chung (`side-session-notes/local_eccbe79d-…/l10n-phien-La-ban-giao.md`). Khoá Unity giữ cho L-b.
- **Không đụng:** file user để ngoài commit (`Assets/Settings/UniversalRP.asset`, `ProjectSettings/UnityConnectSettings.asset`, `Assets/Resources/PerformanceTest*`, `.vscode/`, `test-results.xml`); Combat 2; deploy server.

## Các bước

| # | Việc | Ghi chú | Trạng thái |
|---|---|---|---|
| 1 | Localization: chuyển hết `UiText.*.cs` (~529 dòng, 14 file trong `UI/Scripts/Text/`) + `_displayNameEn`… của ScriptableObject sang String Table (vi, en), xoá bảng chữ trong code | Giữ đúng `PlayerSave.Language`, nút đổi ngôn ngữ, Reset Save. Package Localization user đã chốt (D-022), ghi `tech-stack`. Key `account.guestplay_btn` user đã thêm (`UiText.Online.cs`, `Title.unity`) | L-a (Task 1–3) xong, chờ 📋 commit; L-b (Task 4–6) kế |
| 2 | Tiêu đề Android: lần đầu chạm → hộp "Đăng nhập bằng tài khoản / Chơi dưới dạng khách"; lần sau vào thẳng, nút Liên kết tài khoản góc trên phải cạnh nút tắt tiếng. Web giữ D-021 | Ảnh mô phỏng user duyệt trước. Thay bản test trong `TitleView.Enter`; giữ animation/âm thanh của user (`4f00853`: `AnimationTitle`, `PlaySoundOnEnter`, ảnh `UI/Art/*Title*`); `AccountBoxes` thành prefab. Chỗ không rõ thì hỏi user | chờ bước 1 |
| 3 | DOTween thay hết hiệu ứng UI viết tay; thông số trong SO hiệu ứng | DOTween ở `Assets/Plugins/Demigiant` | chờ bước 2 |
| 4 | Hard code: (a) `AccountBoxes`, `OnlineOverlay`, `WaitOverlay` → prefab; (b) màu cố định ~10 view → SO bảng màu UI; (c) thời gian/độ mạnh hiệu ứng, số bố cục → SO; (d) `DevOverlay` cuối | Số cân bằng trong Restaurant/Combat/IconicConfig đã ổn | chờ bước 3 |

Xong mỗi bước: test EditMode/PlayMode xanh theo kế hoạch, ảnh chụp 16:9 cho UI, báo cáo cuối kênh gửi 📋 và 👑.

## Nhật ký

- 2026-12-16 — 👑 mở luồng, 🧭 Nền UI #1 (`local_eccbe79d-a26f-47c4-a752-6fcb682aefb2`). Tạo group sidebar `🧱 BunDauPeo · Nền UI` (👑 tách Leader và xếp vào).
- 2026-12-16 — Mở 🎨 Nền UI · Spec Localization (`local_fbb05c30-9046-49d1-a1d7-c12ee5641f3f`, checkout chung, chỉ docs): spec `2026-12-16-localization-design.md` + kế hoạch `2026-12-16-localization.md`.
- 2026-12-16 — 🎨 xong spec + kế hoạch Localization, user duyệt (`2b56933`). Mở 🔨 Nền UI · Localization (Task 1–3) (`local_19dc2982-09ae-4516-98d6-98c0835d1e92`).
- 2026-12-16 — Test gốc đỏ sẵn do wip Tiêu đề của user (`4f00853`, hộp thử không có hành động): EditMode 2008/2011 (2 `TitleSceneTests`, 1 skip), PlayMode qua Title đỏ (vd. `MailPlayTests` 10/10). 🧭 chốt: không sửa Title ở bước 1 (để bước 2); PlayMode đo trước/sau cùng bản vá tạm `_ = ConnectAsync()`, hoàn nguyên ngay, không vào diff. Số gốc: EditMode 2008/2011 (đỏ 2, bỏ qua 1), PlayMode 93/111 (đỏ 7, bỏ qua 11, đo với vá tạm).
- 2026-12-16 — 🔨 L-a cài Localization 1.5.14 + Addressables 2.9.1, viết `GameText` + test; dừng giữa Task 1 vì auto mode chặn lệnh (asmdef + `LocalizationMigration` + batch), chờ user duyệt trong kênh 🔨. Cây chưa compile, chưa commit. Khác kế hoạch: `GameText` gắn tạm selector đọc `GameLanguage` lúc khởi tạo.
- 2026-12-16 — 🔨 L-a xong Task 1–3 (checkbox đã tick): EditMode 2022/2025 (+13 task, +1 stub Addressables; 2 đỏ sẵn Tiêu đề, 1 skip), PlayMode 94/112 (+1; đúng 7 đỏ sẵn, 11 skip), vá tạm đã hoàn nguyên. Lệch kế hoạch: 22 dòng trống chủ ý ở Names/Story (test cho phép, UI cấm trống); selector locale tạm khi Play (L-074). Gửi 📋.
