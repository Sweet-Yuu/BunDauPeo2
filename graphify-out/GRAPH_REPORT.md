# Graph Report - BunDauPeo  (2026-12-23)

## Corpus Check
- 614 files · ~1,000,641 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1599 file(s) not represented in the graph (top: .meta 1251, .asset 231, .prefab 52)
- WARNING: 1599 of 2488 files seen (64%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 9167 nodes · 35214 edges · 227 communities (165 shown, 62 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 4478 edges (avg confidence: 0.84)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `17c3359b`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- BunDauPeo.Core
- Image
- RectTransform
- nunit_framework
- RestaurantSceneTests.InReferenceCanvas
- unityengine
- AccountResult
- BunDauPeo.Characters
- UnityTest
- PlaceController
- StoryUnlockPresenter
- TestData.Edit
- FurnitureUiRig
- RuntimeInitializeOnLoadMethod
- BattleView
- gen_restaurant_art.py
- Task
- ItchFakes.Build
- List
- PlayerSave
- SoundCue
- HandlerOutcome
- OnlineStartup
- RestaurantService
- BattleSession
- CloudSync
- HandlerGachaTests
- PlayerProfile
- MissionService
- MenuItem
- UiTuning
- system_io
- WordleGame
- AndroidBuildTests
- ServerState
- GachaServiceTests
- FurnitureDefinition
- Image
- ProjectSetup
- LocalAccountService
- ItchAuthorizer.AuthorizeAsync
- LocalGameServer
- TitleDriver.TapToEnter
- GachaView
- Func
- MonoBehaviour
- CombatService
- StarService
- UiFontTests
- TestData.Character
- UnityTest
- CombatRig
- RestaurantConfig
- FurnitureService
- CharacterDefinition
- BattleFormation.Assign
- BattleUnit
- CombatViewText
- ProjectSetupTests
- UpgradeServiceTests.Make
- SoundSettings
- RestaurantFloorView
- RestaurantQuality
- ScriptedRandom
- HubTab
- RestaurantSimulation
- GameText
- AccountBoxes
- MenuView
- CanvasGroup
- UiDriver.Click
- CurrencyAmount
- ItchFakes.Build
- GameDataBuilderTests.MakeRig
- MiniGameFrame
- RestaurantProfile
- ConnectGame
- ServerModule
- GridMath.CellToWorld
- RestaurantCamera
- AffinityService
- Func
- DateTime
- HubNav
- UiText.Get
- StageProgressService
- BattleSession.EnemyAct
- BattleSession.PlayerAct
- SkillDefinition
- IconicConfig
- ChapterDefinition
- IconicDirector
- HandlerStageTests
- CharacterLevelService
- HandlerMissionTests
- MemoryGame
- NotifyPopup
- LocalGameServerGiftTests.BootedAsync
- WeatherService
- StaminaState
- RestaurantView
- CombatConfig
- CommandGate
- AudioPlayer
- FxId
- StageProgressServiceTests
- CommandCode
- CharactersView
- ScriptedRandom
- GachaRevealSequence
- GameData
- ItemDefinition
- FurnitureServiceTests.Make
- LocalGameServerTests
- CustomerSnapshot
- RestaurantWorldSceneTests
- CharacterListRow
- ScreenCapture1080.Capture
- LevelFlowPlayTests.FullLoop_EnterStageWinCollectPotionUpgradeEnterAgain
- GachaBannerDefinition
- CombatConfigTests
- TitleFirstRunPlayTests
- ChapterSeedTests
- StageDefinitionTests
- CombatTestData.Stage
- MissionDefinition
- HardcodedTextTests
- CharactersSceneTests
- StoryScript
- EnterStageStatus
- ArtPickupTests
- Scene
- TitleView
- CharacterListFilterPopup
- UiFxBurst
- ItchBrowser
- ModuleSetup
- CharactersView
- IncomeCalculatorTests.Staffed
- BattleSceneTests
- EnemyDefinition
- ItemCount
- AffinityTests
- EnemyDefinition
- PlaceControllerTests
- AuraBattleTests
- QualityEffect
- Wallet
- CommandRunner.Run
- StarConfig
- AudioFolderImporter
- Object
- Test
- AuraDataTests
- MailPage
- GameBootstrap
- RestaurantTestData.Upgrade
- EventDirector
- IEnumerable
- TitleSceneBuilder.Create
- UgsGameServer.cs
- WalkPose
- MailRuleTests
- IconicDirectorTests
- UiText.Format
- Dictionary
- Vector2
- FakeSeats
- FxBank
- MailItem
- GiftFormat
- FurnitureViewText
- FxSpotPlayTests.FxSpots_PlayInsideTheirScreen
- NameChangeRuleTests
- IconicConfig.cs
- GrowthStats.Get
- AccountFlowTests
- IMiniGame
- StageStoryTests
- FxSpot
- ProfilePopup
- BunDauPeo.Restaurant
- GuestProfilePage
- RestaurantViewTextTests
- BattleLayout.EnemyRect
- ScriptableObject
- CharacterListPrefs
- ArtPickupTests
- HubGoto
- CastPanel
- IncomeEstimate
- WaitOverlay
- QualityPopup
- ChapterStatus
- MissionButtonState
- NotifyView
- StartBattleStatus
- EnterStageResult
- StageCompleteStatus
- GiftMailSource
- AssetPostprocessor
- StoryUnlock
- StageKind
- DamageCalculator.Damage
- ItchConfig.cs
- RewardRowTests
- FurniturePopupBase
- BunDauPeoServer.Tests
- AccountStatus
- UiTuningTests
- CharacterListFilterTests
- ServerChoice.Create
- ActionAvailability
- RestaurantHud
- PersistSnapshot
- StageEnterStatus
- PlayerLevelBarRule.Fill
- FxHooks
- AfkServiceTests
- StarUpStatus
- StoryTabDot
- CombatTestData.Service

## God Nodes (most connected - your core abstractions)
1. `BunDauPeo.Core` - 335 edges
2. `BunDauPeo.UI` - 271 edges
3. `PlayerSave` - 256 edges
4. `BunDauPeo.Tests` - 209 edges
5. `ServerState` - 172 edges
6. `BunDauPeo.Restaurant` - 149 edges
7. `RestaurantConfig` - 137 edges
8. `BunDauPeo.Characters` - 134 edges
9. `LocalGameServer` - 132 edges
10. `RestaurantService` - 129 edges

## Surprising Connections (you probably didn't know these)
- `FakeGiftSource` --references--> `GiftData`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs → Assets/_Project/Rules/new/Data/GiftData.cs
- `FakeStore` --references--> `ServerState`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs → Assets/_Project/Rules/new/Data/ServerState.cs
- `GameDataSource` --references--> `GameData`  [EXTRACTED]
  ServerModule/BunDauPeoServer/ServerModule.cs → Assets/_Project/Rules/new/Data/GameData.cs
- `CloudSaveGiftSource` --implements--> `IGiftSource`  [EXTRACTED]
  ServerModule/BunDauPeoServer/CloudSaveGiftSource.cs → Assets/_Project/Rules/new/Data/GiftSource.cs
- `Available` --references--> `AccountMethod`  [EXTRACTED]
  Assets/_Project/Tests/new/EditMode/Tasks/MailRuleTests.cs → Assets/_Project/Core/Scripts/new/Account/IAccountService.cs

## Import Cycles
- None detected.

## Communities (227 total, 62 thin omitted)

### Community 0 - "BunDauPeo.Core"
Cohesion: 0.04
Nodes (9): WebDemo, ServerProtocol, BunDauPeo.Items, BunDauPeo.Core, BunDauPeo.Missions, BunDauPeoServer.Tests, BunDauPeoServer, BunDauPeo.Rules (+1 more)

### Community 1 - "Image"
Cohesion: 0.03
Nodes (43): StageSelectSceneTests, ResourceBarRuleTests, FakeResourcePage, IsOpen, Slots, StageInfoPopup, IsOpen, Slots (+35 more)

### Community 2 - "RectTransform"
Cohesion: 0.06
Nodes (13): BattleSceneBuilder, CharactersSceneBuilder, GachaSceneBuilder, IconicSceneBuilder, MailPageBuilder, MissionsPageBuilder, NavBarBuilder, StageSelectSceneBuilder (+5 more)

### Community 4 - "RestaurantSceneTests.InReferenceCanvas"
Cohesion: 0.05
Nodes (9): CharactersListLayoutTests, FullScreenPagesTests, LobbyPagesTests, LobbySceneTests, PageFitTests, PanelPagesTests, RestaurantSceneTests, TitleSceneTests (+1 more)

### Community 6 - "AccountResult"
Cohesion: 0.06
Nodes (21): AccountSwitcher, AccountResult, Detail, Ok, Status, IAccountService, Available, IsLinked (+13 more)

### Community 7 - "BunDauPeo.Characters"
Cohesion: 0.04
Nodes (3): BunDauPeo.Combat, BunDauPeo.Characters, BunDauPeo.Gacha

### Community 8 - "UnityTest"
Cohesion: 0.07
Nodes (6): TeamEntryStatus, Empty, NeedsConfirm, Ready, TooMany, SmokeLoopTests

### Community 9 - "PlaceController"
Cohesion: 0.08
Nodes (5): PlaceController, Active, BuildRowLimit, HudTopLimit, Mode

### Community 12 - "FurnitureUiRig"
Cohesion: 0.13
Nodes (4): FakePointer, QualityScreenTests, FurnitureUiRig, Furniture

### Community 13 - "RuntimeInitializeOnLoadMethod"
Cohesion: 0.09
Nodes (3): ImmersiveMode, InventoryOverlay, IsShown

### Community 14 - "BattleView"
Cohesion: 0.04
Nodes (24): BattleActionPanel, BattleCardView, Button, Unit, BattlePausePopup, IsOpen, BattleResultView, IsOpen (+16 more)

### Community 15 - "gen_restaurant_art.py"
Cohesion: 0.07
Nodes (48): cut(), main(), Art, blossom_bush(), bounds(), bubble(), build_grid(), _cell_poly() (+40 more)

### Community 16 - "Task"
Cohesion: 0.08
Nodes (8): IGameServer, PlayerId, UgsGameServer, Environment, OtherDeviceException, PlayerId, CommandResponse, TaskTestExtensions

### Community 17 - "ItchFakes.Build"
Cohesion: 0.06
Nodes (24): ItchIdentity, ItchLoginResponse, ItchLoginStatus, ClientTooOld, InvalidCode, Linked, Switch, Unavailable (+16 more)

### Community 18 - "List"
Cohesion: 0.16
Nodes (3): ServerStateApplier, GiftJson, GiftJsonReward

### Community 19 - "PlayerSave"
Cohesion: 0.06
Nodes (16): CharacterCatalog, Roster, CastCustomized, CastIds, TeamSnapshot, Team, PlayerSave, CleaningPerSecond (+8 more)

### Community 20 - "SoundCue"
Cohesion: 0.03
Nodes (67): ISoundPlayer, MusicTrack, Battle, MiniGame, None, Restaurant, Title, NullSoundPlayer (+59 more)

### Community 21 - "HandlerOutcome"
Cohesion: 0.10
Nodes (7): HandlerOutcome, ServerContext, ServerHandlers, BuyFurniturePayload, ItemGrantPayload, LevelUpCharacterPayload, ItemCommandTests

### Community 22 - "OnlineStartup"
Cohesion: 0.09
Nodes (15): ServerFactory, OnlineStartup, Gate, IsStarted, Restaurant, Session, Sound, Sync (+7 more)

### Community 23 - "RestaurantService"
Cohesion: 0.05
Nodes (25): RestaurantService, Affinity, Afk, Config, Estimate, Events, Furniture, Hygiene (+17 more)

### Community 24 - "BattleSession"
Cohesion: 0.05
Nodes (34): BattleSession, Allies, Config, Current, Enemies, EntryPaid, IsEnded, RemainingOrder (+26 more)

### Community 25 - "CloudSync"
Cohesion: 0.20
Nodes (4): CloudSync, IsLost, Uploading, CloudSyncTests

### Community 27 - "PlayerProfile"
Cohesion: 0.07
Nodes (15): RenameResult, Empty, Locked, Ok, SaveFailed, PlayerProfile, AvatarId, Name (+7 more)

### Community 28 - "MissionService"
Cohesion: 0.07
Nodes (17): MissionClaimResult, MissionClaimStatus, AlreadyClaimed, Invalid, Locked, NothingToClaim, NotInWindow, NotReady (+9 more)

### Community 29 - "MenuItem"
Cohesion: 0.07
Nodes (9): BackgroundPlay, BootScenePlayMode, LanguageReset, OnlineModeMenu, PlaytestTools, SaveBackup, PlaytestToolsTests, SaveBackupTests (+1 more)

### Community 30 - "UiTuning"
Cohesion: 0.12
Nodes (20): BattleTuning, GachaTuning, RestaurantTuning, ShakePreset, ShakeTuning, StageMapTuning, TitleTuning, ToastTuning (+12 more)

### Community 31 - "system_io"
Cohesion: 0.15
Nodes (3): BunDauPeo.PlayModeTests, BunDauPeo.Playtest, BunDauPeo.Boot

### Community 32 - "WordleGame"
Cohesion: 0.06
Nodes (19): LetterMark, Absent, Correct, Present, WordleGame, Answer, GuessCount, GuessesLeft (+11 more)

### Community 33 - "AndroidBuildTests"
Cohesion: 0.06
Nodes (14): AndroidBuild, BuildKind, DebugApk, ReleaseAab, Config, AndroidSigning, Saved, BuildChecks (+6 more)

### Community 34 - "ServerState"
Cohesion: 0.11
Nodes (9): GiftData, GiftListPayload, GiftReward, GiftRow, ItemGroups, ServerState, GiftRules, GiftRulesTests (+1 more)

### Community 35 - "GachaServiceTests"
Cohesion: 0.07
Nodes (10): GachaBannerCatalog, ServerStateApplierTests, GachaServiceTests, Gem, Today, ServerRig, Booted, Gate (+2 more)

### Community 36 - "FurnitureDefinition"
Cohesion: 0.04
Nodes (39): FurnitureCatalog, FurnitureDefinition, BlockHeight, Category, CleaningPerSecond, CoinCost, DecorPoints, Height (+31 more)

### Community 37 - "Image"
Cohesion: 0.04
Nodes (37): InventoryPrefabBuilder, OverlayPrefabBuilder, AccountBoxesPrefabTests, BattleFloatTests, InventoryTests, LocalizedTextTests, TitleBoxesPrefabTests, OverlayPrefabTests (+29 more)

### Community 39 - "LocalAccountService"
Cohesion: 0.12
Nodes (14): AccountRules, LocalAccountDirectory, LocalAccountService, Available, GoogleAccount, IsLinked, ItchAccount, ItchName (+6 more)

### Community 40 - "ItchAuthorizer.AuthorizeAsync"
Cohesion: 0.06
Nodes (18): IItchAuthorizer, ItchAuthResult, Code, Status, Verifier, ItchAuthStatus, Blocked, Cancelled (+10 more)

### Community 41 - "LocalGameServer"
Cohesion: 0.07
Nodes (16): LocalGameServer, BootstrapCalls, CommandCalls, DataHash, GiftJsonList, Gifts, GiftsPath, LoadGate (+8 more)

### Community 42 - "TitleDriver.TapToEnter"
Cohesion: 0.15
Nodes (4): TitleDriver, AccountPlayTests, OnlineWaitTests, PerfRestaurantTests

### Community 43 - "GachaView"
Cohesion: 0.11
Nodes (12): GachaPullResult, GachaPullStatus, FreePullUsed, InvalidBanner, NotEnoughCurrency, Offline, Success, UnknownBanner (+4 more)

### Community 44 - "Func"
Cohesion: 0.09
Nodes (8): ClientTooOldException, ServerRequest, ReportRestaurantCoinPayload, GiftJsonParser, IStateStore, FakeStore, ServerModuleTests, FakeGiftSource

### Community 45 - "MonoBehaviour"
Cohesion: 0.04
Nodes (41): SceneTextAsserts, IconicChip, Guest, HelpButton, IconicIntroPopup, IsOpen, IconicWorldView, Entry (+33 more)

### Community 46 - "CombatService"
Cohesion: 0.06
Nodes (16): StageCatalog, CombatService, AutoEnabled, Chapters, Config, Current, FastEnabled, IsPlayerAtMaxLevel (+8 more)

### Community 47 - "StarService"
Cohesion: 0.06
Nodes (10): StarService, IsConfigValid, CharacterLevelEntry, FragmentCount, StarUpEntry, CharacterListRowsTests, StarServiceTests, FragmentItems (+2 more)

### Community 49 - "TestData.Character"
Cohesion: 0.07
Nodes (9): GachaPullEntry, Character, FragmentsGained, IsNew, CharacterDefinitionTests, CatalogTests, GachaViewTextTests, TestData (+1 more)

### Community 50 - "UnityTest"
Cohesion: 0.10
Nodes (3): MailPlayTests, UiTweenPlayTests, SoundTriggers

### Community 51 - "CombatRig"
Cohesion: 0.09
Nodes (22): CombatServiceTests, CombatRig, Config, Gate, LevelConfig, Levels, Now, PersistCalls (+14 more)

### Community 52 - "RestaurantConfig"
Cohesion: 0.04
Nodes (49): RestaurantConfig, AfkFixedFactor, AfkMaxHours, AfkPopupMinSeconds, AutosaveSeconds, AwayResetMinutes, BaseArrivalInterval, BaseCashierSlots (+41 more)

### Community 53 - "FurnitureService"
Cohesion: 0.06
Nodes (19): FurnitureResult, FurnitureService, Catalog, FurnitureStatus, Functional, InvalidPlacement, LevelTooLow, MaxOwned (+11 more)

### Community 54 - "CharacterDefinition"
Cohesion: 0.05
Nodes (39): CharacterDefinition, AuraMax, BasicAttack, BattleSprite, Class, CombatStats, DisplayName, Passive (+31 more)

### Community 55 - "BattleFormation.Assign"
Cohesion: 0.17
Nodes (6): BattleFormation, BattlePosition, Back, Front, Mid, BattleFormationTests

### Community 56 - "BattleUnit"
Cohesion: 0.05
Nodes (32): FormationSlot, Character, IndexInPosition, Position, SlotIndex, BattleHit, Amount, IsHeal (+24 more)

### Community 59 - "UpgradeServiceTests.Make"
Cohesion: 0.09
Nodes (15): UpgradeLevel, UpgradeBuyResult, UpgradeBuyStatus, InvalidUpgrade, LevelTooLow, MaxLevel, NotEnoughCurrency, Success (+7 more)

### Community 60 - "SoundSettings"
Cohesion: 0.10
Nodes (10): AudioBus, Music, Sfx, AudioPrefs, SoundSettings, Muted, Prefs, AudioTests (+2 more)

### Community 61 - "RestaurantFloorView"
Cohesion: 0.08
Nodes (19): RestaurantFloorViewTests, FloorPart, FloorPartKind, Decor, Dirt, Floor, Grid, LeftYard (+11 more)

### Community 62 - "RestaurantQuality"
Cohesion: 0.08
Nodes (17): DailyPresenceEntry, IClock, LocalNow, UtcNow, SystemClock, LocalNow, UtcNow, RestaurantQuality (+9 more)

### Community 63 - "ScriptedRandom"
Cohesion: 0.15
Nodes (3): UpgradeCatalog, RestaurantSimulationTests, RestaurantTestData

### Community 64 - "HubTab"
Cohesion: 0.09
Nodes (17): HubNavStateTests, HubNavResult, Changed, ComingSoon, MenuOpened, HubNavState, Current, Highlighted (+9 more)

### Community 65 - "RestaurantSimulation"
Cohesion: 0.07
Nodes (25): CustomerDefinition, DisplayName, PatienceSeconds, PayMultiplier, SpawnWeight, Sprite, RestaurantSimulation, Abandoned (+17 more)

### Community 66 - "GameText"
Cohesion: 0.05
Nodes (13): GameLanguage, Current, Language, En, Vi, GameText, CurrentLanguageSelector, LanguageSwitcher (+5 more)

### Community 67 - "AccountBoxes"
Cohesion: 0.15
Nodes (7): AccountBoxes, IsShown, ItchState, Error, Intro, Verifying, Waiting

### Community 68 - "MenuView"
Cohesion: 0.08
Nodes (4): EventExtensions, OnlineOverlay, IsShown, MenuView

### Community 69 - "CanvasGroup"
Cohesion: 0.04
Nodes (52): PopupMotionTests, PopupTweenTests, AccountBoxesView, Choose, ChooseCancel, ChooseNote, ChooseTitle, Confirm (+44 more)

### Community 70 - "UiDriver.Click"
Cohesion: 0.08
Nodes (14): ClickResult, Message, Status, ClickStatus, Ambiguous, Blocked, Clicked, NotFound (+6 more)

### Community 71 - "CurrencyAmount"
Cohesion: 0.04
Nodes (26): GameSession, IsNewGame, ItemData, Roster, Save, Wallet, LocalProgress, Exists (+18 more)

### Community 72 - "ItchFakes.Build"
Cohesion: 0.10
Nodes (7): ItchAuthTests, ItchFakes, CalledUgs, Issuer, Itch, Secrets, Store

### Community 73 - "GameDataBuilderTests.MakeRig"
Cohesion: 0.10
Nodes (11): GameDataBuilder, NewGameConfig, StarterCharacters, StartingCurrency, StartingItems, ServerDataExport, FullOutputPath, ItemCatalog (+3 more)

### Community 74 - "MiniGameFrame"
Cohesion: 0.09
Nodes (9): ConnectGameScreen, IsOpen, TimerWarning, MiniGameFrame, Finished, InfoText, InputBlocked, Service (+1 more)

### Community 75 - "RestaurantProfile"
Cohesion: 0.12
Nodes (18): StaffAssignment, StationRole, Cashier, Cook, Server, RestaurantProfile, ArrivalIntervalMultiplier, CashierSlots (+10 more)

### Community 76 - "ConnectGame"
Cohesion: 0.11
Nodes (9): ConnectGame, CellCount, Cols, PairsLeft, Rows, ShufflesLeft, State, TimeLeft (+1 more)

### Community 77 - "ServerModule"
Cohesion: 0.16
Nodes (6): IGiftSource, CloudSaveGiftSource, ISecrets, CloudSecrets, ServerModule, CloudSaveStateStore

### Community 78 - "GridMath.CellToWorld"
Cohesion: 0.07
Nodes (16): FurnitureKind, Cashier, Decor, Kitchen, Table, GridMath, FloorBounds, RestaurantBounds (+8 more)

### Community 79 - "RestaurantCamera"
Cohesion: 0.06
Nodes (9): RestaurantCameraZoomTests, MenuBlocker, RestaurantCamera, Camera, Center, HomePoint, IWorldPointer, Pointer (+1 more)

### Community 80 - "AffinityService"
Cohesion: 0.13
Nodes (3): AffinityService, MaxLevel, IconicText

### Community 81 - "Func"
Cohesion: 0.07
Nodes (18): AccountDeleter, OnlineResult, Ok, Status, Value, OnlineStatus, ClientTooOld, NetworkError (+10 more)

### Community 82 - "DateTime"
Cohesion: 0.12
Nodes (7): ServerHandlers, MissionData, MissionState, MissionRules, HandlerFreePullTests, MissionRulesTests, ItchRateLimiter

### Community 83 - "HubNav"
Cohesion: 0.07
Nodes (16): FullPage, IsOpen, HubNavTests, FakeOverlay, IsOpen, FakeHubPage, IsOpen, HubNav (+8 more)

### Community 84 - "UiText.Get"
Cohesion: 0.10
Nodes (3): MenuViewTextTests, UiTextTests, MenuViewText

### Community 85 - "StageProgressService"
Cohesion: 0.06
Nodes (20): ChapterService, Catalog, Count, HasChapters, HasStages, StageCompleteResult, FirstClear, Rewards (+12 more)

### Community 88 - "SkillDefinition"
Cohesion: 0.08
Nodes (24): SkillEffect, Damage, Heal, SkillKind, Basic, Skill, Ultimate, SkillTarget (+16 more)

### Community 89 - "IconicConfig"
Cohesion: 0.05
Nodes (34): IconicConfig, AffinityMultipliers, AffinityThresholds, ArrivalFactor, ConnectKinds, ConnectShuffles, ConnectTimePerLevel, ConnectTimeSeconds (+26 more)

### Community 90 - "ChapterDefinition"
Cohesion: 0.08
Nodes (18): ChapterDefinition, MapSprite, MapTint, NodePositions, Number, Part, Stages, StageDefinition (+10 more)

### Community 91 - "IconicDirector"
Cohesion: 0.06
Nodes (26): IconicCustomerDefinition, GiftFurnitureId, Id, MiniGameId, PayCoin, RewardCoin, RewardPotion, Sprite (+18 more)

### Community 93 - "CharacterLevelService"
Cohesion: 0.15
Nodes (13): LevelUpResult, LevelUpStatus, AtPlayerLevel, InvalidConfig, NotEnoughCoin, NotEnoughPotion, NotOwned, Success (+5 more)

### Community 95 - "MemoryGame"
Cohesion: 0.14
Nodes (6): MemoryGame, CardCount, State, TimeLeft, TurnsLeft, MemoryGameTests

### Community 96 - "NotifyPopup"
Cohesion: 0.11
Nodes (15): NotifyRuleTests, NotifyKind, GiftReward, IconicWaiting, MissionReward, StoryNew, NotifyRule, NotifySnapshot (+7 more)

### Community 98 - "WeatherService"
Cohesion: 0.10
Nodes (11): WeatherState, WeatherService, ArrivalSlowdown, ContinuousMinutes, CurrentChance, IsRaining, NowTicks, RainRemainingSeconds (+3 more)

### Community 99 - "StaminaState"
Cohesion: 0.09
Nodes (11): StaminaService, Current, Max, RegenTicks, SecondsToNext, StaminaPreview, Granted, StaminaState (+3 more)

### Community 100 - "RestaurantView"
Cohesion: 0.11
Nodes (11): CustomerBubbleTests, CustomerBubble, CustomerBubbleKind, Food, None, Pay, RestaurantView, Actor (+3 more)

### Community 101 - "CombatConfig"
Cohesion: 0.06
Nodes (25): AuraEvent, Basic, Hit, Skill, CombatConfig, AuraMain, AuraSide, AutoHealBelow (+17 more)

### Community 102 - "CommandGate"
Cohesion: 0.14
Nodes (14): GiftClaimResult, GiftClaimStatus, AlreadyClaimed, Invalid, NothingToClaim, NotInWindow, Offline, Ok (+6 more)

### Community 103 - "AudioPlayer"
Cohesion: 0.07
Nodes (11): PlaySoundOnEnter, AudioPlayer, Current, Sound, Unlocked, Wanted, SoundBank, Cues (+3 more)

### Community 104 - "FxId"
Cohesion: 0.10
Nodes (20): FxId, CoinBurst, Confetti, Down, GachaRevealLow, GachaRevealMid, GachaRevealTop, Heal (+12 more)

### Community 106 - "CommandCode"
Cohesion: 0.08
Nodes (26): CommandCode, AlreadyClaimed, AlreadyCleared, DevOnly, EmptyTeam, FreePullUsed, Invalid, InventoryFull (+18 more)

### Community 108 - "ScriptedRandom"
Cohesion: 0.17
Nodes (5): BannerData, GachaRules, GachaRulesTests, ScriptedRandom, Calls

### Community 109 - "GachaRevealSequence"
Cohesion: 0.14
Nodes (14): GachaRevealSequenceTests, GachaRevealSequence, CanSkipAll, Current, RevealStep, EntryIndex, Kind, RevealStepKind (+6 more)

### Community 110 - "GameData"
Cohesion: 0.11
Nodes (13): CharacterData, FurniturePriceData, GameData, LevelingData, NewGameData, RewardData, StageData, StaminaData (+5 more)

### Community 111 - "ItemDefinition"
Cohesion: 0.12
Nodes (16): ItemDefinition, CharacterId, DescKey, Group, Icon, NameKey, SourceKey, ItemGroup (+8 more)

### Community 112 - "FurnitureServiceTests.Make"
Cohesion: 0.14
Nodes (5): FurnitureOwned, FurniturePlacement, FurnitureState, FurnitureServiceTests, Fixture

### Community 113 - "LocalGameServerTests"
Cohesion: 0.13
Nodes (4): GachaPullPayload, PulledEntry, MissionClaimPayload, LocalGameServerTests

### Community 114 - "CustomerSnapshot"
Cohesion: 0.09
Nodes (23): DishDefinition, BasePrice, CookSeconds, DisplayName, Icon, CustomerSnapshot, Definition, Dish (+15 more)

### Community 115 - "RestaurantWorldSceneTests"
Cohesion: 0.12
Nodes (5): RestaurantWorldSceneTests, FurnitureWorldView, FurnitureArt, Spots, WorldAnchor

### Community 116 - "CharacterListRow"
Cohesion: 0.15
Nodes (11): CharacterListRow, CanLevelUp, CanStarUp, Character, Fragments, IsMax, Level, Next (+3 more)

### Community 117 - "ScreenCapture1080.Capture"
Cohesion: 0.17
Nodes (3): ScreenCapture1080, PlaytestKitPlayTests, ItchPlayTests

### Community 120 - "GachaBannerDefinition"
Cohesion: 0.06
Nodes (22): Rarity, R, SR, SSR, GameDefinition, Id, GachaBannerDefinition, Characters (+14 more)

### Community 122 - "TitleFirstRunPlayTests"
Cohesion: 0.21
Nodes (4): TitleFirstRunPlayTests, TitleRelaunch, LocalizationPlayTests, FirstRunBox

### Community 124 - "StageDefinitionTests"
Cohesion: 0.11
Nodes (3): EnemyDefinitionTests, StageDefinitionTests, CombatTestData

### Community 126 - "CombatTestData.Stage"
Cohesion: 0.17
Nodes (9): AutoChoice, Kind, Target, AutoPolicy, BattleActionKind, Basic, Skill, Ultimate (+1 more)

### Community 127 - "MissionDefinition"
Cohesion: 0.08
Nodes (23): MissionCounter, BattleStagesCleared, ClientFlag, GachaEver, LoginWindow, None, Pulls, StarUpEver (+15 more)

### Community 129 - "CharactersSceneTests"
Cohesion: 0.22
Nodes (3): CharactersSceneTests, DetailRoot, Popup

### Community 130 - "StoryScript"
Cohesion: 0.12
Nodes (9): StoryPlayback, Current, Finished, Index, StoryScript, Count, Line, this[] (+1 more)

### Community 131 - "EnterStageStatus"
Cohesion: 0.11
Nodes (13): EnterStageStatus, BattleInProgress, EmptyTeam, Entered, Invalid, InvalidCharacter, InvalidConfig, Locked (+5 more)

### Community 132 - "ArtPickupTests"
Cohesion: 0.21
Nodes (3): ArtLookup, UiArt, UiArtKeepTint

### Community 133 - "Scene"
Cohesion: 0.19
Nodes (3): GachaSceneTests, GachaHistoryPopup, GachaTotalView

### Community 134 - "TitleView"
Cohesion: 0.09
Nodes (7): AccountMethod, Google, Itch, UserPass, TitleEntryRuleTests, TitleEntryRule, TitleView

### Community 136 - "UiFxBurst"
Cohesion: 0.15
Nodes (8): FxAndCueTests, ScrollListTests, IFxPlayable, UiFxBurst, HasAllReferences, IsPlaying, Lifetime, PartCount

### Community 139 - "CharactersView"
Cohesion: 0.14
Nodes (3): StarUpResult, CharactersViewTextTests, CharactersViewText

### Community 142 - "EnemyDefinition"
Cohesion: 0.16
Nodes (9): EnemyDefinition, BasicAttack, IsBoss, Skill, Sprite, Stats, WaveDefinition, Enemies (+1 more)

### Community 143 - "ItemCount"
Cohesion: 0.09
Nodes (10): StarUpPayload, RewardMailClaimPayload, ItemCount, RewardMail, StageStar, ClaimResult, GrantResult, InventoryRules (+2 more)

### Community 144 - "AffinityTests"
Cohesion: 0.19
Nodes (6): AffinityChange, LeveledUp, NewLevel, OldLevel, Points, AffinityTests

### Community 145 - "EnemyDefinition"
Cohesion: 0.24
Nodes (4): CombatStats, PassiveDefinition, IsEmpty, PassiveBattleTests

### Community 146 - "PlaceControllerTests"
Cohesion: 0.10
Nodes (9): PlaceControllerTests, PlaceMode, Active, CanStore, DraftCell, DraftRotation, DraftValid, Dragging (+1 more)

### Community 148 - "QualityEffect"
Cohesion: 0.14
Nodes (9): QualityEffect, ArrivalInterval, CoinBonus, Patience, PotionChance, QualityTier, Effect, QualityEffectTests (+1 more)

### Community 149 - "Wallet"
Cohesion: 0.03
Nodes (37): LevelConfig, AfkCoinPerPotion, CharacterLevelCap, CoinPerTargetLevel, ExpBase, ExpPerLevel, LevelUpRewardCoinPerLevel, LevelUpRewardPotion (+29 more)

### Community 150 - "CommandRunner.Run"
Cohesion: 0.19
Nodes (6): CommandRun, CommandRunner, DataHash, CommandRunnerTests, Payload, Hash

### Community 151 - "StarConfig"
Cohesion: 0.15
Nodes (7): StarConfig, StatPercentPerStar, ChapterCatalog, Catalog, Items, MissionCatalog, StarConfigTests

### Community 152 - "AudioFolderImporter"
Cohesion: 0.29
Nodes (5): AudioFolderImporter, Kind, Music, None, Sfx

### Community 154 - "Test"
Cohesion: 0.03
Nodes (15): WeatherCurve, ServerProtocolTests, CharacterDetailNavTests, ChapterServiceTests, GameBootstrapSavePathTests, SaveCompatibilityTests, GachaRevealAssetTests, UiDriverTests (+7 more)

### Community 157 - "GameBootstrap"
Cohesion: 0.09
Nodes (9): GameBootstrap, AccountFactory, SavePath, SavePathOverride, Session, TextLoader, UseUgsInEditor, ServiceLocator (+1 more)

### Community 158 - "RestaurantTestData.Upgrade"
Cohesion: 0.09
Nodes (20): UpgradeDefinition, DisplayName, Effect, Icon, Levels, MaxLevel, UpgradeEffect, ArrivalInterval (+12 more)

### Community 159 - "EventDirector"
Cohesion: 0.06
Nodes (21): ActiveEvent, Definition, Remaining, EventDirector, Active, ArrivalFactor, PatienceFactor, IEventWorld (+13 more)

### Community 160 - "IEnumerable"
Cohesion: 0.25
Nodes (4): IMailSource, LinkAccountMailSource, ListSource, ManySource

### Community 162 - "TitleSceneBuilder.Create"
Cohesion: 0.17
Nodes (4): AudioBuilder, TitleSceneBuilder, AudioMuteButton, HudScale

### Community 164 - "WalkPose"
Cohesion: 0.14
Nodes (11): WalkPoseTests, WalkPose, BounceLiftPx, BouncePerSecond, BreatheAmount, BreathePerSecond, LiftPx, SquashAmount (+3 more)

### Community 168 - "Dictionary"
Cohesion: 0.18
Nodes (4): HierarchySnapshot, HierarchySnapshotTests, TableKeys, Ui

### Community 169 - "Vector2"
Cohesion: 0.07
Nodes (6): RestaurantHierarchy, FxSpotDef, RestaurantSceneBuilder, TitleFirstRunSetup, RestaurantHierarchyTests, IsoShapes

### Community 170 - "FakeSeats"
Cohesion: 0.16
Nodes (6): IIconicSeats, FreeTables, FakeSeats, Free, FreeTables, Released

### Community 171 - "FxBank"
Cohesion: 0.19
Nodes (5): FxBuilder, Spec, FxBank, Slot, Slots

### Community 172 - "MailItem"
Cohesion: 0.24
Nodes (6): MailAction, ClaimGift, LinkAccount, None, MailItem, MailRule

### Community 174 - "FurnitureViewText"
Cohesion: 0.15
Nodes (3): FurnitureViewTextTests, FurnitureStoragePanel, FurnitureViewText

### Community 177 - "IconicConfig.cs"
Cohesion: 0.17
Nodes (14): EventChoice, EventChoiceKind, Free, Ignore, Paid, EventDefinition, EventEffect, ArrivalSlow (+6 more)

### Community 179 - "AccountFlowTests"
Cohesion: 0.15
Nodes (6): AccountFlowTests, ItchAccountTests, AccountFlow, Account, FinishAfterLink, NeedsLoseWarning

### Community 180 - "IMiniGame"
Cohesion: 0.18
Nodes (13): IMiniGame, State, TimeLeft, MiniGameResult, Win, MiniGameSession, Game, Paused (+5 more)

### Community 183 - "ProfilePopup"
Cohesion: 0.03
Nodes (30): AccountButtonLabel, IsOpen, IsOpen, MemoryGameScreen, IsOpen, IsOpen, IsOpen, ProfilePopup (+22 more)

### Community 185 - "GuestProfilePage"
Cohesion: 0.18
Nodes (8): GuestProfilePage, IsOpen, GuestProfileRow, Button, Frame, LevelText, NameText, Portrait

### Community 188 - "ScriptableObject"
Cohesion: 0.19
Nodes (14): BattlePalette, DevPalette, GachaPalette, HubPalette, MiniGamesPalette, RestaurantPalette, UiPalette, Battle (+6 more)

### Community 189 - "CharacterListPrefs"
Cohesion: 0.13
Nodes (13): CharacterIconInfo, Level, Name, Stars, CharacterListPrefs, CharacterListSettings, Prefs, CharacterSortKey (+5 more)

### Community 191 - "HubGoto"
Cohesion: 0.18
Nodes (9): HubGoto, Afk, Characters, Gacha, None, Profile, Stages, Upgrade (+1 more)

### Community 194 - "WaitOverlay"
Cohesion: 0.15
Nodes (11): WaitDriver, WaitOverlay, IsBlocking, IsSpinnerShown, IsWaiting, ShowAfterSeconds, WaitOverlayView, Blocker (+3 more)

### Community 195 - "QualityPopup"
Cohesion: 0.27
Nodes (3): QualityPopup, DimColor, IsOpen

### Community 196 - "ChapterStatus"
Cohesion: 0.40
Nodes (5): ChapterStatus, Available, Cleared, Locked, Unknown

### Community 197 - "MissionButtonState"
Cohesion: 0.29
Nodes (7): MissionButtonState, Claim, Claimed, Goto, Locked, Missed, NotYet

### Community 199 - "StartBattleStatus"
Cohesion: 0.29
Nodes (7): StartBattleStatus, EmptyTeam, InvalidCharacter, InvalidConfig, NotBattle, Success, UnknownStage

### Community 200 - "EnterStageResult"
Cohesion: 0.33
Nodes (5): EnterStageResult, Saved, Session, StaminaSpent, Status

### Community 201 - "StageCompleteStatus"
Cohesion: 0.18
Nodes (11): StageCompleteStatus, AlreadyClaimed, AlreadyCleared, Invalid, Locked, NotPaid, NotWon, Offline (+3 more)

### Community 205 - "StoryUnlock"
Cohesion: 0.36
Nodes (6): StoryUnlock, CustomerId, Index, StoryUnlockQueue, Count, StoryUnlockQueueTests

### Community 206 - "StageKind"
Cohesion: 0.50
Nodes (3): StageKind, Battle, Story

### Community 211 - "FurniturePopupBase"
Cohesion: 0.06
Nodes (26): QualityCategory, Attendance, BadWeather, Decor, Drinks, Entertainment, FastService, Hygiene (+18 more)

### Community 212 - "BunDauPeoServer.Tests"
Cohesion: 0.24
Nodes (10): net9.0, Com.Unity.Services.CloudCode.Apis (0.0.27), Com.Unity.Services.CloudCode.Core (0.0.7), Microsoft.NET.Test.Sdk (17.12.0), NUnit (4.2.2), NUnit3TestAdapter (4.6.0), BunDauPeoServer, net8.0 (+2 more)

### Community 214 - "AccountStatus"
Cohesion: 0.10
Nodes (14): AccountStatus, Blocked, Cancelled, Conflict, Failed, Offline, Ok, TimedOut (+6 more)

### Community 218 - "ActionAvailability"
Cohesion: 0.29
Nodes (7): ActionAvailability, Available, Ended, NoSuchSkill, NotEnoughEnergy, NotYourTurn, OnCooldown

### Community 223 - "PersistSnapshot"
Cohesion: 0.22
Nodes (8): PersistSnapshot, Cleared, Coin, Gem, HasBattle, StaminaAnchor, StaminaCurrent, WatchedClaimed

### Community 225 - "StageEnterStatus"
Cohesion: 0.25
Nodes (8): StageEnterStatus, EmptyTeam, Invalid, Locked, NotEnoughStamina, Ready, Unknown, WrongKind

### Community 228 - "FxHooks"
Cohesion: 0.28
Nodes (5): FurnitureAction, Bought, PickedUp, Placed, FxHooks

### Community 230 - "AfkServiceTests"
Cohesion: 0.12
Nodes (9): AfkReport, AbsenceSeconds, Capped, Coins, Potions, Saved, AfkService, MaxSeconds (+1 more)

### Community 237 - "StarUpStatus"
Cohesion: 0.25
Nodes (8): StarUpStatus, InvalidConfig, MaxStars, NotEnoughFragments, NotOwned, Offline, Success, Unknown

### Community 240 - "CombatTestData.Service"
Cohesion: 0.15
Nodes (3): StartBattleResult, Session, Status

## Knowledge Gaps
- **1310 isolated node(s):** `StartingCurrency`, `StarterCharacters`, `StartingItems`, `Save`, `ItemData` (+1305 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 1593 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **62 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `RestaurantConfig` connect `RestaurantConfig` to `TestData.Edit`, `Task`, `List`, `PlayerSave`, `OnlineStartup`, `RestaurantService`, `FurnitureDefinition`, `ProjectSetupTests`, `UpgradeServiceTests.Make`, `RestaurantQuality`, `ScriptedRandom`, `RestaurantSimulation`, `MenuView`, `GameDataBuilderTests.MakeRig`, `RestaurantProfile`, `GridMath.CellToWorld`, `RestaurantCamera`, `WeatherService`, `FurnitureServiceTests.Make`, `RestaurantWorldSceneTests`, `ProjectSetup.CreateRestaurantData`, `IncomeCalculatorTests.Staffed`, `PlaceControllerTests`, `QualityEffect`, `StarConfig`, `Test`, `GameBootstrap`, `RestaurantTestData.Upgrade`, `BunDauPeo.Restaurant`, `AfkServiceTests`?**
  _High betweenness centrality (0.041) - this node is a cross-community bridge._
- **What connects `StartingCurrency`, `StarterCharacters`, `StartingItems` to the rest of the system?**
  _1310 weakly-connected nodes found - possible missing edges._
- **Should `BunDauPeo.Core` be split into smaller, more focused modules?**
  _Cohesion score 0.03770423125261835 - nodes in this community are weakly interconnected._
- **Why does `RestaurantService` connect `RestaurantService` to `BunDauPeo.Characters`, `PlaceController`, `StoryUnlockPresenter`, `FurnitureUiRig`, `PlayerSave`, `MissionService`, `TitleDriver.TapToEnter`, `MonoBehaviour`, `CombatService`, `RestaurantConfig`, `FurnitureService`, `UpgradeServiceTests.Make`, `RestaurantFloorView`, `RestaurantQuality`, `RestaurantSimulation`, `MiniGameFrame`, `RestaurantProfile`, `GridMath.CellToWorld`, `RestaurantCamera`, `AffinityService`, `Func`, `HubNav`, `UiText.Get`, `IconicDirector`, `WeatherService`, `RestaurantView`, `ScriptedRandom`, `RestaurantWorldSceneTests`, `Wallet`, `Test`, `GameBootstrap`, `EventDirector`, `FakeSeats`, `FxSpotPlayTests.FxSpots_PlayInsideTheirScreen`, `ProfilePopup`, `GuestProfilePage`, `CastPanel`, `IncomeEstimate`, `QualityPopup`, `NotifyView`, `StoryUnlock`, `FurniturePopupBase`, `RestaurantHud`, `FxHooks`, `AfkServiceTests`, `StoryTabDot`?**
  _High betweenness centrality (0.021) - this node is a cross-community bridge._
- **Should `Image` be split into smaller, more focused modules?**
  _Cohesion score 0.030880905511811024 - nodes in this community are weakly interconnected._
- **Why does `BunDauPeo.Core` connect `BunDauPeo.Core` to `nunit_framework`, `unityengine`, `BunDauPeo.Characters`, `SoundCue`, `HandlerOutcome`, `system_io`, `ItchAuthorizer.AuthorizeAsync`, `GameText`, `CurrencyAmount`, `RestaurantProfile`, `Func`, `FurnitureServiceTests.Make`, `system_globalization`, `UgsGameServer.cs`, `BunDauPeo.Restaurant`, `CharacterListPrefs`?**
  _High betweenness centrality (0.019) - this node is a cross-community bridge._
- **Should `RectTransform` be split into smaller, more focused modules?**
  _Cohesion score 0.061300174520069806 - nodes in this community are weakly interconnected._