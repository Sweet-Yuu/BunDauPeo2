# Spec: Âm thanh và hiệu ứng tối thiểu cho bản demo web

> **Trạng thái:** user duyệt ảnh UI và chọn nguồn âm = **A** (tự làm/mua; 2026-12-10). 🔨 đã làm **Âm-1 + Âm-2** (mục 12), clip để trống; **Âm-3 (FX) chưa làm**.
> **Phạm vi:** bản demo itch.io (WebGL, [D-018](../../decisions/decisions.md)) phải đủ âm thanh và hiệu ứng; không gồm tinh chỉnh bản online điện thoại (làm sau khi người chơi test demo).
> **Ảnh mô phỏng:** [2026-12-10-audio-ui-mockup.html](2026-12-10-audio-ui-mockup.html) (nút Âm thanh ở Menu và Tiêu đề; user duyệt ảnh trước khi 🔨 làm UI).
> **Luật áp dụng:** [unity-workflow.md](../../guides/unity-workflow.md) mục "Hình, âm thanh, hiệu ứng tạm" (asset thay được qua Inspector, tên có `_PH`, không sinh lúc chạy), [D-005](../../decisions/decisions.md) (save chỉ qua `PlayerSave`/`SaveService`, Reset xoá hết), chỉ 16:9, tài liệu tiếng Việt, tên code tiếng Anh.

## 1. Mục tiêu
Người chơi demo nghe và thấy phản hồi cho mọi hành động chính: bấm nút, thu tiền, khách đến, nâng cấp, lên cấp, mở khoá cốt truyện, ba mini game, trận đánh, gacha. Có nút tắt tiếng và chỉnh âm lượng, nhớ qua lần mở sau. Âm thanh tạm thay được bằng file thật mà không sửa code.

## 2. Kiến trúc đề xuất (🎨 quyết, 🔨 có thể đề nghị đổi nếu code hiện tại không hợp)
| Phần | Đặt ở | Việc |
|---|---|---|
| `AudioPrefs` (dữ liệu + hàm thuần) | `Core` | `Muted`, `MusicVolume`, `SfxVolume`; `Effective(bus)` = 0 nếu `Muted`, ngược lại âm lượng của bus; kẹp 0..1. Không dính `UnityEngine.Audio` nên test EditMode được |
| `PlayerSave.Audio` | `Core/PlayerSave` | field mới `AudioPrefs Audio = new()` (mặc định đề xuất: bật tiếng, Nhạc 0,6, Hiệu ứng 0,8; **hỏi user**). Đọc save cũ không có field thì ra mặc định; `Audio` null thì coi như mặc định (như `PlayerName`). Reset Save Data ghi đè `new PlayerSave()` nên xoá luôn cài đặt âm thanh (D-005 luật 2). Không dùng `PlayerPrefs` (D-005 luật 1) |
| `ISoundPlayer` + `NullSoundPlayer` | `Core` | `Play(SoundCue)`, `PlayMusic(MusicTrack)`, `StopLoop(SoundCue)`; bản Null để test và để service không phụ thuộc phần phát |
| `SoundCue`, `MusicTrack` (enum) | `Core` | danh sách tên cue/bài (mục 3, 4) |
| `SoundBank` (ScriptableObject) | `UI` hoặc thư mục dữ liệu | map `SoundCue` → danh sách `AudioClip` (chọn ngẫu nhiên một biến thể), `volume`, `pitchJitter`, `cooldownMs`, `bus` (Music / Sfx), `loop`. Clip tạm là asset `_PH` kéo thả thay được |
| `AudioPlayer` (MonoBehaviour, sống qua đổi scene như `WaitOverlay`) | `UI` | cài `ISoundPlayer`: hồ chứa `AudioSource` (số giọng tối đa mục 6), crossfade nhạc 0,8 s, ducking, chờ mở khoá trình duyệt (mục 6), nghe `GameSession.ResetCompleted` để nạp lại prefs |
| `SoundTriggers` | `UI` | **một chỗ** đăng ký sự kiện service → `Play(cue)` (mục 3 cột "Gắn vào"). Service không biết audio; thêm hoặc bỏ âm chỉ sửa một file |
| `FxPlayer` + `FxId` | `UI` | hiệu ứng hạt, nổi số, rung (mục 7) |
Quy tắc: không gọi `AudioSource.Play` rải rác trong view; mọi âm đi qua `ISoundPlayer`. Lưu prefs: đổi trong bộ nhớ ngay, **lưu qua `SaveService` khi thả thanh trượt hoặc bấm nút** (không lưu mỗi khung hình khi kéo).

## 3. Danh sách tiếng động (SFX) cần có
Ưu tiên: **P0** = demo thiếu thì thấy trống; **P1** = nên có; **P2** = để sau nếu còn thời gian. Cột "Gắn vào" là sự kiện đã có trong code (tên theo `Assets/_Project`); chỗ ghi "🔨 kiểm" là chưa chắc có điểm gắn, 🔨 xác nhận khi làm, thiếu thì thêm sự kiện nhỏ.
| Cue | Khi nào | Gắn vào | Ưu tiên |
|---|---|---|---|
| `ui_click` | bấm nút thường | một bộ định tuyến chung cho mọi `Button` (🔨 chọn cách ít chạm nhất, **không** sửa tay từng nút) | P0 |
| `ui_deny` | nút khoá, thiếu tiền, "Sắp có", đặt đồ sai chỗ | các chỗ đã có thông báo từ chối (`MenuView`, `FurnitureCard`, `PlaceController`…) | P0 |
| `ui_back` | Quay lại, Đóng, Huỷ | bộ định tuyến chung theo tên nút/cờ | P1 |
| `ui_confirm` | OK, Xong, xác nhận | như trên | P1 |
| `tab_switch` | đổi ô thanh dưới | `HubNav` | P1 |
| `popup_open` / `popup_close` | mở/đóng hộp | `MenuBlocker`/lớp popup chung | P1 |
| `notify_new` | chấm đỏ mới ở Alerts | `NotifyView` | P2 |
| `customer_arrive` | khách thường vào cổng (chuông cửa nhẹ) | `RestaurantSimulation` (hiện chỉ có `CustomerPaid`, `ServeRated`: 🔨 kiểm/thêm sự kiện khách vào) | P1 |
| `coin_pay` | khách trả tiền | `RestaurantSimulation.CustomerPaid`; cooldown 80 ms, cao độ nhích lên theo chuỗi thu liền | P0 |
| `serve_good` / `serve_bad` | khách khen / chê | `RestaurantSimulation.ServeRated` | P1 |
| `iconic_arrive` | khách iconic xuất hiện (chuông đặc biệt) | `IconicDirector.GuestArrived` | P0 |
| `iconic_leave` | khách iconic hết hạn bỏ đi | `IconicDirector.GuestLeft` | P2 |
| `event_guest` | khách sự kiện ở cửa | `EventDirector.Opened` | P1 |
| `rain_loop` | mưa (vòng lặp nền, bus Hiệu ứng) | `WeatherService.Changed` (bắt đầu/tắt mưa) | P1 |
| `upgrade_buy` | mua/nâng cấp thành công | `UpgradeService.Changed` (lúc mua) | P0 |
| `furniture_buy` / `furniture_place` / `furniture_pickup` | mua, đặt, nhấc nội thất | `FurnitureService.Changed`, `PlaceMode.Changed` | P1 |
| `level_up` | người chơi lên cấp (nhạc ngắn) | `PlayerLevelService.Changed` | P0 |
| `quality_star` | tăng một sao chất lượng | `RestaurantService.ProfileChanged` (🔨 kiểm lúc sao đổi) | P2 |
| `afk_report` | popup báo cáo AFK có tiền | `AfkPopup` | P1 |
| `reward_claim` | nhận quà nhiệm vụ/thư/quà | `MissionService`, `MailService`, `GiftService` (`Changed` lúc nhận) | P1 |
| `story_unlock` | mở khoá cốt truyện mới | `AffinityService.StoryOpened` / `StoryUnlockPresenter` | P0 |
| `affinity_up` | khách lên mức thân thiết | `AffinityService.Changed` (🔨 kiểm lúc lên mức) | P1 |
| `mg_start` / `mg_win` / `mg_lose` | vào ván, thắng, thua mini game | `MiniGameLauncher`, `MiniGameFrame` | P0 (win, lose), P1 (start) |
| `mg_timer_warn` | 10 giây cuối (tích tắc) | `MiniGameFrame` | P1 |
| `card_flip` / `card_match` / `card_mismatch` | Lật hình | `MemoryGameScreen` | P0 |
| `tile_pick` / `tile_connect` / `tile_shuffle` | Nối cặp: chọn ô, nối xong cặp, xáo | `ConnectGameScreen` | P0 |
| `key_tap` / `row_submit` / `letter_hit` / `letter_near` / `letter_miss` | Wordle: gõ chữ, nộp hàng, ô xanh/vàng/xám lật lần lượt | `WordleGameScreen` | P0 (tap, submit, hit), P1 còn lại |
| `battle_start` / `battle_win` / `battle_lose` | vào trận, thắng, thua | `BattleView` (🔨 kiểm điểm gắn trong `CombatService`/`BattleSession`) | P0 |
| `hit_light` / `hit_heavy` / `heal` / `unit_down` | đòn thường, đòn mạnh, hồi máu, một bên ngã | `BattleView`/`BattleUnitView` theo kỹ năng (`Skill_BasicStrike`, `Skill_PowerStrike`, `Skill_Finisher`, `Skill_Heal`, `EnemySkill_*`) | P0 (hit_light, unit_down), P1 còn lại |
| `boss_roar` | boss ra chiêu (`EnemySkill_Roar`, `Enemy_RatKing`) | `BattleView` | P2 |
| `auto_toggle` | bật/tắt AUTO | `BattleActionPanel` | P2 |
| `gacha_pull` / `gacha_reveal_low` / `gacha_reveal_mid` / `gacha_reveal_top` | quay; lật ra nhân vật theo độ hiếm (gom theo số mức `Rarity` hiện có, 🔨 xác nhận) | `GachaView`, `GachaRevealSequence`, `GachaRevealView.Finished` | P0 (pull, reveal), tách ba mức P1 |
Tổng: ≈ 45 cue (P0 ≈ 17). Mỗi cue có 1 clip tối thiểu; `ui_click`, `coin_pay`, `hit_light`, `card_flip` nên có 2–3 biến thể (đề xuất, giảm cảm giác lặp).

## 4. Nhạc nền
| Track | Khi nào | Ghi chú |
|---|---|---|
| `bgm_title` | Tiêu đề | vòng lặp |
| `bgm_restaurant` | Lobby và mọi trang hub (Nhân vật, Cốt truyện, Màn chơi, Gacha, Menu) | một bài cho cả hub, đỡ ngắt khi đổi tab |
| `bgm_minigame` | ba mini game | một bài chung |
| `bgm_battle` | trận đánh | vòng lặp nhanh hơn; boss dùng chung (bài riêng `bgm_boss` là P2) |
Quy tắc: đổi track thì crossfade 0,8 s; khi phát nhạc ngắn (`level_up`, `mg_win`, `mg_lose`, `battle_win`, `battle_lose`, `story_unlock`) thì giảm nhạc nền xuống còn 40% trong thời gian đó (ducking). Vào mini game: tạm dừng `bgm_restaurant`, thoát thì tiếp tục. Mỗi bài tối thiểu 30 giây vòng lặp khớp đầu-cuối (**hỏi user** nếu muốn dài hơn).

## 5. Giao diện cài đặt (xem ảnh mô phỏng)
- **Menu** (ô thứ 6 thanh dưới): thêm mục **Âm thanh**: nút **Bật/Tắt tiếng** + thanh trượt **Nhạc** + thanh trượt **Hiệu ứng** (không có thanh "Tổng", **đề xuất**; user muốn thêm thì nói). Kéo thanh Nhạc nghe nhạc đổi to nhỏ; kéo thanh Hiệu ứng phát `ui_click` khi thả. Tắt tiếng thì hai thanh mờ nhưng vẫn kéo được, bật lại nghe đúng mức cũ.
- **Tiêu đề**: nút loa tròn góc trên-phải (bản web người chơi thấy ngay; chưa vào game đã tắt được). Bấm đổi trạng thái, cùng một `AudioPrefs`.
- Tên object `_PH` đề xuất: `AudioMuteBtn_PH_110x110`, `AudioSection_PH_1080x320`, `MusicSlider_PH_640x20`, `SfxSlider_PH_640x20`. Nút tròn dùng hình tròn có sẵn; không bo góc chỗ khác.
- Chữ có 2 ngôn ngữ như phần còn lại (`MenuViewText`).

## 6. Bản web (WebGL)
- **Trình duyệt chặn âm thanh tới khi có thao tác đầu**. Lần chạm "Chạm để bắt đầu" là thao tác đó. Quy tắc: `AudioPlayer` ghi nhớ track/loop đang cần; chưa có thao tác đầu thì không phát và không báo lỗi; có thao tác đầu (chuột, phím, chạm) thì mở khoá rồi phát đúng track hiện tại. Nút loa ở Tiêu đề bấm cũng tính là thao tác đầu. 🔨 thử trên Chrome thật (đã có bản web); Safari/Firefox nếu user có để thử thì nêu, **không đoán** hành vi.
- **Tab bị ẩn / mất focus**: tạm dừng âm thanh (`OnApplicationFocus`/`pause`), trở lại thì tiếp. AFK tab nền vẫn chạy logic, chỉ không phát tiếng (user đã xác nhận AFK tab nền chạy tốt 2026-12-10).
- **Số giọng đồng thời**: đề xuất tối đa 12 `AudioSource` cho Hiệu ứng, 2 cho Nhạc (crossfade). Giới hạn này là **số tạm**, 🔨 đo trên bản web rồi chốt.
- **Định dạng và dung lượng** (chưa đo, 🔨 chốt): SFX ngắn mono, nạp sẵn (`Decompress On Load`); nhạc nén (`Compressed In Memory`), có `Streaming` hay không trên WebGL thì 🔨 kiểm. Dung lượng âm thanh phải nằm trong ngân sách bản web release (giới hạn hiện có trong [unity-workflow.md](../../guides/unity-workflow.md): ≤ 50 MB nén; 🔨 đo dung lượng hiện tại rồi báo phần còn lại cho âm thanh, **hỏi user** nếu không đủ).
- Importer riêng cho thư mục âm thanh như `RestaurantArtImporter` (mono cho SFX, cờ nén theo loại) để file thật thả vào nhập đúng cài đặt.
- Bản web không dùng `UnityEngine.Microphone` hay âm thanh từ mạng.

## 7. Hiệu ứng (FX)
Hình tạm dùng sprite có sẵn (`Square_PH_64x64`, `Coin_PH_38x38`) và hình hình học của Unity; prefab `ParticleSystem` là asset trong `Assets/_Project/Art/Fx/` do script Editor dựng (không sinh lúc chạy), tên `Fx<Tên>_PH`, thay bằng prefab thật qua `SoundBank`-kiểu bảng `FxBank` (ScriptableObject) hoặc kéo trực tiếp.
| Fx | Khi nào | Đặt ở đâu | Ưu tiên |
|---|---|---|---|
| `FxCoinBurst` + chữ nổi `+N` | khách trả tiền | tại quầy thu ngân/khách vừa trả (`RestaurantSimulation.CustomerPaid`) | P0 |
| `FxFloatText` (chữ nổi lên rồi mờ) | `+Coin`, `+EXP`, `+điểm thân thiết`, sát thương trận | dùng chung, hồ chứa ~20 đối tượng | P0 |
| `FxLevelUp` | lên cấp | trong `LevelUpPopupView` (hạt rơi quanh hộp) | P0 |
| `FxStoryUnlock` | mở khoá cốt truyện | quanh ô Cốt truyện và popup mở khoá | P1 |
| `FxUpgrade` | mua nâng cấp | quanh thẻ vừa mua (`UpgradeCardView`) | P1 |
| `FxPlacePuff` | đặt/nhấc nội thất | tại ô đích (bụi nhỏ) | P1 |
| `FxIconicArrive` | khách iconic đến | vòng sáng quanh khách tại cổng (`IconicWorldView`) | P1 |
| `FxRain` | mưa | lớp hạt mưa trên `WeatherTint_PH` (đã có lớp phủ màu) | P1 |
| `FxHit`, `FxHeal`, `FxDown` | trận đánh | tại đơn vị bị đánh/được hồi/ngã | P0 (`FxHit`, `FxDown`), P1 còn lại |
| `FxConfetti` | thắng mini game, thắng trận | giữa màn kết quả | P1 |
| `FxGachaReveal` | lật nhân vật | ba mức theo độ hiếm | P1 |
| Rung camera/UI | boss ra chiêu, thua trận (camera, biên độ nhỏ); `ui_deny` (rung ngang nút 0,2 s) | coroutine nhỏ, không thư viện ngoài | P1 |
Giới hạn kỹ thuật (đề xuất, 🔨 đo): mỗi vụ nổ ≤ 30 hạt, tối đa 6 vụ cùng lúc, dùng hồ chứa (không `Instantiate` mỗi lần), không bật khi tab ẩn. Không có nhấp nháy mạnh toàn màn (an toàn cho người nhạy sáng). Chưa làm tuỳ chọn "Giảm hiệu ứng" trong bản demo (nêu để user biết).
Trận đánh có thể **đã có** số sát thương hoặc hiệu ứng riêng: 🔨 kiểm hiện trạng `BattleView` trước khi thêm để khỏi trùng.

## 8. Nguồn âm thanh (**user chọn**)
Chưa tải bất kỳ file nào; mọi nguồn dưới đây chờ user duyệt (và duyệt giấy phép từng gói) trước khi đưa vào `Assets`.
| Lựa chọn | Mô tả | Ưu | Nhược |
|---|---|---|---|
| **A. User tự làm hoặc mua/thuê** | user (hoặc người nhờ) làm theo danh sách mục 3–4, 🎨 giao bảng tên file đích | khớp chất giọng game, giấy phép thuộc user | tốn thời gian/tiền, **hỏi user** ngân sách và hạn |
| **B. Gói miễn phí giấy phép rõ ràng** | ví dụ gói âm thanh giao diện/va chạm của Kenney (CC0), mục CC0 của OpenGameArt/Freesound/itch.io; nhạc nền chọn bài CC0 hoặc ghi công theo CC-BY | miễn phí, chất lượng ổn, đủ nhanh cho demo | phải đọc giấy phép từng file; CC-BY cần ghi công (tạo `docs/release/credits.md`); giọng không đồng nhất; user phải duyệt gói cụ thể |
| **C. Agent tạo âm tạm bằng script** | script công cụ `tools/gen_audio.py` (như `gen_restaurant_art.py`) tổng hợp WAV bíp/chuông/vòng nhạc đơn giản, lưu thành asset `_PH` (không sinh lúc chạy) | không phụ thuộc ai, có ngay để 🔨 nối dây và test | nghe rất "máy", nhạc nền thô; chỉ để thay sau, không đủ cho demo công khai nếu user chê |
**Đề xuất 🎨:** làm C trước cho P0 để 🔨 nối dây và thử trên web ngay, song song user chọn A hoặc B cho bản demo công khai. Không đoán giấy phép: user duyệt gói (tên + link + giấy phép) rồi mới thêm, ghi vào `docs/release/credits.md`.

## 9. Kiểm thử
- `AudioPrefsTests`: `Effective` đúng khi tắt tiếng/kẹp 0..1; mặc định đúng.
- `SaveServiceTests` (thêm): save cũ không có `Audio` đọc ra mặc định; `Audio` null thì an toàn; lưu rồi nạp lại đúng; **Reset Save Data** đưa về mặc định (D-005).
- `SoundTriggersTests`: với `ISoundPlayer` giả ghi lại cue, bắn từng sự kiện service (`CustomerPaid`, `GuestArrived`, `StoryOpened`, `Changed` lúc mua…) thì đúng cue được gọi, đúng một lần; cooldown (`coin_pay`) hoạt động.
- `SoundBankTests` (Editor): mọi cue P0 có ≥ 1 clip; id không trùng.
- PlayMode: Boot → Title → Lobby không ném lỗi khi **không có thiết bị âm thanh**; chưa có thao tác đầu thì `AudioPlayer` không phát và không lỗi.
- Thử tay trên bản web Chrome: chưa chạm thì im; chạm xong nhạc Tiêu đề; chuyển tab trình duyệt thì dừng, quay lại thì tiếp; tắt tiếng + F5 vẫn tắt; Reset thì bật lại mặc định.

## 10. Việc cho 🔨 (chia đợt, ước chưa đo; khoá Unity 👑 giữ)
| Đợt | Nội dung | Dừng khi |
|---|---|---|
| Âm-1 | `AudioPrefs`, `PlayerSave.Audio`, `ISoundPlayer`/`Null`, `SoundCue`/`MusicTrack`, `SoundBank`, test mục 9 (logic) | EditMode xanh |
| Âm-2 | `AudioPlayer`, importer âm thanh, `SoundTriggers`, mở khoá web, UI Menu + nút loa Tiêu đề (sau khi user duyệt ảnh mô phỏng), clip tạm C cho P0 | thử tay Chrome mục 9 |
| Âm-3 | `FxPlayer`/`FxBank`, prefab `_PH`, gắn P0/P1, rung, ngân sách dung lượng + hiệu năng | ảnh/video bản web khớp; dung lượng trong ngân sách |

## 11. Câu hỏi chờ user (mỗi câu có đề xuất)
1. **Nguồn âm thanh** (mục 8): A / B / C? Đề xuất: C ngay cho P0, B (hoặc A) cho bản công khai.
2. **Mặc định âm lượng**: bật tiếng, Nhạc 0,6, Hiệu ứng 0,8? Đề xuất: đúng như vậy (demo mở lên có tiếng sau lần chạm đầu).
3. **Nhạc**: 4 bài vòng lặp (Tiêu đề, Quán, Mini game, Trận) có đủ không? Đề xuất: đủ cho demo; bài boss riêng để sau.
4. **Nút tắt tiếng**: ở Menu và Tiêu đề (xem ảnh) có ổn? Đề xuất: ổn; không thêm thanh "Tổng".

## 12. Hiện trạng code Âm-1/Âm-2 (🔨, 2026-12-10)
- **Quyết định user:** nguồn âm A, không tạo clip tạm bằng script, không tải file ngoài. `SoundBank_PH` (`Assets/_Project/Audio/`) có sẵn slot cho mọi `SoundCue` và `MusicTrack` (nhãn `ui_click_PH`, `bgm_title_PH`…), **clip trống = im lặng, không lỗi**. User thả clip vào Inspector; không sửa code. Mặc định: bật tiếng, Nhạc 0,6, Hiệu ứng 0,8.
- **Test thay đổi so với mục 9:** bỏ "mọi cue P0 có ≥ 1 clip"; thay bằng "mọi enum có đúng một slot", "id không trùng", "clip rỗng và không có thiết bị âm thanh không ném lỗi".
- **File:** `Core/AudioPrefs.cs` (`AudioPrefs`, `SoundSettings`), `Core/SoundCue.cs` (`SoundCue`, `MusicTrack`, `ISoundPlayer`, `NullSoundPlayer`), `PlayerSave.Audio`, `UI/SoundBank.cs`, `UI/AudioPlayer.cs`, `UI/SoundTriggers.cs`, `UI/AudioMuteButton.cs`, `UI/AudioSettingsPanel.cs`, `Editor/AudioBuilder.cs`. `GameBootstrap` tạo `SoundSettings` từ bản đệm; `OnlineStartup` nối vào session (Bind) và `ResetCompleted`.
- **Lưu:** `SoundSettings.Commit()` khi bấm nút hoặc thả thanh trượt (kéo chỉ đổi trong bộ nhớ). Đổi ở Tiêu đề trước khi có session thì thắng bản server khi vào game (`Bind`). Reset ghi đè `new PlayerSave()` nên về mặc định.
- **Bộ định tuyến nút:** `AudioPlayer` bắt lần chạm đầu của con trỏ, raycast UI: trúng `Button` bật = `ui_click`, `Button` tắt = `ui_deny`; không sửa tay từng nút. `ui_back`/`ui_confirm`/`tab_switch`/`popup_*` chưa tách (cần quy ước tên nút).
- **Nhạc theo scene:** Title→`bgm_title`, Restaurant→`bgm_restaurant`, Battle→`bgm_battle`; mini game đổi trong `MiniGameFrame` (vào = `bgm_minigame`, đóng/huỷ = về `bgm_restaurant`). Crossfade 0,8 s, ducking 40% cho cue có cờ `Duck`.
- **Web:** chưa có thao tác đầu (chuột/chạm/phím) thì không phát, chỉ nhớ bài; tab mất focus thì `AudioListener.pause`. **Chưa thử trên Chrome thật.**
- **Điểm gắn "🔨 kiểm" (kết quả):**
  | Cue | Kết quả |
  |---|---|
  | `customer_arrive` | **Chưa nối**: `RestaurantSimulation` không có sự kiện khách vào, chỉ `CustomerPaid`/`ServeRated`. Cần thêm sự kiện nhỏ. |
  | `serve_good/bad` | Nối `ServeRated`: tỉ lệ chờ/kiên nhẫn < 1 = khen, ≥ 1 = chê (suy từ code, chưa nghe thử). |
  | `quality_star` | **Chưa nối**: `ProfileChanged` bắn cả khi không đổi sao. |
  | `upgrade_buy` | Nối `UpgradeService.Changed` (có thể bắn cả khi server áp lại state; chưa kiểm). |
  | `furniture_buy/place/pickup` | **Chưa nối**: `FurnitureService.Changed` gộp mua/đặt/nhấc/nhận quà. |
  | `reward_claim` | **Chưa nối**: `Changed` của Mission/Mail/Gift bắn cả khi không nhận. |
  | `affinity_up` | Nối ở `MiniGameFrame.Finish` (khi `LeveledUp`); chưa nối cho đường khác. |
  | `battle_start/win/lose` | start = nạp scene Battle; win/lose = `BattleResultView.Show`. |
  | `hit_light/heal/unit_down` | Nối trong `BattleView.Impact`; `hit_heavy` chưa tách (không có cờ đòn mạnh trong kết quả). |
  | `gacha_pull/reveal_*` | Nối `GachaRevealView.Play` và `ShowReveal` (R=low, SR=mid, SSR=top). |
  | Mini game: `card_*`, `tile_*`, `key_tap`, `row_submit`, `letter_*`, `mg_timer_warn` | **Chưa nối** (màn con chưa có điểm gắn chung). |
  | `afk_report`, `notify_new`, `rain_loop` | `rain_loop` nối `WeatherService.Changed`; `afk_report`, `notify_new` chưa nối. |
- **Dựng lại scene:** `TitleSceneBuilder`/`NavBarBuilder` dựng lại **từ đầu**: sprite hay chỉnh tay gán trong scene Title/Restaurant bị ghi đè. Clip âm **không** bị ghi đè vì nằm trong asset `SoundBank_PH` (builder chỉ thêm slot thiếu, giữ clip).


## 13. Âm-3 / Đợt 5 (🔨, 2026-12-10): FX và nối cue còn thiếu
**FX** (`UI/Scripts/UiFxBurst.cs`, `FxBank.cs`, `FxLayer.cs`, `FxHooks.cs`, `Editor/FxBuilder.cs`):
- Canvas của game là **Screen Space Overlay** nên `ParticleSystem` không hiện trên UI; hạt dựng bằng **Image con trong prefab** `Assets/_Project/Art/Fx/Fx<Tên>_PH.prefab` (≤ 30 hạt, tối đa `FxLayer.MaxActive` = 6 vụ cùng lúc, hồ chứa tái dùng, bỏ vụ thừa). Sprite tạm = `Square_PH_64x64`, `Coin_PH_38x38`. `FxBank_PH.asset` giữ id → prefab; thay prefab thật bằng cách kéo vào slot (dựng lại scene không đè slot đã gán).
- `FxLayer` là Canvas con `sortingOrder 20` (trên mọi hộp, không nhận chạm), có ở scene Quán (kèm `FxHooks`) và scene Trận. `Fx.BurstAt/BurstWorld/BurstScreenCenter/Shake` là cổng gọi, không có layer thì im.
- Đã gắn: `FxCoinBurst` (khách trả tiền, tại ô Coin HUD; chữ nổi `+N` đã có sẵn ở `RestaurantHud` nên không làm `FxFloatText` thứ hai), `FxLevelUp`, `FxStoryUnlock` (popup truyện khách quen và truyện màn), `FxUpgrade` (tâm màn: `UpgradeTestPanel`), `FxPlacePuff` (đặt/nhấc nội thất, tại điểm chạm cuối), `FxIconicArrive` (cửa quán), `FxRain` (lặp tới khi tạnh), `FxHit`/`FxHeal`/`FxDown` (`BattleView.Impact`; số sát thương đã có sẵn), `FxConfetti` (thắng trận, thắng mini game), `FxGachaReveal` ×3 theo độ hiếm. Rung: `ui_deny` rung nút 0,2 s, boss ra chiêu (rung sân), thua trận (rung bảng kết quả).
- **Chưa làm / sai khác:** không có tuỳ chọn "Giảm hiệu ứng" (đúng spec); "không bật khi tab ẩn" chỉ nhờ `AudioListener.pause`/trình duyệt hạn chế khung hình, chưa có cờ riêng; `FxUpgrade` ở tâm màn vì thẻ nâng cấp là panel thử; `FxPlacePuff` theo điểm chạm chứ chưa theo ô đặt; rung camera thế giới quán không làm (chỉ UI). **Chưa đo** dung lượng và hiệu năng trên bản web.
**Cue nối thêm** (sự kiện nhỏ, chỉ bắn khi thật sự đổi):
| Cue | Nối bằng |
|---|---|
| `customer_arrive` | `RestaurantSimulation.CustomerArrived` (bắn trong `Spawn`) |
| `quality_star` | `SoundTriggers` so `Quality.Stars` sau `ProfileChanged`/`Upgrades.Changed`/`Furniture.Changed`, chỉ khi tăng |
| `furniture_buy/place/pickup` | `FurnitureService.Acted` (`Bought`, `Placed`, `PickedUp`; làm tươi không bắn) |
| `reward_claim` | `MissionService.Claimed`, `GiftService.Claimed` (chỉ lúc nhận thành công; thư không có thưởng riêng) |
| `ui_back/ui_confirm/tab_switch` | `SoundRoute.ForButton` theo tên nút (Back/Close/Cancel/No/Later; Confirm/Yes/Done/Ok; `NavTab*`) |
| `popup_open/popup_close` | `PopupSound` gắn trong `NavBarBuilder.OverBar` (mọi hộp OverBar; bỏ 5 khung đầu của scene); **hộp của scene Tiêu đề chưa có** vì chưa dựng lại Title (sẽ ghi đè sprite chỉnh tay) |
| `notify_new` | `NotifyView` lúc chấm đỏ Alerts chuyển tắt → bật |
| `afk_report` | `AfkPopup.Show` |
| `hit_heavy` | `BattleView.Impact` khi kỹ năng không phải đòn thường (Skill/Ultimate) |
| `boss_roar` | địch dùng kỹ năng đánh cả đội |
| Lật hình: `card_flip/match/mismatch`, `mg_start/win/lose` | `MemoryGameScreen` (màn này không qua `MiniGameFrame` nên trước đó thiếu cả start/win/lose) |
| Nối cặp: `tile_pick/connect/shuffle` | `ConnectGameScreen` (qua `MiniGameCues.Connect`) |
| Wordle: `key_tap`, `row_submit`, `letter_hit/near/miss` | `WordleGameScreen`; cả hàng chỉ phát **một** cue theo dấu tốt nhất (chưa lật từng ô lần lượt) |
| `mg_timer_warn` | `TimerWarning` (mỗi giây trong 10 giây cuối) ở `MiniGameFrame` và `MemoryGameScreen` |
Còn bỏ: `tab_switch` cho nút ngoài `NavTab*` (đủ cho thanh dưới); `iconic_leave`/`event_guest` giữ nguyên như Âm-2.
