# Quy ước code C#

> **Đọc khi:** viết/sửa script C#.
> **Cập nhật khi:** user chốt thêm quy ước, hoặc một lesson được nâng thành luật (ghi số lesson trong ngoặc).

- Naming: `PascalCase` cho class/method/property; `camelCase` cho biến cục bộ/tham số; field private `_camelCase`.
- Field chỉnh trong Inspector: `[SerializeField] private`, không dùng `public` chỉ để hiện Inspector.
- Không dùng `Find*` / `GetComponent` trong `Update`; cache ở `Awake`/`Start`.
- Vật lý trong `FixedUpdate`; input đọc ở `Update`.
- Input: dùng Input System (xem [tech-stack](../project/tech-stack.md)), không dùng `UnityEngine.Input` cũ.
- Một MonoBehaviour = một trách nhiệm. Dữ liệu cấu hình tách ra `ScriptableObject`.
- Comment chỉ giải thích *vì sao*, không lặp lại code làm gì.
- Sau khi sửa code: kiểm tra Console không có lỗi compile/warning mới.
- File có `using UnityEngine` thì viết `System.Random` đầy đủ cho tham số và field RNG (L-018).

## Không hard code thứ có thể thay đổi ([D-022](../decisions/decisions.md), user duyệt 2026-12-16)

- Chữ người chơi thấy: String Table của Unity Localization (mục "Chữ hiển thị" dưới).
- Số cân bằng, giá, tỉ lệ: `ScriptableObject` hoặc `GameData`.
- Màu, kích thước, vị trí, font: prefab/scene, hoặc `ScriptableObject` bảng màu UI. Màu hiển thị trong `UI/Scripts` nằm ở `UiPalette` (đọc qua `UiPalette.Current.<Mục>.<Ô>`; chỉ giữ màu chữ/trạng thái/alpha hiệu ứng, không giữ màu nhuộm ảnh UI — ảnh thật giữ màu gốc), `UiTuning.Layout` giữ số bố cục; `UiScripts_HaveNoColorLiterals` bắt `new Color(`, `Color32(` và `Color.white/black/...` (trừ ô `[SerializeField]` chỉnh trong Inspector và vài dòng trung tính ghi lý do trong test).
- Thời gian, độ mạnh, easing của hiệu ứng: `UiTuning` (và `PopupTweenSettings` cho hộp); hiệu ứng UI dùng DOTween qua `UiTween` (lớp tĩnh bọc API lõi), hộp popup ở Quán hiện/ẩn qua `PopupMotion` + `PopupMotion.Close`. Test quét `UiScripts_HaveNoHandWrittenAnimation` chặn vòng hiệu ứng viết tay.
- Hiệu ứng ở Quán: code gọi điểm theo khoảnh khắc (`FxSpot.Play()`/`PlayAt`), không dùng `FxId`; prefab hiệu ứng là con kéo thả của điểm. Hiệu ứng mới ở Quán không thêm giá trị `enum` (`FxId` chỉ còn cho Trận).
- Được để trong code: hằng số toán học, chỉ số 0/1, giá trị phải khớp server; đặt `const` có tên + chú thích vì sao.
- UI không dựng bằng code lúc chạy: dùng prefab (như `AccountBoxes`, `OnlineOverlay`, `WaitOverlay`, `InventoryPanel` trong `UI/Resources`; item Kho đồ là prefab lồng trong `UI/Prefabs/Items`). Ngoại lệ: `DevOverlay` dựng bằng code (chỉ có trong Editor/Development; user chốt 2026-12-17), màu của nó vẫn nằm trong `UiPalette.Dev`.

## Service, tiền và save

- Mọi `event` bắn sau khi đã đổi trạng thái dùng `SafeInvoke()` (Core), không `?.Invoke()` trần (L-003).
- Lỗi IO (file đang bị khoá, tạm không đọc được) không được coi là dữ liệu hỏng: để lỗi nổi lên thay vì trả `null` (L-003).
- Field nào làm mẫu số, chỉ số mảng hay ngưỡng thì phải có trong `Validate()` và có test. Khi `IsRunning = false`, phần còn lại của constructor không được dùng config (L-016).
- Trạng thái "bị chặn" mà nhiều view cùng bật/tắt thì theo chủ (`SetX(owner, bool)`, idempotent theo chủ), không dùng một bool hay bộ đếm tăng giảm (L-015).
- Mô phỏng bước cố định: trong mỗi bước, hệ thống trừ giờ chạy trước hệ thống đổi trạng thái (L-008).
- Đường ghi đè hoặc lưu cả save (Reset, đổi ngôn ngữ, panel DEV) gọi `HubNav.CloseOpenPages()` trước. Trang giữ ảnh chụp trạng thái để Huỷ trả về (Đội hình…) phải là `IHubPage`, và hàm trả ảnh chụp bỏ id không còn sở hữu. Thêm đường ghi save mới thì tự hỏi "trang nào đang mở giữ ảnh chụp?" (L-035).

## Chữ hiển thị (song ngữ, [D-022](../decisions/decisions.md))

- Chữ nằm trong String Table của Unity Localization: `UI` (key `khu.tên` viết thường), `Names` (`<tên file asset>.<name|title|summary>`), `Story` (`<tên file>.title`, `<tên file>.<i>.speaker|text`, i từ 0). Thêm dòng cả hai tiếng qua cửa sổ Localization Tables (hoặc script Editor), không viết chữ vào code; `HardcodedTextTests` đỏ. Chữ của `DevOverlay` là ngoại lệ (giữ tiếng Việt).
- `HardcodedTextTests` bắt chữ Việt có dấu trong code, chữ Anh viết cứng ở chỗ sinh chữ hiển thị (file `*Text.cs`, `GiftFormat.cs` và mọi dòng `.text =` trong `UI/Scripts`), tên enum hiện ra màn hình (`.Type.ToString()`, `{x.Type}`: dùng `CombatViewText.CurrencyName`), và chữ Latin/Việt nằm sẵn trong scene mà không gắn `LocalizedText`. Chuỗi hợp lệ: key `a.b`, mẫu ngày giờ, định dạng số, và vài mã ghi lý do trong `AllowedEnglish` của test.
- Đọc chữ qua `UiText` (`Get`/`Format`/`Decimal`) hoặc `GameText`; không dùng `LocalizeStringEvent`/`LocalizedString`. Smart Format để tắt.
- Nhãn cố định do builder dựng thì dùng `NewLabel`/`AddLabel` (gắn `LocalizedText`). Chữ mà view ghi lúc chạy thì dùng `NewText(..., UiText.Get(key), ...)`, không gắn `LocalizedText`.
- Bản tiếng Anh giữ nguyên `\n` và mọi `{n}` của bản tiếng Việt. Tên nhân vật, món: tiếng Việt bỏ dấu, viết hoa chữ đầu; tên khác dịch nghĩa.
- ScriptableObject mới có chữ thì thêm dòng vào bảng `Names`/`Story`; **đổi tên file asset hay chèn/xoá dòng thoại thì đổi key theo** (`LocalizationTablesTests` bắt). SO dựng tạm trong test đặt chữ bằng `TestData.Label`.
- Test đặt `GameLanguage.Current` thì trả về `Language.Vi` trong `TearDown`.

## Code Editor

- Nạp asset bằng `AssetDatabase.LoadAssetAtPath` **sau** khi tạo/đổi scene, không giữ biến từ trước `NewScene(Single)`. Code dùng `UnityEditor` nằm trong assembly Editor (L-002, L-001).

## Test

- Với mỗi test, hỏi "cài đặt sai nào vẫn qua test này?" và chọn đầu vào làm cài đặt sai cho kết quả khác. Test RNG hỏng hay lỗi phải có ca giữa chừng, không chỉ lần gọi đầu (L-006).
- Logic tiền/save phải có ca "tài nguyên đang bị khoá" và "handler ném lỗi" (L-003).
- Test thời gian của mô phỏng bước cố định chặn ở mốc ±nửa bước, không dùng dung sai rộng hơn một bước (L-008).
- Nhiều đầu vào biên thì lặp trong một method kèm thông báo có đầu vào (`$"u = {u}"`), không dùng `[TestCase]`, để tổng số test khớp kế hoạch (L-012).
- Test duyệt scene có đối tượng tắt dùng `GetComponentInParent<T>(true)` / `GetComponentsInChildren<T>(true)` (L-013).
- Sinh scene bằng code thì phải có test đọc lại tham chiếu từ file scene (L-002).
- Test gọi `ProjectSetup.Run()` hay `*SceneBuilder.Create` thì nạp lại asset bằng `AssetDatabase.LoadAssetAtPath` sau lệnh gọi, kể cả trong `finally` (khôi phục giá trị); không dùng biến nạp trước đó, vì `NewScene(Single)` dỡ asset. Hỏng ở `finally` thì để lại giá trị sai trên đĩa và làm test khác đỏ theo (L-002, L-032).
- Test đọc trạng thái project (Build Settings, `_startScene` của Boot, scene sinh bằng code) không được trông vào `ProjectSetup.Run()` do fixture khác gọi trong cùng lượt: `ProjectSetupTests` chạy sau theo thứ tự tên nên lượt đầu đỏ rồi tự ghi lại file đã commit (L-002, L-032, L-037). Đổi `ProjectSetup`, builder hay danh sách scene thì chạy riêng, từng lệnh một, Setup Project và các Rebuild bằng `unity run` (Editor đóng) **trước** khi chạy test, rồi `git status`: lượt test sau đó không được làm đổi file nào đã commit; có file đổi nghĩa là chưa dựng xong, đừng commit nó. `unity run` bị chặn quyền thì dừng và hỏi user, không thay bằng lượt test.
- Test kiểm nút đè nút luôn gồm nút đang tắt (`FindObjectsInactive.Include` / `GetComponentsInChildren<Button>(true)`): nút Bỏ qua, nút popup, nút kết quả chỉ bật trong luồng chơi nhưng vẫn có `RectTransform` đúng chỗ. Test chỉ xét nút đang bật sẽ xanh dù nút bị che (L-025, L-027).
- Test EditMode với MonoBehaviour (L-029, L-034): ngoài Play, Unity không chạy `OnEnable` của lớp thường, nên cần nó thì gọi bằng reflection (`GetMethod("OnEnable", NonPublic | Instance)`), không thêm `[ExecuteAlways]` chỉ để qua test; "bật lên có gọi thật" phủ bằng test PlayMode hoặc test đọc scene. Không khai MonoBehaviour giả trong `BunDauPeo.Tests` (assembly chỉ có ở Editor, `AddComponent` trả null): cần giao diện của view thì tách logic thành hàm tĩnh nhận `IEnumerable<IGiaoDien>` (như `HubNav.ClosePages`) rồi dùng lớp giả thuần C#.
