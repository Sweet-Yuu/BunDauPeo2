# Kattery v2 phần 1 — Item + Inventory + tài nguyên server: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách thực thi, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

**Goal:** Mọi vật phẩm là Item định nghĩa bằng dữ liệu, nằm trong Inventory có trần trên server; Coin, Gem, Item, EXP người chơi, cấp nhân vật chỉ đổi qua lệnh server; bỏ Material, thuốc EXP, AFK; màn Kho đồ mở từ icon ở màn quán.

**Architecture:** Mở rộng `ServerState` (khoá `state`, v2) và `GameData` hiện có. Luật thuần (`InventoryRules`, handler mới) nằm trong `Rules` (dùng chung module Cloud Code và `LocalGameServer`). Máy chỉ giữ bản chép (`Wallet`, lớp mới `Inventory`) qua `ServerStateApplier`. Danh mục Item là ScriptableObject xuất vào `GameData.json`.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI, Unity Test Framework, Cloud Code C# module (.NET, Newtonsoft), CLI `unity`, `dotnet test`.

**Spec:** [2026-12-23-kattery-item-inventory-design](../specs/2026-12-23-kattery-item-inventory-design.md) (user duyệt spec + kế hoạch 2026-12-23: "Duyệt"). "Spec 6.2" = mục 6.2 của spec. Ảnh mô phỏng: [2026-12-23-kattery-inventory-mockup.html](../specs/2026-12-23-kattery-inventory-mockup.html) (user duyệt 2026-12-23). Số liệu, tên lệnh, mã lỗi, tên object `_PH`: lấy **đúng** spec.

## Global Constraints

- **Không deploy module server** trong kế hoạch này. Deploy `development` chỉ sau khi 👑 báo **Bước 0 (xoá save cũ) xong** và user cho phép (spec 1, 12).
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`; scene/prefab/asset sửa bằng builder/hàm Editor rồi chạy `unity`. Không đọc `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (ghi câu này vào prompt mọi subagent).
- `Rules/` không dùng `UnityEngine` (biên dịch chung trong `ServerModule`). Field công khai kiểu cơ bản để `JsonUtility` và Newtonsoft ra cùng chuỗi.
- Enum ghi dạng số: chỉ thêm ở cuối (`CommandCode`, `ItemGroup`). `CurrencyType` còn `Coin = 0`, `Gem = 1`.
- `ServerState.Version = 2`, `PlayerSave.Version = 2`, `ServerProtocol.Version = 5`, `MinProtocolVersion = 5`. Không viết migration save cũ.
- Số tạm: `IngredientCap = 50`, `CharacterLevelCap = 20`, `MaxPlayerLevel = 20`; `CoinPerTargetLevel`, `LevelUpRewardCoinPerLevel`, `ExpBase`, `ExpPerLevel` chuyển nguyên số từ `LevelConfig`; `StartingCoin` = số Coin trong `NewGameConfig._startingCurrency` hiện có; `RestaurantCoinPerMinuteCap` theo công thức spec 7.6.
- Mọi Coin/Item đổi qua server, trừ hàng chờ `ReportRestaurantCoin` (spec 7.6). Reset Save Data xoá toàn bộ, hỏi xác nhận (D-005).
- Chữ hiển thị qua Localization, đủ `vi` + `en`. Hình tạm: hình có sẵn Unity, component `Image`, tên `<Tên>_PH_<w>x<h>`.
- Folder theo tính năng + `new/`/`old/` (structure.md). Code bỏ đi vào `old/` kèm `.meta` khi bản mới chạy (Task 8).
- Test: không `[TestCase]` (L-012); test MonoBehaviour EditMode tách hàm tĩnh, `OnEnable` thật phủ bằng PlayMode (L-029, L-034); bấm bằng `UiDriver` (L-036).
- Sau mỗi task: Console không lỗi compile, không warning mới; `git status --short` chỉ có file của task.

### Lệnh dùng chung

Chạy `unity status` **thành một lệnh riêng** trước lệnh batch (L-020). Chưa chắc cờ thì `unity <lệnh> -h`, không đoán.

```bash
unity command console status                      # "compilationFailed":false trước khi tin số test
unity command test run --mode EditMode
unity command eval 'BunDauPeo.EditorTools.ServerDataExport.Export(); return "ok";' --result-only
dotnet test ServerModule/BunDauPeoServer.Tests
# Editor đóng: PlayMode
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
```

**Số gốc:** Task 1 đo và ghi vào đây: EditMode **E0**, PlayMode **P0**, dotnet **D0** (đạt/skip/đỏ). Đỏ có sẵn thì dừng, báo 🧭. Số mong đợi ghi dạng E0+k−r (r = test chuyển `old/`/xoá, ghi tên trong báo cáo).
Đo 2026-12-23 (trước Task 1): **E0 = 2122** (2114 đạt / 8 skip / 0 đỏ), **P0 = 133** (121 đạt / 12 skip / 0 đỏ), **D0 = 44** (44 đạt / 0 đỏ). Sau I-a (2026-12-23): EditMode **2202** (2194 đạt / 8 skip / 0 đỏ), dotnet **51** (0 đỏ), PlayMode chưa chạy.

## Review Focus

1. **Kho gần đầy, thưởng nhiều dòng:** thưởng 2 nguyên liệu khi chỉ còn chỗ cho một phần → vào kho đúng tới trần, phần dư gom **một** thư, đồ không tính trần vào hết. Test ở Task 2 (`Grant_PartialFit_OneMailForRemainder_KeyItemsAlwaysIn`).
2. **Gửi trùng lệnh tiền** (mất phản hồi, gửi lại cùng `RequestId`): `LevelUpCharacter`, `BuyFurniture`, `ReportRestaurantCoin`, `ClaimRewardMail` không trừ/cộng hai lần. Test ở Task 4 (`*_SameRequestId_AppliesOnce`).
3. **`ReportRestaurantCoin` dồn:** gửi Coin lớn sau thời gian dài, hoặc nhiều lần trong 1 giây → không vượt trần/phút, trần 10 phút. Test ở Task 4.
4. **Reset Save Data giữa lúc có thư và hàng chờ Coin quán cũ:** sau reset không còn thư, hàng chờ rỗng, Coin = StartingCoin, `Inventory` rỗng. Test ở Task 6 và Task 7.
5. **Id Item lạ** (server mới hơn máy; quà Dashboard gõ sai Type): máy không ném lỗi, hiện thẻ Id + icon xám ở tab Khác; server bỏ dòng quà lạ, không hỏng cả thư. Test ở Task 3 và Task 9.

## Điều hướng agent

- **Đọc:** spec mục 5–10; `Rules/new/Data/ServerState.cs`, `Rules/new/Commands/CommandRunner.cs`, `ServerHandlers.Stage.cs` (mẫu handler + payload), `Core/Scripts/new/Session/LocalGameServer.cs`, `Core/Scripts/new/Save/ServerStateApplier.cs`, `Boot/Scripts/new/Data/GameDataBuilder.cs`, `Editor/new/Data/ServerDataExport.cs`, `ServerModule/BunDauPeoServer/ServerModule.cs`; test mẫu `Tests/new/EditMode/AccountOnline/ServerStateTests.cs`, `ServerStateApplierTests.cs`, `Tests/new/EditMode/Support/ServerRig.cs`, `ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs`.
- Tra trước bằng graphify (`graphify def <Tên>`, `graphify callers <Tên>`), rồi mới đọc file đúng dòng. Số dòng có thể lệch.
- **Lesson:** `Grep "#online\|#save\|#server\|#ui\|#process" docs/lessons/lesson.md -A 4`.
- **Skill Unity:** `unity:unity-cli`; `unity:ui-ugui` cho Task 9. Docs dự án thắng khi mâu thuẫn.

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 Dữ liệu Item | `Rules/new/Data/ItemData.cs` (mới: `ItemGroup`, `ItemCount`, `ItemData`), `GameData.cs`; `Items/Scripts/new/Data/ItemDefinition.cs`, `ItemCatalog.cs` + asmdef `BunDauPeo.Items` (mới); `Items/Data/new/` (catalog + mảnh, tạo bằng `ProjectSetup`); `Boot/Scripts/new/Data/GameDataBuilder.cs`, `NewGameConfig.cs`; `Characters/.../LevelConfig.cs`; `Restaurant/.../RestaurantConfig.cs`; `Editor/new/Data/ServerDataExport.cs`, `ProjectSetup.cs`; `ServerModule/BunDauPeoServer/GameData.json`; Localization; test `Tests/new/EditMode/Items/ItemCatalogTests.cs` (mới), `EditorBuild/GameDataBuilderTests.cs` |
| 2 State v2 + `InventoryRules` | `Rules/new/Data/ServerState.cs`, `RewardMail.cs` (mới), `Rules/new/Rules/InventoryRules.cs` (mới); test `AccountOnline/ServerStateTests.cs`, `Items/InventoryRulesTests.cs` (mới) |
| 3 Sửa lệnh có sẵn | `ServerHandlers.Stage.cs`, `.Missions.cs`, `.Gifts.cs`, `.Gacha.cs`, `Rules/new/Rules/GiftRules.cs`, `PlayerLevelRules.cs` (mới), `Commands.cs`; test các file handler hiện có |
| 4 Lệnh mới | `ServerHandlers.Items.cs` (mới), `ServerHandlers.RestaurantLegacy.cs` (mới), `ServerProtocol.cs`; test `Items/ItemCommandTests.cs` (mới) |
| 5 Nối server + máy | `ServerModule/BunDauPeoServer/ServerModule.cs`, `ServerModule.Tests/ServerModuleTests.cs`, `IGameServer.cs`, `LocalGameServer.cs`, `UgsGameServer.cs` |
| 6 Bản chép máy | `PlayerSave.cs`, `ServerStateApplier.cs`, `Wallet.cs`, `CurrencyType.cs`, `Core/Scripts/new/Session/Inventory.cs` (mới), `GameSession.cs`; test `ServerStateApplierTests.cs`, `Items/InventoryTests.cs` (mới) |
| 7 Dịch vụ đổi theo server | `CharacterLevelService.cs`, `PlayerLevelService.cs`, `StageProgressService.cs`, `GiftService.cs`, `FurnitureService.cs`, `RestaurantService.cs`, `IconicDirector.cs`, `Restaurant/.../RestaurantCoinQueue.cs` (mới), `DevOverlay.cs`, `ResourceBarView.cs`, `MissionCatalog` (Locked), test các dịch vụ |
| 8 Code cũ vào `old/` | AFK, panel Kho đồ cũ, UI thuốc/Material; asmdef `*.Old` nếu 👑 đồng ý (spec 10) |
| 9 Màn Kho đồ + icon quán | `UI/Scripts/new/Inventory/*`, `Editor/new/SceneBuilders/InventoryPrefabBuilder.cs`, `RestaurantSceneBuilder.cs`/hàm vá scene, `MenuView.cs`, Localization; test `Tests/new/EditMode/Inventory/InventoryTests.cs`, PlayMode mới |
| 10 Hộp quà + kết quả trận | `UI/Scripts/new/Tasks/*` (Hộp thư), `GiftFormat.cs`, màn kết quả trận; test Tasks + PlayMode |
| 11 Docs + sơ đồ | `docs/design/game-design.md`, `screen-flow.md`, `docs/guides/asset-setup-manual.md`, `docs/project/structure.md`, `docs/diagrams/bundaupeo-architecture.html`, `bundaupeo-folder-map.html`, `graphify-out/` |
| 12 Kiểm cuối | không sửa code; báo cáo |

## Chia phiên 🔨

Đụng server, save, tiền: **Opus 5.6 high** cho phiên I-a, I-b; **review độc lập xhigh** (subagent mới, Opus 5.6) cuối phiên I-a và I-b trước khi 🧭 nhận. Mỗi phiên kết thúc với game chạy được, test xanh.

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **I-a** Luật server | 1, 2, 3, 4, 5 | Opus 5.6 high; review xhigh | có | EditMode E0+~45−r, dotnet D0+~8, 0 đỏ. Review xhigh theo Review Focus 1–3. Game **chưa** chạy được với server thật (máy chưa đổi) — chạy bằng `LocalGameServer`. |
| **I-b** Máy | 6, 7, 8 | Opus 5.6 high; review xhigh | có | EditMode E0+~60−r, PlayMode P0−r', 0 đỏ. Review xhigh theo Review Focus 4. Trước Task 8: 🧭 hỏi 👑 về asmdef `old/` (spec 10). |
| **I-c** UI | 9, 10 | Sonnet 5.5 high | có | EditMode E0+~70−r, PlayMode P0+3−r'. **Dừng playtest:** user mở Kho đồ từ icon quán, nhận thưởng khi kho đầy (nút dev `DevGrantItem`), nhận thư trong Hộp quà, lên cấp nhân vật bằng Coin. |
| **I-d** Docs + kiểm cuối | 11, 12 | Sonnet 5.5 medium | có (Task 12) | Archify + `graphify update .`; số test cuối; đo `state` (spec 6.3); báo cáo cuối kênh. |

Song song: không. Task 1–5 nối tiếp (cùng `Rules`), 6–7 cùng dịch vụ, 9–10 cùng Localization/Hộp thư.

---

### Task 1: Dữ liệu Item và `GameData` mới (spec 5)

**Files:** như bảng "Task nào chạm gì".

**Interfaces — Produces:**
- `Rules`: `enum ItemGroup { FarmIngredient = 0, RareIngredient = 1, Dish = 2, Blueprint = 3, AscensionMaterial = 4, SweepTicket = 5, Fragment = 6 }`; `[Serializable] struct ItemCount { string Id; long Count; }`; `[Serializable] class ItemData { string Id; int Group; string CharacterId; }`; `static class ItemGroups { bool CountsTowardCap(ItemGroup g); bool InInventory(ItemGroup g); }` (spec 5.1).
- `GameData` thêm: `List<ItemData> Items`, `int IngredientCap`, `LevelingData Leveling` (`MaxPlayerLevel, ExpBase, ExpPerLevel, LevelUpRewardCoinPerLevel, CharacterLevelCap, CoinPerTargetLevel`), `List<FurniturePriceData> FurniturePrices` (`Id, CoinCost`), `long RestaurantCoinPerMinuteCap`; `NewGameData` thêm `long StartingCoin`, `List<ItemCount> StartingItems`; `RewardData` = `{long Gem; long Coin; List<ItemCount> Items}`; `MissionData` thêm `long RewardCoin; List<ItemCount> RewardItems`.
- `Items`: `ItemDefinition : ScriptableObject` (`Id`, `Group`, `NameKey`, `DescKey`, `SourceKey`, `Icon`, `CharacterId`); `ItemCatalog : ScriptableObject` (`IReadOnlyList<ItemDefinition> Items`, `int IngredientCap`, `ItemDefinition Find(string id)`).
- `ProjectSetup.ItemCatalogPath = "Assets/_Project/Items/Data/new/ItemCatalog.asset"`.

- [x] **Số gốc** E0, P0, D0 (ghi vào phần Lệnh dùng chung). Ghi danh sách test sẽ bỏ ở Task 3/7/8 (AFK, Material, thuốc, panel cũ) để biết r.
- [x] **Test trước (đỏ)** `ItemCatalogTests` + `GameDataBuilderTests`:
  - `Validate_DuplicateId_Error`, `Validate_BadIdPattern_Error` (mẫu `^item_[a-z0-9_]+$`), `Validate_MissingLocalizationKey_ViOrEn_Error`.
  - `Validate_EveryBannerCharacter_HasExactlyOneFragment` (thiếu → lỗi; 2 mảnh cùng nhân vật → lỗi; mảnh trỏ nhân vật lạ → lỗi).
  - `Validate_RewardItem_NotInCatalog_Error`, `Validate_RewardItem_DishGroup_Error`, `Validate_IngredientCap_LessThan1_Error`.
  - `Build_ExportsItems_IdGroupCharacterId_NoNameOrIcon`, `Build_Leveling_CopiesLevelConfig`, `Build_FurniturePrices_FromCatalog`, `Build_StartingCoin_FromNewGameConfig`.
  - `ItemGroups_CountsTowardCap_OnlyFarmAndRare`, `ItemGroups_InInventory_AllButDish`.
- [x] **Cài** kiểu dữ liệu, SO, `GameDataBuilder.Validate/Build`, `ServerDataExport.BuildFromProject` nạp thêm `ItemCatalog`. `LevelConfig`: thêm `_characterLevelCap = 20`, bỏ `_potionPerTargetLevel`, `_levelUpRewardPotion`, `_restaurantPotionChancePercent`, `_afkCoinPerPotion`. `RestaurantConfig`: thêm `_coinPerMinuteCap` (tính theo spec 7.6, ghi công thức vào comment một dòng + báo cáo). `NewGameConfig` bỏ Material/thuốc khỏi `_startingCurrency`. *(I-a: phần **bỏ** field thuốc của `LevelConfig` và Material/thuốc của `NewGameConfig` dời sang Task 7, vì máy còn dùng; icon mảnh tạm là sprite có sẵn của Unity, `_PH_96x96` để Task 9.)*
- [x] **Dữ liệu** bằng `ProjectSetup` (hàm chạy lại được): `ItemCatalog.asset` (`IngredientCap = 50`) + 1 `ItemDefinition` mảnh cho mỗi nhân vật banner (`item_frag_<id bỏ "char_">`, icon tạm `<Id>_PH_96x96`), khoá `item.<id>.name/.desc/.source` vi+en. Catalog thử `ItemCatalog_Dev_PH.asset` (1 Item mỗi nhóm trừ `Fragment`) **không** gán vào Boot, chỉ để `DevGrantItem` dùng trong Editor (spec 5.4).
- [x] `Export Server Data` → `GameData.json` mới; `CommittedJson_*` xanh.
- [x] EditMode **E0+~13**, 0 đỏ (test cũ dùng `RewardData.Material/ExpPotion` sửa theo kiểu mới, không bỏ).

### Task 2: `ServerState` v2 và `InventoryRules` (spec 6)

**Interfaces — Consumes:** Task 1. **Produces:**
- `ServerState` v2 thêm `long Coin`, `List<ItemCount> Items`, `long PlayerExp`, `List<CharacterLevelEntry> CharacterLevels`, `List<RewardMail> RewardMails`, `long RestaurantCoinAnchorUtcTicks`; bỏ `Fragments`; `NewGame` cấp `Coin`, `Items`.
- `[Serializable] class RewardMail { string Id; string SourceKey; string SourceArg; long CreatedUtcTicks; List<ItemCount> Items; }`.
- `static class InventoryRules`:
  - `long Count(ServerState s, string id)`
  - `long IngredientsUsed(ServerState s, GameData d)`
  - `GrantResult Grant(ServerState s, GameData d, IReadOnlyList<ItemCount> items, string sourceKey, string sourceArg, ServerContext c)`; `class GrantResult { bool UnknownItem; List<ItemCount> Stored; List<ItemCount> Mailed; string MailId; }`
  - `bool TryRemove(ServerState s, string id, long n)`
  - `ClaimResult ClaimMail(ServerState s, GameData d, string mailId)`; `class ClaimResult { bool Found; List<ItemCount> Stored; bool MailEmptied; }`
  - `const long MaxCount = 1_000_000_000`.

- [x] **Test trước** `ServerStateTests` (sửa): `Clone_IsDeep_ForEveryListField` phủ `Items`, `CharacterLevels`, `RewardMails` (cả `RewardMail.Items`); `Json_Shape_MatchesNewtonsoftSample` với state v2; `NewGame_Version2_StartingCoinAndItems`.
- [x] **Test trước** `InventoryRulesTests`:
  - `Grant_UnderCap_AllStored_NoMail`
  - `Grant_PartialFit_OneMailForRemainder_KeyItemsAlwaysIn` (cap 50, đang 45, thưởng nguyên liệu A ×4 + B ×4 + mảnh ×3 → kho A4 B1, thư {B3}, mảnh 3)
  - `Grant_Full_AllIngredientsToMail`, `Grant_NonCapItemsWhenFull_Stored`
  - `Grant_UnknownId_SetsUnknownItem_ChangesNothing`
  - `Grant_ZeroOrNegativeCount_Ignored`, `Grant_ClampsAtMaxCount`
  - `TryRemove_Enough_RemovesAndDeletesZeroRow`, `TryRemove_NotEnough_FalseNoChange`
  - `ClaimMail_FitsAll_MailDeleted`, `ClaimMail_PartialFit_RemainderStays`, `ClaimMail_NothingFits_StoredEmpty_MailKept`, `ClaimMail_UnknownMail_FoundFalse`
- [x] **Cài**. Thứ tự gộp thư: theo thứ tự dòng thưởng. Mail Id = `c.NewId()`, `CreatedUtcTicks = c.NowUtc.Ticks`.
- [x] EditMode **+~17**, 0 đỏ. (Gacha/StarUp còn dùng `Fragments` thì Task 3 sửa; tạm cho biên dịch không được thì làm Task 2 và 3 liền một lượt, chạy test sau Task 3.)

### Task 3: Sửa lệnh có sẵn (spec 7.1)

**Interfaces — Consumes:** Task 2. **Produces:**
- `CommandCode` thêm ở cuối: `NotEnoughCoin, MaxLevel, InventoryFull, UnknownItem, NotEnoughItems`.
- `static class PlayerLevelRules { int LevelOf(long exp, LevelingData l); long AddExp(ServerState s, GameData d, long exp, out int levelsGained); }` (trả Coin thưởng đã cộng).
- `EnterStagePayload` thêm `int PlayerLevelsGained; long LevelUpCoin`. `StageRewardPayload` = `{bool FirstClear; long Gem; long Coin; List<ItemCount> Items; List<ItemCount> Mailed; int Stars}`. `MissionClaimPayload`/`GiftClaimPayload` thêm `long Coin; List<ItemCount> Items; List<ItemCount> Mailed` (bỏ `Material`).

- [x] **Test trước:**
  - `EnterStage_AddsStaminaCostAsExp`, `EnterStage_LevelUp_AddsCoinPerLevelTimesNewLevel`, `EnterStage_TwoLevelsAtOnce_SumsBoth`, `EnterStage_AtMaxPlayerLevel_ExpAddsNoCoin`.
  - `CompleteStage_Won_GrantsGemCoinItems_ThroughGrant`, `CompleteStage_KhoDay_PayloadHasMailed`, `CompleteStage_Lost_GrantsNothing`.
  - `ClaimMission_RewardCoinAndItems`, `ClaimAllMissions_SumsCoinAndItems`.
  - `ClaimGift_ItemIdType_Granted`, `ListGifts_UnknownType_RowSkippedOthersKept`, `ClaimGift_MaterialType_SkippedNotCrash`.
  - `GachaPull_Duplicate_GrantsFragmentItem_NotCountedTowardCap`, `StarUp_SpendsFragmentItem`, `StarUp_NotEnough_NotEnoughFragments`.
  - `ResetPlayer_ClearsCoinItemsMailsExpLevels`.
  - `Bootstrap_StoredVersion1_CreatesNewVersion2State` (spec 12).
- [x] **Cài.** `GiftRules`: Type hợp lệ = `"Gem"`, `"Coin"`, hoặc Id có trong `data.Items`; bỏ `"Material"`.
- [x] EditMode **+~18−r1** (r1 = test Material/ExpPotion của handler bị thay, ghi tên), 0 đỏ.

### Task 4: Lệnh mới (spec 7.2–7.7)

**Interfaces — Produces** (`ServerHandlers`, trả `HandlerOutcome`):
- `LevelUpCharacter(ServerState s, GameData d, string characterId)` → payload `{string CharacterId; int Level; long CoinSpent}`.
- `BuyFurniture(ServerState s, GameData d, string furnitureId)` → `{string FurnitureId; long CoinSpent}`.
- `ClaimRewardMail(ServerState s, GameData d, string mailId)`, `ClaimAllRewardMails(ServerState s, GameData d)` → `{List<ItemCount> Stored; int MailsLeft}`.
- `ReportRestaurantCoin(ServerState s, GameData d, ServerContext c, long amount)` → `{long Accepted}` — file `ServerHandlers.RestaurantLegacy.cs`, dòng đầu `// shortcut: lệnh tạm Coin quán cũ, xoá khi Quán v2 chạy (spec Item 7.6)`.
- `DevAddCoin(ServerState s, long amount)`, `DevGrantItem(ServerState s, GameData d, ServerContext c, string itemId, long count)` (môi trường dev như `DevAddGem`).
- `ServerProtocol`: hằng tên lệnh mới; `Version = 5`, `MinProtocolVersion = 5`.

- [x] **Test trước** `ItemCommandTests`:
  - `LevelUpCharacter_SpendsCoinPerTargetLevelTimesTarget`, `_NotOwned`, `_AtCap20_MaxLevel`, `_NotEnoughCoin_NoChange`.
  - `BuyFurniture_SpendsPrice`, `_UnknownId_Invalid`, `_NotEnoughCoin_NoChange`.
  - `ClaimRewardMail_*` (Ok, `InventoryFull` khi không vào được gì, `Invalid` khi không có thư); `ClaimAllRewardMails_OldestFirst_StopsWhenFull`.
  - `ReportRestaurantCoin_CapsByMinutesSinceAnchor`, `_CapsAt10Minutes`, `_TwiceInSameSecond_SecondGetsZero`, `_NonPositive_Invalid`, `_MovesAnchorToNow`.
  - `DevGrantItem_OverCap_GoesToMail`, `DevCommands_Production_DevOnly`.
  - Review Focus 2: `LevelUpCharacter_SameRequestId_AppliesOnce`, `BuyFurniture_SameRequestId_AppliesOnce`, `ReportRestaurantCoin_SameRequestId_AppliesOnce`, `ClaimRewardMail_SameRequestId_AppliesOnce` (qua `CommandRunner.Run`).
  - `ClientVersion4_Rejected_ClientTooOld`.
- [x] **Cài.**
- [x] EditMode **+~20**, 0 đỏ.

### Task 5: Nối module Cloud Code, `IGameServer`, `LocalGameServer`, `UgsGameServer`

**Interfaces — Produces:** `IGameServer` thêm `LevelUpCharacterAsync(string requestId, string characterId)`, `BuyFurnitureAsync(string requestId, string furnitureId)`, `ClaimRewardMailAsync(string requestId, string mailId)`, `ClaimAllRewardMailsAsync(string requestId)`, `ReportRestaurantCoinAsync(string requestId, long amount)`, `DevAddCoinAsync(string requestId, long amount)`, `DevGrantItemAsync(string requestId, string itemId, long count)` — đều `Task<OnlineResult<CommandResponse>>`.

- [x] **Test trước** dotnet `ServerModuleTests`: mỗi endpoint mới gọi đúng handler (dùng `FakeStore`), `GameDataSource.Data.Items` không rỗng và có mảnh, `ClientTooOld` với protocol 4; EditMode `LocalGameServerTests`: mỗi lệnh mới đi qua `CommandRunner` (lỗi mạng giả, mất phản hồi → gửi lại cùng `RequestId` một lần).
- [x] **Cài** endpoint `[CloudCodeFunction]` theo mẫu có sẵn; `UgsGameServer` gọi đúng tên hằng.
- [x] dotnet **D0+~8**, EditMode **+~7**, 0 đỏ. **Không deploy.** Báo cáo phiên I-a gửi 🧭, kèm review xhigh.

### Task 6: Bản chép trên máy, `Wallet`, `Inventory`, Reset (spec 8.1, 8.2)

**Interfaces — Produces:**
- `CurrencyType { Coin = 0, Gem = 1 }`. `Wallet.Add/TrySpend` với Coin hoặc Gem ném `ArgumentException`; `ServerStateApplier` đặt cả hai.
- `public sealed class Inventory` (Core/Session): `long Count(string id)`, `IReadOnlyList<ItemCount> All`, `IReadOnlyList<RewardMail> Mails`, `long IngredientsUsed`, `int IngredientCap`, `bool IsFull`, `event Action Changed`; ctor nhận `Func<string, ItemGroup?> groupOf` và `int ingredientCap` (lấy từ `ItemCatalog`); Id lạ → group `null`, không tính trần.
- `PlayerSave` v2 bỏ field theo spec 8.1; `ServerStateApplier.Apply` chép Coin, Items, mails, `PlayerExp`, `CharacterLevels`; `ToUploadJson` bỏ chúng.

- [x] **Test trước:** `Apply_CopiesEveryServerField` (mở rộng), `UploadJson_HasNoServerFields` (mở rộng), `Wallet_AddCoin_Throws`, `Inventory_IsFull_AtCap`, `Inventory_UnknownId_NotCounted_NoThrow`, `Inventory_Changed_FiresOnApply`, Review Focus 4: `ResetToDefaultsAsync_ClearsInventoryMailsCoinLevels`.
- [x] **Cài**, đăng ký `Inventory` vào `ServiceLocator` cạnh `Wallet` trong `GameSession`.
- [x] EditMode **+~7−r2**, 0 đỏ.

### Task 7: Dịch vụ đổi theo server (spec 7.6, 8.3)

**Interfaces — Produces:** `RestaurantCoinQueue` (Restaurant): `void Add(long coin)`, `long Pending`, `Task FlushAsync()` (gửi khi `Pending > 0` mỗi 30 giây, khi rời scene Quán và `OnApplicationPause(true)`; lỗi mạng giữ `Pending`; reset xoá `Pending`); HUD Coin hiện `Wallet.Get(Coin) + Pending`.

- [x] **Test trước:** `CharacterLevelService_LevelUp_CallsServer_NoLocalSpend`, `_Cap20`; `PlayerLevelService_LevelFromStateExp`; `StageProgressService_Payload_ItemsAndMailed`; `GiftService_ItemRewards`; `FurnitureService_Buy_AddsOnlyAfterServerOk`, `_ServerRejects_NoFurniture`; `RestaurantCoinQueue_Batches30s`, `_FlushOnLeave`, `_NetworkFail_KeepsPending`, `_Reset_ClearsPending`; `IconicDirector_NoMaterialNoPotion`; `ResourceBar_NoMaterialSlot`; `Missions_NewAfkAndFirstUpgrade_Locked`.
- [x] **Lưu ý từ review I-a (2026-12-23):** (a) server chỉ nhớ `LastRequestId` — `RestaurantCoinQueue` gửi nền phải đi qua cùng `CommandGate` và **bỏ lượt khi cổng đang bận** (mất phản hồi đang chờ Thử lại), nếu không lệnh Coin gửi lại sẽ chạy hai lần; Coin quán chưa gửi được thì gửi lại cùng `RequestId`, không gộp vào mã mới. (b) `GameData` chỉ có catalog thật, nên `DevGrantItem("item_dev_*")` trả `UnknownItem`: muốn `DevOverlay` chọn Item từ `ItemCatalog_Dev_PH` thì gộp catalog thử vào `GameData` của `LocalGameServer`/Editor (không vào bản xuất production).
- [x] **Dời từ Task 1:** bỏ `_potionPerTargetLevel`, `_levelUpRewardPotion`, `_restaurantPotionChancePercent`, `_afkCoinPerPotion` khỏi `LevelConfig`; bỏ Material/thuốc khỏi `NewGameConfig._startingCurrency`; `SmokeLoopTests` W4 còn đòi Material thưởng lần đầu (server không trả nữa), sửa theo Coin/Item.
- [x] **Cài.** Ẩn nút mở bảng 6 nâng cấp quán (hàm vá scene chạy lại được, không dựng lại scene). `DevOverlay`: thay nút Material bằng `DevAddCoin` và `DevGrantItem` (chọn Item từ `ItemCatalog_Dev_PH`).
- [x] EditMode **+~14−r3**, 0 đỏ. Game chạy được với `LocalGameServer` (Editor chế độ Local): chơi màn, lên cấp nhân vật, mua nội thất, quán cũ cộng Coin.

### Task 8: Code cũ vào `old/` (spec 10)

- [x] **User đã chốt "Tắt biên dịch"** (kênh 👑, 2026-12-23), không cần hỏi lại: mỗi `Scripts/old/` (và thư mục test `old/`) có code thì có `.asmdef` riêng `BunDauPeo.<Tính năng>.Old` với `defineConstraints: ["BDP_OLD"]`. KHÔNG thêm `BDP_OLD` vào ProjectSettings; code `new/` không tham chiếu assembly `.Old`; không sửa nội dung code cũ khi chuyển. `docs/guides/architecture.md` 2.1 và `decisions.md` do 👑 ghi, 🔨 không sửa hai file đó. Server không biết `BDP_OLD`: `ServerModule/BunDauPeoServer/BunDauPeoServer.csproj` gom `Assets\_Project\Rules\**\*.cs`, nên nếu chuyển file nào vào `Rules/old/` thì thêm `Exclude` cho đường dẫn đó và chạy lại `dotnet test` (D-025); không chuyển gì vào đó thì không sửa.
- [x] Chuyển bằng Unity (`AssetDatabase.MoveAsset` qua `unity command eval`), kèm `.meta`: `AfkService`, popup Thu AFK + builder phần AFK, test AFK; panel Kho đồ cũ nếu Task 9 không dùng lại; phần thuốc/Material trong UI. Cập nhật đường dẫn hard-code (`Resources.Load`, builder, test đọc file).
- [x] Test scene/prefab không trỏ vào `/old/` (architecture.md 2.1; dùng test có sẵn nếu `graphify query "test old path"` thấy, không thì thêm `Scenes_NoReferenceIntoOld`) xanh; EditMode **E0+~60−r**, PlayMode **P0−r'**, 0 đỏ. Báo cáo phiên I-b gửi 🧭, kèm review xhigh.

### Task 9: Màn Kho đồ + icon quán (spec 9, mockup A, B, D, E)

**Interfaces — Consumes:** `Inventory`, `ItemCatalog`.

- [x] **Test trước** EditMode: `InventoryPrefab_HasNamedPlaceholders` (đủ tên `_PH` ở spec 9.2), `InventoryView_Tabs_FilterByGroup` (Khác chứa vé + Id lạ), `InventoryView_HidesZeroCount_OrderByGroupThenCatalog`, `InventoryView_EmptyTab_ShowsEmptyText_HidesInfo`, `InventoryView_Full_CounterRed_ShowsFullLine`, `RestaurantColumn_Slot1_IsInventoryButton_NoAfkButton`, `MenuHub_NoInventoryButton`, Review Focus 5: `InventoryView_UnknownId_GreyIconIdName`.
- [x] **Cài:** viết lại `InventoryPrefabBuilder` + `InventoryPanelView` theo spec 9.2 (dùng lại `InventoryOverlay`); icon `InventoryButton_PH_110x110` + `InventoryFullDot_PH_24x24` ở `ColumnPos(1)` bằng hàm vá scene chạy lại được; bỏ `_inventoryButton` khỏi `MenuView`. Khoá `inventory.*` vi+en.
- [x] **PlayMode** `Inventory_OpenFromRestaurantIcon_ShowsItems`.
- [x] EditMode **+~8**, PlayMode **+1**, 0 đỏ. Ảnh chụp 16:9 (bỏ 4:3 theo unity-workflow.md, 🧭 đồng ý) ở `docs/superpowers/specs/kattery-inventory-impl/`. *(I-c: thực tế EditMode 2183 (+16 gồm 3 test review), PlayMode 136 (+2); icon đặt dưới nút mắt HUD vì scene đã chỉnh tay xếp nút mắt vào slot 1; khoá chữ đổi thành `inventory.tab_all`… vì bảng UI chỉ cho khoá một dấu chấm.)*

### Task 10: Hộp quà và màn kết quả trận (spec 6.3, 8.3)

- [x] **Test trước:** `Mailbox_ListsRewardMails_WithDashboardGifts`, `Mailbox_ClaimRewardMail_PartialFit_RemainderShown`, `Mailbox_ClaimAll_IncludesRewardMails`, `GiftFormat_ItemLine_IconNameCount`, `StageResult_ShowsItems_AndOverflowLine`.
- [x] **Cài:** dòng thư "Kho đầy: thưởng còn giữ" + nguồn (`mail.overflow.*`, `mail.source.*`) theo mockup C; màn kết quả hiện Item + dòng "N vật phẩm vào Hộp quà vì kho đầy".
- [x] **PlayMode** `Mailbox_ClaimOverflowMail`, `Character_LevelUpWithCoin`.
- [x] EditMode **+~5**, PlayMode **+2**, 0 đỏ. **Dừng playtest** (bảng Chia phiên). *(`Character_LevelUpWithCoin` đã phủ bởi `LevelFlowPlayTests.UpgradeCharacter_RaisesStatsAndSpendsCost`; ảnh màn kết quả trận chụp bằng test `BattleResult_ShowsItemsAndOverflowLine` với dữ liệu test, vì không màn thật nào thưởng Item: `kattery-inventory-impl/i-c-battle-result-items.png`. Chơi thử do test tự động làm theo lời user; chưa ai chơi tay.)*

### Task 11: Docs, Archify, graphify (spec 11)

- [x] `game-design.md`: Item/Inventory, trần, thư vượt trần, cấp nhân vật chỉ Coin trần 20, bỏ AFK/Material/thuốc (ghi "(user chốt 2026-12-23)" chỗ user chốt). `screen-flow.md`: Kho đồ mở từ icon quán, bỏ khỏi Menu hub. `asset-setup-manual.md`: quy trình thêm Item (spec 5.3). `structure.md`: `Items/`, code trong `old/`.
- [x] Archify `docs/diagrams/bundaupeo-architecture.html` + `bundaupeo-folder-map.html` theo spec 11, bám code thật.
- [x] `graphify update .`; `graphify def InventoryRules` và `graphify callers ReportRestaurantCoin` ra đúng file.

### Task 12: Kiểm cuối

- [x] EditMode, PlayMode, dotnet toàn bộ: ghi số cuối so với E0/P0/D0 (+k−r, liệt kê r). *(I-d 2026-12-24: EditMode **2183** (2175 đạt/8 bỏ qua/0 đỏ), PlayMode **139** (127 đạt/12 bỏ qua/0 đỏ), dotnet **51/51**. So E0 2122: +61, P0 133: +6, D0 44: +7; r = test chuyển `old/`: xem `I-b-tests.md` và báo cáo I-b.)*
- [x] Đo kích thước JSON `state` với 1 người chơi có 20 thư + 30 Item (test tạm hoặc eval); ghi số. Vượt 64 KB thì báo 🧭 (spec 6.3). *(I-d: probe tạm bằng dotnet, đã xoá. Nền 1 người chơi nhiều tiến độ (30 nhân vật, 60 màn, gacha 10 lượt) 9,4 KB; +30 Item 10,7 KB; +20 thư vượt trần 16,2 KB; +50 món nội thất đã mua 18,2 KB; +150 món 22,7 KB. Đều dưới 64 KB.)*
- [x] Grep không còn `CurrencyType.Material`, `CurrencyType.ExpPotion`, `AfkService` ngoài `old/`. *(I-d: không còn `CurrencyType.Material/ExpPotion`, `AfkService` ngoài `old/`; còn chữ trong comment `CurrencyType.cs`/`GiftRules.cs`, enum `SoundCue.AfkReport`, màu `AfkGreen` trong `RestaurantSceneBuilder`, và test `Rain_WithNeutralTiers_DoesNotChangeAfkOrIncomeEstimate` giờ so hai số 0.)*
- [x] Đo hiệu năng theo `docs/studio/performance.md` (UI mới). *(I-d: ghi ở Sổ đo `performance.md`: Kho đồ mở 1,04 ms main thread, GC 1204 B/khung.)*
- [x] Báo cáo cuối kênh (mẫu `docs/studio/brief.md`): số test, việc treo (deploy sau Bước 0; asmdef `old/`; số tạm `IngredientCap`, `CoinPerTargetLevel`).
