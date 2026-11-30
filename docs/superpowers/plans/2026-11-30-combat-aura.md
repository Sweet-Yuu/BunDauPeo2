# Combat 2 (Aura, Nội Tại, Lên Đồ, 3 sao): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 Leader chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Các bước dùng cú pháp checkbox (`- [ ]`) để theo dõi; tick khi xong.

**Goal:** Aura riêng theo vai trò, Nội Tại xem được, Lên Đồ mỗi lượt, mỗi màn 3 wave và 3 sao, thêm vai trò Sát Thủ; giữ nguyên lượt theo tốc độ, công thức sát thương, AUTO, thể lực.

**Architecture:** Mở rộng `CharacterDefinition` (AuraMax, Nội Tại), `CombatConfig` (bảng Aura theo vai trò), `BattleSession` (nhận Aura theo vai trò, bước Lên Đồ đầu lượt, tính sao), `StageDefinition` (đúng 3 wave, `StarRounds`), `PlayerSave.StageStars` (phương án A của spec: máy giữ, server không đổi). UI Trận thêm nút Nội Tại, thanh Aura, bảng Lên Đồ, thanh giám khảo, ba sao.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI (hình có sẵn), Test Framework (EditMode, PlayMode), CLI `unity`.

**Spec:** [2026-11-30-combat-aura-design.md](../specs/2026-11-30-combat-aura-design.md) (bản nháp, **chờ user duyệt**). "Mục N" là mục của spec.

## Trước khi bắt đầu

1. **User duyệt spec** và chốt các `TODO(user)` ở mục 10 (số cân bằng, mức Nội Tại, nội dung Lên Đồ, điều kiện sao, nơi lưu sao, hàng của Sát Thủ). **Chưa duyệt thì không bắt đầu Task 1.** Task 4 (Lên Đồ) cần thêm danh sách Đồ mẫu từ user.
2. **User duyệt ảnh mô phỏng** UI Trận (mục 8) trước Task 6.
3. Cần **khoá Unity** từ 👑 CEO (chạy test, dựng lại scene).
4. Phương án B (lưu sao ở server) cần user đồng ý riêng vì đổi luật server; kế hoạch này làm phương án A. Nếu user chọn B, thêm một task đổi `ServerState`/`Rules`/`GameData`/`ServerModule` và deploy.
5. Không làm đổi tên/dữ liệu quái và màn theo cốt truyện comedy ở đây (chờ user chốt cốt truyện từng chapter).

## Global Constraints

- Không sửa/xoá tay `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`. **Không sửa tay `.unity` hay `.asset`**: scene chỉ đổi bằng builder rồi lệnh Rebuild; asset dữ liệu chỉ đổi bằng `ProjectSetup` (chỉ tạo khi chưa có, **không ghi đè** phần user đã sửa).
- **Git: không commit, không push** (chỉ 📋 Thư ký). Không có bước commit trong kế hoạch.
- **D-005:** `PlayerSave.StageStars` có giá trị game mới đúng (rỗng); service không giữ bản sao, đọc `_save` mỗi lần.
- Enum giá trị lưu: chỉ thêm cuối (`CharacterClass.Assassin = 6`).
- Mọi chữ người chơi thấy qua `UiText` (hai ngôn ngữ). Lời Đồ, Nội Tại nằm trong asset hai ngôn ngữ.
- UI chỉ dùng hình có sẵn của Unity; object tên `<Tên>_PH_<rộng>x<cao>`. `Update` của view không cấp phát (L-044).
- Chạy test: `unity test . --mode EditMode --output <file>`. Tìm bài học trước khi sửa: `Grep "#script" docs/lessons/lesson.md -A 4`, `#ui`, `#save`.

## Chia phiên 🔨

- **Phiên 1: Task 1–3** (dữ liệu, Aura, Nội Tại; không UI). Task 3 độc lập Task 2 sau Task 1, có thể song song.
- **Phiên 2: Task 4–5** (Lên Đồ, 3 wave và 3 sao). Hai task chạm file khác nhau (`BattleSession` bước đầu lượt so với `StageDefinition`/`StageProgressService`/`PlayerSave`), có thể song song.
- **Phiên 3: Task 6–7** (UI, docs, kiểm cuối). Dừng playtest sau Task 6.
- Cắt khi trễ: Task 4 (Lên Đồ) và phần Nội Tại hiệu ứng kích hoạt đều là phần thêm; lõi là Task 1, 2, 5, 6.

## Task 1: Dữ liệu (vai trò, AuraMax, Nội Tại, bảng Aura)

**Files:**
- Sửa: `Assets/_Project/Characters/Scripts/CharacterEnums.cs` (`Assassin = 6`), `CharacterDefinition.cs` (`AuraMax`, Nội Tại), `Assets/_Project/Combat/Scripts/CombatConfig.cs` (bảng Aura theo vai trò thay `EnergyOn*`), `BattleFormation.cs` (Sát Thủ → Mid)
- Tạo: `Assets/_Project/Characters/Scripts/PassiveDefinition.cs` (struct/serializable: tên, mô tả hai ngôn ngữ, bonus % HP/ATK/DEF/SPD)
- Test: `Assets/_Project/Tests/AuraDataTests.cs` (mới); sửa test cũ tham chiếu `EnergyOn*`

- [ ] **Step 1: Viết test đỏ** (~14 test): `Assassin` đứng Mid; `AuraMax` mặc định 100 và validate ≥ 1; bảng Aura đủ sáu vai trò và validate số ≥ 0; thiếu vai trò thì lỗi bắt đầu bằng tên field; Nội Tại validate (tên, mô tả hai ngôn ngữ không trống, bonus trong khoảng); `CharacterDefinition` cũ nạp ra Nội Tại rỗng (không vỡ); `Pick` đúng ngôn ngữ.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** theo mục 3, 4, 7 của spec. Giữ tên code `Energy`; `CombatConfig` thêm Header "Aura" với bảng (một dòng mỗi vai trò: Basic, Skill, OnHit, OnKill) và hàm `AuraGain(role, event)`.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+14; cả bộ cũ xanh, test cũ về `EnergyOn*` đã sửa).

## Task 2: Aura theo vai trò trong trận

**Files:** Sửa `Assets/_Project/Combat/Scripts/BattleSession.cs`, `BattleUnit.cs`; Test `Assets/_Project/Tests/AuraBattleTests.cs` (mới), sửa `BattleSessionTests`, `BattleUnitTests`.

- [ ] **Step 1: Viết test đỏ** (~14 test): từng vai trò nhận Aura đúng ở đánh thường, skill, bị đánh, hạ gục (theo bảng); tối đa theo `AuraMax` của từng nhân vật, không vượt; Ultimate cần đủ `AuraCost` và trừ đúng; bắt đầu trận ở 0 và giữ qua wave; quái không nhận Aura; Hạ gục chỉ cho Sát Thủ ra đòn cuối; AUTO dùng Ultimate khi đủ Aura như cũ.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** thay `_config.EnergyOn*` bằng `AuraGain(role, event)`; `BattleUnit` giữ `AuraMax` riêng; sự kiện hạ gục báo cho `BattleSession`.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+14).

## Task 3: Nội Tại (chỉ số tĩnh, nút xem)

**Files:** Sửa `BattleUnit.cs` (áp bonus đầu trận), `BattleSession.cs`; Test `Assets/_Project/Tests/PassiveBattleTests.cs` (mới).

- [ ] **Step 1: Viết test đỏ** (~8 test): bonus % HP/ATK/DEF/SPD áp đúng đầu trận cho phe ta; không áp cho quái; Nội Tại rỗng không đổi gì; thứ tự lượt theo SPD đã cộng bonus; hai lần áp không cộng dồn.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt.** Chưa làm hiệu ứng kích hoạt (chỉ làm nếu user chọn mức đầy đủ).
- [ ] **Step 4: Chạy test, xác nhận xanh** (+8).

## Task 4: Lên Đồ

**Cần danh sách Đồ mẫu của user** (spec mục 5, 10). **Files:** Tạo `Assets/_Project/Combat/Scripts/GearDefinition.cs`; sửa `CharacterDefinition.cs` (kho Đồ), `BattleSession.cs` (bước đầu lượt), `AutoPolicy.cs`; `ProjectSetup` (dựng Đồ mẫu, không ghi đè); Test `Assets/_Project/Tests/GearBattleTests.cs` (mới).

- [ ] **Step 1: Viết test đỏ** (~16 test): đầu lượt phe ta có ba thẻ rút từ kho của nhân vật; chọn một thẻ thì hiệu ứng áp **chỉ lượt này** rồi mất; bỏ qua không có hiệu ứng; thiếu Đồ thì rút ít hơn ba; mỗi hiệu ứng mẫu đúng (+% sát thương, nhắm hàng sau, +Aura, xuyên thủ, hồi đội); quái không Lên Đồ; AUTO chọn theo luật; trận không kẹt khi người chơi chưa chọn (có trạng thái chờ rõ ràng); tạm dừng khi đang chọn; rút ngẫu nhiên có thể tiêm `Random` giả để test.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** theo mục 5. Bước Lên Đồ là một trạng thái của lượt (`AwaitingGear`) trước `AwaitingAction`.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+16).

## Task 5: 3 wave và 3 sao

**Files:** Sửa `StageDefinition.cs` (đúng 3 wave, `StarRounds`), `BattleSession.cs` (tính sao: thắng, không ai gục, số vòng), `StageProgressService.cs` (ghi sao tốt nhất), `Assets/_Project/Core/Scripts/PlayerSave.cs` (`StageStars`), `ProjectSetup` (đủ 3 wave cho màn hiện có); Test `Assets/_Project/Tests/StageStarsTests.cs` (mới), sửa `CombatTestData`.

- [ ] **Step 1: Viết test đỏ** (~14 test): `Validate` báo lỗi khi wave ≠ 3 (chỉ màn Battle); tính sao 1, 2, 3 đúng các biên (đúng N vòng, N+1 vòng, một người gục); thua thì 0 sao; ghi sao chỉ khi cao hơn lần trước; lưu và nạp `StageStars` (JSON, save cũ không có field ra rỗng); Reset xoá; màn Story không có sao; bản sao tải lên Online giữ `StageStars` (khoá `save`).
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** phương án A (mục 6 của spec). Server không đổi. Nếu user chọn B thì dừng và báo 🧭.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+14).

## Task 6: UI Trận

**Cần user duyệt ảnh mô phỏng (mục 8).** **Files:** Sửa `Assets/_Project/UI/Scripts/BattleActionPanel.cs`, `BattleView.cs`, `BattleResultView.cs`, `StageMapView.cs` (sao cao nhất), `UiText.Combat.cs`; tạo `GearPanel.cs`, `JudgeBar.cs`, `PassiveButton.cs` (nếu cần); builder scene Trận và Hub; Test `Assets/_Project/Tests/BattleUiAuraTests.cs` (mới), sửa `BattleActionPanelTests`, `BattleSceneTests`.

**Khoá Unity cần.**

- [ ] **Step 1: Xem ảnh mô phỏng đã duyệt** và `BattleActionPanel` hiện có để biết cách dựng nút.
- [ ] **Step 2: Viết test đỏ** (~12 test): ba nút và nút Nội Tại không bấm được; giữ nút Nội Tại hiện mô tả, thả thì ẩn; thanh Aura hiện số và sáng khi đủ Ultimate; bảng Lên Đồ hiện đầu lượt phe ta với ba thẻ và nút Bỏ qua, ẩn khi AUTO; thanh giám khảo sáng theo wave; màn kết quả hiện đúng số sao; bản đồ hiện sao cao nhất; chữ hai ngôn ngữ.
- [ ] **Step 3: Chạy test, xác nhận đỏ.**
- [ ] **Step 4: Cài đặt** theo bảng mục 8. Dựng lại scene bằng lệnh Rebuild; không sửa tay scene. Chụp Trận bằng `Playtest/ScreenCapture1080`.
- [ ] **Step 5: Chạy test, xác nhận xanh** (+12); thêm 2 PlayMode (chạm qua Lên Đồ rồi đánh; thắng và thấy sao).
- [ ] **Step 6: Dừng playtest** (người thử, Editor chế độ Local): lượt đầu có Lên Đồ, Aura tăng đúng vai trò, Ultimate khi đủ, 3 wave, kết quả sao, Reset Save Data xoá sao.

## Task 7: Docs, kiểm cuối, báo cáo

- [ ] **Step 1: Chạy cả bộ EditMode + PlayMode.** Kỳ vọng so với trước Task 1: khoảng **+78 EditMode, +2 PlayMode** (ghi số thật).
- [ ] **Step 2: Sửa docs** theo mục 13 của spec; `roadmap.md` chuyển dòng sang Đã xong kèm link và số test.
- [ ] **Step 3: Hiệu năng** theo [performance.md](../../studio/performance.md): Trận có thanh Aura và bảng Lên Đồ (ms/khung, GC/khung); báo lên nếu vượt ngưỡng.
- [ ] **Step 4: Gửi "Báo cáo cuối kênh"** ([brief.md](../../studio/brief.md)) cho 📋 và Leader.

## Review Focus

- Aura: số theo vai trò đúng bảng; không vượt `AuraMax`; Ultimate trừ đúng; AUTO không kẹt.
- Lên Đồ: hiệu ứng chỉ một lượt, không rò sang lượt sau; tạm dừng và bỏ cuộc khi đang chọn không hỏng trận; không cấp phát trong `Update`.
- 3 sao: biên số vòng; chỉ ghi sao cao hơn; Reset xoá; **server không đổi** (phương án A).
- Dữ liệu cũ: `CharacterDefinition` và `StageDefinition` asset cũ vẫn nạp được, không sửa tay `.asset`.
