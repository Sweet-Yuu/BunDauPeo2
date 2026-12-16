# Localization — chuyển hết chữ sang Unity Localization (D-022 bước 1): Thiết kế

- Ngày: 2026-12-16 · Kênh: 🎨 Nền UI · Spec Localization · Luồng: [Nền UI](../../studio/streams/ui-foundation.md) · Nhánh: `user/temp`
- Quyết định gốc: [D-022](../../decisions/decisions.md) (thay phần "bảng C# tự viết" của [D-012](../../decisions/decisions.md)).
- Trạng thái: **user duyệt 2026-12-16** ("Duyệt spec"), gồm cả các mục "(Designer đề xuất)".

## 1. Mục đích

User chốt D-022: mọi chữ người chơi thấy nằm trong String Table của package Unity Localization (vi, en), không nằm trong code hay trong ô chữ của ScriptableObject. Sau này người không đụng code cũng dịch hoặc thêm ngôn ngữ được. Đây là bước đầu tiên, làm trước hộp chọn ở Tiêu đề, DOTween và sửa hard code.

## 2. Mục tiêu / không làm / thất bại nếu

**Mục tiêu**
- Ba String Table Collection (`UI`, `Names`, `Story`), hai locale `vi` và `en`, chứa toàn bộ chữ hiện có:
  - `UI`: ~530 key của 13 file `UiText.*.cs`;
  - `Names`: tên, tiêu đề, tóm tắt của SO (11 loại, khoảng 82 file `.asset`);
  - `Story`: tiêu đề, người nói, lời thoại của 32 file `StoryScript`.
- Xoá bảng chữ trong code: dữ liệu trong 13 file `UiText.*.cs`, `ProjectSetup.EnglishNames`, mọi ô `_displayName`/`_displayNameEn`/`_title`/`_titleEn`/`_summary`/`_summaryEn` của SO, các ô `SpeakerVi/En`, `TextVi/En`, `_titleVi/En` của `StoryScript`, và `GameLanguage.Pick`.
- Người chơi thấy y như trước: cùng chữ, cùng ngôn ngữ đã chọn, đổi ngôn ngữ và Reset Save chạy như cũ, cả bản Android lẫn web.

**Không làm (thuộc bước sau của D-022 hoặc ngoài phạm vi)**
- Hộp chọn lần đầu ở Tiêu đề, DOTween, đưa `AccountBoxes`/`OnlineOverlay`/`WaitOverlay` thành prefab, màu/số hard code (bước 2–4).
- Không dựng lại scene, không đổi `TitleView` hay phần user sửa tay trong `Title.unity`.
- Không thêm ngôn ngữ thứ ba, không đổi font, không chuyển sang TextMeshPro.
- Chữ không phải của người chơi giữ nguyên trong code: `Debug.Log*`, công cụ Editor (menu, hộp thoại build, `ResetSaveData`…), `DevOverlay` (ngoại lệ của code-style), chữ quà do server gửi (`GiftData.Title`).

**Thất bại nếu** (dù test xanh)
- Có màn hiện `#key` hoặc chữ trống trên máy thật hoặc trên web.
- Bản web treo hoặc đứng ở Boot vì chờ nạp bảng.
- Mất chữ do user sửa tay (Tiêu đề) hoặc phải dựng lại scene.
- Bản dịch tiếng Anh bị đổi nội dung khi chuyển (phải giữ nguyên từng chữ, `\n` và `{n}`).

## 3. Ràng buộc

- Unity 6000.3.15f1, uGUI `Text` (không có TMP); Android + WebGL (itch.io).
- Thêm `com.unity.localization` (D-022). Package này kéo theo `com.unity.addressables`: **user đồng ý 2026-12-16** ("Đồng ý").
- WebGL không chờ đồng bộ được (`WaitForCompletion` không chạy trên web), nên bảng phải nạp bất đồng bộ trước khi màn đầu có chữ hiện lên.
- Assembly SO (`Characters`, `Combat`, `Restaurant`, `Gacha`) không thấy `UI`, chỉ thấy `Core`, nên chỗ đọc tên phải nằm ở `Core`.
- 45 file test EditMode/PlayMode đọc chữ qua `UiText`/`GameLanguage`. Test EditMode không qua Boot, nên đọc chữ trong Editor phải chạy đồng bộ.
- Luật dự án: không sửa tay `.asset`/`.meta`; chỉ 📋 commit; dữ liệu lưu chỉ qua `PlayerSave`/`SaveService` (D-005).

## 4. Các hướng đã cân

| Hướng | Cách làm | Đánh đổi |
|---|---|---|
| **1. Lớp mỏng (user chọn)** | Giữ `UiText.Get/Format/Decimal` và `LocalizedText`, bên trong đọc String Table. SO đọc tên qua hàm ở `Core`. | Không phải sửa 423 chỗ gọi trong 79 file, không dựng lại scene. Không dùng tính năng tự đổi chữ khi đổi ngôn ngữ của Localization (không cần, vì game nạp lại scene). |
| 2. Thay hết | Mỗi view giữ `LocalizedString`, nhãn scene dùng `LocalizeStringEvent`, xoá `UiText` | "Chuẩn Unity", không cần nạp lại scene. Nhưng phải sửa 79 file, viết lại builder, dựng lại 3 scene (mất phần user sửa tay ở Title), viết lại phần lớn test chữ. |
| 3. Hỗn hợp | Nhãn scene dùng `LocalizeStringEvent`, code vẫn đi qua `UiText` | Vẫn phải dựng lại scene, lợi ích ít hơn hướng 2. |

Tương tự cho cách chia bảng: **ba bảng (user chọn)**, hoặc mỗi khu một bảng (15 bảng, chỗ gọi phải nêu tên bảng), hoặc một bảng duy nhất (600+ dòng lẫn lộn).

## 5. User đã chốt (nguyên văn, 2026-12-16, kênh này)

| Câu hỏi | Trả lời |
|---|---|
| Cho Addressables (bắt buộc đi kèm Localization) vào dự án? | "Đồng ý" |
| Thoại truyện có chuyển sang String Table trong bước 1 không? | "Chuyển luôn" |
| Chia bảng chữ theo cách nào? | "A. Ba bảng" |
| Làm theo hướng nào? | "1. Lớp mỏng" |

## 6. Thiết kế

Những mục ghi **(Designer đề xuất)** là quyết định của 🎨, user sửa được khi duyệt spec.

### 6.1 Package và cài đặt

- `com.unity.localization` bản mới nhất mà Package Manager cho 6000.3; Addressables đi theo. Ghi phiên bản thật vào [tech-stack.md](../../project/tech-stack.md) (dòng "Chữ / ngôn ngữ") và thêm dòng "Đã thêm package" vào D-022.
- Asset cài đặt ở `Assets/_Project/Localization/`: `LocalizationSettings`, 2 Locale (`vi`, `en`), thư mục `Tables/` chứa 3 collection. Mọi asset này **tạo bằng script Editor** (6.8), không tạo tay.
- **(Designer đề xuất)** Không dùng `SelectedLocale` để chọn chữ, cũng không dùng Startup Locale Selector. `GameText` luôn truyền locale tường minh theo `GameLanguage.Current`, nên `GameLanguage` vẫn là nguồn duy nhất về ngôn ngữ đang dùng. Smart Format **tắt** cho mọi dòng, vì `{0}` do `string.Format` của `UiText.Format` lo như cũ.
- Bản build: Addressables phải được đóng gói khi build player (Android và WebGL). 🔨 bật "Build Addressables on Player Build" (hoặc gọi build Addressables trong `AndroidBuild`/`WebGLBuild`), và `AndroidBuild.Problems`/`WebGLBuild.Problems` báo lỗi nếu thiếu.

### 6.2 Bảng và quy ước key

| Bảng | Nguồn | Key | Ví dụ |
|---|---|---|---|
| `UI` | 13 file `UiText.*.cs` | giữ nguyên `khu.tên` viết thường | `account.guestplay_btn`, `mail.link_title` |
| `Names` | ô tên/tiêu đề/tóm tắt của SO | `<tên file asset>.<trường>`, trường ∈ `name`, `title`, `summary` | `char_bun_la.name`, `st_1_1.name`, `Dish_BunDauMamTom.name`, `<chương>.summary` |
| `Story` | `StoryScript` | `<tên file asset>.title`, `<tên file asset>.<chỉ số dòng>.speaker`, `<tên file asset>.<chỉ số dòng>.text` (chỉ số từ 0, theo thứ tự `_lines`) | `StageStory_st_1_1.0.text` |

- Tên file asset là id sẵn có của SO (catalog và save đều dùng). **Đổi tên file SO hay chèn/xoá dòng thoại thì phải đổi key theo**, có test bắt (6.9).
- Dòng chữ giữ nguyên `\n` (ký tự xuống dòng thật) và `{n}`.

### 6.3 Lớp đọc chữ `GameText` (assembly `Core`, mới)

```
public static class GameText
{
    public static Task InitializeAsync();                    // Boot gọi 1 lần: chờ Localization khởi tạo + nạp 3 bảng × 2 locale
    public static string Get(string table, string key);      // theo GameLanguage.Current
    public static string Name(UnityEngine.Object asset, string field = "name"); // Get("Names", $"{asset.name}.{field}")
}
```

- `Get` trả chữ của locale đang chọn. Bản `en` rỗng thì lùi về `vi` (giữ hành vi của `Pick`). Không có key, hoặc bảng chưa nạp trên WebGL: trả `"#" + key` và `LogError` một lần cho mỗi key, giống `UiText.Get` hiện nay.
- `InitializeAsync` giữ tham chiếu 6 `StringTable` đã nạp (bảng × locale), và `Get` đọc thẳng từ đó. Nạp cả hai locale ngay lúc khởi động, vì chỉ có 3 bảng nhỏ. Nhờ vậy đổi ngôn ngữ không phải chờ gì, và mọi lần gọi sau đó đều đồng bộ trên cả web.
- Trong Editor (EditMode test, builder dựng scene) và trên Android, khi bảng chưa nạp thì `Get` được nạp đồng bộ. **Task 1 của kế hoạch là bước thử để chứng minh điều này** trước khi chuyển dữ liệu. Thử không được thì 🔨 dừng, báo 🧭 và 🎨, không tự đổi hướng.
- `Core.asmdef` thêm tham chiếu `Unity.Localization` (+ `Unity.ResourceManager` nếu cần). Các assembly khác không tham chiếu Localization trực tiếp.

### 6.4 `UiText`, `LocalizedText`, builder

- `UiText.Get(key)` → `GameText.Get("UI", key)`. `Format` và `Decimal` giữ nguyên (vi dùng dấu phẩy thập phân). Xoá `AllEntries`, `BuildTable` và 13 file `UiText.<Khu>.cs`; `UiText.cs` còn lại vài dòng.
- `LocalizedText` không đổi (vẫn gọi `UiText.Get` trong `OnEnable`). Builder `NewLabel`/`AddLabel`/`NewText` không đổi. 240 component trong scene giữ nguyên key, **không dựng lại scene**.
- Các lớp `*ViewText` (`MenuViewText`, `CombatViewText`…) không đổi.
- Thêm key mới về sau: thêm dòng vào bảng `UI` qua cửa sổ Localization Tables (hoặc script Editor), không sửa code.

### 6.5 ScriptableObject

- 11 loại SO (`CharacterDefinition`, `SkillDefinition`, `EnemyDefinition`, `StageDefinition`, `ChapterDefinition`, `GachaBannerDefinition`, `CustomerDefinition`, `DishDefinition`, `FurnitureDefinition`, `IconicCustomerDefinition`, `UpgradeDefinition`; 🔨 dò lại bằng grep `_displayNameEn|_titleEn|_summaryEn`). Xoá các ô chữ; thuộc tính giữ tên cũ: `DisplayName => GameText.Name(this)`, `Title => GameText.Name(this, "title")`, `Summary => GameText.Name(this, "summary")`. Như vậy chỗ gọi không đổi.
- `StoryScript`:
  - `Line` chỉ còn `Portrait`.
  - `Title => GameText.Get("Story", $"{name}.title")`.
  - Thêm `Speaker(int index)` và `Text(int index)`.
  - Chỗ gọi `line.Speaker`/`line.Text` (`StoryPlayerPopup`, `StoryBattlePage`) đổi sang dùng chỉ số (`StoryPlayback.Index`).
- **(Designer đề xuất)** `ProjectSetup` không ghi chữ nữa: xoá `EnglishNames`, `FillEnglishNames`, cột tên vi/en của các bảng gieo dữ liệu, phần gieo dòng thoại, và hàm đổi nhãn cũ (`RelabelIfOld` cùng test của nó) nếu chỉ dùng để sửa ô tên. Asset đã có nên không mất gì. Từ nay thêm SO mới thì thêm dòng vào bảng `Names`/`Story`, và test (6.9) đỏ nếu quên.

### 6.6 Khởi động (cả WebGL)

1. `GameBootstrap.Awake` đặt `GameLanguage.Current` từ bản đệm như hiện nay.
2. Trước `SceneManager.LoadScene(_startScene)`, Boot `await GameText.InitializeAsync()` (`Awake` chạy đồng bộ, nên 🔨 tách phần nạp scene ra hàm async hoặc coroutine). Scene Boot không có chữ nên người chơi không thấy chữ sai.
3. Nạp lỗi thì `LogError` và vẫn vào Tiêu đề (chữ hiện `#key`), không treo Boot. Có PlayMode test cho đường thường (6.9).
4. Test PlayMode vào game qua `BootToLobby()` nên tự đi qua bước 2. Test EditMode dùng đường nạp đồng bộ của Editor (6.3).

### 6.7 Đổi ngôn ngữ và Reset Save

- **Đổi ngôn ngữ** (Menu ở hub, `DevOverlay`) giữ nguyên: `LanguageSwitcher` → `GameSession.SetLanguage` lưu `PlayerSave.Language`, đặt `GameLanguage.Current`, rồi nạp lại scene. Vì hai locale đã nạp sẵn nên không phải chờ thêm.
- **Reset Save** giữ nguyên D-005: xoá `PlayerSave.Language`, `Resolve("")` trả tiếng Anh. Localization không lưu gì riêng (không dùng `PlayerPrefs` của Locale Selector), nên Reset vẫn xoá đủ.
- `OnlineStartup` (đặt `Resolve("")`), `ApplyLanguage`, `LanguageReset` của Editor giữ nguyên.

### 6.8 Chuyển dữ liệu (một lần, bằng script Editor)

- Script `LocalizationMigration` (assembly Editor), chạy bằng `unity run . -- -executeMethod BunDauPeo.EditorTools.LocalizationMigration.Run`, Editor đóng:
  1. Tạo `LocalizationSettings`, 2 Locale và 3 collection nếu chưa có.
  2. Bảng `UI`: chép từ `UiText.AllEntries`.
  3. Bảng `Names`: tìm mọi asset của các loại SO ở 6.5 (`AssetDatabase.FindAssets("t:<Type>")`) và đọc ô chữ cũ bằng `SerializedObject`.
  4. Bảng `Story`: làm tương tự với `StoryScript`.
  5. Tắt Smart Format cho mọi dòng, lưu asset.
- Chạy lại nhiều lần vẫn cho cùng kết quả (ghi đè dòng). Gặp key trùng thì dừng và báo lỗi. Ô `en` rỗng thì chép `vi` sang `en` (giữ đúng thứ người chơi đang thấy) và in danh sách để đưa vào báo cáo cuối kênh cho user dịch sau.
- **Thứ tự bắt buộc:** chạy script → test so khớp (bảng == dữ liệu cũ) xanh → rồi mới xoá dữ liệu cũ. Script và test so khớp xoá cùng với dữ liệu cũ, không để code chết.

### 6.9 Test

Thay `UiTextTests` bằng `LocalizationTablesTests` (EditMode, đọc collection qua API Editor của Localization, không phụ thuộc runtime):

| Test mới | Kiểm |
|---|---|
| `Collections_ExistWithViAndEn` | 3 collection tồn tại, mỗi cái có bảng `vi` và `en` |
| `AllEntries_HaveBothLanguages` | mọi dòng của 3 bảng có `vi` và `en` không rỗng |
| `AllEntries_PlaceholdersAndLineBreaksMatch` | `{n}` và `\n` khớp giữa vi và en (3 bảng) |
| `AllEntries_SmartFormatOff` | không dòng nào bật Smart |
| `UiKeys_FollowFormat` | key `UI` đúng mẫu `khu.tên` |
| `Names_EveryAssetHasKeys` | mọi asset của các loại SO ở 6.5 có key cho từng trường |
| `Names_AssetNamesUnique` | tên file các SO có chữ không trùng nhau |
| `Story_EveryScriptHasKeys` | mọi `StoryScript` có `title` và `speaker`/`text` cho từng dòng, không thừa dòng |

- **Chuyển từ `UiTextTests` sang đọc bảng `UI`** (giữ ý nghĩa): `CharacterUpgradableLabels_MeanStarUp_BothLanguages`, `Get_FollowsCurrentLanguage_AndUnknownKeyShowsHash`, `Decimal_CommaInVietnamese_DotInEnglish`, `MissionKeys_ExistInBothLanguages`, `FurnitureKeys_ExistInBothLanguages`, `AccountKeys_ExistInBothLanguages`, `MailKeys_ExistInBothLanguages`, `AccountEnglishLongest_FitsBoxes`, `EnglishLongest_FitsBoxes` (9 test).
- **Bỏ** (do bảng mới thay thế): `AllEntries_*` ×3 cũ, `BuildTable_DuplicateKey_Throws` (collection tự cấm trùng), `GameLanguageTests.Pick_EnglishEmpty_FallsBackToVietnamese` (chuyển thành test `GameText` bên dưới).
- **`GameTextTests` (mới, 2):** `Get_FollowsLanguage_EnglishEmptyFallsBack`, `Get_UnknownKey_ShowsHash`.
- **Chỗ dùng `UiText.AllEntries` trong test khác** (`SceneTextAsserts`, `NotifyRuleTests`, `TitleSceneTests`) đổi sang helper `TableKeys.Ui` (assembly Tests, đọc key từ collection).
- **`LocalizedNameTests`** (3) viết lại theo `Names`: còn đủ tiếng Anh, tên nhân vật/món tiếng Việt không dấu, `DisplayName` đi theo ngôn ngữ.
- **`HardcodedTextTests`:**
  - mở rộng phạm vi quét sang script SO ở 6.5 và `StoryScript`;
  - thêm `NoLegacyBilingualFields`: không còn `GameLanguage.Pick`, `_displayNameEn`, `TextVi`, `SpeakerEn`… trong `Assets/_Project` (trừ chính file test).
- **Test tạm `LocalizationMigrationTests`** (2: bảng `UI` == `UiText.AllEntries`; `Names` + `Story` == ô chữ cũ): sống từ lúc chạy script tới lúc xoá dữ liệu cũ.
- **PlayMode (mới, 2):** `Boot_SavedVietnamese_TitleShowsVietnamese` (Boot chờ nạp bảng rồi mới vào Tiêu đề); `Menu_SwitchLanguage_ReloadsInEnglish`. Các test cũ có `UseLanguage` (`ItchPlayTests`) giữ nguyên.
- **Số test dự kiến** (so với lúc bắt đầu): EditMode **+5**, gồm +8 bảng mới, +2 `GameText`, +1 `NoLegacy…`, −4 `UiTextTests` bỏ, −1 `Pick`, −1 `RelabelIfOld` nếu bỏ hàm; con số có thể lệch vì `[TestCase]` (L-012), 🔨 báo số thật. PlayMode **+2**. Mọi test cũ khác vẫn xanh.

### 6.10 Docs phải sửa (🔨 làm trong task tương ứng)

- `tech-stack.md`: dòng Localization + Addressables, kèm phiên bản.
- `code-style.md` mục "Chữ hiển thị":
  - chữ thêm vào bảng `UI`/`Names`/`Story` (không sửa code);
  - không dùng `LocalizeStringEvent`/`LocalizedString` (đi qua `UiText`/`GameText`);
  - đổi tên file SO thì đổi key;
  - bỏ dòng `_displayNameEn`/`EnglishNames`.
  
  Mục "Không hard code…" bỏ chữ "đang chuyển".
- `decisions.md`: D-012 → "Superseded by D-022 (Localization)"; D-022 ghi "bước 1 xong" cùng package đã thêm.
- `structure.md`: thêm thư mục `Assets/_Project/Localization/` và cho biết `Core` có tham chiếu Localization.
- `unity-workflow.md`: thêm một dòng về lệnh chạy migration (xoá dòng này khi xoá script) và bước đóng gói Addressables khi build.

### 6.11 Chỗ giao nhau với bước 2–4

- Bước 2 (hộp Tiêu đề) thêm chữ mới thì thêm vào bảng `UI`, theo `NewLabel`/`LocalizedText` như cũ.
- Bước 4 (prefab `AccountBoxes`…) dùng `LocalizedText` trên prefab. Không cần đổi gì ở Localization.

## 7. Để lại cho người làm (🔨)

- Thư mục con và tên file asset cụ thể dưới `Assets/_Project/Localization/`.
- Cách bật đóng gói Addressables khi build (cài đặt hay code), miễn là `*.Problems` bắt được khi thiếu.
- Hàm nạp đồng bộ trong Editor dùng API nào (runtime `WaitForCompletion` hay `LocalizationEditorSettings`), miễn Task 1 chứng minh được.
- Tên helper test (`TableKeys`…) và vị trí.

## 8. Rủi ro

- **Nạp đồng bộ trong EditMode** là giả định lớn nhất. Task 1 thử trước khi làm gì khác (6.3).
- **Addressables và WebGL:** quên đóng gói thì bản web không có chữ. Có `Problems` chặn và bước kiểm bản web thật trong kế hoạch.
- **Key theo tên file:** đổi tên asset làm mất chữ. Có test `Names_EveryAssetHasKeys`/`Story_EveryScriptHasKeys` bắt.
- **Dung lượng build** tăng do Localization và Addressables: đo theo [performance.md](../../studio/performance.md) ở phiên cuối.
