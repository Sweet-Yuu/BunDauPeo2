# Kiến trúc & quy tắc làm việc trong Unity

> **Đọc khi:** bắt buộc đọc **đầu tiên** trước mọi task (phân tích, viết/sửa code, refactor, scene/prefab/UI, chạy Unity).
> **Cập nhật khi:** user chốt thêm luật kiến trúc/quy trình, hoặc một bài học được nâng thành luật.

## 1. Thứ tự ưu tiên

1. Yêu cầu trực tiếp của user trong task.
2. `CLAUDE.md` và tài liệu dự án trong `docs/`.
3. File này và các luật đã chốt (`docs/guides/code-style.md`, `docs/guides/unity-workflow.md`, quyết định trong `docs/decisions/decisions.md`).
4. Skill `superpowers:*` và plugin (ponytail…).

Khi chỉ dẫn chồng nhau: docs dự án thắng skill; nếu docs mâu thuẫn nhau thì báo user, đừng đoán.

Trước khi làm:

- Mở `docs/README.md` để chọn đúng tài liệu task cần; **không đọc hết `docs/`**.
- Việc code: đọc thêm `docs/guides/code-style.md`, `docs/project/structure.md`, và tìm bài học liên quan trong `docs/lessons/lesson.md`.
- Việc Unity/scene/prefab/UI/test/build: đọc thêm `docs/guides/unity-workflow.md`.
- Việc code/dự án: tra knowledge graph `graphify-out/` trước khi grep/đọc file (quy tắc và lệnh ở mục `graphify` trong `CLAUDE.md`); xem sơ đồ kiến trúc/luồng trong `docs/diagrams/` (Archify) trước khi đọc lại cả dự án.
- Việc UI/layout: đọc `docs/references/ui-screens.md`; thiếu ảnh tham khảo hoặc ảnh mô phỏng cần duyệt thì nói rõ cần gì, không tự bịa bố cục lớn.

Không tự đổi hướng game so với `docs/vision/vision.md`; muốn đổi thì hỏi user.

## 2. Giữ đúng kiến trúc hiện có

- Giữ nguyên assembly và namespace hiện có: `BunDauPeo.Core`, `Restaurant`, `Characters`, `Combat`, `Gacha`, `Missions`, `Online`, `Boot`, `Rules`, `UI`, `Editor`, `Tests`. Không tạo assembly/namespace/abstraction mới nếu chưa thật cần.
- Phân biệt rõ:
  - **Rules / dữ liệu thuần:** logic dùng chung client-server, tính toán, luật chơi, state nhỏ — C# thuần, không kế thừa `MonoBehaviour`, ưu tiên `Rules` nếu server cũng dùng.
  - **Service:** nghiệp vụ và trạng thái dùng chung (`Wallet`, `SaveService`, `CombatService`, `RestaurantService`…), đăng ký qua `ServiceLocator` hiện có.
  - **MonoBehaviour / Component:** hành vi gắn với GameObject (UI view, camera, điều khiển thao tác, component thế giới).
  - **View / Panel / Popup:** hiển thị và nhận tương tác; **không** xử lý nghiệp vụ kinh tế, gacha, chiến đấu, save.
  - **Editor Builder:** sinh và vá scene/prefab/asset; chỉ nằm trong assembly `Editor`.
- Dữ liệu lưu mới chỉ đi qua `PlayerSave`/`SaveService`; giữ tương thích dữ liệu cũ. Server vẫn là nơi quyết định luật tiền/gacha/thưởng khi luồng đi qua server.
- Chữ hiển thị dùng String Table (`UI`/`Names`/`Story`, đủ vi + en); không viết chữ vào code. Màu/kích thước/vị trí/font cấu hình ở prefab/scene/ScriptableObject hoặc `UiPalette`/`UiTuning`; không hard-code.
- UI dựng bằng prefab/scene có sẵn, không dựng cây UI bằng code lúc chạy (trừ ngoại lệ đã ghi trong `code-style.md`). Ảnh tạm đặt tên `<Tên>_PH_<rộng>x<cao>`, dùng `Image` cho Canvas, không tự thêm file ảnh khi chưa được phép.

### 2.1. Tổ chức folder: chia theo tính năng + `new/` / `old/` (user chốt 2026-12-22)

- Mỗi thư mục nội dung (`Scripts`, `Data`, `Art`, `Prefabs`, `Animations`, `Resources`, `Audio`, `Editor`, `Tests`, `Playtest`, `Rules`) có hai nhánh:
  - `new/`: nội dung **đang dùng**.
  - `old/`: nội dung **không còn dùng** nhưng giữ lại để tham khảo/khôi phục; không xoá code/ảnh chỉ vì chưa thấy dùng.
- Trong `new/`, chia theo **tính năng/nhóm trách nhiệm**, không ném mọi script cùng loại vào một folder phẳng:
  - UI: `Assets/_Project/UI/Scripts/new/<Shared|Account|Title|Hub|Tasks|Characters|Combat|Gacha|Restaurant|Guests|Story|Inventory|Text>/`.
  - Assembly khác: `Scripts/new/<feature|layer>/` (ví dụ `Core/Scripts/new/{Account,Save,Session,Localization,Profile,Audio}`, `Rules/new/{Data,Rules,Commands}`, `Online/Scripts/new/{Cloud,Web}`).
  - Editor: `Editor/new/{SceneBuilders,ArtQuality,Build,Tools,Data}/`; Tests: `Tests/new/EditMode/<nhóm>/` và `Tests/PlayMode/new/<nhóm>/`; Playtest: `Playtest/new/Runtime/`.
- Giữ nguyên `.asmdef` và `AssemblyInfo.cs` ở gốc thư mục tương ứng; không tạo thêm assembly/namespace khi chỉ tổ chức lại folder. Bản đồ chi tiết ở [docs/project/structure.md](../project/structure.md).
- Chuyển code/ảnh vào `old/` phải di chuyển **cùng file `.meta`** để giữ GUID; không sửa/xoá tay nội dung `.meta`. Khi chuyển asset ra khỏi `old/`, cập nhật mọi đường dẫn hard-code (`Resources.Load`, editor builder, test đọc file, tool Python).
- **Code C# trong `old/` tắt biên dịch (D-025):** thư mục `old/` có file `.cs` thì có `.asmdef` riêng `BunDauPeo.<Tính năng>.Old` với `defineConstraints: ["BDP_OLD"]` (test cũ tương tự). Không định nghĩa `BDP_OLD` trong ProjectSettings; code `new/` không tham chiếu assembly `.Old`. Đây là ngoại lệ duy nhất của luật không tạo thêm assembly ở trên. `defineConstraints` chỉ có tác dụng trong Unity: code vào `Rules/old/` thì phải loại khỏi csproj của `ServerModule` nữa.
- Ngoại lệ giữ nguyên đường dẫn engine/Addressables: `_Scenes/`, `Settings/`, `Localization/`, `AddressableAssetsData/`, `Assets/Plugins/`, `__Vux/`, `_Scratch/`. Các thư mục chỉ có `.gitkeep` giữ chỗ dùng `new/.gitkeep` + `old/.gitkeep`.
- `Resources.Load` đi qua `Resources/new/...`; resource path trong code/editor/test phải trỏ theo `new/...`; test kiểm tra scene không phụ thuộc `old/` dùng `/old/`.

### 2.2. Graphify + Archify song song với thiết kế game (user chốt 2026-12-22)

- **Bắt buộc cập nhật song song**, không để cuối dự án mới làm:
  - Khi thiết kế/sửa luồng, màn hình, popup, hoặc kiến trúc folder/class: cập nhật sơ đồ **Archify** trong `docs/diagrams/` để người sau không phải đọc lại cả dự án.
  - Khi sửa code hoặc folder: chạy `graphify update .` để làm mới `graphify-out/`; câu hỏi code/dự án tra Graphify/Archify trước khi grep/đọc raw file.
- Sơ đồ Archify phải **bám code thật** (dẫn nguồn file/dòng), phân biệt màn hình/luồng chính với popup/hộp nhỏ (chỉ mô tả ngắn bằng card/nhãn, không phình thành node lớn).
- Trước khi báo cáo xong task, kiểm tra: code/test xanh → `graphify update .` → Archify liên quan đã cập nhật/chạy kiểm tra → docs báo cáo thay đổi.

## 3. SOLID, Component và Pattern — đủ dùng, không phô diễn

- **Một class/MonoBehaviour một trách nhiệm.** Chỉ tách file/class mới khi trách nhiệm thực sự khác; giữ class hiện có nếu chỉ thêm luật nhỏ đúng chỗ.
- **Composition over Inheritance.** Ghép hành vi bằng component/helper nhỏ; tận dụng `Button`, `Image`, `LayoutGroup`, `Animator`, `RectTransform`, `ScriptableObject`, prefab… trước khi tự code lại. Không biến class dữ liệu/logic thuần thành `MonoBehaviour`.
- **SOLID là nguyên tắc, không phải nghi thức:** không tạo interface/abstract class/Factory/Command/Strategy/State nếu chỉ có một cách làm và không có nhu cầu mở rộng thực tế. Enum + `switch` đủ rõ cho vài trạng thái ít hành vi.
- **Observer:** dùng event/delegate khi nhiều thành phần cần phản ứng; bắn event sau khi đã đổi trạng thái bằng `SafeInvoke()`; subscribe `OnEnable` / unsubscribe `OnDisable`. Không `Update()` polling dữ liệu đã có event.
- **ServiceLocator:** dùng `ServiceLocator` hiện có cho service dùng chung; luôn kiểm tra service tồn tại (test Boot có thể chưa đăng ký). Không thêm static/Singleton mới trùng chức năng. Tham chiếu cục bộ trong cùng prefab/scene dùng `[SerializeField] private` thay vì `Find*`/`GetComponent` lúc chạy.
- **Chọn pattern theo vấn đề thực tế:**
  - Economy / Wallet / Save: service hiện có + Observer; không thêm Singleton.
  - Tycoon / sản xuất / nâng cấp / nhiệm vụ: Strategy/Command/Observer chỉ khi có nhiều biến thể hoặc cần kiểm tra/ghi nhận hành động.
  - Gacha / Combat: State khi thật sự có nhiều trạng thái; Factory khi tạo từ dữ liệu/prefab có nhánh; Object Pool khi đối tượng sinh/huỷ liên tục (damage text, floating text, hiệu ứng, popup).
  - UI/HUD: View mỏng + presenter/hàm rule nhỏ nếu cần; ưu tiên prefab, event và component; không tự xây binding engine kiểu MVVM.
  - Save/Load: đi qua `PlayerSave`/`SaveService`/`ServerStateApplier`; snapshot/Double Buffer chỉ khi có vấn đề nhất quán dữ liệu thật, **không** dùng cho UI Coin/Gem/Stamina đơn giản.
- Trước khi thêm abstraction, tự hỏi: *có biến thể thứ hai không, có test seam không, có giảm phụ thuộc thật không?* Nếu không, viết trực tiếp và đơn giản hơn. Không over-engineering.

## 4. Quy trình sửa code và file Unity

### Trước khi sửa

1. Đọc yêu cầu, tài liệu liên quan và code/asset hiện có; tìm nơi tham chiếu class, prefab, scene, test.
2. Kiểm tra Component/API Unity và helper/rule/service đã có có thể tái sử dụng.
3. Xác định file bị ảnh hưởng và quan hệ giữa chúng. Task nhỏ: nêu hướng làm ngắn rồi làm. Task lớn/refactor/UI mới: nêu cấu trúc, pattern (nếu có), lý do, luồng hoạt động, rủi ro và chờ duyệt nếu cần.
4. Với UI: kiểm tra ảnh tham khảo/ảnh mô phỏng đã duyệt theo `unity-workflow.md` chưa.

### Khi sửa

- **Thay đổi nhỏ, tương thích ngược.** Không xây lại hệ thống từ đầu, không xoá chức năng cũ, không tự đổi tên class/method/field/namespace/prefab/GameObject đang được tham chiếu. Muốn refactor lớn: giải thích trước, chỉ rõ file và lý do, hỏi user.
- Tôn trọng thay đổi chưa commit của user; không revert file ngoài phạm vi; không đụng `_Scratch/`.
- **Không sửa tay** `.meta`, `.unity`, `.prefab`, `.asset` (YAML do Unity quản lý), trừ thay đổi cực nhỏ user yêu cầu và chắc chắn; ưu tiên script Editor/builder chạy qua `unity`. Không xoá/sửa `.meta` bằng tay; script mới để Unity tự sinh `.meta`.
- Sửa **nguồn sinh** (builder/Editor script) rồi dựng lại asset; không vá file Unity bằng tay. Nếu chỉ cần đổi nhỏ trong prefab, ưu tiên script Editor vá đúng chỗ, giữ fileID/override; tránh dựng lại cả scene nếu làm đổi hàng loạt fileID ngoài phạm vi — nếu buộc phải dựng lại, ghi rõ trong báo cáo.
- Field `[SerializeField]` thêm mới phải được gán trong builder/prefab/scene; không để người dùng tự kéo thả nếu builder làm được. Chỉ hướng dẫn Inspector/Hierarchy khi đó là việc user cần làm (ảnh, cấu hình) hoặc khi không có builder.
- Đăng ký event, cache tham chiếu, tránh cấp phát GC trong vòng lặp thường xuyên, tránh `Update()` không cần thiết. Pooling/optimize khi có nhu cầu thực tế, không làm sớm.
- Không commit/push trừ khi đúng vai và luật Git trong `CLAUDE.md`/`unity-workflow.md` cho phép.

### Làm việc với Unity (tránh rối màn hình/asset)

- Kiểm tra `unity status` **bằng lệnh riêng** trước khi chọn cách làm.
  - Editor **đóng**: `unity run . -- -executeMethod …` (builder/Editor method), `unity test . --mode EditMode|PlayMode`, `unity build …`.
  - Editor **đang mở**: `unity command …`, `unity recompile`; không chạy lệnh batch khi Editor mở.
  - Không tự kill process Unity; Editor đang mở mà cần batch thì nhờ user đóng.
- Lệnh chưa chắc: đọc `unity -h`, `unity <lệnh> -h`, `unity commands --grep …`, `unity skill show`; không đoán cờ.
- Sau `unity run`: kiểm tra timestamp/log thật, file kết quả, `git status`; mã thoát chỉ là tín hiệu, không thay thế việc đọc log. Test đỏ phải đọc XML/log để biết lỗi do mình hay do thay đổi sẵn có của user.
- Thử Play: dùng `PlaytestTools.BackupSave/RestoreSave`, mở Boot đúng cách, thoát Play khi xong, không để lại scene bẩn/`ProjectSettings` bị đổi; chụp UI bằng `Capture1080()` nếu cần, không dùng `capture --save_path` gây rác `Assets/`.
- Không thao tác tay lặp lại trong Editor nếu có thể viết builder/script tái lập được; không để object rác trong scene hay prefab chưa lưu. Khi dùng `unity command`, chỉ sửa đúng đối tượng cần thiết và báo rõ thay đổi trạng thái.

## 5. Sau khi sửa — kiểm tra và báo cáo

- Kiểm tra compile và test liên quan: EditMode trước, PlayMode nếu luồng gameplay/UI cần; chạy đủ nếu task lớn. Test liên quan phải xanh; không che hoặc bỏ qua test đỏ.
- Rà lại: trách nhiệm class, phụ thuộc/vòng tròn, vòng đời `MonoBehaviour`/event, tái sử dụng component, null/service thiếu, hard-code, folder đúng `new/`/`old/` theo tính năng, file Unity/`.meta` bị đụng ngoài ý muốn.
- Cập nhật Graphify (`graphify update .`) và Archify (`docs/diagrams/`) nếu task thay đổi code/kiến trúc/luồng/màn hình; ghi rõ kết quả trong báo cáo.
- Nếu task làm đổi sự thật trong docs: cập nhật đúng file đó. Nếu agent làm sai/user sửa: ghi 1 mục vào `docs/lessons/lesson.md`.
- Báo cáo cuối bằng tiếng Việt, ngắn gọn:
  1. Đã làm gì và file nào tạo/sửa (kèm builder/prefab/scene liên quan).
  2. Pattern/kiến trúc dùng (nếu có) và lý do; điểm cần lưu ý khi tích hợp.
  3. Lệnh Unity đã chạy, kết quả test thật (số đạt/đỏ/bỏ qua), lỗi đỏ nào là sẵn có của user.
  4. Việc user cần làm tiếp (thay ảnh, duyệt UI, cập nhật save/server…) và xác nhận chưa commit nếu chưa được phép.

**Thước đo hoàn thành:** đúng chức năng và tương thích kiến trúc hiện tại > tận dụng Component/API Unity > SOLID/Composition vừa đủ > dễ bảo trì/mở rộng > tối ưu hiệu năng khi thực sự cần. Giải pháp tốt là giải pháp đơn giản nhất đáp ứng đúng yêu cầu, không phô diễn pattern.
