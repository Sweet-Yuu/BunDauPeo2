# Kế hoạch: nhân viên tự động (bỏ chọn vai)

> **Đọc khi:** nhận việc này. User đã duyệt (2026-12-03) và vision/game-design đã sửa; giao 🔨 được sau việc bố cục Xây dựng. **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-03-staff-auto-design.md](../specs/2026-12-03-staff-auto-design.md).

## Trước khi bắt đầu
- Chỉ làm sau việc bố cục Xây dựng (cùng đụng `RestaurantView`, `RestaurantSceneBuilder`). Xin khoá Unity; `use_worktree: false`; Opus (đụng tiền và save, `agent-routing.md`).
- `git grep -n -E "StaffRole|AssignStaff|StaffingService|\.Role\b" -- 'Assets/_Project/*.cs'` để có danh sách thật ở nhánh gốc của bạn.
- Lesson: `#script`, `#ui`, L-015 (cờ chặn dùng chung), L-016 (Validate không dừng quán), L-047.

## Tasks (làm tuần tự, mỗi bước test xanh)
- [x] **1. Luật trong dữ liệu.** `RestaurantConfig.MaxStaff = 5`; `StaffingService` giới hạn tổng nhân viên (thay `RoleFull` bằng `StaffFull`); test đỏ trước.
- [x] **1b. Bỏ loại trừ đội/quán.** Test đỏ trước (`RosterTests`): thêm vào đội không gỡ khỏi Staff và ngược lại; `Roster.AddToTeam/AssignStaff` thôi gỡ chéo; bỏ nhãn "đang ở quán" và hộp xác nhận ở `TeamSelect*`/`TeamCardView`/`CombatViewText`. Server không đổi.
- [x] **2. Hồ sơ tự xếp trạm.** `RestaurantProfile.Build` chọn nhân viên hợp nhất theo chỉ số trạm, tới số ô; `Workers(role)` giữ chữ ký. Test: 5 người, nhiều trạm, người thừa, người giỏi nhiều trạm.
- [x] **3. Hết dừng vì thiếu người.** `IncomeCalculator` bỏ nhánh 0 khi trạm trống (tốc độ gốc); `RestaurantSimulation` tương ứng. Tính lại bảng thu nhập lý thuyết và **báo user** số mới (cân bằng) trước khi chốt.
- [x] **4. Sự cố tự giải quyết.** `IncidentDirector`: có nhân viên thì tự giải quyết sau độ trễ giảm theo số người; vẫn cho bấm. Test thời gian bằng đồng hồ giả (`IClock`).
- [x] **5. UI.** `StaffPanel`/`StaffPanelRows`: danh sách nhân viên (≤5) có thêm/gỡ, **không có chọn vai**; hiện trạm mạnh nhất của từng người; `RestaurantView` cho nhân viên đi lại (chỉ phần nhìn, không allocation trong `Update`, L-044). Nhãn ba nâng cấp ô đổi thành "số trạm" (`UiText` hai ngôn ngữ).
- [x] **6. Dọn và tài liệu.** vision/game-design đã sửa sẵn; còn screen-flow, roadmap, ideas (quét chữ "xếp nhân viên"); cập nhật bảng thu nhập lý thuyết ở game-design khi có số mới; chạy EditMode + PlayMode; báo cáo 📋 + 🧭, ghi số test thực sự đổi.

## Hình tạm
Làm theo mục "Chỗ tạm (_PH)" trong spec; không sinh hình/âm thanh lúc chạy (nhân viên đi lại là prefab, không `Sprite.Create`).

## Review Focus
Không còn đường nào vẫn bắt chọn vai; save cũ có `Role` đọc bình thường; Reset xoá đội nhân viên (D-005); không dừng thu nhập khi 0 nhân viên; thu nhập lý thuyết khớp cân bằng mới; không đổi server.
