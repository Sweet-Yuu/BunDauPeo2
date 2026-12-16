# Localization — chuyển hết chữ sang Unity Localization (D-022 bước 1): Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (cách thực thi do 🧭 chọn, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để tick khi xong. **Kế hoạch không có bước commit** (chỉ 📋 Thư ký commit).

**Goal:** Mọi chữ người chơi thấy (UI, tên SO, thoại truyện) nằm trong 3 String Table (`UI`, `Names`, `Story`; locale `vi`, `en`) của Unity Localization. Bảng chữ trong code và ô chữ trong SO bị xoá. Người chơi thấy y như trước.

**Architecture:** Lớp mỏng. `GameText` (Core) nạp 3 bảng × 2 locale ở Boot (bất đồng bộ, chạy được trên WebGL), sau đó đọc đồng bộ theo `GameLanguage.Current`. `UiText.Get` và `LocalizedText` giữ nguyên cách gọi nhưng đọc từ `GameText`. SO đọc tên qua `GameText.Name(this, field)`. Dữ liệu chuyển một lần bằng script Editor `LocalizationMigration`, so khớp bằng test, rồi mới xoá dữ liệu cũ. Không dựng lại scene.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI `Text`, Test Framework, CLI `unity`; **thêm `com.unity.localization`** (kéo theo `com.unity.addressables`, user đồng ý 2026-12-16).

**Spec:** [2026-12-16-localization-design](../specs/2026-12-16-localization-design.md) (user duyệt 2026-12-16). "Spec 6.3" là mục của spec này.

## Global Constraints

- Nhánh `user/temp`, checkout chung `D:\Unity\BunDauPeo`. Không tạo nhánh, không checkout nhánh khác. Khoá Unity do 🧭 Nền UI cấp.
- Không đụng: `Assets/Settings/UniversalRP.asset`, `ProjectSettings/UnityConnectSettings.asset`, `Assets/Resources/PerformanceTest*`, `.vscode/`, `test-results.xml` (file user để ngoài commit).
- Không sửa/xoá tay `.meta`, `.asset`, `.unity`. Asset Localization tạo bằng script Editor. **Không dựng lại scene** (Title có phần user sửa tay). Không đụng `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/`.
- Bảng: `UI` (key `khu.tên` giữ nguyên), `Names` (`<tên file asset>.<name|title|summary>`), `Story` (`<tên file>.title`, `<tên file>.<i>.speaker`, `<tên file>.<i>.text`, i từ 0).
- Locale code `vi`, `en`. Smart Format **tắt** mọi dòng. Không dùng `SelectedLocale`/Startup Locale Selector, `LocalizeStringEvent`, `LocalizedString`.
- Giữ nguyên từng chữ, `\n`, `{n}` của bản cũ. Bản `en` rỗng thì chép `vi` và in danh sách (spec 6.8).
- `GameLanguage` vẫn là nguồn duy nhất của ngôn ngữ; `PlayerSave.Language`, `LanguageSwitcher`, Reset Save (D-005: về tiếng Anh) không đổi hành vi.
- Không `.Result`/`.Wait()`/`WaitForCompletion` trên WebGL; đường nạp đồng bộ chỉ dùng trong Editor và khi `!UNITY_WEBGL`.
- Test: không thêm `[TestCase]` (L-012); test đặt `GameLanguage.Current` thì `TearDown` trả `Language.Vi`. PlayMode vào game bằng `BootToLobby()`, bấm bằng `UiDriver.Click` (L-036).
- Code theo [code-style](../../guides/code-style.md). Sau mỗi task: Console không có lỗi compile hay warning mới; `git status --short` chỉ có file của task (cộng 5 file user ở trên).

### Lệnh dùng chung

Kiểm `unity status` **thành một lệnh riêng** trước mọi lệnh batch (L-020). Lệnh batch cần Editor **đóng**.

```bash
unity test . --mode EditMode --output ../../bdp_BunDauPeo/tests.xml --timeout 600 -- -logFile ../../bdp_BunDauPeo/tests.log
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
unity run . -- -executeMethod BunDauPeo.EditorTools.LocalizationMigration.Run -logFile ../../bdp_BunDauPeo/migrate.log
```

Lọc một lớp test: thêm `--filter <TênLớp>` (kiểm cờ bằng `unity test -h`, không đoán).

## Review Focus

1. **Đổi tên file SO hoặc chèn/xoá dòng thoại** thì key lệch và chữ mất. Người chơi mong không bao giờ thấy `#key`. Bắt bằng `Names_EveryAssetHasKeys` và `Story_EveryScriptHasKeys` (Task 2), cả hai chạy trên asset thật chứ không trên danh sách viết tay.
2. **Bản web mở lần đầu** (bảng chưa nạp, mạng chậm): Boot phải chờ nạp xong mới vào Tiêu đề, không treo, không hiện `#key`. Bắt bằng `Boot_SavedVietnamese_TitleShowsVietnamese` (Task 3) và kiểm bản WebGL thật (Task 6).
3. **Chữ có `{0}` hoặc dấu `{`/`}`** phải ra y như cũ. Smart Format bật nhầm sẽ nuốt ngoặc. Bắt bằng `AllEntries_SmartFormatOff` và `AllEntries_PlaceholdersAndLineBreaksMatch` (Task 2).
4. **Reset Save rồi mở lại game** phải về tiếng Anh, không còn dấu vết ngôn ngữ cũ ở chỗ khác (Localization không được tự lưu `PlayerPrefs`). Bắt bằng assert "không có Startup Selector" trong `Collections_ExistWithViAndEn` (Task 1), cộng `ResetSaveDataTests` cũ giữ xanh.
5. **Đổi ngôn ngữ khi đang mở trang** (Chọn đội…): giữ đường `CloseOpenPages()` rồi nạp lại scene như cũ. Bắt bằng `Menu_SwitchLanguage_ReloadsInEnglish` (Task 4) và test Menu cũ không sửa.

## Điều hướng agent

- **Đọc:** spec mục 6, `UI/Scripts/Text/UiText.cs`, `LocalizedText.cs`, `Core/Scripts/GameLanguage.cs`, `Core/Scripts/StoryScript.cs`, `Boot/Scripts/GameBootstrap.cs` (đoạn `Awake` tới `LoadScene`), `Editor/ProjectSetup.cs` (`EnglishNames`, `FillEnglishNames`, bảng gieo có cột `Name`/`NameEn`, `RelabelIfOld`), `Editor/AndroidBuild.cs` và `Editor/WebGLBuild.cs` (`Problems`), `Tests/UiTextTests.cs`, `Tests/HardcodedTextTests.cs`, `Tests/SceneTextAsserts.cs`.
- **Lesson:** `Grep "#ui\|#script\|#process\|#scene-prefab" docs/lessons/lesson.md -A 4`; nhất là L-071 (`SetKey` không vẽ lại), L-065 (Text do View ghi không gắn `LocalizedText`), L-053 (rò ngôn ngữ giữa test), L-037 (`ProjectSetup.Run` trước test scene), L-068 (target WebGL làm test đỏ giả).
- **Package:** dùng skill `unity:unity-package-management` để thêm package ([unity-workflow](../../guides/unity-workflow.md) dòng "Thêm / xoá / đổi package"). Gọi API Localization chưa chắc thì đọc mã trong `Library/PackageCache/com.unity.localization@*` (L-004), không đoán.

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 Package + bảng UI + `GameText` (có điểm thử) | `Packages/manifest.json`, `Assets/_Project/Localization/**`, `Core/Scripts/GameText.cs`, `Core.asmdef`, `Editor/LocalizationMigration.cs`, tests |
| 2 Bảng Names + Story | `Editor/LocalizationMigration.cs`, `Localization/Tables/**`, `Tests/LocalizationTablesTests.cs`, `Tests/LocalizationMigrationTests.cs` |
| 3 Boot + `UiText` đọc bảng + đóng gói khi build | `GameBootstrap.cs`, `UiText.cs`, `AndroidBuild.cs`, `WebGLBuild.cs`, cài đặt Addressables, tests |
| 4 SO + truyện đọc bảng | 11 script SO, `StoryScript.cs`, `StoryPlayerPopup.cs`, `StoryBattlePage.cs`, `StoryRegularsPage.cs`, tests |
| 5 Xoá dữ liệu cũ, chuyển test | `UiText.*.cs` (xoá), SO (xoá ô), `GameLanguage.cs`, `ProjectSetup.cs`, script migration (xoá), tests |
| 6 Kiểm thật + docs | build WebGL/Android, ảnh chụp, `docs/**` theo spec 6.10 |

Các task chạy **nối tiếp** (cùng chạm bảng và `GameText`); không chạy song song.

## Chia phiên 🔨

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **L-a** | 1, 2, 3 | Sonnet 5.5 high | có | **Sau Task 1:** test `GameTextTests` xanh trong EditMode = nạp đồng bộ chạy được. Đỏ thì dừng, báo 🧭 + 🎨 (spec 6.3). **Cuối phiên:** EditMode + PlayMode xanh hết, game chạy y cũ nhưng chữ UI đã đọc từ bảng. |
| **L-b** | 4, 5, 6 | Sonnet 5.5 high | có (build WebGL/Android) | **Sau Task 5:** grep không còn `GameLanguage.Pick`, `_displayNameEn`, `TextVi`, `UiText.AllEntries`. **Cuối phiên:** EditMode + PlayMode xanh, ảnh VI/EN, bản WebGL chạy local, số đo dung lượng. |

---

### Task 1: Package, bảng `UI`, `GameText` (điểm thử nạp đồng bộ)

**Files:**
- Modify: `Packages/manifest.json` (qua skill package), `Assets/_Project/Core/Scripts/BunDauPeo.Core.asmdef` (+ `Unity.Localization`, + `Unity.ResourceManager` nếu compile đòi)
- Create: `Assets/_Project/Core/Scripts/GameText.cs`, `Assets/_Project/Editor/LocalizationMigration.cs`, `Assets/_Project/Localization/` (do script tạo)
- Test: `Assets/_Project/Tests/GameTextTests.cs`, `Assets/_Project/Tests/LocalizationTablesTests.cs`, `Assets/_Project/Tests/LocalizationMigrationTests.cs`

**Interfaces:**
- Produces:
  - `BunDauPeo.Core.GameText`: `static Task InitializeAsync()`, `static string Get(string table, string key)`, `static string Name(UnityEngine.Object asset, string field = "name")`, hằng `TableUi = "UI"`, `TableNames = "Names"`, `TableStory = "Story"`.
  - `BunDauPeo.EditorTools.LocalizationMigration`: `public static void Run()` (gọi lần lượt `EnsureSettings()`, `MigrateUi()`; Task 2 thêm `MigrateNames()`, `MigrateStory()`), `internal const string Root = "Assets/_Project/Localization"`.

- [x] **Step 1:** Thêm `com.unity.localization` bằng skill `unity:unity-package-management`. Kiểm `Packages/manifest.json` có dòng mới và `packages-lock.json` có `com.unity.addressables`. Ghi phiên bản vào báo cáo.
- [x] **Step 2: Viết test đỏ.**
  - `LocalizationTablesTests.Collections_ExistWithViAndEn`:
    - `LocalizationEditorSettings.GetStringTableCollection` cho `"UI"`, `"Names"`, `"Story"` khác null;
    - mỗi collection có bảng cho `vi` và `en`;
    - `LocalizationSettings` (asset của dự án) không có Startup Locale Selector nào.
  - `GameTextTests.Get_FollowsLanguage_EnglishEmptyFallsBack`: dùng key thật `common.close` (hoặc key `common.*` có sẵn): Vi trả chữ Việt, En trả chữ Anh; với một dòng `en` rỗng thì trả `vi` (dùng helper `internal static string Pick(string vi, string en)` trong `GameText`, test qua `InternalsVisibleTo` sẵn có của Core, nếu không có thì test thẳng `Pick`).
  - `GameTextTests.Get_UnknownKey_ShowsHash`: `GameText.Get("UI", "x.missing") == "#x.missing"`.
  - `LocalizationMigrationTests.UiTable_MatchesUiTextEntries`: mọi `(key, vi, en)` trong `UiText.AllEntries` bằng đúng dòng trong bảng `UI` (so từng ký tự), và số dòng bằng nhau.
- [x] **Step 3:** Chạy `unity test ... --filter GameTextTests` và hai lớp kia. Kỳ vọng FAIL (compile lỗi hoặc collection null).
- [x] **Step 4: Viết `LocalizationMigration`.**
  - `EnsureSettings()`: tạo `LocalizationSettings` (đặt làm active), Locale `vi` + `en`, 3 collection trong `Root/Tables`; bỏ mọi Startup Selector.
  - `MigrateUi()`: ghi `UiText.AllEntries` vào bảng `UI` (chuỗi giữ nguyên), tắt Smart cho từng dòng, `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets()`.
  - Chạy lại được nhiều lần; key trùng thì `throw`.
- [x] **Step 5: Viết `GameText`.**
  - `InitializeAsync` chờ `LocalizationSettings.InitializationOperation` rồi `StringDatabase.GetTableAsync(table, locale)` cho 3 × 2, giữ vào `Dictionary<(string table, Language), StringTable>`.
  - `Get` đọc dictionary. Thiếu bảng: `#if !UNITY_WEBGL || UNITY_EDITOR` thì nạp đồng bộ (`WaitForCompletion`) rồi giữ lại; WebGL thì trả `"#"+key` và `LogError` một lần cho mỗi key.
  - Locale lấy theo `GameLanguage.Code(GameLanguage.Current)`.
- [x] **Step 6:** `unity run ... LocalizationMigration.Run`, rồi chạy 4 test ở Step 2. Kỳ vọng PASS.
- [x] **Step 7 — ĐIỂM THỬ:** `GameTextTests` xanh trong EditMode chứng minh nạp đồng bộ chạy được trong Editor. Không xanh được thì **dừng phiên**, báo 🧭 + 🎨 kèm log; không tự đổi sang hướng khác.

### Task 2: Bảng `Names` và `Story`, bộ test bảng

**Files:**
- Modify: `Assets/_Project/Editor/LocalizationMigration.cs`
- Test: `Assets/_Project/Tests/LocalizationTablesTests.cs`, `Assets/_Project/Tests/LocalizationMigrationTests.cs`

**Interfaces:**
- Consumes: `LocalizationMigration.Run/EnsureSettings`, `GameText.TableNames/TableStory` (Task 1).
- Produces: `LocalizationMigration.MigrateNames()`, `MigrateStory()`. Và `internal static readonly (Type Type, string[] Fields)[] NamedTypes` (11 loại SO ở spec 6.5, mỗi loại kèm các trường `name`/`title`/`summary` nó có), dùng chung cho script và test.

- [x] **Step 1: Viết test đỏ** trong `LocalizationTablesTests`:
  - `AllEntries_HaveBothLanguages`: 3 bảng, mọi dòng `vi` và `en` không rỗng.
  - `AllEntries_PlaceholdersAndLineBreaksMatch`: tập `{n}` và số `\n` của `vi` bằng `en` (lấy logic từ `UiTextTests.AllEntries_PlaceholdersAndLineBreaksMatch`).
  - `AllEntries_SmartFormatOff`: không dòng nào `IsSmart`.
  - `UiKeys_FollowFormat`: mọi key `UI` khớp mẫu của `UiTextTests.AllEntries_KeysFollowFormat`.
  - `Names_EveryAssetHasKeys`: với mỗi `NamedTypes`, `AssetDatabase.FindAssets("t:"+Type.Name)` → mỗi asset có key `<asset.name>.<field>` cho từng field.
  - `Names_AssetNamesUnique`: tên file các asset ở trên không trùng nhau.
  - `Story_EveryScriptHasKeys`: mỗi `StoryScript` có `.title` và `.<i>.speaker`/`.<i>.text` cho i = 0..Count−1. Bảng `Story` không có key `<tên>.<i>` nào với i ≥ Count.

  Thêm vào `LocalizationMigrationTests`:
  - `NamesAndStory_MatchOldFields`: đọc ô cũ bằng `SerializedObject` (`_displayName`/`_displayNameEn`, `_title`/`_titleEn`, `_summary`/`_summaryEn`, `_titleVi`/`_titleEn`, `_lines[i].SpeakerVi/En`, `TextVi/En`), so với bảng (ô `en` rỗng thì kỳ vọng bằng `vi`).
- [x] **Step 2:** Chạy hai lớp test. Kỳ vọng FAIL ở các test `Names_*`, `Story_*`, `NamesAndStory_*`.
- [x] **Step 3:** Viết `MigrateNames()` và `MigrateStory()` theo spec 6.8 bước 3–4 (đọc bằng `SerializedObject`; `en` rỗng thì chép `vi` và `Debug.Log` một dòng `"[Localization] en trống: <key>"`). Gọi chúng trong `Run()`.
- [x] **Step 4:** `unity run ... LocalizationMigration.Run`, rồi chạy lại hai lớp. Kỳ vọng PASS. Chép danh sách `en trống` từ `migrate.log` vào báo cáo.

### Task 3: Boot chờ nạp bảng, `UiText` đọc bảng, đóng gói Addressables khi build

**Files:**
- Modify: `Assets/_Project/Boot/Scripts/GameBootstrap.cs`, `Assets/_Project/UI/Scripts/Text/UiText.cs`, `Assets/_Project/Editor/AndroidBuild.cs`, `Assets/_Project/Editor/WebGLBuild.cs`, cài đặt Addressables (qua code Editor hoặc `LocalizationMigration.EnsureSettings`)
- Test: test `Problems` sẵn có của build (`AndroidBuildTests`, test của `WebGLBuild`), `Assets/_Project/Tests/PlayMode/LocalizationPlayTests.cs` (mới)

**Interfaces:**
- Consumes: `GameText.InitializeAsync`, `GameText.Get`, `GameText.TableUi` (Task 1).
- Produces: `UiText.Get(string key)` (chữ ký không đổi), giờ trả `GameText.Get(GameText.TableUi, key)`. Thêm `internal static string AddressablesProblem()` (đặt chung một chỗ, ví dụ `Editor/BuildChecks.cs`), trả `null` khi đã bật đóng gói Addressables lúc build player; `AndroidBuild.Problems` và `WebGLBuild.Problems` thêm kết quả này.

- [x] **Step 1: Viết test đỏ.**
  - EditMode `BuildChecks_AddressablesBuiltWithPlayer`: `AddressablesProblem()` trả `null` với cài đặt của dự án.
  - PlayMode `LocalizationPlayTests.Boot_SavedVietnamese_TitleShowsVietnamese`: save bản đệm có `Language = "vi"` (theo cách các test PlayMode khác dựng save); vào Boot, chờ tới Tiêu đề, thì một `LocalizedText` của Tiêu đề có `Text.text == UiText.Get(key)`, chữ đó tiếng Việt và không bắt đầu bằng `#`.
- [x] **Step 2:** Chạy. Kỳ vọng FAIL.
- [x] **Step 3:** Bật "Build Addressables on Player Build" trong cài đặt Addressables bằng code Editor, rồi viết `AddressablesProblem()`.
- [x] **Step 4:** `GameBootstrap`: tách đoạn từ `LoadScene(_startScene)` ra một hàm `async`, `await GameText.InitializeAsync()` trước khi nạp scene. Lỗi thì `Debug.LogException` rồi vẫn nạp scene. Phần dựng service khác giữ nguyên thứ tự.
- [x] **Step 5:** `UiText.Get` gọi `GameText.Get`. Giữ `AllEntries`/`BuildTable` và các file `UiText.<Khu>.cs` tới Task 5 (test migration còn dùng).
- [x] **Step 6 — ĐIỂM DỪNG CUỐI PHIÊN L-a:** chạy **toàn bộ** EditMode rồi PlayMode. Kỳ vọng xanh hết (số test = trước phiên +13 EditMode, +1 PlayMode). Báo 🧭 kèm số test.

### Task 4: SO và truyện đọc bảng

**Files:**
- Modify: 11 script SO ở spec 6.5, `Assets/_Project/Core/Scripts/StoryScript.cs`, `Assets/_Project/UI/Scripts/StoryPlayerPopup.cs`, `StoryBattlePage.cs`, `StoryRegularsPage.cs` (và chỗ nào khác compile báo)
- Test: `Assets/_Project/Tests/LocalizedNameTests.cs`, `Assets/_Project/Tests/PlayMode/LocalizationPlayTests.cs`

**Interfaces:**
- Consumes: `GameText.Name`, `GameText.Get`, `GameText.TableStory`.
- Produces: thuộc tính SO giữ tên cũ (`DisplayName`, `Title`, `Summary`), giờ đọc bảng. `StoryScript.Title`, `StoryScript.Speaker(int index)`, `StoryScript.Text(int index)`, `StoryScript.Portrait(int index)` (hoặc `this[i].Portrait`). `StoryPlayback.Index` không đổi.

- [x] **Step 1: Viết lại test (đỏ)** trong `LocalizedNameTests`:
  - `LocalizedNames_AllCatalogAssetsHaveEnglish`: duyệt asset theo catalog như cũ, kiểm `GameText.Name(asset)` với `Language.En` không rỗng và không bắt đầu bằng `#`.
  - `LocalizedNames_CharactersAndDishesHaveNoDiacritics`: giữ luật cũ, đọc bằng `GameText.Name`.
  - `DisplayName_FollowsLanguage_AndFallsBack`: `DisplayName` của một nhân vật đổi theo `GameLanguage.Current`.

  Thêm PlayMode `Menu_SwitchLanguage_ReloadsInEnglish`:
  - vào Lobby ở Vi, mở Menu, bấm nút đổi ngôn ngữ bằng `UiDriver.Click`, chờ scene nạp lại;
  - một nhãn Menu bằng chữ `en` của key đó, tên một món trên màn bằng chữ `en` trong bảng `Names`.
- [x] **Step 2:** Chạy. Các test này **có thể xanh ngay**, vì bảng và ô cũ đang cùng dữ liệu (Task 2 đã so khớp). Task 4 chỉ đổi nguồn đọc: test phải xanh cả trước lẫn sau Step 3. Test đỏ thật cho việc đọc ô cũ là `NoLegacyBilingualFields` ở Task 5. Ghi lại test nào đỏ (nếu có) và lý do.
- [x] **Step 3:**
  - Đổi thuộc tính của 11 SO sang `GameText.Name(this[, field])`.
  - `StoryScript` đọc `GameText.Get(TableStory, $"{name}.title")`, `$"{name}.{i}.speaker"`, `$"{name}.{i}.text"`.
  - Chỗ gọi `line.Speaker`/`line.Text` đổi sang `script.Speaker(playback.Index)`/`script.Text(playback.Index)`.
  - Ô cũ **chưa xoá**.
- [x] **Step 4:** Chạy `LocalizedNameTests`, `LocalizationTablesTests`, test truyện (`grep -l Story Tests/*.cs`), PlayMode `LocalizationPlayTests`. Kỳ vọng PASS.

### Task 5: Xoá dữ liệu cũ, chuyển test

**Files:**
- Delete: 13 file `Assets/_Project/UI/Scripts/Text/UiText.<Khu>.cs`, `Assets/_Project/Editor/LocalizationMigration.cs`, `Assets/_Project/Tests/LocalizationMigrationTests.cs`. Xoá bằng `AssetDatabase.DeleteAsset` hoặc `git rm` cả file lẫn `.meta` tương ứng; không sửa nội dung `.meta`.
- Modify: `UiText.cs` (bỏ `AllEntries`, `BuildTable`, `_table`, `_all`), 11 script SO + `StoryScript.cs` (xoá ô chữ), `Core/Scripts/GameLanguage.cs` (xoá `Pick`), `Editor/ProjectSetup.cs` (xoá `EnglishNames`, `FillEnglishNames`, cột tên của bảng gieo, gieo thoại, `RelabelIfOld` nếu chỉ dùng cho ô tên).
- Test: `UiTextTests.cs`, `GameLanguageTests.cs`, `StationUpgradeLabelTests.cs`, `HardcodedTextTests.cs`, `SceneTextAsserts.cs`, `NotifyRuleTests.cs`, `TitleSceneTests.cs`, mới `Tests/TableKeys.cs`.

**Interfaces:**
- Consumes: mọi thứ ở Task 1–4.
- Produces: `BunDauPeo.Tests.TableKeys`: `internal static IReadOnlySet<string> Ui` (và `Of(string table)`), đọc key từ `SharedData` của collection.

- [x] **Step 1: Chuyển test trước khi xoá code.**
  - `UiTextTests`: bỏ `AllEntries_HaveBothLanguages`, `AllEntries_PlaceholdersAndLineBreaksMatch`, `AllEntries_KeysFollowFormat`, `BuildTable_DuplicateKey_Throws`; 9 test còn lại đọc key qua `TableKeys.Ui` và chữ qua `UiText.Get`.
  - `SceneTextAsserts`, `NotifyRuleTests`, `TitleSceneTests`: `UiText.AllEntries` đổi sang `TableKeys.Ui`.
  - `GameLanguageTests`: bỏ `Pick_EnglishEmpty_FallsBackToVietnamese`.
  - `StationUpgradeLabelTests`: bỏ 2 test `RelabelIfOld_*` cùng hàm; `SlotUpgrades_AreLabelledAsStations` đọc tên qua `GameText.Name` (vẫn giữ các `[TestCase]` sẵn có).
- [x] **Step 2: Viết test đỏ** `HardcodedTextTests.NoLegacyBilingualFields`: quét `Assets/_Project/**/*.cs` (trừ `HardcodedTextTests.cs`), không có `GameLanguage.Pick`, `_displayNameEn`, `_titleEn`, `_summaryEn`, `SpeakerVi`, `SpeakerEn`, `TextVi`, `TextEn`, `EnglishNames`, `UiText.AllEntries`. Mở rộng `UiAndBuilders_HaveNoHardcodedVietnamese` sang các script SO của `NamedTypes` và `StoryScript.cs`. Chạy: FAIL.
- [x] **Step 3:** Xoá code và file theo danh sách Files. Sửa lỗi compile cho tới khi sạch.
- [x] **Step 4:** `ProjectSetup.Run()` (qua test như L-037) không còn ghi chữ. Chạy toàn bộ EditMode. Kỳ vọng xanh.
- [x] **Step 5 — ĐIỂM DỪNG:** `grep -rn "GameLanguage.Pick\|_displayNameEn\|TextVi\|UiText.AllEntries" Assets/_Project --include=*.cs` chỉ ra dòng trong `HardcodedTextTests.cs`. Đếm test so với lúc bắt đầu kế hoạch: EditMode **+5** test method (Task 1: +4, Task 2: +8, Task 3: +1, Task 5: −8 = −2 migration, −4 `UiTextTests`, −1 `Pick`, −2 `RelabelIfOld`, +1 `NoLegacy`), PlayMode **+2**. Số ca tính cả `[TestCase]` có thể lệch, báo số thật.

### Task 6: Kiểm thật, dung lượng, docs

**Files:**
- Modify: `docs/project/tech-stack.md`, `docs/guides/code-style.md`, `docs/decisions/decisions.md` (D-012, D-022), `docs/project/structure.md`, `docs/guides/unity-workflow.md` (theo spec 6.10; script migration đã xoá nên **không** thêm dòng lệnh migration).
- Ảnh: `docs/` theo chỗ chụp ảnh của luồng (16:9, 1920×1080).

- [x] **Step 1:** Chạy toàn bộ EditMode + PlayMode. Kỳ vọng xanh, số test như Task 5 Step 5.
- [x] **Step 2:** Chụp ảnh VI và EN: Tiêu đề, Lobby + Menu, một popup truyện, Hồ sơ khách. Kiểm không có `#` và không có chữ trống (đặt ngôn ngữ sau khi scene nạp, theo L-071).
- [x] **Step 3:** Build WebGL Development, chạy local theo [unity-workflow](../../guides/unity-workflow.md) mục WebGL (mẫu `PROJECT:BunDauPeoWeb`, L-067):
  - lần đầu mở: Tiêu đề có chữ tiếng Anh;
  - đổi sang tiếng Việt, F5: vẫn tiếng Việt;
  - Reset Save, F5: về tiếng Anh;
  - Console không có lỗi Localization/Addressables.

  Xong thì đưa target về Android theo L-068.
- [x] **Step 4:** Build Android Development (`AndroidBuild`), `Problems` trống. Đo dung lượng APK và WebGL trước/sau theo [performance.md](../../studio/performance.md). Ghi số vào báo cáo; vượt ngưỡng thì báo 🧭.
- [x] **Step 5:** Sửa docs theo spec 6.10:
  - `tech-stack.md`: dòng "Chữ / ngôn ngữ" có phiên bản Localization và Addressables;
  - `code-style.md` mục "Chữ hiển thị" và "Không hard code…";
  - D-012 "Superseded by D-022"; D-022 "bước 1 xong, thêm package …";
  - `structure.md`: thư mục `Localization/`, `Core` tham chiếu Localization;
  - `unity-workflow.md`: bước đóng gói Addressables khi build.
- [ ] **Step 6:** Báo cáo cuối kênh cho 📋 và 🧭: số test, phiên bản package, danh sách `en trống` (từ Task 2) để user dịch, số dung lượng, ảnh.
