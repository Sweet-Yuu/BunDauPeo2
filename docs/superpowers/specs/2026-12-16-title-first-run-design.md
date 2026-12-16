# Spec: Tiêu đề Android — hộp chọn lần đầu và nút Tài khoản (D-022 bước 2)

> Ngày: 2026-12-16 · Kênh: 🎨 Nền UI · Hộp lần đầu ở Tiêu đề · Nhánh `user/temp` (gốc `3d36ca8`)
> Quyết định gốc: [D-022](../../decisions/decisions.md) (Tiêu đề chỉ Android, web giữ [D-021](../../decisions/decisions.md)); dữ liệu lưu theo D-005.
> Ảnh mô phỏng: [2026-12-16-title-first-run-mockup.html](2026-12-16-title-first-run-mockup.html) (+ [PNG tổng hợp](2026-12-16-title-first-run-mockup.png)). **User duyệt 2026-12-16, nguyên văn: "Duyệt ảnh".**
> Spec: **user duyệt 2026-12-16, nguyên văn: "Duyệt spec"** (gồm các quyết định của 🎨 đánh dấu trong bài và số hiệu ứng ở 5.6). Sửa sau duyệt cùng ngày: mục 4 #9 ("Thêm dấu khi Reset") vào 5.1, 5.2, 5.7, 5.8, 6, 7.
> Kế hoạch: [../plans/2026-12-16-title-first-run.md](../plans/2026-12-16-title-first-run.md)

## 1. Ý định

Người mới mở game trên điện thoại phải chọn ngay từ đầu: đăng nhập tài khoản đã có, hay chơi dưới dạng khách. Như vậy họ không lỡ chơi khách rồi mất tiến độ. Người đã chơi trên máy thì chạm là vào, không bị hỏi lại. Muốn liên kết hay đổi tài khoản thì có nút **Tài khoản** ở góc trên phải màn Tiêu đề.

Bước này thay bản thử Tiêu đề của user (`4f00853`) bằng tính năng thật. Bản thử hiện chặn vào game (`TitleView.Enter` chỉ mở hộp) và làm đỏ 2 test EditMode + 7 test PlayMode.

## 2. Mục tiêu, không làm, coi là hỏng

**Mục tiêu**
- Android (và Editor, xem 5.1): lần đầu chạm thì hiện hộp lần đầu; từ lần sau chạm là vào thẳng; nút Tài khoản ở góc.
- Giữ nguyên art, animation và nhạc user đã làm cho Tiêu đề.
- `AccountBoxes` (cả bộ) chuyển từ dựng bằng code sang prefab.
- Hiệu ứng hiện/ẩn hộp dùng DOTween, thông số nằm trong ScriptableObject.
- Toàn bộ test EditMode và PlayMode xanh, kể cả 9 test đang đỏ.

**Không làm (bước khác của D-022)**
- Bước 3: DOTween thay mọi hiệu ứng UI khác (rung, nhấp nháy `TitlePulse`, số bay…). Bước này chỉ dùng DOTween cho hộp tài khoản và hộp Tiêu đề, nhưng làm sẵn lớp dùng chung (5.6) để bước 3 dùng lại.
- Bước 4: `OnlineOverlay`, `WaitOverlay` thành prefab; bảng màu UI; `TitleSceneBuilder` lạc hậu so với scene của user (mục 8).
- Không nén hay đổi asset Tiêu đề cho web (user chốt, mục 4).
- Không đổi D-021: web không có hộp lần đầu.

**Coi là hỏng dù chạy được**
- Người đang chơi (máy đã có save) cập nhật bản này mà bị hỏi lại.
- Chạm ở Tiêu đề không vào được game, hoặc vào hai lần (hai `HubNav`).
- Reset Save Data xong mà hộp lần đầu không hiện lại.
- Art hay animation của user bị dựng lại hoặc bị mất (scene bị builder ghi đè).
- Đổi tài khoản mà không hiện cảnh báo mất tiến độ khi tiến độ chưa liên kết.

## 3. Hiện trạng (đã đọc)

- `Title.unity` (user sửa tay, không dựng lại bằng builder, xem `ProjectSetup.ApplyUiFont`):
  - `Background` + `Detail` có Animator `New Animator Controller` (con mèo nhảy, `PlaySoundOnEnter` phát nhạc);
  - `TitleLogo_PH_1200x600` gồm các chữ cái, nằm góc trên trái;
  - `TapHint` dưới giữa; `AudioMuteBtn_PH_110x110` góc trên phải (-20, -20);
  - `Logo_PH_900x300` và `VersionText` đang **ẩn**;
  - `TapArea` bị thu còn khoảng 472×253 quanh `TapHint`.
- Hộp thử `box` (ẩn, 921×597, giữa màn lệch xuống 62): logo nhỏ `TitleLogo_PH_1200x600 (1)`, nút đỏ `Image` (100×100, bấm thì `box.SetActive(false)`), `TitleAccountBtn_PH_480x90` (xanh, là `_accountButton` của `TitleView`, mở `AccountBoxes.ShowSignIn`), `TitleAccountBtn_PH_480x90 (1)` (xám, key `account.guestplay_btn`, chưa có hành động).
- `TitleView.Enter` đang comment hai dòng chặn chạm lặp và `_ = ConnectAsync()`, thay bằng `clickEvent` bật `box`.
- `AccountBoxes` (585 dòng, static, dựng bằng code, `SortingOrder` 1090): hộp chọn cách, tên + mật khẩu, đã có người dùng (Chuyển/Huỷ), xác nhận mất tiến độ, hai hộp itch.io. Gọi từ Tiêu đề, Hồ sơ, Hộp thư. Hộp chọn cách 900×520 có lỗi: khi có nút Google, nút "Tên đăng nhập và mật khẩu" (355–445) đè lên Huỷ (385–465).
- `AccountFlow` có sẵn liên kết (`LinkAsync`), đăng nhập/đổi (`SignInAsync` qua `AccountSwitcher`, có `NeedsLoseWarning`), và `Finish()` (vào game sau khi liên kết ở Tiêu đề).
- `LocalProgress.Exists` = file save trên máy có hay không (`OnlineStartup.RegisterBase`). File được ghi khi dựng `GameSession` (game mới ghi ngay), bị xoá khi Reset Save Data và khi Xoá tài khoản. Tắt tiếng ở Tiêu đề trên máy mới không ghi file (`SoundSettings` chỉ ghi khi đã có save).
- `IAccountService.IsLinked` chỉ đúng sau khi đã đăng nhập (ẩn danh) và `RefreshAsync`.
- DOTween (`Assets/Plugins/Demigiant`) là DLL tự tham chiếu; các module `.cs` (vd. `DOFade` cho `CanvasGroup`) nằm ở Assembly-CSharp-firstpass, asmdef `BunDauPeo.UI` không gọi được.

## 4. Những gì user đã chốt (2026-12-16, trong kênh này)

| # | Câu hỏi | User chốt (nguyên văn) | Nghĩa |
|---|---|---|---|
| 1 | Nút góc trên phải làm gì | "liên kết hoặc đổi tài khoản" | Nút mở hộp **Tài khoản** có hai lựa chọn: Liên kết tài khoản, Đổi tài khoản |
| 2 | Sau Reset Save Data hộp có hiện lại | "Hiện lại" | Đúng D-005: Reset xoá hết, máy như mới |
| 3 | Hộp lần đầu giữ ô đóng ✕ | "Giữ nút đóng" | Đóng hộp không đi đâu; chạm lại thì hộp hiện lại |
| 4 | Phạm vi `AccountBoxes` → prefab | "Cả bộ AccountBoxes" | Một prefab chứa đủ các hộp |
| 5 | Nén art/nhạc Tiêu đề cho web (+10,2 MB) | "itch.io yêu cầu không nặng quá 1GB" | Giữ nguyên, không đổi asset |
| 6 | Vùng chạm để bắt đầu | "Cả màn hình" | `TapArea` phủ lại kín màn |
| 7 | Ảnh mô phỏng | "Duyệt ảnh" | Gồm: nút góc ghi "Tài khoản"; hộp mới theo kiểu hộp của user (nền xám sáng, logo nhỏ); hộp có sẵn giữ kiểu tối; hộp chọn cách cao 600 để sửa lỗi đè nút |
| 8 | Cách biết "lần đầu" | "mình chọn A" | Lần đầu = máy chưa có file save (`LocalProgress.Exists == false`) |
| 9 | Reset trong Menu của game ghi lại save mới ngay (phát hiện khi viết kế hoạch, sau khi spec đã duyệt) | "Thêm dấu khi Reset" | Thêm ô `PlayerSave.ShowFirstRunBox` (mặc định `false`): Reset bật, chọn xong vào game thì tắt. Lần đầu = chưa có save **hoặc** ô này bật |

## 5. Thiết kế

### 5.1 Ai thấy gì

| Nền tảng | Hộp lần đầu | Nút Tài khoản ở góc |
|---|---|---|
| Android | có, khi máy chưa có file save, hoặc save trên máy có `ShowFirstRunBox == true` (sau Reset) | có, khi không phải lần đầu (theo cột bên) và có ít nhất một cách liên kết (`Available.Count > 0`) |
| Editor (không phải bản web) | như Android, để user playtest được (*quyết định của 🎨*) | như Android |
| Web (`WebDemo.IsWeb`; trong code nhận ra bằng việc không có `UserPass`/`Google`, xem 5.8) | **không bao giờ** (D-021) | chỉ khi có itch.io (`ItchConfig` đã cấu hình): nút ghi "Đăng nhập itch.io" (`AccountButtonLabel`) và mở thẳng luồng itch.io như nút Tiêu đề cũ. Bản demo hiện tại `ClientId` rỗng nên **ẩn**. (*Quyết định của 🎨*: giữ đường itch.io đã có, chỉ dời chỗ nút.) |

Nút Tài khoản ẩn lúc "Đang kết nối…" và khi đang vào game (như `_accountButton` hiện nay).

### 5.2 Luồng màn (theo ảnh mô phỏng)

```
Tiêu đề ── chạm (cả màn) ──┬─ lần đầu: chưa có save hoặc ShowFirstRunBox (Android/Editor) ─→ Hộp lần đầu (1b)
                           │      ├ Chơi dưới dạng khách → "Đang kết nối…" → Lobby (2a)
                           │      ├ Đăng nhập bằng tài khoản → hộp chọn cách [AccountBoxes.ShowSignIn] (2b)
                           │      │     ├ đăng nhập xong → vào game
                           │      │     └ Huỷ → về Hộp lần đầu
                           │      └ ✕ → đóng hộp, ở lại Tiêu đề (chạm lại thì hộp hiện lại)
                           └─ không phải lần đầu, hoặc web ─→ "Đang kết nối…" → Lobby (3a, 4a)

Nút Tài khoản (3a) → "Đang kết nối…" (đăng nhập ẩn danh + RefreshAsync, chưa dựng session) → Hộp Tài khoản
      chưa liên kết (3b): "Chưa liên kết" · [Liên kết tài khoản] [Đổi tài khoản] · ✕
      đã liên kết (3c):   "Đã liên kết: <tên>" · [Đổi tài khoản] · ✕
      Liên kết → AccountBoxes.ShowLink → xong thì AccountFlow.Finish() → vào game
      Đổi tài khoản → AccountBoxes.ShowSignIn (cảnh báo mất tiến độ nếu NeedsLoseWarning) → xong thì vào game (3d)
      Huỷ ở hộp con → về Hộp Tài khoản; ✕ → đóng, ở lại Tiêu đề

Mất mạng ở bất kỳ bước nào → OnlineOverlay "Không kết nối được" + Thử lại (2c); chưa vào game thì chưa có save.
```

- **Chạm và vào game là hai việc khác nhau:** `TapArea` gọi hàm chạm (quyết định mở hộp lần đầu hay vào thẳng theo 5.8). `Enter()` luôn kết nối và vào game, không hỏi gì. Nút Khách, `AccountFlow` (`afterSwitch`, `Finish`) và Thử lại đều gọi `Enter()`, để đăng nhập xong ở hộp lần đầu thì không mở lại hộp (lúc đó máy vẫn chưa có save).
- **Chạm lặp:** `Enter` chặn lại khi `_connecting || _entering` (hai dòng bị comment được bật lại). Hộp lần đầu đang mở thì chạm vào nền không làm gì: nền mờ của hộp chặn chạm.
- **Khi nào thì "hết lần đầu":** khi vào game thành công từ Tiêu đề. Máy mới thì `GameSession` ghi file save lúc dựng phiên. Nếu save đang có `ShowFirstRunBox == true` thì `TitleView`, sau `StartAsync` trả `Ok` và trước khi nạp Restaurant, đặt lại `false` rồi `Persist()` (lần sau CloudSync đẩy lên server như mọi thay đổi save). Hộp đóng hay kết nối lỗi thì không ghi gì.
- **Đăng nhập ở hộp lần đầu:** máy mới chưa có save nên `NeedsLoseWarning == false` và không hiện cảnh báo. Sau Reset thì máy đã có save game mới; nếu `NeedsLoseWarning` đúng thì vẫn hiện cảnh báo như luật cũ (không đổi `AccountFlow`). Gọi `AccountBoxes.ShowSignIn(NewFlow(afterSwitch: Enter))`. Huỷ ở hộp con thì hộp lần đầu hiện lại (hộp con báo đóng qua sự kiện hoặc callback; builder chọn cách).
- **Hộp Tài khoản cần biết đã liên kết hay chưa:** trước khi mở, đăng nhập ẩn danh (nếu chưa) rồi gọi `IAccountService.RefreshAsync()`. Bước này **không** dựng session và không tải save. Trong lúc chờ, `TapHint` ghi "Đang kết nối…" và nút góc ẩn. Lỗi mạng thì hiện `OnlineOverlay.ShowConnectFailed`, Thử lại chạy lại bước này. Builder chọn chỗ đặt hàm (vd. thêm `IAccountService.EnsureSignedInAsync()`; `LocalAccountService` trả về ngay). Phải có test với dịch vụ giả.

### 5.3 Bố cục (khung 1920×1080, Canvas match height 1)

| Object | Chỗ | Ghi chú |
|---|---|---|
| `TapArea` | phủ kín màn (offset 0) | sửa lại từ bản thử (user chốt #6); vẫn là lớp chạm, nằm dưới các nút |
| `TitleAccountBtn_PH_220x110` | neo trên phải, (-150, -20), 220×110 | bên trái `AudioMuteBtn_PH_110x110`, cách 20; chữ key `account.row` ("Tài khoản"/"Account"); màu xanh như nút tắt tiếng. Web có itch.io thì `AccountButtonLabel` đổi chữ; nút rộng thêm nếu chữ không vừa (builder kiểm bằng ảnh EN/VI) |
| `FirstRunBox_PH_920x600` | prefab đặt trong `Title.unity`, chỗ hộp `box` cũ: giữa màn, lệch xuống 62 | làm lại từ hộp `box` của user: nền xám sáng, logo nhỏ phía trên (giữ `TitleLogo_PH_1200x600 (1)`), `FirstRunSignInBtn_PH_480x90` (xanh, `account.signin_btn`), `FirstRunGuestBtn_PH_480x90` (xám, `account.guestplay_btn`), `BoxCloseBtn_PH_100x100` (đỏ, ✕) ở góc trên phải. Toạ độ các nút giữ như bản thử (-367, -472 từ mép trên; ✕ ở (379, 223)) |
| `AccountMenuBox_PH_920x600` | prefab trong `Title.unity`, cùng chỗ và cùng kiểu | tiêu đề `account.row` ("Tài khoản"), dòng trạng thái (`account.not_linked` đỏ, hoặc `account.linked` xanh với tên), `AccountMenuLinkBtn_PH_480x90` (xanh, `account.link_btn`), `AccountMenuSwitchBtn_PH_480x90` (xám, **key mới** `account.switch_btn`: "Đổi tài khoản" / "Switch account"), `BoxCloseBtn_PH_100x100`. Đã liên kết thì ẩn nút Liên kết, nút Đổi lên giữa |
| `AccountBoxes` (prefab) | nạp lúc chạy, vẽ trên mọi scene | giữ tên object các nút như hiện nay (test tìm theo tên); hộp chọn cách đổi thành `AccountBox_PH_900x600` (cao 600, Huỷ ở đáy) để sửa lỗi đè nút |

- Bỏ hộp thử `box`, bỏ `TitleView.clickEvent`. Các object con user đã làm trong `box` (logo nhỏ, nút) được chuyển vào `FirstRunBox`; không xoá art.
- `Logo_PH_900x300` và `VersionText` giữ trạng thái ẩn như user đặt. `TitleView` vẫn ghi số phiên bản. (*Quyết định của 🎨*: không tự bật lại thứ user đã ẩn; test kiểm object còn đó, không kiểm đang hiện.)
- `TapHint` giữ chỗ và cỡ của user (812×253, tâm x = 1014, y = 953 từ trên xuống). Test đổi theo chỗ này.
- Chữ mới chỉ có `account.switch_btn`. Mọi chữ khác dùng key sẵn có trong bảng `UI` (vi, en).

### 5.4 Thứ tự vẽ

Từ dưới lên trong Canvas Tiêu đề: nền và art → `TapHint` → `TapArea` → `TitleAccountBtn` → `AudioMuteBtn` → `FirstRunBox` → `AccountMenuBox`. Hai hộp đều có nền mờ phủ kín màn (chặn chạm xuống dưới). `AccountBoxes` (sorting 1090) và `OnlineOverlay` vẽ trên cùng như hiện nay, nên hộp chọn cách mở từ hộp lần đầu nằm trên hộp lần đầu (L-036: test bấm phải đi qua raycast thật).

### 5.5 `AccountBoxes` thành prefab (cả bộ)

- Một prefab `Assets/_Project/UI/Resources/AccountBoxes.prefab`, gồm Canvas riêng (sorting 1090, scaler 1920×1080) và 6 hộp con ẩn. Script `AccountBoxesView` (MonoBehaviour, file cùng tên — L-076) giữ tham chiếu các ô và nút. Các hàm tĩnh hiện có (`ShowLink`, `ShowSignIn`, `Hide`, `IsShown`, `NewFlow`, `PasteDelaySeconds`) **giữ nguyên tên và cách gọi**, để Hồ sơ, Hộp thư và các test cũ không phải đổi. Bên trong chúng nạp prefab một lần (`Resources.Load`, giống `UiFont.Load()`) thay cho `Build()`. (*Quyết định của 🎨*: dùng Resources vì hộp dùng ở mọi scene mà không scene nào giữ.)
- Màu, cỡ và chữ nằm trong prefab (chỉnh qua Inspector). Bỏ các hằng `Color` trong code; phần này giao với bước 4(b), ghi ở mục 8.
- Prefab dựng bằng một hàm Editor (chạy lại được) và lưu thành asset. Từ đó về sau prefab là bản chính; không dựng lại bằng code lúc chạy.
- Hiện/ẩn từng hộp dùng lớp hiệu ứng ở 5.6.

### 5.6 DOTween cho hộp

- ScriptableObject `PopupTweenSettings` (một asset, ví dụ `Assets/_Project/UI/Data/PopupTween.asset`). Số đề xuất, **user duyệt cùng spec**:

| Thông số | Đề xuất |
|---|---|
| Nền mờ hiện: alpha 0 → mức mờ của hộp | 0,2 s |
| Hộp hiện: scale 0,85 → 1 | 0,25 s, `Ease.OutBack` |
| Hộp ẩn: scale 1 → 0,9 + mờ dần | 0,15 s, `Ease.InQuad` |
| Nút bấm nhún: scale 0,95 rồi về 1 | 0,08 s |

- Một lớp dùng chung (ví dụ `PopupTween.Show(RectTransform box, CanvasGroup dim, PopupTweenSettings s)` / `Hide(..., Action done)`) chỉ dùng API lõi của DOTween (`DOScale`, `DOTween.To` cho alpha), **không** dùng module `.cs` vì asmdef không gọi được (mục 3). Tween dùng thời gian không phụ thuộc `timeScale` (`SetUpdate(true)`) và bị kill khi hộp bị huỷ (`SetLink`). Bước 3 dùng lại lớp này.
- Test và ảnh chụp không chờ tween: cho phép đặt thời gian 0 trong test, hoặc test chờ tới khi hộp mở hẳn. Thuộc tính `IsShown` đúng ngay khi gọi Show.

### 5.7 Lưu dữ liệu (D-005)

- "Lần đầu" = `!LocalProgress.Exists` (file save của `SaveService`) **hoặc** save trên máy có `ShowFirstRunBox == true`.
- Thêm một ô vào `PlayerSave`: `public bool ShowFirstRunBox;` (mặc định `false`, nên save cũ đọc bằng `JsonUtility` là `false` và người đang chơi không bị hỏi). Ghi chú một dòng trong code: Reset bật, chọn xong ở Tiêu đề thì tắt.
- `GameSession.ResetToDefaults()` (đường của Reset trong Menu game, panel DEV và menu Editor khi đang Play): sau khi ghi đè `new PlayerSave()` thì đặt `Save.ShowFirstRunBox = true`, trước `Persist()`. Reset trong game vẫn về Lobby như bây giờ; lần mở Tiêu đề sau thì có hộp.
- Reset ngoài game (`SaveService.DeleteAll`) và Xoá tài khoản xoá file, nên hộp hiện lại mà không cần ô này.
- Tiêu đề đọc ô này từ save trên máy (đọc lại mỗi lần chạm vì Tiêu đề có thể mở lại trong cùng một lần chạy app). Builder chọn chỗ: ví dụ mở rộng `LocalProgress` thành `LocalProgress(Func<bool> exists, Func<bool> firstRunPending)` đăng ký ở `OnlineStartup.RegisterBase`, với `firstRunPending` đọc `new SaveService(_savePath).Load()?.ShowFirstRunBox`.
- Phải có test chặn chuyện sau này ghi file save trước khi người chơi chọn ở Tiêu đề: mở Boot → Tiêu đề trên save trống, tắt tiếng, đóng mở hộp, rồi kiểm `LocalProgress.Exists == false`.

### 5.8 Logic tách khỏi UI

Một lớp không phụ thuộc UI (ví dụ `TitleEntryRule` trong `BunDauPeo.UI` hoặc `Core`), test EditMode được:
- `ShowFirstRunBox(hasPhoneMethods, hasSave, resetPending)` → `hasPhoneMethods && (!hasSave || resetPending)`. `hasPhoneMethods` = `Available` có `UserPass` hoặc `Google`. Bản web không bao giờ có hai cách này (`allowUserPass: !WebDemo.IsWeb`, Google chưa có trên web), nên điều kiện này chính là "không phải web". Test PlayMode giả lập web bằng `LocalAccountService(userPass: false)` như các test itch.io đang làm, không cần cờ riêng. (*Quyết định của 🎨*, sau khi spec duyệt: `WebDemo.IsWeb` là hằng nên Editor không giả lập được.)
- `ShowAccountCorner(firstRun, methodsCount, busy)` → `!firstRun && methodsCount > 0 && !busy` (`firstRun` là kết quả của hàm trên).
- Bấm nút góc: `Available` chỉ có itch.io thì `AccountBoxes.ShowSignIn` như nút Tiêu đề cũ (tự bỏ qua hộp chọn, vào luồng itch.io); còn lại mở hộp Tài khoản.
- `AccountMenuButtons(isLinked)` → (link, switch).

`TitleView` chỉ đọc lớp này rồi bật/tắt object. `Update` không cấp phát bộ nhớ (L-044).

## 6. Test

**Gốc trước bước này** (stream log, 2026-12-16): EditMode 2017/2020 (đỏ 2, bỏ qua 1); PlayMode 96/114 (đỏ 7, bỏ qua 11).

**Sửa 9 test đỏ sẵn**
- EditMode `TitleSceneTests`: viết lại `Scene_ObjectsPlacedAndWired` và `Scene_TapHintWrittenByView_NoNewButton` theo bố cục mới (5.3): TapArea phủ kín; TapHint theo chỗ user đặt; nút trên Canvas là `TapArea`, `TitleAccountBtn_PH_220x110`, `AudioMuteBtn_PH_110x110` cộng các nút trong hai hộp; mọi Image/Text khác `raycastTarget = false`; không còn `box`/`clickEvent`. Giữ `Scene_HasSpeakerButton_TopRight_AndSoundBank`, thêm kiểm nút Tài khoản nằm bên trái nút tắt tiếng.
- PlayMode: `Title_TapEntersLobby` (Smoke) đi qua hộp lần đầu → Khách → Lobby. `Title_AccountButton_Visible_HiddenWhileConnecting` viết lại: lần đầu không có nút; có save thì nút hiện, ẩn khi đang kết nối. Năm test itch.io trong `ItchPlayTests`: bốn test web (`Web_Blocked_…`, `Web_Menu_LoggedIn_…`, `Web_Title_Intro_…`, `Web_WaitingLong_…`) đổi tên nút sang nút góc, giữ nguyên ý kiểm (web có itch.io thì nút góc mở thẳng luồng itch.io). `Phone_NoItch_ChooserAsBefore` đi đường mới của điện thoại: nút góc → hộp Tài khoản → Đổi tài khoản → hộp chọn cách như trước (không có nút itch.io).
- Khoảng 35 chỗ `ClickWhenReady("TapArea")` trong 10 file PlayMode (save tạm mới mỗi test, nên sẽ gặp hộp lần đầu) đổi sang một hàm dùng chung, ví dụ `TitleDriver.TapToEnter()`: chạm, nếu hộp lần đầu hiện thì bấm Khách. Nhờ vậy các test này cũng đi qua đường thật.

**Test mới (dự kiến)**

| Loại | Test | Số |
|---|---|---|
| EditMode | `TitleEntryRule`: hộp lần đầu (điện thoại chưa save / có save / có save + resetPending / web), nút góc (lần đầu, không lần đầu, không cách nào, chỉ itch.io, đang kết nối), nút hộp Tài khoản (chưa / đã liên kết) | 6 |
| EditMode | Prefab `AccountBoxes`: có đủ 6 hộp và các nút theo tên cũ; hộp chọn cách không có nút đè nhau (kiểm rect) | 2 |
| EditMode | Prefab `FirstRunBox` / `AccountMenuBox`: nút, key chữ, nền mờ chặn chạm; `account.switch_btn` có đủ vi + en | 2 |
| EditMode | `PopupTweenSettings` asset tồn tại, số trong khoảng hợp lệ; `PopupTween` ẩn xong gọi callback (thời gian 0) | 2 |
| EditMode | Reset (`SaveService.DeleteAll`) → `LocalProgress.Exists == false` | 1 |
| EditMode | `GameSession.ResetToDefaults()` → save trên đĩa có `ShowFirstRunBox == true`; save cũ không có ô này đọc ra `false` | 2 |
| PlayMode | Lần đầu → Khách → Lobby; mở lại → vào thẳng, có nút góc | 1 |
| PlayMode | Lần đầu → Đăng nhập → Huỷ → về hộp lần đầu; ✕ đóng, chạm lại mở; đăng nhập xong vào game, không mở lại hộp | 1 |
| PlayMode | Lần đầu mất mạng → Thử lại; chưa vào thì chưa có save; tắt tiếng không ghi save | 1 |
| PlayMode | Bấm Khách hai lần liền → vào game đúng một lần | 1 |
| PlayMode | Nút góc, chưa liên kết → 2 nút → Liên kết → vào game | 1 |
| PlayMode | Nút góc, đã liên kết → chỉ Đổi tài khoản; Đổi có cảnh báo khi chưa liên kết | 1 |
| PlayMode | Nút góc mất mạng → Thử lại → hộp Tài khoản mở | 1 |
| PlayMode | Reset Save Data trong Menu game → về Lobby; Boot lại → hộp lần đầu hiện → Khách → vào game; Boot lại → không còn hộp | 1 |
| PlayMode | Web giả lập (`LocalAccountService(userPass: false)`, không itch.io): save trống, không hộp, không nút góc, chạm vào thẳng | 1 |

**Số dự kiến khi xong:** EditMode 2035 test (+15), 2034 đạt, 1 bỏ qua, **0 đỏ**. PlayMode 123 test (+9), 112 đạt, 11 bỏ qua, **0 đỏ**. Số có thể lệch ±3 nếu builder gộp hay tách test; lệch thì ghi lý do trong báo cáo.

**Ảnh chụp 16:9** (`ScreenCapture1080`, VI và EN): 1a, 1b, 2b, 3a, 3b, 3c và hộp chọn cách có nút Google (kiểm không đè). So với ảnh mô phỏng.

**Lesson liên quan:** L-036 (bấm qua raycast thật), L-044 (`Update` không cấp phát), L-046 (overlay tĩnh giữ Text đã huỷ: prefab nạp lại khi scene đổi), L-052 (lớp chạm toàn màn), L-058 (chụp xong chờ 1–2 khung mới bấm), L-071 (`SetKey` không vẽ lại), L-072 (không `GetResult()` trong test), L-075 (font tiếng Việt: chữ mới dùng `UiFont.Load()`), L-076 (MonoBehaviour cùng tên file).

## 7. Các cách đã cân nhắc

| Chỗ | Các cách | Chọn | Vì sao |
|---|---|---|---|
| Biết "lần đầu" | A: file save có sẵn (`LocalProgress.Exists`) · B: thêm `PlayerSave.FirstRunChosen` | **A** (user chọn) | File được ghi đúng lúc vào game, bị xoá khi Reset ngoài game; cờ riêng cho máy mới chỉ ghi được cùng lúc với file. Rủi ro (ai đó ghi save sớm) được chặn bằng test 5.7 |
| Reset trong game (ghi lại save ngay) | thêm dấu `ShowFirstRunBox` khi Reset · Reset đưa về Tiêu đề | **thêm dấu** (user chốt #9) | Không đổi luồng Reset đang có (về Lobby); dấu mặc định `false` nên save cũ không bị hỏi |
| Nút góc | Liên kết · Đăng nhập · hộp có cả hai | **hộp có cả hai** (user chốt #1) | Khách giữ được tiến độ, mà vẫn đổi được tài khoản |
| `AccountBoxes` | cả bộ thành prefab · chỉ hộp Tiêu đề | **cả bộ** (user chốt #4) | Luồng Tiêu đề đi qua gần hết các hộp; nửa prefab nửa code khó sửa |
| Nạp prefab `AccountBoxes` | Resources · tham chiếu từ Boot · Addressables | **Resources** (🎨) | Dự án đã dùng Resources cho font; Addressables chỉ dùng cho bảng chữ, thêm vào đây làm chậm lần mở hộp đầu và phải chờ bất đồng bộ |
| DOTween với asmdef | API lõi · tạo asmdef cho module DOTween | **API lõi** (🎨) | Không đụng plugin; `DOScale` + `DOTween.To` đủ cho hộp |

## 8. Chỗ giao với bước khác và rủi ro

- **Bước 3:** dùng lại `PopupTween` + `PopupTweenSettings`; `TitlePulse` (nhấp nháy chữ) để bước 3.
- **Bước 4(a):** `AccountBoxes` đã xong ở đây; còn `OnlineOverlay`, `WaitOverlay`. **4(b):** màu `AccountBoxes` đã vào prefab, nên bỏ khỏi danh sách 4(b).
- **`TitleSceneBuilder`** không còn khớp `Title.unity` (art của user). Menu "Rebuild Title Scene" sẽ xoá art: **không chạy**. Sửa scene ở bước này làm tại chỗ bằng hàm Editor chạy lại được (như `ApplyUiFont`). Bỏ hay sửa builder thì để bước 4 hỏi user.
- File user đang sửa, không đụng: `New Animator Controller.controller`, `Assets/Settings/UniversalRP.asset`, `ProjectSettings/UnityConnectSettings.asset`. Bước này **không** sửa animator; nếu buộc phải sửa thì dừng và hỏi user.
- Web: không đổi luật. Kênh 🔨 build WebGL Development một lần để kiểm không có hộp, không có nút, chữ đủ dấu (L-075), và đo lại dung lượng (`performance.md`).
- Dung lượng: không đổi asset (user chốt #5). Prefab mới nhỏ, không có ảnh mới.

## 9. Để builder tự quyết

- Tên lớp/hàm cụ thể (`TitleEntryRule`, `PopupTween`, `TitleDriver`, `EnsureSignedInAsync`), miễn đúng hành vi ở trên.
- Cách hộp con báo "Huỷ" về hộp cha (callback hay sự kiện).
- Đường dẫn asset ScriptableObject và prefab trong `_Project/UI`.
- Cách đưa object con của `box` vào prefab `FirstRunBox` (giữ art, đổi tên theo 5.3).
