# D-022 bước 3 + 4: DOTween cho hiệu ứng UI, bỏ hard code (spec)

> 🎨 Nền UI · 2026-12-17 · nhánh `user/temp` (gốc `3fa4249`) · [D-022](../../decisions/decisions.md) · luật [code-style.md](../../guides/code-style.md) mục "Không hard code…"
> **Trạng thái:** user duyệt 2026-12-17 (mục 11).

## 1. Mục đích

- **Bước 3:** mọi hiệu ứng UI đang viết tay (vòng `Update`/coroutine tự tính `Sin`, `Lerp`, đếm giờ) chạy bằng DOTween. Thời gian, độ mạnh và easing nằm trong ScriptableObject để chỉnh trong Inspector, không phải sửa code.
- **Bước 4:** gỡ phần hard code còn lại theo danh sách user đã duyệt: (a) UI dựng bằng code chuyển thành prefab, bỏ menu xoá art; (b) màu cố định chuyển vào bảng màu UI; (c) số hiệu ứng và số bố cục chuyển vào SO; (d) `DevOverlay` làm cuối; cộng thêm chữ tiếng Anh viết cứng.
- **Mặc định giữ y cảm giác cũ.** Mọi chỗ người chơi thấy khác được ghi ở mục 6 để user duyệt.

**Không làm:** không đổi luật chơi, không đổi số cân bằng (`RestaurantConfig`/`CombatConfig`/`IconicConfig`), không đụng Combat 2, không chạy `TitleSceneBuilder`, không dựng lại cả scene (chỉ vá tại chỗ, mục 7), không đăng build itch.io.

## 2. User chốt (2026-12-17, kênh này)

| # | Câu hỏi | User chọn (nguyên văn) |
|---|---|---|
| 1 | 17 hộp popup ở Quán: hiệu ứng hiện/ẩn kiểu hộp Tiêu đề tới đâu | "Cả hiện và ẩn" |
| 2 | Bảng màu gom ~30 file hay chỉ ~10 view của danh sách cũ | "Cả ~30 file" |
| 3 | `DevOverlay` | "Giữ code, màu vào bảng" (dựng bằng code như cũ, màu vào bảng màu; ghi ngoại lệ ở `code-style.md`) |

## 3. Cách làm (Approaches)

| Chủ đề | Đã cân nhắc | Chọn | Lý do |
|---|---|---|---|
| View lấy thông số/màu | (A) asset trong `Resources`, đọc qua hàm tĩnh có cache, như `PopupTweenSettings.Load()`; (B) mỗi view có ô kéo asset trong Inspector | **A** (🎨 chọn, user không đặt yêu cầu cách làm) | B phải sửa/dựng lại Restaurant, Battle… nên dễ mất chỉnh tay. A không đụng scene, test đọc được ngay. |
| Số asset | (A) giữ `PopupTween` + 2 asset mới (`UiTuning`, `UiPalette`), chia mục theo màn; (B) mỗi màn một asset | **A** | Ít file, một chỗ để chỉnh. `PopupTween` đã có, giữ nguyên để không phá bước 2. |
| Trận đánh | (A) DOTween chỉ làm phần hình, nhịp trận (đòn chạm lúc nào, sang đòn kế) vẫn ở `BattleView`; tween trận chạy `UpdateType.Manual` theo đồng hồ trận; (B) viết cả nhịp trận thành `Sequence` | **A** | Tạm dừng (dt = 0) và x2 giữ nguyên luật cũ; test trận vẫn tua được bằng `DOTween.ManualUpdate`. B viết lại nhiều, test trận phải đổi theo. |
| Popup hiện/ẩn | (A) một component gắn vào gốc mỗi hộp + hàm đóng chung; (B) sửa riêng từng view | **A** | Một chỗ cho 17 hộp. |
| Dáng đi người/mèo trong quán, hạt bụi/mưa | (A) giữ code, chỉ đưa số vào SO; (B) đổi sang DOTween | **A** (🎨 đề xuất ở tin nhắn đầu, user không phản đối) | Dáng đi chạy liên tục theo mô phỏng quán, không phải hiệu ứng bật một lần. `UiFxBurst` là mô phỏng hạt, số đã nằm trong prefab. |

## 4. Bảng kiểm kê

Dòng tính ở gốc `3fa4249`. "→" là chỗ đến. Tên ô trong SO là gợi ý (🔨 đặt được tên khác, miễn đúng mục).

### 4.1 Hiệu ứng viết tay → DOTween (bước 3)

| # | File:dòng | Hiện tại | Sau (cảm giác) | Số → `UiTuning` |
|---|---|---|---|---|
| E1 | `BattleView.cs:20,304-311` | Người ra đòn nhích `StrikeOffset · sin(πt)` trong `ActionSeconds` | Tween `Yoyo` 2 lượt, `Ease.OutSine`, mỗi lượt = nửa `ActionSeconds` (trùng khít `sin(πt)`) | `Battle.StrikeDistance` 60 |
| E2 | `BattleView.cs:79` | `ActionSeconds` 0,6 / x2 0,3 | Giữ (nhịp trận, không phải tween) | `Battle.ActionSeconds` 0,6, `Battle.FastActionSeconds` 0,3 |
| E3 | `BattleView.cs:20,386-424` | Số bay lên `FloatRise · t`, alpha `1 − t²`, đời = `ActionSeconds × 1,5` | Bay `Ease.Linear`, mờ `Ease.InQuad` (trùng khít) | `Battle.FloatRise` 90, `Battle.FloatLifeFactor` 1,5 |
| E4 | `BattleView.cs:29,240-244` | Băng "Đợt n" ẩn sau 1 s (đứng khi tạm dừng) | `DOVirtual.DelayedCall` chạy Manual (đứng khi tạm dừng) | `Battle.WaveBannerSeconds` 1 |
| E5 | `BattleUnitView.cs:13,116-117` | Thanh máu chạy đều 2,5 thanh/s | Tween `fillAmount` `Linear`, thời gian = khoảng chạy / 2,5; đòn mới tới giữa chừng thì chạy tiếp từ chỗ đang đứng | `Battle.HpFillPerSecond` 2,5 |
| E6 | `BattleUnitView.cs:13,119-120` | Chớp màu trúng đòn, nhạt dần tuyến tính 0,25 s | Tween màu `Linear` | `Battle.HitFlashSeconds` 0,25 |
| E7 | `BattleUnitView.cs:13,122-125` | Chết: alpha về 0 tuyến tính 0,4 s rồi thôi nhận chạm | Tween alpha `Linear`, xong thì `blocksRaycasts = false` | `Battle.DeathFadeSeconds` 0,4 |
| E8 | `FxLayer.cs:84-104`, `Fx.Shake` mặc định `:125` | Rung ngang `sin(70t) · biên độ · (1 − t/T)`; đang rung thì bỏ lượt mới; xong về đúng chỗ gốc | `DOPunchAnchorPos` ngang, cùng biên độ và thời gian, tần số ~11 lần/s, tắt dần (**khác nhẹ**, mục 6) | `Shake.Deny` (8; 0,2), `Shake.BossSkill` (14; 0,3), `Shake.Lose` (12; 0,3), `Shake.Default` (10; 0,2); chỗ gọi `AudioPlayer.cs:126`, `BattleView.cs:355`, `BattleResultView.cs:61` |
| E9 | `GachaRevealView.cs:25-30,131-148` | Lóe sáng alpha `sin(πt/T) · 0,85` trong T = 1 s; thẻ phóng 0,88 → 1 trong 0,35 s, đường `1 − (1−p)²` | Lóe: `Yoyo` 2 lượt `OutSine` tới 0,85; thẻ: `Ease.OutQuad` (cả hai trùng khít) | `Gacha.FlashSeconds` 1, `Gacha.FlashPeak` 0,85, `Gacha.PopSeconds` 0,35, `Gacha.PopFromScale` 0,88, `Gacha.TapDelaySeconds` 0,7 (hai ô `[SerializeField]` cũ bỏ đi, lấy đúng số đang có trong `Restaurant.unity`) |
| E10 | `GachaTotalView.cs:14,65-79` | Icon hiện lần lượt cách 0,08 s (coroutine) | `Sequence` với `AppendInterval` | `Gacha.IconInterval` 0,08 |
| E11 | `RestaurantHud.cs:13-14,103-133` | "+Coin" bay lên 90 px trong 1 s, alpha `1 − t` | Bay `Linear`, mờ `Linear` (trùng khít) | `Restaurant.CoinFloatSeconds` 1, `Restaurant.CoinFloatRise` 90 |
| E12 | `FurnitureWorldView.cs:70-92` (gọi từ `PlaceController.cs:298,313,321`) | Món trượt về chỗ 0,15 s theo đường smoothstep `3t² − 2t³` | `DOLocalMove` `Ease.InOutSine` (**khác nhẹ**, mục 6) | `Restaurant.FurnitureSlideSeconds` 0,15 |
| E13 | `StageMapView.cs:182-183` | Dấu màn kế nhấp nháy alpha 0,35 ↔ 1, mỗi chiều 0,667 s, tuyến tính | `DOTween.To` lặp `Yoyo` vô hạn, `Linear` (trùng khít) | `StageMap.MarkerMinAlpha` 0,35, `StageMap.MarkerHalfPeriod` 0,667 |
| E14 | `StageMapView.cs:15,176-180` | Chữ gợi ý ẩn sau 2 s | `DOVirtual.DelayedCall` | `StageMap.HintSeconds` 2 |
| E15 | `TitlePulse.cs`, `TitleView.cs:72-80` | Chữ "Chạm để vào" nhấp nháy `0,35 + 0,65·|cos(πt/1,6)|`; đang bận thì đứng ở 1 | `Yoyo` vô hạn, `Ease.InSine`, mỗi chiều 0,8 s (trùng khít); bận thì dừng tween, alpha 1. Xoá `TitlePulse.cs` | `Title.PulseMinAlpha` 0,35, `Title.PulseHalfPeriod` 0,8 |
| E16 | `WaitOverlay.cs:14,140-153` | Ô xoay hiện sau 0,5 s, quay 360°/s | Hiện bằng `DelayedCall`; quay `DORotate` lặp vô hạn `Linear` | `Wait.ShowAfterSeconds` 0,5, `Wait.SpinDegreesPerSecond` 360 |
| E17 | `HubNav.cs:18,168-178,214` | Thông báo "Sắp có" ẩn sau 2 s | `DelayedCall` | `Toast.ComingSoonSeconds` 2 |
| E18 | `MailPage.cs:105-110,272` | Thông báo ở Thư ẩn sau 2,5 s | `DelayedCall` | `Toast.MailSeconds` 2,5 |
| E19 | `ProfilePopup.cs:47,146-158` | Chữ "Đã chép" ẩn sau 2 s | `DelayedCall` | `Toast.CopiedSeconds` 2 |
| E20 | 17 hộp popup ở Quán (mục 5.2) | Bật/tắt tức thì | **Mới:** hiện/ẩn bằng `PopupTween` (user chốt #1) | dùng asset `PopupTween` đã có |

**Giữ code, chỉ đưa số vào `UiTuning`** (không đổi sang DOTween):
- `RestaurantView.cs:16,371-420` và `WalkPose.cs` (dáng đi, nhún, thở, nhấp nhô): `Restaurant.WalkSeconds` 1,5 và các hằng của `WalkPose` (bước/giây 2, nhún 6 px, nghiêng 6°, co giãn 0,07, thở 0,03 với 0,35 lần/s, nhấp nhô 3 px với 1,6 lần/s).
- `UiFxBurst.cs`: số đã nằm trong prefab `Fx*_PH`, không đổi.

**Ngoài phạm vi:** `AudioPlayer` tăng/giảm âm khi đổi nhạc (âm thanh, không phải UI). `VacuumRobotView`, đồng hồ của trò chơi phụ, `IconicChip` (luật chơi, không phải hiệu ứng). `Animator` của Gacha và Tiêu đề (không viết tay). Hộp ở scene Trận (`BattlePausePopup`, `BattleResultView`) và hộp Tiêu đề (đã có tween) giữ như hiện tại.

### 4.2 UI dựng bằng code → prefab, menu xoá art (bước 4a)

| # | Chỗ | Việc |
|---|---|---|
| H1 | `OnlineOverlay.cs:14-20,180-215` (dựng bằng code) | Prefab `UI/Resources/OnlineOverlay.prefab` + component giữ tham chiếu; dựng bằng builder Editor theo đúng bố cục cũ (cách `AccountBoxesPrefabBuilder` làm). API tĩnh (`ShowConnectFailed`, `ShowLost`, `ShowTooOld`, `ShowOtherDevice`, `Hide`, `IsShown`, `Watch`) giữ nguyên. Hình y hệt; không thêm hiệu ứng (🎨 chọn: hộp mạng đổi trạng thái liên tục, `IsShown` phải đúng ngay). Màu, cỡ đi vào prefab. |
| H2 | `WaitOverlay.cs:15-16,75-110,124-155` | Prefab `UI/Resources/WaitOverlay.prefab`. `WaitDriver` (class lồng, là MonoBehaviour) chuyển ra file riêng `WaitDriver.cs` (L-076: khác tên file thì prefab mất script). API giữ nguyên. Ô xoay dùng E16. |
| H3 | `ProjectSetup.cs:317-318` | Xoá menu `Tools/BunDauPeo/Rebuild Title Scene` và hàm `RebuildTitleScene` (chạy là xoá art user). Giữ `ProjectSetup.cs:1064` (chỉ dựng Title khi chưa có scene). Sửa `docs/guides/asset-setup-manual.md` mục lệnh dựng lại. |

### 4.3 Màu cố định → `UiPalette` (bước 4b, ~30 file)

Mọi `new Color(...)`, `Color X = new(...)` và `Color.white/black/clear` dùng làm màu hiển thị trong `UI/Scripts/**` chuyển vào `UiPalette`, chia mục theo màn. **Giữ đúng số màu cũ.** Chỉ gộp các màu trùng y hệt nhau (vd. xanh nhấn 0,30/0,50/0,90 lặp ở 8 chỗ thành `Common.Accent`); màu gần giống nhau vẫn để riêng.

| Mục | File:dòng |
|---|---|
| Trận | `BattleView.cs:22-28,226` (kể cả hệ số pha trắng 0,6 và alpha 0,7 của ô lượt), `BattleUnitView.cs:15-16,25,31,44-51,78-79`, `BattleCardView.cs:11-12`, `CombatViewText.cs:85-91`, `CastPanel.cs:14-15`, `TeamCardView.cs:10-11`, `TeamSelectPopup.cs:16`, `StageInfoPopup.cs:15-16`, `StageMapView.cs:16-17`, `StageNodeView.cs:10-12` |
| Nhân vật / Gacha | `CharacterCardView.cs:10,12,30`, `CharacterListFilterPopup.cs:11-12`, `CharactersView.cs:15-16`, `GachaViewText.cs:16-21`, `AvatarView.cs:13` |
| Quán | `RestaurantHud.cs:114`, `FurnitureWorldView.cs:157`, `PlaceController.cs:16-18`, `QualityPopup.cs:40`, `EventPopup.cs:14-15`, `IconicIntroPopup.cs:25-26`, `GuestProfilePage.cs:14-19` |
| Hub / Nhiệm vụ / Thư / Truyện | `HubNav.cs:19-20`, `MissionRowView.cs:11-13,50`, `MissionsPage.cs:14-15`, `MailPage.cs:16-17`, `StoryBattlePage.cs:14-19`, `StoryRegularsPage.cs:13-14` |
| Trò chơi phụ | `MemoryGameScreen.cs:37-38`, `WordleGameScreen.cs:24-30,149`, `ConnectGameScreen.cs:20-21` |
| Overlay | `OnlineOverlay.cs:17-20` và `WaitOverlay.cs:83-102`: màu vào **prefab** (H1, H2), không vào bảng |
| DEV | `DevOverlay.cs:126,132,172` và các màu còn lại trong file (user chốt #3) |

**Không đổi:** ô `[SerializeField] Color` đã chỉnh được trong Inspector (`AudioMuteButton.cs:15-16`, `IconicWorldView.cs:27-28`, `Title/AccountMenuBox.cs:14-15`, `ChapterDefinition._mapTint`, `FurnitureDefinition._tint`). Màu builder Editor ghi vào scene: đã nằm trong scene nên chỉnh được trong Inspector. `Playtest/ScreenCapture1080.cs` (công cụ test).

### 4.4 Số bố cục → `UiTuning.Layout` (bước 4c)

| File:dòng | Số |
|---|---|
| `StageMapView.cs:15` | `NodeSize` 120, `LinkThickness` 14 |
| `PlaceController.cs:173-175` | `HudTopLimit` 176, `BuildRowLimit` 230 (phải khớp vị trí HUD trong scene; chú thích trong SO nói rõ) |
| `ProfilePopup.cs:18-21` | `Pitch` 130, `CellSize` 120, `Pad` 8 |
| `HubNav.cs:16` | `BarHeight` 120 |
| `ResourceBarView.cs:13` | `SlotWidth` 175, `BarHeight` 76, `Margin` 20, `LobbyLeft` 460 |

**Giữ `const` có tên + chú thích vì sao** (code-style cho phép): `RestaurantView.PixelToWorld` 0,01 (phải khớp PPU 100 của sprite), `OrderPerWorldY` −40 (`RestaurantView`, `FurnitureWorldView`: thang thứ tự vẽ dùng chung), `PlaceController.FillOrder/OutlineOrder` (thứ tự vẽ), `FurnitureWorldView.MaxTables` 8 và `TableTopHeight` 0,5 (gắn với luật bàn và ảnh bàn hiện tại), `BattleView.SlotCount/TurnCellCount` (khớp số ô dựng trong scene), `FxLayer.MaxActive` và `UiFxBurst.MaxParts` (trần hiệu năng), `PopupSound.WarmupFrames`, `OnlineOverlay/WaitOverlay.SortingOrder`. 🔨 gặp số khác chưa có trong bảng này thì xếp theo cùng luật và ghi vào báo cáo.

### 4.5 Chữ tiếng Anh viết cứng (bước 4, thêm từ review bước 1)

| # | File:dòng | Hiện tại | Sau |
|---|---|---|---|
| T1 | `CombatViewText.cs:17` | `"Skill"`, `"Skill ({0})"` | key `combat.skill`, `combat.skill_cd` |
| T2 | `CombatViewText.cs:26` | `"OK!"` | key `combat.ultimate_ready` |
| T3 | `Editor/BattleSceneBuilder.cs:260,271` | nhãn nút `"Skill"`, `"Ultimate"` ghi cứng vào scene | builder dùng `LabelButton`/`Localized` với key `combat.skill`, `combat.ultimate`; `Battle.unity` vá tại chỗ: gắn `LocalizedText` cho nhãn `UltimateButton` (nhãn Skill do view ghi lúc chạy nên chỉ sửa builder) |
| T4 | `CombatViewText.cs:94`, `GachaViewText.cs:65`, `RestaurantViewText.cs:35` | tên tiền tệ lấy bằng `Type.ToString()` | hàm chung `CurrencyName(CurrencyType)` đọc key `currency.coin`, `currency.gem`, `currency.material`, `currency.exp_potion` (gộp `level.potion` nếu trùng nghĩa) |
| T5 | `GiftFormat.cs:50-52` | `"Gem "`, `"Coin "`, `"Material "` | cùng hàm T4 |

Chữ trong bảng: **tiếng Việt và tiếng Anh giữ đúng chữ đang hiện** ("Skill", "Ultimate", "OK!", "Coin", "Gem", "Material"; bản Việt hiện cũng ghi như vậy), nên người chơi không thấy gì khác. Muốn dịch sang tiếng Việt thì user sửa trong bảng sau. `Rarity` (R/SR/SSR) và dấu `★` là ký hiệu, giữ nguyên.

**Bắt chữ tiếng Anh viết cứng (`HardcodedTextTests`):**
1. Test scene (`Scenes_BakedVietnamese_IsLocalizedOrWrittenByView`) đổi điều kiện từ "có dấu" sang "có từ 2 chữ cái Latin trở lên": `Text` trong scene có chữ mà không gắn `LocalizedText` và không nằm trong `WrittenByView` thì đỏ. Bắt được T3.
2. Quét code thêm luật "chữ tiếng Anh", chỉ trong **chỗ sinh chữ hiển thị**: các file `*Text.cs`, `GiftFormat.cs`, `IconicText.cs` trong `UI/Scripts`, cùng mọi dòng có `.text =` trong `UI/Scripts`. Chuỗi bị bắt nếu, sau khi bỏ phần `{...}` nội suy, còn một từ ≥ 2 chữ cái và chuỗi đó không phải key (`a.b`) hay mẫu ngày giờ. Ngoài ra bắt `Type.ToString()` / `{x.Type}` của enum trong những file đó (T4).
3. Danh sách cho phép ngắn, nằm ngay trong test, mỗi dòng kèm lý do (vd. định dạng `"0.00"`).
4. Test cho chính bộ quét: bắt `"Skill"`; bỏ qua key, `"dd/MM"`, chú thích, `Debug.Log`.

`DevOverlay.cs` vẫn ngoại lệ (đã ghi ở code-style).

## 5. Thiết kế

### 5.1 Asset thông số

- `UiTuning` (`ScriptableObject`, `UI/Resources/UiTuning.asset`): mục `Battle`, `Shake`, `Gacha`, `Restaurant` (kể cả số của `WalkPose`), `StageMap`, `Title`, `Wait`, `Toast`, `Layout`. Mỗi mục là một `[Serializable]` struct/class có `[Tooltip]` tiếng Việt. Mỗi hiệu ứng có ô `Ease` riêng, mặc định là ease trùng khít ở mục 4.1, nên đổi easing không cần sửa code.
- `UiPalette` (`UI/Resources/UiPalette.asset`): mục theo bảng 4.3, cộng `Common`.
- Đọc qua `UiTuning.Current` / `UiPalette.Current` (cache, `Resources.Load` lần đầu; thiếu asset thì `LogError` và dùng mặc định, giống `PopupTweenSettings.Load`). Cache reset ở `SubsystemRegistration` (tắt domain reload).
- **Giá trị mặc định trong code = số đã duyệt** (bảng 4.1–4.4). Asset tạo bằng hàm Editor chạy lại được (`ProjectSetup.EnsureUiTuning/EnsureUiPalette`, theo kiểu `EnsurePopupTween`): đã có asset thì giữ số user chỉnh (L-047).
- Hiệu ứng mà thời gian ≤ 0 thì đặt giá trị cuối ngay (như `PopupTween`), để test và ảnh chụp dừng được.

### 5.2 Popup hiện/ẩn ở Quán (E20, user chốt #1)

Cả 17 gốc có `PopupSound` trong `Restaurant.unity`: `ResetConfirmRoot`, `DeleteAccountRoot`, `ItchLogoutRoot` (`MenuView`), `EventPopupRoot`, `AfkPopupRoot`, `SmallConfirmRoot`, `NotifyPopup`, `IconicIntroRoot`, `StoryUnlockRoot`, `LevelUpPopupRoot`, `ProfilePopup`, `StaminaCapConfirmRoot`, `HistoryPopup`, `StoryPlayerRoot`, `MemoryGameRoot`, `WordleGameRoot`, `ConnectGameRoot`.

- Component mới `PopupMotion` (file riêng) gắn vào gốc, cùng một `CanvasGroup`. Ô `_box`: hộp con chính. Bật gốc (`OnEnable`) thì chạy `PopupTween.Show`; đóng thì gọi `PopupMotion.Close(root, done)`. Hàm này chạy `PopupTween.Hide` rồi mới tắt gốc; gốc không có `PopupMotion` hoặc đang tắt thì tắt ngay.
- Gốc phần lớn là nền mờ chứa hộp, nên `CanvasGroup` ở gốc làm **cả hộp mờ dần cùng nền** trong lúc phóng to/thu nhỏ. Hộp Tiêu đề hiện cũng nhìn như vậy.
- **Hộp kín màn** (`MemoryGameRoot`, `WordleGameRoot`, `ConnectGameRoot`, `StoryPlayerRoot`): `_box` để trống → chỉ mờ dần vào/ra, không phóng (🎨 chọn: phóng cả màn chơi nhìn như giật). `NotifyPopup` có nền riêng (`NotifyDim`): `CanvasGroup` vẫn đặt ở gốc. `ProfilePopup`: `_box` = `ProfileBox_PH_1500x800`; hộp con `RenameBox` bật/tắt tức thì như cũ.
- `PopupTween` thêm: `box` = null thì chỉ mờ (bỏ phần phóng).
- **Mọi chỗ đóng gốc** đổi từ `SetActive(false)` sang `PopupMotion.Close`. 🔨 lập danh sách bằng grep trong view sở hữu từng gốc, không bỏ chỗ nào. Trường hợp gốc tắt theo panel cha (đổi tab, đổi scene): tắt ngay, không chạy hiệu ứng (`PopupTween` có `SetLink`).
- **Code nào đọc `activeSelf` của gốc để biết hộp còn mở** (vd. hàng đợi `StoryUnlockPresenter` mở hộp kế, `IsBusy`, chặn chạm) phải đọc `PopupMotion.IsOpen` (false ngay khi bắt đầu đóng). 🔨 grep `activeSelf` của từng gốc.
- Trong lúc ẩn, nền đã thả chạm (`PopupTween.Hide` đặt `blocksRaycasts = false`), nên bấm xuyên được ngay như lúc hộp tắt tức thì.
- `PopupSound` giữ nguyên (âm đóng phát khi gốc tắt hẳn, tức chậm khoảng 0,15 s; chấp nhận).
- **Đưa vào scene:** sửa `NavBarBuilder.OverBar` để các lần dựng sau tự gắn `PopupMotion` + `CanvasGroup`. Với `Restaurant.unity` đang có: hàm Editor chạy lại được `ProjectSetup.EnsurePopupMotion` chỉ thêm component còn thiếu vào đúng 17 gốc theo tên, không dựng lại scene (L-079).

### 5.3 Trận đánh (E1–E7)

- Tween của trận đặt `SetUpdate(UpdateType.Manual)`. `BattleView.Update` gọi `DOTween.ManualUpdate(dt, dt)` **đúng một lần mỗi khung**, với `dt` đã về 0 khi tạm dừng như hiện tại. `BattleUnitView.Tick` bỏ đi. Test `BattleSceneTests.cs:371,394,399` đổi sang tua bằng `DOTween.ManualUpdate`.
- Nhịp trận giữ nguyên: `_elapsed/_duration`, đòn chạm khi `t ≥ 0,5`, sang đòn kế khi hết `_duration`. Chỉ phần hình (nhích, số bay, chớp, thanh máu, mờ khi chết, băng đợt) là tween.
- `Redraw`/`Bind` (vào trận mới, `Hide`) kill tween của view trước khi đặt giá trị (`DOTween.Kill(target)`), để view dùng lại không giữ tween cũ (L-070).
- Rung (`Fx.Shake`) vẫn chạy theo đồng hồ thật như cũ, không dừng khi tạm dừng.

### 5.4 Giới hạn kỹ thuật (bắt buộc)

- Chỉ API lõi của DOTween (`DOTween.To`, `DOScale`, `DOLocalMove`, `DORotate`, `DOPunchAnchorPos`… thuộc `DOTween.dll`; hàm nào thuộc module `.cs` thì viết bằng `DOTween.To`). Module nằm ở `Assembly-CSharp-firstpass` nên asmdef không gọi được (spec bước 2, mục 3). Gom các tween dùng chung (`Fade(CanvasGroup)`, `Alpha(Graphic)`, `Color(Graphic)`, `Fill(Image)`, `AnchorPos(RectTransform)`) vào một lớp tĩnh `UiTween`; `PopupTween` dùng lại `UiTween`.
- Mọi tween UI ngoài trận: `SetUpdate(true)` (đồng hồ thật, như `unscaledDeltaTime` cũ), `SetLink(gameObject)`, `SetTarget(...)` để kill được.
- **GC:** tween tạo theo sự kiện, không tạo trong `Update`. Vòng lặp vô hạn (E13, E15, E16) tạo một lần khi hiện, kill khi ẩn. Màn đứng yên giữ 0 B/khung (performance.md).
- `Update` còn lại sau khi gỡ phần hiệu ứng: bỏ hẳn nếu không còn việc gì.

## 6. Thay đổi người chơi thấy được (user duyệt cùng spec)

1. **17 hộp popup ở Quán có hiệu ứng hiện/ẩn** (user chốt #1), cùng thông số với hộp Tiêu đề: nền mờ vào 0,2 s; hộp phóng 0,85 → 1 trong 0,25 s (`OutBack`); ẩn 0,15 s (thu về 0,9, `InQuad`). 4 hộp kín màn (3 trò chơi phụ, đọc truyện) chỉ mờ, không phóng. Âm đóng hộp phát chậm khoảng 0,15 s.
2. **Rung** (nút bị chặn, boss ra chiêu, thua trận): đổi từ công thức sin tự viết sang `DOPunchAnchorPos`. Cùng biên độ, cùng thời gian, cùng hướng ngang, cùng tắt dần; dạng dao động hơi khác.
3. **Món nội thất trượt về chỗ** (0,15 s): đường cong smoothstep đổi sang `InOutSine`, lệch tối đa khoảng 1% quãng trượt, mắt thường không thấy.

Mọi hiệu ứng khác ở mục 4.1 trùng khít công thức cũ (có test đối chiếu, mục 8).

## 7. Scene, prefab, builder

- **Không dựng lại cả scene.** Đổi scene bằng hàm Editor vá tại chỗ, chạy lại được: `EnsurePopupMotion` (`Restaurant.unity`), vá nhãn `UltimateButton` (`Battle.unity`), xoá 2 ô `[SerializeField]` của `GachaRevealView` (Unity tự bỏ khi lưu lại). Sửa builder tương ứng để lần dựng sau ra cùng kết quả.
- Trước và sau mỗi lần vá: lưu `git diff --stat` cùng danh sách object/component của scene bị vá vào thư mục ghi chú của luồng, rồi so sánh. Chỉ được thêm đúng phần đã định, không mất object hay giá trị chỉnh tay nào.
- **Tuyệt đối không chạy `TitleSceneBuilder`**, kể cả gián tiếp.
- Prefab mới (H1, H2) dựng bằng builder theo kiểu `AccountBoxesPrefabBuilder`; từ đó prefab là bản chính.

## 8. Test

Mốc hiện tại (Editor target Android): **EditMode 2036** (2035 đạt, 1 skip), **PlayMode 125** (114 đạt, 11 skip). PlayMode chạy với target Android (target WebGL làm 2 test Mail đỏ, đúng D-021). Kết thúc: 0 đỏ.

| Loại | Test mới | Số |
|---|---|---|
| EditMode | `UiTuning` asset có trong Resources, mọi số = bảng 4.1/4.4 | 1 |
| EditMode | `UiPalette` asset có, mọi màu = số cũ của bảng 4.3 (đọc bảng trong test) | 1 |
| EditMode | Đối chiếu ease: E1 nhích (`OutSine` yoyo = `sin(πt)`), E3 số bay (`InQuad` = `1−t²`), E9 lóe + phóng thẻ, E13, E15 nhấp nháy: so `DOVirtual.EasedValue` với công thức cũ tại 11 điểm, sai ≤ 1e-4 | 5 |
| EditMode | Quét `UI/Scripts`: không còn màu literal (trừ mặc định của ô `[SerializeField]`, `UiPalette.cs`) | 1 |
| EditMode | Quét `UI/Scripts`: không còn vòng hiệu ứng viết tay (`Mathf.PingPong`, `Color.Lerp`, `WaitForSecondsRealtime`, `Mathf.Sin` …), trừ danh sách giữ code (`WalkPose`, `RestaurantView`, `UiFxBurst`, `AudioPlayer`) | 1 |
| EditMode | 17 gốc popup trong `Restaurant.unity` có `PopupMotion` + `CanvasGroup`; 4 gốc kín màn có `_box` trống | 1 |
| EditMode | Prefab `OnlineOverlay`, `WaitOverlay` có, đủ tham chiếu, không có script mất (`!u!115`) | 2 |
| EditMode | Không còn menu `Rebuild Title Scene` | 1 |
| EditMode | `HardcodedTextTests`: quét chữ Anh trong code (1) + bộ quét bắt/bỏ đúng (1) | 2 |
| PlayMode | Đóng một hộp Quán: còn bật trong lúc ẩn, `IsOpen` false ngay, tắt hẳn sau `HideDuration`; mở lại giữa lúc ẩn thì hộp hiện bình thường | 2 |
| PlayMode | Trận: tạm dừng thì chớp/số bay/thanh máu đứng yên; bỏ tạm dừng chạy tiếp | 1 |
| PlayMode | Rung xong về đúng vị trí gốc; đang rung thì lượt mới bị bỏ | 1 |
| PlayMode | `WaitOverlay` prefab: ô xoay hiện sau `ShowAfterSeconds` và quay; `OnlineOverlay` prefab hiện/ẩn, `IsShown` đúng | 2 |
| PlayMode | Gacha: hết lóe thì alpha 0, thẻ cỡ 1 | 1 |

Test cũ đổi (không tăng số): `CombatViewTextTests.ActionSeconds_FastIsHalf` đọc SO; `BattleSceneTests` tua bằng `ManualUpdate`; test scene chữ (mục 4.5); test PlayMode nào đóng hộp Quán rồi kiểm tra ngay thì chờ hộp ẩn xong; test chuỗi `Skill`/`OK!`/tên tiền tệ đổi sang key.

**Dự kiến cuối:** EditMode **2051** (2050 đạt, 1 skip; +15), PlayMode **132** (121 đạt, 11 skip; +7), 0 đỏ. Lệch ± vài test do tách/gộp thì ghi lý do trong báo cáo.

**Ảnh 16:9:** Trận (lúc số bay), Gacha (lúc lóe), Quán có một hộp đang mở, Bản đồ có dấu màn kế, `WaitOverlay` và `OnlineOverlay` sau khi thành prefab (so với ảnh cũ: phải giống hệt).

**Hiệu năng (phiên cuối, theo performance.md):** đo Restaurant đứng yên (0 B/khung), trong trận (≤ 1 KB/khung trung bình), Gacha reveal (khung ≤ 16,7 ms); build WebGL Release ghi dung lượng (tăng ≤ 10% so 32,7 MB) và ghi vào Sổ đo.

## 9. Docs cần sửa (phiên cuối)

- `code-style.md`: bỏ dòng "`OnlineOverlay`, `WaitOverlay` đang nợ"; thêm "`DevOverlay` dựng bằng code là ngoại lệ (chỉ có trong Editor/Development, user chốt 2026-12-17)"; ghi `UiTuning`/`UiPalette`/`PopupMotion`/`UiTween` là chỗ dùng chung; ghi luật quét chữ Anh.
- `decisions.md` D-022: ghi bước 3+4 xong. `asset-setup-manual.md`: bỏ menu `Rebuild Title Scene`. `docs/project/structure.md`: thêm file mới.

## 10. Để lại cho người làm

- Tên ô cụ thể trong SO, chia struct, tên hàm của `UiTween`, miễn đủ số ở mục 4 và đúng luật mục 5.
- Thứ tự sửa trong một task, cách gom test vào file nào.
- Số khác cùng loại mà mục 4 chưa liệt kê: xếp theo cùng luật, ghi vào báo cáo.

## 11. Duyệt

- User duyệt 2026-12-17 (kênh 🎨 Nền UI · Spec DOTween + bỏ hard code), nguyên văn: "Duyệt spec". Gồm cả các điểm 🎨 tự chọn đã nêu khi gửi: 4 hộp kín màn chỉ mờ; `OnlineOverlay`/`WaitOverlay` không thêm hiệu ứng; số bố cục thêm `ResourceBarView`, `ProfilePopup`, `HubNav`; chữ Anh vào bảng giữ nguyên chữ đang hiện.
