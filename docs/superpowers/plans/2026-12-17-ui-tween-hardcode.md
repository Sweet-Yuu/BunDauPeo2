# D-022 bước 3 + 4 — DOTween cho hiệu ứng UI, bỏ hard code: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách thực thi, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để tick khi xong. **Kế hoạch không có bước commit** (chỉ 📋 Thư ký commit).

**Goal:** Mọi hiệu ứng UI viết tay chạy bằng DOTween với thông số trong `UiTuning`; 17 hộp ở Quán có hiện/ẩn; `OnlineOverlay`/`WaitOverlay` thành prefab; màu UI vào `UiPalette`; chữ Anh viết cứng vào String Table và có test bắt; hết hard code theo spec. Người chơi thấy y như cũ, trừ 3 điểm user đã duyệt (spec mục 6).

**Architecture:** Hai ScriptableObject mới trong `UI/Resources` (`UiTuning` cho thời gian/độ mạnh/easing/bố cục, `UiPalette` cho màu), đọc qua `.Current` có cache như `PopupTweenSettings.Load()`; không sửa scene để gắn tham chiếu. Lớp tĩnh `UiTween` bọc API lõi DOTween (module `.cs` không gọi được từ asmdef). Trận dùng tween `UpdateType.Manual` do `BattleView` tua bằng đồng hồ trận, nên tạm dừng và x2 giữ nguyên. Popup ở Quán: component `PopupMotion` trên gốc + hàm đóng chung `PopupMotion.Close`.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI, DOTween (`Assets/Plugins/Demigiant`, chỉ `DOTween.dll`), Unity Localization (bảng `UI`), Test Framework, CLI `unity`.

**Spec:** [2026-12-17-ui-tween-hardcode-design](../specs/2026-12-17-ui-tween-hardcode-design.md) (user duyệt 2026-12-17). "Spec 4.1 E5" = mục 4.1, dòng E5 của spec. Số trong SO lấy đúng bảng spec, không tự chọn.

## Global Constraints

- Nhánh `user/temp`, checkout chung `D:\Unity\BunDauPeo`. Không tạo nhánh, không checkout nhánh khác. Khoá Unity do 🧭 Nền UI cấp.
- **Không đụng:** `Assets/Settings/UniversalRP.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/*`, `Assets/_Project/Scenes/New Animator Controller.controller`, `Assets/Resources/PerformanceTest*`, `.vscode/`, `test-results.xml`, Combat 2. Không hoàn nguyên file nào không phải của task (L-080).
- **Không chạy `TitleSceneBuilder`** (trực tiếp hay gián tiếp). **Không dựng lại cả scene** (`Rebuild Restaurant/Battle Scene`): scene chỉ vá tại chỗ bằng hàm Editor chạy lại được (L-079). Trước và sau mỗi lần vá scene: lưu `git diff --stat` + danh sách object/component bị vá vào `C:\Users\Admin\AppData\Local\Claude-Data\claude_pzs8sxrjxfjjc\side-session-notes\local_eccbe79d-a26f-47c4-a752-6fcb682aefb2\`, rồi so sánh: chỉ được có phần đã định.
- Không sửa/xoá tay `.meta`, `.unity`, `.prefab`, `.asset`; asset tạo/sửa bằng script Editor. Không đọc/grep `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (L-081; ghi câu này vào prompt mọi subagent).
- DOTween: chỉ API lõi; hàm của module (`DOFade`, `DOColor`, `DOAnchorPos`, `DOFillAmount`…) viết bằng `DOTween.To` trong `UiTween`. Tween UI ngoài trận: `SetUpdate(true)`, `SetLink(go)`, `SetTarget(...)`. Tween trận: `SetUpdate(UpdateType.Manual)`. Thời gian ≤ 0 → đặt giá trị cuối ngay. Tra chữ ký ở `Assets/Plugins/Demigiant/DOTween/DOTween.XML`, không đoán.
- GC (performance.md, L-044): không tạo tween, chuỗi, closure trong `Update`; vòng lặp vô hạn tạo một lần khi hiện, kill khi ẩn. Restaurant đứng yên 0 B/khung.
- Mỗi MonoBehaviour ở file cùng tên class (L-076); scene/prefab không có `!u!115`. Đổi/bỏ thành viên private: grep `"<tên>"` trong `Tests/` trước (L-078). View dùng lại nhớ mặc định bằng cờ `bool` (L-070).
- Chữ mới vào bảng `UI` bằng hàm Editor theo mẫu `TitleFirstRunSetup.AddSwitchKey` (vi + en). Chữ mới gán font `UiFont.Load()` (L-075).
- Test: không `[TestCase]` (L-012); không `.GetResult()`/`.Wait()` (L-072); bấm bằng `UiDriver` qua raycast thật (L-036); chụp xong chờ 1–2 khung (L-058); đặt `GameLanguage.Current` thì `TearDown` trả `Language.Vi`.
- Sau mỗi task: Console không lỗi compile hay warning mới; `git status --short` chỉ có file của task (cộng file user ở trên).

### Lệnh dùng chung

`unity status` **thành một lệnh riêng** trước mọi lệnh batch (L-020). Lệnh batch cần Editor đóng. Editor target **Android** (target WebGL làm 2 test Mail đỏ, đúng D-021).

```bash
unity test . --mode EditMode --output ../../bdp_BunDauPeo/tests.xml --timeout 600 -- -logFile ../../bdp_BunDauPeo/tests.log
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
unity run . -- -executeMethod BunDauPeo.EditorTools.<Lớp>.<Hàm> -logFile ../../bdp_BunDauPeo/run.log
```

Lọc: `--filter <TênLớp>` (kiểm bằng `unity test -h`). **Số gốc:** EditMode 2036 (2035 đạt, 1 skip), PlayMode 125 (114 đạt, 11 skip), 0 đỏ.

## Review Focus

1. **Đóng hộp rồi mở hộp khác ngay** (hàng đợi `StoryUnlockPresenter`, Thông báo → mở hộp đích): hộp sau không được bị hộp đang ẩn che hay chặn chạm. Bắt bằng `QuanPopup_CloseThenOpenAnother_NoBlock` (Task 5).
2. **Tạm dừng trận giữa lúc số bay/chớp/thanh máu đang chạy**, rồi bấm tiếp hoặc thoát trận: hiệu ứng đứng yên, không giật khi chạy tiếp; thoát trận không để tween treo trên view đã ẩn. Bắt bằng `Battle_Pause_FreezesEffects` (Task 2) và `BattleUnitView_Rebind_KillsOldTweens` (Task 2).
3. **Rung chồng rung** (nút bị chặn bấm liên tục, boss ra chiêu khi khung đang rung): vị trí gốc không trôi. Bắt bằng `Shake_ReturnsToOrigin_IgnoresOverlap` (Task 3).
4. **Đổi tab/đổi scene khi hộp đang ẩn dở**: hộp không kẹt nửa trong suốt khi mở lại. Bắt bằng `QuanPopup_ReopenDuringHide_ShowsFull` (Task 5).
5. **Đổi ngôn ngữ** sau khi chuyển chữ Anh vào bảng: nút Skill/Ultimate/OK!/tên tiền tệ vẫn ra đúng (hai bản giống nhau), không ra key thô. Bắt bằng `LocalizationTablesTests` có sẵn (key không trống) + `CurrencyName_ReadsTable` (Task 9).

## Điều hướng agent

- **Đọc:** spec mục 4–8; `UI/Scripts/PopupTween.cs`, `PopupTweenSettings.cs` (mẫu SO + Load); `Editor/ProjectSetup.cs` (`EnsurePopupTween`, `GetOrCreateAsset`); `Editor/AccountBoxesPrefabBuilder.cs` (mẫu prefab builder); `Editor/TitleFirstRunSetup.cs` (mẫu vá scene + thêm key).
- **Lesson:** `Grep "#ui\|#script\|#process\|#scene-prefab" docs/lessons/lesson.md -A 4`; nhất là L-036, L-044, L-046, L-047, L-058, L-070, L-075 … L-081.
- **Skill Unity:** prefab/scene/UI theo skill trong plugin Unity ([unity-workflow](../../guides/unity-workflow.md)); docs dự án thắng khi mâu thuẫn.

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 SO + `UiTween` | `UI/Scripts/UiTuning.cs`, `UiTween.cs`, `PopupTween.cs`, `UI/Resources/UiTuning.asset`, `Editor/ProjectSetup.cs`, `Tests/UiTuningTests.cs` |
| 2 Trận | `BattleView.cs`, `BattleUnitView.cs`, `Tests/BattleSceneTests.cs`, `Tests/CombatViewTextTests.cs`, `Tests/PlayMode/UiTweenPlayTests.cs` |
| 3 Rung, Gacha, số Coin, trượt | `FxLayer.cs`, `AudioPlayer.cs`, `BattleResultView.cs`, `BattleView.cs:355`, `GachaRevealView.cs`, `GachaTotalView.cs`, `RestaurantHud.cs`, `FurnitureWorldView.cs`, `PlaceController.cs`, `Restaurant.unity` (2 ô Gacha tự bỏ khi lưu), `Tests/FxAndCueTests.cs`, `UiTweenPlayTests.cs` |
| 4 Hiệu ứng còn lại + bố cục | `StageMapView.cs`, `TitleView.cs`, xoá `TitlePulse.cs`, `HubNav.cs`, `MailPage.cs`, `ProfilePopup.cs`, `WaitOverlay.cs`, `RestaurantView.cs`, `WalkPose.cs`, `PlaceController.cs`, `ResourceBarView.cs`, `Tests/UiTuningTests.cs` |
| 5 Popup Quán | `PopupMotion.cs` (mới), `PopupTween.cs`, 17 view sở hữu gốc (spec 5.2), `Editor/NavBarBuilder.cs`, `Editor/ProjectSetup.cs`, `Restaurant.unity`, tests |
| 6 Overlay prefab | `OnlineOverlay.cs`, `WaitOverlay.cs`, `WaitDriver.cs` (mới), `OnlineOverlayView.cs`, `WaitOverlayView.cs` (mới), `Editor/OverlayPrefabBuilder.cs` (mới), 2 prefab, tests |
| 7 Bỏ menu | `Editor/ProjectSetup.cs`, `docs/guides/asset-setup-manual.md`, test |
| 8 Bảng màu | `UiPalette.cs` (mới), `UI/Resources/UiPalette.asset`, ~30 file spec 4.3, `Editor/ProjectSetup.cs`, `Tests/UiTuningTests.cs` |
| 9 Chữ Anh | `CombatViewText.cs`, `GachaViewText.cs`, `RestaurantViewText.cs`, `GiftFormat.cs`, `Editor/BattleSceneBuilder.cs`, hàm vá `Battle.unity`, bảng `UI`, `Tests/HardcodedTextTests.cs`, test chuỗi cũ |
| 10 Docs, đo, kiểm cuối | docs spec mục 9, Sổ đo performance.md, ảnh 16:9 |

## Chia phiên 🔨

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **U-a** | 1, 2, 3, 4 | Opus 5.5 high (nhịp trận, đồng hồ Manual) | có | **Sau Task 2:** EditMode + PlayMode `--filter` các lớp trận xanh. **Cuối phiên:** EditMode 2043 (2042 đạt, 1 skip), PlayMode 128 (117 đạt, 11 skip), 0 đỏ; ảnh 16:9 Trận (lúc số bay), Gacha (lúc lóe), Lobby (lúc "+Coin" bay), Bản đồ (dấu màn kế); 🧭 cho user xem/thử cảm giác trước khi sang U-b. |
| **U-b** | 5, 6, 7 | Opus 5.5 high (đường đóng 17 hộp, vá scene) | có | **Sau Task 5:** PlayMode toàn bộ xanh (test cũ đóng hộp phải chờ). **Cuối phiên:** EditMode 2047 (2046 đạt), PlayMode 132 (121 đạt), 0 đỏ; ảnh 16:9 một hộp Quán đang mở, `WaitOverlay`, `OnlineOverlay` (so ảnh cũ: giống hệt); **dừng playtest:** user mở/đóng các hộp ở Quán. |
| **U-c** | 8, 9, 10 | Sonnet 5.5 high (chuyển máy móc theo bảng) | có (build WebGL) | **Cuối phiên = kết thúc:** EditMode 2051 (2050 đạt, 1 skip), PlayMode 132 (121 đạt, 11 skip), 0 đỏ; đo hiệu năng + dung lượng; báo cáo cuối kênh. |

Task 3 và Task 4 không chung file với Task 2 (trừ một dòng `BattleView.cs:355` của Task 3: làm sau Task 2), chạy subagent song song được nếu 🧭 muốn. Task 6, 7 độc lập với Task 5. Task 8 và 9 chung `CombatViewText.cs`/`GachaViewText.cs`: làm nối tiếp.

---

### Task 1: `UiTuning`, `UiTween`, asset

**Files:**
- Create: `Assets/_Project/UI/Scripts/UiTuning.cs`, `Assets/_Project/UI/Scripts/UiTween.cs`, `Assets/_Project/UI/Resources/UiTuning.asset` (qua hàm Editor)
- Modify: `Assets/_Project/UI/Scripts/PopupTween.cs`, `Assets/_Project/Editor/ProjectSetup.cs`
- Test: `Assets/_Project/Tests/UiTuningTests.cs`

**Interfaces:**
- Produces:
  - `public sealed class UiTuning : ScriptableObject` (namespace `BunDauPeo.UI`), `const string ResourcePath = "UiTuning"`, `static UiTuning Current` (cache; thiếu asset → `LogError` + `CreateInstance`; reset ở `SubsystemRegistration`). Các mục là `[Serializable]` class có `[Tooltip]` tiếng Việt, field `public` hoặc `[SerializeField]` + getter, **mặc định = số spec**:
    - `Battle`: `StrikeDistance` 60, `ActionSeconds` 0.6, `FastActionSeconds` 0.3, `StrikeEase` `OutSine`, `FloatRise` 90, `FloatLifeFactor` 1.5, `FloatFadeEase` `InQuad`, `WaveBannerSeconds` 1, `HpFillPerSecond` 2.5, `HitFlashSeconds` 0.25, `DeathFadeSeconds` 0.4.
    - `Shake`: `ShakePreset { float Amplitude; float Seconds; }` × `Default` (10; 0.2), `Deny` (8; 0.2), `BossSkill` (14; 0.3), `Lose` (12; 0.3); `Vibrato` (int, chọn để ~11 lần/s, spec 4.1 E8).
    - `Gacha`: `FlashSeconds` 1, `FlashPeak` 0.85, `FlashEase` `OutSine`, `PopSeconds` 0.35, `PopFromScale` 0.88, `PopEase` `OutQuad`, `TapDelaySeconds` 0.7, `IconInterval` 0.08.
    - `Restaurant`: `CoinFloatSeconds` 1, `CoinFloatRise` 90, `FurnitureSlideSeconds` 0.15, `FurnitureSlideEase` `InOutSine`, `WalkSeconds` 1.5, `StepsPerSecond` 2, `LiftPx` 6, `SwayDegrees` 6, `SquashAmount` 0.07, `BreatheAmount` 0.03, `BreathePerSecond` 0.35, `BounceLiftPx` 3, `BouncePerSecond` 1.6.
    - `StageMap`: `MarkerMinAlpha` 0.35, `MarkerHalfPeriod` 0.6667, `HintSeconds` 2.
    - `Title`: `PulseMinAlpha` 0.35, `PulseHalfPeriod` 0.8, `PulseEase` `InSine`.
    - `Wait`: `ShowAfterSeconds` 0.5, `SpinDegreesPerSecond` 360.
    - `Toast`: `ComingSoonSeconds` 2, `MailSeconds` 2.5, `CopiedSeconds` 2.
    - `Layout`: `StageNodeSize` 120, `StageLinkThickness` 14, `PlaceHudTopLimit` 176, `PlaceBuildRowLimit` 230, `ProfilePitch` 130, `ProfileCellSize` 120, `ProfilePad` 8, `NavBarHeight` 120, `ResourceSlotWidth` 175, `ResourceBarHeight` 76, `ResourceMargin` 20, `ResourceLobbyLeft` 460.
  - `public static class UiTween`: `Tween Fade(CanvasGroup g, float to, float seconds, Ease ease, bool manual = false)`, `Tween Alpha(Graphic g, float to, …)`, `Tween Color(Graphic g, Color to, …)`, `Tween Fill(Image i, float to, …)`, `Tween AnchorPos(RectTransform r, Vector2 to, …)`. Đều `SetTarget` vào chính đối tượng, `SetLink(go)`, `SetUpdate(manual ? UpdateType.Manual : UpdateType.Normal, true)`; `seconds ≤ 0` → đặt giá trị cuối, trả `null`.
  - `PopupTween`: phần mờ dùng `UiTween.Fade`; `box == null` → chỉ mờ (Show/Hide bỏ phần scale). Hành vi cũ giữ nguyên.
  - `ProjectSetup.EnsureUiTuning()`: `GetOrCreateAsset<UiTuning>("Assets/_Project/UI/Resources/UiTuning.asset", null)`; gọi trong `Run` cạnh `EnsurePopupTween`.

- [x] **Step 1: Viết test đỏ** `UiTuningTests`:
  - `UiTuning_AssetExists_MatchesApprovedValues`: `Resources.Load<UiTuning>("UiTuning")` khác null; assert từng số ở Interfaces (sai ≤ 1e-4) và từng `Ease`.
  - `Ease_StrikeNudge_MatchesSine`: t = 0, 0.1 … 1: `half = t < .5 ? 2t : 2(1−t)`; `DOVirtual.EasedValue(0, 1, half, Battle.StrikeEase)` ≈ `sin(πt)`.
  - `Ease_FloatFade_MatchesOneMinusTSquared`: `EasedValue(1, 0, t, FloatFadeEase)` ≈ `1 − t²`.
  - `Ease_GachaFlashAndPop_MatchOld`: lóe như nhích × `FlashPeak` ≈ `sin(πt)·0.85`; `EasedValue(0.88, 1, p, PopEase)` ≈ `Lerp(0.88, 1, 1 − (1−p)²)`.
  - `Ease_StageMarker_MatchesPingPong`: thời gian s = 0 … 2 bước 0.1: giá trị yoyo `Linear` từ 0.35 tới 1, nửa chu kỳ `MarkerHalfPeriod` ≈ `0.35 + 0.65·PingPong(1.5s, 1)`.
  - `Ease_TitlePulse_MatchesAbsCos`: s = 0 … 3.2: lượt đi `EasedValue(1, 0.35, x, InSine)`, lượt về `EasedValue(1, 0.35, 1 − x, InSine)` ≈ `0.35 + 0.65·|cos(πs/1.6)|`.
- [x] **Step 2:** `--filter UiTuningTests`: FAIL (compile).
- [x] **Step 3:** Cài các phần ở Interfaces; chạy `ProjectSetup.EnsureUiTuning` bằng `unity run`.
- [x] **Step 4:** `--filter UiTuningTests` PASS (6). `--filter PopupTween` (test bước 2) và `AccountBoxesPrefabTests` vẫn xanh. Toàn bộ EditMode: **2042** (2041 đạt, 1 skip).

### Task 2: Trận đánh (spec 4.1 E1–E7, 5.3)

**Files:**
- Modify: `Assets/_Project/UI/Scripts/BattleView.cs`, `Assets/_Project/UI/Scripts/BattleUnitView.cs`, `Assets/_Project/Tests/BattleSceneTests.cs` (`:371,394,399`), `Assets/_Project/Tests/CombatViewTextTests.cs` (`ActionSeconds_FastIsHalf`)
- Create: `Assets/_Project/Tests/PlayMode/UiTweenPlayTests.cs`

**Interfaces:**
- Consumes: `UiTuning.Current.Battle`, `UiTween` (`manual: true`).
- Produces: `BattleView.ActionSeconds(bool fast)` đọc `Battle.ActionSeconds/FastActionSeconds`. `BattleUnitView`: bỏ `Tick(float)`; `ApplyDelta(int)` khởi tween thanh máu (thời gian = |đích − hiện| / `HpFillPerSecond`, kill tween thanh cũ trước), chớp (`Color` từ màu chớp về màu gốc, `Linear`), chết (`Fade` về 0 rồi `blocksRaycasts = false`); `Bind`/`Hide` gọi `DOTween.Kill` cho `_hpFill`, `_body`, group, transform. `BattleView.Update` gọi `DOTween.ManualUpdate(dt, dt)` đúng một lần, sau khi tính `dt` (0 khi tạm dừng). Nhích, số bay, băng đợt: tween/`DOVirtual.DelayedCall` Manual; nhịp `_elapsed/_duration`, `Impact` ở `t ≥ 0.5` giữ nguyên.

- [x] **Step 1: Sửa test cũ:** `BattleSceneTests` tua bằng `DOTween.ManualUpdate(0.1f, 0.1f)` thay `view.Tick(...)`; `ActionSeconds_FastIsHalf` giữ nguyên assert (0.6 / 0.3 / một nửa).
- [x] **Step 2: Thêm assert đỏ vào test Bind hai lần có sẵn** (`BattleSceneTests.cs:390-400`, test L-070; không thêm test mới, gọi tắt `BattleUnitView_Rebind_KillsOldTweens` trong Review Focus): giữa hai lần `Bind`, gọi `ApplyDelta(-x)` trên quái đầu; sau `Bind` quái thứ hai → `DOTween.ManualUpdate(1, 1)` → `_hpFill.fillAmount` = tỉ lệ máu của quái mới, màu thân = màu gốc của quái mới, `CanvasGroup.alpha` = 1.
- [x] **Step 3: Viết test đỏ** PlayMode `UiTweenPlayTests.Battle_Pause_FreezesEffects`: vào trận như `LevelFlowPlayTests`, chờ một đòn trúng (có số bay hiện) → bật tạm dừng → ghi `anchoredPosition` số bay, `fillAmount`, màu thân → chờ 0.5 s thật → không đổi → bỏ tạm dừng → chờ hết đời số bay → số bay tắt.
- [x] **Step 4:** Cài theo Interfaces. Xoá `FlashSeconds/FadeSeconds/FillPerSecond/StrikeDistance/FloatRise/WaveBannerSeconds` const, `TickFloats`, `FloatText.Age/Life`.
- [x] **Step 5:** `--filter BattleSceneTests`, `CombatViewTextTests`, `BattleActionPanelTests` PASS; PlayMode `--filter UiTweenPlayTests` PASS; PlayMode lớp trận có sẵn xanh. Chơi thử 1 trận trong Editor: x2, tạm dừng, thắng/thua, AUTO.

### Task 3: Rung, Gacha, "+Coin", nội thất trượt (spec 4.1 E8–E12)

**Files:**
- Modify: `FxLayer.cs` (bỏ `ShakeRoutine`), `AudioPlayer.cs:126`, `BattleResultView.cs:61`, `BattleView.cs:355`, `GachaRevealView.cs`, `GachaTotalView.cs`, `RestaurantHud.cs`, `FurnitureWorldView.cs`, `PlaceController.cs:298,313,321` (tất cả trong `Assets/_Project/UI/Scripts/`); `Tests/FxAndCueTests.cs` nếu gọi `Fx.Shake` cũ
- Test: `Tests/PlayMode/UiTweenPlayTests.cs`

**Interfaces:**
- Consumes: `UiTuning.Current.Shake/Gacha/Restaurant`, `UiTween`.
- Produces: `Fx.Shake(RectTransform target, ShakePreset preset)` và `FxLayer.Shake(RectTransform, ShakePreset)`: `DOPunchAnchorPos(new Vector2(Amplitude, 0), Seconds, Vibrato, elasticity 1)` `SetUpdate(true)`; đang rung (`DOTween.IsTweening(target)` hoặc từ điển cũ) thì bỏ; xong (và `OnDisable`) trả vị trí gốc. Chỗ gọi: `AudioPlayer` → `Deny`, `BattleView` → `BossSkill`, `BattleResultView` → `Lose`. `FurnitureWorldView.Slide(int index, Vector2 offset, float seconds)` giữ chữ ký, thân dùng `DOLocalMove(Vector3.zero)` + `FurnitureSlideEase`, bỏ `Update`; `PlaceController` truyền `Restaurant.FurnitureSlideSeconds`. `GachaRevealView`: bỏ hai `[SerializeField]` `_flashSeconds`, `_tapDelaySeconds` (đọc `Gacha`), lóe = alpha `Yoyo` 2 lượt mỗi lượt `FlashSeconds/2` tới `FlashPeak`; thẻ `DOScale` từ `PopFromScale`; `ClearFlash` kill cả hai. `GachaTotalView`: `Sequence` `AppendCallback` + `AppendInterval(IconInterval)`, kill khi đóng. `RestaurantHud`: mỗi số "+Coin" một `AnchorPos`/`position` tween + `Alpha` `Linear`, tắt khi xong; bỏ `_floatAge/_floatStart/AnimateFloats`.

- [x] **Step 1: Viết test đỏ** PlayMode `Shake_ReturnsToOrigin_IgnoresOverlap`: Lobby, lấy một nút, ghi vị trí gốc → `Fx.Shake(rect, Deny)` hai lần liền → giữa chừng vị trí ≠ gốc → sau `Seconds + 0.1` s vị trí = gốc (sai ≤ 0.01).
- [x] **Step 2: Viết test đỏ** PlayMode `GachaReveal_FlashEnds_ClearAndFullSize`: mở Gacha, quay 1 lần (Gem cấp qua `DevOverlay` hoặc như test Gacha có sẵn) tới bước lộ thẻ → sau `FlashSeconds + 0.1` s: alpha của `_flash` = 0, `localScale` thẻ = 1.
- [x] **Step 3:** Cài theo Interfaces. Lưu `Restaurant.unity` qua hàm Editor (hoặc lần vá kế) để 2 ô Gacha cũ biến khỏi scene; so diff theo Global Constraints.
- [x] **Step 4:** PlayMode `--filter UiTweenPlayTests` PASS (3); `FxAndCueTests`, `GachaSceneTests`, `GachaRevealSequenceTests` xanh. PlayMode toàn bộ **128** (117 đạt, 11 skip; Task 2 +1, Task 3 +2).

### Task 4: Hiệu ứng còn lại, dáng đi, số bố cục (spec 4.1 E13–E19, 4.4)

**Files:**
- Modify (`Assets/_Project/UI/Scripts/`): `StageMapView.cs`, `TitleView.cs`, `HubNav.cs`, `MailPage.cs`, `ProfilePopup.cs`, `WaitOverlay.cs` (chỉ ô xoay, dựng bằng code tới Task 6), `RestaurantView.cs`, `WalkPose.cs`, `PlaceController.cs:173-175`, `ResourceBarView.cs:13`
- Delete: `Assets/_Project/UI/Scripts/TitlePulse.cs` (xoá bằng `AssetDatabase.DeleteAsset` để `.meta` đi theo)
- Test: `Tests/UiTuningTests.cs`

**Interfaces:**
- Consumes: `UiTuning.Current.StageMap/Title/Wait/Toast/Restaurant/Layout`, `UiTween`.
- Produces: dấu màn kế: một tween `Fade` lặp `Yoyo` `Linear` tạo khi dấu hiện, kill khi ẩn. Chữ Tiêu đề: tween `Alpha` lặp `Yoyo` `PulseEase` từ 1 xuống `PulseMinAlpha`; bận → kill, alpha 1; hết bận → tạo lại. Thông báo/hint/"Đã chép": `DOVirtual.DelayedCall(seconds, () => go.SetActive(false)).SetUpdate(true).SetLink(go)`, hiện lại thì kill cái cũ. Ô xoay: `DelayedCall(ShowAfterSeconds)` bật ô + chữ, rồi `DORotate(new Vector3(0,0,-360), 360/SpinDegreesPerSecond, RotateMode.FastBeyond360)` lặp vô hạn `Linear`; nhả chờ thì kill. `WalkPose` đọc số từ `UiTuning.Current.Restaurant` (giữ công thức). Số bố cục đọc từ `Layout`. Bỏ `Update` nào không còn việc.

- [x] **Step 1: Viết test đỏ** `UiTuningTests.UiScripts_HaveNoHandWrittenAnimation`: quét `Assets/_Project/UI/Scripts/**/*.cs` (bỏ chú thích như `HardcodedTextTests.CutComment`), cấm `Mathf.PingPong`, `Color.Lerp`, `WaitForSecondsRealtime`, `WaitForSeconds(`, `Mathf.Sin(`, `Mathf.Cos(`, `Mathf.MoveTowards(`, `IEnumerator`; cho phép trong `WalkPose.cs`, `RestaurantView.cs`, `UiFxBurst.cs`, `AudioPlayer.cs` (spec 4.1 "Giữ code"), mỗi file kèm lý do trong test.
- [x] **Step 2:** `--filter UiTuningTests`: FAIL, liệt kê đúng các file Task 4 còn phải sửa (Task 2, 3 đã sạch).
- [x] **Step 3:** Cài theo Interfaces. Grep `TitlePulse` trong `Tests/` trước khi xoá (L-078).
- [x] **Step 4:** EditMode toàn bộ **2043** (2042 đạt, 1 skip); PlayMode toàn bộ **128** (117 đạt, 11 skip), 0 đỏ. Chụp ảnh 16:9 theo điểm dừng U-a.

### Task 5: Popup ở Quán hiện/ẩn (spec 5.2, E20)

**Files:**
- Create: `Assets/_Project/UI/Scripts/PopupMotion.cs`
- Modify: view sở hữu 17 gốc (spec 5.2: `MenuView`, `EventPopup`, `AfkPopup`, chủ của `SmallConfirmRoot` (tìm từ `StageSelectSceneBuilder.cs:562`), `NotifyPopup`, `IconicIntroPopup`, `StoryUnlockPresenter`, `LevelUpPopupView`, `ProfilePopup`, `StaminaCapConfirm`, `GachaHistoryPopup`, `StoryPlayerPopup`, `MemoryGameScreen`, `WordleGameScreen`, `ConnectGameScreen`, cộng lớp cha chung nếu có: `MiniGameScreen`); `Editor/NavBarBuilder.cs` (`OverBar`), `Editor/ProjectSetup.cs` (`EnsurePopupMotion`), `Scenes/Restaurant.unity` (qua hàm); test PlayMode cũ đóng hộp rồi kiểm tra ngay
- Test: `Tests/PopupMotionTests.cs` (EditMode), `Tests/PlayMode/UiTweenPlayTests.cs`

**Interfaces:**
- Consumes: `PopupTween.Show/Hide` (box null → chỉ mờ, Task 1), `PopupTweenSettings.Load()`.
- Produces: `public class PopupMotion : MonoBehaviour` (`[RequireComponent(typeof(CanvasGroup))]`, `[SerializeField] RectTransform _box` có thể null): `OnEnable` → `PopupTween.Show(_box, group, settings)`; `bool IsOpen` (true từ `OnEnable` tới lúc bắt đầu đóng); `static void Close(GameObject root, Action done = null)`: có `PopupMotion` và `activeInHierarchy` → `IsOpen = false`, `PopupTween.Hide(..., () => { root.SetActive(false); done?.Invoke(); })`; ngược lại `SetActive(false)` + `done` ngay. `static bool IsOpen(GameObject root)` (không có component → `root.activeSelf`). `ProjectSetup.EnsurePopupMotion()`: mở `Restaurant.unity`, với 17 tên gốc: thiếu `CanvasGroup`/`PopupMotion` thì thêm, đặt `_box` (null cho `MemoryGameRoot`, `WordleGameRoot`, `ConnectGameRoot`, `StoryPlayerRoot`; `ProfileBox_PH_1500x800` cho `ProfilePopup`; `NotifyBox_PH_640x560` cho `NotifyPopup`; còn lại là con duy nhất), lưu scene; chạy lại không đổi gì. `NavBarBuilder.OverBar(RectTransform box)` thêm `CanvasGroup` + `PopupMotion` (builder gọi `OverBar` tự đặt `_box` sau khi dựng hộp con, hoặc `PopupMotion` tự tìm con đầu khi `_box` null và cờ `_fadeOnly` false: 🔨 chọn một, ghi vào báo cáo).

- [ ] **Step 1: Lập danh sách** (ghi vào thư mục ghi chú): với mỗi gốc, mọi chỗ `SetActive(false)` của gốc và mọi chỗ đọc `activeSelf`/`activeInHierarchy` của gốc để quyết định việc (grep trong view sở hữu + `HubNav`, `MenuBlocker`, `StoryUnlockPresenter`, `Playtest/`).
- [ ] **Step 2: Viết test đỏ** EditMode `PopupMotionTests.RestaurantScene_17Roots_HavePopupMotion`: mở `Restaurant.unity` như `RestaurantSceneTests.WithScene`; 17 tên có `PopupMotion` + `CanvasGroup`; 4 gốc kín màn có `_box` null, còn lại `_box` là con của gốc.
- [ ] **Step 3: Viết test đỏ** PlayMode: `QuanPopup_CloseThenOpenAnother_NoBlock` (mở Thông báo → đóng → mở hộp Hồ sơ ngay: `UiDriver` bấm trúng nút trong hộp Hồ sơ; sau `HideDuration + 0.05` s gốc Thông báo tắt); `QuanPopup_ReopenDuringHide_ShowsFull` (mở → đóng → mở lại sau 0.05 s → sau `ShowDuration + 0.05` s: gốc bật, `CanvasGroup.alpha` = 1, scale hộp = 1, `IsOpen` true).
- [ ] **Step 4:** Cài `PopupMotion`, sửa `PopupTween` nếu cần, đổi mọi chỗ ở danh sách Step 1 sang `PopupMotion.Close` / `PopupMotion.IsOpen`. Lưu diff trước → chạy `ProjectSetup.EnsurePopupMotion` → so diff (chỉ thêm 17 × 2 component). Chạy lại lần 2: `git diff` scene không đổi.
- [ ] **Step 5:** Sửa test PlayMode cũ đỏ vì gốc còn bật trong lúc ẩn: chờ `HideDuration` hoặc đọc `PopupMotion.IsOpen` (không đổi ý test). EditMode **2044** (2043 đạt); PlayMode **130** (119 đạt), 0 đỏ.

### Task 6: `OnlineOverlay`, `WaitOverlay` thành prefab (spec 4.2 H1, H2)

**Files:**
- Create: `Assets/_Project/UI/Scripts/OnlineOverlayView.cs`, `WaitOverlayView.cs`, `WaitDriver.cs`; `Assets/_Project/Editor/OverlayPrefabBuilder.cs`; `Assets/_Project/UI/Resources/OnlineOverlay.prefab`, `WaitOverlay.prefab` (qua builder)
- Modify: `Assets/_Project/UI/Scripts/OnlineOverlay.cs`, `WaitOverlay.cs`
- Test: `Tests/OverlayPrefabTests.cs` (EditMode), `Tests/PlayMode/UiTweenPlayTests.cs`

**Interfaces:**
- Produces: API tĩnh của `OnlineOverlay` và `WaitOverlay` **giữ nguyên chữ ký** (`ShowConnectFailed`, `ShowLost`, `ShowTooOld`, `ShowOtherDevice`, `Hide`, `IsShown`, `Watch`, `SetWaiting`, `IsWaiting`, `IsBlocking`, `IsSpinnerShown`, `SortingOrder`). `Build()` thay phần dựng bằng `Instantiate(Resources.Load<GameObject>(…))` + `DontDestroyOnLoad`; view giữ tham chiếu (`[SerializeField]`) tới dim, box, chữ, nút / blocker, ô xoay, nhãn. Thiếu prefab → `InvalidOperationException` như `AccountBoxes.cs:303`. Danh sách `Text` tĩnh xoá khi gốc bị huỷ (L-046). `WaitDriver` (public, file riêng) chứa phần Task 4 đã chuyển sang DOTween. `OverlayPrefabBuilder.Build()` dựng 2 prefab **đúng bố cục, cỡ, màu, font, sortingOrder cũ** (chép từ code dựng cũ, kể cả tên object `_PH_`); màu nằm trong prefab, không vào `UiPalette`.

- [ ] **Step 1: Viết test đỏ** EditMode `OverlayPrefabTests`: `OnlineOverlayPrefab_HasReferences_NoMissingScript`, `WaitOverlayPrefab_HasReferences_NoMissingScript` (theo mẫu `AccountBoxesPrefabTests`; đọc file prefab không có `!u!115`; Canvas `sortingOrder` = 1100 / 1099).
- [ ] **Step 2: Viết test đỏ** PlayMode: `WaitOverlay_ShowsSpinnerAfterDelay_AndSpins` (`SetWaiting(owner, true)` → trước `ShowAfterSeconds` ô xoay tắt; sau đó bật, góc z đổi giữa hai khung; `SetWaiting(owner, false)` → tắt hết); `OnlineOverlay_Prefab_ShowHide` (`ShowConnectFailed(cb)` → `IsShown` true, bấm Thử lại qua `UiDriver` gọi `cb`; `Hide()` → `IsShown` false ngay).
- [ ] **Step 3:** Cài; chạy `OverlayPrefabBuilder.Build`. Chụp 16:9 hai overlay, so với ảnh chụp trước khi sửa (chụp trước Step 3).
- [ ] **Step 4:** `OnlineWaitTests`, `AccountPlayTests`, `ItchPlayTests`, `SmokeLoopTests` xanh. EditMode **2046** (2045 đạt); PlayMode **132** (121 đạt), 0 đỏ.

### Task 7: Bỏ menu `Rebuild Title Scene` (spec 4.2 H3)

**Files:**
- Modify: `Assets/_Project/Editor/ProjectSetup.cs:317-318`, `docs/guides/asset-setup-manual.md` (mục lệnh dựng lại scene)
- Test: `Tests/UiTuningTests.cs` (hoặc `ProjectSetupTests` nếu có)

- [ ] **Step 1: Viết test đỏ** `ProjectSetup_HasNoRebuildTitleSceneMenu`: không method nào của `ProjectSetup` có `[MenuItem]` chứa `"Rebuild Title Scene"`, và không có method `RebuildTitleScene` (reflection).
- [ ] **Step 2:** Xoá menu + hàm; giữ `ProjectSetup.cs:1064`. Grep `RebuildTitleScene` trong `Assets/` = 0.
- [ ] **Step 3:** EditMode **2047** (2046 đạt, 1 skip), 0 đỏ. Điểm dừng U-b.

### Task 8: `UiPalette` (spec 4.3)

**Files:**
- Create: `Assets/_Project/UI/Scripts/UiPalette.cs`, `Assets/_Project/UI/Resources/UiPalette.asset` (qua `ProjectSetup.EnsureUiPalette`)
- Modify: mọi file ở bảng spec 4.3 (trừ dòng "Overlay" đã xong ở Task 6); `Editor/ProjectSetup.cs`
- Test: `Tests/UiTuningTests.cs`

**Interfaces:**
- Produces: `public sealed class UiPalette : ScriptableObject`, `ResourcePath = "UiPalette"`, `static UiPalette Current` (cùng kiểu `UiTuning.Current`). Mục `[Serializable]`: `Common`, `Battle`, `Characters`, `Gacha`, `Restaurant`, `Hub`, `MiniGames`, `Dev`. Mỗi màu cũ thành một ô, **mặc định = đúng số cũ**; màu trùng y hệt (cả 4 kênh) gộp về một ô `Common` (vd. `Accent` = (0.30, 0.50, 0.90, 1)). Hàm switch theo enum (`BattleUnitView.ClassColor`, `CombatViewText.CurrencyColor`, `GachaViewText.RarityColor`) đọc ô tương ứng, giữ chữ ký cũ. Hệ số pha 0.6 và alpha 0.7 của ô lượt (`BattleView.cs:226`) là ô `float` trong `Battle`.

- [ ] **Step 1: Viết test đỏ:**
  - `UiPalette_AssetExists_MatchesOldColors`: bảng (tên ô → màu cũ) chép từ code gốc `3fa4249` vào test; assert từng ô (sai ≤ 1e-4).
  - `UiScripts_HaveNoColorLiterals`: quét `UI/Scripts/**/*.cs` (bỏ chú thích), cấm `new Color(`, `Color32(`, `Color X = new(`, `Color.white/black/red/green/blue/yellow/gray/grey/clear/cyan/magenta`; cho phép: `UiPalette.cs`, dòng có `[SerializeField]` (mặc định ô Inspector), `Color.clear`/`Color.white` khi dùng làm giá trị trung tính (không phải màu hiển thị) thì mỗi chỗ một dòng cho phép kèm lý do trong test.
- [ ] **Step 2:** FAIL, liệt kê đúng ~30 file.
- [ ] **Step 3:** `EnsureUiPalette` + chuyển từng file. Không đổi số màu.
- [ ] **Step 4:** EditMode **2049** (2048 đạt); PlayMode 132 xanh; ảnh 16:9 Lobby, Trận, Nhân vật, Nhiệm vụ trước/sau giống hệt (so điểm ảnh hoặc bằng mắt, ghi vào báo cáo).

### Task 9: Chữ tiếng Anh viết cứng (spec 4.5)

**Files:**
- Modify: `UI/Scripts/CombatViewText.cs:17,26,94`, `GachaViewText.cs:65`, `RestaurantViewText.cs:35`, `GiftFormat.cs:50-52`, `Editor/BattleSceneBuilder.cs:260,271`; hàm Editor mới (vd. `ProjectSetup.EnsureHardcodedTextKeys` + `PatchBattleUltimateLabel`); bảng `UI` (vi, en); `Tests/HardcodedTextTests.cs`; test đang assert chuỗi `"Skill"`, `"OK!"`, `"Coin"`…
- Test: `Tests/HardcodedTextTests.cs`, `Tests/CombatViewTextTests.cs`

**Interfaces:**
- Produces: key bảng `UI` (vi = en = chữ đang hiện): `combat.skill` = "Skill", `combat.skill_cd` = "Skill ({0})", `combat.ultimate` = "Ultimate", `combat.ultimate_ready` = "OK!", `currency.coin` = "Coin", `currency.gem` = "Gem", `currency.material` = "Material". `public static string CurrencyName(CurrencyType type)` trong `CombatViewText` (`ExpPotion` → `UiText.Get("level.potion")`). `BattleSceneBuilder` dùng `LabelButton(..., "combat.ultimate", ...)` cho Ultimate; nút Skill giữ `NewButton` (view ghi chữ). `PatchBattleUltimateLabel`: mở `Battle.unity`, gắn `LocalizedText` key `combat.ultimate` vào nhãn con của `UltimateButton` nếu thiếu, lưu; chạy lại không đổi gì (so diff như Global Constraints).

- [ ] **Step 1: Viết test đỏ** `HardcodedTextTests`:
  - `UiTextProducers_HaveNoHardcodedEnglish`: quét `UI/Scripts/**/*Text.cs`, `GiftFormat.cs` và mọi dòng có `.text =` trong `UI/Scripts` (bỏ `DevOverlay.cs`, chú thích, `Debug.Log`, `Tooltip(`): chuỗi literal, bỏ phần `{…}`, còn từ `[A-Za-z]{2,}` mà không khớp key `^[a-z0-9_]+(\.[a-z0-9_{}]+)+$` và không nằm trong danh sách cho phép (mẫu ngày giờ `dd/MM`, `HH:mm`, `yyyy`; định dạng số `"0.00"`) → đỏ; thêm luật `\.Type\.ToString\(\)` và `\{[^}]*\.Type\}` trong các file đó → đỏ.
  - `Scanner_FindsEnglishLiteral_IgnoresKeysAndFormats`: `"var a = \"Skill\";"` → 1; `UiText.Get("combat.skill")` → 0; `"dd/MM HH:mm"` → 0; `// "Skill"` → 0; `$"{line.Amount} {line.Type}"` → 1.
  - Sửa `Scenes_BakedVietnamese_IsLocalizedOrWrittenByView`: điều kiện "có dấu" → "có `[A-Za-z]{2,}` hoặc chữ có dấu"; giữ `WrittenByView`, thêm vào đó nhãn nào view ghi lúc chạy mà test mới lộ ra (mỗi cái kiểm trong code là view ghi thật).
  - Đổi test chuỗi cũ trong `CombatViewTextTests` (không thêm test): `SkillButton_ShowsRemainingCooldown` (`:77`) so với `UiText.Get("combat.skill")` / `UiText.Format("combat.skill_cd", n)`; `UltimateReadyTag_OnlyWhenReady` (`:96`) so với `UiText.Get("combat.ultimate_ready")`; `CurrencyCell_ShowsAmountAndName` (`:277`) đổi tên thành `CurrencyName_ReadsTable` (tên Review Focus #5), assert `CurrencyName(t)` = `UiText.Get("currency.<t>")` cho Coin/Gem/Material ở cả `Language.Vi` và `Language.En`, và `CurrencyCell` = `"30 " + CurrencyName(Material)`. Test khác assert `"Coin"`/`"Gem"` cứng (grep `Tests/`) đổi tương tự.
- [ ] **Step 2:** FAIL: lộ `CombatViewText:17,26,94`, `GachaViewText:65`, `RestaurantViewText:35`, `GiftFormat:50-52`, nhãn `UltimateButton` trong `Battle.unity`.
- [ ] **Step 3:** Thêm key (hàm Editor theo mẫu `AddSwitchKey`), sửa code, sửa builder, chạy `PatchBattleUltimateLabel` (lưu diff trước/sau).
- [ ] **Step 4:** EditMode **2051** (2050 đạt, 1 skip; +2 test quét); `LocalizationTablesTests` xanh.

### Task 10: Docs, đo, kiểm cuối (spec 8, 9)

**Files:**
- Modify: `docs/guides/code-style.md` (spec 9), `docs/decisions/decisions.md` (D-022: bước 3+4 xong code), `docs/project/structure.md`, `docs/studio/performance.md` (Sổ đo)

- [ ] **Step 1:** Sửa docs theo spec mục 9 (bỏ "`OnlineOverlay`, `WaitOverlay` đang nợ"; ngoại lệ `DevOverlay` "user chốt 2026-12-17"; `UiTuning`/`UiPalette`/`UiTween`/`PopupMotion`; luật quét chữ Anh; bỏ dòng shortcut "chỉ bắt chuỗi có dấu" ở đầu `HardcodedTextTests`).
- [ ] **Step 2:** EditMode + PlayMode toàn bộ (target Android): **2051** (2050 đạt, 1 skip), **132** (121 đạt, 11 skip), 0 đỏ. Lệch số thì ghi từng lý do.
- [ ] **Step 3:** Hiệu năng (performance.md): Profiler/`GcMeasureTests` Restaurant đứng yên **0 B/khung** (trừ nền khung trống), trong trận ≤ 1 KB/khung trung bình, Gacha reveal khung ≤ 16,7 ms. Build WebGL Release: dung lượng tăng ≤ 10% so **32,7 MB**; ghi Sổ đo. Xong build thì Editor về Android.
- [ ] **Step 4:** Ảnh 16:9 cuối (Trận, Gacha, Lobby có hộp mở, Bản đồ, hai overlay). Gửi "Báo cáo cuối kênh" (mẫu `docs/studio/brief.md`) cho 📋 và 🧭 Nền UI, ghi: số test, số đo, mọi lệch kế hoạch, file đã vá scene và diff đã so.
