# Kế hoạch: Gacha Pull again/Cancel tại Total, và ProfilePopup mới

> **Đọc khi:** nhận Task 1 hoặc Task 2 của đợt này.
> **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-03-gacha-total-profile-design.md](../specs/2026-12-03-gacha-total-profile-design.md) (đọc hết mục của task mình).

Hai task độc lập, **mỗi task một phiên 🔨** (user test trực quan từng phần). Nhánh làm việc cắt từ `feature/restaurant-tilemap` (hoặc từ nhánh đã merge nó). Chỉ 📋 commit.

## Trước khi bắt đầu

- Xin 👑 CEO khoá Unity (EditMode và PlayMode có chạy). Hỏi 🧭 nếu nhánh gốc không rõ.
- Mở bằng `use_worktree: false` (checkout chung), vì cần `Library/` (L-048); dùng đường dẫn tuyệt đối trong `ctx_execute` (L-049).
- Đọc lesson liên quan: `#ui` (L-045 danh sách cuộn, L-039 chữ dài co, L-036 test chạm bị che, L-052 lớp bắt chạm), `#scene-prefab`. Dựng scene lại bằng builder trước khi chạy test (L-047).

## Global Constraints

- Không đổi luật gacha (tỉ lệ, pity, giá, chốt rút), ví/tiền, server. Task 1 không đụng save. Task 2 chỉ thêm một field vào `PlayerSave` (D-005).
- Hình tạm chỉ dùng hình có sẵn của Unity; tên placeholder `<Tên>_PH_<w>x<h>`.
- Chữ qua `UiText`, đủ tiếng Việt và tiếng Anh; không chuỗi cứng trong view.
- Không allocation trong `Update` của view (L-044); mọi UI giữ trong safe area ở 16:9, 16:10, 4:3, 20:9.
- Xong: chụp ảnh ở 4 tỉ lệ đặt cạnh ảnh duyệt để 🧭 so, báo cáo cho 📋 và 🧭 (mẫu `docs/studio/brief.md`).

## Task 1. Gacha: Pull again và Cancel tại Total

Spec: mục "Việc 7". Không đụng save/server.

- [ ] Viết test đỏ trước: `GachaSceneTests` kiểm Total có hai nút (Cancel trái, Pull again phải) nằm dưới `TotalPanel`, không đè nhau, trong safe area; không còn `GachaRollAgainPopup`.
- [ ] `GachaTotalView`: thay `OkClicked` bằng `CancelClicked`, `PullAgainClicked`; thêm hàm nhận nhãn, bật nút, dòng cảnh báo.
- [ ] `GachaView`: bỏ popup, nối hai sự kiện vào `Dismiss` và `RollAgain`; khi Total hiện thì gọi `GachaViewText.RollAgainLabel`, `CanRollAgain`, `InsufficientGemText`.
- [ ] `GachaSceneBuilder`: dựng hai nút, bỏ khối `RollAgainPopup`, nối trường; xoá `GachaRollAgainPopup.cs` và `.meta` bằng công cụ Unity (không xoá tay `.meta`).
- [ ] Sửa `GachaSceneTests`, `SmokeLoopTests` (3 chỗ `Dismiss`), thêm kịch bản Pull again tại Total (đủ Gem quay tiếp; thiếu Gem nút xám + dòng cảnh báo; Cancel về trang roll).
- [ ] Xoá khoá chữ chỉ popup dùng (grep trước). Dựng lại scene bằng builder, chạy EditMode và PlayMode xanh.
- [ ] Chụp 4 tỉ lệ, báo cáo.

## Task 2. ProfilePopup mới và luật đổi tên 30 ngày

Spec: mục "Việc 9". Đụng save (D-005) nên làm TDD, ưu tiên model Opus theo `agent-routing.md`.

**2a. Luật và save (test trước, chưa đụng UI):**
- [ ] `NameChangeRuleTests` đỏ: lần đầu miễn phí; 29 ngày khoá, 30 ngày mở; cùng tên không tính; rỗng không nhận; mốc ở tương lai khoá đủ 30 ngày.
- [ ] `PlayerSave.NameChangedUtcTicks`, `NameChangeRule`, `GameSession.RenamePlayer`, `PlayerProfile.NameDaysLeft/TryRename`; nối ở `OnlineStartup` (dòng ~267). Giữ `SetName` cũ cho test và seed, ghi rõ trong code là không áp luật.
- [ ] Test: lưu xuống đĩa và mở lại còn mốc; Reset Save Data về 0 (cả file sau Reset); save cũ thiếu field = 0; lưu lỗi vẫn giữ giá trị trong bộ nhớ; field qua `ServerStateApplier.ToUploadJson` và cloud sync không rơi.

**2b. UI:**
- [ ] Test đỏ ở `LobbySceneTests`: hộp trong safe area ở 4 tỉ lệ và rộng đúng tỉ lệ (78/84/92%), nền ngoài tối hơn; ID và icon sao chép cùng hàng ở góc dưới trái; không còn `InputField` trên hộp chính; nút bút có mặt; hai nút Link account/Gift code dưới khung avatar; lưới avatar có `ScrollRect` cấu hình đúng (L-045).
- [ ] `BuildProfilePopup`: bố cục mới; hộp đổi tên con (OverBar) có ô nhập, Xác nhận, Huỷ, dòng "Còn N ngày" hoặc "miễn phí".
- [ ] `ProfilePopup`: bỏ `_nameInput` trên hộp chính; bấm bút mở hộp con; Xác nhận gọi `TryRename`, hiện kết quả (thành công, bị khoá, tên rỗng, lưu lỗi); Link account giữ luồng `AccountBoxes.ShowLink` (hiện trạng thái đã liên kết khi xong), chỉ Gift code ra "Sắp có" kèm `TODO(user)`; icon sao chép + "Đã chép".
- [ ] Sửa các test gọi tên (`SmokeLoopTests` ~771/795/1542, `MissionsPlayTests`, `OnlinePlaytest2`) theo chữ ký; thêm smoke: đổi tên lần đầu thành công, lần hai bị khoá, Reset xong đổi lại được.
- [ ] Dựng lại scene, chạy EditMode và PlayMode xanh; chụp 4 tỉ lệ; báo cáo kèm danh sách khoá chữ mới.

## Review Focus

- Task 1: không còn đường nào đóng Total mà thiếu `_busy = false`; nút Pull again xám khi thiếu Gem; không còn tham chiếu `GachaRollAgainPopup` (cả `.meta` và scene).
- Task 2: Reset xoá mốc (D-005); mốc ghi cùng lần `Persist` với tên (không lệch); luật chỉ ở `NameChangeRule`, UI không tự tính ngày; không thêm gì ngoài `PlayerSave`; chữ hai ngôn ngữ.
