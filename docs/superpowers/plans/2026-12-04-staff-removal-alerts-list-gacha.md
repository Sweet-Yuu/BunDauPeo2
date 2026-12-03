# Kế hoạch: bỏ nhân viên, Alerts chỉ còn thưởng, lọc danh sách nhân vật, Gacha Total và lịch sử 100 lượt

> **Đọc khi:** nhận việc này. User đã duyệt mô phỏng và 6 mặc định (2026-12-04); giao 🔨 được khi CEO cấp khoá Unity. **Cập nhật khi:** tick checkbox lúc xong từng bước.
> Spec: [specs/2026-12-04-staff-removal-alerts-list-gacha-design.md](../specs/2026-12-04-staff-removal-alerts-list-gacha-design.md). Mô phỏng: [mockup.html](../specs/2026-12-04-staff-removal-alerts-list-gacha-mockup.html).

## Trước khi bắt đầu
- Xin 👑 CEO khoá Unity; `use_worktree: false` (checkout chung); nhánh gốc là nhánh hiện tại của luồng (đã có `b965eb4`). **Chạy tuần tự, mỗi phiên một 🔨**, vì cả bốn việc đụng chung `Restaurant.unity` (qua `RestaurantSceneBuilder`/`NavBarBuilder`), `UiText`, `PlayerSave` và khoá Unity. Không song song.
- Model: Phiên 1 và 4 **Opus 5.5 high** (save, server, nhiệm vụ do server giữ); Phiên 2, 3 Sonnet 5.5 high (`agent-routing.md`).
- Lesson: `Grep "#ui|#script|#save" docs/lessons/lesson.md -A 4`; L-015, L-016, L-044, L-047, L-048.
- `git grep -n -E "StaffPanel|StaffingService|StaffRole|AssignStaff|StaffCount|GetStaff|TrimStaff|MaxStaff|new_staff" -- 'Assets/_Project/*.cs'` để có danh sách thật ở nhánh gốc.
- Ảnh chụp 4 tỉ lệ (16:10, 16:9, 20:9, 4:3) ở mỗi phiên có UI, lưu ngoài repo.

## Phiên 1: Việc 1, bỏ nhân viên + HUD (Task 1–4)
- [ ] **1. Test đỏ trước.** `RosterTests`/`SaveCompatibilityTests`: save cũ có `Staff` → `RestaurantCast` đúng, `Staff` rỗng; save cũ không `Staff` → `Customized=false` và cast tự lấy tối đa `MaxCast` (=5) nhân vật đầu theo thứ tự nhận; Reset về mặc định; id lạ giữ. `IncidentDirectorTests` đổi đếm theo cast (hành vi y hệt). `IncomeCalculatorTests` không đổi (chạy để chứng minh).
- [ ] **2. Dữ liệu + Roster.** `PlayerSave.RestaurantCast/RestaurantCastCustomized`; `Roster.Cast`, di trú một lần, bỏ `AssignStaff/TrimStaff/RemoveStaff/StaffCount/GetStaff`; `TeamSnapshot` chỉ đội; `RestaurantConfig.MaxStaff` → `MaxCast = 5` (data asset đổi qua Unity); `StaffRole`/`StaffAssignment` `[Obsolete]`; xoá `StaffingService` + test của nó; `RestaurantProfile/RestaurantSimulation/IncidentDirector/RestaurantService` đọc cast.
- [ ] **3. Nhiệm vụ tân thủ.** Theo câu hỏi 4: xoá `new_staff.asset` bằng Unity và các tham chiếu (`MissionService` dòng ~62, `MissionGoto`, `UiText.Hub`, `ProjectSetup`, test); cập nhật tổng Gem trong `game-design.md` nếu đổi; **báo user** số tổng mới. `OnlineStartup` chỉ sửa nếu còn gọi staff.
- [ ] **4. UI quán.** Xoá `StaffPanel/StaffPanelRows` + `BuildStaffPanel`; `CastPanel/CastPanelRows` mới (popup theo ảnh B, trong thanh Xây dựng); `RestaurantView` vẽ nhân vật đi lại theo cast (đổi tên prefab `StaffWalker_PH` → `CastWalker_PH` bằng Unity); cột nút phải gộp Alerts vào cùng một cột, vị trí suy từ đáy nút trước (`ColumnGap`), test `RectTransform` không chồng ở 4 tỉ lệ; `UiText` vi + en dọn chữ nhân viên. Thêm nút Ẩn/Hiện HUD góc dưới-trái (spec 1e) dùng lại cơ chế ẩn `roots` của Xây dựng, test đủ ca. Chạy EditMode + PlayMode.

## Phiên 2: Việc 2, Alerts + chấm đỏ (Task 5–6)
- [ ] **5. Alerts.** Test đỏ trước (`NotifyRuleTests`): chỉ `MissionReward`/`GiftReward`; thứ tự; chấm đỏ nút. Rút gọn `NotifyKind/NotifySnapshot`, `NotifyView.Capture/Go`, `NotifyPopup`, `UiText` (bỏ khoá không dùng, `UiTextTests`). Kiểm nguồn thư có quà đính kèm vào `GiftReward` chưa.
- [ ] **6. Chấm đỏ nâng cấp.** `CharacterListRows` thêm `CanLevelUp`, `CanUpgrade` (test đủ ca); `CharacterCardView` + `CharactersSceneBuilder` thêm `UpgradeDot_PH_22x22`; `HubNavTests`/`LobbySceneTests` cập nhật.

## Phiên 3: Việc 3, lọc/sắp xếp danh sách nhân vật (Task 7–8)
- [ ] **7. Luật thuần + lưu.** Test đỏ: `CharacterListRows.Sort/Filter` (5 tiêu chí × 2 chiều, ổn định, lọc rarity, chỉ nâng cấp được, lọc rỗng); `PlayerSave.CharacterListPrefs` + `SaveCompatibilityTests` + Reset.
- [ ] **8. UI.** `CharacterListFilterPopup` hai tab (ảnh C), nút Lọc, thẻ hiện Tên / `Lv N` / sao theo `IconInfo`, mặc định chỉ tên (`CharacterCardView`, `CharactersView`, `CharactersSceneBuilder`, `UiText`); ảnh chụp 4 tỉ lệ; hộp trong vùng an toàn.

## Phiên 4: Việc 4, Gacha Total + lịch sử (Task 9–11)
- [ ] **9. Kiểm server trước.** Đọc `Rules/ServerHandlers.Gacha.cs`, `LocalGameServer`: code Rules có chạy trên server thật không. Có thì dừng, hỏi Leader/user.
- [ ] **10. Lịch sử 100 lượt.** Test đỏ: `GachaHistoryPages` (0/1/10/11/100/>100, đảo thứ tự, id lạ), `HandlerGachaTests` (cắt id cũ nhất, mục rỗng bị xoá), di trú 50×10 → 100 mới nhất (`ServerStateApplierTests`/`SaveCompatibilityTests`), Reset xoá. Rồi `MaxHistoryPulls = 100`, `AppendHistory` cắt theo lượt, `ServerStateApplier` cắt lúc nạp; `GachaHistoryPopup` có trang, `GachaHistoryPages`, màu rarity, `GachaSceneBuilder`, `UiText`.
- [ ] **11. Gacha Total hết tràn + dọn.** Nút neo đáy, khung co, chữ "+1 mảnh" (`GachaSceneBuilder`, `GachaTotalView`, `UiText.Gacha`); test bounds ở 4 tỉ lệ; ảnh chụp; quét docs còn chữ "nhân viên"/Staff (screen-flow, roadmap, ideas); EditMode + PlayMode xanh; đo hiệu năng quán và Gacha (performance.md); báo cáo 📋 + 🧭, ghi số test thực sự đổi.

## Cắt khi trễ
Giữ thứ tự Phiên 1 (sửa lỗi đè Build là lỗi user thấy) → 4 (Total tràn) → 2 → 3. Cắt trước: tab "Hiển thị trên icon" (mặc định chỉ tên), rồi lọc "Chỉ nâng cấp được".

## Hình tạm
Theo mục "Chỗ tạm (_PH)" trong spec; không sinh hình/âm thanh lúc chạy; nhân vật đi lại là prefab.

## Review Focus
Không còn đường nào thêm/gỡ "nhân viên"; save cũ (có `Staff`, thiếu field mới, lịch sử 50 mục) đọc được và không mất nhân vật nào; Reset xoá cast, tuỳ chọn danh sách, lịch sử (D-005); thu nhập lý thuyết không đổi; sự cố có người trong quán vẫn tự giải < 8 giây; không chồng nút ở 4 tỉ lệ; server không đổi hợp đồng (hoặc đã hỏi user).
