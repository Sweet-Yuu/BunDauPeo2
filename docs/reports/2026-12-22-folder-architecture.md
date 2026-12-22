# Báo cáo tổ chức lại khung code & folder — `new/` / `old/` (2026-12-22)

> **Đọc khi:** cần biết lần refactor 2026-12-22 đã đổi gì, file nào chuyển đi đâu, vì sao có `new/`/`old/`, hoặc cần đối chiếu kết quả test/Graphify/Archify.
> **Cập nhật khi:** có thêm đợt di chuyển folder/asset lớn hoặc đổi quy ước `new/`/`old/`.

## 1. Yêu cầu user (chốt 2026-12-22)

1. Đọc `docs/guides/architecture.md` và sửa khung code theo đúng kiến trúc đó; đưa cấu trúc vào sơ đồ Graphify để sau này sửa gì không cần đọc lại cả dự án.
2. Ghi rõ trong `CLAUDE.md` (và `AGENTS.md`) luật **làm Graphify + Archify song song với thiết kế game**.
3. Mọi folder script/asset chia theo **tính năng**, không ném chung code cùng loại vào một folder phẳng.
4. `old/` để biết là không dùng nhưng sẽ cần lúc nào đó; `new/` là hiện tại đang dùng. Code/ảnh không dùng chuyển vào `old/` (kèm `.meta` để giữ GUID), không xoá.
5. Báo cáo lại trong `docs` những gì đã làm.

## 2. Cấu trúc sau refactor (tóm tắt)

Chi tiết cây folder: [docs/project/structure.md](../project/structure.md); sơ đồ Archify: [docs/diagrams/bundaupeo-folder-map.html](../diagrams/bundaupeo-folder-map.html).

### Script (giữ nguyên `.asmdef`, namespace; `.asmdef`/`AssemblyInfo` vẫn ở gốc assembly)

| Assembly / thư mục | `new/` chia nhóm | Script cũ / giữ chỗ |
|---|---|---|
| `UI/Scripts` | `Shared`, `Account`, `Title`, `Hub`, `Tasks`, `Characters`, `Combat`, `Gacha`, `Restaurant`, `Guests`, `Story`, `Inventory`, `Text` | `Scripts/old/.gitkeep`; các folder `Title/`, `Text/`, `Inventory/` sẵn có được chuyển nguyên vào `new/` |
| `Boot/Scripts` | `Startup`, `Session`, `Data`, `Platform` | `old/.gitkeep` |
| `Characters/Scripts` | `Data`, `Services` | `old/.gitkeep` |
| `Combat/Scripts` | `Data`, `Battle`, `Services` | `old/.gitkeep` |
| `Core/Scripts` | `Account`, `Save`, `Session`, `Localization`, `Profile`, `Audio` | `old/.gitkeep` |
| `Gacha/Scripts` | `Data`, `Services` | `old/.gitkeep` |
| `Missions/Scripts` | `Data`, `Services` | `old/.gitkeep` |
| `Online/Scripts` | `Cloud`, `Web` | `old/.gitkeep` |
| `Restaurant/Scripts` | `Data`, `Furniture`, `Guests`, `Simulation`, `Services` | `old/.gitkeep` |
| `Rules` (không có `Scripts/`) | `new/Data`, `new/Rules`, `new/Commands` | `old/.gitkeep`; csproj server vẫn glob `Assets/_Project/Rules/**/*.cs` nên không ảnh hưởng build server |
| `Editor` | `new/SceneBuilders`, `new/ArtQuality`, `new/Build`, `new/Tools`, `new/Data` | `old/.gitkeep` |
| `Playtest` | `new/Runtime` | `old/.gitkeep` |
| `Tests` (EditMode) | `new/EditMode/{Title,Hub,Tasks,Characters,Combat,Gacha,Restaurant,StoryGuests,AccountOnline,Core,UI,Localization,EditorBuild,Inventory,Support}` | `old/.gitkeep` |
| `Tests/PlayMode` | `new/{Online,Restaurant,UI,Gameplay}` | `old/.gitkeep` (asmdef vẫn ở `Tests/PlayMode/`) |

### Asset / dữ liệu

- `Art`: `Art/new/{Fx,Restaurant,UI}/` + `Art/old/.gitkeep`.
- `Audio`: `Audio/new/{Music,Sfx,SoundBank_PH.asset}` + `Audio/old/.gitkeep`.
- `UI/Art`: ảnh đang dùng vào `UI/Art/new/` (3 PNG tiêu đề); **`Title 900x300.png` không được tham chiếu → `UI/Art/old/`**.
- `UI/Prefabs`: toàn bộ prefab hiện tại vào `UI/Prefabs/new/` (gồm `Items/` WIP của user); `old/.gitkeep`.
- `UI/Resources`: prefab/asset/font vào `Resources/new/`; `old/.gitkeep`. `Resources.Load` đổi sang path `new/...`.
- `Gacha`: `Art/new/Summoning/`, `Animations/new/Summoning/`, `Prefabs/new/Cutscenes/`, `Data/new/`; mỗi folder có `old/`.
- `Data` các domain (`Boot`, `Characters`, `Combat`, `Gacha`, `Missions`, `Restaurant`) chuyển vào `Data/new/...`; `Data/old/.gitkeep`.
- `Restaurant`:
  - Prefab cũ `Restaurant/Prefabs/_Old/` → `Restaurant/Prefabs/old/` (giữ file + `.meta`), tạo `Restaurant/Prefabs/new/.gitkeep`.
  - Tile cũ `Restaurant/Data/Tiles/_Old/Tile_BuildGrid.asset` → `Restaurant/Data/old/Tiles/Tile_BuildGrid.asset`; tạo `Restaurant/Data/new/Tiles/.gitkeep` làm chỗ giữ tile mới.
- Các thư mục chỉ có `.gitkeep` (`Boot/Animations`, `Characters/Art`, `Core/Data`, `UI/Data`, …) được tạo `new/.gitkeep` + `old/.gitkeep`.
- **Không có file `.cs` runtime nào bị xoá hoặc kết luận chắc chắn là unused** trong đợt này; `old/` của Scripts hiện là giữ chỗ, sẵn sàng nhận code cũ sau này.
- Giữ nguyên và không di chuyển (ngoại lệ engine/Addressables): `Scenes/`, `Settings/`, `Localization/`, `AddressableAssetsData/`, `Assets/Plugins/`, `Assets/__Vux/`, `_Scratch/`.

## 3. Cập nhật đường dẫn & builder/test bị ảnh hưởng

- `Resources.Load` / `ResourcePath`: `AccountBoxes`, `OnlineOverlay`, `WaitOverlay`, `PopupTween`, `UiPalette`, `UiTuning`, `Fonts/LiberationSans`, `InventoryPanel` đều đổi sang `new/...`.
- `ProjectSetup`: các hằng `CharacterData`/`RestaurantData`/`CombatData`, `MissionsFolder`, `CatalogPath`, `NewGameConfigPath` trỏ `.../Data/new/...`; thêm helper `EnsureFolderPath` (tạo folder cha đệ quy) và gọi trong `GetOrCreateAsset` để setup lại từ đầu vẫn tạo đúng `Data/new`.
- `RestaurantSceneBuilder`: `TilesFolder` trỏ `Data/new/Tiles`; thêm `OldTilesFolder = Data/old/Tiles`; `ArchiveOldTiles()` chuyển tile cũ vào `old/Tiles` thay vì `_Old`.
- `InventoryPrefabBuilder`: tạo `Items` trong `UI/Prefabs/new`; `InventoryOverlay.ResourcePath = "new/InventoryPanel"` (giữ nguyên phần code WIP của user, chỉ sửa path bắt buộc).
- `AudioBuilder`/`AudioFolderImporter`: `BankPath`, `SfxFolder`, `MusicFolder` trỏ `Audio/new/...`; `AssetSetupManual` và test `ArtPickupTests` cập nhật theo.
- Test đọc file/asset: `AccountBoxesPrefabTests`, `AccountFlowTests`, `OverlayPrefabTests`, `GachaRevealAssetTests`, `SmokeLoopTests`, `AccountBoxesPrefabTests`, `RestaurantHierarchyTests`, `RestaurantWorldSceneTests`, `HardcodedTextTests` (quét `Editor` đệ quy để vẫn thấy SceneBuilder trong `Editor/new/SceneBuilders`) đã cập nhật.
- Tool Python `tools/gen_cats.py`, `tools/gen_restaurant_art.py`: output trỏ `Assets/_Project/Art/new/Restaurant`.
- Test kiểm tra scene không phụ thuộc asset cũ đổi từ `/_Old/` sang `/old/`.

## 4. Graphify & Archify (song song với thiết kế game)

- **Graphify:** đã thêm `.graphifyignore` cho `Assets/_Project/**/old/`, `.agents/`, `.codex/`, `_Scratch/`, `__Vux/`, `test-results.xml` để graph chỉ phản ánh nội dung đang dùng; chạy `graphify update .`:
  - Kết quả: **8700 nodes, 34282 edges, 232 communities**; 590 file AST được trích xuất; cập nhật `graphify-out/graph.json`, `graph.html`, `GRAPH_REPORT.md`.
  - Graph giờ map theo đường dẫn mới (`.../new/...`), nên lần sau tra class/luồng bằng `graphify query/explain/path/def/callers` thay vì đọc lại cả dự án.
- **Archify:**
  - Đã tạo mới **`docs/diagrams/bundaupeo-folder-map.html`** (tree diagram) thể hiện toàn bộ cây `new/`/`old/` + nhóm tính năng + ngoại lệ; chạy `archify finalize ... --browser-check`:
    - Kết quả: `gates validate:pass deliver:pass check:pass browser-check:pass`; receipt `.archify/folder-bundaupeo-20261222/bundaupeo-folder-map.finalize-summary.json` (chưa perceptual visual review — chỉ automated gates).
  - `docs/diagrams/bundaupeo-architecture.html` giữ nguyên và vẫn kiểm chứng được theo commit `HEAD` (candidate `.archify/architecture-bundaupeo-20261221-205814/candidate.json` giữ source paths ở revision đã commit); sau khi commit đợt refactor này, có thể cập nhật lại citation của diagram kiến trúc tổng thể nếu muốn trỏ trực tiếp vào `new/`.
- Đã ghi luật bắt buộc vào `CLAUDE.md`, `AGENTS.md`, `docs/guides/architecture.md` mục 2.1–2.2 và `docs/README.md` nguyên tắc.

## 5. Tài liệu đã sửa/thêm

- Sửa: [CLAUDE.md](../../CLAUDE.md), [AGENTS.md](../../AGENTS.md), [docs/guides/architecture.md](../guides/architecture.md), [docs/project/structure.md](../project/structure.md), [docs/README.md](../README.md), [docs/guides/asset-setup-manual.md](../guides/asset-setup-manual.md), [docs/studio/roles/designer.md](../studio/roles/designer.md), [docs/studio/roles/engineer.md](../studio/roles/engineer.md), [docs/studio/streams/content.md](../studio/streams/content.md).
- Thêm: báo cáo này, [docs/diagrams/bundaupeo-folder-map.html](../diagrams/bundaupeo-folder-map.html).

## 6. Kiểm tra thực tế (Unity CLI, Editor đóng)

- `unity test . --mode EditMode --output ...`:
  - **Tổng 2120 test: 2106 passed, 13 failed, 1 skipped.**
  - 13 lỗi đúng baseline sẵn có của user (không do refactor): `LobbySceneTests` (11 test), `PlaceControllerTests.HudToggle_HidesAndShowsEveryHudRoot_OffWhileBuilding_ResetsOnDisable`, `RestaurantHierarchyTests.Canvas_IsEightGroupsThenFxLayer_FullStretchNoGraphic`.
  - `InventoryTests`, `ProjectSetupTests`, `HardcodedTextTests`, `AccountFlowTests` (9/9 khi chạy riêng sau khi sửa path) đều xanh.
- `unity test . --mode PlayMode --output ...`:
  - **Tổng 133 test: 112 passed, 10 failed, 11 skipped.**
  - 10 lỗi đúng baseline sẵn có: `MailPlayTests` (2), `SmokeLoopTests` (6), `UiTweenPlayTests` (2) — các lỗi UI/notify/scene do thay đổi sẵn có của user trước đợt refactor.
- Không chạy rebuild scene/prefab; asset chỉ di chuyển file + `.meta` (giữ GUID). Unity tự sinh `.meta` cho các folder `new/`/`old/` mới khi chạy test — cần commit các `.meta` này cùng đợt refactor.
- **Chưa commit/push** (chỉ kênh 📋 Thư ký được phép commit/push; user chưa yêu cầu commit).

## 7. Việc còn lại / lưu ý

- Khi commit đợt này: đưa toàn bộ file mới trong `new/`, `.meta` folder mới, `docs/diagrams/bundaupeo-folder-map.html`, `graphify-out/`; kiểm tra `git status` để chắc chắn không bỏ sót `.meta` của folder mới.
- Các diagram luồng màn hình chi tiết (đã bàn trước đây) chưa được tạo trong đợt này; khi làm tiếp cần bám code hiện tại trong các folder `new/` và cập nhật song song Graphify/Archify.
- Baseline test đỏ còn lại nên xử lý ở task riêng (không thuộc phạm vi tổ chức folder).
