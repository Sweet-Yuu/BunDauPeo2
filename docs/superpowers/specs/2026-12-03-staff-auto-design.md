# Nhân viên tự động: bỏ chọn vai Nấu/Phục vụ/Thu ngân (ĐỔI LUẬT GAME)

> **Đọc khi:** làm lại cơ chế nhân viên của quán (user playtest 2026-12-03). **Việc này đổi luật game.** User đã DUYỆT gói nhỏ nhất và chữ sửa vision/game-design (2026-12-03); các dòng đó đã được sửa trong cùng nhánh. Còn lại: tính lại cân bằng khi làm (Task 3).
> **Cập nhật khi:** user đổi luật nhân viên.
> Kế hoạch: [plans/2026-12-03-staff-auto.md](../plans/2026-12-03-staff-auto.md). Độc lập với [bố cục Xây dựng](2026-12-03-build-mode-layout-design.md) (nhưng cùng đụng `RestaurantView`, `RestaurantSceneBuilder`: làm lần lượt, không song song).

## Yêu cầu của user

- Chỉ nhân vật được vào quán, **tối đa 5**, đi lại tự do và **tự giúp xử lý sự cố**.
- Bỏ bước chọn vai Nấu/Phục vụ/Thu ngân: vai tự động.

## Hiện trạng (đã kiểm code)

- `PlayerSave.Staff` là danh sách `StaffAssignment {CharacterId, Role}`; `Roster.AssignStaff` gán một vai và **gỡ nhân vật khỏi `BattleTeam`** (nhân vật chỉ ở một nơi); `StaffingService` giữ luật số ô theo vai.
- Ba loại ô (`CookSlots`, `ServeSlots`, `CashierSlots`), tăng bằng nâng cấp; mỗi vai chỉ nhận nhân viên tới số ô, người thừa bị bỏ qua (không bị gỡ).
- `RestaurantProfile.Build` gom nhân viên theo vai, mỗi người đóng góp chỉ số của vai đó (`RestaurantStats.Cooking/Serving/Cashier`).
- `IncomeCalculator`: **vai nào không có ai thì thu nhập = 0** (đây là "thiếu người thì dừng").
- `IncidentDirector`: sự cố gắn với một vai (`ActiveIncident.Role`); chỉ xử lý được khi vai đó có người (`CanResolve`).
- Server **không đụng**: danh sách nhân viên nằm trong save ở máy; `ServerStateApplier` chỉ lọc bỏ người không còn sở hữu. Không cần hỏi 🧭 Online (chỉ báo cho họ biết cho đủ).

## Đề xuất nhỏ nhất (chờ user duyệt)

1. **Giữ dữ liệu, bỏ lựa chọn.** `StaffAssignment.Role` và `StaffRole` vẫn còn trong save (không migrate; save cũ đọc bình thường), nhưng **không còn ý nghĩa với người chơi**: người chơi chỉ "thêm/gỡ nhân viên", tối đa 5 (`MaxStaff = 5` trong `RestaurantConfig`).
2. **Vai tự động.** `RestaurantProfile.Build` xếp mỗi trạm (Nấu/Phục vụ/Thu ngân) bằng những nhân viên hợp nhất theo chỉ số của trạm đó, tới số ô; một nhân viên có thể phụ nhiều trạm (đi lại giữa trạm, phần thể hiện trong view). Mô phỏng và `IncomeCalculator` đọc `Workers(role)` như cũ nên **không đổi** nếu giữ kiểu dữ liệu.
3. **Không còn dừng vì thiếu người.** Trạm không có ai chạy ở tốc độ gốc (thay cho 0). `IncomeCalculator`: bỏ nhánh `Workers(role).Count == 0 → 0`.
4. **Sự cố.** Có ≥1 nhân viên thì sự cố tự được giải quyết sau một khoảng trễ (nhiều nhân viên thì nhanh hơn); người chơi vẫn bấm được để xử lý ngay. Bỏ điều kiện "vai đó có người" của `CanResolve`.
5. **Đi lại là phần nhìn.** Nhân viên đi quanh quán trên view, không có toạ độ trong mô phỏng (đúng nguyên tắc spec nội thất: mô phỏng không biết toạ độ).
6. **Ba nâng cấp ô** (Nấu/Phục vụ/Thu ngân) đổi nhãn thành "số trạm" cùng tác dụng: không đổi số cấp hay giá.
7. **BỎ luật loại trừ** (user quyết 2026-12-03, đảo bản đầu): nhân vật vừa ở đội chiến đấu vừa làm nhân viên được. `Roster.AddToTeam` thôi gỡ khỏi `Staff`; `Roster.AssignStaff` thôi gỡ khỏi `BattleTeam`; `TeamSelectRows`/`TeamCardView`/`TeamSelectPopup` bỏ nhãn "đang ở quán" và hộp xác nhận "rời quán" (`CombatViewText.StaffTag/ConfirmFromStaff`). Server và Combat không chặn gì (đã kiểm): đây là đổi hoàn toàn ở client. **Đổi hướng game**: `vision.md` dòng 12 mất vế "không thể làm cả hai".

**Phương án khác (không đề xuất):** bỏ hẳn trạm và nâng cấp ô (đổi luật cân bằng lớn); hoặc nhân viên chỉ giúp sự cố, không cộng tốc độ (đơn giản hơn nhưng nhân vật mất lý do tồn tại ở quán).

## Cân bằng (phải làm, chưa làm)

Bỏ "0 khi thiếu người" **và** bỏ luật loại trừ (đội mạnh + quán đông cùng lúc) làm thu nhập **cao hơn hôm nay**, có thể nhiều. 🔨 tính lại bảng thu nhập lý thuyết (game-design dòng ~75) và báo user trước khi chốt số gốc/trạm. Chưa tính được ở bước docs.

## Sửa tài liệu (user duyệt 2026-12-03, ĐÃ SỬA)

Chữ thật nằm ở `vision.md` và `game-design.md`; bảng dưới là ý định. Riêng sự cố: độ trễ tự xử lý ngắn hơn 8 giây và tính là "kịp"; số cụ thể do 🔨 đặt trong config.

| File:dòng | Hiện | Đề xuất |
|---|---|---|
| `vision/vision.md:12` | "...không thể làm cả hai cùng lúc, nên ... cân nhắc giữa đội mạnh và quán đông" | bỏ vế đó; "vừa đi chiến đấu vừa vào quán cùng lúc; tối đa 5 nhân viên, tự đi lại, tự giúp xử lý sự cố" (ĐÃ SỬA) |
| `design/game-design.md:25` | "chỉ ở một nơi..." | "có thể vừa ở đội vừa làm quán" (ĐÃ SỬA) |
| `design/game-design.md:57` | "thiếu người thì đứng yên... đội mạnh hay quán đông" | "thiếu nhân viên thì tốc độ gốc" (ĐÃ SỬA) |
| `vision/vision.md:50` | "Xếp nhân viên, quán tự kiếm Coin." | "Cho nhân viên vào quán (tối đa 5), quán tự kiếm Coin." |
| `design/game-design.md:23` | chỉ số quán (nấu, phục vụ, thu ngân) | giữ chỉ số; ghi "tự chọn trạm hợp nhất" |
| `design/game-design.md:49` | "nhân vật làm việc ... ở vị trí được xếp" | "nhân vật tự đi làm; người chơi chỉ chọn ai vào quán" |
| `design/game-design.md:54` | dây chuyền nấu, phục vụ, thu ngân | giữ dây chuyền; thêm "thiếu người: tốc độ gốc, không dừng" |
| `design/game-design.md:58` | ba nâng cấp ô | đổi nhãn "số trạm" |
| `design/game-design.md:63` | sự cố cần người theo vai | "có nhân viên thì tự giải quyết sau độ trễ; bấm để xử lý ngay" |
| `design/game-design.md:75` | thu nhập lý thuyết nút cổ chai | cập nhật sau khi tính lại cân bằng |

## Chỗ đụng (số = dòng khớp trong code trên origin/feature/restaurant-tilemap)

| Nhóm | File |
|---|---|
| Luật/dữ liệu | `Core/Scripts/StaffRole.cs`, `PlayerSave.cs`, `Characters/Scripts/Roster.cs` (4), `Restaurant/Scripts/StaffingService.cs` (15), `RestaurantProfile.cs` (10), `RestaurantService.cs` (2), `RestaurantConfig` (thêm `MaxStaff`) |
| Mô phỏng | `RestaurantSimulation.cs` (27), `IncomeCalculator.cs` (3), `IncidentDirector.cs` (9), `IncidentDefinition.cs` (2) |
| UI | `UI/Scripts/StaffPanel.cs` (6), `StaffPanelRows.cs` (14), `RestaurantView.cs` (14), `RestaurantViewText.cs` (4), `NotifyRule.cs` (2), `TeamSelectRows.cs`/`TeamSelectPopup.cs`/`TeamCardView.cs`, `CombatViewText.cs` |
| Editor | `Editor/ProjectSetup.cs` (5), `RestaurantSceneBuilder.cs` |
| Test | `StaffingServiceTests` (31), `RestaurantProfileTests` (25), `StaffPanelRowsTests` (24), `RestaurantSimulationTests` (23), `RosterTests` (17), `RestaurantServiceTests` (14), `SmokeLoopTests` (13), `RestaurantViewTextTests` (10), `IncidentDirectorTests` (9), `IncomeCalculatorTests` (9), `NotifyRuleTests` (8), `TeamSelectRowsTests` (7) và ~12 file khác có khớp lẻ (xem `git grep` trong kế hoạch) |
| Docs | bảng "Sửa tài liệu" ở trên, `docs/design/screen-flow.md`, `docs/roadmap.md` |

## D-005 và server
- Không thêm field save; `StaffAssignment.Role` còn trong save (giá trị cũ vô hại). Reset Save Data vẫn ghi đè cả `PlayerSave`, nên đội nhân viên bị xoá như cũ.
- Server không đổi.

## Chỗ tạm (_PH)

Luật hình tạm (user 2026-12-03, `CLAUDE.md` + `docs/guides/unity-workflow.md` "UI và hình tạm"): mọi hình, âm thanh, hiệu ứng tạm là object/asset trong Unity, thay được qua Inspector; **không** sinh lúc chạy bằng code (Sprite.Create, Texture2D, AudioClip.Create, GL/OnGUI, mesh tự tạo); script Editor dựng rồi lưu vào scene/asset thì được. Báo cáo cuối kênh liệt kê chỗ tạm mới.

| Việc | Tên | Kích thước | Ghi chú |
|---|---|---|---|
| Nhân viên đi lại | `StaffWalker_PH_64x96` | 64×96 | prefab SpriteRenderer, gán sprite nhân vật có sẵn nếu có, không thì hình có sẵn của Unity; tối đa 5 bản, nhân bản từ prefab, không tạo sprite lúc chạy |
| Bong bóng sự cố tự xử lý | `IncidentAutoBubble_PH_48x48` | 48×48 | Image gắn sẵn trên trạm, bật/tắt |
| Hiệu ứng xử lý xong | `IncidentAutoResolve_PH` | | ParticleSystem prefab trong scene; không thêm âm thanh nếu user chưa yêu cầu |
| Panel Nhân viên (≤5, không chọn vai) | dùng lại hàng `StaffPanel` có sẵn | | tên mới nếu thêm: `<Tên>_PH_<w>x<h>` |

## Rủi ro
- Cân bằng thu nhập (trên). Chỉ số "Cooking/Serving/Cashier" trong dữ liệu nhân vật vẫn dùng nhưng người chơi không thấy vai: UI cần cho biết nhân vật mạnh trạm nào.
- Tài liệu nói "xếp nhân viên" nhiều chỗ (ideas, screen-flow, roadmap): quét sót thì docs mâu thuẫn.
- Bỏ loại trừ đụng thêm `Roster`, `RosterTests` (17), `TeamSelect*`/`TeamCardView`, `CombatViewText`, `TeamSelectRowsTests` (7), `CombatViewTextTests` (5), `StageSelectSceneTests` (4).
- Hơn 40 file bị đụng, riêng test ~250 dòng khớp: dễ vỡ; làm theo thứ tự trong kế hoạch, mỗi bước test xanh.
