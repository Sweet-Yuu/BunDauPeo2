# Graph Report - BunDauPeo  (2026-12-23)

## Corpus Check
- 602 files · ~979,972 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 1543 file(s) not represented in the graph (top: .meta 1211, .asset 217, .prefab 52)
- WARNING: 1543 of 2416 files seen (64%) have no supported extractor and are missing from this graph entirely. It may look complete while representing only part of the codebase.

## Summary
- 8892 nodes · 34223 edges · 226 communities (177 shown, 49 thin omitted)
- Extraction: 87% EXTRACTED · 13% INFERRED · 0% AMBIGUOUS · INFERRED: 4596 edges (avg confidence: 0.84)
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `0c41ec1a`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- BunDauPeo.Core
- MonoBehaviour
- RectTransform
- nunit_framework
- RestaurantSceneTests.InReferenceCanvas
- unityengine
- AccountResult
- RestaurantServiceTests.Make
- UnityTest
- PlaceController
- StoryUnlockPresenter
- TestData.Edit
- FurnitureUiRig
- InventoryPanelView
- BattleView
- gen_restaurant_art.py
- Task
- ItchFakes.Build
- AfkServiceTests
- Roster
- SoundCue
- IEnumerator
- PlayerSave
- RestaurantService
- Transform
- CloudSync
- LocalGameServerTests
- GameSession
- MissionService
- MenuItem
- UiTuning
- system_io
- WordleGame
- AndroidBuildTests
- ServerState
- GachaServiceTests
- FurnitureLayoutTests
- Image
- ProjectSetup
- LocalAccountService
- ItchAuthorizer.AuthorizeAsync
- OnlineStartup
- TitleDriver.TapToEnter
- GachaView
- Func
- MonoBehaviour
- FurnitureShopPanelTests
- StarService
- IEnumerable
- TestData.Character
- UiText.Get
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
- Language
- AccountBoxes
- MenuView
- CanvasGroup
- UiDriver.Click
- Wallet
- ResourceBarView
- GameDataBuilderTests.MakeRig
- MiniGameFrame
- RestaurantProfile
- ConnectGame
- ServerModule
- GridMath.CellToWorld
- RestaurantCamera
- AffinityService
- Action
- GameData
- HubNav
- UiText.Get
- StageProgressServiceTests
- BattleSession.EnemyAct
- BattleSession
- CombatTestData.Stage
- IconicConfig
- ChapterDefinition
- IconicDirector
- HandlerStageTests
- CharacterLevelService
- HandlerMissionTests
- MemoryGame
- NotifyPopup
- List
- WeatherService
- StaminaState
- RestaurantView
- CombatConfig
- CommandGate
- AudioPlayer
- FxId
- MusicTrack
- GachaPullEntry
- CharactersView
- ScriptedRandom
- GachaRevealSequence
- StoryHubView
- BackgroundPlay.Restore
- FurnitureServiceTests.Make
- SaveBackupTests
- CustomerSnapshot
- RestaurantWorldSceneTests
- CharacterListRow
- ScreenCapture1080.Capture
- CombatService
- GachaBannerDefinition
- StageMapView
- TitleFirstRunPlayTests
- Rarity
- StageDefinitionTests
- TearDown
- LocalizationTablesTests
- GachaBannerTests
- HardcodedTextTests
- CharactersSceneTests
- StoryScript
- EnterStageStatus
- ArtPickupTests
- Scene
- TitleView
- CharacterListPrefs
- UiFxBurst
- ItchBrowser
- ItchCloud.cs
- CharactersView
- IncomeCalculatorTests.Staffed
- CombatViewTextTests
- GridMath.CellToWorld
- UiTweenPlayTests.Battle_Pause_FreezesEffects
- HubNavTests
- ResourceBarRule.For
- PlaceControllerTests
- AuraBattleTests
- QualityEffect
- PlayerLevelService
- IEventWorld
- AccountBoxesView
- AudioFolderImporter
- HubNavState
- Test
- UpgradeEffect
- MailPage
- HygieneModel
- RestaurantTestData.Upgrade
- EventDirector
- IconicWorldView
- RestaurantQuality
- GachaRevealView
- UgsGameServer.cs
- WalkPose
- IEnumerable
- IconicGuestState
- UiText.Format
- Dictionary
- RestaurantHierarchy
- GachaHistoryPagesTests
- FxBank
- MailAction
- FurnitureWorldView
- FakeSeats
- FxSpotPlayTests.FxSpots_PlayInsideTheirScreen
- PlayerProfile
- IconicConfig.cs
- LevelConfig
- AccountFlowTests
- IMiniGame
- FxSpot
- ProfilePopup
- FakePointer
- PlaySoundOnEnter
- ScriptableObject
- CharacterSortKey
- ClickStatus
- HubGoto
- UgsErrorsTests
- OnlineStartup.Build
- StageInfoLayoutTests.AssertNoOverlap
- ChapterStatus
- RevealStepKind
- CastPanel.Rebuild
- StartBattleStatus
- ImmersiveMode
- StageCompleteResult
- ArrivalKind
- HubNavResult
- HashSet
- MissionButtonState
- EventPopup
- RewardRowTests
- SoundBank
- FurniturePopupBase
- BunDauPeoServer.Tests
- AccountStatus
- CharacterListFilterTests
- ServerChoice.Create
- ActionAvailability
- RestaurantCameraZoomTests
- AudioPrefs
- AudioSettingsPanel
- RestaurantHud
- TeamEntryStatus
- PlayerLevelBarRule.Fill
- FxHooks
- QualityCategory
- StarUpStatus
- ProjectSetup.Run

## God Nodes (most connected - your core abstractions)
1. `BunDauPeo.Core` - 327 edges
2. `PlayerSave` - 296 edges
3. `BunDauPeo.UI` - 269 edges
4. `BunDauPeo.Tests` - 205 edges
5. `BunDauPeo.Restaurant` - 144 edges
6. `ServerState` - 142 edges
7. `RestaurantService` - 131 edges
8. `BunDauPeo.Characters` - 131 edges
9. `RestaurantConfig` - 121 edges
10. `LocalGameServer` - 120 edges

## Surprising Connections (you probably didn't know these)
- `FakeStore` --references--> `ServerState`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs → Assets/_Project/Rules/new/Data/ServerState.cs
- `CloudSaveGiftSource` --implements--> `IGiftSource`  [EXTRACTED]
  ServerModule/BunDauPeoServer/CloudSaveGiftSource.cs → Assets/_Project/Rules/new/Data/GiftSource.cs
- `FakeGiftSource` --references--> `GiftData`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs → Assets/_Project/Rules/new/Data/GiftData.cs
- `ItchFakes` --references--> `ItchIdentity`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ItchAuthTests.cs → Assets/_Project/Rules/new/Rules/ItchRules.cs
- `FakeGiftSource` --implements--> `IGiftSource`  [EXTRACTED]
  ServerModule/BunDauPeoServer.Tests/ServerModuleTests.cs → Assets/_Project/Rules/new/Data/GiftSource.cs

## Import Cycles
- None detected.

## Communities (226 total, 49 thin omitted)

### Community 0 - "BunDauPeo.Core"
Cohesion: 0.03
Nodes (10): WebDemo, ServerProtocol, ItchConfig, IsConfigured, BunDauPeo.Core, BunDauPeo.Missions, BunDauPeo.Combat, BunDauPeo.Characters (+2 more)

### Community 1 - "MonoBehaviour"
Cohesion: 0.04
Nodes (31): StageSelectSceneTests, StageInfoPopup, IsOpen, Slots, StageMapView, IsOpen, Slots, StageNodeView (+23 more)

### Community 2 - "RectTransform"
Cohesion: 0.06
Nodes (14): AudioBuilder, BattleSceneBuilder, CharactersSceneBuilder, GachaSceneBuilder, IconicSceneBuilder, MailPageBuilder, MissionsPageBuilder, NavBarBuilder (+6 more)

### Community 4 - "RestaurantSceneTests.InReferenceCanvas"
Cohesion: 0.04
Nodes (13): BattleSceneTests, FullScreenPagesTests, LobbyPagesTests, LobbySceneTests, PageFitTests, PanelPagesTests, ScrollListTests, RestaurantSceneTests (+5 more)

### Community 6 - "AccountResult"
Cohesion: 0.07
Nodes (23): AccountMethod, Google, Itch, UserPass, AccountResult, Detail, Ok, Status (+15 more)

### Community 9 - "PlaceController"
Cohesion: 0.08
Nodes (5): PlaceController, Active, BuildRowLimit, HudTopLimit, Mode

### Community 10 - "StoryUnlockPresenter"
Cohesion: 0.14
Nodes (8): StoryUnlock, CustomerId, Index, StoryUnlockQueue, Count, StoryUnlockPresenterTests, StoryUnlockQueueTests, StoryUnlockPresenter

### Community 12 - "FurnitureUiRig"
Cohesion: 0.12
Nodes (6): QualityScreenTests, FurnitureUiRig, Furniture, QualityPopup, DimColor, IsOpen

### Community 13 - "InventoryPanelView"
Cohesion: 0.08
Nodes (15): InventoryTests, InventoryItemKind, Coin, ExpPotion, Gem, Material, Stamina, InventoryOverlay (+7 more)

### Community 14 - "BattleView"
Cohesion: 0.04
Nodes (25): BattleLayoutTests, BattleCardView, Button, Unit, BattleLayout, BattlePausePopup, IsOpen, BattleResultView (+17 more)

### Community 15 - "gen_restaurant_art.py"
Cohesion: 0.07
Nodes (48): cut(), main(), Art, blossom_bush(), bounds(), bubble(), build_grid(), _cell_poly() (+40 more)

### Community 16 - "Task"
Cohesion: 0.04
Nodes (36): AccountDeleter, OnlineResult, Ok, Status, Value, OnlineStatus, ClientTooOld, NetworkError (+28 more)

### Community 17 - "ItchFakes.Build"
Cohesion: 0.05
Nodes (32): ItchIdentity, ItchLoginResponse, ItchLoginStatus, ClientTooOld, InvalidCode, Linked, Switch, Unavailable (+24 more)

### Community 18 - "AfkServiceTests"
Cohesion: 0.13
Nodes (9): AfkService, MaxSeconds, IClock, LocalNow, UtcNow, SystemClock, LocalNow, UtcNow (+1 more)

### Community 19 - "Roster"
Cohesion: 0.05
Nodes (19): CharacterCatalog, Roster, CastCustomized, CastIds, TeamSnapshot, Team, RosterTests, TeamSelectRowsTests (+11 more)

### Community 20 - "SoundCue"
Cohesion: 0.03
Nodes (57): SoundCue, AffinityUp, AfkReport, AutoToggle, BattleLose, BattleStart, BattleWin, BossRoar (+49 more)

### Community 21 - "IEnumerator"
Cohesion: 0.08
Nodes (11): GameBootstrap, AccountFactory, SavePath, SavePathOverride, ServerFactory, Session, TextLoader, UseUgsInEditor (+3 more)

### Community 22 - "PlayerSave"
Cohesion: 0.06
Nodes (13): LocalProgress, Exists, FirstRunPending, DailyPresenceEntry, PlayerSave, SaveService, BackupPath, CorruptPath (+5 more)

### Community 23 - "RestaurantService"
Cohesion: 0.06
Nodes (22): RestaurantService, Affinity, Afk, Config, Estimate, Events, Furniture, Hygiene (+14 more)

### Community 24 - "Transform"
Cohesion: 0.07
Nodes (3): RestaurantSceneBuilder, DevWeatherStatus, QualityRow

### Community 25 - "CloudSync"
Cohesion: 0.10
Nodes (6): LanguageSwitcher, CloudSync, IsLost, Uploading, GameResetter, CloudSyncTests

### Community 26 - "LocalGameServerTests"
Cohesion: 0.15
Nodes (5): GachaPullPayload, PulledEntry, StarUpPayload, MissionClaimPayload, LocalGameServerTests

### Community 27 - "GameSession"
Cohesion: 0.10
Nodes (11): NewGameConfig, StarterCharacters, StartingCurrency, GameSession, IsNewGame, Roster, Save, Wallet (+3 more)

### Community 28 - "MissionService"
Cohesion: 0.06
Nodes (20): MissionClaimResult, MissionClaimStatus, AlreadyClaimed, Invalid, Locked, NothingToClaim, NotInWindow, NotReady (+12 more)

### Community 29 - "MenuItem"
Cohesion: 0.13
Nodes (3): OnlineModeMenu, PlaytestTools, PlaytestToolsTests

### Community 30 - "UiTuning"
Cohesion: 0.10
Nodes (21): BattleFloatTests, BattleTuning, GachaTuning, LayoutTuning, ShakePreset, ShakeTuning, StageMapTuning, TitleTuning (+13 more)

### Community 31 - "system_io"
Cohesion: 0.12
Nodes (3): BunDauPeo.PlayModeTests, BunDauPeo.Playtest, BunDauPeo.Boot

### Community 32 - "WordleGame"
Cohesion: 0.07
Nodes (18): LetterMark, Absent, Correct, Present, WordleGame, Answer, GuessCount, GuessesLeft (+10 more)

### Community 33 - "AndroidBuildTests"
Cohesion: 0.06
Nodes (14): AndroidBuild, BuildKind, DebugApk, ReleaseAab, Config, AndroidSigning, Saved, BuildChecks (+6 more)

### Community 34 - "ServerState"
Cohesion: 0.06
Nodes (18): CommandRun, CommandRunner, HandlerOutcome, ServerContext, ServerHandlers, FragmentCount, GachaHistoryEntry, MissionState (+10 more)

### Community 35 - "GachaServiceTests"
Cohesion: 0.15
Nodes (4): GachaBannerCatalog, GachaServiceTests, Gem, Today

### Community 36 - "FurnitureLayoutTests"
Cohesion: 0.03
Nodes (46): FurnitureCatalog, FurnitureDefinition, BlockHeight, Category, CleaningPerSecond, CoinCost, DecorPoints, Height (+38 more)

### Community 37 - "Image"
Cohesion: 0.05
Nodes (23): InventoryPrefabBuilder, OverlayPrefabBuilder, AccountBoxesPrefabTests, LocalizedTextTests, SceneTextAsserts, TitleBoxesPrefabTests, OverlayPrefabTests, OnlineOverlayView (+15 more)

### Community 39 - "LocalAccountService"
Cohesion: 0.11
Nodes (14): AccountRules, LocalAccountDirectory, LocalAccountService, Available, GoogleAccount, IsLinked, ItchAccount, ItchName (+6 more)

### Community 40 - "ItchAuthorizer.AuthorizeAsync"
Cohesion: 0.08
Nodes (15): IItchAuthorizer, ItchAuthResult, Code, Status, Verifier, ItchAuthStatus, Blocked, Cancelled (+7 more)

### Community 41 - "OnlineStartup"
Cohesion: 0.07
Nodes (18): OnlineStartup, Gate, IsStarted, Restaurant, Session, Sound, Sync, StarConfig (+10 more)

### Community 42 - "TitleDriver.TapToEnter"
Cohesion: 0.15
Nodes (4): TitleDriver, AccountPlayTests, OnlineWaitTests, PerfRestaurantTests

### Community 43 - "GachaView"
Cohesion: 0.11
Nodes (11): GachaPullResult, GachaPullStatus, FreePullUsed, InvalidBanner, NotEnoughCurrency, Offline, Success, UnknownBanner (+3 more)

### Community 44 - "Func"
Cohesion: 0.12
Nodes (7): ClientTooOldException, ServerRequest, IGiftSource, IStateStore, FakeStore, ServerModuleTests, FakeGiftSource

### Community 45 - "MonoBehaviour"
Cohesion: 0.03
Nodes (53): ConnectGameScreen, IsOpen, IconicChip, Guest, HelpButton, IconicIntroPopup, IsOpen, MiniGameLauncher (+45 more)

### Community 46 - "FurnitureShopPanelTests"
Cohesion: 0.07
Nodes (6): FurnitureShopPanelTests, FurnitureStoragePanelTests, FurnitureViewTextTests, FurnitureShopPanel, FurnitureStoragePanel, FurnitureViewText

### Community 47 - "StarService"
Cohesion: 0.11
Nodes (3): StarService, IsConfigValid, StarServiceTests

### Community 48 - "IEnumerable"
Cohesion: 0.14
Nodes (6): IMailSource, LinkAccountMailSource, GiftMailSource, UiFontTests, ListSource, ManySource

### Community 49 - "TestData.Character"
Cohesion: 0.12
Nodes (5): CharacterDefinitionTests, CatalogTests, FurnitureFloorTests, Fixture, TestData

### Community 51 - "CombatRig"
Cohesion: 0.06
Nodes (32): StartBattleResult, Session, Status, CombatServiceTests, CombatRig, Config, Gate, LevelConfig (+24 more)

### Community 52 - "RestaurantConfig"
Cohesion: 0.03
Nodes (64): Catalog, Items, GameDefinition, Id, CustomerDefinition, DisplayName, PatienceSeconds, PayMultiplier (+56 more)

### Community 53 - "FurnitureService"
Cohesion: 0.11
Nodes (16): FurnitureResult, FurnitureService, Catalog, FurnitureStatus, Functional, InvalidPlacement, LevelTooLow, MaxOwned (+8 more)

### Community 54 - "CharacterDefinition"
Cohesion: 0.04
Nodes (38): CharacterDefinition, AuraMax, BasicAttack, BattleSprite, Class, CombatStats, DisplayName, Passive (+30 more)

### Community 55 - "BattleFormation.Assign"
Cohesion: 0.08
Nodes (20): CharacterClass, Assassin, Fighter, Mage, Marksman, Support, Tank, Unset (+12 more)

### Community 56 - "BattleUnit"
Cohesion: 0.05
Nodes (29): BattleHit, Amount, IsHeal, Killed, Target, BattleUnit, Attack, BasicAttack (+21 more)

### Community 59 - "UpgradeServiceTests.Make"
Cohesion: 0.09
Nodes (15): UpgradeLevel, UpgradeBuyResult, UpgradeBuyStatus, InvalidUpgrade, LevelTooLow, MaxLevel, NotEnoughCurrency, Success (+7 more)

### Community 60 - "SoundSettings"
Cohesion: 0.19
Nodes (3): SoundSettings, Muted, AudioTests

### Community 61 - "RestaurantFloorView"
Cohesion: 0.08
Nodes (19): RestaurantFloorViewTests, FloorPart, FloorPartKind, Decor, Dirt, Floor, Grid, LeftYard (+11 more)

### Community 64 - "HubTab"
Cohesion: 0.15
Nodes (8): HubPending, HubTab, Characters, Gacha, Menu, Restaurant, Stages, Story

### Community 65 - "RestaurantSimulation"
Cohesion: 0.10
Nodes (15): RestaurantSimulation, Abandoned, ArrivalHook, ArrivalQuality, ArrivalSlowdown, CoinBonus, Customer, Customers (+7 more)

### Community 66 - "Language"
Cohesion: 0.11
Nodes (9): GameLanguage, Current, Language, En, Vi, GameText, CurrentLanguageSelector, Title (+1 more)

### Community 67 - "AccountBoxes"
Cohesion: 0.17
Nodes (7): AccountBoxes, IsShown, ItchState, Error, Intro, Verifying, Waiting

### Community 69 - "CanvasGroup"
Cohesion: 0.06
Nodes (23): TitleFirstRunSetup, PopupMotionTests, PopupTweenTests, MenuBlocker, RestaurantMenu, IsOpen, PopupMotion, IsOpen (+15 more)

### Community 70 - "UiDriver.Click"
Cohesion: 0.08
Nodes (8): ClickResult, Message, Status, UiDriver, UiDriverTests, MissionsPlayTests, UiDriverPlayTests, CanvasTransform

### Community 71 - "Wallet"
Cohesion: 0.07
Nodes (9): ServerStateApplier, Wallet, CurrencyAmount, CurrencyType, Coin, ExpPotion, Gem, Material (+1 more)

### Community 72 - "ResourceBarView"
Cohesion: 0.13
Nodes (13): ResourceBarView, BarHeight, L, LobbyLeft, Margin, SlotWidth, ResourceSlots, All (+5 more)

### Community 73 - "GameDataBuilderTests.MakeRig"
Cohesion: 0.06
Nodes (30): GameDataBuilder, StageKind, Battle, Story, ServerDataExport, FullOutputPath, MissionCatalog, MissionCounter (+22 more)

### Community 74 - "MiniGameFrame"
Cohesion: 0.08
Nodes (10): MiniGameSession, Game, Paused, MemoryGameScreen, TimerWarning, MiniGameFrame, Finished, InfoText (+2 more)

### Community 75 - "RestaurantProfile"
Cohesion: 0.12
Nodes (18): StaffAssignment, StationRole, Cashier, Cook, Server, RestaurantProfile, ArrivalIntervalMultiplier, CashierSlots (+10 more)

### Community 76 - "ConnectGame"
Cohesion: 0.11
Nodes (9): ConnectGame, CellCount, Cols, PairsLeft, Rows, ShufflesLeft, State, TimeLeft (+1 more)

### Community 77 - "ServerModule"
Cohesion: 0.31
Nodes (3): CloudSaveGiftSource, ServerModule, CloudSaveStateStore

### Community 78 - "GridMath.CellToWorld"
Cohesion: 0.18
Nodes (4): RestaurantSpots, TableCount, WanderCount, RestaurantSpotsWanderTests

### Community 79 - "RestaurantCamera"
Cohesion: 0.09
Nodes (7): RestaurantCamera, Camera, Center, HomePoint, IWorldPointer, Pointer, WorldTouches

### Community 80 - "AffinityService"
Cohesion: 0.07
Nodes (17): IconicCustomerDefinition, GiftFurnitureId, Id, MiniGameId, PayCoin, RewardCoin, RewardPotion, Sprite (+9 more)

### Community 81 - "Action"
Cohesion: 0.14
Nodes (3): EventExtensions, OnlineOverlay, IsShown

### Community 82 - "GameData"
Cohesion: 0.07
Nodes (15): DataHash, CharacterData, GameData, MissionData, NewGameData, RewardData, StageData, StaminaData (+7 more)

### Community 83 - "HubNav"
Cohesion: 0.09
Nodes (11): FullPage, IsOpen, ModeSelectView, HubNav, AnyPageOpen, BarHeight, BarHidden, FullPageOpen (+3 more)

### Community 84 - "UiText.Get"
Cohesion: 0.13
Nodes (3): MenuViewTextTests, UiTextTests, MenuViewText

### Community 85 - "StageProgressServiceTests"
Cohesion: 0.09
Nodes (4): StageProgressService, PendingStoryCount, StageRewardPayload, StageProgressServiceTests

### Community 86 - "BattleSession.EnemyAct"
Cohesion: 0.10
Nodes (15): BattleActionResult, Actor, Hits, NextWaveStarted, Skill, StateAfter, Status, WaveCleared (+7 more)

### Community 87 - "BattleSession"
Cohesion: 0.07
Nodes (25): BattleSession, Allies, Config, Current, Enemies, EntryPaid, IsEnded, RemainingOrder (+17 more)

### Community 88 - "CombatTestData.Stage"
Cohesion: 0.04
Nodes (39): SkillEffect, Damage, Heal, SkillKind, Basic, Skill, Ultimate, SkillTarget (+31 more)

### Community 89 - "IconicConfig"
Cohesion: 0.05
Nodes (34): IconicConfig, AffinityMultipliers, AffinityThresholds, ArrivalFactor, ConnectKinds, ConnectShuffles, ConnectTimePerLevel, ConnectTimeSeconds (+26 more)

### Community 90 - "ChapterDefinition"
Cohesion: 0.09
Nodes (10): ChapterCatalog, ChapterDefinition, MapSprite, MapTint, NodePositions, Number, Part, Stages (+2 more)

### Community 91 - "IconicDirector"
Cohesion: 0.08
Nodes (16): AffinityEntry, IconicDirector, Guests, HasWaiting, IconicGuest, Definition, EatRemaining, Id (+8 more)

### Community 93 - "CharacterLevelService"
Cohesion: 0.16
Nodes (6): CharacterLevelService, IsConfigValid, MaxLevel, CharacterLevelEntry, CharacterLevelServiceTests, CharacterListRowsTests

### Community 95 - "MemoryGame"
Cohesion: 0.15
Nodes (6): MemoryGame, CardCount, State, TimeLeft, TurnsLeft, MemoryGameTests

### Community 96 - "NotifyPopup"
Cohesion: 0.08
Nodes (17): NotifyRuleTests, NotifyPopup, NotifyKind, GiftReward, IconicWaiting, MissionReward, StoryNew, NotifyRule (+9 more)

### Community 97 - "List"
Cohesion: 0.10
Nodes (11): GiftJsonList, GiftClaimPayload, GiftData, GiftListPayload, GiftReward, GiftRow, GiftJson, GiftJsonReward (+3 more)

### Community 98 - "WeatherService"
Cohesion: 0.11
Nodes (11): WeatherState, WeatherService, ArrivalSlowdown, ContinuousMinutes, CurrentChance, IsRaining, NowTicks, RainRemainingSeconds (+3 more)

### Community 99 - "StaminaState"
Cohesion: 0.20
Nodes (3): StaminaState, StaminaRules, StaminaRulesTests

### Community 100 - "RestaurantView"
Cohesion: 0.10
Nodes (11): CustomerBubbleTests, CustomerBubble, CustomerBubbleKind, Food, None, Pay, RestaurantView, Actor (+3 more)

### Community 101 - "CombatConfig"
Cohesion: 0.04
Nodes (39): AuraEvent, Basic, Hit, Skill, CombatConfig, AuraMain, AuraSide, AutoHealBelow (+31 more)

### Community 102 - "CommandGate"
Cohesion: 0.05
Nodes (42): CommandGate, Busy, GiftClaimResult, GiftClaimStatus, AlreadyClaimed, Invalid, NothingToClaim, NotInWindow (+34 more)

### Community 103 - "AudioPlayer"
Cohesion: 0.13
Nodes (5): AudioPlayer, Current, Sound, Unlocked, Wanted

### Community 104 - "FxId"
Cohesion: 0.10
Nodes (20): FxId, CoinBurst, Confetti, Down, GachaRevealLow, GachaRevealMid, GachaRevealTop, Heal (+12 more)

### Community 105 - "MusicTrack"
Cohesion: 0.10
Nodes (11): ISoundPlayer, MusicTrack, Battle, MiniGame, None, Restaurant, Title, NullSoundPlayer (+3 more)

### Community 106 - "GachaPullEntry"
Cohesion: 0.13
Nodes (5): GachaPullEntry, Character, FragmentsGained, IsNew, GachaViewTextTests

### Community 108 - "ScriptedRandom"
Cohesion: 0.09
Nodes (8): BannerData, GachaRules, GachaRulesTests, HandlerGachaTests, IconicSeatsTests, ScriptedRandom, Calls, ThrowingRandom

### Community 109 - "GachaRevealSequence"
Cohesion: 0.26
Nodes (7): GachaRevealSequenceTests, GachaRevealSequence, CanSkipAll, Current, RevealStep, EntryIndex, Kind

### Community 110 - "StoryHubView"
Cohesion: 0.16
Nodes (3): StoryHubView, InHub, StoryTabDot

### Community 111 - "BackgroundPlay.Restore"
Cohesion: 0.18
Nodes (4): BackgroundPlay, BootScenePlayMode, LanguageReset, BackgroundPlayTests

### Community 112 - "FurnitureServiceTests.Make"
Cohesion: 0.14
Nodes (5): FurnitureOwned, FurniturePlacement, FurnitureState, FurnitureServiceTests, Fixture

### Community 114 - "CustomerSnapshot"
Cohesion: 0.09
Nodes (22): CustomerSnapshot, Definition, Dish, Id, PatienceRemaining, State, TableIndex, CustomerState (+14 more)

### Community 116 - "CharacterListRow"
Cohesion: 0.12
Nodes (16): CharacterIconInfo, Level, Name, Stars, CharacterListRow, CanLevelUp, CanStarUp, Character (+8 more)

### Community 117 - "ScreenCapture1080.Capture"
Cohesion: 0.17
Nodes (3): ScreenCapture1080, PlaytestKitPlayTests, ItchPlayTests

### Community 119 - "CombatService"
Cohesion: 0.06
Nodes (13): CombatService, AutoEnabled, Chapters, Config, Current, FastEnabled, IsPlayerAtMaxLevel, IsRunning (+5 more)

### Community 120 - "GachaBannerDefinition"
Cohesion: 0.15
Nodes (11): GachaBannerDefinition, Characters, DuplicateFragments, FreePullDaily, GuaranteeSrInTen, RarityWeights, SingleCost, SsrPityThreshold (+3 more)

### Community 121 - "StageMapView"
Cohesion: 0.13
Nodes (10): ChapterService, Catalog, Count, HasChapters, HasStages, StageStatus, Available, Cleared (+2 more)

### Community 122 - "TitleFirstRunPlayTests"
Cohesion: 0.28
Nodes (3): TitleFirstRunPlayTests, TitleRelaunch, FirstRunBox

### Community 123 - "Rarity"
Cohesion: 0.12
Nodes (7): Rarity, R, SR, SSR, GachaHistoryRow, GachaHistoryPopup, GachaViewText

### Community 125 - "TearDown"
Cohesion: 0.06
Nodes (3): DevSettingsTests, ServiceLocatorTests, GameLanguageTests

### Community 128 - "HardcodedTextTests"
Cohesion: 0.13
Nodes (3): ServiceLocator, UiTuningTests, HardcodedTextTests

### Community 129 - "CharactersSceneTests"
Cohesion: 0.22
Nodes (3): CharactersSceneTests, DetailRoot, Popup

### Community 130 - "StoryScript"
Cohesion: 0.12
Nodes (9): StoryPlayback, Current, Finished, Index, StoryScript, Count, Line, this[] (+1 more)

### Community 131 - "EnterStageStatus"
Cohesion: 0.08
Nodes (18): EnterStageResult, Saved, Session, StaminaSpent, Status, EnterStageStatus, BattleInProgress, EmptyTeam (+10 more)

### Community 132 - "ArtPickupTests"
Cohesion: 0.14
Nodes (4): ArtLookup, UiArt, ArtPickupTests, UiArtKeepTint

### Community 133 - "Scene"
Cohesion: 0.13
Nodes (4): CharactersListLayoutTests, GachaSceneTests, GachaTotalView, FitWidthScale

### Community 134 - "TitleView"
Cohesion: 0.10
Nodes (3): TitleEntryRuleTests, TitleEntryRule, TitleView

### Community 135 - "CharacterListPrefs"
Cohesion: 0.15
Nodes (5): CharacterListPrefs, CharacterListSettings, Prefs, CharacterListFilterPopup, IsOpen

### Community 136 - "UiFxBurst"
Cohesion: 0.17
Nodes (7): FxAndCueTests, IFxPlayable, UiFxBurst, HasAllReferences, IsPlaying, Lifetime, PartCount

### Community 137 - "ItchBrowser"
Cohesion: 0.12
Nodes (4): IItchBrowser, Pkce, ItchBrowser, FakeBrowser

### Community 138 - "ItchCloud.cs"
Cohesion: 0.15
Nodes (5): BunDauPeoServer.Tests, BunDauPeoServer, GiftJsonParser, ModuleSetup, ServerStateJsonSample

### Community 139 - "CharactersView"
Cohesion: 0.09
Nodes (12): LevelUpResult, LevelUpStatus, AtPlayerLevel, InvalidConfig, NotEnoughCoin, NotEnoughPotion, NotOwned, Success (+4 more)

### Community 142 - "GridMath.CellToWorld"
Cohesion: 0.15
Nodes (6): GridMath, FloorBounds, RestaurantBounds, DoorSpot, GridMathTests, RestaurantCameraSizeTests

### Community 144 - "HubNavTests"
Cohesion: 0.16
Nodes (6): HubNavTests, FakeOverlay, IsOpen, FakeHubPage, IsOpen, IHubOverlay

### Community 145 - "ResourceBarRule.For"
Cohesion: 0.16
Nodes (5): ResourceBarRuleTests, FakeResourcePage, IsOpen, Slots, ResourceBarRule

### Community 146 - "PlaceControllerTests"
Cohesion: 0.10
Nodes (9): PlaceControllerTests, PlaceMode, Active, CanStore, DraftCell, DraftRotation, DraftValid, Dragging (+1 more)

### Community 148 - "QualityEffect"
Cohesion: 0.17
Nodes (8): QualityEffect, ArrivalInterval, CoinBonus, Patience, PotionChance, QualityTier, Effect, QualityEffectTests

### Community 149 - "PlayerLevelService"
Cohesion: 0.12
Nodes (10): PlayerLevelService, DemoCapNoticePending, Exp, ExpToNext, IsConfigValid, IsMaxLevel, Level, LevelUpPopupViewTests (+2 more)

### Community 150 - "IEventWorld"
Cohesion: 0.21
Nodes (4): IEventWorld, CoinsPerSecond, FakeWorld, CoinsPerSecond

### Community 151 - "AccountBoxesView"
Cohesion: 0.09
Nodes (31): AccountBoxesPrefabBuilder, AccountBoxesView, Choose, ChooseCancel, ChooseNote, ChooseTitle, Confirm, ConfirmCancel (+23 more)

### Community 152 - "AudioFolderImporter"
Cohesion: 0.17
Nodes (7): AudioFolderImporter, Kind, Music, None, Sfx, RestaurantArtImporter, UiArtImporter

### Community 153 - "HubNavState"
Cohesion: 0.23
Nodes (5): HubNavStateTests, HubNavState, Current, Highlighted, MenuOpen

### Community 154 - "Test"
Cohesion: 0.04
Nodes (13): WeatherCurve, ServerProtocolTests, CharacterDetailNavTests, ChapterServiceTests, StaminaServiceTests, GameBootstrapSavePathTests, GachaRevealAssetTests, HygieneTests (+5 more)

### Community 155 - "UpgradeEffect"
Cohesion: 0.15
Nodes (12): UpgradeEffect, ArrivalInterval, CashierSlots, CashierSpeed, CookSlots, CookSpeed, DishPrice, MenuDishes (+4 more)

### Community 156 - "MailPage"
Cohesion: 0.09
Nodes (5): GiftFormatTests, GiftFormat, MailPage, IsOpen, Row

### Community 157 - "HygieneModel"
Cohesion: 0.15
Nodes (5): EventWorld, CoinsPerSecond, HygieneModel, Dirt, Score

### Community 158 - "RestaurantTestData.Upgrade"
Cohesion: 0.14
Nodes (8): UpgradeDefinition, Effect, Icon, Levels, MaxLevel, UpgradeLevelDef, StationUpgradeLabelTests, UpgradeDefinitionTests

### Community 159 - "EventDirector"
Cohesion: 0.17
Nodes (5): EventDirector, Active, ArrivalFactor, PatienceFactor, EventGuestTests

### Community 161 - "RestaurantQuality"
Cohesion: 0.31
Nodes (8): RestaurantQuality, Attendance, DayCredits, FastService, Hygiene, IsRaining, Stars, TodaySeconds

### Community 164 - "WalkPose"
Cohesion: 0.13
Nodes (12): WalkPoseTests, WalkPose, BounceLiftPx, BouncePerSecond, BreatheAmount, BreathePerSecond, LiftPx, SquashAmount (+4 more)

### Community 165 - "IEnumerable"
Cohesion: 0.17
Nodes (4): MailItem, MailRule, MailService, MailRuleTests

### Community 166 - "IconicGuestState"
Cohesion: 0.50
Nodes (4): IconicGuestState, Eating, Playing, Waiting

### Community 167 - "UiText.Format"
Cohesion: 0.06
Nodes (11): AfkReport, AbsenceSeconds, Capped, Coins, Potions, Saved, IncomeEstimate, CoinsPerSecond (+3 more)

### Community 169 - "RestaurantHierarchy"
Cohesion: 0.16
Nodes (3): RestaurantHierarchy, FxSpotDef, RestaurantHierarchyTests

### Community 171 - "FxBank"
Cohesion: 0.19
Nodes (5): FxBuilder, Spec, FxBank, Slot, Slots

### Community 172 - "MailAction"
Cohesion: 0.50
Nodes (4): MailAction, ClaimGift, LinkAccount, None

### Community 173 - "FurnitureWorldView"
Cohesion: 0.23
Nodes (4): FurnitureWorldView, FurnitureArt, Spots, WorldAnchor

### Community 174 - "FakeSeats"
Cohesion: 0.20
Nodes (6): IIconicSeats, FreeTables, FakeSeats, Free, FreeTables, Released

### Community 176 - "PlayerProfile"
Cohesion: 0.08
Nodes (14): NameChangeRule, RenameResult, Empty, Locked, Ok, SaveFailed, PlayerProfile, AvatarId (+6 more)

### Community 177 - "IconicConfig.cs"
Cohesion: 0.17
Nodes (14): EventChoice, EventChoiceKind, Free, Ignore, Paid, EventDefinition, EventEffect, ArrivalSlow (+6 more)

### Community 178 - "LevelConfig"
Cohesion: 0.08
Nodes (15): LevelConfig, AfkCoinPerPotion, CoinPerTargetLevel, ExpBase, ExpPerLevel, LevelUpRewardCoinPerLevel, LevelUpRewardPotion, MaxPlayerLevel (+7 more)

### Community 179 - "AccountFlowTests"
Cohesion: 0.16
Nodes (7): AccountSwitcher, AccountFlowTests, ItchAccountTests, AccountFlow, Account, FinishAfterLink, NeedsLoseWarning

### Community 180 - "IMiniGame"
Cohesion: 0.14
Nodes (10): IMiniGame, State, TimeLeft, MiniGameResult, Win, Result, MiniGameState, Lose (+2 more)

### Community 183 - "ProfilePopup"
Cohesion: 0.03
Nodes (32): AccountButtonLabel, LevelUpPopupView, IsOpen, IsOpen, IsOpen, IsOpen, IsOpen, ProfilePopup (+24 more)

### Community 188 - "ScriptableObject"
Cohesion: 0.17
Nodes (14): BattlePalette, DevPalette, GachaPalette, HubPalette, MiniGamesPalette, RestaurantPalette, UiPalette, Battle (+6 more)

### Community 189 - "CharacterSortKey"
Cohesion: 0.33
Nodes (6): CharacterSortKey, Acquired, Level, Name, Rarity, Upgradable

### Community 190 - "ClickStatus"
Cohesion: 0.33
Nodes (6): ClickStatus, Ambiguous, Blocked, Clicked, NotFound, NotInteractable

### Community 191 - "HubGoto"
Cohesion: 0.25
Nodes (8): HubGoto, Afk, Characters, Gacha, None, Profile, Stages, Upgrade

### Community 193 - "UgsErrorsTests"
Cohesion: 0.19
Nodes (3): IGoogleTokenProvider, UgsErrorsTests, FakeGoogle

### Community 194 - "OnlineStartup.Build"
Cohesion: 0.33
Nodes (5): StaminaService, Current, Max, RegenTicks, SecondsToNext

### Community 196 - "ChapterStatus"
Cohesion: 0.40
Nodes (5): ChapterStatus, Available, Cleared, Locked, Unknown

### Community 197 - "RevealStepKind"
Cohesion: 0.40
Nodes (5): RevealStepKind, CommonCutscene, LegendaryCutscene, Reveal, Total

### Community 198 - "CastPanel.Rebuild"
Cohesion: 0.20
Nodes (5): CastPanelRows, CastToggle, Added, Full, Removed

### Community 199 - "StartBattleStatus"
Cohesion: 0.29
Nodes (7): StartBattleStatus, EmptyTeam, InvalidCharacter, InvalidConfig, NotBattle, Success, UnknownStage

### Community 201 - "StageCompleteResult"
Cohesion: 0.07
Nodes (25): StageCompleteResult, FirstClear, Rewards, Saved, StaminaSpent, Status, StageCompleteStatus, AlreadyClaimed (+17 more)

### Community 202 - "ArrivalKind"
Cohesion: 0.29
Nodes (5): ArrivalKind, Event, Iconic, Regular, ArrivalRoll

### Community 203 - "HubNavResult"
Cohesion: 0.50
Nodes (4): HubNavResult, Changed, ComingSoon, MenuOpened

### Community 204 - "HashSet"
Cohesion: 0.14
Nodes (4): WordleWords, IconicDataTests, TableKeys, Ui

### Community 207 - "MissionButtonState"
Cohesion: 0.29
Nodes (7): MissionButtonState, Claim, Claimed, Goto, Locked, Missed, NotYet

### Community 208 - "EventPopup"
Cohesion: 0.24
Nodes (4): ActiveEvent, Definition, Remaining, EventPopup

### Community 210 - "SoundBank"
Cohesion: 0.29
Nodes (5): SoundBank, Cues, CueSlot, Tracks, TrackSlot

### Community 211 - "FurniturePopupBase"
Cohesion: 0.10
Nodes (12): FurniturePopupBase, Cards, Filter, IsOpen, Items, Page, PageCount, PageOffset (+4 more)

### Community 212 - "BunDauPeoServer.Tests"
Cohesion: 0.24
Nodes (10): net9.0, Com.Unity.Services.CloudCode.Apis (0.0.27), Com.Unity.Services.CloudCode.Core (0.0.7), Microsoft.NET.Test.Sdk (17.12.0), NUnit (4.2.2), NUnit3TestAdapter (4.6.0), BunDauPeoServer, net8.0 (+2 more)

### Community 214 - "AccountStatus"
Cohesion: 0.17
Nodes (12): AccountStatus, Blocked, Cancelled, Conflict, Failed, Offline, Ok, TimedOut (+4 more)

### Community 218 - "ActionAvailability"
Cohesion: 0.29
Nodes (7): ActionAvailability, Available, Ended, NoSuchSkill, NotEnoughEnergy, NotYourTurn, OnCooldown

### Community 220 - "AudioPrefs"
Cohesion: 0.23
Nodes (5): AudioBus, Music, Sfx, AudioPrefs, Prefs

### Community 224 - "TeamEntryStatus"
Cohesion: 0.40
Nodes (5): TeamEntryStatus, Empty, NeedsConfirm, Ready, TooMany

### Community 228 - "FxHooks"
Cohesion: 0.28
Nodes (5): FurnitureAction, Bought, PickedUp, Placed, FxHooks

### Community 232 - "QualityCategory"
Cohesion: 0.10
Nodes (15): QualityCategory, Attendance, BadWeather, Decor, Drinks, Entertainment, FastService, Hygiene (+7 more)

### Community 237 - "StarUpStatus"
Cohesion: 0.22
Nodes (8): StarUpStatus, InvalidConfig, MaxStars, NotEnoughFragments, NotOwned, Offline, Success, Unknown

## Knowledge Gaps
- **1281 isolated node(s):** `IsConfigured`, `Button`, `IsOpen`, `Slots`, `IsOpen` (+1276 more)
  These have ≤1 connection - possible missing edges. (Counts symbols only; 1549 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **49 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `RestaurantService` connect `RestaurantService` to `BunDauPeo.Core`, `MonoBehaviour`, `RestaurantServiceTests.Make`, `PlaceController`, `StoryUnlockPresenter`, `FurnitureUiRig`, `AfkServiceTests`, `Roster`, `IEnumerator`, `PlayerSave`, `CloudSync`, `MissionService`, `OnlineStartup`, `TitleDriver.TapToEnter`, `Func`, `MonoBehaviour`, `RestaurantConfig`, `FurnitureService`, `UpgradeServiceTests.Make`, `RestaurantFloorView`, `RestaurantSimulation`, `Wallet`, `MiniGameFrame`, `RestaurantProfile`, `RestaurantCamera`, `AffinityService`, `HubNav`, `IconicDirector`, `NotifyPopup`, `WeatherService`, `RestaurantView`, `ScriptedRandom`, `StoryHubView`, `CombatService`, `HubNavTests`, `PlayerLevelService`, `HygieneModel`, `EventDirector`, `IconicWorldView`, `RestaurantQuality`, `UiText.Format`, `FurnitureWorldView`, `FxSpotPlayTests.FxSpots_PlayInsideTheirScreen`, `LevelConfig`, `ProfilePopup`, `EventPopup`, `FurniturePopupBase`, `RestaurantHud`, `FxHooks`?**
  _High betweenness centrality (0.032) - this node is a cross-community bridge._
- **What connects `IsConfigured`, `Button`, `IsOpen` to the rest of the system?**
  _1281 weakly-connected nodes found - possible missing edges._
- **Should `BunDauPeo.Core` be split into smaller, more focused modules?**
  _Cohesion score 0.02846317783566185 - nodes in this community are weakly interconnected._
- **Why does `PlayerSave` connect `PlayerSave` to `BunDauPeo.Core`, `RestaurantServiceTests.Make`, `FurnitureUiRig`, `Task`, `AfkServiceTests`, `Roster`, `IEnumerator`, `RestaurantService`, `CloudSync`, `GameSession`, `MissionService`, `ServerState`, `GachaServiceTests`, `FurnitureLayoutTests`, `OnlineStartup`, `GachaView`, `StarService`, `IEnumerable`, `TestData.Character`, `CombatRig`, `FurnitureService`, `CharacterDefinition`, `UpgradeServiceTests.Make`, `SoundSettings`, `RestaurantQuality`, `ScriptedRandom`, `RestaurantSimulation`, `Wallet`, `RestaurantProfile`, `AffinityService`, `StageProgressServiceTests`, `CombatTestData.Stage`, `IconicConfig`, `IconicDirector`, `CharacterLevelService`, `List`, `WeatherService`, `StaminaState`, `CommandGate`, `FurnitureServiceTests.Make`, `RestaurantWorldSceneTests`, `TearDown`, `CharactersSceneTests`, `CharacterListPrefs`, `IncomeCalculatorTests.Staffed`, `PlayerLevelService`, `Test`, `UpgradeEffect`, `HygieneModel`, `RestaurantQuality`, `IEnumerable`, `LevelConfig`, `AccountFlowTests`, `OnlineStartup.Build`, `CharacterListFilterTests`, `AudioPrefs`?**
  _High betweenness centrality (0.030) - this node is a cross-community bridge._
- **Should `MonoBehaviour` be split into smaller, more focused modules?**
  _Cohesion score 0.03773584905660377 - nodes in this community are weakly interconnected._
- **Why does `RestaurantConfig` connect `RestaurantConfig` to `BunDauPeo.Core`, `RestaurantServiceTests.Make`, `TestData.Edit`, `Task`, `AfkServiceTests`, `IEnumerator`, `RestaurantService`, `FurnitureLayoutTests`, `OnlineStartup`, `UpgradeServiceTests.Make`, `RestaurantQuality`, `ScriptedRandom`, `RestaurantSimulation`, `RestaurantProfile`, `RestaurantCamera`, `Action`, `IconicConfig`, `WeatherService`, `ScriptedRandom`, `FurnitureServiceTests.Make`, `RestaurantWorldSceneTests`, `IncomeCalculatorTests.Staffed`, `GridMath.CellToWorld`, `PlaceControllerTests`, `QualityEffect`, `Test`, `UpgradeEffect`, `HygieneModel`, `RestaurantQuality`?**
  _High betweenness centrality (0.027) - this node is a cross-community bridge._
- **Should `RectTransform` be split into smaller, more focused modules?**
  _Cohesion score 0.06079330277058003 - nodes in this community are weakly interconnected._