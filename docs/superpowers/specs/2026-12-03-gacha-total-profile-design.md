# Gacha: Pull again/Cancel tại Total, và ProfilePopup mới

> **Đọc khi:** làm hai việc nhỏ của đợt "Vẽ lại quán" (user playtest 2026-12-03): (7) bỏ popup Pull again của Gacha, (9) dựng lại ProfilePopup.
> **Cập nhật khi:** user đổi bố cục hai màn, hoặc luật đổi tên.
> Kế hoạch: [plans/2026-12-03-gacha-total-profile.md](../plans/2026-12-03-gacha-total-profile.md). Hai việc độc lập, mỗi việc một phiên 🔨 (user muốn test trực quan từng phần).

Ảnh mô phỏng: user duyệt 2026-12-03 (bản 2) ở kênh 🎨 · Vẽ lại quán, 4 tỉ lệ 16:9, 16:10, 4:3, 20:9 tai thỏ. Ảnh nằm trong phiên đó, chưa lưu file; 🔨 dựng theo mô tả dưới đây, nếu mơ hồ thì hỏi 🧭, không đoán.

## Việc 7. Gacha: Pull again và Cancel ngay tại Total

**Hiện tại** (đã kiểm code): Total (`GachaTotalView`) có nút OK. Bấm OK thì `GachaView.OpenRollAgain` ẩn Total, mở `GachaRollAgainPopup` (hộp 900×540: tiêu đề, dòng thiếu Gem, nút "Quay tiếp ·giá", nút "Để sau"). `RollAgain` quay lại cùng loại (đơn/mười); `Dismiss` đóng và về trang roll.

**Mới:**
- Bỏ OK và bỏ popup. Hai nút nằm dưới `TotalPanel`: **Cancel bên trái, Pull again bên phải** (nhãn Pull again có giá, như `GachaViewText.RollAgainLabel`).
- Thiếu Gem: nút Pull again xám (không bấm được) và dòng cảnh báo `GachaViewText.InsufficientGemText` nằm ngay trên hàng nút; đủ Gem thì dòng này rỗng. Luật bật nút vẫn là `GachaViewText.CanRollAgain`.
- Cancel làm đúng việc `Dismiss` làm hôm nay; Pull again làm đúng việc `RollAgain` làm hôm nay.
- Xoá `GachaRollAgainPopup` (script và object `RollAgainPopup` trong `GachaSceneBuilder`); các hằng/khoá chữ chỉ popup dùng (`gacha.roll_again_title`, `RollAgainSize`, ...) xoá nếu không nơi khác dùng (grep trước khi xoá). Nút Cancel dùng khoá chữ có sẵn nếu có, không thì thêm `gacha.cancel`, cả hai ngôn ngữ.
- Hai nút nằm trong vùng an toàn (safe area) và không đè `TotalPanel` (đã có test chống đè với OkButton: đổi sang hai nút mới).

**Không đổi:** luật gacha (tỉ lệ, pity, giá, chốt rút), ví/tiền, server, save, Reset. Chỉ đổi cách bấm. Vì vậy không có mục D-005 cho việc này.

**Chỗ đụng:**

| Chỗ | Việc |
|---|---|
| `UI/Scripts/GachaTotalView.cs` | `OkClicked` thành hai sự kiện (`CancelClicked`, `PullAgainClicked`); nhận nhãn, trạng thái bật, dòng cảnh báo |
| `UI/Scripts/GachaView.cs` | bỏ `_rollAgainPopup` và `OpenRollAgain`; nối hai sự kiện mới vào `Dismiss` và `RollAgain` |
| `UI/Scripts/GachaRollAgainPopup.cs` (+ `.meta`) | xoá |
| `UI/Scripts/GachaViewText.cs` | giữ `RollAgainLabel`, `CanRollAgain`, `InsufficientGemText`; có thể thêm hàm cho Cancel |
| `Editor/GachaSceneBuilder.cs` | dựng hai nút dưới `TotalPanel` thay `OkButton`; bỏ khối popup; nối `SerializedObject` |
| `Tests/GachaSceneTests.cs` | bỏ `_rollAgainPopup` khỏi danh sách trường nối; bỏ khối assert `GachaRollAgainPopup`; sửa test `OkButton must sit below TotalPanel` thành hai nút mới (dưới panel, không đè nhau, trong màn) |
| `Tests/PlayMode/SmokeLoopTests.cs` | 3 chỗ gọi `GachaView.Dismiss` bằng reflection (dòng ~696, 964, 1220): kiểm còn đúng; nếu đường bấm đổi thì sửa theo; thêm kịch bản bấm Pull again tại Total |
| `Tests/GachaViewTextTests.cs` | giữ nguyên (các hàm chữ không đổi) |

## Việc 9. ProfilePopup

**Hiện tại:** `NavBarBuilder.BuildProfilePopup`: hộp 1200×800 giữa màn, nền tối 0,5; cột trái (avatar lớn, ô nhập tên, gợi ý, dòng ID, nút Sao chép có chữ, trạng thái), cột phải (nhãn, lưới avatar cuộn 640×460, đã có ScrollRect), nút Đóng ở đáy. Tên lưu khi đóng hoặc khi sửa ô nhập (`ProfilePopup` dòng ~88 và ~198).

**Mới (theo ảnh duyệt):**

1. **Hộp rộng ra hai bên:** khoảng 78% bề ngang ở 16:9, 84% ở 16:10, 92% ở 4:3 (dung sai 2%; bản đã làm: 16:10 ≈ 83%, chấp nhận); ở màn dài tai thỏ hộp nằm trong safe area (không vượt). Chiều cao giữ như hôm nay. Rìa ngoài hộp tối hơn (alpha nền 0,5 lên khoảng 0,85).
2. **Khung avatar cuộn:** vẫn là lưới trong `ScrollRect` nhưng khung to hơn, nhiều cột hơn khi hộp rộng (7 cột ở 16:9, 5 đến 6 cột ở 4:3; bản đã làm 6 cột, chấp nhận; cột theo bề rộng khung). Làm theo L-045: `ConfigureScroll`, ô trong hàng là Button, lăn chuột chạy.
3. **Link account và Gift code:** hai nút nằm ngay dưới khung avatar, cùng hàng, mỗi nút nửa bề rộng khung.
   - **Link account GIỮ luồng thật** (🧭 chốt phương án A sau khi 🔨 phát hiện, 2026-12-03). ProfilePopup đã có dòng Tài khoản và nút `ProfileAccountBtn_PH_160x55` gọi `AccountBoxes.ShowLink` (liên kết Google hoặc tên + mật khẩu qua `IAccountService`; Conflict thì chuyển tài khoản). Ba test PlayMode dựa vào đó: `AccountPlayTests`, `OnlinePlaytest2`, `SmokeLoopTests`. Nút mới thay chỗ nút cũ (đổi tên/vị trí cho khớp ảnh), vẫn gọi `OpenLink`; khi đã liên kết thì **hiện trạng thái đã liên kết** (nút tắt), không ẩn. Chỉ sửa tên nút hoặc đường dẫn trong ba test nếu đổi.
   - **Gift code: "Sắp có"** + `// TODO(user)`. Code không có khái niệm "mã quà" (`GiftService` chỉ nhận quà server theo `giftId`). Bấm ra dòng trạng thái "Sắp có" (cách `HubNav` đã dùng cho Shop). Chỉ test nút có mặt và bấm ra "Sắp có".
   - *Bản đầu của mục này ghi sai "chưa có UI nào gọi IAccountService" và cho cả hai nút "Sắp có"; đã sửa.*
4. **ID và sao chép:** dòng ID ở **góc dưới cùng bên trái** của hộp; nút Sao chép là **icon, không chữ**, nằm cùng hàng ngang với ID, kế bên phải. Dòng "Đã chép" hiện cạnh icon vài giây như hôm nay. ID dài vẫn co chữ vừa dòng (L-039: không để co dưới cỡ đọc được).
5. **Tên:** không còn ô nhập trên hộp chính. Tên hiện dạng chữ, kế bên là **nút icon bút**. Bấm bút mở hộp con nhỏ:
   - ô nhập (tối đa `PlayerNameRule.MaxLength` = 12, chuẩn hoá bằng `PlayerNameRule.Normalize`), nút **Xác nhận**, nút Huỷ;
   - nếu đang bị khoá: ô nhập và Xác nhận tắt, hiện dòng "Còn N ngày" (làm tròn lên);
   - nếu miễn phí: hiện dòng "Đổi tên lần đầu miễn phí".
   - Hộp con vẽ trên thanh (`NavBarBuilder.OverBar`), như các hộp xác nhận khác.
6. Nút Đóng ở đáy giữa như cũ. Mọi chữ qua `UiText`, cả tiếng Việt và tiếng Anh; không dùng ảnh mới, icon bút/sao chép dùng hình có sẵn của Unity hoặc ký tự (luật hình tạm của dự án), tên placeholder `<Tên>_PH_<w>x<h>`.

### Luật đổi tên (luật mới, user chốt 2026-12-03)

- **Lần đầu miễn phí.** Sau mỗi lần đổi thành công, phải chờ **30 ngày** mới được đổi lại.
- "Lần đầu" = `PlayerSave.NameChangedUtcTicks == 0` (chưa từng ghi mốc). Save cũ đã có tên nhưng chưa có mốc: được một lần đổi miễn phí (chấp nhận được, ghi rõ).
- Mốc ghi bằng **ticks UTC** (`long`, 0 = chưa từng), không dùng chuỗi ngày, tránh lỗi múi giờ/định dạng.
- Đổi sang đúng tên đang dùng: không tính là đổi, không ghi mốc, không khoá.
- Tên rỗng sau khi chuẩn hoá: không nhận (giữ tên cũ), không ghi mốc.
- **Nơi ghi luật:** hàm thuần tĩnh `NameChangeRule` (Core hoặc cạnh `PlayerNameRule`): `DaysLeft(lastTicks, nowTicks)` và `CanChange(...)`; `GameSession.RenamePlayer(name)` kiểm luật rồi ghi `PlayerName` và mốc trong cùng một lần `Persist`. UI chỉ hỏi `PlayerProfile` (thêm `NameDaysLeft`, `TryRename`); UI không tự tính ngày.
- **Chỉ chặn ở máy:** tên người chơi là `PlayerSave.PlayerName` (client), **không** nằm trong state server (🧭 đã kiểm trên `origin/main`: không thấy ở Rules/ServerModule). Vì vậy luật này không thể ép từ server, và đổi giờ máy lách được. Dùng đồng hồ có sẵn: `IClock` (`ServerClock` đã có, như AFK/thời tiết), không thêm gì ngoài `PlayerSave`. Không đổi server.
- **D-005 (save/Reset):**
  - Field mới `PlayerSave.NameChangedUtcTicks` (long = 0) nằm trong `PlayerSave`, ghi qua `SaveService`.
  - Reset Save Data xoá về 0 vì `ResetToDefaults` ghi đè cả `PlayerSave` (đã có test mẫu `GameSessionTests` dòng ~360-370: thêm assert cho mốc).
  - Save cũ thiếu field: `JsonUtility` cho 0; có test như dòng ~383 (`{"Version":1,...}`).
  - Cloud sync: kiểm `ServerStateApplier.ToUploadJson` và `CloudSyncTests` không làm rơi hay từ chối field mới (field nằm trong save tải lên/xuống như `PlayerName`).
- Nhiệm vụ `new_name` (`MissionService`: `PlayerName` khác rỗng) giữ nguyên.

**Chỗ đụng:**

| Chỗ | Việc |
|---|---|
| `Core/Scripts/PlayerSave.cs` | thêm `NameChangedUtcTicks` |
| `Core/Scripts/` (mới) hoặc `UI/Scripts/PlayerNameRule.cs` | `NameChangeRule` (hàm thuần) |
| `Core/Scripts/PlayerProfile.cs` | thêm `NameDaysLeft`, `TryRename` (trả enum/kết quả: Ok, Locked, Empty, SaveFailed), vẫn bắn `Changed` |
| `Boot/Scripts/GameSession.cs`, `Boot/Scripts/OnlineStartup.cs` (dòng ~267) | `RenamePlayer`; nối vào `PlayerProfile` (thêm hàm vào constructor); `SetPlayerName` cũ chỉ còn cho test hoặc xoá nếu không ai gọi |
| `UI/Scripts/ProfilePopup.cs` | bỏ `_nameInput`; thêm nút bút, hộp đổi tên, hai nút Link/Gift, icon sao chép |
| `Editor/NavBarBuilder.cs` (`BuildProfilePopup`) | bố cục mới theo mục trên, nối `SerializedObject` |
| `Editor/RestaurantSceneBuilder.cs` (dòng ~255) | giữ gọi `BuildProfilePopup`; chỉ sửa nếu chữ ký đổi |
| Khoá chữ `UiText` | thêm: bút/đổi tên, "Đổi tên lần đầu miễn phí", "Còn {0} ngày", Link account, Gift code, "Sắp có" (nếu chưa có), Xác nhận; bỏ `profile.name_hint`, `profile.copy` nếu không còn chỗ dùng |
| `Tests/PlayerNameRuleTests.cs` | giữ; thêm `NameChangeRuleTests` (lần đầu miễn phí, 29/30/31 ngày, cùng tên, rỗng, mốc ở tương lai do đổi giờ máy: coi như khoá hết 30 ngày) |
| `Tests/PlayerProfileTests.cs`, `Tests/GameSessionTests.cs` | mốc lưu xuống đĩa, Reset về 0, save cũ thiếu field, lưu lỗi vẫn giữ giá trị trong bộ nhớ (như `SetPlayerName` hôm nay) |
| `Tests/LobbySceneTests.cs` (dòng ~211, 542-602) | cập nhật Close/ProfilePopup assert theo bố cục mới; thêm: hộp trong safe area ở 4 tỉ lệ, ID và icon sao chép cùng hàng ở góc dưới trái, hai nút Link/Gift dưới khung avatar, lưới avatar có ScrollRect cấu hình đúng |
| `Tests/PlayMode/SmokeLoopTests.cs` (dòng ~771, 795, 1542) | `SetName` còn dùng ở smoke test; chuyển sang `TryRename`/đường bấm mới; Reset kiểm cả mốc |
| `Tests/PlayMode/MissionsPlayTests.cs`, `OnlinePlaytest2.cs` | gọi `SetName`: sửa nếu đổi chữ ký |
| `Tests/CloudSyncTests.cs`, `ServerStateApplierTests.cs` | đã dùng `PlayerName`; thêm assert cho mốc nếu field đi qua sync |

## Rủi ro

- Test đang gọi `PlayerProfile.SetName` ở 5 file (kể cả `OnlinePlaytest2`, `MissionsPlayTests`): đổi chữ ký sẽ vỡ hàng loạt. Chọn: giữ `SetName` (không áp luật, chỉ cho test/seed) và thêm `TryRename` cho UI. 🔨 chọn theo cách ít sửa test nhất, ghi lại trong báo cáo.
- Đổi giờ máy lách được luật 30 ngày (đã nêu); không phải lỗi, đừng cố vá bằng server.
- Gift code là "Sắp có" nên chưa kiểm được luồng thật; user sẽ chọn luồng sau. Link account dùng luồng thật: giữ ba test PlayMode (đổi nút thì chỉ sửa tên/đường dẫn).
- Hộp ProfilePopup rộng ra có thể che thanh dưới ở màn thấp: hộp vẫn vẽ trên thanh (`OverBar`) như hôm nay, kiểm bằng ảnh chụp ở 4 tỉ lệ.
