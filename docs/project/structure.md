# Cấu trúc thư mục & đặt tên

> **Đọc khi:** tạo file/thư mục mới, tìm chỗ đặt asset hoặc script.
> **Cập nhật khi:** thêm thư mục cấp 1–2 dưới `Assets/` hoặc đổi quy ước đặt tên.
> **Luật gốc:** [docs/guides/architecture.md](../guides/architecture.md) mục 2.1; báo cáo lần tổ chức lại 2026-12-22: [docs/reports/2026-12-22-folder-architecture.md](../reports/2026-12-22-folder-architecture.md).

## Quy ước `new/` và `old/` (bắt buộc từ 2026-12-22)

- Mỗi thư mục nội dung (`Scripts`, `Data`, `Art`, `Prefabs`, `Animations`, `Resources`, `Audio`, `Editor`, `Tests`, `Playtest`, `Rules`) có hai nhánh:
  - `new/`: nội dung **đang dùng** — bên trong chia tiếp theo tính năng/nhóm trách nhiệm, **không ném chung** nhiều script vào một folder phẳng.
  - `old/`: nội dung **không còn dùng** nhưng giữ lại (không xoá) để tham khảo/khôi phục. Chuyển sang `old/` phải di chuyển cả `.meta` để giữ GUID.
- Muốn dùng lại thứ trong `old/`: chuyển sang `new/`, cập nhật đường dẫn hard-code (`Resources.Load`, builder, test đọc file, tool) rồi chạy Unity/test.
- `.asmdef` và `AssemblyInfo.cs` giữ ở gốc thư mục assembly tương ứng; không tạo thêm assembly/namespace khi chỉ tổ chức lại folder.
- Thư mục chỉ giữ chỗ: có `new/.gitkeep` và `old/.gitkeep`.
- **Ngoại lệ giữ nguyên đường dẫn engine/Addressables:** `Assets/_Project/_Scenes/`, `Assets/_Project/Settings/`, `Assets/_Project/Localization/`, `Assets/AddressableAssetsData/`, `Assets/Plugins/`, `Assets/__Vux/`, `_Scratch/`.

## Cây hiện tại

```
Assets/
  Scenes/                  SampleScene.unity (scene mẫu template)
  Settings/                URP, Renderer2D, Input actions (template)
  _Project/
    Art/
      new/{Battle,Fx,Restaurant,Title,UI,UiKit}/   ảnh/sprite/hiệu ứng đang dùng
        (Title: nền + DancingCat; UiKit: nút, icon user đang gắn ở màn Quán)
      old/                        ảnh không dùng (giữ .gitkeep khi trống)
    Audio/
      new/{Music,Sfx (Sfx/Battle: 33 tiếng trận cờ, sinh bằng tools/gen_battle_sfx.py), SoundBank_PH.asset}
      old/
    Boot/                    BunDauPeo.Boot
      Scripts/new/{Startup,Session,Data,Platform}/
      Scripts/old/
      Data/new/{NewGameConfig.asset}; Data/old/
      Animations|Art|Prefabs/{new/.gitkeep, old/.gitkeep}
    Characters/              BunDauPeo.Characters
      Scripts/new/{Data,Services}/; Scripts/old/
      Data/new/{CharacterCatalog,LevelConfig,StarConfig,ChessConfig,Characters/,ChessSkills/,Animations/}; Data/old/Skills/
    Combat/                  BunDauPeo.Combat
      Scripts/new/{Data,Services}/; Scripts/old/{Battle,Data}/
      Data/new/{CombatConfig,StageCatalog,ChapterCatalog,Stages,Chapters,Stories}/; Data/old/{Enemies,Skills}/
    Core/                    BunDauPeo.Core
      Scripts/new/{Account,Save,Session,Localization,Profile,Audio,Data}/; Scripts/old/
      Data/new/FeatureUnlockConfig.asset (tính năng mở ở cấp hoặc màn nào); Data/old/.gitkeep; Animations|Art|Prefabs tương tự
    Gacha/                   BunDauPeo.Gacha
      Scripts/new/{Data,Services}/; Scripts/old/
      Data/new/{GachaBannerCatalog,banner_standard}; Data/old/
      Art/new/Summoning/ + Art/old/
      Animations/new/Summoning/ + Animations/old/
      Prefabs/new/Cutscenes/ + Prefabs/old/
    Items/                   BunDauPeo.Items (Kattery v2: Item + Inventory)
      Scripts/new/Data/{ItemDefinition,ItemCatalog,ItemLookup}; Scripts/old/ (trống)
      Data/new/{ItemCatalog, Items/item_*}; Data/old/
    Missions/                BunDauPeo.Missions
      Scripts/new/{Data,Services}/; Scripts/old/
      Data/new/{MissionCatalog,Missions/}; Data/old/
    Online/                  BunDauPeo.Online
      Scripts/new/{Cloud,Web}/; Scripts/old/
    Restaurant/              BunDauPeo.Restaurant
      Scripts/new/{Data,Furniture,Guests,Simulation,Services,Cafe}/; Scripts/old/   (Cafe: quán mới Kattery v2, chạy cạnh quán cũ tới Task 15)
      Data/new/Cafe/ (CafeConfig, công trình, món, mèo khách, câu cá, bộ nền; dựng bằng CafeDataSetup)
      Data/new/{RestaurantConfig,dish/customer/upgrade/quality/story/furniture...}/
      Data/new/Tiles/ (giữ chỗ) — Data/old/Tiles/Tile_BuildGrid.asset (asset lưới cũ)
      Prefabs/new/ (giữ chỗ) — Prefabs/old/ (prefab quán cũ, trước là `_Old/`)
    Rules/                   BunDauPeo.Rules (C# thuần, dùng chung server)
      new/{Data,Rules,Commands,Chess,Cafe}/; old/   (Chess: luật trận cờ 6×6, AI, chơi lại trận; Cafe: luật quán + farm, câu cá, mèo khách)
    UI/                      BunDauPeo.UI
      Scripts/new/{Shared,Account,Title,Hub,Tasks,Characters,Combat,Gacha,
                   Restaurant,Guests,Story,Inventory,Text}/
      Scripts/old/
      Art/new/{Title.png, Sheet Title.png, Sheet Title new.png}/; Art/old/{Title 900x300.png}
      Animations/new/Title/   mèo nhảy ở Tiêu đề (Idle, StartDance, EndDance); Animations/old/
      Prefabs/new/{Inventory (ItemCard), Restaurant/{Panels,Build,Pages,TopBar,Popups,MiniGames,Alerts}}/; Prefabs/old/ (có Items/: Item_Coin, Gem, Stamina, Material, ExpPotion)
        (màn Đội hình: Prefabs/new/Restaurant/Pages/FormationPage_PH_1920x1080.prefab + Scripts/new/Combat/Formation*.cs; dựng bằng FormationPrefabBuilder)
        (cutscene Ulti: Prefabs/new/Cutscenes/, mỗi mèo một prefab, ảnh ở Art/new/Battle/Ulti/<mèo>/; tạo cái còn thiếu bằng UltimateCutsceneBuilder)
        (màn Thắng và Thua của trận cờ: Scripts/new/Combat/Chess{Win,Lose}View.cs + ChessResultText.cs, dựng trong ChessBattleBuilder, nằm trong scene ChessBattle; dữ liệu ở Combat/Scripts/new/Services/{BattleStats,PowerTips}.cs)
        (nhóm Hud của scene Quán ở lại trong scene, không có thư mục)
      Resources/new/{AccountBoxes,InventoryPanel,OnlineOverlay,WaitOverlay,
                     PopupTween,UiPalette,UiTuning,Fonts/{Coiny-Regular (UiFont),
                     LiberationSans + Inter-Regular (dự phòng ★ →)}}; Resources/old/
      Data|Animations/{new/.gitkeep, old/.gitkeep}
    Editor/                  BunDauPeo.EditorTools
      new/{SceneBuilders,ArtQuality,Build,Tools,Data}/; old/
    Playtest/                BunDauPeo.PlaytestKit
      new/Runtime/; old/
    Tests/                   BunDauPeo.Tests (EditMode)
      new/EditMode/{Title,Hub,Tasks,Characters,Combat,Gacha,Restaurant,
                    StoryGuests,AccountOnline,Core,UI,Localization,
                    EditorBuild,Inventory,Support}/
      PlayMode/              BunDauPeo.PlayModeTests
        new/{Online,Restaurant,UI,Gameplay}/; old/
      old/
    Localization/            cài đặt Unity Localization, Locale vi/en, String Table UI/Names/Story (D-022)
    _Scenes/                 Boot.unity, Title.unity, Restaurant.unity, ChessBattle.unity (Trận cờ, vào từ màn Đội hình); old/Battle.unity (trận cũ, không nằm trong bản build)
```

Tài liệu chi tiết từng class/service/feature vẫn nằm ở các file trong `docs/` và `graphify-out/` (dùng `graphify query/explain` thay vì đọc lại cả dự án).

## Quy ước đặt tên & phân chia

- Chia theo **tính năng**, không theo loại file: script UI theo màn/tính năng (`Account`, `Hub`, `Tasks`, `Characters`, `Combat`, `Gacha`, `Restaurant`, `Guests`, `Story`, ...); `Shared` chứa component dùng chung (popup, âm thanh, font, resource bar, hiệu ứng).
- Script runtime trong `Scripts/new/` của từng assembly; Editor builder chia `SceneBuilders`, `ArtQuality`, `Build`, `Tools`, `Data`; test EditMode chia nhóm theo tính năng, test PlayMode chia `Online`, `Restaurant`, `UI`, `Gameplay`.
- Mỗi tính năng là một assembly `BunDauPeo.<Tên>`; namespace trùng tên assembly, riêng `Editor` dùng `BunDauPeo.EditorTools` để không che lớp `UnityEditor.Editor`.
- Tên file C# = tên class chính (bắt buộc với MonoBehaviour).
- Prefab/asset: `PascalCase`, không dấu cách. Sprite: `Tên_trạng_thái_frame` (ví dụ `Player_Run_01`).
- So/quán: `Core` giữ ví, save, ServiceLocator, GameLanguage/GameText, PlayerProfile; `Restaurant`, `Characters`, `Combat`, `Gacha`, `Missions` là các assembly tính năng; `Rules` chứa logic/state thuần dùng chung server. UI và Boot được tham chiếu mọi tính năng.
- `Restaurant/Data/new/Tiles/` là folder giữ chỗ cho tile mới; tile cũ `Tile_BuildGrid` đã chuyển vào `Restaurant/Data/old/Tiles/`. Test kiểm tra scene không phụ thuộc `old/` dùng đường dẫn `/old/`.
- Kattery v2 (2026-12-23): code bỏ nằm trong `old/` và **không biên dịch** (`BDP_OLD`, [D-025](../decisions/decisions.md)): `Core/Scripts/old/Save/AfkState`, `Restaurant/Scripts/old/Simulation/AfkService`, `UI/Scripts/old/{Restaurant/AfkPopup*, Inventory/InventoryItemKind+InventoryItemView}`, `Editor/old/SceneBuilders/AfkPopupBuilder`, test `Tests/old/EditMode/Restaurant/AfkServiceTests`. Thêm Item mới: [asset-setup-manual](../guides/asset-setup-manual.md).
- Combat cũ (2026-12-25, user đồng ý bản cờ sau chơi thử 2) cũng ở `old/`, không biên dịch: `Combat/Scripts/old/{Battle,Data}`, `Characters/Scripts/old/Data`, `UI/Scripts/old/Combat`, `Editor/old/SceneBuilders/BattleSceneBuilder`, `Tests/old/EditMode/{Combat,EditorBuild}`, scene và dữ liệu cũ kèm theo. Số cũ của từng nhân vật và màn (Thủ, Tốc độ, đợt quái…) tra trong git trước commit này.
- Ảnh không dùng đã kiểm tra bằng tham chiếu GUID/tham chiếu trong code và chuyển vào `old/` (hiện có `UI/Art/old/Title 900x300.png`).
- `Assets/__Vux/` là kho hình của user: chỉ còn hình **chưa dùng** (user chốt 2026-12-24). Hình nào bắt đầu được dùng thì chuyển sang `_Project` kèm `.meta`; nút/icon vào `Art/new/UiKit/`, **không** vào `Art/new/UI/` vì `UiArt` tự gán hình ở đó theo tên.
- Lưu ý đường dẫn: `Resources.Load` dùng tiền tố `new/` (ví dụ `Resources.Load<GameObject>("new/AccountBoxes")`); asset SO quản lý bởi builder dùng `.../Data/new/...`; `ProjectSetup` tự tạo folder cha khi ghi asset.

## Luật phụ thuộc (asmdef thực thi)

```
Core  <-  Characters  <-  Gacha, Restaurant, Combat  <-  UI, Boot
```

- `Gacha`, `Restaurant`, `Combat` **không phụ thuộc lẫn nhau**; dùng chung qua `Wallet`, `Roster`, `PlayerSave`.
- `UI` và `Boot` được tham chiếu mọi tính năng. `Editor` và `Tests` chỉ chạy trong Editor. `PlaytestKit` không tham chiếu assembly game nào; `Editor`, `Tests` và `PlayModeTests` tham chiếu nó.
- Một SO chỉ được trỏ tới SO cùng assembly hoặc ở tầng dưới.
- Logic là class C# thuần nhận phụ thuộc qua constructor. Chỉ MonoBehaviour view mới dùng `ServiceLocator`.

Lý do: [D-002](../decisions/decisions.md).
