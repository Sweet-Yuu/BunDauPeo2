# D-023 — Sắp xếp Hierarchy scene Quán (`Restaurant.unity`) + hiệu ứng theo màn

> **Trạng thái:** user duyệt 2026-12-18 (kênh 🎨). Kế hoạch: [2026-12-17-restaurant-hierarchy.md](../plans/2026-12-17-restaurant-hierarchy.md).
> **Quyết định gốc:** [D-023](../../decisions/decisions.md). Luồng: [hierarchy.md](../../studio/streams/hierarchy.md).

## 1. Mục tiêu

- Hierarchy của `Restaurant.unity` dễ chỉnh: `Canvas` từ 62 dòng phẳng còn **9 nhóm**; 25 màn thành prefab riêng, sửa trong Prefab Mode; mỗi màn chỉ còn 1 dòng (cặp `XRoot`/`X` lồng lại).
- **Phần sắp xếp (mục 2–7): người chơi không thấy khác gì.** Thứ tự vẽ, vị trí, màu, chữ, tham chiếu Inspector giữ nguyên.
- **Phần hiệu ứng (mục 8, user thêm 2026-12-18):** hiệu ứng là con của màn, tự chạy khi hiện, chỉ đè màn đó. Thêm hiệu ứng mới không cần sửa code. Đây là thay đổi người chơi **có** thấy (ví dụ mưa không còn rơi lên trang Gacha).
- Ngoài phạm vi: `Battle.unity` (làm sau Combat 2 Task 6), `Title`, `Boot`, `World` (mục 5), luật chơi, hình, bố cục.

## 2. User chốt (2026-12-18, kênh 🎨)

| # | Câu hỏi | User chọn |
|---|---|---|
| 1 | Chỗ gốc để sửa giao diện Quán sau khi tách | **Scene + prefab, sửa trong Unity.** Gỡ menu `Rebuild Restaurant Scene`. User nói thêm: dựng lại làm mất thanh điều hướng cũng không sao, user sẽ chỉnh lại. Cách chuyển bằng script vẫn giữ được thanh điều hướng, nên không cần quay về bản cũ. |
| 2 | Chia nhóm `Canvas` | **9 nhóm theo lớp vẽ, không dời object nào** (6 nhóm theo loại thì phải đổi lớp vẽ của ~6 object). |
| 2b | Hiệu ứng | **Gộp vào D-023**, không hard code: *"hiệu ứng là con của màn, tự chạy khi hiện"*, theo SOLID khi cần. Áp nguyên tắc này cho phần khác của dự án **sau**: chỉ ghi spec (mục 10) và báo 👑, user yêu cầu mới làm. |
| 3 | Mức tách prefab | **25 màn thành prefab; HUD ở lại scene.** Hộp con trong trang đi chung prefab của trang đó. |

## 3. Hiện trạng (đo 2026-12-18 từ file scene)

`Restaurant.unity`: 2993 GameObject. Gốc: `Main Camera`, `EventSystem`, `Canvas` (1789), `World` (1202).

`Canvas` có 62 con nằm phẳng, đánh số theo thứ tự vẽ (số nhỏ vẽ dưới); `[n]` là số object bên trong:

```
 1 WorldDrag [11]                       32 StageMapPanel_PH_1920x1080 (off) [254]
 2 FloatLayer [18]                      33 GachaPanel_PH_1920x1080 (off) [89]
 3 RestaurantView [1]                   34 StoryPanel (off) [254]
 4 WeatherTint_PH (off) [1]             35 ResourceBarView [1]
 5 LobbyHud [53]                        36 ResourceBar_PH_700x76 [20]
 6 WeatherView [1]                      37 MenuPanel_PH_1920x1080 (off) [59]
 7 RestaurantHud [1]                    38 NotifyBtn_PH_110x100 [3]
 8 BuildRow_PH_660x110 (off) [7]        39 HubNav [1]
 9 CastPanelRoot (off) [15]             40 NavBar_PH_1920x120 [15]
10 CastPanel [1]                        41 ComingSoonToast (off) [2]
11 UpgradePanelRoot (off) [18]          42 NotifyPopup (off) [17]
12 UpgradeTestPanel [1]                 43 ProfilePopup (off) [42]
13 StoryPlayerRoot (off) [7]            44 AfkPopupRoot (off) [9]
14 StoryPlayerPopup [1]                 45 AfkPopup [1]
15 GuestProfileRoot (off) [43]          46 LevelUpPopupRoot (off) [6]
16 GuestProfilePage [1]                 47 LevelUpPopup [1]
17 MissionsPageRoot (off) [48]          48 MemoryGameRoot (off) [52]
18 MissionsPage [1]                     49 MemoryGameScreen [1]
19 MailPageRoot (off) [38]              50 ConnectGameScreen [1]
20 MailPage [1]                         51 ConnectGameRoot (off) [124]
21 QualityPopupRoot (off) [81]          52 WordleGameScreen [1]
22 QualityPopup [1]                     53 WordleGameRoot (off) [138]
23 PlaceInfoPanel_PH_380x240 (off) [2]  54 MiniGameLauncher [1]
24 PlaceControls_PH (off) [9]           55 IconicIntroRoot (off) [16]
25 HudToggleButton_PH_90x90 [3]         56 IconicIntroPopup [1]
26 FurnitureShopRoot (off) [51]         57 EventPopupRoot (off) [12]
27 FurnitureShopPanel [1]               58 EventPopup [1]
28 FurnitureStorageRoot (off) [40]      59 IconicWorldView [1]
29 FurnitureStoragePanel [1]            60 StoryUnlockRoot (off) [13]
30 CharactersPanel_PH_1920x1080 (off)   61 StoryUnlockPresenter [1]
31 ModeSelectPanel_PH_1920x1080 (off)   62 FxLayer [1]
```

- **Vì sao có cặp `XRoot`/`X`:** `XRoot` chứa hình và tắt khi màn đóng; script nằm ở `X` (anh em, luôn bật) để còn nghe sự kiện và tự mở màn. Script đặt lên object đang tắt thì không chạy `Awake`/`OnEnable`.
- **Code dựng scene:** `RestaurantSceneBuilder` (1298 dòng) cùng `NavBarBuilder`, `GachaSceneBuilder`, `CharactersSceneBuilder`, `StageSelectSceneBuilder`, `IconicSceneBuilder`, `StorySceneBuilder`, `MissionsPageBuilder`, `MailPageBuilder`. Menu `Rebuild Restaurant Scene` tạo scene mới rồi lưu đè. User đã chỉnh thanh điều hướng thẳng trong scene (`f04d3f9`), nên từ đó scene thực tế đã là nơi sửa.
- **Prefab đang có trong scene:** `CommonSummon`, `LegendarySummon` (trong `GachaPanel`).

## 4. Cây mới

### 4.1 Quy tắc

- **Giữ nguyên thứ tự vẽ:** đi theo chiều sâu (cha trước, con theo thứ tự), danh sách mọi object có hình phải **y hệt trước**. Nhóm chỉ gom những object **liền nhau** trong thứ tự cũ.
- **Nhóm** là `RectTransform` rỗng, phủ kín cha: anchor (0,0)–(1,1), offset 0, scale 1, pivot (0.5,0.5). Không `Image`, không `Canvas`, không `CanvasGroup`, không script. Vì phủ kín và không có hình nên con của nhóm hiện y như khi nằm thẳng trong `Canvas`.
- **Lồng cặp:** `X` (script, luôn bật) thành cha; `XRoot` thành con duy nhất của `X`, giữ tên và giá trị `RectTransform` cũ. Trước khi lồng, `X` được đặt phủ kín như nhóm (hiện `X` là 100×100 giữa màn, không có hình nên đổi cỡ không ảnh hưởng gì). Kết quả: mỗi màn 1 dòng trong Hierarchy.
- **Tên:** giữ mọi tên đang có. Test và `PlaytestTools.ClickButton` tìm theo tên (luật đã ghi ở [unity-workflow](../../guides/unity-workflow.md) mục "UI và hình tạm"). Tên mới chỉ dùng cho: nhóm (tiếng Anh, PascalCase, không `_PH` vì không có hình); điểm hiệu ứng `Fx<Lúc>Spot` (mục 8); file prefab trùng tên object gốc của prefab (Unity bắt gốc prefab trùng tên file).
- Object chỉ chứa script (`RestaurantView`, `WeatherView`, `RestaurantHud`, `MiniGameLauncher`, `IconicWorldView`) nằm lại đúng chỗ trong nhóm của nó. Không có hình nên chỗ của chúng không ảnh hưởng thứ tự vẽ.

### 4.2 Sơ đồ (★ = prefab, ◆ = điểm hiệu ứng mới ở mục 8)

```
Restaurant.unity
├─ Main Camera
├─ EventSystem
├─ Canvas                               (HudScale; giữ nguyên)
│  ├─ Hud                               lớp 1: quán, luôn hiện ở Lobby
│  │  ├─ WorldDrag
│  │  ├─ FloatLayer   (FloatOrigin ◆FxCoinSpot, FloatText0–7, IconicChip)
│  │  ├─ RestaurantView
│  │  ├─ WeatherTint_PH          ◆FxRainSpot (con)
│  │  ├─ LobbyHud
│  │  ├─ WeatherView
│  │  ├─ RestaurantHud
│  │  ├─ BuildRow_PH_660x110     (thanh Xây; đứng liền sau HUD trong thứ tự cũ)
│  │  └─ ◆FxIconicArriveSpot
│  ├─ Panels                            lớp 2: bảng mở từ Quán, vẽ dưới các trang và thanh
│  │  ├─ ★CastPanel            └ CastPanelRoot
│  │  ├─ ★UpgradeTestPanel     └ UpgradePanelRoot      (◆FxUpgradeSpot trong Box)
│  │  ├─ ★StoryPlayerPopup     └ StoryPlayerRoot
│  │  ├─ ★GuestProfilePage     └ GuestProfileRoot
│  │  ├─ ★MissionsPage         └ MissionsPageRoot      (kèm StaminaCapConfirm)
│  │  ├─ ★MailPage             └ MailPageRoot
│  │  └─ ★QualityPopup         └ QualityPopupRoot
│  ├─ Build                             lớp 3: chế độ Xây
│  │  ├─ PlaceInfoPanel_PH_380x240
│  │  ├─ PlaceControls_PH
│  │  ├─ HudToggleButton_PH_90x90       (nút con mắt; do PlaceController bật/tắt)
│  │  ├─ ★FurnitureShopPanel    └ FurnitureShopRoot
│  │  ├─ ★FurnitureStoragePanel └ FurnitureStorageRoot
│  │  └─ ◆FxPlacePuffSpot
│  ├─ Pages                             lớp 4: trang kín màn mở từ thanh dưới
│  │  ├─ ★CharactersPanel_PH_1920x1080  (kèm FilterPopup, Detail)
│  │  ├─ ★ModeSelectPanel_PH_1920x1080
│  │  ├─ ★StageMapPanel_PH_1920x1080    (kèm StageInfo, TeamSelect, StoryPlaceholder)
│  │  ├─ ★GachaPanel_PH_1920x1080       (kèm History, Reveal ◆×3, Total; lồng CommonSummon/LegendarySummon)
│  │  └─ ★StoryPanel
│  ├─ TopBar                            lớp 5: thanh trên các trang
│  │  ├─ ResourceBarView       └ ResourceBar_PH_700x76
│  │  ├─ ★MenuPanel_PH_1920x1080        (kèm ResetConfirm, DeleteAccount, ItchLogout…)
│  │  ├─ NotifyBtn_PH_110x100
│  │  ├─ HubNav                └ NavBar_PH_1920x120   (thanh của user, giữ nguyên)
│  │  └─ ComingSoonToast
│  ├─ Popups                            lớp 6: hộp vẽ trên thanh
│  │  ├─ ★NotifyPopup
│  │  ├─ ★ProfilePopup
│  │  ├─ ★AfkPopup             └ AfkPopupRoot
│  │  └─ ★LevelUpPopup         └ LevelUpPopupRoot      (◆FxLevelUpSpot trong hộp)
│  ├─ MiniGames                         lớp 7
│  │  ├─ ★MemoryGameScreen     └ MemoryGameRoot        (◆FxWinSpot)
│  │  ├─ ★ConnectGameScreen    └ ConnectGameRoot       (◆FxWinSpot)
│  │  ├─ ★WordleGameScreen     └ WordleGameRoot        (◆FxWinSpot)
│  │  └─ MiniGameLauncher
│  ├─ Alerts                            lớp 8: hộp tự bật theo sự kiện, đè cả mini game
│  │  ├─ ★IconicIntroPopup     └ IconicIntroRoot
│  │  ├─ ★EventPopup           └ EventPopupRoot
│  │  ├─ IconicWorldView
│  │  └─ ★StoryUnlockPresenter └ StoryUnlockRoot      (◆FxStoryUnlockSpot trong hộp)
│  └─ FxLayer                           (giữ cho rung Shake và FxHooks; mục 8.4)
└─ World                                (giữ nguyên, mục 5)
```

Ánh xạ số cũ → nhóm: `Hud` 1–8, `Panels` 9–22, `Build` 23–29, `Pages` 30–34, `TopBar` 35–41, `Popups` 42–47, `MiniGames` 48–54, `Alerts` 55–61, `FxLayer` 62. Nhóm nào cũng liền nhau trong thứ tự cũ, nên không object nào đổi lớp vẽ. Hai chỗ trông "lạc nhóm" là do thứ tự cũ, giữ nguyên có chủ ý:
- `BuildRow` nằm trong `Hud`: thứ tự cũ là ngay sau `RestaurantHud`, trước các bảng.
- Nút con mắt nằm trong `Build`: thứ tự cũ là giữa `PlaceControls` và Cửa hàng đồ. Nó do `PlaceController` điều khiển, giống các object khác trong nhóm.

### 4.3 25 prefab

Thư mục: `Assets/_Project/UI/Prefabs/new/Restaurant/<Nhóm>/<Tên gốc>.prefab`.

| Nhóm | Prefab (gốc = tên file) |
|---|---|
| Panels (7) | `CastPanel`, `UpgradeTestPanel`, `StoryPlayerPopup`, `GuestProfilePage`, `MissionsPage`, `MailPage`, `QualityPopup` |
| Build (2) | `FurnitureShopPanel`, `FurnitureStoragePanel` |
| Pages (5) | `CharactersPanel_PH_1920x1080`, `ModeSelectPanel_PH_1920x1080`, `StageMapPanel_PH_1920x1080`, `GachaPanel_PH_1920x1080`, `StoryPanel` |
| TopBar (1) | `MenuPanel_PH_1920x1080` |
| Popups (4) | `NotifyPopup`, `ProfilePopup`, `AfkPopup`, `LevelUpPopup` |
| MiniGames (3) | `MemoryGameScreen`, `ConnectGameScreen`, `WordleGameScreen` |
| Alerts (3) | `IconicIntroPopup`, `EventPopup`, `StoryUnlockPresenter` |

Ở lại scene, không thành prefab: mọi thứ trong `Hud`, `PlaceInfoPanel`, `PlaceControls`, nút con mắt, `ResourceBar`, `NotifyBtn`, `HubNav`/`NavBar`, `ComingSoonToast`, `MiniGameLauncher`, `IconicWorldView`, `FxLayer`, `World`.

## 5. `World` giữ nguyên

`World` (1202 object; `FloorSurface_PH_tiles` 533, `BuildGrid_PH_tiles` 503) đã gọn trong cha, không thuộc `Canvas`, không có lý do đổi. Không làm gì.

## 6. Giữ thứ tự vẽ, tham chiếu Inspector và phần của user

### 6.1 Cách chuyển

Chuyển bằng một **hàm Editor chạy lại được** (L-079) trên scene đang có. **Không** dựng lại scene từ code. Ba bước, mỗi bước lưu scene và kiểm riêng:

1. **Nhóm:** tạo 9 nhóm; chuyển con của `Canvas` vào nhóm theo đúng thứ tự cũ (`SetParent(nhóm, worldPositionStays: false)`; nhóm phủ kín nên giá trị cục bộ không đổi). Object đã nằm trong nhóm thì bỏ qua.
2. **Lồng cặp:** với 19 cặp (17 cặp ★ + `ResourceBarView`/`ResourceBar_PH`, `HubNav`/`NavBar_PH`), đặt `X` phủ kín rồi chuyển `XRoot` vào làm con của `X`. Cặp đã lồng thì bỏ qua.
3. **Prefab:** `PrefabUtility.SaveAsPrefabAssetAndConnect` cho 25 màn. Đã là prefab instance thì bỏ qua.

Hàm từ chối chạy (trả `ERROR:`) khi scene đang mở có thay đổi chưa lưu, để không làm mất phần user đang chỉnh trong Editor.

### 6.2 Tham chiếu Inspector

Đo từ file scene: 25 màn có **36 ô tham chiếu trỏ ra ngoài màn của nó**. Phần lớn là "nút mở màn này" (ví dụ `CastPanel` → `MenuList/CastButton`) và `HubNav`. Chi tiết:

| Màn | Trỏ ra ngoài |
|---|---|
| CastPanel | `MenuList/CastButton` |
| UpgradeTestPanel | `MenuList/UpgradeButton` |
| GuestProfilePage | `MenuList/RegularsButton`, `StoryPlayerPopup` |
| MissionsPage | `HubRoundBtnMissions`, `HubNav`, `UpgradeTestPanel`, `AfkPopup`, `ProfilePopup` |
| MailPage | `HubRoundBtnMail`, `MailDot_PH_28x28` |
| QualityPopup | `LobbyHud/InfoBar`, `FurnitureShopPanel`, `PlaceController`, `MenuList/UpgradeButton` |
| FurnitureShopPanel / StoragePanel | nút trong `BuildRow`, `PlaceController` (2 + 2) |
| ModeSelectPanel | `HubNav`, `StageMapView` |
| GachaPanel | `HubNav` (+ 2 prefab Summon lồng sẵn) |
| StoryPanel | `StoryPlayerPopup` (2), `HubNav` |
| MenuPanel | `HubNav` |
| IconicIntroPopup | `MiniGameLauncher` |
| StoryUnlockPresenter | `StoryPlayerPopup`, `IconicIntroPopup` |
| 11 màn còn lại | không có |

**Cách giữ:** để Unity giữ như **ghi đè của instance trong scene** (prefab asset để trống ô đó, scene điền lại). Đây là cách mặc định của `SaveAsPrefabAssetAndConnect`: không thêm dòng code nào, lúc chạy y như cũ. Ô trỏ **vào** màn từ bên ngoài (ví dụ `HubNav` → các trang) là tham chiếu từ scene vào con của instance, Unity giữ sẵn.

Đánh đổi: mở prefab trong Prefab Mode thì các ô này hiện trống (bình thường, vì scene mới điền). Không bấm **Apply All** trên các ô đó: Unity từ chối lưu tham chiếu scene vào prefab. Dòng này ghi vào [unity-workflow](../../guides/unity-workflow.md). Không chuyển sang tìm lúc chạy (`FindFirstObjectByType`, `ServiceLocator`), vì sẽ phải sửa 36 chỗ code mà người chơi không thấy khác.

### 6.3 Kiểm bằng ảnh chụp cấu trúc (snapshot)

Hàm Editor `HierarchySnapshot.Write(scenePath, file)` ghi mọi object dưới `Canvas`, theo thứ tự vẽ, mỗi object một dòng:
- đường dẫn **chuẩn hoá**: bỏ các tổ tiên là nhóm (mục 4.2) và các `X` đã thành cha của `XRoot`;
- `activeSelf`;
- mọi giá trị serialized của mọi component, đọc qua `SerializedObject`. Ô tham chiếu ghi bằng đường dẫn chuẩn hoá của đích, hoặc đường dẫn asset. Bỏ các ô `m_Father`, `m_Children`, `m_PrefabInstance`, `m_PrefabAsset`, `m_CorrespondingSourceObject`, `m_GameObject`.

Ghi bản **trước** khi chuyển (ra `D:/bdp_BunDauPeo/d023/before.txt`, ngoài repo), rồi ghi lại sau mỗi bước ở 6.1. `diff` phải **rỗng**. Rỗng nghĩa là cùng thứ tự vẽ, cùng giá trị `RectTransform`/màu/chữ/hình, và cùng mọi tham chiếu Inspector. Nhóm và `X` phủ kín được test riêng (mục 9), nên cùng giá trị cục bộ thì cùng chỗ trên màn.

### 6.4 Phần thanh điều hướng của user (`f04d3f9`)

- `NavBar_PH_1920x120` và các ô `NavTab…` ở lại scene (trong `TopBar/HubNav`), chỉ đổi cha. Ảnh `Scenes/Button/…Brown.png`, chữ to đậm và `UiPalette` NavTab không bị đụng. Snapshot ở 6.3 bắt mọi thay đổi.
- Không di chuyển, không đổi tên ảnh trong `Assets/_Project/Scenes/Button|Icon|Component/`.
- Không chạy menu dựng lại scene. User cho phép dựng lại (câu 1), nhưng cách chuyển bằng script không cần tới.

## 7. Chỗ tìm object theo tên/đường dẫn phải sửa

> Đường dẫn file trong spec sửa 2026-12-23 theo `8be3186` (folder `new/<tính năng>/`). Số dòng là số lúc đo, có thể đã lệch: tìm lại bằng `graphify def <Tên>`.

Đo 2026-12-18 bằng grep trên `Assets/_Project`. **Tên không đổi** (mục 4.1), nên chỗ tìm **theo tên** (`Named`, `UiDriver.FindButtons`, `ClickButton`, `GetComponentsInChildren(...).Single(t => t.name == …)`) và chỗ tìm **theo đường dẫn tương đối bên trong một màn** (`root.Find("Box/Frame/…")`) vẫn đúng. Chỉ phải sửa chỗ giả định "là con trực tiếp của `Canvas`" hoặc so `GetSiblingIndex` giữa các con của `Canvas`.

### 7.1 Code lúc chạy (21 dòng khớp grep) → không sửa

| File:dòng | Tìm gì | Vì sao vẫn đúng |
|---|---|---|
| `UI/Scripts/new/Restaurant/RestaurantView.cs:289-300` | `StatusBubble_PH_64x44`, `NameText`, `Figure/Body`, `FoodDots`, `PayCoin` trong mẫu khách | đường dẫn bên trong mẫu |
| `UI/Scripts/new/Tasks/MailPage.cs:293-296` | `Title`, `Sender`, `Star`, `Dot` trong hàng thư | bên trong hàng |
| `UI/Scripts/new/Gacha/GachaTotalView.cs:86,89` | `Portrait`, `Label` trong ô | bên trong ô |
| `UI/Scripts/new/Guests/IconicWorldView.cs:176` | `Figure/Body` | bên trong mẫu |
| `UI/Scripts/new/Restaurant/CastPanel.cs:122` | `CastTick_PH_36x36` trong thẻ | bên trong thẻ |
| `UI/Scripts/new/Hub/ProfilePopup.cs:309` | vòng chọn trong ô | bên trong ô |
| `UI/Scripts/new/Guests/IconicWorldView.cs:58`, `DevOverlay.cs:89` | `FindFirstObjectByType<HubNav>` | theo kiểu, không theo chỗ |
| `Playtest/new/Runtime/UiDriver.cs:96,101` | nút theo tên | theo tên |
| `Playtest/new/Runtime/ScreenCapture1080.cs:55,63` | mọi `Canvas` | theo kiểu |

(Số "~39" của 👑 tính cả `GetComponentInChildren`, `GetChild` bên trong màn; các chỗ đó cũng không phụ thuộc cha của màn.)

### 7.2 Code dựng Editor → không sửa, thôi chạy cho Quán

| File:dòng | Ghi chú |
|---|---|
| `Editor/new/SceneBuilders/RestaurantSceneBuilder.cs:199, 1056, 1154` | chỉ chạy khi dựng lại scene; menu bị gỡ (mục 9) |
| `Editor/new/SceneBuilders/MissionsPageBuilder.cs:216`, `Editor/new/SceneBuilders/GachaSceneBuilder.cs:378` | như trên (trong hàng/ô) |
| `Editor/new/Data/ProjectSetup.cs:459-464` (`WirePopupMotion`), `:486` (`FixStageInfoLayout`) | vá tại chỗ, đã chạy xong; tìm theo tên nên vẫn chạy được. Chạy lại sau khi tách thì ghi thành ghi đè instance; kế hoạch ghi "không chạy lại". `WirePopupMotion` đòi gốc popup có **đúng một con**: điểm hiệu ứng (mục 8) đặt **trong hộp**, không làm con trực tiếp của gốc |
| `Editor/new/Data/ProjectSetup.cs:430`, `Editor/new/SceneBuilders/TitleFirstRunSetup.cs` (3) | Battle/Title, ngoài phạm vi |

Code dựng **không xoá** lần này: test còn gọi hàm tĩnh và hằng số của chúng (`CharactersSceneBuilder.BuildPanel`, `BuildLevelUpPopup`, `GachaSceneBuilder.BuildRewardRow`, `RestaurantSceneBuilder.Art`, `AfkPopupSize`, `NavBarBuilder.ResetConfirmSize`…), và Battle chưa làm. Dọn code dựng: ghi "Để sau" (mục 11).

### 7.3 Test phải sửa (10 test, 3 file)

| File:dòng | Test | Giả định cũ | Sửa |
|---|---|---|---|
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:127` | `Panels_StartInactive_HubNavWired` | cha của `HubNav` có `Canvas` | `GetComponentInParent<Canvas>(true)` là Canvas gốc duy nhất |
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:338-358` | `DrawOrder_PanelsMenuBar` | `Index` đòi con trực tiếp của Canvas + `GetSiblingIndex` | dùng `DrawIndex` |
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:513` | `LobbyHud_ObjectsNamedSizedPlaced` | `LobbyHud.parent == canvas` | thuộc Canvas gốc (`GetComponentInParent<Canvas>`) và nằm trong nhóm `Hud` |
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:618, 623-624` | `NotifyButton_PlacedAboveMenu_ClearOfEveryButton` | con trực tiếp + so sibling với Menu, Bar | thuộc Canvas gốc + `DrawIndex` |
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:783` | `ResourceBar_SlotsWired` | `bar.parent == canvas` | thuộc Canvas gốc |
| `Tests/new/EditMode/Hub/LobbySceneTests.cs:1008-1009` | `WorldDrag_PansCamera` | con trực tiếp, sibling 0 | `DrawIndex == 0` (dưới cùng) |
| `Tests/new/EditMode/Hub/LobbyPagesTests.cs:29-32` | helper `FullScreenPage`, dùng bởi 5 test: `UpgradePage_FullScreen_BackTopLeft`, `LobbyPagesTests:118` (Quality), `PanelPagesTests:18,22,26` (Info, Team, Story) | leo tới con trực tiếp của Canvas rồi so sibling với Bar | `DrawIndex(root) < DrawIndex(Bar)` |

`DrawIndex(scene, rect)`: vị trí của object trong danh sách duyệt theo chiều sâu mọi `RectTransform` dưới Canvas gốc. Đặt trong `RestaurantSceneTests` cạnh `InReferenceCanvas`.

**Đã soát, vẫn đúng, không sửa:**
- `StageSelectSceneTests.cs:217`: map và màn chế độ vẫn là anh em trong `Pages`.
- `GachaSceneTests.cs:154,175,180` và các test kiểm cha bên trong màn (`LobbyPagesTests:63,71`, `LobbySceneTests:189,201-202,824,923,932,948,964`, `PanelPagesTests:47`, `PopupMotionTests:38`).
- `RestaurantSceneTests.cs:195` (`InReferenceCanvas`) và `LobbySceneTests.cs:586-594` (`Frame`): tính đệ quy qua cha, nhóm phủ kín nên kết quả như cũ.
- `LobbySceneTests.cs:324-326`: bỏ qua theo tên tổ tiên.
- `HardcodedTextTests.cs:55-69`: regex khớp đuôi đường dẫn.
- `FullScreenPagesTests.cs:74-99`, `SmokeLoopTests.cs:991,1342,3395`: đường dẫn bên trong màn.

**Theo tên, không sửa** (số dòng khớp grep `Named|Find|ClickButton|FindButtons|.name ==`): `LobbySceneTests` 154 (trừ dòng ở bảng trên), `PlayMode/SmokeLoopTests` 111, `PlayMode/MailPlayTests` 26, `RestaurantSceneTests` 25, `PlaceControllerTests` 20, `GachaSceneTests` 16, `LobbyPagesTests` 13, `FullScreenPagesTests` 13, `RestaurantWorldSceneTests` 12, `PlayMode/AccountPlayTests` 12, `PlayMode/OnlinePlaytest2` 11, `StageSelectSceneTests` 10, cùng khoảng 40 file có 1–9 dòng. `BattleSceneTests`, `TitleSceneTests`, `TitleBoxesPrefabTests`, `AndroidBuildTests`… không đụng Quán.

**Test đọc file:** `UiFontTests.ScenesPrefabsAndScripts_DoNotUseTheBuiltinFont` đã quét cả `.prefab`. `OverlayPrefabTests` chỉ kiểm `!u!115` cho 3 prefab overlay, nên test mới ở mục 9 kiểm thêm 25 prefab mới (L-076).

## 8. Hiệu ứng theo màn: "hiệu ứng là con của màn, tự chạy khi hiện"

### 8.1 Hôm nay

14 hiệu ứng là prefab `Assets/_Project/Art/new/Fx/Fx*_PH.prefab` (`UiFxBurst`), chọn qua `FxBank_PH.asset` theo `enum FxId`. Code gọi `Fx.BurstAt/BurstWorld/BurstScreenCenter(FxId.X)`, và mọi hiệu ứng vẽ ở **một** lớp `FxLayer` trên cùng, đè mọi màn. Thêm hiệu ứng mới phải sửa `enum`, bank và chỗ gọi.

### 8.2 Mới

- **Điểm hiệu ứng** `Fx<Lúc>Spot`: một `RectTransform` rỗng gắn component `FxSpot`, đặt **trong màn**, ngay chỗ hiệu ứng cần hiện. Mỗi điểm hiệu ứng có một hay nhiều **prefab hiệu ứng** làm con: kéo thả trong Unity, đổi thì thay con.
- `FxSpot` khi **bật** (`OnEnable`) chạy mọi hiệu ứng con; khi **tắt** thì dừng. Vì nằm trong màn, hiệu ứng vẽ đúng lớp của màn đó: màn khác mở đè lên thì che, màn đóng thì hiệu ứng tắt theo.
- **Code chỉ biết "lúc nào", không biết "hiệu ứng nào":** chỗ cần hiệu ứng gọi `_spot.Play()` (tắt rồi bật lại để chạy lại từ đầu) hoặc `_spot.PlayAt(điểmMàn)`. Nếu đã có sẵn một object tự hiện ra đúng lúc (hộp Lên cấp, lớp mưa), thì đặt điểm hiệu ứng làm con của object đó, bật sẵn, **không cần code**.
- **SOLID:** `FxSpot` chỉ có một việc (bật/tắt các hiệu ứng con). Nó gọi các con qua giao diện `IFxPlayable { void Play(); void Stop(); }`. Loại hiệu ứng mới thì cài giao diện đó, không sửa `FxSpot` (đóng để sửa, mở để mở rộng). Đã cài: `UiFxBurst`, dùng `Play()` = `Play(Vector2.zero)`, tức chạy tại tâm điểm hiệu ứng. `ParticleSystem` (của Unity) thì `FxSpot` gọi `Play`/`Stop` trực tiếp. `Animator` tự chạy lại khi được bật, không cần gì thêm.
- **Thêm hiệu ứng mới:** làm prefab (hạt `UiFxBurst`, `ParticleSystem`, hay `Animator` như màn Tiêu đề) → mở prefab màn → kéo vào dưới `Fx…Spot` có sẵn, hoặc dưới object hiện ra đúng lúc (kèm một `FxSpot`). Không sửa code, không bank, không enum.
- Bị gọi lại khi đang chạy thì `Play()` chạy lại từ đầu, không chồng nhiều vụ như `FxLayer` (trần 6 vụ). Ghi `shortcut:` trong `FxSpot`: muốn chồng thì sau này làm pool trong `FxSpot`.

### 8.3 Bảng điểm hiệu ứng (11 hiệu ứng ở Quán)

| Điểm | Đặt ở | Ai bật | Con mặc định | Khác người chơi thấy |
|---|---|---|---|---|
| `FxRainSpot` | con của `Hud/WeatherTint_PH` (bật sẵn) | không code: `WeatherView` đã bật lớp mưa khi mưa | `FxRain_PH` (lặp) | mưa chỉ ở Quán, dưới các nút HUD; trang, bảng, popup che mưa |
| `FxCoinSpot` | con của `Hud/FloatLayer/FloatOrigin` | `RestaurantHud` (thay `Fx.BurstAt(CoinBurst)`, dòng 100) | `FxCoinBurst_PH` | xu bay dưới các bảng/trang đang mở |
| `FxIconicArriveSpot` | cuối `Hud` | `FxHooks` → `PlayAt` (điểm cửa đổi sang toạ độ màn) | `FxIconicArrive_PH` | dưới bảng/trang |
| `FxPlacePuffSpot` | cuối `Build` | `FxHooks` → `PlayAt` (điểm chạm) | `FxPlacePuff_PH` | trên Cửa hàng/Kho đồ, dưới các trang |
| `FxUpgradeSpot` | `UpgradeTestPanel` ★, trong `Box`, giữa | `UpgradeTestPanel` khi mua thành công (dòng 144) | `FxUpgrade_PH` | chỉ trong bảng Nâng cấp |
| `FxLevelUpSpot` | `LevelUpPopup` ★, trong hộp, bật sẵn | không code: hộp hiện là chạy (bỏ dòng 81) | `FxLevelUp_PH` | chỉ trong hộp Lên cấp |
| `FxStoryUnlockSpot` | `StoryUnlockPresenter` ★, trong hộp | `StoryUnlockPresenter` ở 2 chỗ đang gọi (dòng 110, 148; đường mở ở dòng 131 không có hiệu ứng, giữ vậy) | `FxStoryUnlock_PH` | chỉ trong hộp |
| `FxWinSpot` ×3 | `MemoryGameScreen`, `ConnectGameScreen`, `WordleGameScreen` ★, trong gốc màn | `MemoryGameScreen:188`, `MiniGameFrame:159` khi thắng | `FxConfetti_PH` | chỉ trong mini game |
| `FxRevealLowSpot` / `MidSpot` / `TopSpot` | `GachaPanel` ★, trong `RevealRoot` | `GachaRevealView:104` theo độ hiếm | `FxGachaRevealLow/Mid/Top_PH` | chỉ trong trang Gacha |

Quy định đặt: điểm hiệu ứng trong popup có `PopupMotion` thì nằm **trong hộp** (`_box`), không làm con trực tiếp của gốc (mục 7.2). Hiệu ứng có thể co giãn theo hộp lúc hộp bật lên; chấp nhận.

### 8.4 `FxLayer`, `FxBank`, `FxId` sau khi đổi

- Quán: code không gọi `Fx.Burst*` nữa. `FxLayer` ở lại cuối `Canvas` vì `Fx.Shake` (rung nút bị chặn, `AudioPlayer.cs:126`) cần nó, và `FxHooks` gắn trên đó.
- `FxHooks` bỏ phần mưa. Phần khách đặc biệt và bụi đặt đồ gọi điểm hiệu ứng (2 ô `[SerializeField] FxSpot`).
- Trận (`BattleView`, `BattleResultView`: Hit/Heal/Down/Confetti, rung) giữ `FxBank`/`FxId` như cũ, tới lượt sắp xếp Battle.
- **Không xoá** giá trị nào trong `enum FxId` lúc này: `FxBank_PH.asset` lưu id dạng số, xoá giữa chừng sẽ lệch slot. Dọn enum và bank khi Battle chuyển xong (mục 11).
- `SmokeLoopTests.Fx_Layer_Bursts_Run_And_Expire` và `FxAndCueTests` vẫn chạy: `FxLayer` và bank còn đủ.

## 9. Gỡ dựng lại scene Quán

- Xoá `[MenuItem("Tools/BunDauPeo/Rebuild Restaurant Scene")]` và `ProjectSetup.RebuildRestaurantScene` (`ProjectSetup.cs:498-499`), như đã gỡ Rebuild Title (D-022 bước 4).
- `ProjectSetup.Run` vẫn gọi `RestaurantSceneBuilder.Create` **chỉ khi scene không tồn tại** (`ProjectSetup.cs:1232`), làm đường cứu hộ. Thêm dòng `shortcut:`: cứu hộ dựng ra bản phẳng cũ, không có nhóm/prefab/hiệu ứng theo màn; nâng cấp khi dọn code dựng.
- Docs: bỏ `RebuildRestaurantScene` ở `unity-workflow.md:54` và `asset-setup-manual.md` mục 2.5 (sau đổi: gán hình tay trong scene/prefab Quán **an toàn**).

## 10. Nguyên tắc chung, áp dụng sau (chỉ ghi, báo 👑; user yêu cầu mới làm)

**"Code quyết định *lúc nào*, Unity quyết định *cái gì*":** thứ người chơi thấy hoặc nghe (hiệu ứng, âm thanh, rung, hình) là object/asset kéo thả trong màn. Code chỉ bật một điểm có tên theo khoảnh khắc. Không `enum` + bảng tra trong code cho nội dung có thể thêm.

Ứng viên (👑 xếp ưu tiên khi user yêu cầu):
1. **Âm thanh:** `SoundCue` enum + `SoundBank` + `SoundTriggers`/`AudioPlayer` → điểm âm thanh trong màn (component phát `AudioSource` con khi bật). User đã làm mẫu kiểu này: `Assets/PlaySoundOnEnter.cs` (StateMachineBehaviour của Tiêu đề). `PopupSound` đã là component.
2. **Hiệu ứng Trận** (Hit/Heal/Down/Confetti) → điểm hiệu ứng trên ô nhân vật, làm cùng lượt sắp xếp Battle; sau đó xoá `FxBank`/`FxId`.
3. **Rung** (`ShakePreset` trong `UiTuning`, gọi theo code) → component trên object cần rung.
4. **Hình nhặt theo tên** (`ArtLookup`, `RestaurantSceneBuilder.Art`, `Art/new/UI/<Tên>.png`): sau D-023, Quán gán hình thẳng trong prefab. Cách nhặt theo tên chỉ còn cho Battle.

## 11. Để sau (ngoài D-023 lần này)

- Dọn code dựng Quán (`RestaurantSceneBuilder` và các builder trang, ~4000 dòng): sau khi Battle xong, giữ lại hàm tĩnh test còn dùng.
- Xoá `enum FxId`/`FxBank` khi Trận chuyển sang điểm hiệu ứng.
- Battle: làm theo cùng spec này sau Combat 2 Task 6.

## 12. Kiểm "người chơi không thấy khác gì"

1. **Snapshot cấu trúc** (6.3): `diff` rỗng sau bước nhóm, lồng cặp, prefab. Sau phần hiệu ứng, `diff` chỉ được có: các dòng điểm hiệu ứng và hiệu ứng con mới, các ô `[SerializeField] FxSpot` mới, `FxLevelUpSpot`… (liệt kê trong báo cáo).
2. **Test:** EditMode và PlayMode xanh như số gốc, cộng test mới theo kế hoạch, 0 đỏ.
3. **Ảnh chụp trước/sau (kiểm phụ, bằng mắt):** `SmokeLoopTests.Hub_Screenshots_VietnameseAndEnglish` chụp 41 ảnh (`hubb-*.png`, `hubc-*.png`; bản trước ở `D:/bdp_BunDauPeo/d023/before/`). Khách đi và hộp đang phóng/mờ dần làm mỗi lượt chụp lệch nhịp với lượt gốc, kể cả Tiêu đề. Thử "chụp 2 lần, lọc" cũng không ổn định (H-b 2026-12-18), nên **không chấm theo số điểm ảnh**. Thứ tự vẽ, mất hình, lệch chỗ đã do snapshot `diff` (mục 1) chứng minh. Ảnh ghép gốc | sau | vùng khác tô đỏ để 🔨 và 🧭 soát bằng mắt. Chỉ chấp nhận vùng khác do khách, nhịp hộp, hoặc hiệu ứng theo mục 8.3 (script ở kế hoạch Task 14).
4. **Test mới:** cây đúng mục 4.2 (nhóm phủ kín, không hình; mỗi `X` là cha của `XRoot`); 25 màn là prefab instance, prefab không có `!u!115` và không trỏ `_Old/`; `FxSpot` chạy/dừng hiệu ứng con; mỗi điểm hiệu ứng ở mục 8.3 có trong scene/prefab, có ít nhất 1 con `IFxPlayable`/`ParticleSystem`, và ô `[SerializeField]` trỏ đúng; PlayMode: mưa bị trang che (điểm nằm dưới trang trong `DrawIndex`), hộp Lên cấp hiện thì hiệu ứng con đang chạy.
5. **Đo hiệu năng** theo [performance.md](../../studio/performance.md): `PerfRestaurantTests`, `GcMeasureTests` (Quán đứng yên 0 B/khung). Build WebGL Release ≤ 50 MB.
6. User playtest cuối luồng: mở từng trang, popup, mini game. Riêng hiệu ứng thì xem mục 8.3 cột "Khác người chơi thấy".

## 13. Rủi ro

- **Thứ tự `Awake`/`OnEnable` giữa các object:** Unity không hứa thứ tự này. Đổi cha hoặc thành prefab có thể đổi thứ tự nạp. Bắt bằng toàn bộ PlayMode (Boot → Quán → mọi trang). Nếu đỏ, sửa phụ thuộc ngầm đó trong code, không đổi cây.
- **Ghi đè instance trỏ ra scene** (6.2): Apply All từ chối. Docs ghi rõ; test snapshot bắt nếu mất tham chiếu.
- **Editor đang mở do user dùng:** hàm chuyển từ chối khi scene có thay đổi chưa lưu. PlayMode cần đóng Editor, phải nhờ user.
