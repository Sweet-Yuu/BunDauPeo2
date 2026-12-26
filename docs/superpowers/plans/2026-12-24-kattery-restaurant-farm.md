# Kattery v2 phần 3 — Quán + farm: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

> **Trạng thái:** **user duyệt 2026-12-24** ("Duyệt kế hoạch"). Chưa code. 🎨 Spec Quán + farm.

**Goal:** Thay quán tự chạy + AFK bằng quán 16×16 giữa sân 48×48: xây 4 công trình, thu nguyên liệu, nấu 3 món hot mỗi ngày, bán cho khách, câu cá, làm nhiệm vụ mèo khách; server giữ mọi mốc giờ và phần thưởng.

**Architecture:** Luật là C# thuần trong `Rules/new/Cafe/`, dùng chung cho `LocalGameServer`, module Cloud Code và máy. Hàm `CafeRules.Settle` tính bù thời gian ở đầu mọi lệnh. Màn quán mới dựng cạnh màn cũ trong cùng scene, có công tắc dev; user chơi thử xong mới đổi hẳn và dời code cũ vào `old/`. Trời (ngày đêm, thời tiết) là một nguồn chung ở `Core`, suy ra từ giờ.

**Tech Stack:** Unity 6000.3.15f1, C#, URP 2D, uGUI, DOTween qua `UiTween`, Unity Test Framework, Cloud Code C# module, CLI `unity`, `dotnet test`. Không thêm package.

**Spec:** [2026-12-24-kattery-restaurant-farm-design](../specs/2026-12-24-kattery-restaurant-farm-design.md) (user duyệt 2026-12-24). "Spec 3.2" = mục 3.2 của spec. Ảnh mô phỏng: [mockup](../specs/2026-12-24-kattery-restaurant-farm-mockup.html), "khung F" = khung F trong đó. Bố cục ô: [bản bố cục](../specs/2026-12-23-kattery-restaurant-layout-mockup.html). Mọi số, tên món, tên `_PH`: lấy **đúng** spec và mockup.

## Global Constraints

- **Chỉ bắt đầu khi luồng Trận xong Task 15** và nhánh kế hoạch này đã gộp vào `user/temp`. Cần có sẵn từ Trận Task 7: server nhớ 16 `RequestId`, `CommandCode.AlreadyDone`. Chưa có thì dừng, báo 🧭.
- `Rules/`: không UnityEngine, giờ hệ thống, `System.Random` tự tạo (dùng `ServerContext.NowUtc`, `.Random`), hay duyệt `Dictionary`/`HashSet` khi thứ tự ảnh hưởng kết quả. Field công khai kiểu cơ bản để `JsonUtility` và Newtonsoft ra cùng chuỗi. Enum lưu dạng số, chỉ thêm ở cuối.
- Mọi số của spec nằm trong ScriptableObject và sửa được trong Inspector. Hằng số trong code chỉ có: quán 16×16, sân 48×48, góc quán ở ô sân (24,16), vị trí đồ cố định.
- Tên lớp mới có tiền tố `Cafe` hoặc tên riêng, không sửa lớp `Restaurant*` cũ cho tới Task 15. Màn cũ và test cũ phải chạy được tới lúc đó.
- **Không deploy** module nếu chưa có user cho phép. Deploy chỉ lên `development`.
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`; dùng builder/hàm Editor rồi chạy `unity`. Không đọc `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (ghi câu này vào prompt mọi subagent).
- Chữ qua Localization `vi` + `en`; màu `UiPalette`; thời gian `UiTuning`; chuyển động `UiTween`. Object chưa có hình thật: `<Tên>_PH_<w>x<h>`, UI dùng `Image`. Không sinh hình, âm thanh, hiệu ứng bằng code lúc chạy.
- `Update` không cấp phát bộ nhớ (L-044). Folder theo tính năng + `new/`, `old/`; code cũ theo D-025.
- Test: không `[TestCase]` (L-012); test MonoBehaviour EditMode tách hàm tĩnh (L-029, L-034); bấm bằng `UiDriver` (L-036).
- Sau mỗi task: Console không lỗi, không warning mới; `git status --short` chỉ có file của task; `graphify update .`.

### Lệnh dùng chung

Dùng đúng khối lệnh trong [kế hoạch Item](2026-12-23-kattery-item-inventory.md) mục "Lệnh dùng chung". Chạy `unity status` thành một lệnh riêng trước lệnh batch (L-020).

**Số gốc:** Task 1 đo và ghi vào đây: EditMode **E0 = 2298** (2291 xanh, 7 bỏ qua), PlayMode **P0 = 159** (145 xanh, 14 bỏ qua), dotnet **D0 = 61**, 0 đỏ (đo 2026-12-26 ở `58d77a27`). Đỏ có sẵn thì dừng, báo 🧭. r = số test chuyển vào `old/`. Số test cộng thêm trong kế hoạch là ước lượng.

## Review Focus

1. **Mạng giao trễ một lệnh cũ sau khi lệnh khác đã chạy** (thu, nấu, bán món, bán cá, giao nhiệm vụ) → không trừ hay thưởng lần hai, máy không báo lỗi. Test ở Task 4 và Task 6.
2. **Tắt game lúc 23:50 khi đang nấu, 3 ngày sau mới mở** → đúng 1 thư 70% theo giá của ngày nấu, Bếp trống, farm đầy tới trần, công trình nâng xong tính sản lượng từ lúc xong. Test ở Task 2.
3. **Người chơi đang mở game qua 0 giờ, hoặc treo máy cả buổi** → menu, quầy, lượt câu, trời tự đổi mà không cần mở lại; Coin hiển thị không tụt vô lý. Test ở Task 6 và Task 13.
4. **Đồ đặt bít hết lối, hoặc thu/đặt đồ khi khách đang đi** → khách "?" rồi đi xuyên, không đứng kẹt, không lỗi. Test ở Task 6.
5. **Inventory đầy khi thu, nâng, nhận quà** → không mất nguyên liệu, báo đúng lý do, phần dư ở lại công trình hoặc vào Hộp quà. Test ở Task 1 và Task 3.

## Điều hướng agent

- **Đọc:** spec mục 3, 5, 6; `Rules/new/Commands/{CommandRunner,Commands,ServerHandlers.Items,ServerHandlers.RestaurantLegacy}.cs`; `Rules/new/Data/{ServerState,GameData,RewardMail}.cs`; `Rules/new/Rules/{InventoryRules,MissionRules,PlayerLevelRules}.cs`; `Core/Scripts/new/Session/{CommandGate,ServerTime,StoryScript}.cs`; `Restaurant/Scripts/new/Services/RestaurantCoinQueue.cs`; `Boot/Scripts/new/{Data/GameDataBuilder,Startup/OnlineStartup}.cs`; `UI/Scripts/new/Restaurant/{RestaurantCamera,PlaceMode,PlaceController}.cs`; `Editor/new/SceneBuilders/RestaurantSceneBuilder.cs` (92 KB: chỉ đọc hàm cần, dùng `graphify outline`).
- Tra bằng graphify trước (`graphify def`, `graphify callers`), rồi mới đọc file.
- **Bản mô phỏng cân bằng:** `mo-phong-quan-3.py` trong thư mục notes chung của luồng, chỉ để so số.
- **Lesson:** `Grep "#ui\|#scene-prefab\|#unity-files\|#performance" docs/lessons/lesson.md -A 4`.
- **Skill Unity:** `unity:using-unity` để tìm skill 2D, sprite, UI. Docs dự án thắng khi mâu thuẫn.

### Task nào chạm gì

Đường dẫn tính từ `Assets/_Project/`; mới, trừ khi ghi "sửa".

| Task | Chạm |
|---|---|
| 1 Công trình | `Rules/new/Cafe/{CafeData,CafeState,CafeRules,MenuRules}.cs`; sửa `ServerState.cs`, `GameData.cs`; test `Tests/new/EditMode/Cafe/{CafeTestData,CafeBuildingTests,MenuRulesTests}.cs` |
| 2 Bếp, quầy, 0 giờ | sửa `CafeRules.cs`, `RewardMail.cs`, `InventoryRules.cs`; test `CafeKitchenTests.cs`, `CafeMidnightTests.cs` |
| 3 Câu cá, mèo khách, tầng | `Rules/new/Cafe/{FishingRules,GuestRules}.cs`; sửa `ItemData.cs`, `MissionRules.cs`, `MissionDefinition.cs`; test `FishingRulesTests.cs`, `GuestRulesTests.cs` |
| 4 Lệnh server | `Rules/new/Commands/ServerHandlers.{Cafe,Fishing,Guests}.cs`; sửa `Commands.cs`, `ServerProtocol.cs`, `ServerHandlers.Stage.cs`, `IGameServer.cs`, `LocalGameServer.cs`, `UgsGameServer.cs`, `ServerModule/BunDauPeoServer/ServerModule.cs`; test `CafeCommandTests.cs`, `ServerModule/BunDauPeoServer.Tests/CafeModuleTests.cs` |
| 5 Dữ liệu | `Restaurant/Scripts/new/Data/{BuildingDefinition,MenuDishDefinition,GuestDefinition,FishingConfig,CafeConfig,CafeSkin}.cs`; asset ở `Restaurant/Data/new/Cafe/`, `Items/Data/new/Items/`; sửa `ItemDefinition.cs`, `GameDataBuilder.cs`, `ServerDataExport.cs`, `ProjectSetup.cs`, `GameData.json`, Localization |
| 6 Phần máy thuần | `Restaurant/Scripts/new/Cafe/{CafeLayout,GuestPath,CustomerFlow,CafeService,DishSaleQueue}.cs`; `Core/Scripts/new/Save/HomeState.cs`; sửa `PlayerSave.cs`, `OnlineStartup.cs` |
| 7 Màn quán chơi được | `UI/Scripts/new/Cafe/{CafeView,CafeCamera,CafeSorting,BuildingView,BuildingPopup,KitchenPopup,TrendBoard,TrendPopup}.cs`; `Editor/new/SceneBuilders/CafeBuilder.cs`; sửa `DevOverlay.cs` |
| 8 Chế độ Xây, tầng 2 | `UI/Scripts/new/Cafe/{BuildMode,BuildBar,FloorSwitch}.cs`; sửa `CafeView.cs`, `FurnitureDefinition.cs`, `CafeBuilder.cs` |
| 9 Làm mờ, chặn lối, đè hình | `UI/Scripts/new/Cafe/{CoverFade,CustomerView}.cs`; sửa `CafeSorting.cs` |
| 10 Câu và bán cá | `Restaurant/Scripts/new/Cafe/FishingGame.cs`; `UI/Scripts/new/Cafe/{FishingScreen,FishSellPopup}.cs`; sửa ô Kho đồ (viền độ hiếm) |
| 11 Mèo khách, truyện | `UI/Scripts/new/Cafe/{GuestCatView,GuestQuestPopup}.cs`; sửa `StoryPlayerPopup.cs`, `NotifyView.cs` |
| 12 Hộp quà, nhiệm vụ, chấm đỏ | sửa `MailPage.cs`, `HubNav.cs`, asset nhiệm vụ |
| 13 Trời, đèn, mưa | `Core/Scripts/new/Sky/{SkyRules,SkyConfig,SkyClock}.cs`; `UI/Scripts/new/Cafe/SkyLight.cs`; sửa `GameBootstrap.cs`, `CafeBuilder.cs` |
| 14 Nạp ngầm cho Menu | `UI/Scripts/new/Cafe/CafeEntry.cs`; sửa `CafeView.cs`, `CafeCamera.cs` |
| 15 Đổi hẳn, code cũ | `old/` theo spec 6 |
| 16, 17 | Docs, sơ đồ; đo |

## Chia phiên 🔨

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **Q-a** Luật và server | 1, 2, 3, 4 | Opus 5.6 (`claude-opus-5-6`) high; review độc lập xhigh | có (chạy test) | EditMode E0+~93, dotnet D0+~8, 0 đỏ. Review theo Review Focus 1, 2, 5 |
| **Q-b** Chơi được một vòng | 5, 6, 7 | Opus 5.6 high | có | EditMode E0+~153, PlayMode P0+1. **DỪNG CHƠI THỬ 1:** user xây Bếp và 3 farm, thu, nấu, bán bằng nút tua giờ. Hỏi: nhịp có hợp không, bong bóng dễ bấm không, vuốt sân có mỏi không |
| **Q-c** Đủ tính năng | 8, 9, 10, 11, 12 | Opus 5.6 high; review độc lập xhigh | có | EditMode E0+~203, PlayMode P0+3. Review theo Review Focus 4 |
| **Q-d** Trời và nối Menu | 13, 14 | Opus 5.6 high | có | EditMode E0+~223, PlayMode P0+4. **DỪNG CHƠI THỬ 2:** user chơi trên **điện thoại thật** và web, gồm câu cá và ngày đêm tua nhanh |
| **Q-e** Dọn và kiểm cuối | 15, 16, 17 | Opus 5.6 medium | có | Số test cuối, số đo, báo cáo cuối kênh |

Song song: không; các task nối tiếp và chung file. Góp ý của user về **con số** thì sửa asset ngay trong phiên; góp ý đổi **luật** thì báo 🧭 để 🎨 sửa spec.

---

### Task 1: Công trình và thực đơn theo ngày (spec 3.1, 3.2, 5.1, 5.2)

**Interfaces — Produces** (namespace `BunDauPeo.Rules`):
- `GameData.Cafe : CafeData { List<BuildingData> Buildings; List<DishData> Dishes; List<FishData> Fish; List<GuestData> Guests; int SecondsPerGem, LeftoverPercent, CookSlots, CookSeconds, HotCommons, HotTrends, FishTurnsPerDay, HotFishMultiplier; int[] FishWeights; List<long> FloorCoinCosts }`.
- `BuildingData { string Id; int Kind; string ItemId; List<BuildingLevelData> Levels }`, `enum BuildingKind { Farm = 0, Kitchen = 1 }`. `BuildingLevelData { int PlayerLevel; long Coin; string BlueprintId; int BlueprintCount, Seconds, SecondsPerUnit, Capacity, Portions, CounterCap }` (`Levels[0]` = xây lần đầu).
- `DishData { string Id; bool Trend; long Price; List<ItemCount> Ingredients }`. `Price` là giá bán thật (30, 60).
- `ServerState.Cafe : CafeState { List<BuildingState> Buildings; List<CookSlot> CookSlots; List<ItemCount> Counter; long DishDay; long FishDay; int FishUsed; string FishTicket, FishItemId; List<GuestProgress> Guests; int UnlockedFloors }`.
- `BuildingState { string Id; int Level; long AnchorUtcTicks; long Stored; int JobTargetLevel; long JobEndUtcTicks }`. `Level` 0 = đang xây lần đầu; `JobTargetLevel` 0 = không có việc.
- `static class CafeRules`: `void Settle(ServerState s, GameData d, DateTime nowUtc)`; `long Ready(BuildingState b, BuildingData d, DateTime nowUtc)`; `CommandCode Build(ServerState s, GameData d, DateTime nowUtc, string id)`; `CommandCode Upgrade(…, string id, int targetLevel)`; `CommandCode SpeedUp(…, string id, long confirmedGem)`; `CommandCode Collect(…, string id, out long taken)`; `long SpeedUpGem(BuildingState b, CafeData d, DateTime nowUtc)`.
- `static class MenuRules`: `List<string> HotDishes(CafeData d, long day)` (2 thường trước, trend cuối); `string HotFish(CafeData d, long day)`.
- `CommandCode` thêm ở cuối: `NeedPlayerLevel, Busy, NoTurns`, sau `AlreadyDone` của Trận.

- [x] **Số gốc** E0, P0, D0, ghi vào mục Lệnh dùng chung.
- [x] **`CafeTestData`** (không dùng Unity): `GameData` đủ 4 công trình, 6 món, 5 cá, 1 mèo khách với **đúng số của spec 3**; hàm `State(int playerLevel, long coin)`, `At(int day, int hour, int minute)` theo giờ Việt Nam.
- [x] **Test trước (đỏ)** `CafeBuildingTests`:
  - `Build_Kitchen_Free_ReadyAfter30s`; `Build_TeaGarden_NeedsLevel2_Costs200`; `Build_Twice_Rejected`.
  - `Farm_Level1_4Hours_20Units_ThenStops`; `Farm_ProducesFromJobEnd_NotFromOpen` (xây 1 phút, mở lại sau 4 giờ 1 phút → 20).
  - `Collect_KeepsRemainderTime` (thu lúc 13 phút với 12 phút/cái → 1 cái, cái sau ra ở phút 24); `Collect_FullInventory_LeavesRestInBuilding`; `Collect_Empty_NothingToClaim`.
  - `Upgrade_NeedsLevelCoinBlueprint` (một test mỗi thiếu sót); `Upgrade_CollectsFirst`; `Upgrade_NoRoom_InventoryFull_NothingSpent`; `Upgrade_WhileUpgrading_NoProduction`; `Upgrade_TwoBuildingsAtOnce`.
  - `SpeedUp_4Hours_80Gem`; `SpeedUp_1SecondLeft_1Gem`; `SpeedUp_PriceRoseAboveConfirmed_Rejected`.
  - `Settle_Twice_SameResult`; `Settle_ClockBackwards_ChangesNothing`.
- [x] **Test trước** `MenuRulesTests`: `Hot_TwoCommonsOneTrend_30Days`; `Trend_NeverSameTwoDaysInARow_30Days`; `HotFish_ChangesDaily_NeverLegendary`; `Hot_SameForSameDay`; `Hot_WorksWithOtherCounts` (5 thường, 4 trend; 2 thường, 2 trend).
- [x] **Viết** để test xanh. Món thường: bỏ xoay vòng theo `day % số món`; trend: `T == 2 ? day % 2 : (day + day / T) % T` với T là số món trend (đã thử T = 2…6 trong 400 ngày, không trùng hai ngày liền). Con cá được giá: `day % số cá bán được`.
- [x] `ServerState.Clone()` chép sâu `Cafe`; mở rộng `Clone_IsDeep_ForEveryListField` để đi vào `Cafe`. Test `OldState_WithoutCafe_LoadsEmpty`.
- [x] EditMode **E0+~32**, 0 đỏ.

### Task 2: Bếp, quầy, 0 giờ (spec 3.2, 5.1)

**Interfaces — Produces:** `CookSlot { string DishId; int Count; long EndUtcTicks }` (danh sách luôn đủ `CookSlots` phần tử, trống = `DishId ""`). `CommandCode CafeRules.Cook(ServerState s, GameData d, DateTime nowUtc, int slot, string dishId, int count)`; `long CafeRules.Sell(ServerState s, GameData d, DateTime nowUtc, IReadOnlyList<ItemCount> sold)` trả Coin đã cộng. `RewardMail` thêm `long Coin; List<ItemCount> Dishes`. `Settle` nhận thêm `Func<string> newId` để đặt Id thư: `Settle(ServerState s, GameData d, DateTime nowUtc, Func<string> newId)`; mọi hàm ở Task 1 đổi theo.

- [x] **Test trước** `CafeKitchenTests`: `Cook_TakesIngredients_10PortionsAt30Min`; `Cook_NotHotToday_Rejected`; `Cook_OverPortionCap_Rejected`; `Cook_SlotBusy_Busy`; `Cook_WhileKitchenUpgrading_Busy`; `UpgradeKitchen_WithBatch_Busy`; `Finished_GoesToCounter`; `CounterFull_RestWaitsInSlot_MovesWhenSold`; `Sell_PaysServerPrice_30And60`; `Sell_MoreThanStock_PaysOnlyStock`; `Sell_WhileKitchenUpgrading_Works`; `Sell_UnknownDish_PaysNothing`.
- [x] **Test trước** `CafeMidnightTests`: `Leftover_Counter_70Percent` (6 Matcha latte + 10 Trà sữa → 462 Coin, `Dishes` đủ 2 dòng); `Leftover_IncludesCookingBatch`; `Leftover_AwayThreeDays_OneMail_PriceOfCookDay`; `Leftover_Empty_NoMail`; `Leftover_ClaimMail_AddsCoinOnce`; `Midnight_VietnamTime_Not_Utc` (16:59 và 17:00 UTC); `Midnight_FreesAllSlots`; `Midnight_WhileAwayAndUpgradeDone_BothApplied`.
- [x] **Viết.** Thứ tự trong `Settle`: việc xây/nâng → sang ngày → mẻ xong ra quầy. 70% tính trên tổng Coin của thư, làm tròn xuống. `SourceKey` = `mail.source.leftover`. `InventoryRules.ClaimMail` cộng `Coin` và xoá thư khi hết Item.
- [x] EditMode **E0+~54**, 0 đỏ.

### Task 3: Câu cá, mèo khách, tầng, bộ đếm nhiệm vụ (spec 3.4, 3.5, 3.6, 3.8)

**Interfaces — Produces:**
- `ItemGroup.Fish = 7`; `enum ItemRarity { Common = 0, Rare = 1, Legendary = 2 }`; `ItemData` thêm `int Rarity`. `CountsTowardCap(Fish) == false`. `FishData { string ItemId; long SellCoin }` (0 = không bán).
- `FishingRules`: `CommandCode Start(ServerState s, GameData d, ServerContext c, out string ticket, out string itemId)`; `CommandCode Finish(ServerState s, GameData d, string ticket, bool caught)`; `CommandCode SellFish(ServerState s, GameData d, DateTime nowUtc, string itemId, long count, out long coin)`.
- `GuestData { string Id; int PlayerLevel; List<QuestData> Quests; QuestData Hidden }`; `QuestData { int Kind; List<ItemCount> Needs; string StageId; long RewardGem; List<ItemCount> RewardItems }`, `enum QuestKind { Deliver = 0, Battle = 1 }`; `GuestProgress { string GuestId; int QuestsDone; bool HiddenDone }`.
- `GuestRules`: `CommandCode Deliver(ServerState s, GameData d, ServerContext c, string guestId, int questIndex)` (nhiệm vụ ẩn: `questIndex == Quests.Count`); `bool HiddenReady(ServerState s, GuestData g)`; `bool CanEnterQuestStage(ServerState s, GameData d, string stageId)`.
- `CommandCode CafeRules.UnlockFloor(ServerState s, GameData d, int floor)`.
- `MissionCounter` thêm `CookEver = 8, BuildingUpgradeEver = 9`.

- [x] **Test trước** `FishingRulesTests`: `Turns_5PerDay_ResetAtVietnamMidnight`; `Start_NeedsFishPond`; `Start_WhilePondUpgrading_Works`; `Finish_WrongTicket_Rejected`; `Finish_TwiceSameTicket_OneFish`; `Finish_NotCaught_TurnUsed_NoFish`; `Weights_65_28_7_Within2Percent` (20.000 lần, seed cố định); `Sell_Common20_Rare60_HotTimes3`; `Sell_Legendary_Rejected`; `Sell_MoreThanOwned_Rejected`; `Fish_NotCountedInIngredientCap`; `FishTicket_FromYesterday_StillFinishes`.
- [x] **Test trước** `GuestRulesTests`: `Deliver_TakesItems_GivesReward_Advances`; `Deliver_BelowLevel5_NeedPlayerLevel`; `Deliver_OldIndex_Rejected`; `Deliver_SkipAhead_Rejected`; `Deliver_RewardOverCap_GoesToMail`; `Battle_NeedsClearedStage`; `QuestStage_OpenOnlyWhenCurrent`; `Hidden_AfterFiveQuests_WithGoldFish_Once`; `Hidden_BeforeFive_Rejected`.
- [x] **Test trước:** `UnlockFloor2_10000Coin_Once`; `Mission_CookEver_CountsOnFirstCook`; `Mission_BuildingUpgradeEver_CountsWhenJobStarts`.
- [x] **Viết.** Bốc cá: chọn độ hiếm theo `FishWeights`, rồi chia đều trong nhóm; độ hiếm không có con nào thì bỏ khỏi tổng trọng số.
- [x] EditMode **E0+~78**, 0 đỏ.

### Task 4: Lệnh server (spec 5.3)

**Interfaces — Produces:** hằng trong `ServerProtocol` và hàm cùng tên trong `ServerHandlers`, `IGameServer`, `ServerModule`: `BuildBuilding(id)`, `UpgradeBuilding(id, targetLevel)`, `SpeedUpBuilding(id, confirmedGem)`, `CollectBuilding(id)`, `CookDish(slot, dishId, count)`, `SellDishes(List<ItemCount> sold)`, `FishStart()`, `FishFinish(ticket, caught)`, `SellFish(itemId, count)`, `DeliverQuest(guestId, questIndex)`, `UnlockFloor(floor)`, `DevSkipCafeTime(seconds)`. Payload: `CollectPayload { long Taken }`, `SellDishesPayload { long Coin }`, `FishStartPayload { string Ticket; string ItemId }`, `SellFishPayload { long Coin }`.

- [x] **Test trước** `CafeCommandTests`, chạy qua `CommandRunner.Run`:
  - `LateDuplicate_EveryCafeCommand_AlreadyDone`: một test đi qua cả 11 lệnh, gửi A, B, rồi A trễ → `AlreadyDone`, state không đổi so với sau B. Phần chặn chung đã test ở Trận Task 7, không lặp lại từng lệnh.
  - `LateSellDishes_AfterForegroundCommand_PaidOnce`: tổng Coin không vượt giá trị món đã nấu.
  - `SellDishes_Every15Seconds_10Minutes_LateRetryStillRemembered`: bản gửi lại trong khoảng chờ và gửi lại dài nhất của `CommandGate` vẫn còn trong 16 mã, kể cả khi bấm lệnh liên tục. Không đủ thì tăng số mã, ghi lý do.
  - `SpeedUp_AfterJobDone_Rejected`.
  - `Bootstrap_SettlesCafe`; `EnterStage_QuestStage_Locked_UnlessCurrentQuest`; `DevSkip_4Hours_FillsFarm`; `DevSkip_RejectedWhenDevOff`.
- [x] **Viết.** `EnterStage` gọi `GuestRules.CanEnterQuestStage` cho ải ngoài chương. `Bootstrap` gọi `Settle` rồi ghi state nếu có đổi. `Version` và `MinProtocolVersion` = số của Trận + 1. Giữ `ReportRestaurantCoin` tới Task 15.
- [x] `CafeModuleTests` (dotnet): mỗi nhóm lệnh một test qua module thật, thêm `Json_CafeState_RoundTrip_SameAsUnity`.
- [x] EditMode **E0+~93**, dotnet **D0+~8**, 0 đỏ. Review độc lập xhigh. Hết phiên Q-a. (2026-12-26: EditMode 2399, 2392 xanh + 7 bỏ qua; PlayMode 159 như gốc; dotnet 69; server nhớ 64 mã chứ không phải 16.)

### Task 5: Dữ liệu trong Inspector (spec 3, 5.4)

**Interfaces — Produces:** các ScriptableObject ở bảng "Task nào chạm gì". `BuildingDefinition` thêm `Vector2Int DefaultCell`, sprite từng cấp, sprite đang xây. `GuestDefinition` thêm chân dung, `StoryScript[5] Stories`, `StoryScript HiddenStory`. `FishingConfig`: cỡ vùng xanh, lực kéo, trọng lực, tốc độ đầy/cạn, tốc độ cá theo độ hiếm. `CafeConfig`: các số chung + `SellFlushSeconds 15`, `GuestArrivalSeconds 180`, `CustomerIntervalSeconds 3`, `MaxCustomers 12`, `ConfusedSeconds 1.5`, `FadeAlpha 0.4`, `MaxYardDecor 100`. `ItemDefinition` thêm `Rarity`. `CafeSkin`: sprite sàn, 2 tường, cửa sổ.

- [x] Item mới qua `ProjectSetup`: `item_fish`, `item_milk`, `item_tea`, `item_blueprint_2`, `item_blueprint_3`, `item_catch_silver`, `item_catch_perch`, `item_catch_koi`, `item_catch_puffer`, `item_catch_gold`. Hai nguyên liệu hiếm do Trận tạo: giữ Id, đổi chữ hiển thị thành Matcha hảo hạng và Trứng cá muối, `Rarity` = Rare. Ải 1-10 thêm 1 `item_blueprint_2` + 1 `item_blueprint_3` vào thưởng cố định.
- [x] Asset theo đúng bảng spec 3.1–3.5: 4 công trình, 6 món (`dish_milk_tea`, `dish_fish_soup`, `dish_tea_fish`, `dish_matcha_latte`, `dish_caviar_sushi`, `dish_matcha_cream`), 1 mèo khách `guest_01` với 5 nhiệm vụ 10 Sữa và nhiệm vụ ẩn 1 Cá vàng, 6 `StoryScript` chữ chờ user. Chạm `ProjectSetup` nhớ L-069: asset đã có thì không bị ghi đè.
- [x] `IngredientCap` 300; `StartingItems` 10 Cá, 10 Sữa, 10 Trà; xoá `ItemCatalog_Dev_PH` và `Items/Data/new/Dev/`.
- [x] Trang trí sân: 4 `FurnitureDefinition` (`yard_flower` 200, `yard_bench` 300, `yard_tree` 400, `yard_lamp` 600), field mới `_place` (Trong nhà / Ngoài sân).
- [x] **Test:** `GameDataBuilder_Cafe_MatchesSpecNumbers`; một test cho mỗi lỗi: Id trùng, món thiếu nguyên liệu, công trình thiếu cấp, ít hơn 2 món thường, không có trend, nhiệm vụ chiến đấu trỏ ải không có, mèo khách không đủ 5 nhiệm vụ; `AllCafeTexts_HaveViAndEn`; `ExportedJson_UpToDate`.
- [x] EditMode **E0+~105**, 0 đỏ.

### Task 6: Phần máy thuần (spec 3.3, 3.6, 5.2, 5.4)

**Interfaces — Produces** (namespace `BunDauPeo.Restaurant`):
- `enum CafeArea { Floor1 = 0, Floor2 = 1, Yard = 2 }`; `[Serializable] struct HomePlacement { string DefId; int Area, Col, Row, Rotation }`; `[Serializable] struct BuildingSpot { string BuildingId; int Col, Row }`; `PlayerSave.Home : HomeState { List<HomePlacement> Placed; List<BuildingSpot> Buildings }`.
- `static class CafeLayout`: `const int FloorSize = 16, YardSize = 48`; `Vector2Int FloorOrigin = (24, 16)`; `bool CanPlace(HomeState home, CafeArea area, RectInt cells, int ignoreIndex)`; `bool IsFixed(CafeArea area, Vector2Int cell)`; `bool InKeepOut(Vector2Int yardCell)`; `int InStorage(FurnitureState owned, HomeState home, string defId)`; `Vector2Int SpotOf(HomeState home, BuildingDefinition def)`.
- `static class GuestPath`: `bool TryFind(bool[] blocked, Vector2Int from, Vector2Int to, List<Vector2Int> path)`.
- `sealed class CustomerFlow(CafeConfig config, System.Random random)`: `void Tick(float dt, bool[] blocked, Func<string, bool> tryBuy, IReadOnlyList<string> onCounter)`; `IReadOnlyList<CafeCustomer> Customers`; `event Action<CafeCustomer, string> Bought`. `CafeCustomer { int Id; Vector2 Cell; CustomerState State; string DishId; int Table, Seat }`.
- `sealed class CafeService`: thuộc tính `CafeState State` (đã `Settle` tới hiện tại), `IReadOnlyList<string> HotDishes`, `long CounterOf(string dishId)`; mỗi lệnh một hàm `Task<CommandCode>`; `event Action Changed`; `void Tick()` gọi mỗi giây.
- `sealed class DishSaleQueue`: `bool TrySell(string dishId)`; `long PendingCoin`; `Task FlushAsync()`.

- [x] **Test trước** `CafeLayoutTests`: đồ cố định, chân thang ở **cả hai tầng**, ô cửa, vành 3 ô và lối khách đều cấm; `Building_4x4_InsideYard`; `Decor_CannotOverlapBuilding`; `YardDecor_Limit100`; `Storage_CountsPlacedInAllAreas`; `MissingSpot_UsesDefaultCell`; `DefaultSpot_Occupied_FindsNearest`; `OldFurniture10x10_AllBackInStorage`.
- [x] **Test trước** `GuestPathTests`: đường thẳng, đi vòng, bít kín trả `false`, đích là ô bị chặn, không cấp phát khi gọi lại với cùng `List`.
- [x] **Test trước** `CustomerFlowTests`: `BuysOnce_ThenSitsOrLeaves`; `NoSeat_LeavesAfterBuying`; `EmptyCounter_NoCoin_StillEnters`; `MaxCustomers12`; `Blocked_ConfusedThenWalksThrough`; `FurniturePlacedOnPath_Repaths`; `TwoCustomers_LastDish_OnlyOneBuys`.
- [x] **Test trước** `DishSaleQueueTests`: `Flush_Every15Seconds_OnlyWhenSold`; `Flush_BeforeOtherCommands`; `Fail_KeepsPending_SameRequest`; `AlreadyDone_DropsPending_FollowsServer`; `ServerPaysLess_DisplayFollowsServer`; `Quit_FlushesOnPause`.
- [x] **Test trước** `CafeServiceTests`: `Midnight_WhileOpen_MenuCounterTurnsChange`; `AlreadyDone_ReloadsState_NoError`; `Clock_UsesServerTime`.
- [x] **Viết.** `DishSaleQueue` theo cách giữ chỗ lệnh nền của `RestaurantCoinQueue` trong `CommandGate`. Đăng ký `CafeService` ở `OnlineStartup`. `GameSession.ResetToDefaultsAsync` xoá `Home`.
- [x] EditMode **E0+~140**, 0 đỏ.

### Task 7: Màn quán chơi được một vòng (spec 3.6, 5.4, 7; khung A, C, D, D2, E, F)

**Interfaces — Produces:** `CafeBuilder.Build()` dựng gốc `CafeWorld` và `CafeHud` trong `Restaurant.unity`, chạy lại được mà không nhân đôi (L-079). `CafeCamera`: `float MaxSize` (vừa cả quán), `Vector2 ClampToYard(Vector2 center, float size, float aspect)`. `CafeSorting.OrderOf(Vector2 footWorld)`: hàm **duy nhất** tính thứ tự đè cho mèo và đồ.

- [x] **Test trước:** `Camera_MaxSize_ShowsWholeFloor` ở 16:9; `Camera_ClampsAtYardEdge`; `Sorting_LowerRowInFront`; `Sorting_SameRow_LeftInFront`; `Popup_MissingRequirement_ButtonOff_WithReason`; `Popup_CountdownText`; `Kitchen_MaxPortions_ByIngredientsAndLevel`.
- [x] **Dựng:** sàn, tường, thang, quầy, 12 bộ bàn, cửa, thảm, lối khách đúng ô của bản bố cục; nền sân 1 sprite lặp; 4 công trình ở ô mặc định (Task 8 mới kéo được), nút xây tạm trên bảng dev; khách và mèo thu ngân dùng hình đang có.
- [x] **Dựng UI:** bong bóng thu (chạm = thu), popup farm, popup tăng tốc có hộp xác nhận, popup Bếp, bảng Hot và popup Hot. Nút quảng cáo không dựng.
- [x] `DevOverlay`: công tắc "Quán mới" (mặc định tắt), nút tua 10 phút / 1 giờ / 4 giờ / tới 0 giờ, nút tặng cấp, Coin, bản thiết kế.
- [x] PlayMode `Cafe_BuildCollectCookSell_CoinGoesUp` (tua giờ qua lệnh dev).
- [x] Chụp `Capture1080()` khung A, C, D, F, so với mockup, đưa user xem.
- [x] EditMode **E0+~153**, PlayMode **P0+1**, 0 đỏ.
- [x] **DỪNG CHƠI THỬ 1** (bảng Chia phiên). Ghi nguyên lời user vào báo cáo. Hết phiên Q-b. User 2026-12-26: "Tôi đã test thử xong. về cơ bản thì khá vừa ý" (không nhận xét riêng về nhịp, bong bóng, vuốt sân).

> **Trước khi làm Task 8–17:** đọc bảng "Đổi ở kế hoạch Quán" trong [kế hoạch Đường đi tới hết demo](2026-12-26-kattery-demo-journey.md) (cấp mở, mèo khách cấp 8, lượt câu đầu).

### Task 8: Chế độ Xây, trang trí, tầng 2 (spec 3.6; khung G, G2, J)

**Interfaces — Consumes:** `CafeLayout`, `CafeService.BuildBuilding`, `UnlockFloor`. **Produces:** `BuildMode` (C# thuần): `void Pick(string id)`, `void Select(int placedIndex)`, `bool Drag(Vector2Int cell)`, `bool Confirm()`, `void Cancel()`, `void Rotate()`, `void Store()`; `event Action Changed`.

- [x] **Test trước** `BuildModeTests`: `BuildingList_OnlyUnbuilt`; `Building_NoRotateNoStore`; `Decor_Place_CardMinusOne_ZeroHidesCard`; `Decor_Store_CardPlusOne`; `Cancel_RestoresOldCell`; `Confirm_InvalidCell_Rejected`; `Building_ConfirmAsksFirst`; `BuildFails_OnServer_SpotRemoved`; `MoveBuilding_SavedLocally_NoCommand`; `Drag_NearEdge_CameraPans`.
- [x] **Dựng** thanh Xây 3 tab, lưới ô (1 sprite lặp), vùng cấm màu đỏ, nút ✔ ✕ ↻ Thu về, thẻ "Mua thêm" mở cửa hàng nội thất đang có (thêm mục Ngoài sân).
- [x] **Tầng 2:** nút 1F/2F, hộp mở khoá 10.000 Coin, sàn 16×16 trống có thang; khách không lên. Test `Floor2_Locked_ShowsUnlockBox`.
- [x] Gỡ nút xây tạm ở bảng dev. PlayMode `BuildMode_PlaceDecor_SurvivesReload`.
- [x] EditMode **E0+~166**, PlayMode **P0+2**, 0 đỏ.

### Task 9: Đè hình, làm mờ, chặn lối (spec 3.3, 5.4; khung A, B)

- [x] **Test trước:** `Counter_SplitInto4`; `TableSet_BackChair_Table_FrontChair_Order` (mèo ghế sau nằm giữa ghế và bàn); `Fade_CoveringPiece_To40Percent`; `Fade_OwnTableAndCashierCounter_Ignored`; `Fade_FixedFurniture_Too`; `Fade_ReturnsWhenCatLeaves`.
- [x] **Viết** `CoverFade`: 10 lần mỗi giây, chỉ xét đồ có thứ tự đè cao hơn mèo và khung hình chồng nhau; đổi độ mờ mượt 0,2 giây. `CustomerView`: bong bóng món, "…", "?", biển Hết món bấm mở Bếp.
- [x] Mở rộng phép đo cho quán mới (nằm ở `CafePlayTests.Cafe_TwelveCustomers_Perf_AndShots`, `BDP_PERF=1`): 12 khách + 100 món sân, `Update` cấp phát 0 byte mỗi khung.
- [x] Chụp khung B, so với mockup. EditMode **E0+~173**, 0 đỏ.

### Task 10: Câu cá và bán cá (spec 3.4; khung D3, D4, D5)

**Interfaces — Produces:** `sealed class FishingGame(FishingConfig config, ItemRarity rarity, System.Random random)`: `void Step(float dt, bool holding)`; `float ZonePosition, FishPosition, Progress` (0–1); `FishingResult Result { Playing, Caught, Lost }`.

- [x] **Test trước** `FishingGameTests`: `Hold_ZoneRises_Release_Falls`; `FishInZone_FillsIn15Seconds`; `FishOutside_DrainsToLost`; `RarerFish_MovesFaster`; `SameSeed_SameFish_AnyFrameRate` (30 và 60 bước mỗi giây lệch dưới 1%).
- [x] **Dựng** màn câu, màn kết quả, popup bán cá. Màn câu chỉ hiện bóng cá. Thoát hoặc mất nét giữa chừng = `FishFinish(ticket, false)`. Mất mạng lúc báo kết quả thì gửi lại cùng `RequestId`.
- [x] Viền độ hiếm cho ô Kho đồ dùng chung (`UiPalette`: Thường xám, Hiếm xanh, Huyền thoại vàng). Test `ItemSlot_BorderByRarity`, `SellPopup_LegendaryShowsHint_NoButton`, `SellPopup_HotFishFirstPriceTimes3`.
- [x] EditMode **E0+~183**, 0 đỏ.

### Task 11: Mèo khách và truyện (spec 3.5; khung H, H2, H3, I)

- [x] **Test trước:** `Arrives_180sAfterOpen_WhenLevel5`; `StaysAfterSwitchingTabs`; `LevelUpTo5_WhileOpen_ArrivesAfter180sFromOpen`; `Popup_ShowsNeedsAndHave`; `HiddenMark_OnlyWhenReady`; `Story_PlaysAfterDeliver_CanReplay`; `Story_CloseAppMidway_StillUnlocked`.
- [x] **Dựng** mèo khách trong quán, dấu "!", dòng trong 🔔, popup nhiệm vụ (cả kiểu giao đồ lẫn đơn chiến đấu, nút "Xếp đội hình" mở màn Đội hình của Trận), nhiệm vụ ẩn viền vàng.
- [x] `StoryPlayerPopup` sang toàn màn hình: nền cảnh, mèo lớn, khung thoại, Tự chạy, Xem lại câu, Bỏ qua. Cốt truyện cũ đang dùng popup này vẫn chạy.
- [x] `Battle` quest: test với dữ liệu test, vì bản đầu chưa gán.
- [x] PlayMode `Guest_DeliverQuest_PlaysStory`. EditMode **E0+~194**, PlayMode **P0+3**, 0 đỏ.

### Task 12: Thư món thừa, nhiệm vụ, chấm đỏ (spec 3.8, 7; khung E2)

- [x] **Test trước:** `Mail_Leftover_ShowsDishLinesAndCoin`; `Dot_Build_WhenBuildOrUpgradePossible`; `Dot_Hot_OnNewDay_ClearsAfterOpen`; `Missions_FirstCook_FirstUpgrade_Unlocked`; `Mail_WhileOpenAtMidnight_BadgeAppears`.
- [x] **Dựng** thư món thừa trong `MailPage`; asset `new_afk` → "Nấu mẻ đầu tiên" (`CookEver`), `new_upgrade` → "Nâng công trình đầu tiên" (`BuildingUpgradeEver`), giữ Id và 50 Gem.
- [x] EditMode **E0+~203**, 0 đỏ. Review độc lập xhigh theo Review Focus 4. Hết phiên Q-c.

### Task 13: Trời, đèn, mưa (spec 3.7, 5.4; khung K)

**Interfaces — Produces** (namespace `BunDauPeo.Core`, thư mục `Core/Scripts/new/Sky/`):
- `struct SkyState { float Night; float Dusk; float Cloud; float Rain; }` (mỗi số 0–1); `enum Weather { Sunny, Cool, Rain }`.
- `static class SkyRules`: `SkyState At(DateTime utc, SkyConfig config)`; `(Weather weather, DateTime startUtc, DateTime endUtc) WeatherAt(DateTime utc, SkyConfig config)`.
- `SkyConfig` (ScriptableObject): 4 mốc giờ 5:00, 6:30, 17:00, 19:00; mưa 10–20 phút; nắng/mát 10–150 phút; trọng số nắng 5, mát 3, mưa 2; chuyển 30 giây; màu cảnh theo sáng, cam, đêm, mây.
- `sealed class SkyClock(ServerTime time, SkyConfig config)`: `SkyState Now`; `TimeSpan DevOffset` (nút dev tua trời). Đăng ký ở `GameBootstrap`, trước khi nạp Title.

- [ ] **Test trước** `SkyRulesTests`:
  - `Noon_Night0`; `Midnight_Night1`; `Dusk_18h_IsOrange`; `VietnamTime_Not_DeviceZone`.
  - `WholeDay_StepPerSecond_NeverJumps`: chạy 24 giờ, mỗi giây một lần, `Night` và `Dusk` đổi không quá 0,001; `Cloud` và `Rain` không quá 0,1.
  - `Rain_Lasts10To20Minutes_30Days`; `Rain_NeverTwiceInARow_AcrossMidnight`; `Dry_EachSpell10To150Minutes` (tính từng đợt, hai đợt nắng/mát có thể liền nhau).
  - `Weather_FadesIn30Seconds_CloudBeforeRain`; `SameTime_TwoClocks_SameSky`; `Weather_IgnoresAppRestart`.
- [ ] **Viết.** Mỗi ngày Việt Nam một bộ sinh số nguyên tự viết, seed = số ngày (không dùng `System.Random` để kết quả không đổi theo nền tảng). Chia 1.440 phút của ngày thành các đợt:
  - Mưa chỉ được chọn khi không phải đợt đầu ngày, đợt trước không mưa, và ngày còn từ 30 phút; dài 10–20 phút.
  - Nắng hoặc mát dài n = 10–150 phút. Nếu n + 10 lớn hơn phần còn lại: còn tới 150 phút thì lấy hết, còn hơn thì n = phần còn lại − 10.
  - Lúc chuyển đợt lấy trời của đợt trước, kể cả đợt cuối của hôm trước.
  - Bản thử cách chia này 20.000 ngày: đúng mọi khoảng, trung bình 3,3 đợt mưa và 50 phút mưa mỗi ngày.
- [ ] **`SkyLight`:** áp màu mỗi giây, 10 lần mỗi giây khi thời tiết đang chuyển. Ngoài sân tối nhiều, quán và công trình tối ít. `LampGlow_PH` hình thoi mềm cho quán, bản nhỏ cho công trình và đèn đường; độ sáng đèn theo `max(Night, Rain × 0,6)`, dao động ±9% chu kỳ 4 giây. Mưa phủ cả quán. Không dùng Light2D.
- [ ] Nút dev: tua trời 1 giờ, chạy trời nhanh ×600, ép mưa.
- [ ] Chụp 6 cảnh của khung K, so với mockup, đưa user xem. PlayMode `Sky_LeftOpen_ChangesWithoutReload`.
- [ ] EditMode **E0+~219**, PlayMode **P0+4**, 0 đỏ.

### Task 14: Quán nạp ngầm được cho màn Menu (spec 3.9)

**Interfaces — Produces:** `CafeEntry` ở gốc cảnh: `static CafeEntry Current`; `Task PrepareAsync(CancellationToken cancel)`; `bool Ready`; `void Enter(Vector2 cameraCenter, float cameraSize, float seconds)`; `event Action Arrived`. Spec Menu sẽ gọi các hàm này; mở quán theo đường hiện nay thì `CafeEntry` tự gọi `PrepareAsync` rồi `Enter` từ chính chỗ camera.

- [ ] **Test trước:** `Enter_FirstFrame_CameraAtGivenPose`; `Enter_EndsAtHomePose`; `Hud_HiddenUntilArrived`; `Ready_NeedsWorldAndServerState`; `Prepare_Cancelled_LeavesNoObjects`; `Enter_BeforeReady_Waits`.
- [ ] **Viết.** Dựng cảnh chia lô, mỗi khung tối đa 4 ms; hình lấy sẵn trước khi báo `Ready`.
- [ ] Nút dev "Nạp quán ngầm": từ Title nạp cộng thêm (`LoadSceneMode.Additive`) với một camera đang trượt, ghi khung hình dài nhất. Đạt khi ≤ **50 ms** trên điện thoại thật. Vượt thì ghi phần nào gây chậm và báo 🧭.
- [ ] Không dựng chuyển cảnh ở Title: đó là việc của spec Menu.
- [ ] EditMode **E0+~225**, 0 đỏ. **DỪNG CHƠI THỬ 2** (bảng Chia phiên). Hết phiên Q-d.

### Task 15: Đổi hẳn sang quán mới, code cũ vào `old/` (spec 6)

Chỉ làm khi user đồng ý bản mới ở chơi thử 2.

- [ ] Bỏ công tắc dev; `Restaurant.unity` chỉ còn quán mới. Các nơi ngoài quán đang gọi lớp cũ (`HubNav`, `NotifyView`, `ProfilePopup`, `StoryHubView`, `StoryRegularsPage`, `GuestProfilePage`, `CastPanel`, `AudioPlayer`, `FxHooks`, `SoundTriggers`, `MailPage`, `MissionsPage`) đổi sang `CafeService`/`GuestDefinition` hoặc bỏ phần AFK, chất lượng, nâng cấp, thân thiết.
- [ ] Chuyển bằng `AssetDatabase.MoveAsset` qua `unity command eval`, kèm `.meta`, theo bảng spec 6; asmdef `.Old` + `BDP_OLD` (D-025). `Rules/old/` có file thì thêm `Exclude` trong `BunDauPeoServer.csproj`.
- [ ] Gỡ `ReportRestaurantCoin`, `RestaurantCoinPerMinuteCap`, `RestaurantCoinAnchorUtcTicks` và tham số `coins` của `ResetToDefaultsAsync`. Nội thất chức năng ra khỏi `FurnitureCatalog`.
- [ ] **Test:** scene và prefab không trỏ vào `/old/`; `ResetSave_ClearsCafeAndHome`; `graphify callers RestaurantService` không còn nơi gọi ngoài `old/`.
- [ ] EditMode **E0+~227−r**, PlayMode **P0+4−r'**, dotnet không giảm, 0 đỏ.

### Task 16: Tài liệu, Archify, graphify (spec 8)

- [ ] `design/game-design.md`, luồng màn, `project/structure.md`, hướng dẫn thêm asset (thêm món, cá, mèo khách, bộ nền, viết truyện). Ghi "(user chốt 2026-12-24)" ở điều user chốt.
- [ ] Archify `bundaupeo-architecture.html`: luồng thu → nấu → bán với `Settle`, `DishSaleQueue`; `SkyClock` dùng chung. `bundaupeo-folder-map.html`: `Rules/new/Cafe/`, `Core/Scripts/new/Sky/`, `UI/Scripts/new/Cafe/`, phần mới trong `old/`.
- [ ] `graphify update .`; `graphify def CafeRules`, `graphify callers SkyClock` ra đúng file.

### Task 17: Kiểm cuối và đo thật

- [ ] Toàn bộ EditMode, PlayMode, dotnet: ghi số cuối, liệt kê r.
- [ ] **Điện thoại thật và web:** sân 100 món, 12 khách, đêm mưa. Đạt theo `docs/studio/performance.md` và không chậm hơn quán cũ (đo quán cũ trước Task 15). Vượt thì **dừng và báo user**.
- [ ] **Cỡ state:** đo lại khi người chơi để nhiều thư món thừa không nhận (🧭 chốt ở Q-b: không gộp thư).
- [ ] **Treo máy 30 phút** trên điện thoại qua lúc hoàng hôn: trời đổi dần, bộ nhớ không tăng liên tục.
- [ ] **Server thật (cần user cho phép deploy `development`):** đo thời gian đáp của `CollectBuilding`, `CookDish`, `SellDishes` 20 lần, và số lượt gọi trong 10 phút mở quán. Chưa được phép deploy thì ghi là việc treo.
- [ ] Báo cáo cuối kênh (mẫu `docs/studio/brief.md`): số test, số đo, lời user ở hai lần chơi thử, việc treo.

## Phủ spec

| Spec | Task |
|---|---|
| 3.1 công trình | 1, 4, 5, 7 |
| 3.2 món, Bếp, quầy, 0 giờ | 1, 2, 7, 12 |
| 3.3 khách, đè hình, làm mờ | 6, 9 |
| 3.4 câu cá, bán cá | 3, 10 |
| 3.5 mèo khách, truyện | 3, 11 |
| 3.6 đặt đồ, tầng, camera, bộ nền | 5, 6, 7, 8 |
| 3.7 trời, đèn, mưa | 13 |
| 3.8 nhiệm vụ, quà đầu game | 3, 5, 12 |
| 3.9 nối với Menu | 13, 14 |
| 5.3 lệnh | 4, 6 |
| 5.5 tốc độ | 9, 14, 17 |
| 6 code cũ | 15 |
| 8 tài liệu | 16 |

**Việc theo sau, không nằm trong kế hoạch:** truyện tải xuống rồi tự xoá sau 3 ngày; chuyển cảnh Menu → quán (spec Menu).
