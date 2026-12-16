# Tiêu đề Android — hộp lần đầu và nút Tài khoản (D-022 bước 2): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để tick khi xong. **Kế hoạch không có bước commit** (chỉ 📋 Thư ký commit).

**Goal:** Trên Android/Editor, lần đầu chạm Tiêu đề hiện hộp "Đăng nhập bằng tài khoản / Chơi dưới dạng khách"; từ lần sau chạm là vào thẳng, có nút Tài khoản (Liên kết / Đổi tài khoản) ở góc trên phải. Web giữ D-021. `AccountBoxes` thành prefab, hộp hiện/ẩn bằng DOTween. 9 test đang đỏ xanh lại.

**Architecture:** Một lớp luật thuần `TitleEntryRule` quyết định hiện gì. `TitleView` chỉ đọc luật rồi bật/tắt hai prefab hộp trong `Title.unity` (`FirstRunBox`, `AccountMenuBox`). "Lần đầu" = máy chưa có file save, hoặc save có `ShowFirstRunBox` (Reset bật). `AccountBoxes` giữ API tĩnh cũ nhưng nạp prefab từ Resources thay vì dựng bằng code. `PopupTween` (API lõi DOTween) đọc số từ `PopupTweenSettings`.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI (`Image`, `Text`, `Button`, `CanvasGroup`), DOTween (`Assets/Plugins/Demigiant`, DLL tự tham chiếu), Unity Localization (bảng `UI`), Test Framework, CLI `unity`.

**Spec:** [2026-12-16-title-first-run-design](../specs/2026-12-16-title-first-run-design.md) (user duyệt 2026-12-16, sửa #9 cùng ngày). "Spec 5.3" là mục của spec này. Ảnh mô phỏng (user duyệt): [mockup](../specs/2026-12-16-title-first-run-mockup.html).

## Global Constraints

- Nhánh `user/temp`, checkout chung `D:\Unity\BunDauPeo`. Không tạo nhánh, không checkout nhánh khác. Khoá Unity do 🧭 Nền UI cấp.
- **Không đụng** (user đang sửa hoặc để ngoài commit): `Assets/_Project/Scenes/New Animator Controller.controller`, `Assets/Settings/UniversalRP.asset`, `ProjectSettings/UnityConnectSettings.asset`, `Assets/Resources/PerformanceTest*`, `.vscode/`, `test-results.xml`. Không đụng Combat 2.
- **Không chạy menu "Rebuild Title Scene"** (`TitleSceneBuilder` xoá art của user). Sửa `Title.unity` tại chỗ bằng hàm Editor chạy lại được, như `ProjectSetup.ApplyUiFont`. Giữ nguyên art, animation, nhạc; `Logo_PH_900x300` và `VersionText` giữ ẩn.
- Không sửa/xoá tay `.meta`, `.unity`, `.prefab`, `.asset`; asset tạo/sửa bằng script Editor. Không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`.
- Tên object tạm: `<Tên>_PH_<rộng>x<cao>`. Mọi hình trên Canvas là `Image`. Chữ mới gán font `UiFont.Load()` (L-075). Mỗi MonoBehaviour ở file cùng tên class (L-076).
- Chữ: chỉ thêm một key `account.switch_btn` = "Đổi tài khoản" (vi) / "Switch account" (en) vào bảng `UI`. Các chữ khác dùng key có sẵn: `account.signin_btn`, `account.guestplay_btn`, `account.row`, `account.link_btn`, `account.not_linked`, `account.linked`, `online.connecting`, `title.tap_to_start`.
- Số hiệu ứng (spec 5.6, user duyệt): nền mờ hiện 0,2 s; hộp scale 0,85 → 1 trong 0,25 s `Ease.OutBack`; ẩn scale 1 → 0,9 + mờ trong 0,15 s `Ease.InQuad`; nút nhún 0,95 trong 0,08 s. Chỉ dùng API lõi DOTween (`DOScale`, `DOTween.To`), `SetUpdate(true)`, `SetLink(gameObject)`.
- Lưu dữ liệu chỉ qua `PlayerSave`/`SaveService` (D-005). Thêm đúng một ô `PlayerSave.ShowFirstRunBox` (mặc định `false`).
- Test: không `[TestCase]` (L-012); không `.GetResult()`/`.Wait()` trên Task chưa xong (L-072); bấm bằng `UiDriver` qua raycast thật (L-036); chụp xong chờ 1–2 khung mới bấm (L-058); test đặt `GameLanguage.Current` thì `TearDown` trả `Language.Vi`.
- Code theo [code-style](../../guides/code-style.md). Sau mỗi task: Console không có lỗi compile hay warning mới; `git status --short` chỉ có file của task (cộng các file user ở trên); scene không có `!u!115` (L-076).

### Lệnh dùng chung

Kiểm `unity status` **thành một lệnh riêng** trước mọi lệnh batch (L-020). Lệnh batch cần Editor **đóng**.

```bash
unity test . --mode EditMode --output ../../bdp_BunDauPeo/tests.xml --timeout 600 -- -logFile ../../bdp_BunDauPeo/tests.log
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
unity run . -- -executeMethod BunDauPeo.EditorTools.<Lớp>.<Hàm> -logFile ../../bdp_BunDauPeo/run.log
```

Lọc một lớp test: thêm `--filter <TênLớp>` (kiểm cờ bằng `unity test -h`, không đoán). Kiểm namespace thật của các script Editor trước khi gọi `-executeMethod`.

**Số gốc** (trước Task 1): EditMode 2017/2020 (đỏ 2 `TitleSceneTests`, bỏ qua 1); PlayMode 96/114 (đỏ 7, bỏ qua 11). PlayMode trước Task 5 vẫn đỏ 7 (Tiêu đề chưa sửa) và có thể đỏ thêm sau Task 4 (hộp lần đầu chặn chạm) cho tới khi Task 5 xong: đó là dự kiến, ghi số vào báo cáo.

## Review Focus

1. **Người đang chơi cập nhật bản này** (save cũ không có ô `ShowFirstRunBox`) phải vào thẳng, không bị hỏi. Bắt bằng `OldSaveWithoutField_ReadsFalse` (Task 1) và `FirstRun_Guest_ThenRelaunch_EntersDirectly` (Task 6).
2. **Đăng nhập xong ở hộp lần đầu** (lúc đó máy vẫn chưa có save) phải vào game, không mở lại hộp. Bắt bằng `TitleView` tách `OnTap` khỏi `Enter` (Task 4) và `FirstRun_SignIn_Cancel_Back_Close_Reopen_ThenSignInEnters` (Task 6).
3. **Chạm liên tục hoặc chạm khi đang kết nối** không được vào game hai lần (hai `HubNav`). Bắt bằng `FirstRun_DoubleTapGuest_EntersOnce` (Task 6).
4. **Mất mạng khi mở hộp Tài khoản** (cần đăng nhập ẩn danh trước): phải hiện "Không kết nối được" + Thử lại, nút góc hiện lại sau khi đóng, không kẹt "Đang kết nối…". Bắt bằng `Corner_Offline_ShowsRetry_ThenOpensMenu` (Task 6).
5. **Hộp chọn cách có nút Google** (chỉ có trên điện thoại thật, Editor không có): nút không được đè nhau. Bắt bằng `ChooseBox_WithGoogle_NoOverlap` (Task 3) chạy với nút Google bật.

## Điều hướng agent

- **Đọc:** spec mục 3, 5, 6; `UI/Scripts/TitleView.cs`, `AccountBoxes.cs`, `AccountFlow.cs`, `AccountButtonLabel.cs`, `AudioMuteButton.cs`, `OnlineOverlay.cs` (hàm `Show…`, `Hide`); `Core/Scripts/LocalProgress.cs`, `PlayerSave.cs`, `IAccountService.cs`, `LocalAccountService.cs`; `Online/Scripts/UgsAccountService.cs` (`RefreshAsync`, đoạn đăng nhập ẩn danh ở `LinkItchAsync`); `Boot/Scripts/OnlineStartup.cs` (`RegisterBase`, `SwitchAccountAsync`), `GameSession.cs` (`ResetToDefaults`, constructor ghi save); `Editor/ProjectSetup.cs` (`ApplyUiFont`); `Playtest/UiDriver.cs`; `Tests/TitleSceneTests.cs`; `Tests/PlayMode/AccountPlayTests.cs`, `ItchPlayTests.cs`.
- **Lesson:** `Grep "#ui\|#script\|#process\|#scene-prefab" docs/lessons/lesson.md -A 4`; nhất là L-036, L-044, L-046, L-052, L-058, L-071, L-072, L-075, L-076.
- **Skill Unity:** prefab/scene/UI làm theo skill trong plugin Unity ([unity-workflow](../../guides/unity-workflow.md) bảng chọn skill); docs dự án thắng khi mâu thuẫn.
- **DOTween:** đọc `Assets/Plugins/Demigiant/DOTween/DOTween.XML` khi chưa chắc chữ ký API, không đoán.

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 Luật + save | `UI/Scripts/Title/TitleEntryRule.cs`, `Core/Scripts/PlayerSave.cs`, `Core/Scripts/LocalProgress.cs`, `Boot/Scripts/OnlineStartup.cs`, `Boot/Scripts/GameSession.cs`, tests |
| 2 DOTween cho hộp | `UI/Scripts/PopupTweenSettings.cs`, `UI/Scripts/PopupTween.cs`, `UI/Resources/PopupTween.asset`, script Editor tạo asset, tests |
| 3 `AccountBoxes` prefab | `UI/Scripts/AccountBoxes.cs`, `UI/Scripts/AccountBoxesView.cs`, `UI/Resources/AccountBoxes.prefab`, `Editor/AccountBoxesPrefabBuilder.cs`, tests |
| 4 Tiêu đề | `UI/Scripts/TitleView.cs`, `UI/Scripts/Title/FirstRunBox.cs`, `UI/Scripts/Title/AccountMenuBox.cs`, `UI/Prefabs/FirstRunBox_PH_920x600.prefab`, `UI/Prefabs/AccountMenuBox_PH_920x600.prefab`, `Scenes/Title.unity`, `Editor/TitleFirstRunSetup.cs`, `Core/Scripts/IAccountService.cs` + 2 lớp cài, bảng `UI` (1 key), `Tests/TitleSceneTests.cs`, tests |
| 5 Test PlayMode cũ | `Playtest/TitleDriver.cs`, 11 file `Tests/PlayMode/*.cs` có `"TapArea"` hoặc `TitleAccountBtn_PH_480x90` |
| 6 Test mới, ảnh, web, báo cáo | `Tests/PlayMode/TitleFirstRunPlayTests.cs`, ảnh chụp, build WebGL Development |

## Chia phiên 🔨

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **T-a** | 1, 2, 3 | Opus 5.5 high (đụng save) | có | **Sau Task 3:** EditMode xanh trừ 2 `TitleSceneTests` đỏ sẵn (2030/2033: +13, 1 bỏ qua); chạy PlayMode `--filter AccountPlayTests` + `ItchPlayTests` (vá tạm `TitleView.Enter` như L-a, hoàn nguyên ngay) để chắc prefab `AccountBoxes` không phá luồng cũ; ảnh 16:9 hộp chọn cách có Google. Báo 🧭 kèm số test. |
| **T-b** | 4, 5, 6 | Sonnet 5.5 high | có (build WebGL) | **Sau Task 4:** EditMode xanh hết 2035/2035 (1 bỏ qua), mở Play trong Editor tự chạm thử 1 lượt (save trống → hộp → Khách → Lobby). **Cuối phiên = dừng playtest:** EditMode + PlayMode xanh hết (số ở spec 6), ảnh VI/EN, WebGL Development chạy local đúng D-021, số dung lượng. Báo 🧭 + 📋; user playtest bước 1 + 2 một lần. |

Task 2 và Task 3 độc lập với Task 1 (không chung file), chạy subagent song song được nếu 🧭 muốn; Task 3 cần `PopupTween` của Task 2 nên làm sau Task 2. Task 4–6 nối tiếp nhau.

---

### Task 1: Luật vào Tiêu đề và dấu Reset

**Files:**
- Create: `Assets/_Project/UI/Scripts/Title/TitleEntryRule.cs`
- Modify: `Assets/_Project/Core/Scripts/PlayerSave.cs`, `Assets/_Project/Core/Scripts/LocalProgress.cs`, `Assets/_Project/Boot/Scripts/OnlineStartup.cs` (`RegisterBase`), `Assets/_Project/Boot/Scripts/GameSession.cs`
- Test: `Assets/_Project/Tests/TitleEntryRuleTests.cs`, `Assets/_Project/Tests/FirstRunSaveTests.cs`

**Interfaces:**
- Produces:
  - `public static class TitleEntryRule` (namespace `BunDauPeo.UI`): `bool HasPhoneMethods(IReadOnlyList<AccountMethod> available)` (có `UserPass` hoặc `Google`); `bool ItchOnly(IReadOnlyList<AccountMethod> available)`; `bool ShowFirstRunBox(bool hasPhoneMethods, bool hasSave, bool resetPending)` = `hasPhoneMethods && (!hasSave || resetPending)`; `bool ShowAccountCorner(bool firstRun, int methodsCount, bool busy)` = `!firstRun && methodsCount > 0 && !busy`; `(bool Link, bool Switch) AccountMenuButtons(bool isLinked)` = `(!isLinked, true)`.
  - `PlayerSave.ShowFirstRunBox` (`public bool`, mặc định `false`; comment một dòng: Reset bật, chọn xong ở Tiêu đề thì tắt).
  - `LocalProgress(Func<bool> exists, Func<bool> firstRunPending = null)`; `bool FirstRunPending` (null → `false`).
  - `GameSession.ClearFirstRunBox()` → `bool`: đang `true` thì đặt `false` rồi `Persist()`, trả kết quả `Persist`; đang `false` thì trả `true`, không ghi.

- [x] **Step 1: Viết test đỏ** `TitleEntryRuleTests` (6 test):
  - `FirstRunBox_PhoneNoSave_Shows`: `ShowFirstRunBox(true, false, false)` là `true`.
  - `FirstRunBox_PhoneWithSave_Hidden_UnlessResetPending`: `(true, true, false)` → `false`; `(true, true, true)` → `true`.
  - `FirstRunBox_Web_NeverShows`: `HasPhoneMethods(new[]{AccountMethod.Itch})` là `false`, `HasPhoneMethods(empty)` là `false`, và `ShowFirstRunBox(false, false, true)` là `false`.
  - `Corner_HiddenOnFirstRun_NoMethods_Busy`: `(true, 1, false)`, `(false, 0, false)`, `(false, 1, true)` → `false`; `(false, 1, false)` → `true`.
  - `ItchOnly_OnlyWhenSingleItch`: `[Itch]` → `true`; `[UserPass, Itch]`, `[]` → `false`.
  - `AccountMenu_LinkedHidesLink`: `AccountMenuButtons(false)` = `(true, true)`; `(true)` = `(false, true)`.
- [x] **Step 2: Viết test đỏ** `FirstRunSaveTests` (3 test, thư mục tạm như `SaveServiceTests`):
  - `DeleteAll_LocalProgressGone`: lưu một `PlayerSave` → `new LocalProgress(() => File.Exists(path)).Exists` là `true`; `DeleteAll()` → `false`.
  - `ResetToDefaults_SetsShowFirstRunBox_OnDisk`: dựng `GameSession` có save, gọi `ResetToDefaults()` → `true`; `new SaveService(path).Load().ShowFirstRunBox` là `true`. Rồi `ClearFirstRunBox()` → đọc lại là `false`.
  - `OldSaveWithoutField_ReadsFalse`: ghi tay JSON `{"Version":1}` vào file → `Load().ShowFirstRunBox` là `false`.
- [x] **Step 3:** Chạy `--filter TitleEntryRuleTests` và `--filter FirstRunSaveTests`. Kỳ vọng FAIL (compile lỗi).
- [x] **Step 4:** Cài các phần ở Interfaces. `ResetToDefaults` đặt `Save.ShowFirstRunBox = true` sau `FromJsonOverwrite`/`GrantNewGame`, trước `Persist()`. `RegisterBase` đăng ký `new LocalProgress(() => File.Exists(_savePath), () => new SaveService(_savePath).Load()?.ShowFirstRunBox == true)` (đọc lại mỗi lần gọi; spec 5.7).
- [x] **Step 5:** Chạy lại hai lớp test: PASS. Chạy toàn bộ EditMode: chỉ còn 2 `TitleSceneTests` đỏ sẵn (2026/2029, +9). `ResetSaveDataTests` cũ phải xanh.

### Task 2: `PopupTween` và `PopupTweenSettings`

**Files:**
- Create: `Assets/_Project/UI/Scripts/PopupTweenSettings.cs`, `Assets/_Project/UI/Scripts/PopupTween.cs`, `Assets/_Project/UI/Resources/PopupTween.asset` (tạo bằng script Editor, ví dụ thêm hàm `EnsurePopupTween()` vào `ProjectSetup`), test `Assets/_Project/Tests/PopupTweenTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class PopupTweenSettings : ScriptableObject` với field `[SerializeField]` và property đọc: `DimFadeIn = 0.2f`, `ShowDuration = 0.25f`, `ShowFromScale = 0.85f`, `ShowEase = Ease.OutBack`, `HideDuration = 0.15f`, `HideToScale = 0.9f`, `HideEase = Ease.InQuad`, `PressScale = 0.95f`, `PressDuration = 0.08f`; `public static PopupTweenSettings Load()` (`Resources.Load<PopupTweenSettings>("PopupTween")`, null thì log lỗi và trả bản mặc định tạo bằng `CreateInstance`).
  - `public static class PopupTween`: `void Show(RectTransform box, CanvasGroup dim, PopupTweenSettings s)` (bật object, `dim.alpha` 0 → 1, `box` scale `ShowFromScale` → 1); `void Hide(RectTransform box, CanvasGroup dim, PopupTweenSettings s, Action done)` (scale → `HideToScale`, alpha → 0, xong thì tắt object rồi gọi `done`); `void Press(RectTransform button, PopupTweenSettings s)`. Thời gian 0 thì đặt giá trị cuối ngay, gọi `done` đồng bộ. Mức mờ của nền nằm ở màu `Image` của nền (prefab), không ở settings.
- [x] **Step 1: Viết test đỏ** `PopupTweenTests` (2 test):
  - `Asset_ExistsWithApprovedNumbers`: `PopupTweenSettings.Load()` không null; `ShowDuration == 0.25f`, `ShowFromScale == 0.85f`, `HideDuration == 0.15f`, `DimFadeIn == 0.2f`, `PressScale == 0.95f`, `ShowEase == Ease.OutBack`, `HideEase == Ease.InQuad`.
  - `Hide_ZeroDuration_CallsDoneAndDeactivates`: settings tạo bằng `CreateInstance` với mọi thời gian 0 (qua `SerializedObject` hoặc setter `internal` cho test); `Show` rồi `Hide(..., () => called = true)` → `called` là `true`, `box.gameObject.activeSelf` là `false`, `dim.alpha == 0`.
- [x] **Step 2:** Chạy `--filter PopupTweenTests`: FAIL.
- [x] **Step 3:** Cài như Interfaces, chạy hàm tạo asset bằng `unity run … -executeMethod`.
- [x] **Step 4:** Chạy lại: PASS. EditMode toàn bộ: 2028/2031 (+2; 2 đỏ sẵn).

### Task 3: `AccountBoxes` thành prefab (cả bộ)

**Files:**
- Create: `Assets/_Project/UI/Scripts/AccountBoxesView.cs`, `Assets/_Project/Editor/AccountBoxesPrefabBuilder.cs`, `Assets/_Project/UI/Resources/AccountBoxes.prefab` (tạo bằng builder), test `Assets/_Project/Tests/AccountBoxesPrefabTests.cs`
- Modify: `Assets/_Project/UI/Scripts/AccountBoxes.cs`

**Interfaces:**
- Consumes: `PopupTween`, `PopupTweenSettings` (Task 2).
- Produces: API tĩnh của `AccountBoxes` **không đổi** (`ShowLink`, `ShowSignIn`, `Hide`, `IsShown`, `NewFlow`, `PasteDelaySeconds`, `SortingOrder`). Thêm `public static event Action Closed` (bắn khi người chơi đóng hộp bằng Huỷ/✕, không bắn khi hộp tự đóng sau khi thành công) để Task 4 biết Huỷ mà quay về hộp cha. `AccountBoxesView : MonoBehaviour` giữ tham chiếu mọi `Text`/`Button`/`InputField`/hộp con và `PopupTweenSettings`.
- [x] **Step 1: Viết test đỏ** `AccountBoxesPrefabTests` (2 test, nạp prefab bằng `Resources.Load<GameObject>("AccountBoxes")`, không Instantiate vào scene đang mở):
  - `Prefab_HasAllBoxesAndButtons`: có `AccountBoxesView`; tìm thấy theo tên mọi object test cũ đang dùng: `AccountGoogleBtn_PH_700x90`, `AccountUserPassBtn_PH_700x90`, `AccountCancelBtn_PH_300x80`, `CredentialBox_PH_900x620`, `CredentialActionBtn_PH_380x90`, `CredentialCancelBtn_PH_300x90`, `ConfirmLoseBox_PH_900x420`, `ConfirmOkBtn_PH_340x100`, `ConfirmCancelBtn_PH_340x100`, `ConflictBox_PH_900x420`, `ConflictSwitchBtn_PH_340x100`, `ConflictCancelBtn_PH_340x100`, các nút itch (`ItchPrimaryBtn_PH_380x90`, `ItchCancelBtn_PH_300x90`, `ItchReopenBtn_PH_270x90`, `ItchPasteBtn_PH_270x90`, `ItchPasteCancelBtn_PH_270x90`, `ItchPasteInput_PH_700x80`); hộp chọn cách tên `AccountBox_PH_900x600`, cỡ 900×600; Canvas `sortingOrder == AccountBoxes.SortingOrder`; mọi `Text` có font `UiFont.Load()`; không còn `Color` hằng trong `AccountBoxes.cs` (đọc file, không chứa `new Color(`).
  - `ChooseBox_WithGoogle_NoOverlap`: trong hộp chọn cách, rect của nút Google, nút tên + mật khẩu (ở vị trí khi có Google) và nút Huỷ đôi một không giao nhau.
- [x] **Step 2:** Chạy `--filter AccountBoxesPrefabTests`: FAIL.
- [x] **Step 3:** Viết `AccountBoxesPrefabBuilder.Build()` (Editor, chạy lại được, ghi đè prefab): chuyển phần dựng trong `AccountBoxes.Build()` sang builder, giữ tên, cỡ, màu, key chữ như cũ; hộp chọn cách cao 600, Huỷ neo đáy (55 px). Chạy builder bằng `unity run`.
- [x] **Step 4:** Sửa `AccountBoxes`: `Build()` thành `Resources.Load` + `Instantiate` một lần (`DontDestroyOnLoad`; scene đổi mà object bị huỷ thì nạp lại, L-046); `Show`/`Hide` hộp gọi `PopupTween`; bắn `Closed` ở Huỷ/✕. Giữ nguyên luật (`ShowChoose`, `RunAsync`, itch.io…). Nhãn đổi theo ngôn ngữ vẫn gán lại mỗi lần mở.
- [x] **Step 5:** Chạy lại `AccountBoxesPrefabTests`: PASS. EditMode toàn bộ: **2030/2033** (+2, 2 đỏ sẵn, 1 bỏ qua).
- [x] **Step 6 — ĐIỂM DỪNG CUỐI PHIÊN T-a:** vá tạm `TitleView.Enter` (bỏ comment CẢ HAI dòng, như phiên L-a), chạy PlayMode `--filter AccountPlayTests` và `--filter ItchPlayTests` rồi `--filter SmokeLoopTests`; kỳ vọng chỉ còn các test đỏ sẵn trong danh sách 7. **Hoàn nguyên vá tạm ngay**, `git diff TitleView.cs` trống. Chụp 16:9 hộp chọn cách có nút Google (dựng `LocalAccountService(google: true)`), tiếng Việt và tiếng Anh. Báo 🧭 kèm số test và ảnh.

### Task 4: Màn Tiêu đề — hai hộp, nút góc, `TitleView`

**Files:**
- Create: `Assets/_Project/UI/Scripts/Title/FirstRunBox.cs`, `Assets/_Project/UI/Scripts/Title/AccountMenuBox.cs`, `Assets/_Project/Editor/TitleFirstRunSetup.cs`, prefab `Assets/_Project/UI/Prefabs/FirstRunBox_PH_920x600.prefab`, `Assets/_Project/UI/Prefabs/AccountMenuBox_PH_920x600.prefab`, test `Assets/_Project/Tests/TitleBoxesPrefabTests.cs`
- Modify: `Assets/_Project/UI/Scripts/TitleView.cs`, `Assets/_Project/Scenes/Title.unity` (qua `TitleFirstRunSetup.Apply()`), `Assets/_Project/Core/Scripts/IAccountService.cs`, `LocalAccountService.cs`, `Online/Scripts/UgsAccountService.cs` (và mọi lớp giả cài `IAccountService` trong Tests), bảng `UI` (key `account.switch_btn`), `Assets/_Project/Tests/TitleSceneTests.cs`

**Interfaces:**
- Consumes: `TitleEntryRule`, `LocalProgress.FirstRunPending`, `GameSession.ClearFirstRunBox()` (Task 1); `PopupTween` (Task 2); `AccountBoxes.Closed` (Task 3).
- Produces:
  - `FirstRunBox : MonoBehaviour`: `event Action SignInClicked, GuestClicked`; `void Show()`, `void Hide()`, `bool IsShown`. Nút ✕ tự gọi `Hide()`. Nút: `FirstRunSignInBtn_PH_480x90`, `FirstRunGuestBtn_PH_480x90`, `BoxCloseBtn_PH_100x100`.
  - `AccountMenuBox : MonoBehaviour`: `event Action LinkClicked, SwitchClicked`; `void Show(bool isLinked, string linkedName)`, `void Hide()`, `bool IsShown`. Nút: `AccountMenuLinkBtn_PH_480x90`, `AccountMenuSwitchBtn_PH_480x90`, `BoxCloseBtn_PH_100x100`; dòng trạng thái `AccountMenuStatus` (do view ghi, không gắn `LocalizedText`).
  - `IAccountService.EnsureSignedInAsync()` → `Task<AccountResult>`: đăng nhập ẩn danh nếu chưa, rồi `RefreshAsync()`; không dựng session. `LocalAccountService` trả `Ok` ngay. UGS lỗi mạng trả `AccountStatus.Offline` (map như các hàm khác).
  - `TitleView`: `[SerializeField] FirstRunBox _firstRunBox`, `[SerializeField] AccountMenuBox _accountMenuBox`; `_accountButton` trỏ nút góc `TitleAccountBtn_PH_220x110`. `TapArea` gọi `OnTap()` (theo `TitleEntryRule.ShowFirstRunBox`: mở hộp hay `Enter()`). `public void Enter()` luôn kết nối, có lại hai dòng chặn chạm lặp. Sau `StartAsync == Ok`, trước `LoadScene`, gọi `ClearFirstRunBox()` của session. Bỏ `clickEvent` và `using UnityEngine.Events`.
- [x] **Step 1: Viết test đỏ** `TitleBoxesPrefabTests` (2 test):
  - `FirstRunBox_Prefab`: có `FirstRunBox`; ba nút theo tên; key chữ `account.signin_btn`, `account.guestplay_btn`; nền mờ kín màn là `Image` có `raycastTarget = true` (chặn chạm); hộp 920×600.
  - `AccountMenuBox_Prefab`: có `AccountMenuBox`; ba nút theo tên; key `account.row` (tiêu đề), `account.link_btn`, `account.switch_btn`; `TableKeys.Ui.Contains("account.switch_btn")` và có chữ ở cả `vi` ("Đổi tài khoản") lẫn `en` ("Switch account").
- [x] **Step 2: Sửa test** `TitleSceneTests` cho bố cục mới (spec 5.3, 5.4), đọc scene từ file (L-002):
  - `Scene_HasSpeakerButton_TopRight_AndSoundBank`: thêm `TitleAccountBtn_PH_220x110` neo (1, 1), `anchoredPosition == (-150, -20)`, cỡ 220×110, label `account.row`.
  - `Scene_ObjectsPlacedAndWired`: bỏ kiểm `Logo_PH_900x300` ở chỗ cũ (chỉ kiểm còn tồn tại); `TapHint` tâm x = 1014, y = 953 từ trên, rộng 812; `TapArea` offset 0 kín màn, có `Button`; thứ tự sibling: `TapArea` < `TitleAccountBtn_PH_220x110` < `AudioMuteBtn_PH_110x110` < `FirstRunBox_PH_920x600` < `AccountMenuBox_PH_920x600`; hai hộp là prefab instance (`PrefabUtility.IsPartOfPrefabInstance`) và ẩn lúc đầu; không còn object `box`; mọi `Image`/`Text` khác các nút và nền mờ hộp có `raycastTarget = false`; `AssertAllReferencesAssigned(TitleView)`.
  - `Scene_TapHintWrittenByView_NoNewButton` → đổi tên `Scene_Buttons_AreTapAccountSpeakerAndBoxButtons`: nút ngoài hộp đúng `TapArea`, `TitleAccountBtn_PH_220x110`, `AudioMuteBtn_PH_110x110`; nút trong hộp đúng 6 tên ở Interfaces; `TapHint` không có `LocalizedText`.
- [x] **Step 3:** Chạy `--filter TitleBoxesPrefabTests` và `--filter TitleSceneTests`: FAIL. *(T-b: không chạy lượt đỏ riêng; test cũ đã đỏ, test mới không compile khi chưa có lớp.)*
- [x] **Step 4:** Viết `FirstRunBox`, `AccountMenuBox`, `EnsureSignedInAsync`, thêm key `account.switch_btn` bằng script Editor (cùng đường các key trước, không sửa tay `.asset`).
- [x] **Step 5:** Viết `TitleFirstRunSetup.Apply()` (Editor, chạy lại được, sửa `Title.unity` tại chỗ): `TapArea` về kín màn; đưa nội dung hộp `box` của user (logo nhỏ `TitleLogo_PH_1200x600 (1)` và hai nút) vào prefab `FirstRunBox_PH_920x600` có nền mờ kín màn, đổi tên nút theo Interfaces, giữ toạ độ (spec 5.3); dựng `AccountMenuBox_PH_920x600` cùng kiểu; tạo nút góc; gán field `TitleView`; xoá object `box` và lời gọi `clickEvent`. Không đụng `Background`, `Detail`, Animator, `TitleLogo_PH_1200x600`. Chạy bằng `unity run`.
- [x] **Step 6:** Sửa `TitleView` theo Interfaces và spec 5.2:
  - Hộp lần đầu: `GuestClicked` → `Enter()`; `SignInClicked` → ẩn hộp, `AccountBoxes.ShowSignIn(AccountBoxes.NewFlow(Enter))`, `AccountBoxes.Closed` → `_firstRunBox.Show()`.
  - Nút góc: `ItchOnly` → `AccountBoxes.ShowSignIn(NewFlow(Enter))`; còn lại → `_connecting = true`, `TapHint` = `online.connecting`, `await EnsureSignedInAsync()`; `Offline`/lỗi → `OnlineOverlay.ShowConnectFailed(retry)`; `Ok` → `_accountMenuBox.Show(account.IsLinked, tên đầu của LinkedNames)`. `LinkClicked` → `AccountBoxes.ShowLink(NewFlow(Enter))` (xong liên kết thì `flow.Finish()` → `Enter`); `SwitchClicked` → `AccountBoxes.ShowSignIn(NewFlow(Enter))`; `AccountBoxes.Closed` → hiện lại `AccountMenuBox`.
  - `Update`: nút góc theo `ShowAccountCorner(firstRun, Available.Count, _connecting || _entering || hộp đang mở)`; không LINQ, không `new`, không ghép chuỗi (L-044). `firstRun` tính lại khi `OnEnable` và sau mỗi lần đóng hộp, không đọc file mỗi khung.
- [x] **Step 7:** Chạy lại hai lớp test: PASS. EditMode toàn bộ: **2035/2035 trừ 1 bỏ qua, 0 đỏ** (+15 so với gốc). Mở Play trong Editor với save trống (`SavePathOverride` hoặc Reset Save Data ngoài Play): chạm → hộp → Khách → Lobby; thoát Play, Play lại → vào thẳng, có nút góc. Không chụp ảnh ở bước này. *(T-b: thay lượt chạm tay bằng test PlayMode `FirstRun_Guest_ThenRelaunch_EntersDirectly`.)*

### Task 5: Test PlayMode cũ đi qua hộp lần đầu

**Files:**
- Create: `Assets/_Project/Playtest/TitleDriver.cs`
- Modify: `Tests/PlayMode/AccountPlayTests.cs`, `GcMeasureTests.cs`, `ItchPlayTests.cs`, `LevelFlowPlayTests.cs`, `LocalizationPlayTests.cs`, `MailPlayTests.cs`, `MissionsPlayTests.cs`, `OnlinePlaytest2.cs`, `OnlineWaitTests.cs`, `PerfRestaurantTests.cs`, `SmokeLoopTests.cs`

**Interfaces:**
- Consumes: tên nút ở Task 4.
- Produces: `public static class TitleDriver` (namespace của `UiDriver`): `IEnumerator TapToEnter(float timeoutSeconds)` — chờ và bấm `TapArea` qua `UiDriver`, chờ 1 khung; nếu `FirstRunGuestBtn_PH_480x90` đang bấm được thì bấm nó. Không chờ scene (người gọi vẫn `WaitForScene("Restaurant")` như cũ). Hằng `public const string AccountCorner = "TitleAccountBtn_PH_220x110"`.
- [x] **Step 1:** Thay mọi `ClickWhenReady("TapArea")` dùng để **vào game** (≈35 chỗ, gồm các hàm `BootToLobby`) bằng `TitleDriver.TapToEnter(ButtonTimeout)` (bọc `Assert.Fail` khi hết giờ như `ClickWhenReady`). Chỗ nào test cố ý kiểm Tiêu đề (vd. `Web_NoMethods_…`) thì giữ theo ý test.
- [x] **Step 2:** Sửa 7 test đỏ sẵn (spec 6):
  - `SmokeLoopTests.Title_TapEntersLobby`: save trống → `TapArea` → thấy `FirstRunBox` → `FirstRunGuestBtn_PH_480x90` → Restaurant.
  - `AccountPlayTests.Title_AccountButton_Visible_HiddenWhileConnecting`: lần 1 (save trống) nút góc ẩn; vào game bằng `TapToEnter`; về Boot → Tiêu đề: nút góc hiện; chạm `TapArea` → nút góc ẩn hoặc đã sang Restaurant. Ảnh `o3c-title-account-en.png` chụp ở lần hai.
  - `ItchPlayTests`: đổi `TitleAccountBtn_PH_480x90` → `TitleDriver.AccountCorner`. Bốn test web (account chỉ itch.io): không có hộp lần đầu, nút góc mở thẳng itch.io, ý kiểm giữ nguyên. `Phone_NoItch_ChooserAsBefore`: vào game một lần cho có save, về Tiêu đề, nút góc → `AccountMenuSwitchBtn_PH_480x90` → hộp chọn cách như cũ (không có nút itch.io).
  - `OnlinePlaytest2.cs:231` và các chỗ khác dùng `TitleAccountBtn_PH_480x90`: đổi theo cùng luật (điện thoại: qua hộp Tài khoản).
- [x] **Step 3:** Chạy toàn bộ PlayMode. Kỳ vọng **114 test, 103 đạt, 11 bỏ qua, 0 đỏ**. *(T-b: chạy chung một lượt với Task 6.)* Đỏ thì sửa test theo luật mới, không sửa luật; nghi luật sai thì dừng, báo 🧭 + 🎨.

### Task 6: Test PlayMode mới, ảnh 16:9, web, báo cáo

**Files:**
- Create: `Assets/_Project/Tests/PlayMode/TitleFirstRunPlayTests.cs` (SetUp/TearDown giống `AccountPlayTests`: thư mục tạm, `SavePathOverride`, `LocalGameServer`, `LocalAccountService`)

**Interfaces:**
- Consumes: `TitleDriver` (Task 5), tên nút Task 4, `LocalAccountService(…, google: true)` khi cần.
- [x] **Step 1: Viết 9 test** (spec 6; số PlayMode +9):
  - `FirstRun_Guest_ThenRelaunch_EntersDirectly`: save trống → chạm → hộp → Khách → Restaurant; `LocalProgress.Exists` là `true`; Boot lại → Tiêu đề → chạm → Restaurant, không thấy `FirstRunBox`; nút góc hiện ở Tiêu đề lần hai.
  - `FirstRun_SignIn_Cancel_Back_Close_Reopen_ThenSignInEnters` (tên ngắn hơn cũng được, ghi trong báo cáo): Đăng nhập → hộp chọn cách → Huỷ → `FirstRunBox.IsShown`; ✕ → ẩn; chạm lại → hiện; Đăng nhập → tên + mật khẩu của một tài khoản `LocalAccountDirectory` có sẵn → Restaurant; không thấy `FirstRunBox` lần nào nữa trong lượt.
  - `FirstRun_Offline_Retry_NoSaveUntilEntered`: server giả trả lỗi mạng lần đầu → hộp "Không kết nối được"; `LocalProgress.Exists` là `false`; bấm tắt tiếng → vẫn `false`; Thử lại (server hết lỗi) → Restaurant.
  - `FirstRun_DoubleTapGuest_EntersOnce`: bấm Khách hai lần cùng khung → đúng một `HubNav` ở Restaurant.
  - `Corner_NotLinked_Link_EntersGame`: có save (vào game một lần), Boot lại → nút góc → hộp Tài khoản có hai nút, dòng `account.not_linked` → Liên kết → tên + mật khẩu → Restaurant; `account.IsLinked` là `true`.
  - `Corner_Linked_OnlySwitch_WarnsWhenNeeded`: tài khoản đã liên kết → hộp Tài khoản chỉ có `AccountMenuSwitchBtn_PH_480x90`, dòng chứa tên; với tài khoản chưa liên kết có tiến độ → Đổi tài khoản → hộp chọn cách có dòng `account.warn_lose`.
  - `Corner_Offline_ShowsRetry_ThenOpensMenu`: `EnsureSignedInAsync` trả `Offline` lần đầu (account giả) → hộp "Không kết nối được"; Thử lại → hộp Tài khoản mở; `TapHint` về `title.tap_to_start`.
  - `ResetInGame_ShowsFirstRunBoxNextTitle`: vào game → Menu → Reset Save Data → xác nhận → Restaurant; Boot lại → chạm → `FirstRunBox` hiện → Khách → Restaurant; Boot lại → chạm → vào thẳng.
  - `Web_NoPhoneMethods_NoBox_NoCorner`: `LocalAccountService(userPass: false)`, save trống → chạm → Restaurant thẳng, không thấy `FirstRunBox`, nút góc ẩn.

  (Builder được gộp hoặc tách test; số cuối ghi trong báo cáo, lệch spec ±3 thì nêu lý do.)

  *(T-b: 9 test + `Shots_ViAndEn` chụp ảnh = 10; PlayMode 124 test, 113 đạt, 11 bỏ qua, 0 đỏ.)*
- [x] **Step 2:** Chạy `--filter TitleFirstRunPlayTests` cho tới PASS; rồi toàn bộ PlayMode: **123 test (±3), 112 đạt, 11 bỏ qua, 0 đỏ**. EditMode toàn bộ lần cuối: **2035, 0 đỏ, 1 bỏ qua**.
- [x] **Step 3: Ảnh 16:9** (`ScreenCapture1080`, VI và EN, chờ hộp mở hẳn): `title-1a-first`, `title-1b-firstrun-box`, `title-2b-signin`, `title-3a-corner`, `title-3b-account-menu`, `title-3c-account-linked`, `account-choose-google`. Đặt cạnh ảnh mô phỏng mà so: chỗ lệch (vị trí, chữ tràn ở EN) ghi vào báo cáo; lệch rõ thì sửa trước khi báo.
- [x] **Step 4: Web:** build WebGL Development, chạy local: không hộp lần đầu, không nút góc (`ItchConfig.ClientId` rỗng), chạm vào thẳng, chữ đủ dấu ở tiếng Việt (L-075). Đo dung lượng theo [performance.md](../../studio/performance.md), so với 32,7 MB. (T-b: đạt; Release 32,7 MB.)
- [x] **Step 5:** Ghi lesson nếu có bẫy mới. Báo cáo cuối kênh (mẫu [brief.md](../../studio/brief.md)) cho 📋 và 🧭: số test EditMode/PlayMode, ảnh, số dung lượng, danh sách file. Kèm việc docs cho kênh có quyền ghi: `docs/design/screen-flow.md` mục Tiêu đề (🎨), dòng trạng thái D-022 bước 2 trong `decisions.md` (👑), dòng 4(a)/(b) trong `streams/ui-foundation.md` bỏ `AccountBoxes` (🧭).
