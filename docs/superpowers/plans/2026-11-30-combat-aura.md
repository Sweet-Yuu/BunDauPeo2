# Combat 2 (Aura theo hàng, Nội Tại, Chọn Lõi, 3 sao): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 Leader chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Các bước dùng cú pháp checkbox (`- [ ]`) để theo dõi; tick khi xong.

**Goal:** Aura tăng theo hàng đứng, Nội Tại xem được, Chọn Lõi (6 ô Đồ, 1 trong 3 lõi, roll 1 lần, phiếu chặn nhịp), đội hình tối đa 5 (phe ta bên trái, quái bên phải; màn Chọn đội giữ nguyên, class quyết định hàng), mỗi màn 3 wave và 3 sao, thêm vai trò Sát Thủ; giữ nguyên lượt theo tốc độ, công thức sát thương, AUTO, thể lực.

**Architecture:** Mở rộng `CharacterDefinition` (AuraMax, Nội Tại), `CombatConfig` (Aura theo hàng, phiếu, bậc lõi, giây AUTO), `BattleFormation` (thêm Sát Thủ vào hàng giữa), `BattleSession` (Aura theo hàng, phiếu và Chọn Lõi, tính sao), `CoreDefinition`/`CoreCatalog` (dữ liệu lõi), `StageDefinition` (đúng 3 wave, `StarRounds`), sao lưu ở **server** (phương án B, user giao 🎨 chọn 2026-12-01; xem Task 8). UI: nút Nội Tại, thanh Aura, lưới 6 ô Đồ bố cục 3×2, màn Chọn Lõi, thanh giám khảo, ba sao.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI (hình có sẵn), Test Framework (EditMode, PlayMode), CLI `unity`.

**Spec:** [2026-11-30-combat-aura-design.md](../specs/2026-11-30-combat-aura-design.md) (**user duyệt bản viết và đổi server 2026-12-01**; Task 6 còn chờ ảnh mô phỏng hàng ngang; Task 8 cần 🧭 Online). "Mục N" là mục của spec.

## Trước khi bắt đầu

1. **User duyệt spec** và chốt các `TODO(user)` ở mục 11. **Chưa duyệt thì không bắt đầu Task 1.** Task 4 (Chọn Lõi) cần thêm **danh sách lõi mẫu** từ user.
2. **User duyệt ảnh mô phỏng** UI Trận (mục 9) trước Task 6.
3. Cần **khoá Unity** từ 👑 CEO (chạy test, dựng lại scene).
4. Phương án A (sao ở máy) chỉ khi sao **chỉ để xem**. Nếu sao ảnh hưởng thưởng hoặc mở khoá, **bắt buộc phương án B**: đổi `ServerState`/`Rules`/`GameData`/`ServerModule`/`ProtocolVersion` và deploy; đó là thay đổi lớn, cần 🧭 Online tham gia và user quyết định, nên dừng và báo 🧭 trước khi làm. **User đã chốt phương án B (2026-12-01):** Task 5 chỉ tính sao ở client; lưu và đồng bộ sao ở Task 8, làm cùng 🧭 Online.
4a. **Nhánh:** sau khi user duyệt, tách nhánh docs Combat 2 riêng cắt từ `main` (không chung nhánh Cốt truyện). Nhờ **🧭 Online đọc** phần server và lưu (spec mục 7, 14) trước khi xếp 🔨.
5. Không đổi tên/dữ liệu quái và màn theo cốt truyện comedy ở đây (chờ user chốt cốt truyện từng chapter).

## Global Constraints

- Không sửa/xoá tay `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`. **Không sửa tay `.unity` hay `.asset`**: scene chỉ đổi bằng builder rồi lệnh Rebuild; asset dữ liệu (lõi, Nội Tại) chỉ đổi bằng `ProjectSetup` và **chỉ tạo khi chưa có, không ghi đè** phần user đã sửa trong Inspector.
- **Git: không commit, không push** (chỉ 📋 Thư ký). Không có bước commit trong kế hoạch.
- **D-005:** `PlayerSave.StageStars` có giá trị game mới đúng (rỗng); service không giữ bản sao, đọc `_save` mỗi lần. Thứ tự `BattleTeam` là vị trí, không thêm field.
- Enum giá trị lưu: chỉ thêm cuối (`CharacterClass.Assassin = 6`).
- Mọi chữ người chơi thấy qua `UiText` (hai ngôn ngữ). Tên, mô tả lõi và Nội Tại nằm trong asset hai ngôn ngữ.
- UI chỉ dùng hình có sẵn của Unity; object tên `<Tên>_PH_<rộng>x<cao>`. `Update` của view không cấp phát (L-044).
- Chạy test: `unity test . --mode EditMode --output <file>`. Tìm bài học trước khi sửa: `Grep "#script" docs/lessons/lesson.md -A 4`, `#ui`, `#save`.

## Chia phiên 🔨

- **Phiên 1: Task 1–3** (dữ liệu, Aura theo hàng, Nội Tại; không UI). Task 2 và 3 độc lập sau Task 1, có thể song song.
- **Phiên 2: Task 4–5** (Chọn Lõi, 3 wave và 3 sao). Hai task chạm file khác nhau, có thể song song.
- **Phiên 3: Task 6–7** (UI Trận, docs và kiểm cuối). Dừng playtest sau Task 6.
- Cắt khi trễ: Nội Tại hiệu ứng kích hoạt và các lõi cộng hưởng chưa làm; nếu cần cắt thêm thì cắt Task 4 phần hiệu ứng lõi phức tạp (giữ lõi chỉ số %). Lõi là Task 1, 2, 5, 6.

## Task 1: Dữ liệu (vai trò, AuraMax, Nội Tại, config) và Sát Thủ vào đội hình

**Files:**
- Sửa: `Assets/_Project/Characters/Scripts/CharacterEnums.cs` (`Assassin = 6`), `CharacterDefinition.cs` (`AuraMax`, Nội Tại), `Assets/_Project/Combat/Scripts/CombatConfig.cs` (Aura theo hàng thay `EnergyOn*`; `TicketsPerWave`, `LuckyChance`, `LuckyTickets`, `SlotCount`, `RerollCount`, `AutoPickSeconds`, tỉ lệ bậc theo wave), `BattleFormation.cs` (Sát Thủ đứng hàng giữa; mọi luật còn lại giữ)
- Tạo: `Assets/_Project/Characters/Scripts/PassiveDefinition.cs`
- Test: `Assets/_Project/Tests/AuraDataTests.cs`, `BattleFormationTests.cs` (sửa)

- [ ] **Step 1: Viết test đỏ** (~14 test): Sát Thủ đứng hàng giữa; đội 5 người xếp đúng hàng theo class (luật cũ, người thừa sang hàng gần nhất); `AuraMax` mặc định 100, validate ≥ 1; `CombatConfig` validate (Aura chính, phụ ≥ 0; `TicketsPerWave` ≥ 0; xác suất trong [0, 1]; `SlotCount` ≥ 1); Nội Tại validate (tên, mô tả hai ngôn ngữ, bonus trong khoảng); `CharacterDefinition` cũ nạp ra Nội Tại rỗng (không vỡ); `Assassin` hợp lệ; test class → hàng cũ vẫn xanh.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** theo mục 3, 4, 5. Giữ tên code `Energy`. Không đổi màn Chọn đội, `BattleTeam`.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+14; cả bộ cũ xanh).

## Task 2: Aura theo hàng trong trận

**Files:** Sửa `Assets/_Project/Combat/Scripts/BattleSession.cs`, `BattleUnit.cs`; Test `Assets/_Project/Tests/AuraBattleTests.cs` (mới), sửa `BattleSessionTests`, `BattleUnitTests`.

- [ ] **Step 1: Viết test đỏ** (~14 test): hàng Trước nhận Aura chính khi trúng đòn, phụ khi đánh thường và skill; hàng Giữa chính khi dùng skill; hàng Cuối chính khi đánh thường; không vượt `AuraMax` riêng; Ultimate cần đủ `AuraCost` và trừ đúng; bắt đầu trận ở 0 và giữ qua wave; quái không nhận Aura; không có Aura khi hạ gục; AUTO dùng Ultimate khi đủ Aura như cũ; hàng lấy theo class lúc vào trận.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** thay `_config.EnergyOn*` bằng Aura theo hàng.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+14).

## Task 3: Nội Tại (chỉ số tĩnh)

**Files:** Sửa `BattleUnit.cs` (áp bonus đầu trận), `BattleSession.cs`; Test `Assets/_Project/Tests/PassiveBattleTests.cs` (mới).

- [ ] **Step 1: Viết test đỏ** (~8 test): bonus % HP/ATK/DEF/SPD áp đúng đầu trận cho phe ta; không áp cho quái; Nội Tại rỗng không đổi gì; thứ tự lượt theo SPD đã cộng bonus; không cộng dồn hai lần.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt.** Chưa làm hiệu ứng kích hoạt (chỉ khi user chọn mức đầy đủ).
- [ ] **Step 4: Chạy test, xác nhận xanh** (+8).

## Task 4: Chọn Lõi (6 ô Đồ, phiếu, roll, AUTO)

**Lõi mẫu và luật AUTO đã có (user chốt 2026-11-30, mục 6 spec): `CoreDefinition` có `Tag` cho lõi cộng hưởng, AUTO bỏ qua `Tag` (chỉ xét lõi lẻ theo bậc và bảng hàng), có test AUTO không chọn tối ưu cộng hưởng.** **Files:** Tạo `Assets/_Project/Combat/Scripts/CoreDefinition.cs`, `CoreCatalog.cs`, `CoreSelection.cs` (trạng thái chọn: 3 thẻ, roll, chọn), `Assets/_Project/Combat/Scripts/CoreEffect.cs`; sửa `BattleUnit.cs` (6 ô, tính hiệu ứng), `BattleSession.cs` (phiếu, `AwaitingCore`), `AutoPolicy.cs` (chọn lõi tốt nhất), `CombatConfig`; `ProjectSetup` (dựng lõi mẫu, không ghi đè); Test `Assets/_Project/Tests/CoreSelectionTests.cs` (mới).

- [ ] **Step 1: Viết test đỏ** (~26 test): đầu wave nhận `TicketsPerWave` phiếu; phiếu chưa dùng cộng dồn sang wave sau; dùng phiếu ở lượt hành động của chính nhân vật, **tối đa 1 phiếu mỗi lượt**; nhân vật tốc cao có nhiều lượt cũng không lấy hơn số phiếu của mình; nhân vật chậm vẫn nhận đủ; đủ 6 ô thì ngừng; bình thường đủ 6 ô ở wave 3; may mắn (đầu wave 2, `Random` giả trúng) đủ 6 ô ở wave 2, không trúng thì không; ba lõi rút không trùng lõi đã có; roll lại đúng 1 lần (lần hai bị từ chối); chọn lõi thì chiếm 1 ô và hiệu ứng có hiệu lực **suốt trận**; bậc lõi đổi tỉ lệ theo wave (kiểm phân bố bằng `Random` giả); AUTO tự chọn sau `AutoPickSeconds` giây theo luật (bậc cao nhất, hòa theo ưu tiên hàng) và không chọn sớm hơn; chọn tay trong 3 giây thì AUTO không chọn đè; trạng thái chờ chọn chặn mọi hành động khác của trận; quái không có phiếu; kết thúc trận xoá ô.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** theo mục 6. Bước chọn là trạng thái `AwaitingCore` trước `AwaitingAction`. Bộ đếm 3 giây do view/driver cấp (session thuần, không đọc đồng hồ thật), tiêm `Random` để test.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+26).

## Task 5: 3 wave và 3 sao

**Files:** Sửa `StageDefinition.cs` (đúng 3 wave, `StarRounds`), `BattleSession.cs` (tính sao), `StageProgressService.cs` (ghi sao tốt nhất), `Assets/_Project/Core/Scripts/PlayerSave.cs` (`StageStars`), `ProjectSetup` (đủ 3 wave cho màn hiện có); Test `Assets/_Project/Tests/StageStarsTests.cs` (mới), sửa `CombatTestData`.

- [ ] **Step 1: Viết test đỏ** (~17 test): `Validate` báo lỗi khi wave ≠ 3 (chỉ màn Battle); sao 1, 2, 3 đúng các biên (đúng N vòng, N+1 vòng, một người gục); thua thì 0 sao; ghi sao chỉ khi cao hơn; lưu và nạp `StageStars` (JSON, **save cũ thiếu field ra rỗng**); **Reset Save Data xoá `StageStars`** (D-005); màn Story không có sao; bản sao tải lên Online (`ToUploadJson`) giữ `StageStars` (khoá `save`); **`ServerStateApplier.Apply` không xoá `StageStars`**; **`PruneUnowned` không xoá `StageStars`**.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** phương án A (mục 7). Server không đổi. Nếu user chọn B thì dừng và báo 🧭.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+17).

## Task 6: UI Trận

**Cần user duyệt ảnh mô phỏng (mục 9).** **Files:** Sửa `Assets/_Project/UI/Scripts/BattleActionPanel.cs`, `BattleView.cs`, `BattleResultView.cs`, `StageMapView.cs` (sao cao nhất), `BattleLayout.cs` (hàng ngang: phe ta từ phải qua trái, hàng trước ở bên phải; quái đối xứng) và hoạt cảnh đánh (lao tới mục tiêu rồi về vị trí cũ), `UiText.Combat.cs`; tạo `CoreOverlay.cs`, `GearGrid.cs`, `JudgeBar.cs`, `PassiveButton.cs`; builder scene Trận và Hub; Test `Assets/_Project/Tests/BattleUiAuraTests.cs` (mới), sửa `BattleActionPanelTests`, `BattleSceneTests`.

**Khoá Unity cần.**

- [ ] **Step 1: Xem ảnh mô phỏng đã duyệt** và `BattleActionPanel`, `BattlePausePopup` hiện có (cách chặn chạm).
- [ ] **Step 2: Viết test đỏ** (~22 test, gồm 4 test bố cục: ô hàng ngang của hai phe không chồng nhau, phe ta hàng trước ở bên phải, quái đối xứng, nhân vật về đúng vị trí cũ sau khi đánh): ba nút, nút Nội Tại không bấm được; giữ hiện mô tả, thả thì ẩn; thanh Aura hiện số, sáng khi đủ; lưới 6 ô Đồ bố cục 3 cột × 2 hàng hiện lõi đã chọn; màn Chọn Lõi phủ toàn màn và **chỉ nút AUTO còn bấm được**; hiện ba thẻ, chọn một thì đóng; nút roll hiện còn 1 lượt rồi mờ; bấm AUTO khi đang chọn tay thì bật AUTO và đếm 3 giây; AUTO đang bật thì bảng vẫn hiện và đếm rồi tự chọn; thanh giám khảo sáng theo wave; kết quả đúng số sao; bản đồ hiện sao cao nhất; chữ hai ngôn ngữ.
- [ ] **Step 3: Chạy test, xác nhận đỏ.**
- [ ] **Step 4: Cài đặt** theo bảng mục 9. Dựng lại scene bằng lệnh Rebuild; không sửa tay scene. Chụp Trận bằng `Playtest/ScreenCapture1080`.
- [ ] **Step 5: Chạy test, xác nhận xanh** (+22); thêm 2 PlayMode (chạm chọn lõi rồi đánh; thắng và thấy sao).
- [ ] **Step 6: Dừng playtest** (người thử, Editor chế độ Local): đội 5 người đứng đúng hàng, phe ta bên trái và quái bên phải; Aura tăng đúng theo hàng; Chọn Lõi (chọn tay, roll, AUTO sau 3s, hủy bằng AUTO); đủ 6 ô ở wave 3, may mắn ở wave 2; lưới 3×2; 3 wave và kết quả sao; Reset Save Data xoá sao.

## Task 7: Docs, kiểm cuối, báo cáo

- [ ] **Step 1: Chạy cả bộ EditMode + PlayMode.** Kỳ vọng so với trước Task 1: khoảng **+100 EditMode, +2 PlayMode** (ghi số thật).
- [ ] **Step 2: Sửa docs** theo mục 14 của spec; `roadmap.md` chuyển dòng Combat 2 sang Đã xong kèm link và số test.
- [ ] **Step 3: Hiệu năng** theo [performance.md](../../studio/performance.md): Trận có thanh Aura, hàng Đồ, màn Chọn Lõi (ms/khung, GC/khung); báo lên nếu vượt ngưỡng.
- [ ] **Step 4: Gửi "Báo cáo cuối kênh"** ([brief.md](../../studio/brief.md)) cho 📋 và Leader.

## Review Focus

- Hàng theo class (luật cũ) kể cả Sát Thủ; hàng không đổi khi có người gục; màn Chọn đội và `BattleTeam` không đổi.
- Aura: số theo hàng đúng; không vượt `AuraMax`; Ultimate trừ đúng; AUTO không kẹt.
- Chọn Lõi: tối đa 1 phiếu mỗi lượt; nhân vật nhanh không lấy thêm; đủ 6 ô ở wave 3 (và wave 2 khi may); roll đúng 1 lần; AUTO chọn đúng sau 3s và không chọn đè; hiệu ứng suốt trận không rò sang trận sau; không cấp phát trong `Update`.
- 3 sao: biên số vòng; chỉ ghi sao cao hơn; Reset xoá; `ServerStateApplier` không xoá sao; **server không đổi** (phương án A, chỉ khi sao không ảnh hưởng thưởng hoặc mở khoá); sao không được server bảo vệ và mất khi đổi tài khoản (đã ghi rõ).
- Dữ liệu cũ: `CharacterDefinition` và `StageDefinition` asset cũ vẫn nạp được; không sửa tay `.asset`; công cụ dựng không ghi đè lõi user đã sửa.

## Task 8: Server giữ sao (phương án B) - chỉ làm cùng 🧭 Online

**Dừng và báo 🧭 Online trước khi làm; cần user duyệt thay đổi server và deploy.** Việc cần làm (🧭 Online tinh chỉnh): thêm danh sách sao tốt nhất theo màn vào `ServerState`; `CompleteStage` nhận và trả số sao (server chỉ nhận sao client báo, giống cách nó nhận `won`; chưa chống gian lận trong trận); `ServerStateApplier.Apply/FromSave` chép sao; tăng `ProtocolVersion` (và `MinProtocolVersion` nếu chặn bản cũ); `LocalGameServer` làm giống; Reset Save Data xoá sao ở cả hai phía (D-005); test Apply, Reset, save cũ thiếu field; deploy server. Task 5 và 6 không dùng `PlayerSave.StageStars` nữa: đọc sao từ trạng thái server đã áp vào save (`ClearedStages` đã đi đường này).
