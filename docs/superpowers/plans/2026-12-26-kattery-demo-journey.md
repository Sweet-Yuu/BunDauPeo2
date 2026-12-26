# Kattery v2: Đường đi tới hết demo và hướng dẫn chơi: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

> **Trạng thái:** spec và ảnh mô phỏng user duyệt 2026-12-26. Kế hoạch **user duyệt 2026-12-26** ("Duyệt kế hoạch"). Chưa code.

**Goal:** Người mới đi từ intro, qua hướng dẫn, tới màn 3-10 và 5 màn Khó, mỗi cấp đầu game mở một thứ, đủ chơi khoảng một tháng.

**Architecture:** Mọi luật mới (EXP, lọ, thăng cấp, thưởng ngẫu nhiên, mở khoá, Tự xếp) là C# thuần trong `Rules/new/`, dùng chung cho server và máy. Hướng dẫn là các asset `TutorialDefinition` do một `TutorialRunner` thuần điều khiển, một prefab `TutorialOverlay` sống qua mọi scene vẽ ra. Server giữ danh sách bài đã xong và tự kiểm mở khoá.

**Tech Stack:** Unity 6000.3.15f1, C#, URP 2D, uGUI, DOTween qua `UiTween`, Unity Test Framework, Cloud Code C# module, CLI `unity`, `dotnet`. Không thêm package.

**Spec:** [2026-12-26-kattery-demo-journey-design](../specs/2026-12-26-kattery-demo-journey-design.md) ("spec 4.2" = mục 4.2 ở đó). [Ảnh mô phỏng bản 3](../specs/2026-12-26-kattery-demo-journey-mockup.html) ("khung D" = khung D ở đó). [Kịch bản mở đầu](../specs/2026-12-26-kattery-intro-script.md) (P1–P8). [Sơ đồ](../../diagrams/kattery-demo-journey.html).

## Global Constraints

- **H-a bắt đầu khi** nhánh tài liệu này đã gộp vào `user/temp` và phiên Quán Q-b đã gộp. Mỗi lúc chỉ một phiên giữ khoá Unity.
- `Rules/`: không UnityEngine, giờ hệ thống, `System.Random` tự tạo (dùng `ServerContext`), hay duyệt `Dictionary`/`HashSet` khi thứ tự ảnh hưởng kết quả. Enum lưu dạng số, chỉ thêm ở cuối.
- Mọi số của spec nằm trong ScriptableObject, sửa được trong Inspector. Test dùng đúng số trong spec.
- Tính năng **không có** trong danh sách mở khoá thì coi là đang mở. Nhờ vậy dữ liệu test cũ không phải sửa.
- **Không deploy** khi chưa có user cho phép. Deploy chỉ lên `development`.
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`; dùng builder/hàm Editor rồi chạy `unity`. Không đọc `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (ghi câu này vào prompt mọi subagent).
- Chữ qua Localization `vi` + `en`; màu `UiPalette`; thời gian `UiTuning`; chuyển động `UiTween`. Hình tạm: `<Tên>_PH_<w>x<h>`, UI dùng `Image`, không sinh bằng code lúc chạy.
- **Bản web không có luồng nền** (`webGLThreadsSupport: 0`): không dùng `Task.Run` cho việc nặng.
- **Cốt truyện là của user.** P1–P8 chép đúng [kịch bản](../specs/2026-12-26-kattery-intro-script.md), kể cả chữ tạm; bản tiếng Anh dịch sát. Lời ngắn của các bài khác lấy từ spec 6.2, chưa có thì viết một câu chỉ việc. Truyện riêng của từng màn để trống, không tự viết.
- **Tên người chơi không xuất hiện trong truyện** (user): lời thoại và tên mèo luôn là "Cát" (en "Sandy").
- Test: không `[TestCase]` (L-012); test MonoBehaviour EditMode tách hàm tĩnh (L-029, L-034); bấm bằng `UiDriver` (L-036). `Update` không cấp phát bộ nhớ (L-044).
- Sau mỗi task: Console không lỗi, không warning mới; `git status --short` chỉ có file của task; `graphify update .`.

**Lệnh dùng chung:** đúng khối lệnh trong [kế hoạch Item](2026-12-23-kattery-item-inventory.md), mục "Lệnh dùng chung". Chạy `unity status` thành một lệnh riêng trước lệnh batch (L-020). Đánh dấu "chạy test" ở dưới nghĩa là: chạy test của task, rồi cả EditMode, 0 đỏ.

**Số gốc:** mỗi phiên đo EditMode, PlayMode, dotnet trước khi sửa và ghi vào bảng Chia phiên. Đỏ có sẵn thì dừng, báo 🧭.

## Review Focus

1. **Tắt game hoặc mất mạng giữa một bước cho quà** (lượt gacha đầu, trận 1-1, mẻ nấu đầu) → mở lại chạy lại bài đó, không nhận hai lần, không mất quà, không kẹt. Test ở Task 3 và Task 11.
2. **Thua 1-2 nhưng vẫn lên cấp 3** → bài gacha chờ tới khi thắng 1-2, người chơi vẫn bấm được Màn chơi để đánh lại. Test ở Task 9.
3. **Nút cần chỉ bị che, chưa hiện, hoặc đổi cỡ màn hình giữa bước** → chỗ sáng đi theo nút; quá 5 giây không thấy thì bỏ bước. Test ở Task 9 và Task 10.
4. **Bỏ nhiều lọ một lúc sát trần cấp**, hoặc thiếu Coin giữa chừng → không trừ thừa lọ, không vượt trần, số Coin trên nút đúng bằng số bị trừ. Test ở Task 1 và Task 8.
5. **Tài khoản thử cũ** (5 mèo, đã qua nhiều màn, có mèo Vua cũ) → vào game bình thường, không bị bắt xem intro, vẫn đánh được với Vua cũ. Test ở Task 3 và Task 9.

## Điều hướng agent

- Tra bằng graphify trước (`graphify def`, `graphify callers`), rồi mới đọc file. `ProjectSetup.cs` và `ChessDataSetup.cs` rất dài: chỉ đọc hàm cần.
- **Lesson:** `Grep "#ui\|#scene-prefab\|#unity-files\|#performance" docs/lessons/lesson.md -A 4`.
- **Bot cân bằng cũ** (chỉ để tham khảo cách đo): số đo nằm ở spec 4.2.

### Task nào chạm gì

Đường dẫn tính từ `Assets/_Project/`; mới, trừ khi ghi "sửa".

| Task | Chạm |
|---|---|
| 1 EXP, lọ, thăng cấp | `Rules/new/Rules/CharacterLevelRules.cs`; sửa `Rules/new/Data/{GameData,ItemData,CharacterLevelEntry}.cs`, `Rules/new/Rules/PlayerLevelRules.cs`, `Rules/new/Commands/ServerHandlers.{Items,Stage,Cafe}.cs` |
| 2 Thưởng, thứ tự màn, mở khoá | `Rules/new/Rules/FeatureRules.cs`; sửa `GameData.cs`, `ServerHandlers.{Stage,Gacha,FreePull,Items,Cafe,Fishing}.cs`, `Rules/new/Cafe/{CafeRules,FishingRules,CafeData}.cs` |
| 3 Lệnh hướng dẫn, nối server | `Rules/new/Commands/ServerHandlers.Tutorial.cs`; sửa `ServerState.cs`, `ServerProtocol.cs`, `IGameServer.cs`, `LocalGameServer.cs`, `UgsGameServer.cs`, `ServerModule/BunDauPeoServer/ServerModule.cs` |
| 4 Dữ liệu và hai nhân vật | `Core/Scripts/new/Data/FeatureUnlockConfig.cs`; `Editor/new/Data/DemoDataSetup.cs`; sửa `LevelConfig.cs`, `StageDefinition.cs`, `CharacterDefinition.cs`, `ItemDefinition.cs`, `GameDataBuilder.cs`, `NewGameConfig.cs`, asset, `GameData.json`, Localization |
| 5 Nút tối | `Core/Scripts/new/Session/FeatureGate.cs`; `UI/Scripts/new/Shared/GateButton.cs`; sửa `HubNav.cs`, `NavBarBuilder.cs`, `ModeSelectView.cs`, builder liên quan; docs ở spec 8.3 |
| 6 Tự xếp | `Rules/new/Chess/FormationAdvisor.cs`; sửa `FormationPage.cs`, `FormationPrefabBuilder.cs` |
| 7 35 màn, cân địch | `Tools/ChessBalance/{ChessBalance.csproj,Program.cs}` (gốc repo); sửa `DemoDataSetup.cs`, asset màn và chương, `ModeSelectView.cs`, `StageMapView.cs` |
| 8 Màn Nâng cấp | `UI/Scripts/new/Characters/{PotionPicker,AscendPopup}.cs`; sửa `CharactersView.cs`, `CharacterLevelService.cs`, `CharactersSceneBuilder.cs` |
| 9 Bộ chạy hướng dẫn | `Core/Scripts/new/Tutorial/{TutorialDefinition,TutorialCatalog,TutorialRunner,TutorialEvents}.cs` |
| 10 Lớp phủ | `UI/Scripts/new/Tutorial/{TutorialOverlay,TutorialTarget,TutorialHost,NameBox}.cs`; `Editor/new/SceneBuilders/TutorialPrefabBuilder.cs`; sửa `StoryPlayerPopup.cs` |
| 11 Intro, 1-1, bài 1–3 | `Rules/new/Chess/BattleHint.cs`; `Editor/new/Data/TutorialDataSetup.cs`; `Combat/Data/new/Stories/`; sửa `ChessBattleView.cs`, `GameSession.cs`, `MissionService.cs`, `PlayerSave.cs` |
| 12 Bài 4–6 | sửa `TutorialDataSetup.cs`, `GachaService.cs`, `CafeView.cs`, `KitchenPopup.cs` |
| 13 Bài 7–12 | sửa `TutorialDataSetup.cs`, các màn có nút được chỉ |
| 14 Truyện trước trận, xem lại, mục tiêu | `Core/Scripts/new/Session/NextGoalRule.cs`; `UI/Scripts/new/Tutorial/TutorialReplayPage.cs`; sửa `StoryUnlockPresenter.cs`, `StageInfoPopup.cs`, `StoryBattlePage.cs`, `MenuView.cs`, `CafeView.cs` |
| 15, 16 | Tài liệu, sơ đồ; kiểm cuối và đo |

## Chia phiên 🔨

| Thứ tự | Phiên | Task | Model/effort | Điểm dừng kiểm |
|---|---|---|---|---|
| 1 | **H-a** Luật, server, dữ liệu | 1–5 | Opus 5.6 (`claude-opus-5-6`) high; review độc lập xhigh | Test xanh. Review theo Review Focus 1, 4, 5 |
| 2 | Q-c, Q-d (kế hoạch Quán) | Quán 8–14 | như kế hoạch Quán | Dừng chơi thử 2 của Quán |
| 3 | **H-b** Màn quest và nâng mèo | 6–8 | Opus 5.6 high | Bảng bot đạt spec 4.2. **DỪNG CHƠI THỬ A:** user đánh chương 1 bằng tài khoản Reset. Hỏi: độ khó tăng có vừa không, Tự xếp có ích không, màn Nâng cấp có dễ hiểu không |
| 4 | Q-e (kế hoạch Quán) | Quán 15–17 | như kế hoạch Quán | |
| 5 | **H-c** Bộ hướng dẫn và mở đầu | 9–12 | Opus 5.6 high; review độc lập xhigh | **DỪNG CHƠI THỬ B:** user chơi từ intro tới hết bài 6 trên web và điện thoại. Hỏi: chỗ nào khó hiểu, chỗ nào dài, muốn đổi lời nào. Review theo Review Focus 1, 2, 3 |
| 6 | **H-d** Các bài sau và kiểm cuối | 13–16 | Opus 5.6 medium | Số đo, báo cáo cuối kênh |

Số gốc H-a (đo 2026-12-26 trên `c4f11f7e`, trước khi sửa): EditMode 2468/2475, PlayMode 146/161, dotnet 69/69, 0 đỏ.

Song song: không; các phiên chung file. Tất cả cần khoá Unity. Góp ý về **con số** hoặc **lời thoại** thì sửa asset ngay trong phiên; góp ý đổi **luật** thì báo 🧭 để 🎨 sửa spec.

### Đổi ở kế hoạch Quán (Q-c, Q-d, Q-e làm theo bảng này)

| Task Quán | Đổi |
|---|---|
| 8 | Tab Trang trí (`decor`, cấp 11) và nút 1F/2F (`floor2`, cấp 12) đi qua `FeatureGate`; thẻ chưa mở thì tối, ghi cấp. Cấp mở công trình đã có trong dữ liệu từ Task 4 |
| 10 | Nút Câu qua `FeatureGate` (`fishing`, cấp 9). Lượt câu đầu tiên trong đời không trừ lượt: server đã làm ở Task 2, máy chỉ hiện số server trả |
| 11 | Khách mở cấp **8**; đổi tên test `Arrives_180sAfterOpen_WhenLevel5` → `…WhenLevel8`, `LevelUpTo5_…` → `LevelUpTo8_…`. Thêm test `FirstGuestEver_ArrivesAtOnce` |
| 12 | Chấm đỏ của tính năng vừa mở lấy từ `FeatureGate.IsNew` |
| 16 | Không vẽ lại sơ đồ hành trình; Task 15 ở đây lo |
| 17 | Đo thêm thời gian Tự xếp trên điện thoại (Task 6 đã có nút) |

---

## Phiên H-a

### Task 1: EXP người chơi, lọ EXP, thăng cấp (spec 3.2, 5.2, 5.3, 7.1)

**Interfaces — Produces** (namespace `BunDauPeo.Rules`):
- `LevelingData`: bỏ `ExpBase`, `ExpPerLevel`, `CharacterLevelCap`, `CoinPerTargetLevel`; thêm `List<long> ExpToNext` (phần tử 0 là cấp 1→2), `List<LevelRewardData> LevelRewards`, `List<int> CharacterLevelCaps`, `int ExpPerTargetLevel`, `int CoinPerExp`, `List<AscensionData> Ascensions`. `MaxPlayerLevel` giữ, phải bằng `ExpToNext.Count + 1`.
- `LevelRewardData { int UpToLevel; string ItemId; int Count }`, `AscensionData { string ItemId; int Count; long Coin }`.
- `CharacterLevelEntry` thêm `long Exp` (EXP dư trên thanh), `int Ascension`. `ItemData` thêm `int ExpValue`. `ItemGroup.ExpPotion = 8`.
- `PlayerLevelRules.AddExp(ServerState s, GameData d, ServerContext ctx, long exp, out int levelsGained, List<ItemCount> granted)`: cộng Coin như cũ và lọ theo `LevelRewards` qua `InventoryRules.Grant`.
- `static class CharacterLevelRules`:
  - `long ExpToNext(LevelingData l, int level)` = `ExpPerTargetLevel × (level + 1)`; `int Cap(LevelingData l, int ascension)`.
  - `PotionPlan Plan(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> potions)`, `PotionPlan { CommandCode Code; int Level; long Exp; long ExpUsed; long Coin }`. Không đổi state; server và máy cùng gọi.
  - `List<ItemCount> PickOneLevel(GameData d, CharacterLevelEntry e, IReadOnlyList<ItemCount> owned, long coin)`, `List<ItemCount> PickMax(…cùng tham số…)`.
- `ServerHandlers.LevelUpCharacter(ServerState s, GameData data, string characterId, List<ItemCount> potions)`; `ServerHandlers.AscendCharacter(ServerState s, GameData data, string characterId)`.

**Luật:** Coin = `CoinPerExp × ExpUsed`, `ExpUsed` là EXP thật sự vào thanh (phần tràn khi chạm trần không tính tiền). Mã lỗi: id lạ, số âm, vật phẩm không phải lọ, hoặc bớt **một** lọ bất kỳ đã bỏ mà vẫn tới trần → `Invalid`; thiếu lọ → `NotEnoughItems`; thiếu Coin → `NotEnoughCoin`; đang ở trần → `MaxLevel`. Thăng cấp khi chưa ở trần → `Locked`; không còn bậc → `MaxLevel`.

- [x] **Test trước (đỏ)** `Tests/new/EditMode/Characters/CharacterLevelRulesTests.cs`:
  - `Player_ExpTable_Total7970_Level30`; `Player_Level2_After10_Level3_After20_Level4_After30_Level5_After70`; `Player_AtMax_ExpStops_NoOverflow`.
  - `LevelRewards_2To10_OneMedium_11To20_TwoMedium_21To30_OneLarge`; `AddExp_ThreeLevelsAtOnce_GrantsAll`.
  - `Level1To2_40Exp_2SmallPotions_120Coin`; `OneLarge_ManyLevels_KeepsRemainder` (1 lọ Lớn từ cấp 1: 40+60+80+100+120 = 400 → cấp 6, dư 100, 1.500 Coin).
  - `AtCap20_Rejected`; `OverflowAtCap_NotCharged`; `RedundantPotion_Invalid`; `MissingPotion_NothingSpent`; `MissingCoin_NothingSpent`.
  - `PickOneLevel_UsesSmallFirst`; `PickMax_StopsAtCoin`; `PickMax_StopsAtCap_NoRedundant`; `Pick_NothingAffordable_Empty`.
  - `Ascend_20To30_One01_2000Coin`; `Ascend_30To40_One02_5000Coin`; `Ascend_BelowCap_Locked`; `Ascend_At40_MaxLevel`; `OldEntry_NoExpNoAscension_Loads`.
- [x] **Viết** cho xanh. Sửa mọi nơi gọi `AddExp`, `ExpBase`, `CharacterLevelCap`, `CoinPerTargetLevel` (gồm `DevAddPlayerLevels` và các file test dùng `LevelingData`).
- [x] `ServerState.Clone()` chép field mới của `CharacterLevels`; mở rộng `Clone_IsDeep_ForEveryListField`.
- [x] Chạy test: 0 đỏ.

### Task 2: Thưởng ngẫu nhiên, thứ tự màn, mở khoá (spec 3.3, 4.1, 4.3, 6.2)

**Interfaces — Produces:**
- `RandomReward { string Id; int ChancePercent, Min, Max }`; `RewardData.Random : List<RandomReward>`. `StageRewardPayload.Lucky : RewardData` (phần vừa tung được).
- `StageData.UnlockStageId` (rỗng = màn liền trước trong danh sách, như hiện nay).
- `FeatureUnlockData { string Id; int PlayerLevel; string StageId }`; `GameData.Features : List<FeatureUnlockData>`.
- `static class FeatureRules`: các hằng `Characters, Inventory, Story, Gacha, Formation, AutoArrange, Build, Hot, Missions, Shop, Fishing, Trend, Decor, Floor2, Ascend, Hard` (chuỗi chữ thường, `auto_arrange`, `floor2`); `bool IsOpen(GameData d, string id, int playerLevel, ICollection<string> cleared)`; `bool IsOpen(GameData d, ServerState s, string id)`.
- `CafeData.FirstCookSeconds` (10); `BuildingData.FirstBuildGift` (10); `CafeState.FishedEver`.

**Server từ chối `Locked` khi chưa mở:** `GachaPull`, `GachaFreePull` (`Gacha`); nấu món trend (`Trend`); `BuyFurniture` (`Decor`); `UnlockFloor` (`Floor2`); câu cá (`Fishing`); `AscendCharacter` (`Ascend`). Công trình và mèo khách đã tự kiểm bằng dữ liệu riêng.

- [x] **Test trước** `Tests/new/EditMode/Combat/StageRewardTests.cs`: `Ticket_30Percent_1To2_FixedSeed` (10.000 lần: 28–32% có vé, chỉ ra 1 hoặc 2); `Sweep_NeverRollsRandom`; `SameRequestId_SameLucky_NotGrantedTwice`; `Lucky_InventoryFull_GoesToMail`; `HardFirst_NeedsStage210_NotStage310`; `Stage31_NeedsStage210`.
- [x] **Test trước** `Tests/new/EditMode/Core/FeatureRulesTests.cs`: `Unknown_IsOpen`; `ByLevel`; `ByStage`; `BothConditions_NeedBoth`; và một test từ chối cho mỗi dòng server ở trên.
- [x] **Test trước** trong `Tests/new/EditMode/Cafe/`: `FirstCookEver_10s_SecondCook_1800s`; `FirstBuild_Farm_Gives10_UpgradeGivesNone`; `FirstBuild_InventoryFull_RestToMail`; `FirstFishingEver_NoTurnUsed_SecondUsesTurn`.
- [x] **Viết** cho xanh. Tung thưởng dùng `ctx.Random`, sau khi đã xác nhận trận thắng. Quà xây công trình trao lúc gọi `Build`.
- [x] Chạy test: 0 đỏ.

### Task 3: Lệnh hướng dẫn và nối server (spec 5.1, 7.1, 8.4)

**Interfaces — Produces:**
- `ServerState.TutorialsDone : List<string>`; `GameData.TutorialIds : List<string>`; `NewGameData.FirstPullCharacterId`, `NewGameData.FirstPullBannerId`; `CharacterData.StoryOnly : bool` (không vào banner, chưa nâng sao).
- `ServerHandlers.TutorialPull(ServerState s, GameData data, ServerContext ctx)` → `GachaPullPayload`; `ServerHandlers.FinishTutorial(ServerState s, GameData data, string id)`. Hằng `FirstPullMark = "first_pull"` ghi vào `TutorialsDone`.
- `IGameServer`: `LevelUpCharacterAsync(string requestId, string characterId, List<ItemCount> potions)`, `AscendCharacterAsync(string requestId, string characterId)`, `TutorialPullAsync(string requestId)`, `FinishTutorialAsync(string requestId, string id)`.
- `ServerProtocol.Version = 8`, `MinProtocolVersion = 8`.

- [x] **Test trước** `Tests/new/EditMode/Gacha/TutorialPullTests.cs`: `Gives_MamTom_NoGem_PityUnchanged`; `CountsForFirstPullMission`; `SecondCall_Rejected_AlreadyClaimed`; `SameRequestId_SameResult_OneCharacter`; `BeforeGachaOpen_Locked`; `AlreadyOwned_GivesFragments`.
- [x] **Test trước** `Tests/new/EditMode/Core/FinishTutorialTests.cs`: `Adds_Once`; `UnknownId_Invalid`; `StoryOnly_StarUp_Rejected_Locked`; `Reset_ClearsTutorials`; `Bootstrap_OldAccount_KeepsFiveCats_GetsTwoNew`.
- [x] **Viết** handler, `LocalGameServer`, `UgsGameServer`, `ServerModule`. Module thêm test trong `ServerModule/BunDauPeoServer.Tests/`: `TutorialPull_Twice_OneCharacter`, `LevelUp_LockedAscend_Rejected`, `OldProtocol7_ClientTooOld`.
- [x] `dotnet test ServerModule/BunDauPeoServer.sln` và chạy test: 0 đỏ.

### Task 4: Dữ liệu và hai nhân vật truyện (spec 3.1–3.3, 5.1–5.3, 8.1, 8.2)

**Interfaces — Produces:** `FeatureUnlockConfig : ScriptableObject` (danh sách `Id`, `PlayerLevel`, `StageDefinition Stage`) tại `Core/Data/new/`. `DemoDataSetup.Apply()` là hàm Editor chạy một lần (`-executeMethod BunDauPeo.EditorTools.DemoDataSetup.Apply`), chạy lại lần hai không đổi gì. Chưa đụng dữ liệu màn (Task 7).

- [x] **Test trước** `Tests/new/EditMode/EditorBuild/DemoDataTests.cs`, đọc asset thật:
  - `PlayerExp_MatchesSpec`; `Potions_20_100_500`; `Ascension_Costs`; `Buildings_UnlockLevels` (Bếp 4/14/22, Ao cá 5/15/24, Trại sữa 6/16/26, Vườn trà 7/17/28); `Kitchen_FirstBuild_3s`; `Guest_Level8`.
  - `Features_MatchSpec`: cấp 2 `characters, inventory, story`; 3 `gacha, formation, auto_arrange`; 4 `build, hot, missions, shop`; 9 `fishing`; 10 `trend`; 11 `decor`; 12 `floor2`; `ascend` cần `st_1_10`; `hard` cần `st_2_10`.
  - `Starters_CatAndHeroine_Only`; `Cat_KingClass_70_18_10`; `Cat_RarityR_OneStar`; `Cat_NoFragmentItem_ValidatePasses`; `Heroine_KnightClass_118_33_25`; `StoryOnly_NotInBanner`; `OldKing_NotInBanner_AssetStillExists`; `Banner_FiveCharacters`; `NewGame_10Fish10Milk10Tea_1500Gem_500Coin`; `FirstPull_IsMamTom`.
- [x] **Viết** `DemoDataSetup.Apply()`: tạo `char_cat`, `char_heroine` (class, chiêu theo bảng spec 5.1; cả hai bậc R, 1 sao, không tạo vật phẩm mảnh vì chưa nâng sao; hình tạm dùng lại hình của `char_nem_chua` và `char_cha_com`), `item_exp_s/m/l`, `item_ascension_02/03`; ghi các số trên. `ExtendStarters` và `StarterIds` cũ đổi theo, để `ProjectSetup.Run` không ghi ngược lại. Trước khi ghi đè một số đã có, in giá trị cũ ra Console và chép vào báo cáo.
- [x] Tên hiện ra: `char_cat` "Cát"/"Sandy"; `char_heroine` "Nữ chính"/"Heroine", tên tạm tới khi user đặt.
- [x] `GameDataBuilder` đưa field mới sang `GameData`; `Validate` báo lỗi: nhân vật `StoryOnly` nằm trong banner, tính năng trỏ màn không có, lọ có `ExpValue < 1`, `CharacterLevelCaps.Count != Ascensions.Count + 1`. Xuất lại `GameData.json`.
- [x] Nút Nâng cấp hiện có tạm gọi `PickOneLevel` để màn Nhân vật vẫn dùng được tới Task 8. Sửa các test dựa vào 5 mèo khởi đầu.
- [x] Chạy test, `dotnet test`: 0 đỏ. PlayMode đủ bộ: 0 đỏ.

### Task 5: Nút chưa mở, tô tối (spec 3.3; khung E, F)

**Interfaces — Produces:** `sealed class FeatureGate` (đăng ký ở `ServiceLocator`): `bool IsOpen(string id)`, `string Hint(string id)` ("Mở ở cấp 9" / "Thắng 2-10 để mở"), `bool IsNew(string id)`, `void MarkSeen(string id)`, `event Action Changed`. `GateButton : MonoBehaviour` có `_featureId`, gắn cạnh `Button`.

- [x] **Test trước** `Tests/new/EditMode/UI/FeatureGateTests.cs`: `Hint_LevelFirst_ThenStage`; `LevelUp_RaisesChanged_Once`; `IsNew_UntilSeen_SurvivesReload`; `OldAccount_NothingNewOnFirstOpen`; `GateButton_Locked_DarkNoPadlock_TapShowsHint`; `GateButton_Unlock_LightsUp`.
- [x] **Viết.** `PlayerSave.SeenFeatures : List<string>`, Reset xoá. Gắn `GateButton` bằng builder cho: thanh dưới (Nhân vật, Cốt truyện, Gacha), nút bên phải của quán (Kho, Xây, Hot, Nhiệm vụ, Shop), nút Đội hình ở sảnh (`FormationButton_PH_110x110`). **Không** khoá trang Đội hình trước trận: 1-2 dùng trang đó khi người chơi mới cấp 2. Test `FormationPage_BeforeBattle_OpensAtLevel2`. Dòng báo hiện khoảng 2 giây.
- [x] Màn Chọn chế độ: bỏ hình ổ khoá; thẻ Khó dùng `hard`; ba thẻ còn lại tối, ghi "Sắp có".
- [x] Popup lên cấp liệt kê thứ vừa mở và lọ được thưởng (khung F). Test `LevelUpPopup_ShowsUnlockedAndPotions`.
- [x] Sửa câu chữ ở các tài liệu trong bảng **spec 8.3** (user đã duyệt cùng spec), đúng cột "Đề nghị". Không sửa dòng nào khác của `vision.md`.
- [x] Chụp màn quán ở cấp 1, 3, 4 so với khung E, F. Chạy test: 0 đỏ. Review độc lập xhigh. Hết phiên H-a.

---

## Phiên H-b

### Task 6: Nút Tự xếp (spec 4.4; khung H)

**Interfaces — Produces:** `sealed class FormationAdvisor(GameData data, StageData stage, IReadOnlyList<ChessPlacement> owned, uint seed)` trong `Rules/new/Chess/`: `bool Step()` chơi thử **một** ván, trả `true` khi hết việc; `IReadOnlyList<ChessPlacement> Best` (luôn hợp lệ ngay từ lúc tạo); `int GamesPlayed`. `owned` có cấp và sao; ô bỏ qua.

**Cách chọn:** Vua mạnh nhất đang có, rồi thêm mèo mạnh nhất (HP + 4 × Tấn công sau cấp và sao) khi `CheckFormation` còn cho, nhiều nhất một Hậu. 40 cách đặt ngẫu nhiên trong hai hàng dưới, mỗi cách 6 ván, hai bên dùng AI Vừa. Cách đang thua sớm (0 thắng sau 3 ván khi đã có cách thắng ≥ 3) thì bỏ. Bằng nhau thì lấy cách gặp trước.

- [ ] **Test trước** `Tests/new/EditMode/Chess/FormationAdvisorTests.cs`: `Best_ValidBeforeAnyStep`; `OnlyCatAndHeroine_BothPlaced`; `TwoKings_PicksOne`; `TwoQueens_PicksOne`; `NoKing_ReturnsEmpty`; `SameSeed_SameBest`; `Stage110_Level5_BeatsRandomLayouts` (tỉ lệ thắng của `Best` lớn hơn trung bình 40 cách ngẫu nhiên, 60 ván mỗi bên).
- [ ] **Viết** `FormationAdvisor`. Phía `FormationPage`: mỗi khung hình gọi `Step()` tới khi hết 12 ms, dừng sau 1,5 giây, nút hiện "Đang xếp…" và không bấm lại được; đóng trang thì bỏ. Mở qua `FeatureGate` (`auto_arrange`).
- [ ] Test `AutoArrange_FillsBoard_PlayerCanStillDrag`, `AutoArrange_ClosePage_StopsWork`.
- [ ] Đo thời gian và số ván ở 1-10 trong Editor và bản web; ghi vào báo cáo. Chạy test: 0 đỏ.

### Task 7: 35 màn và cân địch (spec 4.1–4.5)

**Interfaces — Consumes:** `FormationAdvisor`. **Produces:** `Tools/ChessBalance`: `dotnet run -c Release --project Tools/ChessBalance -- [--stage st_1_4] [--games 200]`, đọc `ServerModule/BunDauPeoServer/GameData.json`, in mỗi màn: đội đo, cấp, tỉ lệ thắng, khoảng cần đạt, ĐẠT/LỆCH. Mã thoát 1 khi có màn lệch. Dùng nhiều nhất nửa số nhân CPU.

- [ ] **Test trước** `Tests/new/EditMode/Combat/DemoStageTests.cs`, đọc asset thật: `ThirtyNormal_FiveHard_InOrder`; `Ids` (`st_1_1`…`st_3_10`, `st_h_1`…`st_h_5`, chương `ch0_1/2/3`, `ch0_h`); `Stamina_10_And_20`; `NoStoryOnlyStage`; `EnemyLevels_MatchSpec` (bảng 4.2, cả boss 15/25/40 và Khó 30–38); `Rewards_MatchSpec` (bảng 4.3, đủ mọi dòng); `NoRepeatGem`; `EveryNormalStage_Ticket30`; `HardFirst_UnlockStage210`; `EveryStage_HasExactlyOneEnemyKing`; `EveryStage_LayoutValid`.
- [ ] **Viết** bảng 35 màn trong `DemoDataSetup.ApplyStages()`: `(Id, Enemies, Ai, Level, HpPercent, AttackPercent)`, hai cột cuối nhân lên `StartingStats` để cân. Trước khi ghi đè 10 màn cũ, in ra màn nào có số khác số mồi cũ (user đã sửa tay) và chép vào báo cáo.
- [ ] Địch 1-1: `KPP` (ba kẻ xấu, tên cầm đầu là Vua). 1-2: `KPPP` (đại ca là Vua). 1-3: `KNP`, tạm là đám côn đồ ở chợ, user thay sau.
- [ ] **Viết** `Tools/ChessBalance`: đội đo và cấp đúng bảng 4.2, xếp bằng `FormationAdvisor`, đánh bằng AI như nút Auto. Riêng 1-1 thêm phép kiểm: cộng sát thương tối đa của địch trong toàn bộ lượt giới hạn, kể cả chí mạng, phải nhỏ hơn 70 HP của Cát.
- [ ] Ải mèo khách `st_order_01` đang chép địch 1-5 cũ: chép lại địch của 1-5 mới, đo cùng đội và cùng khoảng cần đạt với 1-5. Test `OrderStage_MatchesStage15Enemies`.
- [ ] Chỉnh hai cột phần trăm tới khi mọi màn ĐẠT với `--games 200`, rồi chạy một lượt cuối `--games 1000`. Dán bảng cuối vào spec 4.2, thay bảng "địch hiện nay". Không chỉnh được màn nào sau 5 lần thì dừng, báo 🧭.
- [ ] Bản đồ chương 3 và chương Khó: dùng lại hình nền tạm của chương 2 với `Map Tint` khác. Test `StageMap_ShowsFourChapters`.
- [ ] Gỡ thông báo "hết demo" (`DemoCapNoticePending` và nơi hiện nó) theo lời user "không cần hiện màn hết demo". Giữ field trong save để file cũ vẫn đọc được.
- [ ] Xuất lại `GameData.json`. Chạy test, `dotnet test`: 0 đỏ.

### Task 8: Màn Nâng cấp và Thăng cấp (spec 5.2, 5.3; khung I, J)

**Interfaces — Consumes:** `CharacterLevelRules`. **Produces:** `sealed class PotionPicker` (C# thuần): `void Add(string itemId)`, `void Remove(string itemId)`, `void FillOneLevel()`, `void FillMax()`, `void Clear()`, `PotionPlan Plan`, `IReadOnlyList<ItemCount> Chosen`. `CharacterLevelService`: `Task<LevelUpStatus> LevelUpAsync(string id, IReadOnlyList<ItemCount> potions)`, `Task<LevelUpStatus> AscendAsync(string id)`.

- [ ] **Test trước** `Tests/new/EditMode/Characters/PotionPickerTests.cs`: `Add_NotBeyondOwned`; `Add_BlockedWhenCapReached`; `FillOneLevel_ExactlyOneLevel`; `FillMax_StopsAtCoin`; `ButtonCoin_EqualsCoinSpentByServer` (so với `LocalGameServer`); `AfterLevelUp_ChoiceCleared`.
- [ ] **Test trước** màn: `Upgrade_ShowsExpBarAndThreePotions`; `AtCap20_ButtonBecomesAscend`; `Ascend_ShowsHaveAndNeed_MissingIsRed`; `BeforeStage110_AscendDark_ShowsHint`; `At40_Dark_MaxLevel`; `StoryCat_OneStar_StarUpDark_ComingSoon`.
- [ ] **Dựng** bằng `CharactersSceneBuilder` theo khung I, J. Giữ nút + và − thì lặp. Bỏ cách gọi tạm ở Task 4.
- [ ] Sửa lỗi có sẵn: mở tab "Sao" mà nút "Cấp" vẫn sáng. `CharactersView.SetTab` và `SelectById` phải đổi cả màu hai nút tab. Test `StarTab_Open_StarButtonLit_LevelButtonNot`.
- [ ] Kho đồ: nhóm Lọ EXP hiện cùng tab vật phẩm; chạm lọ hiện "Dùng ở màn Nhân vật".
- [ ] PlayMode `LevelUp_ThenAscend_Flow`. Chụp so với khung I, J. Chạy test: 0 đỏ. Hết phiên H-b, **DỪNG CHƠI THỬ A**.

---

## Phiên H-c

### Task 9: Bộ chạy hướng dẫn (spec 6.1, 7.2)

**Interfaces — Produces** (`BunDauPeo.Core`):
- `TutorialDefinition : ScriptableObject { string Id; int Order; bool Mandatory; int PlayerLevel; string NeedStageId; string DoneIfStageCleared; TutorialStep[] Steps }`.
- `TutorialStep { TutorialStepKind Kind; string TextKey; string TargetId; string EventId; StoryScript Story }`, `enum TutorialStepKind { Say = 0, Tap = 1, Story = 2, Name = 3, WaitEvent = 4 }`. `Say`: bấm đâu cũng sang. `Tap`: chỉ `TargetId` bấm được, xong khi `EventId` xảy ra, hoặc khi chạm nếu `EventId` rỗng. `WaitEvent`: không tối màn, chờ `EventId`.
- `static class TutorialEvents`: `event Action<string> Raised`, `void Raise(string id)` và các hằng `BattleMoved, BattleAttacked, BattleSkill, StageEntered, StageWon, FormationChanged, GachaPulled, CharacterLeveled, CharacterAscended, BuildingPlaced, CookStarted, DishSold, MissionClaimed, GuestOpened, FishFinished, PageOpened(string page)`.
- `TutorialFacts { int PlayerLevel; ICollection<string> Cleared; ICollection<string> Done; ICollection<string> AlreadyTrue }`; `AlreadyTrue` là các `EventId` đã có kết quả trong save (đã quay lượt đầu, đã có Bếp, đã nấu…).
- `sealed class TutorialRunner(IReadOnlyList<TutorialDefinition> all)`: `void Refresh(TutorialFacts f)`, `TutorialDefinition Current`, `TutorialStep Step`, `void Advance()`, `void OnEvent(string id)`, `void Tick(float dt, bool targetVisible)`, `void SkipLesson()`, `event Action Changed`, `event Action<string> Finished`, `event Action<string> StepDropped`.

- [ ] **Test trước** `Tests/new/EditMode/Tutorial/TutorialRunnerTests.cs`: `Mandatory_RunInOrder_LaterWaits`; `Lose12_Level3_GachaWaitsForStage12_NoOverlay`; `Optional_LowestEligible_AscendDoesNotBlockLevel11`; `Restart_BeginsLessonAgain_DropsStepsAlreadyTrue`; `Tap_WrongEvent_Stays`; `TargetMissing_5s_DropsStep_Reports`; `TargetComesBack_TimerResets`; `Skip_OnlyWhenNotMandatory`; `OldAccount_ClearedStage11_NoIntro`; `Finished_RaisedOnce`; `EmptyLesson_FinishesAtOnce`.
- [ ] **Viết** cho xanh. Tạo `TutorialCatalog` asset rỗng. Chèn `TutorialEvents.Raise` ở đúng một chỗ cho mỗi việc, sau khi server trả thành công.
- [ ] Chạy test: 0 đỏ.

### Task 10: Lớp phủ hướng dẫn, hộp đặt tên (spec 6.1; khung A, B, D)

**Interfaces — Produces:** `TutorialTarget : MonoBehaviour { string Id }` với `static bool TryGetScreenRect(string id, out Rect rect)` (UI và vật trong thế giới); `TutorialOverlay` (prefab `Resources/TutorialOverlay`, sống qua scene như `WaitOverlay`, vẽ dưới `OnlineOverlay`); `TutorialHost` nối `TutorialRunner`, `FinishTutorialAsync`, `TutorialOverlay`; `NameBox` với `event Action<string> Submitted`.

- [ ] **Test trước** `Tests/new/EditMode/Tutorial/TutorialOverlayTests.cs`: `FourPanels_CoverAllButHole`; `Hole_FollowsTarget_AfterResize`; `Hole_AtScreenEdge_NoNegativePanel`; `TapOutside_Blocked`; `TapInside_ReachesButton`; `Say_TapAnywhere_Next`; `Text_Over3Lines_ReportedInTest` (mọi khoá chữ, vi và en); `SkipButton_OnlyOptional`; `OnlineBox_ShowsAboveOverlay`.
- [ ] **Test trước** `NameBoxTests`: `DefaultText_IsCat`; `Untouched_SavesEmpty`; `Max12`; `ShowsNote` (khoá `tutorial.name_note`: "Đây là tên của bạn trong game. Trong truyện, nhân vật chính vẫn là Cát." / "This is your name in the game. In the story, the main character is still Sandy.").
- [ ] **Dựng** bằng `TutorialPrefabBuilder` theo khung A, B, D. Mũi tên, mèo dẫn, khung thoại là sprite `_PH`. Nút Bỏ qua của `StoryPlayerPopup` giữ nguyên.
- [ ] `profile.default_name` đổi thành "Cát" / "Sandy".
- [ ] Đang hướng dẫn thì các popup tự bật (cốt truyện mới, sự kiện, lên cấp) xếp hàng chờ. Popup lên cấp hiện **trước** khi bài kế bắt đầu. Test `AutoPopups_WaitForLesson`.
- [ ] Chạy test: 0 đỏ. Chụp ở 16:9, 20:9 và 4:3.

### Task 11: Intro, trận 1-1, bài 1–3 (spec 6.2 dòng 0–3; khung A, B, C, D)

**Interfaces — Produces:** `static class BattleHint { bool TryNext(GameData d, ChessState s, string characterId, out ChessMove move) }`: nước đánh trúng địch của mèo đó nếu có, không thì nước hợp lệ đưa nó tới gần Vua địch nhất. `GameSession.SetIntroName(string name)`: không đụng `NameChangedUtcTicks`, đặt `PlayerSave.IntroNameDone`.

Id bài và thứ tự, dùng chung cho Task 11–13:

| Bài trong spec | Id |
|---|---|
| 0 | `tut_intro`, `tut_first_battle` (đều `DoneIfStageCleared = st_1_1`) |
| 1, 2, 3 | `tut_cafe`, `tut_level_up`, `tut_stage_1_2` (`DoneIfStageCleared = st_1_2`) |
| 4, 5, 6 | `tut_gacha` (`NeedStageId = st_1_2`), `tut_stage_1_3` (`DoneIfStageCleared = st_1_3`), `tut_kitchen` (`NeedStageId = st_1_3`) |
| 7–11 | `tut_pond`, `tut_dairy`, `tut_tea`, `tut_guest`, `tut_fishing`, `tut_trend`, `tut_ascend` |
| 12 | `tut_sweep`, `tut_decor`, `tut_floor2`, `tut_tier2`, `tut_hard` |

- [ ] **Test trước** `BattleHintTests`: `Attack_WhenInRange`; `NoAttack_MovesCloser`; `Stunned_ReturnsFalse`; `NeverIllegalMove` (200 thế ngẫu nhiên).
- [ ] **Test trước** `Tests/new/EditMode/Tutorial/IntroTests.cs`: `Script_P1P2_MatchesDocument` (số dòng và người nói); `Story_NeverContainsPlayerName`; `SkipP1_ShowsNameBox`; `SkipP2_EntersStage11`; `EmptyName_CompletesNewNameMission`; `IntroName_DoesNotUse30DayLimit`; `LoseOrQuitStage11_ReturnsToStage11_NoIntro`; `Offline_OnEnter_ShowsBox_ThenRetries`.
- [ ] **Viết** `TutorialDataSetup.Apply()` tạo asset bài và `StoryScript` cho P1–P5 (P6–P8 ở Task 12).
- [ ] Vào 1-1: đặt Cát ở `ChessBoard.Cell(3, 1)`, nữ chính `Cell(2, 0)` qua `FormationService`, lưu, rồi `EnterStageAsync`, không mở màn Đội hình. Vào trận lại vì thua hoặc tắt game cũng theo đường này.
- [ ] Trong trận: ô và quân được chỉ lấy từ `BattleHint` **sau mỗi lượt**, vì địch đi ngẫu nhiên. Chưa đánh được thì lời là "Tiến lại gần" và chờ lượt sau. Đang hướng dẫn thì tắt Auto và nút Thoát.
- [ ] Bài 3: chỉ kéo Cát về `Cell(3, 0)`; Cát đã ở đó thì bỏ bước.
- [ ] Bảng dev thêm "Hướng dẫn: chạy lại từ đầu" (xoá `TutorialsDone` trên `LocalGameServer`). Chạy test: 0 đỏ.

### Task 12: Bài 4–6 (spec 6.2 dòng 4–6)

- [ ] **Test trước:** `Gacha_FirstPull_UsesTutorialPull_ButtonSaysFree`; `Gacha_AppClosedAfterPull_StepDropped`; `Stage13_AutoArrange_ThreeCatsPlaced`; `Kitchen_AnyCommonDishOfDay_Cookable` (30 ngày); `Kitchen_FirstDishSold_EventRaised`; `Mission_AtLeastOneClaimable_WhenLessonAsks`; `AfterKitchen_NoMandatoryLeft`.
- [ ] **Viết** ba bài, kèm `StoryScript` cho P6–P8. `GachaService.PullTutorialAsync()` dùng lại màn lật thẻ hiện có. Bước đặt Bếp dùng chế độ Xây của Quán Task 8. Câu cuối bài 6 nhắc quay 10 lần (900 Gem), không bắt buộc.
- [ ] **Test duyệt mọi bài** `AllLessons_TargetsExist`: mỗi `TargetId` có đúng một `TutorialTarget` trong scene hoặc prefab; mỗi `TextKey` có chữ vi và en; mỗi `EventId` có nơi gọi `Raise`.
- [ ] PlayMode `NewAccount_IntroToLesson6`: tài khoản mới trên `LocalGameServer`, bấm bằng `UiDriver` đúng chỗ sáng, tới hết bài 6; sau đó Reset và thấy lại intro. Thêm `KillMidLesson_Restarts` cho bài gacha và bài Bếp.
- [ ] Chạy test, PlayMode đủ bộ: 0 đỏ. Review độc lập xhigh. Hết phiên H-c, **DỪNG CHƠI THỬ B** (web và điện thoại; xin user trước khi deploy).

---

## Phiên H-d

### Task 13: Bài 7–12 (spec 6.2 dòng 7–12)

- [ ] **Test trước:** `EachLesson_AtMost3Steps_HasSkip`; `Skip_StillUnlocksFeature`; `Guest_FirstEver_AlreadyThere`; `Fishing_FirstTurnFree_ShownAs5Left`; `Ascend_AfterStage110_EnoughMaterial`; `Tier2_AfterBlueprint2Owned`; `ManyUnlocked_OnePerVisit_NoChain` (đủ điều kiện nhiều bài thì mỗi lần về quán chỉ chạy một bài).
- [ ] **Viết** 12 bài trong bảng Id ở Task 11. `tut_sweep` bắt đầu khi có vé quét và đã qua ít nhất một màn. `tut_ascend` kết thúc bằng lời chúc "xong phần hướng dẫn chung".
- [ ] `AllLessons_TargetsExist` xanh với đủ bài. Chạy test: 0 đỏ.

### Task 14: Truyện trước trận, xem lại, mục tiêu kế tiếp (spec 4.1, 6.1, 6.3; khung E, K)

**Interfaces — Produces:** `static class NextGoalRule { NextGoal Of(GameData d, int level, long exp, ICollection<string> cleared) }`, `NextGoal { NextGoalKind Kind; string FeatureId; long ExpLeft; string StageId }`. Tính năng cần thắng màn được chọn khi màn liền trước nó đã qua; còn lại là tính năng hoặc công trình có cấp mở gần nhất; không còn gì thì `None` và dòng chữ ẩn.

- [ ] **Test trước** `NextGoalRuleTests`: `Level8_40ExpLeft_Fishing`; `Stage19Cleared_WinStage110`; `Level30_AllCleared_None`.
- [ ] **Test trước** truyện: `Story_PlaysBeforeFirstEntry_Only`; `NoStory_GoesStraightToFormation`; `Skip_MarksSeen`; `AfterWin_NoNewStoryPopup`; `StoryPage_ReplaysSeen`; `Sweep_NeverPlaysStory`; `Reset_ClearsSeen`.
- [ ] **Viết.** Đổi chỗ phát từ sau trận (`StoryUnlockPresenter`) sang lúc bấm Khiêu chiến ở `StageInfoPopup`; dùng lại `StageStorySeen`. Truyện khách quen giữ nguyên cách cũ. Tạo sẵn ô `Story` để trống cho 35 màn; P5, P7 gắn vào 1-2, 1-3 qua bài hướng dẫn, không phát hai lần.
- [ ] **Dựng** "Xem lại hướng dẫn" trong Cài đặt (khung K): chỉ các bài đã xong, chỉ phát bước `Say` và `Story`. Test `Replay_NeverBlocksOrCallsServer`.
- [ ] Dòng mục tiêu trên nút Màn chơi (khung E). Chạy test: 0 đỏ.

### Task 15: Tài liệu và sơ đồ

- [ ] `docs/diagrams/kattery-demo-journey.html` bám code thật; thêm vào chỉ mục sơ đồ. Cập nhật `docs/project/structure.md` (`Core/…/Tutorial`, `UI/…/Tutorial`, `Tools/ChessBalance`), roadmap, và ghi quyết định mới vào `decisions.md` (thay phần D-019, D-020 đã nêu ở spec 8.3).
- [ ] Viết `docs/guides/tutorial.md`, tối đa một trang: cách thêm một bài hướng dẫn, một tính năng khoá theo cấp, một màn và truyện của nó, tất cả trong Inspector. Thêm dòng vào `docs/README.md`.
- [ ] `graphify update .`.

### Task 16: Kiểm cuối và đo

- [ ] EditMode, PlayMode, `dotnet test`, `Tools/ChessBalance --games 1000`: 0 đỏ, mọi màn ĐẠT.
- [ ] Đo trên điện thoại thật và web theo `docs/studio/performance.md`: ms mỗi khung và GC khi lớp hướng dẫn đang mở; thời gian và số ván của Tự xếp. Tự xếp dưới 60 ván trong 1,5 giây trên điện thoại thì báo 🧭.
- [ ] Chơi từ tài khoản Reset tới 1-10 (dùng nút dev cho thể lực), ghi thời gian thật của phần bắt buộc và mọi chỗ khựng.
- [ ] Liệt kê cho user: mọi đoạn còn ghi là chữ tạm trong kịch bản, hình `_PH` mới, số đã in ở Task 4 và Task 7. Gửi báo cáo cuối kênh.
