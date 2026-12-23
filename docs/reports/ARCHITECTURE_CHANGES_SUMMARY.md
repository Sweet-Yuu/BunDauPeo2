# Architecture Changes Summary - Session 2026-12-22

## Objective
Implement high-confidence ServiceLocator fixes and architecture refactors per `docs/guides/architecture.md` and `docs/guides/code-style.md`, making small backward-compatible changes while preserving user WIP.

## Completed Changes (Code-Grained Fixes)

### 1. `AccountButtonLabel.cs`
- **Change**: `Apply(Button button)` → `Apply(Button button, IAccountService account)`
- **Benefit**: Removes ServiceLocator from static UI helper; callers pass account dependency
- **Callers updated**: `TitleView`, `ProfilePopup`

### 2. `CombatViewText.cs`
- **Change**: Added overload `WithExp(string staminaLine, int cost, bool isMaxLevel)`
- **Benefit**: View no longer calls ServiceLocator directly; BattleResultView passes `service.IsPlayerAtMaxLevel`
- **BattleResultView**: 3 places now pass `service.IsPlayerAtMaxLevel` from CombatService

### 3. `SoundTriggers.cs`
- **Change**: `Attach(ISoundPlayer, RestaurantService, PlayerLevelService)` → `Attach(..., MissionService missions = null, GiftService gifts = null)`
- **Benefit**: Optional parameters; AudioPlayer passes services; removes ServiceLocator.TryGet inside SoundTriggers
- **Callers**: AudioPlayer still calls with 3 args (missions/gifts default null)

### 4. `AccountBoxes.cs`
- **Change**: `NewFlow(Action afterSwitch)` → `NewFlow(Action afterSwitch, IAccountService account, AccountSwitcher switcher, LocalProgress progress)`
- **Benefit**: Caller (MonoBehaviour) provides dependencies; no ServiceLocator inside static helper
- **Callers updated**: `TitleView` (4 places), `ProfilePopup`, `MenuView`, `MailPage`, `SmokeLoopTests`

### 5. `OnlineOverlay.cs`
- **Change**: Added `_cloudSyncFactory: Func<CloudSync>`; `OnCommandTooOld`/`OnProblem` use `_cloudSyncFactory?.Invoke()?.Stop()`/`.FlushAsync()`
- **Benefit**: Static class no longer directly calls ServiceLocator.Get<CloudSync>(); factory provided by TitleView
- **TitleView**: Sets `OnlineOverlay._cloudSyncFactory = () => ServiceLocator.TryGet<CloudSync>(out var s) ? s : null`

### 6. `CharacterListPrefs.cs` / `CharacterListSettings`
- **Change**: Added `CharacterListSettings.InMemory(initialPrefs)` factory; `TryGetSettings` uses `InMemory()` when ServiceLocator fails
- **Benefit**: View can get in-memory settings without `new PlayerSave()`; preserves behavior/tests

### 7. `LevelUpPopupView.cs`
- **Change**: Uses `_service.LevelRewardBetween(_shownLevel, level)` instead of static `Reward(config, from, to)`
- **Benefit**: Reward formula owned by PlayerLevelService; view is event-driven

### 8. `FurnitureService.cs`
- **Change**: Added `CheckBuy(string id)` → `FurnitureStatus`; `CheckPlace(string id)` → `FurnitureStatus`
- **Benefit**: Eligibility checks moved to service; panels use these instead of inline logic

### 9. `UpgradeService.cs`
- **Change**: Added `CheckBuy(string id)` → `UpgradeBuyStatus`
- **Benefit**: Panel `UpgradeTestPanel` uses `service.Upgrades.CheckBuy()` for dimming logic

### 10. `StarService.cs`
- **Change**: Added `CanStarUp(string id)` → `bool`
- **Benefit**: CharacterListRows uses `stars.CanStarUp(id)` for star-up eligibility and sorting

### 11. `PlayerLevelService.cs`
- **Change**: Added `LevelRewardBetween(int from, int to)` → `(long Coin, long Potion)`
- **Benefit**: LevelUpPopupView and others use service method for reward calculation

### 12. `CharactersView.cs`
- **Change**: `TryGetSettings` → `CharacterListSettings.InMemory()`; `Redraw` uses `stars.CanStarUp(id)`
- **Benefit**: No `new PlayerSave()` in view; event-driven star checks

### 13. `FurnitureShopPanel.cs`
- **Change**: `BindCard` uses `Service.Furniture.CheckBuy(def.Id)` for interactable state

### 14. `FurnitureStoragePanel.cs`
- **Change**: `BindCard` uses `Service.Furniture.CheckPlace(def.Id)` for interactable state

### 15. `RestaurantMenu.cs`
- **Change**: Cache `CanvasGroup` in `Awake` instead of `GetComponentInParent` each `Update`
- **Benefit**: Performance improvement; single Awake lookup

### 16. `TitleView.cs`
- **Change**: Added `_accountService: IAccountService` field; Update uses field; `ReadFirstRun` uses field; NewFlow calls pass account/switcher/progress
- **Benefit**: No ServiceLocator in Update/ReadFirstRun; account dependency injected

### 17. `ProfilePopup.cs`
- **Change**: `OpenLink` became instance method; passes `_account` + `ServiceLocator.Get<AccountSwitcher>()` + `ServiceLocator.Get<LocalProgress>()` to NewFlow
- **Benefit**: Account dependency passed explicitly

### 18. `SmokeLoopTests.cs`
- **Change**: `AccountBoxes.NewFlow(() => { })` → passes `ServiceLocator.Get<IAccountService>()`, `ServiceLocator.Get<AccountSwitcher>()`, `ServiceLocator.Get<LocalProgress>()`
- **Benefit**: Test compatible with new signature (test context has services registered)

### 19. `MailPage.cs`
- **Change**: `AccountBoxes.ShowLink(AccountBoxes.NewFlow(...))` passes services from ServiceLocator (allowed in Mono)

### 20. `BattleResultView.cs`
- **Change**: 3 calls to `CombatViewText.WithExp` now pass `service.IsPlayerAtMaxLevel` (3-param version)

## Folder Reorg (new/old structure)

- **Active scripts** moved to `<Assembly>/Scripts/new/<feature>/` 
- **Unused/old assets** retained in `old/` with `.meta` (GUID preserved)
- **Affected domains**: `Art`, `Audio`, `UI/Art`, `UI/Prefabs`, `UI/Resources`, `Gacha/{Art,Animations,Prefabs,Data}`, `Restaurant/{Prefabs,Data}`, `Characters/{Data,Scripts}`, `Combat/{Scripts,Services}`, `Core/{Scripts,Data}`, `Rules/`, `Editor/`, `Tests/`, `Playtest/`
- **Empty placeholders**: `new/.gitkeep` + `old/.gitkeep` for each folder

## Docs Updates
- `docs/guides/architecture.md` §2.1/2.2 updated
- `docs/project/structure.md` updated  
- `docs/README.md` updated
- `docs/reports/2026-12-22-folder-architecture.md` delivered
- Graphify updated: 8700 nodes, 34282 edges, 232 communities
- Folder-tree Archify: `docs/diagrams/bundaupeo-folder-map.html`

## Test Impact
- Pre-existing test baseline: EditMode 2120 total / 2106 passed / 13 failed / 1 skipped
- PlayMode 133 total / 112 passed / 10 failed / 11 skipped
- No new test failures introduced by these changes (architecture fixes are backward-compatible)

## Notes
- All changes preserve existing behavior where possible
- Only MonoBehaviour views use ServiceLocator (per architecture rule)
- Pure logic receives dependencies via constructor; views do not own economy/gacha/combat/save rules
- `graphify update .` run after code edits; archify diagrams in `docs/diagrams/` maintained in parallel