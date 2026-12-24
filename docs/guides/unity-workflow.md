# Quy trình làm việc với Unity

> **Đọc khi:** làm bất kỳ việc nào cần chạy Unity (test, build, mở Editor, sửa scene/prefab/asset/ProjectSettings), hoặc chọn skill của plugin Unity.
> **Cập nhật khi:** phát hiện lệnh CLI hoặc cách làm mới/sai (kèm 1 mục trong [lesson.md](../lessons/lesson.md)), hoặc plugin Unity đổi danh sách skill.

## Công cụ chính: Unity CLI (`unity`)

Mọi thao tác với Unity đi qua `unity` (bản ghi nhận: 1.0.0-beta.15) trước. Chỉ dùng cách khác (menu trong Editor, sửa tay) khi CLI không làm được, và ghi lý do vào báo cáo.

- Lệnh chưa chắc: đọc `unity -h`, `unity <lệnh> -h`, hoặc `unity commands --grep <từ khoá>`. `unity skill show` in hướng dẫn CLI theo task. Đừng đoán cờ lệnh.
- Tra tài liệu Unity đúng phiên bản Editor của project: `unity docs <chủ đề>`.

| Việc | Lệnh | Editor |
|---|---|---|
| Xem Editor nào đang chạy | `unity status` | — |
| Mở / đóng project | `unity open .` / `unity close .` (đóng không lưu) | — |
| Biên dịch lại, xem lỗi compile | `unity recompile` | phải đang mở |
| Làm việc trên Editor đang mở (GameObject, scene, asset, chạy C#) | `unity command <tên> [args]`; liệt kê bằng `unity command`, tìm bằng `unity command --query <từ khoá>` | phải đang mở |
| Chạy test | `unity test . --mode EditMode --output <file>` | phải đóng |
| Chạy method Editor ở batch mode | `unity run . -- -executeMethod <Class.Method>` | phải đóng |
| Build APK debug Android | `unity build . --target Android --execute-method BunDauPeo.EditorTools.AndroidBuild.Build --output-path ../../bdp_BunDauPeo/android/BunDauPeo.apk --log-file ../../bdp_BunDauPeo/android/build.log --timeout 3600` (chạy nền, ~7 phút; không cần `--allow-dirty-build` dù git có thay đổi chưa commit). Editor sau đó mở ở target Android | phải đóng |
| Build WebGL Development | `unity build . --target WebGL --execute-method BunDauPeo.EditorTools.WebGLBuild.Build --output-path ../../bdp_BunDauPeo/web/dev --log-file ../../bdp_BunDauPeo/web/build-dev.log --timeout 5400 --no-tail` (chạy nền, ~10 phút). **WebGL thành công khi** mã thoát 0, log có dòng `BuildWebGL OK`, thư mục ra có `index.html`. Chạy thử: `python -m http.server 8765 --directory ../../bdp_BunDauPeo/web/dev`, mở `http://localhost:8765` | phải đóng |
| Build WebGL Release (chỉ đo dung lượng) | cùng lệnh, `WebGLBuild.BuildRelease`, `--output-path ../../bdp_BunDauPeo/web/release`; log có `BuildWebGLRelease OK` kèm tổng MB (≤ 50 MB nén). Development không nén | phải đóng |

Quy tắc:

- Lệnh batch (`test`, `run`, `build`) không chạy được khi project đang mở trong Editor; lệnh nối vào Editor (`command`, `recompile`) cần Editor đang mở. Chạy `unity status` trước khi chọn, **thành một lệnh riêng**: nó thoát mã 12 khi không có Editor nên `unity status && unity run …` không chạy vế sau (L-020). Không kill process Unity; nhờ user đóng Editor.
- Build Android thành công khi: mã thoát 0, `build.log` có `BuildAndroid OK`, APK có giờ sửa mới. Build chỉ kiểm cấu hình (`AndroidBuild.Problems`), không ghi `ProjectSettings`; đổi cấu hình qua `ProjectSetup.ApplyBuildSettings` (`unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.ApplyBuildSettings`, Editor đóng). Sau build, URP ghi lại `Assets/Settings/UniversalRP.asset` và `UniversalRenderPipelineGlobalSettings.asset` (prefilter shader): `git checkout --` hai file đó, đừng commit.
- Sau `unity run`, kiểm `git status` (hoặc giờ sửa của file log) trước khi tin log: log cũ trông y như log mới (L-020).
- Mã thoát (theo `unity -h`): `0` thành công, `8` test chạy xong nhưng có test đỏ, `6` lệnh hỏng vì lý do khác (kể cả lỗi compile), `12` không có Editor nào trả lời, `10`/`14` quá thời gian. Luôn **đọc file kết quả và log thật**, không dựa mỗi mã thoát.
- Điều khiển Editor qua MCP for Unity của CoplayDev ([D-010](../decisions/decisions.md); package `com.coplaydev.unity-mcp` ghim tag `v10.3.0`, server `mcpforunityserver==10.3.0` khai ở `~/.claude.json`, mục `unity-mcp`; tool `mcp__unity-mcp__*`):
  - Tool nằm trong danh sách hoãn: nạp bằng `ToolSearch` (`select:mcp__unity-mcp__manage_scene,...`) trước khi gọi. Resource đọc bằng `ReadMcpResourceTool` với `server: "unity-mcp"` và URI đầy đủ, ví dụ `mcpforunity://editor/state` (trạng thái, `data.advice.ready_for_tools`, `data.compilation.is_compiling`) và `mcpforunity://instances`.
  - Báo "No Unity Editor instances found" nghĩa là cầu nối phía Unity chưa chạy (sau khi mở Editor hoặc sau nạp lại domain nó có thể không tự dậy). Bật bằng `unity command script eval 'MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost.StartAutoConnect(); return MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost.IsRunning;'` hoặc `Window > MCP for Unity`, rồi gọi lại.
  - Sau khi sửa `.cs`: `read_console` (types `error`) để thấy lỗi compile; chờ `data.compilation.is_compiling == false` ở `editor/state` rồi mới dùng kiểu mới. Bật cầu nối lại nếu nó rớt.
  - Đọc cây scene: `manage_scene` `action: get_hierarchy` (`max_depth` nhỏ). Chụp màn: `manage_camera` (`screenshot`, `screenshot_multiview`); với bố cục UI Canvas ưu tiên `PlaytestTools.Capture1080()` bên dưới vì ảnh chụp mặc định bị bóp tỉ lệ (L-010, L-011).
  - `run_tests` của MCP với PlayMode **không khởi động được** ở dự án này ("tests did not start within timeout", Editor kẹt ở Play): chạy PlayMode bằng `unity test` khi Editor đóng. EditMode chạy được bằng `unity command test run --mode EditMode`.
  - Vào Play mất 10–25 giây vì nạp lại domain; kiểm `editor/state` `play_mode.is_playing` trước khi làm gì. Dừng Play bằng lệnh riêng (`unity command editor.playmode stop`).
- Trước khi Play: mở Boot bằng `PlaytestTools.OpenBoot()` (xem mục "Công cụ thử tự động"). Lý do: Editor mở bằng CLI không tự chạy Boot, nên không có dịch vụ và không có `DevOverlay`; kiểm `GameObject.Find("DevOverlay")` có trước khi thử gì (L-019).
- Mỗi lệnh thử Play đổi trạng thái (bỏ nhân vật khỏi quán, tắt AUTO…) thì ghi một dòng "đã đổi X" và đặt lại ngay lệnh kế; đầu mỗi kịch bản in các số nền (vd. `Estimate.CoinsPerSecond`, `MissingRole`) trước khi tin con số nào (L-014).
- Hành vi công cụ lạ: đọc mã nguồn của công cụ trong `Library/PackageCache` trước khi đặt giả thuyết; mỗi phép thử chỉ đổi một thứ (L-004).
- Điều khiển Play qua `unity command` (Editor mở): `editor.playmode start|stop`, `capture game_view --save_path`, `console get --level error`, `eval '<câu lệnh C#>;'` (phải là câu lệnh, ví dụ `Debug.Log(...)`; đọc kết quả ở `console get`).
  - `capture --save_path` chỉ nhận đường dẫn trong thư mục project và đường dẫn dạng `D:/.../x.png` lại ghi vào `Assets/`, sinh thêm `.meta`: xoá cả hai khi xong, đừng commit.
  - `runtime simulate_pointer` báo thành công nhưng không đổi `Mouse.current` (vẫn 0,0), nên không bấm được UI. Kiểm nút bằng `EventSystem.RaycastAll` tại tâm nút rồi `ExecuteEvents.Execute(nút, new PointerEventData(es), ExecuteEvents.pointerClickHandler)`.
  - `unity command test run` báo kết quả **cũ** khi project đang lỗi compile (vẫn "N/N passed"): kiểm `unity command console status` có `"compilationFailed":false` trước khi tin con số.
  - Mỗi lệnh CLI tốn ~3 giây. Muốn đo thời gian trong Play, ghi `Time.realtimeSinceStartup` trong chính lệnh `eval` (`Debug.Log`), đừng dựa vào `sleep`.
  - Bơm chạm chuột: `InputSystem.EnableDevice(Mouse.current)` (thiết bị bị tắt khi Editor không focus), rồi `QueueStateEvent(Mouse.current, new MouseState { buttons = 1 })` ở một lệnh và `buttons = 0` ở lệnh sau.
  - Play đứng im khi Editor không focus (L-009, `Time.frameCount` đứng yên) và bật chạy nền có thể ghi `runInBackground` vào `ProjectSettings.asset` (L-007): dùng `PlaytestTools.EnableBackgroundPlay()`, nó nhớ giá trị gốc trong `SessionState` và tự trả lại khi về Edit Mode. Cuối lượt vẫn kiểm `git status`. Chạy nền vẫn không đủ khi cửa sổ Editor bị che hay thu nhỏ (L-028): trước khi thử, `eval` in `Time.frameCount` hai lần cách vài giây; đứng yên thì nhờ user đưa cửa sổ Unity ra trước (không tự kích hoạt cửa sổ), chưa thấy khung chạy thì không chụp, không bấm.
  - Lượt thử Play ghi vào save thật: `PlaytestTools.BackupSave()` trước, `RestoreSave()` sau khi thoát Play (nó từ chối khi đang Play vì `OnApplicationQuit` sẽ ghi đè). Chạy PlayMode batch cũng ghi vào save thật nếu không có save tạm (L-023).
  - Chụp màn hình để kiểm UI: `PlaytestTools.Capture1080()` (ra `D:/bdp_BunDauPeo/shots/`, ngoài repo). Lý do (L-010, L-011): `capture game_view` luôn bóp ảnh về 16:9 (1280×720) dù Game view thật khác, nên hình méo và dễ kết luận sai bố cục; hàm này đổi Canvas sang `ScreenSpaceCamera` với camera `targetTexture` 1920×1080 rồi trả về Overlay. Màn có bố cục cố định theo chiều cao thì `CanvasScaler` khớp theo chiều cao. `capture --save_path` chỉ nhận đường dẫn trong project và sinh `.meta` ở `Assets/`: đừng dùng. Tên không có đuôi thì `Capture1080` tự thêm `.png`.
  - **Chỉ kiểm tỉ lệ 16:9** (user chốt 2026-12-09, user không làm tỉ lệ khác): ảnh kiểm UI và test mới chỉ ở 1920×1080; không chụp, không viết test mới cho 16:10, 4:3, 20:9… Test nhiều tỉ lệ đã có thì để nguyên, chỉ bỏ ca khác 16:9 khi nó chặn việc (ghi trong báo cáo).
  - `unity close .` có thể báo "did not close within 30s" dù Editor vẫn đóng: chạy `unity status` lặp lại tới khi hết dòng Editor, không kill process.
  - `unity command eval '<mã>'`: mã chạy trong thân một hàm, nên không có `using` (dùng tên đầy đủ, ví dụ `BunDauPeo.EditorTools.PlaytestTools.ClickButton("AutoButton")`), và `return x;` trả giá trị về trường `result` (thêm `--result-only` cho gọn). Bấm nút UI trong Play bằng `PlaytestTools.ClickButton(tên)`: nó raycast tại tâm nút như người chơi (nút bị popup che báo `Blocked`, không bấm xuyên), khác `onClick.Invoke()` bấm được cả nút bị che.
  - `unity command console get` không lọc sẽ trả cả trăm cảnh báo shader và stack trace: luôn thêm `--level error` rồi `grep -o '"message":"[^"]*'`.
  - Dựng lại scene Trận bằng builder chỉ chạy được ở batch mode với Editor đóng: `unity run . -- -executeMethod BunDauPeo.EditorTools.ProjectSetup.RebuildBattleScene`. Trong Editor đang mở sẽ lỗi "Cannot create a new scene additively with an untitled scene unsaved". Đổi field `[SerializeField]` của view Trận thì phải dựng lại scene Trận, rồi chạy test (test scene đọc lại file). **Scene Quán không còn lệnh dựng lại** (D-023): xem mục "Scene Quán sửa trong Unity" bên dưới. Kho đồ: `unity run . -- -executeMethod BunDauPeo.EditorTools.InventoryPrefabBuilder.Build` dựng 5 `UI/Prefabs/Items/Item_*.prefab`, `UI/Resources/InventoryPanel.prefab` và vá nút Kho đồ + bố cục trong `MenuPanel_PH_1920x1080.prefab`; chạy lại sẽ ghi đè sprite chỉnh tay trong các prefab đó.
  - Thử Combat trong Play: bấm nút theo tên bằng `ClickButton`; vào bản đồ màn bằng `ClickButton("NavTabStages_PH_320x120")` ở Lobby (Boot đã chạy; scene `StageSelect` không còn). AUTO với x2 hạ trận trong vài giây giữa hai lệnh CLI (mỗi lệnh ~3 giây): muốn thử đường thua thì tắt `CombatService.AutoEnabled` trước khi vào trận, kẻo trận đã thắng khi bạn gọi `Surrender()`.
  - Dòng ".. is not a valid directory name" khi chạy `unity test`/`unity run` với đường dẫn `../…` là vô hại; xem file kết quả.
- Test, đường dẫn log và lệnh cụ thể của từng đợt nằm trong kế hoạch tương ứng ở `superpowers/plans/`, không chép lại ở đây.

## Scene Quán sửa trong Unity (D-023)

- `Restaurant.unity` là scene sống: sửa trực tiếp trong Unity (hoặc hàm Editor chạy lại được, L-079). Menu "Rebuild Restaurant Scene" đã bị xoá; không dựng lại scene.
- Cây ở gốc `Canvas` gồm 8 nhóm theo lớp vẽ (Hud, Panels, Build, Pages, TopBar, Popups, MiniGames, Alerts) cộng `FxLayer`; chi tiết ở [spec mục 4.2](../superpowers/specs/2026-12-17-restaurant-hierarchy-design.md). Nhóm `Hud` nằm trong scene; 7 nhóm còn lại chứa instance prefab.
- 24 màn là prefab trong `Assets/_Project/UI/Prefabs/new/Restaurant/<Nhóm>/`. Màn mới: tạo prefab rồi đặt instance vào nhóm đúng lớp vẽ. Ô trỏ ra scene là ghi đè của instance: **không Apply All** trên các ô đó.
- Hiệu ứng ở Quán là `FxSpot` (điểm hiệu ứng, 13 điểm `Fx<Lúc>Spot`); code gọi `FxSpot.Play()`/`PlayAt`, prefab hiệu ứng là con của điểm, thay bằng kéo thả trong Prefab Mode. Trận vẫn dùng `FxLayer`/`FxId`.
- Đổi cây (đổi cha, thêm/bớt nhóm): chụp snapshot trước và sau bằng `RestaurantHierarchy`/`HierarchySnapshot` rồi `diff`; thứ tự vẽ và giá trị serialized không được đổi ngoài ý muốn.

## Công cụ thử tự động

Gom các bẫy playtest ở trên thành code có test ([D-009](../decisions/decisions.md), [spec](../superpowers/specs/2026-11-03-playtest-tools-design.md)). Hàm nằm ở `BunDauPeo.EditorTools.PlaytestTools` (assembly `Editor`), trả `string`, bắt đầu bằng `ERROR:` khi từ chối; gọi bằng `unity command eval 'return BunDauPeo.EditorTools.PlaytestTools.<Hàm>();' --result-only` (Editor mở).

| Hàm | Việc | Menu `Tools/BunDauPeo/Playtest/` |
|---|---|---|
| `OpenBoot()` | mở `Boot.unity`; từ chối khi đang Play hoặc scene sửa dở | Open Boot |
| `BackupSave()` | chép `save.json*` vào `<thư mục save>/playtest-backup/`; từ chối nếu đã có bản sao lưu (thông điệp ghi giờ tạo); Reset Save Data không xoá thư mục này ([D-009](../decisions/decisions.md)) | Backup Save |
| `RestoreSave()` | thay save hiện tại bằng bản sao lưu rồi xoá bản sao lưu; từ chối khi đang Play hoặc chưa có bản sao lưu | Restore Save... (hỏi xác nhận, ghi giờ tạo bản sao lưu) |
| `EnableBackgroundPlay()` / `RestoreBackgroundPlay()` | bật rồi trả `runInBackground` | không |
| `Capture1080(tên)` | chụp màn đang Play 1920×1080 ra `D:/bdp_BunDauPeo/shots/` | Capture 1920x1080 |
| `ClickButton(tên)` | bấm nút qua raycast; báo `Clicked`, `NotFound`, `Ambiguous`, `NotInteractable`, `Blocked` | không |

Quy trình một lượt thử tay: `BackupSave` → `OpenBoot` → `EnableBackgroundPlay` → Play và thử → thoát Play → `RestoreSave` → `git status` (không có `ProjectSettings/`).

Smoke test tự động: `unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log` (Editor đóng; chạy được ở batch mode có dựng hình, không cần cờ riêng; vòng Boot → bản đồ → đội → trận AUTO → thưởng → nạp lại save mất khoảng 10 giây). Test dùng save tạm qua `GameBootstrap.SavePathOverride`, ảnh kết quả ở `D:/bdp_BunDauPeo/shots/smoke-result.png`. Test PlayMode không có `DevOverlay` sẵn (nó chỉ dựng khi Play khởi động, L-024) nên vào Lobby bằng `BootToLobby()` (nạp Boot, chạm Tiêu đề, chờ `Restaurant`; server giả, xem mục "Online"), và mở panel bằng bấm ô của thanh (`NavTab…_PH_320x120`); test panel DEV gọi `DevOverlay.Build()` sau khi Boot xong, rồi mở panel bằng Menu → DEV (xem `SmokeLoopTests`: panel DEV mở từ Menu, luồng xác nhận Reset, Reset thất bại, vòng ô `Hub_TabLoop_OpensEachPanel`). `Hub_Screenshots_VietnameseAndEnglish` chụp mọi panel và trang con ở hai ngôn ngữ ra `D:/bdp_BunDauPeo/shots/hub-<màn>[-en].png`, chạy được ở batch mode không cần mở Editor. Màn test là 4:3 nhỏ (640×480): nút neo trái nằm ngoài biên 16:9 có thể ra ngoài màn. Viết kịch bản UI thì tra thứ tự màn thật trong asset (`Kind` từng màn: màn đầu là Truyện) thay vì đoán theo builder (L-024). Test đỏ thì thông điệp ghi bước và danh sách nút đang hiện. Chạy PlayMode từ cửa sổ Test Runner trong Editor không có guard `-runTests` của `BootScenePlayMode` (L-023). Đổi ngôn ngữ: Menu của hub có nút `MenuLanguageBtn_PH_700x100` (nhãn "Ngôn ngữ: Tiếng Việt" / "Language: English"), lưu vào save rồi nạp lại `Restaurant` với đúng ô và Menu đang mở; panel DEV cũng có `LanguageButton` (ở Battle chỉ lưu và báo "Ngôn ngữ đổi khi rời trận"). Boot không đọc ngôn ngữ máy: chưa chọn (game mới, sau Reset) là tiếng Anh, muốn xem tiếng Việt thì bấm nút đổi ngôn ngữ. Battle không có thanh dưới và Menu: mở panel DEV bằng nút "Cài đặt" trong Menu tạm dừng (`SettingsButton`, gọi `DevOverlay.OpenSettings()`).


## Skills của plugin Unity

Việc thuộc nhóm bên dưới thì **nạp skill tương ứng bằng Skill tool trước khi làm** và làm theo. Khi skill mâu thuẫn với docs dự án (luật chơi, cấu trúc thư mục, code-style, luật cứng trong `CLAUDE.md`), docs dự án thắng; báo user chỗ mâu thuẫn.

| Việc | Skill |
|---|---|
| Điều khiển Editor, scene, asset, GameObject, chạy test/build | `unity:unity-cli` |
| Thêm / xoá / đổi package | `unity:unity-package-management` (rồi ghi [decisions.md](../decisions/decisions.md) và [tech-stack.md](../project/tech-stack.md)) |
| UI (dự án dùng uGUI) | `unity:ui-ugui`; chọn hệ UI thì `unity:ui` |
| Cắt sprite, sprite 9-slice, sprite atlas | `unity:sprite-editor`, `unity:sprite-segment-3x3grid`, `unity:manage-sprite-atlas` |
| Tilemap | `unity:tilemap-palette-create`, `unity:tilemap-ruletile-createempty`, `unity:tilemap-ruletile-createfromsegment` |
| Chữ TextMeshPro | `unity:optimize-text-mesh-pro` |
| Hậu kỳ URP | `unity:urp-postprocessing` |
| Âm thanh | `unity:audio-setup-mixers`, `unity:optimize-audio` |
| Pixel art | `unity:2d-pixel-perfect` (chỉ khi art cuối là pixel art, đang `TODO(user)` ở [vision](../vision/vision.md)) |

Mua trong game và quảng cáo thưởng (user duyệt 2026-11-02, [D-007](../decisions/decisions.md)): `unity:implement-in-app-purchases`, `unity:levelplay-unity-integration`; nạp khi làm tính năng đó, sau khi có spec riêng.

Online (UGS, [D-014](../decisions/decisions.md)): `unity:build-live-game`. Ngoài phạm vi (không chơi thời gian thực, không chat): `unity:setup-multiplayer-services`, `unity:setup-vivox-voice-chat`. Không dùng `unity:localization`: dự án tự viết bảng chữ song ngữ ([D-012](../decisions/decisions.md)).

Quy trình (brainstorming, viết kế hoạch, TDD, review) dùng skill `superpowers:*`, xem [agent-routing.md](agent-routing.md).

## Luật với file Unity

- Mỗi file/thư mục trong `Assets/` có `.meta` đi kèm (chứa GUID). **Không xoá, không sửa tay.** Di chuyển/đổi tên phải đi cùng `.meta`, tốt nhất làm qua Unity (CLI hoặc Editor).
- File `.unity`, `.prefab`, `.asset` là YAML do Unity quản lý. **Không sửa tay** trừ thay đổi rất nhỏ và chắc chắn; ưu tiên `unity command` hoặc script Editor chạy bằng `unity run`.
- Không đụng: `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `obj/`, các `*.csproj`/`*.sln` (do Unity sinh, đã bị ignore).
- Script mới: tạo file `.cs` rồi để Unity import/sinh `.meta`; không tự tạo `.meta`.
- Đổi ProjectSettings (Player, Physics, Tags/Layers…) → ghi lý do vào [decisions.md](../decisions/decisions.md).

## UI và hình tạm

- **Ảnh mô phỏng trước** (user đặt 2026-11-09): mọi việc làm UI (màn mới, popup, đổi bố cục) phải có ảnh mô phỏng bố cục cho user duyệt trước, rồi mới dựng thật. Ảnh mô phỏng nằm ngoài `Assets/` và không vào build. Spec ghi bản ảnh nào user đã duyệt.
- **Tên object chưa có hình** (user đặt 2026-11-09): `<Tên>_PH_<rộng>x<cao>`, ví dụ `BannerGacha_PH_360x200` (kích thước tính theo px ở độ phân giải tham chiếu 1920×1080), để sau này dễ thay hình. Chỉ áp cho object mới; object đã có giữ tên cũ, vì test và `PlaytestTools.ClickButton` bấm nút theo tên.
- UI và mọi hình cần tạm ưu tiên hình có sẵn của Unity: sprite hình học (vuông, tròn, tam giác… trong `Assets > Create > 2D > Sprites`) và sprite mặc định `UI/Skin/UISprite.psd`, `Knob.psd`. Được thêm file ảnh tạm (PNG) khi hình có sẵn không đủ nét (ví dụ `UISprite` 32px phóng to bị mờ, bo góc) (user cho phép 2026-12-09): vẽ bằng script Editor rồi lưu thành asset (không sinh lúc chạy), tên `<Tên>_PH_<w>x<h>`, liệt kê trong báo cáo cuối kênh; user thay ảnh chính thì ảnh tạm cũ xoá sau (xoá bằng Unity). Phân biệt thành phần bằng màu, kích thước và chữ.
- Việc liên quan đến Canvas (nút, panel, thanh, biểu tượng…): dùng component `Image` (uGUI) và gán các sprite có sẵn ở trên vào `Image`; không dùng `Raw Image` hay ảnh import.
- Ngoại lệ đã được user cho phép: 3 PNG cutscene Gacha (`Gacha/Art/Summoning/`), xem mục 6 của [spec reveal](../superpowers/specs/2026-10-31-gacha-reveal-design.md).
- Tạo bằng `unity command` hoặc script Editor, không import ảnh ngoài. Khi có art thật thì đổi tham chiếu sprite, không đổi cấu trúc UI.
- **Hình, âm thanh, hiệu ứng tạm phải là thứ có trong Unity và thay được** (user đặt 2026-12-03): kết quả là object hoặc asset lưu trong scene/prefab/thư mục asset (`Image`/`SpriteRenderer` gán sprite, `AudioSource`/trường `AudioClip` trỏ tới asset, `ParticleSystem` hoặc prefab hiệu ứng), để user kéo thả bản thật vào Inspector. Không sinh lúc chạy bằng code (`Sprite.Create`, `new Texture2D`, `SetPixel`, `AudioClip.Create`, vẽ bằng `GL`/`OnGUI`, mesh tự tạo); script Editor dựng object rồi lưu vào scene/asset thì được. Tên dễ nhận biết, có `_PH`: hình `<Tên>_PH_<rộng>x<cao>` (như trên), âm thanh `<Tên>_PH` (vd. `SfxCoin_PH`), hiệu ứng `<Tên>_PH` (vd. `FxLevelUp_PH`). Báo cáo cuối kênh liệt kê các chỗ tạm mới để user biết cần thay gì.
- Panel DEV (`DevOverlay`, `sortingOrder = 1000`) không còn nút ở góc: mở từ Menu → DEV của hub (và từ menu tạm dừng của trận), nên không có nút DEV đè nút game. Thêm hay dời nút trong panel DEV thì chạy smoke test `DevOverlay_OpensFromMenu_AndFromBattlePause` (xét cả nút đang tắt). Nút DEV mới vào panel, không đặt ra ngoài màn (L-025, L-027).
- **Vạch 120 px của thanh dưới (UI hub):** trừ nút của chính thanh, hộp vẽ trên thanh (`NavBarBuilder.OverBar`: hộp xác nhận, phần thưởng) và các trang Gacha lúc thanh ẩn (cutscene, lộ, tổng), không `Button` nào, kể cả đang tắt, được có rect giao với dải y 0–120 của khung 1920×1080 (`HubNav.BarHeight`). Nút mới đặt sau thanh dựng; trang kín màn dùng hộp nội dung cao từ y 120 (`PageBox`) để neo mép dưới không lọt xuống vạch. `LobbySceneTests.NoButtonUnderBar` và `FullScreenPage` bắt lỗi này. Màn mở bằng ô của thanh thì PlayMode bấm `NavTab…_PH_320x120`, không `LoadScene`.
- **Lobby có camera thế giới** (Vẽ lại quán, thay `WorldScroll`): quán là sàn chính chữ nhật nghiêng (ảnh PNG tạm `FloorSurface_PH`) cùng phòng bếp 3×6 NHÔ RA TRÁI ngoài sàn ở cột âm (`KitchenFloor_PH`, tường riêng, tường thấp + `KitchenDoor_PH` ở `c = 0`), sân chữ L ngoài sàn (`YardBottom_PH`, `YardRight_PH`, sâu `YardDepth`, hàng rào chỉ trụ ở mép ngoài); tường sau kéo qua bếp, hở cổng `Gate_PH`, cửa hông cảnh `SideDoor_PH` (thủng tường trái ở `r ∈ [7, 9)`, có `WallLeftLintel` phía trên; mọi tường dày 0,12; tường thấp bếp chia từng ô để người đi qua cửa vẽ trước/sau đúng; ngưỡng cửa bếp là tấm phẳng) và mảng vườn trái `YardLeft_PH` + lối `SidePath_PH` + hàng rào trái ngoài lưới đặt đồ; một hệ ô chung chia vùng (`FurnitureLayout.ZoneOf`, gốc (0,0) = góc trên-trái sàn chính); ảnh vẽ bằng `tools/gen_restaurant_art.py`; không còn Grid/Tilemap isometric; lưới Build là một ảnh `BuildGrid_PH_<w>x<h>` tô theo vùng (bếp cam, sân xanh, lối vào đỏ)) + `SpriteRenderer` dưới `World`, nhìn bằng camera orthographic; lớp `WorldDrag` (Image trong suốt, dưới mọi HUD) nhận kéo dời camera (`RestaurantCamera`). Nút mới của Lobby vẫn đặt trong `LobbyHud` (Canvas), không đặt vào `World`; hộp phủ cả màn nhận bấm ra ngoài là `Image` + `IPointerClickHandler`, không dùng `Button` (test bố cục quét mọi Button của `LobbyHud`). Hộp mới vẽ trên thanh dùng `NavBarBuilder.OverBar`; hộp Lịch sử quay là một hộp như vậy nhưng vẫn là `IHubPage` để Reset và đổi ngôn ngữ đóng được (L-035).
- **Trang và popup mới kín màn** (L-033): mặc định che kín 1920×1080 với thanh dưới vẫn hiện, nội dung trong vùng trên vạch 120 px; chỉ hộp xác nhận và hộp phần thưởng là hộp giữ cỡ, nền mờ kín màn vẽ trên thanh ([spec UI hub 5.5](../superpowers/specs/2026-11-09-ui-hub-design.md)). Hỏi luật này trước khi vẽ ảnh mô phỏng, đừng lấy cỡ popup đang có làm mặc định.
- **Nút Thông báo và hộp nổi** (UI hub đợt C): nút Thông báo ở `(1790, 20, 110, 100)` vẽ trên Menu, không `Button` nào khác được giao rect đó (có test, xét cả nút đang tắt và các tỉ lệ màn). Hộp nổi trên hub (hộp Thông báo, hộp Hồ sơ) cài `IHubOverlay`: không đổi bố cục Lobby, không dừng quán, vẫn đóng được qua `HubNav.CloseOpenPages` (L-035). Hai hộp này là ngoại lệ của L-033 (hộp giữ cỡ, nền mờ kín màn vẽ trên thanh; user chốt 2026-11-12). Nền hộp Hồ sơ không là `Button`: bấm nền không đóng, để khỏi mất chữ đang gõ.

## Build phát hành

Nội dung Addressables (chữ Localization) đóng gói tự động khi build player Android và WebGL ("Build Addressables on Player Build" đã bật); `AndroidBuild.Problems`/`WebGLBuild.Problems` báo lỗi nếu tắt.

Quyết định: [D-015](../decisions/decisions.md). Checklist cho user: [production-deploy](../release/production-deploy.md).

- **Điểm vào:** `BunDauPeo.EditorTools.AndroidBuild.BuildRelease` (APK debug thử vẫn là `Build`, D-011). Đuôi `-buildOutput` là `.aab` thì ra AAB kèm symbols, đuôi `.apk` thì ra APK phát hành để smoke; không có thì ra `D:/bdp_BunDauPeo/android/release/BunDauPeo-<versionCode>.aab`.
- **Ký:** bốn biến môi trường `BDP_KEYSTORE_PATH`, `BDP_KEYSTORE_PASS`, `BDP_KEY_ALIAS`, `BDP_KEY_PASS`, đặt trong phiên shell chạy build, không ghi ra file. Keystore để ở `D:/bdp_BunDauPeo/keys/` (ngoài repo, `.gitignore` chặn `*.keystore`, `*.jks`, `*.aab`). Mật khẩu không vào chat, log, `ProjectSettings`.
- **Lệnh** (Editor đóng; chạy nền, chờ thông báo, không poll):

```bash
unity build . --target Android --execute-method BunDauPeo.EditorTools.AndroidBuild.BuildRelease --output-path ../../bdp_BunDauPeo/android/release/BunDauPeo-1.aab --log-file ../../bdp_BunDauPeo/android/release/build-aab.log --timeout 3600
```

- **Kiểm sau build:** `aapt2 dump badging` (package, `targetSdkVersion '36'`, `versionCode`, không `debuggable`), `aapt2 dump permissions`, `zipalign -c -P 16 -v 4` (căn lề 16 KB); `unzip -l` AAB có `base/lib/arm64-v8a/` và symbols. Công cụ ở `Android/sdk/build-tools/` trong thư mục Editor.
- `BuildRelease` luôn trả lại cài đặt ký và `buildAppBundle` trong `finally`; chỉ `Application.isBatchMode` mới thoát Editor.

## Online

Mạng là bắt buộc từ Online đợt 1 ([D-014](../decisions/decisions.md), [spec](../superpowers/specs/2026-11-13-online-design.md)). Boot không dựng session; chạm Tiêu đề mới đăng nhập và dựng session (`IGameStarter.StartAsync`).

- **Chế độ server trong Editor:** menu `Tools/BunDauPeo/Online Mode/Local` (mặc định: `LocalGameServer` trong bộ nhớ, bản đệm `save.json` làm dữ liệu "server" nên tiến độ còn qua các lần Play; mọi công cụ D-009 giữ nguyên) và `.../UGS (development)` (đăng nhập thật). Lựa chọn lưu trong `EditorPrefs`. Bản build luôn dùng UGS: build Development → `development`, bản phát hành → `production`; **bản web Release (WebGL, D-020) → môi trường `demo`; bản web Development → `development`** (đổi 2026-12-25 để thử module mới khi `demo` còn module cũ; Editor vẫn `development` dù target WebGL). Web hiện đủ liên kết tên + mật khẩu, Xoá tài khoản, Reset như bản Android; Google ẩn (chưa có token). Deploy module lên `demo` cần user cho phép riêng như `production`; `demo` do user tạo trên Dashboard (Anonymous + Username/Password, Cloud Save, Cloud Code), lệnh `Dev*` không chạy ở đó.
- **Test** (EditMode, PlayMode) luôn dùng `LocalGameServer`: PlayMode đặt `GameBootstrap.ServerFactory` ở SetUp và trả `null` ở TearDown (như `SavePathOverride`), vào game bằng `BootToLobby()` (Boot → Tiêu đề → chạm `TapArea` qua raycast). Lỗi mạng giả: `FailNext`, `FailNextOn(nameof(IGameServer.XxxAsync), status)`, `SimulateOtherDevice`, cổng treo `UploadGate`/`LoadGate`. Tua đẩy save bằng `ServiceLocator.Get<CloudSync>().Tick(giây)`.
- **Hộp mạng** là `OnlineOverlay` (dựng bằng code, `sortingOrder` 1100, trên cả panel DEV): `OnlineRetryBtn_PH_340x110` là nút duy nhất (Thử lại hoặc Về màn Tiêu đề).
- **Gọi UGS thật từ Editor:** chỉ trong Play (L-038), Editor phải đăng nhập tài khoản Unity. Đọc log `UgsGameServer` trong Console.
- **Module server** (`ServerModule/`): `dotnet test ServerModule/BunDauPeoServer.sln` (Editor không cần đóng). Deploy bằng Deployment Window của Editor (file `Assets/_Project/Online/Cloud/BunDauPeoServer.ccmr`) lên `development`. Deploy lên `production` chỉ khi user cho phép. Không commit `ServerModule/**/bin/`, `obj/`, hay khoá service account.
- **Số liệu cân bằng của server (đợt 2):** server không đọc `ScriptableObject`, nó đọc `ServerModule/BunDauPeoServer/GameData.json` (nhúng vào module). Xuất file bằng menu `Tools/BunDauPeo/Export Server Data` hoặc `unity run . -- -executeMethod BunDauPeo.EditorTools.ServerDataExport.Export` (Editor đóng). Test `GameDataBuilderTests` so file với dữ liệu project, nên **đổi số liệu = xuất lại + `dotnet test` + deploy module** (deploy cần user cho phép). Máy so mã băm (`DataHash`) của bản mình với bản server trả ở Bootstrap: lệch chỉ ghi cảnh báo, lệnh vẫn chạy đúng luật của server.
- **Màn chờ (`WaitOverlay`)** dựng bằng code, sống qua đổi scene (`sortingOrder` ngay dưới hộp mạng): mọi lệnh game đi qua `CommandGate` (một lệnh mỗi lúc, mã `RequestId`, hẹn 10 giây, Thử lại gửi lại cùng mã nên không trừ hai lần). Chặn cả màn kể cả thanh dưới; chữ "Đang gửi…" chỉ hiện sau 0,5 giây. Hộp Cần cập nhật (`ClientTooOld`) dùng lại `OnlineBox_PH_900x420` của `OnlineOverlay`.
- **Tài khoản và Hộp thư (đợt 3):** `IAccountService` (Core): `LocalAccountService` cho test và Editor chế độ Local (liên kết trong bộ nhớ, mất sau mỗi lần Play; muốn thử xung đột thì hai service chung `LocalAccountDirectory`) và `UgsAccountService` (Online: tên đăng nhập + mật khẩu bằng `AddUsernamePasswordAsync` / `SignInWithUsernamePasswordAsync`, Google bằng `LinkWithGoogleAsync` / `SignInWithGoogleAsync` qua `IGoogleTokenProvider`; **chưa có nguồn token nên chưa có nút Google**, xem Task 10 ở kế hoạch đợt 3). Không bao giờ `ForceLink` (test `NeverForceLink`). Ba hộp tài khoản là `AccountBoxes` (dựng bằng code, `sortingOrder` 1090, dưới `OnlineOverlay`); đổi người chơi đi qua `AccountSwitcher` (Boot dừng đẩy save trước khi đăng nhập). Tiêu đề có `TitleAccountBtn_PH_480x90`; Hồ sơ có dòng Tài khoản; Hộp thư là `MailPage` (nút `HubRoundBtnMail_PH_110x110`, nguồn thư `IMailSource`, thư ghim nhắc liên kết, trạng thái đọc ở `PlayerSave.MailRead`). Xuất `GameData.json` có `MissionCatalog` bằng `ServerDataExport.Export` (lệnh ở bảng trên). Tên đăng nhập + mật khẩu phải được bật trên Unity Dashboard (Authentication) mới thử được trên `development`.
- **Quà (đợt 4):** `ListGifts`/`ClaimGift`/`ClaimAllGifts` (server), `GiftService` + `GiftMailSource` (máy, thư `gift:<id>` trong Hộp thư), trạng thái xoá ở `PlayerSave.MailDeleted`. **Tạo quà trên Dashboard:** Unity Dashboard → Cloud Save → **Custom data**, đúng môi trường (mặc định Dashboard mở `production`, nhớ đổi sang `development` khi thử) → id `gifts`, khoá `list`, giá trị là JSON mảng: `[{"id":"launch_2026","titleVi":"Quà ra mắt","titleEn":"Launch gift","rewards":[{"type":"Gem","amount":300},{"type":"Coin","amount":5000}],"startUtc":"2026-12-31T00:00:00Z","endUtc":"2027-01-14T00:00:00Z"}]`. Luật: `type` ∈ `Gem|Coin|Material`; `amount` 1…1.000.000; tối đa 10 dòng thưởng/quà và 200 quà; `id` `[a-z0-9_]` 1…40 ký tự, không trùng; `startUtc`, `endUtc` đúng định dạng ISO (thiếu hoặc sai tên khoá thì quà bị bỏ), `endUtc > startUtc`; **không dùng lại id** (id đã phát nằm mãi trong danh sách đã nhận, không tỉa: quà mới trùng id sẽ hiện "Đã nhận" và không ai nhận được). `startUtc`/`endUtc` là **UTC**: giờ Việt Nam trừ 7 (ví dụ 07:00 ngày 14/01 giờ VN = `2027-01-14T00:00:00Z`). Quà vi phạm bị bỏ riêng quà đó; JSON hỏng thì Hộp thư giữ danh sách cũ. Không deploy lại khi đổi quà. **Editor chế độ Local:** quà đọc từ `gifts.json` cạnh `save.json` (cùng hình JSON trên, không có file = không có quà); Menu → DEV → **Quà thử** ghi một quà mẫu hạn 7 ngày (nút chỉ có khi Local), mở Hộp thư là thấy.
- **Lỗi giả cho test lệnh:** `LocalGameServer.DelayNext(gate)` (treo lệnh kế tiếp tới khi `gate.SetResult`), `LoseNextReply()` (server chạy rồi, máy không nhận được trả lời: Thử lại phải lấy lại đúng kết quả đã ghi), `SimulateOtherDeviceBootstrap()` (máy khác vừa mở), `RejectDev` (như server phát hành, lệnh DEV trả `DevOnly`). Test service dùng `ServerRig` (server giả đã đăng nhập + cổng không hết giờ) và `.Sync()` vì `LocalGameServer` trả Task đã xong.
- **Trận cờ, `ServerProtocol.Version` và `MinProtocolVersion` 6:** `EnterStage(stageId, team, dataMark)` so dấu dữ liệu, kiểm đội hình, tự điền cấp và sao từ state server, trừ thể lực, giữ `ServerState.PendingBattle` (hạt giống + đội) và trả vé. `CompleteStage(ticket, moves)` chơi lại đúng các nước của người chơi bằng `ChessReplay.Run`; thắng thật mới trao thưởng (cố định mỗi lần, một lần ở lần đầu). `SweepStage(stageId)` trừ 1 `item_sweep_ticket` + thể lực, chỉ trao thưởng cố định. **Đổi luật hoặc AI thì tăng `ChessReplay.RulesVersion`** (nằm trong `DataMark`), cập nhật `ParityExpected`, chạy cả EditMode lẫn dotnet: máy và server khác luật thì hiện "Cần cập nhật game" ngay lúc vào màn, chứ không từ chối oan trận thắng.
- **Lên số liệu mới khi có người đang đánh:** trận vẫn ra thắng thì trả thưởng như thường; không ra thắng mà dấu số liệu đã đổi thì trả `BattleOutdated`, hoàn thể lực, không tính là gian lận.
- **Thắng rồi tắt game lúc mất mạng (user chốt 2026-12-24):** `StageProgressService.CompleteAsync` ghi vé và các nước đi vào `PlayerSave.UnsentWin` trước khi gửi, server trả lời dứt khoát thì xoá. Mở game: `OnlineStartup` đọc nó từ bản đệm **trước khi** save server ghi đè, chỉ gửi khi vé khớp `ServerState.PendingTicket`, nên không trao hai lần. Mất mạng thì Tiêu đề hiện Thử lại; server lỗi hoặc máy khác vừa giành phiên thì vẫn vào game và giữ trận cho lần sau. Dữ liệu mới làm trận cũ không chơi lại được (ví dụ bỏ nhân vật) thì server trả `BattleOutdated`, không ném lỗi. Field này không đẩy lên server. Vào màn mới cũng gửi trận chờ trước (`SendUnsentAsync`), vì vé mới thay vé cũ. Chế độ Local không giữ vé qua lần Play nên chỉ thử được bằng test (`OnlineStartupTests.UnsentWin_*`) hoặc server thật.
- **Lệnh gửi trễ:** server nhớ 64 `RequestId` gần nhất (`CommandRunner.RememberedRequests`). Lệnh cuối gửi lại thì nhận lại đúng kết quả cũ; mã cũ hơn trả `AlreadyDone` kèm state mới, không chạy lần hai. Phía máy `CommandGate.AlreadyDone` áp state đó, nơi gọi chỉ việc không cộng gì thêm.
- **Deploy module làm bản đợt cũ kẹt ở Tiêu đề:** sau khi deploy đợt 2 lên `development`, APK hay Editor chế độ UGS trên nhánh đợt 1 gọi `Bootstrap` bị từ chối (`ClientTooOld`) và dừng ở "Không kết nối được". Đó là hàng rào bản cũ (spec con 3.3), không phải lỗi.

## Git

- **Ai commit:** chỉ kênh 📋 Thư ký, khi một kênh gửi báo cáo cuối kênh (user chốt 2026-11-06, luật ở [studio/roles/secretary.md](../studio/roles/secretary.md)). Kênh khác tạo và chuyển nhánh được, nhưng không commit. Push lên `origin` (`https://github.com/Sweet-Yuu/BunDauPeo2.git`); nhánh chưa có upstream thì `git push -u origin <nhánh>`. Không force push, không sửa lịch sử đã push. Chỉ push khi báo cáo của worker ghi test xanh; test đỏ thì trả lại worker sửa.
- **Kênh 👑 CEO** (hoặc session không ghi vai): chỉ commit/push khi user yêu cầu.
- Cuối ngày làm việc, user tự kiểm tra và push các commit còn sót; không có lịch tự động.
- **Nhánh làm việc (user chốt 2026-12-23):** nhánh agent tạo ra chỉ để hoàn thành một task; gộp vào `user/temp` xong thì 📋 xoá nhánh đó trên GitHub và trên máy, gỡ luôn worktree của nó. **Gộp không hỏi lại user (user chốt 2026-12-24, thay L-086):** việc đã xong và nội dung đã được user duyệt (spec, ảnh, kế hoạch) hoặc Leader nghiệm thu (code) thì kênh đó chỉ nhắn 📋 "gộp rồi xoá" kèm nhánh + hash; 📋 làm luôn. Vẫn phải hỏi user khi: có xung đột, nội dung chưa duyệt, gộp vào `main`, hoặc đụng nhánh riêng của user. Không giữ nhánh đã gộp. `main`, `user/temp` và nhánh riêng của user không xoá.
- `.gitignore` đã chặn `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `*.sln`, `*.csproj`. `git add` theo đường dẫn cụ thể, không `git add -A` (đã chặn trong `.claude/settings.json`).
- File mới trong `Assets/` thì add theo thư mục hoặc add cả `<file>.meta`; trước mỗi commit chạy `git status --short`, không để sót `?? *.meta` (L-005).
- Message commit nhiều dòng: ghi ra file trong scratchpad rồi `git commit -F <file>`. Windows PowerShell 5.1 cắt chuỗi có `"` thành pathspec (L-017).

## Kiểm tra sau thay đổi

- Compile: `unity recompile` (Editor đang mở) hoặc chạy `unity test`; không lỗi compile, không "Missing script" / "Missing reference".
- Với thay đổi gameplay: chạy Play Mode scene liên quan và xác nhận hành vi mong muốn.
