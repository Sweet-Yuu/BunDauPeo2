# Combat 2 (Aura theo hàng, Nội Tại, Chọn Lõi, 3 sao): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 Leader chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Các bước dùng cú pháp checkbox (`- [ ]`) để theo dõi; tick khi xong.

**Goal:** Aura tăng theo hàng đứng, Nội Tại xem được, Chọn Lõi (6 ô Đồ, 1 trong 3 lõi, roll 1 lần, phiếu chặn nhịp), đội hình tối đa 5 (phe ta bên trái, quái bên phải; màn Chọn đội giữ nguyên, class quyết định hàng), mỗi màn 3 wave và 3 sao, thêm vai trò Sát Thủ; giữ nguyên lượt theo tốc độ, công thức sát thương, AUTO, thể lực.

**Architecture:** Mở rộng `CharacterDefinition` (AuraMax, Nội Tại), `CombatConfig` (Aura theo hàng, phiếu, bậc lõi, giây AUTO), `BattleFormation` (thêm Sát Thủ vào hàng giữa), `BattleSession` (Aura theo hàng, phiếu và Chọn Lõi, tính sao), `CoreDefinition`/`CoreCatalog` (dữ liệu lõi), `StageDefinition` (đúng 3 wave, `StarRounds`), sao lưu ở **server** (phương án B, user giao 🎨 chọn 2026-12-01; xem Task 8). UI: nút Nội Tại, thanh Aura, lưới 6 ô Đồ bố cục 3×2, màn Chọn Lõi, thanh giám khảo, ba sao.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI (hình có sẵn + PNG tạm), Unity Localization 1.5.14 (String Table), DOTween qua `UiTween`, Test Framework (EditMode, PlayMode), CLI `unity`.

**Spec:** [2026-11-30-combat-aura-design.md](../specs/2026-11-30-combat-aura-design.md) (**user duyệt bản viết và đổi server 2026-12-01**; ảnh mô phỏng hàng ngang đã duyệt 2026-12-01; Task 8 cần 🧭 Online). "Mục N" là mục của spec. **Soát lại sau D-022 ngày 2026-12-17** (🎨, luật chơi không đổi): xem mục cuối "Sửa sau D-022".

## Trước khi bắt đầu

1. **User đã duyệt spec và chốt mục 11 (2026-12-01).** Lõi mẫu (mục 6) và Nội Tại là dữ liệu tạm để thử, thiết kế thật hỏi sau.
2. **Ảnh mô phỏng UI Trận (mục 9):** user duyệt 2026-12-01 trong chat nhưng **không có file nào trong repo** (kiểm mọi nhánh 2026-12-17). Trước Task 6, 🎨 vẽ lại thành `docs/superpowers/specs/2026-11-30-combat-aura-mockup.html` + `.png` đúng bố cục đã duyệt (bảng mục 9, hàng ngang), màu lấy từ `UiPalette` hiện tại; **user duyệt lại** rồi 🔨 mới dựng. Chỉ chặn Task 6.
3. Cần **khoá Unity** từ 👑 CEO (chạy test, dựng lại scene).
4. **User chốt phương án B (2026-12-01): server giữ sao.** Làm ở Task 8 (phiên riêng "Combat 2-S") **trước Task 5 và 6**, cùng 🧭 Online. Task 5 chỉ tính sao ở client và truyền vào `CompleteStageAsync`; Task 5, 6 đọc sao từ `PlayerSave.StageStars` (bản chép server, như `ClearedStages`).
4a. **Nhánh:** làm thẳng trên `user/temp` (checkout chung, D-022 và [streams/combat-2.md](../../studio/streams/combat-2.md)); không tách nhánh. 🧭 Online đã đọc phần server (2026-12-01); 🎨 kiểm lại trên `user/temp` 2026-12-17 (Task 8).
5. Không đổi tên/dữ liệu quái và màn theo cốt truyện comedy ở đây (chờ user chốt cốt truyện từng chapter).

## Global Constraints

- Không sửa/xoá tay `.meta`; không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`. **Không sửa tay `.unity` hay `.asset`**: scene chỉ đổi bằng builder rồi lệnh Rebuild; asset dữ liệu (lõi, Nội Tại) chỉ đổi bằng `ProjectSetup` và **chỉ tạo khi chưa có, không ghi đè** phần user đã sửa trong Inspector.
- **Git: không commit, không push** (chỉ 📋 Thư ký). Không có bước commit trong kế hoạch.
- **D-005:** `PlayerSave.StageStars` là bản chép của `ServerState.StageStars` (như `ClearedStages`); giá trị game mới rỗng; Reset Save Data xoá được (`ResetState` → `NewGame`); service không giữ bản sao, đọc `_save` mỗi lần. Thứ tự `BattleTeam` là vị trí, không thêm field.
- Enum giá trị lưu: chỉ thêm cuối (`CharacterClass.Assassin = 6`).
- **Chữ (D-022, [code-style](../../guides/code-style.md) mục "Chữ hiển thị"):** mọi chữ người chơi thấy nằm trong String Table, không viết chữ vào code hay vào SO. Bảng `UI` key `combat.*`; tên/mô tả trong bảng `Names` theo `<tên file asset>.<field>`: lõi `<file>.name` + `<file>.desc`, Nội Tại nằm trong asset nhân vật nên `<file nhân vật>.passive` + `.passive_desc`; thêm các field này vào `LocalizationTablesTests.NamedTypes`. Đọc qua `UiText.Get/Format` hoặc `GameText.Name(asset, field)`; nhãn builder dùng `NewLabel`/`AddLabel`, chữ view ghi lúc chạy dùng `NewText(..., UiText.Get(key))`. Tên enum ra màn hình (bậc lõi, class) đi qua hàm `CombatViewText` có `switch` ném `ArgumentOutOfRangeException` (L-083). Test kiểm key tồn tại bằng `StartsWith("#")` là sai (L-083). SO dựng trong test dùng `TestData.Label`.
- **Không hard code (D-022):** số cân bằng ở `CombatConfig`/`StageDefinition`; màu ở `UiPalette.Current.Battle.*` (thêm ô mới, không `new Color` trong `UI/Scripts`); thời gian, khoảng cách, easing hiệu ứng ở `UiTuning.Battle` (trường thời gian có `[Min(0.01f)]`), chạy bằng `UiTween`, không vòng hiệu ứng viết tay (`UiScripts_HaveNoColorLiterals`, `UiScripts_HaveNoHandWrittenAnimation`, `HardcodedTextTests` phải xanh).
- UI dùng hình có sẵn của Unity hoặc PNG tạm (user cho phép 2026-12-09); object tên `<Tên>_PH_<rộng>x<cao>`. UI không dựng bằng code lúc chạy. `Update` của view không cấp phát (L-044).
- Chạy test: `unity test . --mode EditMode --output <file>`. Tìm bài học trước khi sửa: `Grep "#script" docs/lessons/lesson.md -A 4`, `#ui`, `#save`; nhất là L-069 (ProjectSetup chỉ tạo asset thiếu), L-079 (builder idempotent), L-082 (chụp không ở Device Simulator), L-083.

## Chia phiên 🔨

- **Phiên S "Combat 2-S": Task 8** (server giữ sao; Opus high; đụng server và lưu nên review xhigh). **Chạy trước.** Task 1–4 (Aura, Nội Tại, Chọn Lõi, không đụng server) chạy song song được.
- **Phiên 1: Task 1–3** (dữ liệu, Aura theo hàng, Nội Tại; không UI). Task 2 và 3 độc lập sau Task 1, có thể song song.
- **Phiên 2: Task 4–5** (Chọn Lõi, 3 wave và 3 sao). Hai task chạm file khác nhau, có thể song song.
- **Phiên 3: Task 6–7** (UI Trận, docs và kiểm cuối). Chờ user duyệt lại ảnh mô phỏng (mục "Trước khi bắt đầu" 2). Dừng playtest sau Task 6.
- Cắt khi trễ: Nội Tại hiệu ứng kích hoạt và các lõi cộng hưởng chưa làm; nếu cần cắt thêm thì cắt Task 4 phần hiệu ứng lõi phức tạp (giữ lõi chỉ số %). Lõi là Task 1, 2, 5, 6.

## Task 1: Dữ liệu (vai trò, AuraMax, Nội Tại, config) và Sát Thủ vào đội hình

**Files:**
- Sửa: `Assets/_Project/Characters/Scripts/CharacterEnums.cs` (`Assassin = 6`), `CharacterDefinition.cs` (`AuraMax`, Nội Tại), `Assets/_Project/Combat/Scripts/CombatConfig.cs` (thêm Aura theo hàng; `_energyOnBasic/_energyOnSkill/_energyOnHit` và `_maxEnergy` chung **giữ tới Task 2** rồi mới bỏ cùng mọi chỗ dùng, để bộ test cũ vẫn biên dịch; `TicketsPerWave`, `LuckyChance`, `LuckyTickets`, `SlotCount`, `RerollCount`, `AutoPickSeconds`, tỉ lệ bậc theo wave), `BattleFormation.cs` (Sát Thủ đứng hàng giữa ở `switch` dòng ~43; mọi luật còn lại giữ). *Sửa 2026-12-17:* `CombatViewText.cs` (`ClassName` thêm `combat.class_assassin`), `UiPalette.cs` (`BattlePalette.ClassAssassin`) và `BattleUnitView.cs` (`switch` màu class): hai `switch` này ném lỗi với class lạ (L-083), thiếu là đỏ khi gặp Sát Thủ. Bảng `UI` thêm `combat.class_assassin`; bảng `Names` thêm `<file>.passive` + `.passive_desc` cho 6 nhân vật (chữ tạm hai tiếng, script Editor như kế hoạch Localization), `LocalizationTablesTests.NamedTypes` thêm hai field cho `CharacterDefinition`.
- Tạo: `Assets/_Project/Characters/Scripts/PassiveDefinition.cs` (`[Serializable]` lồng trong `CharacterDefinition`, chỉ chứa bonus %; **không có ô chữ**, tên/mô tả ở bảng `Names`)
- Test: `Assets/_Project/Tests/AuraDataTests.cs`, `BattleFormationTests.cs`, `CombatViewTextTests` (sửa)

- [x] **Step 1: Viết test đỏ** (~15 test): Sát Thủ đứng hàng giữa; đội 5 người xếp đúng hàng theo class (luật cũ, người thừa sang hàng gần nhất); `AuraMax` mặc định 100, validate ≥ 1; `CombatConfig` validate (Aura chính, phụ ≥ 0; `TicketsPerWave` ≥ 0; xác suất trong [0, 1]; `SlotCount` ≥ 1); Nội Tại validate (bonus trong khoảng); bảng `Names` có `.passive`/`.passive_desc` cả vi và en (qua `LocalizationTablesTests`, không đếm thêm); `CharacterDefinition` cũ nạp ra Nội Tại rỗng (không vỡ); `Assassin` hợp lệ; **tên class và màu class của Sát Thủ có key/ô thật** (`StartsWith("#")` sai, L-083); test class → hàng cũ vẫn xanh.
- [x] **Step 2: Chạy test, xác nhận đỏ.**
- [x] **Step 3: Cài đặt** theo mục 3, 4, 5. Giữ tên code `Energy`. Không đổi màn Chọn đội, `BattleTeam`. `CombatConfig.asset` chỉ tạo khi thiếu: field mới lấy giá trị khởi điểm từ initializer khi nạp, không sửa tay `.asset`.
- [x] **Step 4: Chạy test, xác nhận xanh** (+15; cả bộ cũ xanh). *Làm 2026-12-17: +15 (12 `AuraDataTests`, 2 `BattleFormationTests`, 1 `CombatViewTextTests`).*

## Task 2: Aura theo hàng trong trận

**Files:** Sửa `Assets/_Project/Combat/Scripts/BattleSession.cs` (3 chỗ `AddEnergy(_config.EnergyOn*, _config.MaxEnergy)` dòng ~113, 117, 198), `BattleUnit.cs`; *sửa 2026-12-17:* `UI/Scripts/BattleActionPanel.cs` (`UltimateFill(..., Config.MaxEnergy)` dòng ~133) và `BattleView.cs` (popup tạm dừng nhận `MaxEnergy`, dòng ~167) chuyển sang `AuraMax` của từng nhân vật; bỏ `_maxEnergy`, `_energyOn*` khỏi `CombatConfig` (Task 1 giữ lại); Test `Assets/_Project/Tests/AuraBattleTests.cs` (mới), sửa `BattleSessionTests`, `BattleUnitTests`, `BattleSkillTests`, `CombatConfigTests` (bỏ ca `MaxEnergy`/`EnergyOn*`).

- [x] **Step 1: Viết test đỏ** (~14 test): hàng Trước nhận Aura chính khi trúng đòn, phụ khi đánh thường và skill; hàng Giữa chính khi dùng skill; hàng Cuối chính khi đánh thường; không vượt `AuraMax` riêng; Ultimate cần đủ `AuraCost` và trừ đúng; bắt đầu trận ở 0 và giữ qua wave; quái không nhận Aura; không có Aura khi hạ gục; AUTO dùng Ultimate khi đủ Aura như cũ; hàng lấy theo class lúc vào trận.
- [x] **Step 2: Chạy test, xác nhận đỏ.**
- [x] **Step 3: Cài đặt** thay `_config.EnergyOn*` bằng Aura theo hàng.
- [x] **Step 4: Chạy test, xác nhận xanh** (+14). *Làm 2026-12-17: +16 `AuraBattleTests` −2 `CombatConfigTests` (ca `MaxEnergy`/`EnergyOn*`) = +14; sửa thêm `BattleSceneTests` (chữ ký `BattlePausePopup.Open`), `AutoPolicyTests`, `CombatServiceTests` (config lỗi dùng `_maxRounds`).*

## Task 3: Nội Tại (chỉ số tĩnh)

**Files:** Sửa `BattleUnit.cs` (áp bonus đầu trận), `BattleSession.cs`; Test `Assets/_Project/Tests/PassiveBattleTests.cs` (mới).

- [x] **Step 1: Viết test đỏ** (~8 test): bonus % HP/ATK/DEF/SPD áp đúng đầu trận cho phe ta; không áp cho quái; Nội Tại rỗng không đổi gì; thứ tự lượt theo SPD đã cộng bonus; không cộng dồn hai lần.
- [x] **Step 2: Chạy test, xác nhận đỏ.**
- [x] **Step 3: Cài đặt.** Chưa làm hiệu ứng kích hoạt (chỉ khi user chọn mức đầy đủ).
- [x] **Step 4: Chạy test, xác nhận xanh** (+8). *Làm 2026-12-17: Nội Tại cộng trong `BattleUnit.ForAlly` (sau sao, một lần).*

## Task 4: Chọn Lõi (6 ô Đồ, phiếu, roll, AUTO)

**Lõi mẫu và luật AUTO đã có (user chốt 2026-11-30, mục 6 spec): `CoreDefinition` có `Tag` cho lõi cộng hưởng, AUTO bỏ qua `Tag` (chỉ xét lõi lẻ theo bậc và bảng hàng), có test AUTO không chọn tối ưu cộng hưởng.** **Files:** Tạo `Assets/_Project/Combat/Scripts/CoreDefinition.cs`, `CoreCatalog.cs`, `CoreSelection.cs` (trạng thái chọn: 3 thẻ, roll, chọn), `Assets/_Project/Combat/Scripts/CoreEffect.cs`; sửa `BattleUnit.cs` (6 ô, tính hiệu ứng), `BattleSession.cs` (phiếu, trạng thái chờ chọn lõi), `Combat/Scripts/BattleTypes.cs` (*sửa 2026-12-17:* `BattleState` thật là `PlayerTurn, EnemyTurn, Won, Lost`, không có `AwaitingAction`; thêm `ChoosingCore` ở cuối enum, enum không lưu save), `AutoPolicy.cs` (thêm `ChooseCore` cạnh `Choose`), `CombatConfig`; `CombatViewText.cs` (tên bậc lõi `combat.core_tier_common|rare|mythic`, `switch` ném lỗi, L-083); `ProjectSetup` (dựng lõi mẫu qua `GetOrCreateAsset`, không ghi đè; thêm dòng `Names` `<file>.name` + `.desc` hai tiếng cho 11 lõi, chỉ khi chưa có); `LocalizationTablesTests.NamedTypes` thêm `CoreDefinition` {`name`, `desc`}; Test `Assets/_Project/Tests/CoreSelectionTests.cs` (mới).

- [ ] **Step 1: Viết test đỏ** (~26 test): đầu wave nhận `TicketsPerWave` phiếu; phiếu chưa dùng cộng dồn sang wave sau; dùng phiếu ở lượt hành động của chính nhân vật, **tối đa 1 phiếu mỗi lượt**; nhân vật tốc cao có nhiều lượt cũng không lấy hơn số phiếu của mình; nhân vật chậm vẫn nhận đủ; đủ 6 ô thì ngừng; bình thường đủ 6 ô ở wave 3; may mắn (đầu wave 2, `Random` giả trúng) đủ 6 ô ở wave 2, không trúng thì không; ba lõi rút không trùng lõi đã có; roll lại đúng 1 lần (lần hai bị từ chối); chọn lõi thì chiếm 1 ô và hiệu ứng có hiệu lực **suốt trận**; bậc lõi đổi tỉ lệ theo wave (kiểm phân bố bằng `Random` giả); AUTO tự chọn sau `AutoPickSeconds` giây theo luật (bậc cao nhất, hòa theo ưu tiên hàng) và không chọn sớm hơn; chọn tay trong 3 giây thì AUTO không chọn đè; trạng thái chờ chọn chặn mọi hành động khác của trận; quái không có phiếu; kết thúc trận xoá ô; *thêm 2026-12-17:* tên bậc lõi có key thật cho cả ba bậc; chạy `ProjectSetup` hai lần không ghi đè lõi đã sửa.
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** theo mục 6. Bước chọn là `BattleState.ChoosingCore`, chen trước `PlayerTurn` của nhân vật có phiếu (mọi hành động khác trả `NotYourTurn`/`Unavailable`). Bộ đếm 3 giây do view/driver cấp (session thuần, không đọc đồng hồ thật), tiêm `System.Random` để test (L-018).
- [ ] **Step 4: Chạy test, xác nhận xanh** (+28).

## Task 5: 3 wave và 3 sao

**Files:** Sửa `StageDefinition.cs` (đúng 3 wave, `StarRounds`), `BattleSession.cs` (tính sao từ `Round` có sẵn), `StageProgressService.cs` (truyền sao tính từ `BattleSession` vào `CompleteStageAsync`, *nay ở ~dòng 152*), `ProjectSetup` (`StageTable` đủ 3 wave cho mọi màn Battle **và** bước migrate chạy một lần, xem dưới); Test `Assets/_Project/Tests/StageStarsTests.cs` (mới), sửa `CombatTestData`.

*Sửa 2026-12-17 (L-069):* 16/20 màn Battle hiện có 1–2 wave, mà `GetOrCreateAsset` chỉ tạo asset thiếu, nên sửa `StageTable` không đổi asset đã có; khi `Validate` đòi đúng 3 wave, các màn này bị `Invalid` và `CompleteStage` trả `StageCompleteStatus.Invalid` (thắng không nhận thưởng). Thêm **bước migrate** trong `ProjectSetup`: màn Battle ít hơn 3 wave thì **chỉ thêm wave thiếu vào cuối** theo `StageTable` (wave có sẵn không đổi, chạy lần hai không đổi gì), dùng `SerializedObject` như các bước khác, không sửa tay `.asset`. Quái của wave thêm: lặp lại wave cuối của màn đó (user chốt 2026-12-17, dữ liệu tạm đến khi dựng màn theo cốt truyện). `StarRounds` từng màn (0 = dùng `CombatConfig.DefaultStarRounds`, khởi điểm 15, user chốt 2026-12-17, dữ liệu tạm; `MaxRounds` là 60). Sau migrate chạy tay `BalanceSimulationTests` (Explicit) và báo bảng mới cho Leader, không phải cổng.

- [ ] **Step 1: Viết test đỏ** (~20 test): `Validate` báo lỗi khi wave ≠ 3 (chỉ màn Battle); `StarRounds` 0 dùng `CombatConfig.DefaultStarRounds`, khác 0 dùng số của màn; migrate thêm đúng wave thiếu và giữ wave cũ; chạy migrate lần hai không đổi asset; sao 1, 2, 3 đúng các biên (đúng N vòng, N+1 vòng, một người gục); thua thì `BattleSession` báo 0 sao (`StageProgressService` không gọi server khi thua, trả `NotWon` như hiện nay); `StageProgressService` truyền đúng số sao (≥1) vào `CompleteStageAsync` khi thắng; màn Story không có sao; hiển thị sao cao nhất = max(sao đã ghi, đã qua ? 1 : 0). (Luật "chỉ ghi khi cao hơn", lưu/nạp, Reset, `Apply`, `ToUploadJson`, `PruneUnowned` kiểm ở Task 8.)
- [ ] **Step 2: Chạy test, xác nhận đỏ.**
- [ ] **Step 3: Cài đặt** phần client của phương án B (mục 7): tính sao, truyền sao. Cần Task 8 xong.
- [ ] **Step 4: Chạy test, xác nhận xanh** (+20).

## Task 6: UI Trận

**Ảnh mô phỏng (mục 9) đã được user duyệt 2026-12-01; bản file vẽ lại phải được user duyệt lại trước task này** (mục "Trước khi bắt đầu" 2). **Files:** Sửa `Assets/_Project/UI/Scripts/BattleActionPanel.cs`, `BattleView.cs`, `BattleResultView.cs`, `StageMapView.cs` (sao cao nhất), `BattleLayout.cs` (nay là lưới 3 cột × 3 hàng theo `SlotIndex`, đổi thành hàng ngang: phe ta từ phải qua trái, hàng trước ở bên phải; quái đối xứng; số bố cục giữ trong `BattleLayout`/`UiTuning.Layout`, không rải trong view) và hoạt cảnh đánh (lao tới mục tiêu rồi về vị trí cũ, thay cú nhích `UiTuning.Battle.StrikeDistance`, chạy bằng `UiTween`); *sửa 2026-12-17:* `UiText.Combat.cs` **đã bị xoá** ở D-022, chữ mới vào bảng `UI` (`combat.aura`, `combat.passive`, `combat.core_pick`, `combat.reroll`, `combat.reroll_left`, `combat.auto_pick_in` có `{0}`, `combat.judge_wave`, `combat.stars`; key cuối do 🔨 đặt theo ảnh) và hàm chữ ở `CombatViewText.cs`; `UiPalette.cs` (`BattlePalette`: thanh Aura thường/đủ, ô Đồ trống/đầy, màu ba bậc lõi, giám khảo sáng/mờ, sao sáng/mờ, nền phủ Chọn Lõi); `UiTuning.cs` (`BattleTuning`: thời gian lao tới/về, khoảng dừng trước mục tiêu, hiện/ẩn màn Chọn Lõi, lật thẻ, sao bật, thanh Aura chạy; trường thời gian `[Min(0.01f)]`); tạo `CoreOverlay.cs`, `GearGrid.cs`, `JudgeBar.cs`, `PassiveButton.cs`; builder `Editor/BattleSceneBuilder.cs` (Trận) và `Editor/StageSelectSceneBuilder.cs` (bản đồ có `StageMapView`; *không có "builder Hub"*), sửa idempotent trên scene có sẵn (L-079), nhãn cố định dùng `NewLabel`/`AddLabel`; Test `Assets/_Project/Tests/BattleUiAuraTests.cs` (mới), sửa `BattleActionPanelTests`, `BattleSceneTests`, `UiTuningTests` (ô mới).

**Khoá Unity cần.**

- [ ] **Step 1: Xem ảnh mô phỏng đã duyệt lại** (`2026-11-30-combat-aura-mockup.png`) và `BattleActionPanel`, `BattlePausePopup` hiện có (cách chặn chạm).
- [ ] **Step 2: Viết test đỏ** (~24 test; *+2 so với bản 30/11:* mọi key `combat.*` mới có ở cả vi và en (một method lặp, L-012, L-083), ô `UiTuning.Battle` mới có giá trị dương; gồm 4 test bố cục: ô hàng ngang của hai phe không chồng nhau, phe ta hàng trước ở bên phải, quái đối xứng, nhân vật về đúng vị trí cũ sau khi đánh): ba nút, nút Nội Tại không bấm được; giữ hiện mô tả, thả thì ẩn; thanh Aura hiện số, sáng khi đủ; lưới 6 ô Đồ bố cục 3 cột × 2 hàng hiện lõi đã chọn; màn Chọn Lõi phủ toàn màn và **chỉ nút AUTO còn bấm được**; hiện ba thẻ, chọn một thì đóng; nút roll hiện còn 1 lượt rồi mờ; bấm AUTO khi đang chọn tay thì bật AUTO và đếm 3 giây; AUTO đang bật thì bảng vẫn hiện và đếm rồi tự chọn; thanh giám khảo sáng theo wave; kết quả đúng số sao; bản đồ hiện sao cao nhất; chữ hai ngôn ngữ.
- [ ] **Step 3: Chạy test, xác nhận đỏ.**
- [ ] **Step 4: Cài đặt** theo bảng mục 9. Dựng lại scene bằng lệnh Rebuild (`unity run`, Editor đóng, rồi `git status`, code-style mục Test); không sửa tay scene; không chạy menu `Rebuild Title Scene`. Chụp Trận bằng `Playtest/ScreenCapture1080` ở Game view thường, không ở Device Simulator (L-082). `HardcodedTextTests`, `UiScripts_HaveNoColorLiterals`, `UiScripts_HaveNoHandWrittenAnimation` phải xanh.
- [ ] **Step 5: Chạy test, xác nhận xanh** (+24); thêm 2 PlayMode (chạm chọn lõi rồi đánh; thắng và thấy sao).
- [ ] **Step 6: Dừng playtest** (người thử, Editor chế độ Local): đội 5 người đứng đúng hàng, phe ta bên trái và quái bên phải; Aura tăng đúng theo hàng; Chọn Lõi (chọn tay, roll, AUTO sau 3s, hủy bằng AUTO); đủ 6 ô ở wave 3, may mắn ở wave 2; lưới 3×2; 3 wave và kết quả sao; Reset Save Data xoá sao.

## Task 7: Docs, kiểm cuối, báo cáo

- [ ] **Step 1: Chạy cả bộ EditMode + PlayMode.** Mốc trước Task 1 (2026-12-17, sau D-022): **EditMode 2054, PlayMode 132.** Kỳ vọng: **+123 EditMode → ~2177; +2 PlayMode → ~134**; `dotnet test` module server +1 (bảng số ở mục cuối). Ghi số thật.
- [ ] **Step 2: Sửa docs** theo mục 14 của spec; `roadmap.md` chuyển dòng Combat 2 sang Đã xong kèm link và số test.
- [ ] **Step 3: Hiệu năng** theo [performance.md](../../studio/performance.md): Trận có thanh Aura, hàng Đồ, màn Chọn Lõi (ms/khung, GC/khung); báo lên nếu vượt ngưỡng.
- [ ] **Step 4: Gửi "Báo cáo cuối kênh"** ([brief.md](../../studio/brief.md)) cho 📋 và Leader.

## Review Focus

- Hàng theo class (luật cũ) kể cả Sát Thủ; hàng không đổi khi có người gục; màn Chọn đội và `BattleTeam` không đổi.
- Aura: số theo hàng đúng; không vượt `AuraMax`; Ultimate trừ đúng; AUTO không kẹt.
- Chọn Lõi: tối đa 1 phiếu mỗi lượt; nhân vật nhanh không lấy thêm; đủ 6 ô ở wave 3 (và wave 2 khi may); roll đúng 1 lần; AUTO chọn đúng sau 3s và không chọn đè; hiệu ứng suốt trận không rò sang trận sau; không cấp phát trong `Update`.
- 3 sao: biên số vòng; server kẹp 0..3, thắng thì ≥1, chỉ ghi khi cao hơn; Story không sao; Reset xoá cả ở server; `ServerStateApplier` đủ 3 chỗ (Apply, ToUploadJson, FromSave); `PruneUnowned` không xoá sao; **server tin con số sao client báo** (như `won`): chặn sửa file save và mất sao khi đổi tài khoản, **không** chặn client nói dối (`StarRounds` là dữ liệu client).
- Dữ liệu cũ: `CharacterDefinition` và `StageDefinition` asset cũ vẫn nạp được; không sửa tay `.asset`; công cụ dựng không ghi đè lõi user đã sửa; migrate wave chỉ thêm wave thiếu, chạy lại không đổi gì.
- D-022: không chữ trong code/SO (bảng `UI`, `Names`), không màu/thời gian viết cứng trong `UI/Scripts` (`UiPalette`, `UiTuning`), hiệu ứng qua `UiTween`; `switch` enum ra chữ/màu ném lỗi với giá trị lạ (L-083).

## Task 8: Server giữ sao (phương án B), phiên "Combat 2-S", làm TRƯỚC Task 5 và 6

- [x] **Code + test xong 2026-12-17 (🔨 Combat 2-S, `user/temp`), (a)–(g) đủ trừ deploy/smoke.** EditMode 2105 (1 skip có sẵn), `dotnet test` 44 (+1). Không thêm cờ `NewBest` (UI chưa cần). `StageProgressService` tạm gửi `stars = 0` (server ghi 1 sao khi thắng) tới khi Task 5 tính sao thật. Thêm: `ServerProtocolTests` và `ItchAuthTests.Login_DtoJson_NumbersFixed` đang ghim Version 3, đổi thành 4.
- [ ] **Deploy `development` + smoke:** chờ user cho phép trong kênh 🔨.

Nguồn: 🧭 Online đã đọc code (2026-12-01); 🎨 kiểm lại **trên `user/temp` ngày 2026-12-17**: `ServerProtocol.Version = 3`, `MinProtocolVersion = 3` (kế hoạch itch.io D-021 cũng giữ 3/3, không ai khác dùng số 4); `CompleteStage(ServerState, GameData, ServerContext, string ticket, bool won)` ở `ServerHandlers.Stage.cs:55`; `StageRewardPayload` dòng 16; `StageProgressService` gọi `CompleteStageAsync(requestId, won.Ticket, true)` *nay ở ~dòng 152*; `ServerModule.CompleteStage(..., string ticket, bool won)` dòng ~65–69; `UgsGameServer.CompleteStageAsync` dòng ~134; `ServerStateTests.Clone_IsDeep_ForEveryListField` có sẵn; test handler ở `HandlerStageTests`, test module ở `ServerModule/BunDauPeoServer.Tests`. Cỡ nhỏ-vừa, rủi ro thấp nếu đúng thứ tự.

**Deploy (sửa 2026-12-17): chỉ làm khi user cho phép rõ ràng trong kênh 🔨, từng môi trường một** (`development`; `demo` của bản web và `production` mỗi cái cần cho phép riêng, [unity-workflow](../../guides/unity-workflow.md) mục Online). Chưa được phép thì dừng sau test, báo Leader. Lưu ý: module dựng từ `user/temp` đã có **ItchLogin của D-021 chưa deploy** (`878c270`), nên deploy Task 8 sẽ đưa cả ItchLogin lên môi trường đó; nói rõ điều này khi xin phép.

**Files (đổi):** `Rules/ServerState.cs` (thêm `List<StageStar>` {Id, Stars} vì `JsonUtility` không có Dictionary; thêm vào `Clone` sâu); `Rules/ServerHandlers.Stage.cs`; `Rules/ServerProtocol.cs` (Version 3→4); `Core/IGameServer.cs`, `LocalGameServer.cs`, `Online/UgsGameServer.cs`; `ServerModule/BunDauPeoServer/ServerModule.cs`; `Core/ServerStateApplier.cs`; `Combat/StageProgressService.cs`; `Core/PlayerSave.cs`.

- **(a) Tham số:** `CompleteStage(..., int stars)` (kẹp 0..3); `CompleteStageAsync(requestId, ticket, won, stars)`; UGS gửi `("stars", n)`; trong `ServerModule` tham số `stars` **mặc định 0** (máy cũ gọi như cũ vẫn chạy, không có sao; `JsonUtility` bỏ field lạ).
- **(b) Luật server:** kẹp 0..3; thắng thì ≥1; chỉ ghi nếu cao hơn sao đã có; `CompleteStory` không đổi, Story không sao.
- **(c) Trả về:** `StageRewardPayload.Stars` (sao tốt nhất sau lượt này); thêm cờ `NewBest` nếu UI cần.
- **(d) Màn đã qua từ trước** (`ClearedStages` có, `StageStars` chưa): hiển thị `max(sao đã ghi, đã qua ? 1 : 0)`, không migrate.
- **(e) `ServerStateApplier` đủ cả ba:** `Apply` chép sao từ state; `ToUploadJson` xoá sao như `ClearedStages`; `FromSave` chép ngược. **`PlayerSave` vẫn cần field `StageStars` làm bản chép** (như `ClearedStages`). `PruneUnowned` không đụng sao (giữ test). Reset: `ResetState` → `NewGame` có `StageStars` rỗng nên server tự xoá; vẫn thêm test Reset ở máy (D-005) và test save cũ thiếu field ra rỗng.
- **(f) Phiên bản:** `ProtocolVersion` 3→4, `MinProtocolVersion` **giữ 3** (khuyến nghị; nếu đổi Min thì hỏi user và ghi một mục D mới trong `decisions.md`; *bản 30/11 ghi nhầm D-016, mục đó nói về cấp nhân vật*). **Module phải lên môi trường trước khi client mới chạy ở đó** (sau khi user cho phép, xem trên); client mới gọi server cũ có thể bị Cloud Code từ chối tham số lạ (chưa thử): cần smoke gọi thật trên development. *Sửa 2026-12-17:* mọi việc làm trên `user/temp` (D-022), không cắt từ `main`; module dựng từ `user/temp` gộp mọi thay đổi `ServerState`/`Rules` đang có ở đó (bài học ExpPotion, ClaimedGiftIds).
- **(g) Trung thực về bảo vệ (rủi ro):** server tin con số sao client báo (như `won` hiện nay). B chặn sửa file save và sao không mất khi đổi tài khoản hay máy, **không** chặn client nói dối. Nếu sao sau này thành thưởng thì server phải tự kiểm.
- **Test (~+14 EditMode, +1 `dotnet test`):** EditMode: `Clone_IsDeep` có field mới; kẹp 0..3; thắng ⇒ ≥1; chỉ tăng; Story không sao; `Apply`/`ToUploadJson`/`FromSave`; `PruneUnowned`; Reset; save cũ thiếu field. `dotnet test` (`ServerModuleTests`): máy cũ gọi không `stars` ra 0.
- **Quy trình:** review xhigh (đụng server và lưu); smoke gọi thật trên development **chỉ sau khi user cho phép deploy**; cập nhật docs: `unity-workflow.md` mục Online (tham số `stars`, Version 4), `streams/online.md` (báo 🧭 Online ghi), `decisions.md` chỉ khi đổi Min. *Không có file docs "server-protocol" riêng.* Một phiên 🔨, gồm một lượt khoá Unity ngắn cho EditMode và (nếu được phép) một lượt deploy development.

## Sửa sau D-022 (🎨 soát 2026-12-17, user duyệt 2026-12-17)

Kế hoạch viết 2026-11-30, trước D-022. Soát lại trên `user/temp` (sau `0d9b6bb`); **luật chơi đã duyệt 2026-12-01 không đổi**. Mỗi dòng: sửa gì, vì sao.

| # | Chỗ sửa | Lý do |
|---|---|---|
| 1 | Global Constraints: chữ vào String Table (`UI`, `Names`), màu `UiPalette`, hiệu ứng `UiTween`/`UiTuning`, PNG tạm | D-022 và code-style; bản cũ ghi "chữ qua `UiText`, tên lõi/Nội Tại nằm trong asset hai ngôn ngữ", nay ô chữ trong SO đã bị xoá |
| 2 | Trước khi bắt đầu 2: vẽ lại file ảnh mô phỏng, user duyệt lại trước Task 6 | Bản duyệt 2026-12-01 không lưu thành file (mọi nhánh); 🔨 không có gì để xem; màu nay theo `UiPalette` |
| 3 | Trước khi bắt đầu 4a, Task 8 (f): làm trên `user/temp`, không tách nhánh từ `main` | D-022 và file luồng Combat 2 |
| 4 | Task 1: thêm `CombatViewText`, `UiPalette.ClassAssassin`, `BattleUnitView` | Hai `switch` class→chữ/màu ném lỗi với class lạ (L-083): thiếu là đỏ khi có Sát Thủ |
| 5 | Task 1–2: `MaxEnergy`/`EnergyOn*` giữ tới Task 2; Task 2 sửa thêm `BattleActionPanel`, `BattleView` | Bỏ ở Task 1 làm vỡ biên dịch `BattleSession` và UI; UI đang đọc `Config.MaxEnergy` chung |
| 6 | Task 4: `BattleState.ChoosingCore` ở `BattleTypes.cs`; `AutoPolicy.ChooseCore` | Bản cũ ghi `AwaitingCore`/`AwaitingAction`, không có trong code (`PlayerTurn, EnemyTurn, Won, Lost`) |
| 7 | Task 4: tên lõi ở bảng `Names` (`.name`, `.desc`), tên bậc lõi ở `CombatViewText` | D-022 |
| 8 | Task 5: bước migrate thêm wave thiếu; dòng `StageProgressService` ~152; test "thua 0 sao" chuyển về `BattleSession` | L-069: 16/20 màn có 1–2 wave, ProjectSetup không sửa asset có sẵn nên màn cũ sẽ `Invalid`; thua thì không gọi server (`NotWon`) |
| 9 | Task 6: bỏ `UiText.Combat.cs` (đã xoá), thêm `UiPalette`/`UiTuning`, builder `StageSelectSceneBuilder` thay "Hub", `BattleLayout` hiện là lưới 3×3 | Tên file đã đổi sau 30/11; D-022 |
| 10 | Task 8: kiểm lại số dòng; deploy chỉ khi user cho phép, từng môi trường (`development`, `demo`, `production`); module kéo theo ItchLogin chưa deploy; bỏ "ghi D-016" | Code `user/temp` 2026-12-17; D-021 Task 3 `878c270` chưa deploy; D-016 là cấp nhân vật |

**User chốt 2026-12-17 ("Duyệt cả bản sửa"; dữ liệu tạm, không phải luật chơi):** (a) quái của wave thêm vào màn cũ: lặp lại wave cuối của màn đó; (b) `StarRounds` khởi điểm 15 vòng mọi màn; (c) 🎨 vẽ lại file ảnh mô phỏng để duyệt lại trước Task 6.

**Dữ liệu để mở (user yêu cầu 2026-12-17: "Về dữ liệu thì hãy cố gắng để mở để sau này tôi còn chỉnh được"):** mọi số và nội dung tạm của Combat 2 nằm trong asset chỉnh bằng Inspector hoặc trong String Table, không nằm trong code:
- `CombatConfig`: Aura chính/phụ, phiếu mỗi wave, may mắn (xác suất, số phiếu), số ô, số lần roll, giây AUTO, tỉ lệ bậc lõi theo wave, và **`DefaultStarRounds`** (khởi điểm 15).
- `StageDefinition`: wave và quái từng wave; **`StarRounds` từng màn, 0 = dùng `CombatConfig.DefaultStarRounds`** (đổi một chỗ cho mọi màn, hoặc đặt riêng màn nào cần).
- `CharacterDefinition`: `AuraMax`, bonus Nội Tại; `CoreDefinition`: bậc, `Tag`, loại và giá trị hiệu ứng; `CoreCatalog`: kho lõi (thêm/bớt lõi bằng Inspector).
- Chữ (tên lõi, Nội Tại, nhãn trận): cửa sổ Localization Tables.
- Công cụ dựng và bước migrate **chỉ tạo/thêm phần còn thiếu, không ghi đè** phần user đã sửa (có test chạy lại không đổi gì). Thêm vào Task 5: `StarRounds` 0 dùng `DefaultStarRounds` (+1 test).

**Số test dự kiến** (mốc 2026-12-17: EditMode 2054, PlayMode 132):

| Task | Bản 30/11 | Bản sửa | Thêm vì |
|---|---|---|---|
| 1 | +14 | +15 | tên/màu class Sát Thủ |
| 2 | +14 | +14 | |
| 3 | +8 | +8 | |
| 4 | +26 | +28 | tên bậc lõi; ProjectSetup không ghi đè lõi |
| 5 | +17 | +20 | migrate wave, chạy lại không đổi; `StarRounds` 0 dùng mặc định |
| 6 | +22 (+2 PlayMode) | +24 (+2 PlayMode) | key `combat.*` đủ hai tiếng; ô `UiTuning` mới |
| 8 | ~+15 (dotnet/EditMode) | +14 EditMode, +1 `dotnet test` | tách rõ nơi chạy |
| **Tổng** | ~+100 EditMode, +2 PlayMode | **+123 EditMode → ~2177; +2 PlayMode → ~134; +1 dotnet** | |
