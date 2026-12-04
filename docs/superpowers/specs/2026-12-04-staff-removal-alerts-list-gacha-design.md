# Spec: bỏ "nhân viên", Alerts chỉ còn thưởng, danh sách nhân vật có lọc, Gacha Total và lịch sử 100 lượt

> **Đọc khi:** làm 4 sửa thiết kế user nêu sau khi thử APK `b965eb4` (2026-12-04). **Cập nhật khi:** user duyệt ảnh mô phỏng hoặc đổi luật.
> Mô phỏng UI (chờ user duyệt trước khi 🔨 dựng): [2026-12-04-staff-removal-alerts-list-gacha-mockup.html](2026-12-04-staff-removal-alerts-list-gacha-mockup.html). Kế hoạch: [plans/2026-12-04-staff-removal-alerts-list-gacha.md](../plans/2026-12-04-staff-removal-alerts-list-gacha.md).
> Đã chốt bằng lời user (không đổi hướng thêm): 4 yêu cầu dưới đây. **User duyệt hết ảnh mô phỏng và mọi đề xuất mặc định (kể cả 6 câu hỏi cuối) ngày 2026-12-04**; mặc định thành luật chốt, 🔨 làm theo.

Không đổi hướng so với [vision](../../vision/vision.md): quán vẫn tự chạy, người chơi chỉ trang trí và nâng cấp.

## Yêu cầu của user (nguyên văn tóm tắt)

1. Nút Xây dựng bị Alerts che. Bỏ hẳn khái niệm "nhân viên": bỏ nút Nhân viên ngoài màn và trang quản lý nhân viên. Thay bằng nhân vật của người chơi tự đi vào quán để ngắm (tham khảo ảnh Princess Connect). Chức năng duy nhất của họ trong quán là xử lý sự cố/tình huống sau này.
2. Alerts chỉ còn "nhận thưởng chưa nhận" (mail, nhiệm vụ, quà…). Nhân vật nâng cấp được thì hiện chấm đỏ trên thanh chọn nhân vật, không đưa vào Alerts.
3. Danh sách nhân vật: icon chỉ hiện tên. Nút lọc: tab 1 sắp xếp/lọc theo rarity, ngày nhận, tên, level, có thể nâng cấp; tab 2 chọn thông tin hiện trên icon (tên, level hoặc sao).
4. Gacha Total: nội dung tràn xuống che nút. Lịch sử quay 10 lượt/trang, tối đa 10 trang (100 lượt; cũ hơn bị xoá, mới vào trang đầu). Mỗi dòng: giờ + ngày, rarity (màu rarity), tên nhân vật.

## Ảnh tham khảo

`ReferenceImages/restaurant-character-placement.jpg` (Princess Connect, "Xếp nhân vật"): hộp giữa màn, tiêu đề xanh, hàng đầu có tab và hai nút lọc/sắp xếp, lưới icon có Lv + sao + dấu tick đã chọn, hàng "thành viên" ở dưới, hai nút Cancel / Done. Chỉ lấy bố cục, không lấy tab tầng, không chép art. **Chưa có ảnh nào cho "hộp lọc hai tab" (việc 3)**: nếu user muốn đúng một game cụ thể, xin ảnh `character-list-filter-*.png` (hộp lọc/sắp xếp mở ra). Không có thì dùng mô phỏng hôm nay.

## Việc 1. Quán: HUD không đè, bỏ nhân viên

### 1a. Bố cục HUD (sửa lỗi đè)
- **Hiện tại:** `NotifyBtn_PH_110x100` (Alerts) neo riêng ở góc trên-phải trong `NavBarBuilder`; cột nút phải (`Build`, `Staff`, `AFK`) neo giữa-phải bằng `ColumnPos(slot) = (-20, 330 - slot*150)` trong `RestaurantSceneBuilder`. Hai nhóm dùng hai hằng số khác nhau và hai root khác nhau (Alerts nằm ngoài `lobbyHud`), nên trên máy thật có tai thỏ/tỉ lệ khác nút Build rơi vào vùng Alerts (ảnh chụp editor 16:9, 20:9 chưa đè nhưng chỉ cách ~40 px).
- **Mới:** Alerts và cột nút phải thuộc **cùng một cột** dưới cùng root vùng an toàn, xếp từ trên xuống: Alerts, Build, Thu AFK; vị trí mỗi nút = đáy nút trước − khoảng cách (một hằng `ColumnGap`), không có số toạ độ cố định riêng cho từng nút. Nút Staff bị bỏ. Cột thấp hơn không gian còn lại (màn 4:3 và 16:10 thấp) thì dồn từ trên xuống, không đẩy xuống dưới thanh nav.
- **Chỗ tạm:** `Alerts` giữ `NotifyBtn_PH_110x100`; các nút cột giữ `<Tên>Button` hiện có.

### 1b. Bỏ khái niệm "nhân viên"
- Bỏ nút `StaffButton` và `StaffPanel` (+ `StaffPanelRows`, hộp danh sách), `StaffingService` (thêm/gỡ, giới hạn 5, `StaffFull`, `AlreadyStaff`), `RestaurantConfig.MaxStaff`, nhãn "nhân viên" trong `UiText` (vi + en), tên "Staff" trong mọi chỗ UI/docs.
- Bỏ chọn người "làm việc ở trạm": giữ nguyên **mô phỏng quán và thu nhập** (đã chốt 2026-12-04: nhân viên/chỉ số không đổi tiền, xem game-design mục Quán). Danh sách người ở quán chỉ còn quyết định ai **hiện hình đi lại** và có ai để **tự xử lý sự cố** hay không.
- Tên gọi: **nhân vật trong quán** (trong code là `Cast`); không nhãn nào có chữ "nhân viên".

### 1c. Ai vào quán (Đề xuất mặc định, chờ user duyệt)
| Câu hỏi | Đề xuất | Lý do |
|---|---|---|
| Nhân vật nào vào quán? | **Người chơi chọn** qua popup "Xếp nhân vật" (ảnh B mô phỏng, theo ảnh Princess Connect); chưa từng chọn thì **tự lấy tối đa 5 nhân vật sở hữu đầu tiên theo thứ tự nhận** | Ảnh tham khảo là popup chọn; người mới có ngay người đi lại, không phải mở popup |
| Tối đa bao nhiêu? | **5** (`RestaurantConfig.MaxCast`, đổi trong dữ liệu; user chốt 2026-12-04, thay đề xuất 8) | Giữ số object đi lại thấp (performance.md) |
| Có thuộc đội chiến đấu cùng lúc? | **Có** (giữ luật user chốt 2026-12-03) | Không gỡ chéo |
| Mở popup từ đâu? | Nút **"Xếp nhân vật"** trong thanh chế độ **Xây dựng** (không có nút ngoài màn) | User bảo bỏ nút Nhân viên ngoài màn; PCR cũng nằm trong menu quán. Thay thế nếu user muốn: nút trong màn Nhân vật |
| Vai/chỉ số quán | Không còn gán vai; chỉ số nấu/phục vụ/thu ngân của `CharacterDefinition` **giữ nguyên, không dùng cho hiển thị mới** | Gỡ chỉ số khỏi dữ liệu là việc lớn và không cần cho 4 yêu cầu; ghi vào [ideas](../../design/ideas.md) "Để sau": dọn chỉ số quán nếu vẫn không đổi tiền |

Chức năng trong quán: **chỉ** xử lý sự cố. Giữ nguyên luật hiện tại: có ≥1 nhân vật trong quán thì sự cố tự giải sau độ trễ < 8 giây (nhiều người thì nhanh hơn, đã làm ở `IncidentDirector`); người chơi vẫn bấm "!" để xử lý ngay; quán 0 người thì chỉ người chơi xử lý. Sau này sự cố/tình huống đổi thì spec riêng.

### 1d. Dữ liệu và di trú (không mất save, D-005)
- `PlayerSave` thêm `RestaurantCast: List<string>` và `RestaurantCastCustomized: bool` (mặc định rỗng, `false`; save cũ thiếu field đọc bình thường). Id không còn sở hữu hoặc không có trong catalog bị lọc khi đọc, giữ nguyên trong list như `OwnedCharacterIds` (id lạ giữ, không hiển thị).
- **Di trú một lần** khi load save có `Staff.Count > 0`: `RestaurantCast = Staff.Select(CharacterId).Take(MaxCast)`, `Customized = true`, rồi **xoá `Staff`** (`new()`); `StaffAssignment`/`StaffRole` giữ trong code chỉ để JsonUtility đọc save cũ, đánh dấu `[Obsolete]`, xoá ở một đợt dọn sau khi user xác nhận không còn save cũ. Save cũ `Staff` rỗng: `Customized = false` (tự lấy theo thứ tự nhận).
- `Roster.SnapshotTeam()` (đang trả `TeamSnapshot(team, staff)`) đổi thành chỉ đội chiến đấu; `ServerStateApplier`/`ServerState` không mang Staff lên server (kiểm; nếu có thì chỉ ngừng ghi, không đổi hợp đồng server).
- **Reset Save Data** (D-005): `PlayerSave` mới nên Cast, Customized và các tuỳ chọn danh sách nhân vật (việc 3) về mặc định; thêm test Reset kiểm cả ba.
- **Nhiệm vụ tân thủ "Xếp 1 nhân viên"** (`new_staff`, 50 Gem, `MissionService` dòng 62 `save.Staff.Count > 0`): hết nghĩa. **Đề xuất:** bỏ khỏi catalog (tổng tân thủ 750 → **700 Gem**); ai đã nhận thì `MissionState` giữ nguyên (id lạ được giữ). Người chơi chưa nhận mất khoản 50: user quyết (xem câu hỏi 4).

### 1e. Nút ẩn HUD để ngắm quán (user thêm 2026-12-04)
- Một nút tròn nhỏ **"Ẩn/Hiện HUD"** (`HudToggleButton_PH_90x90`, biểu tượng mắt) ở **góc dưới-trái** màn quán (trong vùng an toàn, cách mép `ColumnGap`). Bấm: ẩn **toàn bộ HUD** (thanh tài nguyên, thanh thu nhập, avatar, cột nút phải gồm Alerts/Build/AFK/Missions/Mail/Shop, banner Gacha, thanh nav); chỉ còn quán, nhân vật, khách và chính nút này (mờ 60% khi HUD ẩn). Bấm lần nữa: hiện lại.
- Camera vẫn kéo/zoom được. Sự cố vẫn xảy ra và biểu tượng "!" (object trong thế giới) vẫn bấm được; ẩn HUD không dừng đồng hồ nào. Nút bị tắt khi đang ở chế độ Xây dựng hoặc có popup mở.
- **Không lưu**: HUD luôn hiện lúc vào màn quán; đổi màn, vào trận, ra nền rồi quay lại thì hiện lại.
- Dùng lại cơ chế ẩn HUD đang có của chế độ Xây dựng (danh sách `roots` ở `RestaurantSceneBuilder`, L-015/L-016); không viết đường ẩn thứ hai.

### Tiêu chí nghiệm thu (việc 1)
1. Ở 4 tỉ lệ (16:10, 16:9, 20:9, 4:3) chạy bằng test: không cặp nút nào trong cột phải (Alerts, Build, AFK, Missions, Mail, Shop) có `RectTransform` chồng nhau và không nút nào nằm ngoài vùng an toàn/trên thanh nav.
2. Không còn nút/trang/chữ "nhân viên"/Staff trong UI (cả vi và en) và `grep` code cho `StaffPanel|StaffingService|StaffRole|AssignStaff` chỉ còn các chỗ `[Obsolete]` để đọc save cũ.
3. Popup "Xếp nhân vật": chọn/bỏ chọn, tối đa 5 (người thứ 6 bị chặn kèm lời nhắn), Done lưu, Cancel không lưu; hiện đúng số trong quán; nhân vật đi lại khớp danh sách (không allocation trong `Update`, L-044).
4. Save cũ có `Staff` mở được, ra đúng cast cũ, `Staff` rỗng sau khi lưu lại; save cũ không `Staff` có cast tự lấy; Reset xoá hết.
5. Sự cố: ≥1 người trong quán thì tự giải < 8 giây; 0 người thì không; thu nhập lý thuyết (`IncomeCalculator` test) không đổi.
6. Nút ẩn HUD: ở 4 tỉ lệ nút nằm trọn trong vùng an toàn và không chồng nút nào; bấm ẩn thì mọi root HUD tắt (test duyệt danh sách root), chỉ còn nút; bấm lại hiện đủ như cũ; "!" sự cố vẫn bấm được khi HUD ẩn; vào Xây dựng/mở popup thì nút tắt; đổi màn rồi quay lại HUD hiện.
7. Nhiệm vụ tân thủ theo quyết định của user ở câu hỏi 4, test `MissionServiceTests`/`MissionsPageTests`/`GameDataBuilderTests` khớp.

### Chỗ đụng (file dự kiến)
| Nhóm | File |
|---|---|
| Core/Save | `Core/Scripts/PlayerSave.cs`, `Core/Scripts/StaffRole.cs`, `Core/Scripts/ServerStateApplier.cs`, `Characters/Scripts/Roster.cs` (bỏ `AssignStaff/TrimStaff/RemoveStaff/StaffCount/GetStaff`; thêm `Cast` + di trú) |
| Quán | `Restaurant/Scripts/StaffingService.cs` (xoá), `RestaurantService.cs`, `RestaurantProfile.cs`, `RestaurantSimulation.cs`, `IncidentDirector.cs`, `IncomeCalculator.cs`, `RestaurantConfig.cs` (+ data asset `MaxStaff` → `MaxCast`) |
| UI | `UI/Scripts/StaffPanel.cs`, `StaffPanelRows.cs` (xoá), `RestaurantView.cs`, `CastPanel.cs` (mới, popup Xếp nhân vật), `CastPanelRows.cs` (mới, hàm thuần), `HudToggle.cs` (mới, hoặc trong `RestaurantView`), `Text/UiText.Restaurant.cs`, `MissionGoto.cs`, `MissionsPage.cs` |
| Editor | `Editor/RestaurantSceneBuilder.cs` (cột nút, `BuildStaffPanel` → `BuildCastPanel`), `Editor/NavBarBuilder.cs`, `Editor/ProjectSetup.cs`, `Editor/MissionsPageBuilder.cs`, `Editor/StageSelectSceneBuilder.cs` |
| Missions | `Missions/Scripts/MissionService.cs`, `Missions/Data/Missions/new_staff.asset` (xoá qua Unity), `Boot/Scripts/OnlineStartup.cs` |
| Test | `StaffingServiceTests`, `StaffPanelRowsTests` (xoá hoặc đổi tên → `CastPanelRowsTests`), `RosterTests`, `RestaurantProfileTests`, `RestaurantServiceTests`, `RestaurantSimulationTests`, `IncidentDirectorTests`, `IncomeCalculatorTests`, `RestaurantSceneTests`, `SaveCompatibilityTests`, `GameSessionTests`, `OnlineStartupTests`, `LobbyPagesTests`, `LobbySceneTests`, `PlayMode/SmokeLoopTests`, `MissionServiceTests`, `MissionsPageTests`, `GameDataBuilderTests`, `UiTextTests` |

## Việc 2. Alerts chỉ còn thưởng chưa nhận; chấm đỏ nâng cấp ở danh sách nhân vật

- **Alerts (`NotifyRule`)** bỏ bốn loại `Incident`, `AfkCoins`, `StaminaFull`, `StarUp`. Còn `MissionReward` và `GiftReward` (quà chưa nhận trong hạn; thư có quà đính kèm chưa nhận cũng gộp vào `GiftReward` nếu nguồn đó hiện chưa tính: 🔨 kiểm `IMailSource`). `NotifyKind`, `NotifySnapshot` rút gọn; `NotifyView.Go` chỉ còn hai nhánh. Chấm đỏ Alerts = còn ít nhất một thưởng chưa nhận. Thể lực đầy và AFK có nút/hiện riêng (nút Thu AFK, thanh thể lực), sự cố có "!" ở trạm, nên không mất thông tin.
- **Chấm đỏ nâng cấp:** icon nhân vật trong danh sách có chấm đỏ góc trên-phải khi **nâng cấp được** = đủ mảnh nâng sao (`CharacterListRow.CanStarUp`) **hoặc** nâng level được (có thuốc EXP và cấp hiệu lực < cấp người chơi, theo `CharacterLevelService`). Không có chấm trên tab Characters ở thanh nav (đúng lời user; hỏi lại ở câu hỏi 3).
- **Tiêu chí nghiệm thu:** (1) `NotifyRule.Rows` chỉ trả hai loại trên; test cũ về Incident/Afk/Stamina/StarUp được xoá, test mới cho hai loại còn lại và cho thứ tự; (2) mỗi trường hợp chấm đỏ có test hàm thuần (đủ mảnh, đủ thuốc, cả hai, không có, nhân vật tối đa sao và lv); (3) `CharacterListRows` đưa thêm `CanLevelUp` và `CanUpgrade` (`CanStarUp || CanLevelUp`).
- **Chỗ đụng:** `UI/Scripts/NotifyRule.cs`, `NotifyView.cs`, `NotifyPopup.cs`, `CharacterListRows.cs`, `CharacterCardView.cs`, `CharactersView.cs`, `Text/UiText.*` (bỏ `notify.incident|afk|stamina_full|star_up`), `Editor/CharactersSceneBuilder.cs` (chấm đỏ `UpgradeDot_PH_22x22` trên mẫu thẻ), `Tests/NotifyRuleTests.cs`, `CharacterListRowsTests.cs`, `HubNavTests.cs`, `LobbySceneTests.cs`.

## Việc 3. Danh sách nhân vật: icon chỉ tên, nút lọc hai tab

- **Mặc định icon chỉ hiện tên** (bỏ chữ phụ cũ trên thẻ; sao/level chỉ hiện khi user chọn ở tab 2). **User bổ sung 2026-12-04 (khi test):** icon là ảnh nhân vật (chưa có chân dung thì ô xám tạm), viền màu độ hiếm (vàng khi chọn), dòng chữ nằm ở đáy icon trên dải tối `LabelBar_PH` như ảnh mô phỏng; lưới 6 cột × 2 hàng, thẻ 280×300.
- **Nút "Lọc / Sắp xếp"** (góc trên-phải màn Nhân vật) mở hộp (ảnh C):
  - **Tab 1 "Sắp xếp / Lọc":** *Sắp xếp theo* (chọn 1): **Rarity**, **Ngày nhận**, **Tên**, **Level**, **Nâng cấp được**; *Thứ tự*: Giảm dần / Tăng dần. *Lọc*: rarity R / SR / SSR (nhiều lựa chọn, mặc định cả ba), ô **Chỉ nâng cấp được**. Nút Đặt lại, Xong. Mặc định mới: sắp theo Ngày nhận, tăng dần (= thứ tự sở hữu như hôm nay).
  - **Tab 2 "Hiển thị trên icon":** chọn 1 trong **Tên** (mặc định), **Level**, **Sao**; có hàng xem trước 3 icon.
- **Luật sắp xếp** (hàm thuần `CharacterListRows.Sort/Filter`): Rarity SSR > SR > R; Ngày nhận = vị trí trong `OwnedCharacterIds` (danh sách này đã theo thứ tự nhận, **không thêm dữ liệu ngày**); Tên theo `string.Compare` không phân biệt hoa thường theo ngôn ngữ đang chọn; Level = cấp hiệu lực; "Nâng cấp được" = có chấm đỏ lên trước. Bằng nhau thì theo thứ tự nhận (ổn định). Lọc rỗng (không nhân vật khớp) hiện dòng "Không có nhân vật khớp" và nút Đặt lại.
- **Lưu tuỳ chọn:** `PlayerSave.CharacterListPrefs { SortKey, Descending, RarityMask, UpgradableOnly, IconInfo }` (D-005: chỉ qua `PlayerSave`/`SaveService`, do máy giữ, không lên server). Save cũ thiếu field = mặc định trên; Reset Save Data về mặc định; giá trị lạ (enum ngoài khoảng) coi như mặc định.
- **Tiêu chí nghiệm thu:** (1) mỗi tiêu chí sắp xếp × hai chiều có test với dữ liệu hỗn hợp, bằng nhau thì ổn định; (2) lọc rarity (một, hai, ba, không chọn → coi là cả ba), lọc nâng cấp được; (3) tuỳ chọn lưu và đọc lại qua `SaveService`, Reset về mặc định, save cũ đọc được (`SaveCompatibilityTests`); (4) thẻ hiện đúng Tên / `Lv N` / sao theo tab 2 ở 4 tỉ lệ, chữ không tràn thẻ; (5) hộp trong vùng an toàn ở 4 tỉ lệ, đóng bằng Xong/chạm nền; (6) chấm đỏ của việc 2 vẫn hiện sau khi lọc/sắp xếp.
- **Chỗ đụng:** `Core/Scripts/PlayerSave.cs` (+ struct `CharacterListPrefs`), `UI/Scripts/CharacterListRows.cs`, `CharacterListFilterPopup.cs` (mới), `CharacterCardView.cs`, `CharactersView.cs`, `CharactersViewText.cs`, `Text/UiText.*`, `Editor/CharactersSceneBuilder.cs`, `Tests/CharacterListRowsTests.cs`, `CharacterListFilterTests.cs` (mới), `SaveCompatibilityTests.cs`, `GameSessionTests.cs`, `LobbyPagesTests.cs`.

## Việc 4. Gacha Total và lịch sử quay

### 4a. Gacha Total hết tràn
- **Lỗi:** `GachaSceneBuilder` (`TotalRoot`) đặt hai nút Cancel/Pull again ở toạ độ cố định `(∓250, -430)` quanh tâm; lưới 10 icon và chữ "DUPLICATE +1 fragments" (ba dòng) làm khung tổng cao hơn chỗ để. Trên màn thấp/có tai thỏ khung tràn xuống che nút.
- **Mới (ảnh D):** hai nút neo **đáy** `TotalRoot` (cách đáy 24 px, bên trên thanh nav); khung kết quả neo trên và **co theo chỗ còn lại** (lưới 5×2 dùng `GridLayoutGroup` tính ô theo chiều cao khung còn lại hoặc `AspectRatioFitter`, không cố định); dòng cảnh báo thiếu Gem nằm giữa khung và nút nhưng cũng nằm trong vùng còn lại. Chữ ô trùng rút ngắn "+1 mảnh" (một dòng); nhãn NEW giữ.
- **Tiêu chí:** ở 4 tỉ lệ và vùng an toàn thu hẹp, hai nút nằm trọn trong màn và không chồng khung kết quả; test bằng `RectTransform` bounds (như việc 1); bấm Pull again/Cancel vẫn đúng.

### 4b. Lịch sử quay
- **Hiển thị (ảnh E):** popup `GachaHistoryPopup` thành danh sách **trang**: 10 lượt/trang, tối đa 10 trang; trang 1 = 10 lượt mới nhất; nút ◀ ▶ và "Trang n/m" (m = số trang có dữ liệu, ≥1); nút Đóng. Mỗi dòng một **lượt** (một nhân vật): `HH:mm dd/MM/yyyy` (giờ máy, theo giờ địa phương của máy), **rarity** (R/SR/SSR, chữ tô màu rarity: dùng màu rarity đã có trong dự án, 🔨 tra trong `Rarity`/UI rồi ghi vào báo cáo; nếu chưa có thì R xanh dương, SR tím, SSR vàng cam như mô phỏng), **tên nhân vật** theo ngôn ngữ đang chọn. Một lần Quay 10 → 10 dòng cùng giờ, xếp lượt rút sau cùng lên trên (đảo thứ tự rút) để cả danh sách là thứ tự mới → cũ.
- **Dữ liệu:** hôm nay `ServerState.GachaHistory` là list `GachaHistoryEntry {Utc, BannerId, Count, CharacterIds[]}` **một mục mỗi lần bấm**, giới hạn `MaxHistoryEntries = 50` mục (`ServerHandlers.Gacha.AppendHistory`). Đổi thành giới hạn theo **lượt**: `MaxHistoryPulls = 100`; sau khi thêm mục mới, nếu tổng `CharacterIds.Length` > 100 thì cắt các id **cũ nhất** (đầu mảng của mục cũ nhất; mục hết id thì xoá mục). Giữ nguyên cấu trúc `GachaHistoryEntry` (không đổi định dạng save và hợp đồng server): trang hoá và làm phẳng là việc của view (hàm thuần `GachaHistoryPages.Build(history, nameOf, rarityOf)` trả danh sách dòng đã phẳng).
- **Nơi lưu:** `ServerState.GachaHistory` (server/`LocalGameServer` là bản chính) chép về `PlayerSave.GachaHistory` qua `ServerStateApplier` (đã có), tức đi qua `PlayerSave`/`SaveService` như D-005. **Reset Save Data xoá hết** (đã có; test cũ giữ, thêm assert sau khi đổi giới hạn).
- **Di trú (save/server cũ):** mục cũ ≤ 50 mục, mỗi mục tới 10 id = tối đa 500 id → lần nạp đầu cắt về 100 lượt mới nhất (theo luật cắt trên) trong `ServerStateApplier.FromSave`/`LocalGameServer` khi nạp; không mất dữ liệu nào khác (pity, mảnh, Gem không đụng). Mục đợt 1 ghi giây Unix vẫn được `HistoryToTicks` đổi như cũ. Mục không còn tìm thấy id nhân vật trong catalog: hiện dòng với tên "?" và rarity "-" thay vì bỏ dòng (đủ 100 lượt vẫn đếm).
- **Rủi ro cần 🔨 kiểm:** `Rules/ServerHandlers.Gacha.cs` có phải code dùng chung với server thật (UGS Cloud Code) hay chỉ dùng cho `LocalGameServer`? Nếu server thật chạy bản riêng thì đổi giới hạn ở đó cũng là đổi server: dừng, hỏi Leader/user, không tự deploy.
- **Tiêu chí nghiệm thu:** (1) test `GachaHistoryPages`: 0 lượt (một trang rỗng "Chưa có lượt quay"), 1, 10, 11, 100, > 100 lượt (cắt), mục 10 lượt đảo thứ tự, trang đầu là mới nhất, id lạ; (2) test `ServerHandlers.Gacha`: thêm lượt vượt 100 thì cắt id cũ nhất, mục rỗng bị xoá, Quay 10 lúc đã đủ 100 giữ đúng 100; (3) test di trú: save 50 mục × 10 → còn đúng 100 lượt mới nhất; (4) `GachaSceneTests` dựng popup ở 4 tỉ lệ: 10 dòng không tràn khung, nút trang và Đóng bấm được; (5) Reset xoá lịch sử.
- **Chỗ đụng:** `Rules/ServerHandlers.Gacha.cs`, `Rules/ServerState.cs` (kiểm), `Core/Scripts/ServerStateApplier.cs`, `Gacha/Scripts/GachaService.cs`, `UI/Scripts/GachaHistoryPopup.cs`, `GachaViewText.cs`, `GachaView.cs`, `GachaTotalView.cs`, `GachaHistoryPages.cs` (mới), `Text/UiText.Gacha.cs`, `Editor/GachaSceneBuilder.cs` (+ nút trang và `GachaHistoryBox_PH_1200x800`), `Tests/GachaSceneTests.cs`, `GachaViewTextTests.cs`, `HandlerGachaTests.cs`, `GachaServiceTests.cs`, `ServerStateApplierTests.cs`, `SaveCompatibilityTests.cs`, `LocalGameServerTests.cs`.

## Chỗ tạm (_PH)
Hình tạm là hình vuông/tròn có sẵn của Unity (component `Image` trên Canvas), thay được qua Inspector, không sinh bằng code lúc chạy:
`Alerts` (`NotifyBtn_PH_110x100` giữ), `CastPanelRoot` hộp `CastBox_PH_1200x760`, thẻ nhân vật `HudToggleButton_PH_90x90`, `CastCard_PH_130x150`, dấu chọn `CastTick_PH_36x36`, nhân vật đi lại dùng prefab `StaffWalker_PH_69x119` hiện có (**đổi tên** thành `CastWalker_PH_69x119` bằng Unity để `.meta` đi theo), chấm đỏ `UpgradeDot_PH_22x22`, nút Lọc `FilterButton_PH_160x60`, hộp lọc `FilterBox_PH_900x640`, ô chọn `FilterChip_PH_160x56`, dòng lịch sử `HistoryRow_PH_1100x64`, nút trang `HistoryPage_PH_90x60`.

## Câu hỏi cho user (đã duyệt mặc định 2026-12-04)
1. **Số nhân vật tối đa trong quán:** user chốt **5** (2026-12-04, sửa đề xuất 8).
2. **Cách vào quán:** mặc định **người chơi chọn trong popup "Xếp nhân vật"** (mở từ thanh Xây dựng), chưa chọn lần nào thì tự lấy theo thứ tự nhận. Hay muốn **tất cả nhân vật sở hữu tự đi vào** (không popup)?
3. **Chấm đỏ nâng cấp:** mặc định chỉ trên icon trong danh sách (đúng lời user). Có muốn thêm chấm trên tab Characters của thanh nav không?
4. **Nhiệm vụ tân thủ "Xếp 1 nhân viên" (50 Gem):** mặc định **bỏ** (tổng 700 Gem). Hay đổi thành một việc khác để giữ 750?
5. **Hiển thị trên icon (tab 2):** mặc định chọn **một** trong Tên / Level / Sao. Hay muốn Tên luôn hiện và chọn thêm Level hoặc Sao?
6. **Giờ ở lịch sử quay:** mặc định giờ **máy** (địa phương). Hay giờ Việt Nam cố định như nhiệm vụ ngày?

## Rủi ro
- Việc 1 đụng save, nhiệm vụ do server giữ và `RestaurantSceneBuilder` (cùng file với Build/AFK): làm tuần tự, **Opus 5.5 high** (agent-routing: đụng save và server); cần khoá Unity, `use_worktree: false`.
- Đổi giới hạn lịch sử có thể chạm server thật (xem 4b); nếu có thì tách thành hỏi user.
- Gỡ `StaffingService` đụng ~55 test; xoá test thuần nhân viên và cập nhật số liệu "test thực sự đổi" trong báo cáo.
- Chưa có ảnh tham khảo hộp lọc hai tab; nếu user thấy mô phỏng sai ý thì xin ảnh một lần, không đoán lần hai (designer.md).
