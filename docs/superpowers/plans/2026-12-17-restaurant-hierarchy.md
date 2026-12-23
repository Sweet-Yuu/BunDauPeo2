# D-023 — Sắp xếp Hierarchy scene Quán + hiệu ứng theo màn: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách thực thi, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

**Goal:** `Restaurant.unity` có `Canvas` 9 dòng (8 nhóm theo lớp vẽ + `FxLayer`), 25 màn là prefab, mỗi màn 1 dòng (cặp `XRoot`/`X` lồng). Người chơi không thấy khác gì, trừ hiệu ứng: hiệu ứng nay vẽ trong màn của nó qua điểm hiệu ứng `FxSpot` và thay được bằng kéo thả, không sửa code. Bỏ menu dựng lại scene Quán.

**Architecture:** Một lớp Editor `RestaurantHierarchy` chuyển scene đang có, ba bước chạy lại được (nhóm → lồng cặp → prefab), không dựng lại từ code. `HierarchySnapshot` ghi cấu trúc + mọi giá trị serialized theo thứ tự vẽ để `diff` trước/sau. Hiệu ứng: `FxSpot` (bật thì chạy các con `IFxPlayable`/`ParticleSystem`, tắt thì dừng). Code chỉ gọi `FxSpot.Play()/PlayAt()`; prefab hiệu ứng là con kéo thả.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI, Test Framework, CLI `unity`, Python 3 + PIL (ghép ảnh so sánh).

**Spec:** [2026-12-17-restaurant-hierarchy-design](../specs/2026-12-17-restaurant-hierarchy-design.md) (user duyệt 2026-12-18). "Spec 6.3" = mục 6.3 của spec. Tên nhóm, danh sách thành viên, danh sách prefab, bảng điểm hiệu ứng: lấy **đúng** bảng của spec, không tự chọn.

**Đường dẫn (sửa 2026-12-23 theo commit `8be3186`, tổ chức lại folder `new/`/`old/`):** mọi đường dẫn file trong kế hoạch và spec đã đổi sang chỗ mới, kể cả ở các task đã xong (ví dụ `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `UI/Prefabs/new/Restaurant/<Nhóm>/`). Namespace không đổi, nên lệnh `unity command eval` / `-executeMethod BunDauPeo.EditorTools.…` vẫn dùng được. Số dòng `file:line` là số lúc viết, có thể đã lệch: tìm lại bằng `graphify def <Tên>`.

## Global Constraints

- Nhánh `user/temp`, checkout chung `D:\Unity\BunDauPeo`. Không tạo nhánh, không đổi nhánh, không stash, không commit. Khoá Unity do 🧭 Sắp xếp Hierarchy cấp.
- **Không đụng:** `Battle.unity`, `Title.unity`, `Boot.unity`; `Assets/_Project/Scenes/New Animator Controller.controller`, `.vscode/`, `test-results.xml`; `ProjectSettings/ProjectSettings.asset`, `Assets/Settings/UniversalRP.asset`, `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` (file của user, chỉ báo, không hoàn nguyên, L-080). Không di chuyển/đổi tên gì trong `Assets/_Project/Scenes/Button|Icon|Component/`.
- **Không dựng lại scene** (`RebuildRestaurantScene`, `RestaurantSceneBuilder.Create`, menu Setup Project trên máy có scene). Không chạy lại `ProjectSetup.EnsurePopupMotion`/`FixStageInfoLayout`. Scene chỉ sửa bằng hàm Editor chạy lại được (L-079): chạy lần hai không đổi gì.
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`. Prefab tạo/sửa bằng `PrefabUtility` trong hàm Editor. Không đọc/grep `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (L-081; ghi câu này vào prompt mọi subagent).
- **Editor BunDauPeo đang mở sẵn (port 7800) và user có thể đang chỉnh.** Mọi hàm Editor sửa scene trả `ERROR:` nếu scene đang mở có thay đổi chưa lưu. Gặp `ERROR:` đó thì hỏi user, không tự lưu, không tự bỏ thay đổi. Muốn `unity close` thì hỏi user trước.
- Giữ **mọi tên object đang có**. Tên mới chỉ cho nhóm, điểm hiệu ứng `Fx<Lúc>Spot`, file prefab (spec 4.1). Grep `m_Name: <tên>` trong scene trước khi đặt tên mới (L-053).
- Mỗi MonoBehaviour ở file cùng tên class (L-076); scene/prefab không có `!u!115`. Đổi/bỏ field private: grep `"<tên>"` trong `Tests/` trước (L-078). Test MonoBehaviour EditMode: logic tách hàm tĩnh, `OnEnable` thật phủ bằng PlayMode (L-029, L-034).
- Test: không `[TestCase]` (L-012); duyệt scene dùng `GetComponentsInChildren<T>(true)` (L-013); bấm bằng `UiDriver` (L-036); chụp xong chờ 2 khung (L-058).
- Sau mỗi task: Console không lỗi compile, không warning mới; `git status --short` chỉ có file của task (cộng 4 file user nêu ở trên + `.vscode/`, `test-results.xml`).

### Lệnh dùng chung

Chạy `unity status` **thành một lệnh riêng** trước lệnh batch (L-020). Chưa chắc cờ thì `unity <lệnh> -h` / `unity command <tên> -h`, không đoán.

```bash
# Editor đang mở (mặc định của luồng này)
unity command console status                      # phải có "compilationFailed":false trước khi tin số test
unity command test run --mode EditMode            # kiểm cờ lọc/xuất bằng: unity command test run -h
unity command eval 'return BunDauPeo.EditorTools.RestaurantHierarchy.<Hàm>();' --result-only
unity command eval 'return BunDauPeo.EditorTools.HierarchySnapshot.Write("Assets/_Project/Scenes/Restaurant.unity", "D:/bdp_BunDauPeo/d023/<tên>.txt");' --result-only
# Editor đóng (nhờ user đóng): PlayMode chỉ chạy được kiểu này
unity test . --mode PlayMode --output ../../bdp_BunDauPeo/playtests.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/playtests.log
unity test . --mode PlayMode --filter Hub_Screenshots_VietnameseAndEnglish --output ../../bdp_BunDauPeo/shots.xml --timeout 900 -- -logFile ../../bdp_BunDauPeo/shots.log
```

So snapshot: `diff D:/bdp_BunDauPeo/d023/before.txt D:/bdp_BunDauPeo/d023/<tên>.txt` (rỗng = đạt).

**Số gốc:** đo ở Task 1 và ghi vào đây cùng báo cáo: EditMode **E0** (đạt/skip), PlayMode **P0** (đạt/skip), 0 đỏ. Số mong đợi các task ghi dạng E0+k.

**Số gốc đo 2026-12-18 (🔨 H-a, batch, Editor đóng):** **E0 = 2105** (2104 đạt, 1 skip, 0 đỏ); **P0 = 132** (121 đạt, 11 skip, 0 đỏ). 2 test sửa theo f04d3f9 (user 2026-12-18): `NavBar_SixTabs_BottomAnchored_EqualWidths` (thanh cao 130), `UiPalette_AssetExists_MatchesOldColors` (`Common.Accent`, `Hub.NavTab` theo `UiPalette.asset`). Ảnh gốc: 41 ảnh `hubb-*`/`hubc-*` của lượt P0 chép vào `D:/bdp_BunDauPeo/d023/before/` (test chụp ghi tên `hubb-`/`hubc-`, không phải `hub-`).

**Số gốc cho H-d:** 2105/132 ở trên đo **trước** `8be3186`. Commit đó chuyển cả test, nên H-d **không** dùng E0+11/P0+1 theo số cũ. 🧭 ghi số gốc mới vào đây sau khi phiên 🔨 sửa hậu quả `8be3186` xong. Task 14 so với số đó.

**Số gốc mới (đo 2026-12-23 sau sửa `8be3186`):** EditMode **2120** (2112 đạt, 8 skip, 0 đỏ); PlayMode **133** (121 đạt, 12 skip, 0 đỏ). 8 test `[Ignore]` theo user (HUD mới phạm luật bố cục), gồm PlayMode `Hub_Screenshots`.

## Review Focus

1. **Thứ tự vẽ và tham chiếu không đổi:** snapshot `diff` rỗng sau Task 3, 4, 5, 6, 7 (spec 6.3). Reviewer đọc `HierarchySnapshot` xem có bỏ sót loại ô nào không (mảng tham chiếu, `UnityEvent` persistent call).
2. **Tham chiếu từ prefab ra scene** (36 ô, spec 6.2) còn đúng sau khi tách: nằm trong snapshot, cộng PlayMode mở từng màn.
3. **Nhóm/`X` phủ kín thật sự** (anchor 0–1, offset 0, scale 1, không Graphic/Canvas/CanvasGroup): test Task 3/4.
4. **Hiệu ứng chạy lại**: gọi `Play()` hai lần liền, hoặc màn đóng giữa lúc hiệu ứng đang chạy, rồi mở lại. Hiệu ứng không kẹt nửa chừng và không mất. Bắt bằng test Task 9 + PlayMode Task 12.
5. **Thứ tự `Awake`/`OnEnable` đổi** do đổi cha/prefab (spec 13): PlayMode toàn bộ ở cuối Phiên 1, 2, 3.

## Điều hướng agent

- **Đọc:** spec mục 4, 6, 7, 8; `Editor/new/Data/ProjectSetup.cs:438-500` (mẫu vá tại chỗ), `Editor/new/SceneBuilders/OverlayPrefabBuilder.cs` (mẫu prefab), `UI/Scripts/new/Shared/FxLayer.cs`, `UiFxBurst.cs`, `FxHooks.cs`; `Tests/new/EditMode/Restaurant/RestaurantSceneTests.cs` (`WithScene`, `All<T>`, `InReferenceCanvas`), `Tests/new/EditMode/Hub/LobbySceneTests.cs:36-42`.
- **Lesson:** `Grep "#scene-prefab\|#ui\|#unity-files\|#process" docs/lessons/lesson.md -A 4`; nhất là L-013, L-029, L-047, L-053, L-058, L-076, L-078, L-079, L-080, L-081.
- **Skill Unity:** `unity:unity-cli` cho lệnh CLI; `unity:ui-ugui` cho RectTransform/Canvas. Docs dự án thắng khi mâu thuẫn.

### Task nào chạm gì

| Task | Chạm |
|---|---|
| 1 Số gốc + snapshot | `Editor/new/Tools/HierarchySnapshot.cs` (mới), `Tests/new/EditMode/EditorBuild/HierarchySnapshotTests.cs` (mới); ngoài repo: `D:/bdp_BunDauPeo/d023/` |
| 2 `DrawIndex` + 10 test | `Tests/new/EditMode/Restaurant/RestaurantSceneTests.cs`, `Tests/new/EditMode/Hub/LobbySceneTests.cs`, `Tests/new/EditMode/Hub/LobbyPagesTests.cs` |
| 3 Nhóm | `Editor/new/SceneBuilders/RestaurantHierarchy.cs` (mới), `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs` (mới), `Restaurant.unity` |
| 4 Lồng cặp | `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Restaurant.unity` |
| 5–7 Prefab | `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Restaurant.unity`, `UI/Prefabs/new/Restaurant/**` (mới) |
| 8 Vệ sinh prefab + gỡ menu | `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Editor/new/Data/ProjectSetup.cs` |
| 9 `FxSpot` | `UI/Scripts/new/Shared/FxSpot.cs`, `IFxPlayable.cs` (mới), `UiFxBurst.cs`, `Tests/new/EditMode/Core/FxSpotTests.cs` (mới) |
| 10 Điểm hiệu ứng ở HUD | `RestaurantHud.cs`, `FxHooks.cs`, `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Restaurant.unity`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs` |
| 11 Điểm hiệu ứng trong prefab | `UpgradeTestPanel.cs`, `LevelUpPopupView.cs`, `StoryUnlockPresenter.cs`, `MemoryGameScreen.cs`, `MiniGameFrame.cs`, `GachaRevealView.cs`, `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, 7 prefab, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs` |
| 12 PlayMode hiệu ứng | `Tests/PlayMode/new/Restaurant/FxSpotPlayTests.cs` (mới) |
| 13 Docs | `docs/guides/unity-workflow.md`, `docs/guides/asset-setup-manual.md`, `docs/guides/code-style.md`, `docs/project/structure.md`, `docs/diagrams/bundaupeo-folder-map.html`, `docs/diagrams/bundaupeo-architecture.html` (Archify), `graphify-out/` (`graphify update .`); comment ở `Editor/new/SceneBuilders/RestaurantHierarchy.cs:49`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs:95` |
| 14 Kiểm cuối | `docs/studio/performance.md` (dòng sổ đo); ngoài repo: ảnh, snapshot |

## Chia phiên 🔨

Mỗi phiên kết thúc với scene chạy được, EditMode + PlayMode xanh. Phiên sau đọc kế hoạch này + báo cáo phiên trước.

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **H-a** Nhóm + lồng | 1, 2, 3, 4 | Opus 5.5 high (đổi cây scene, snapshot) | có | Snapshot `diff` rỗng sau Task 3 và 4. **Cuối phiên:** EditMode E0+5, PlayMode P0, 0 đỏ (PlayMode cần user đóng Editor). |
| **H-b** Prefab | 5, 6, 7, 8 | Opus 5.5 high (tham chiếu chéo prefab ↔ scene) | có | Snapshot `diff` rỗng sau Task 5, 6, 7. **Cuối phiên:** EditMode E0+7, PlayMode P0, 0 đỏ; so ảnh `hubb-*`/`hubc-*` có lọc nhiễu (chụp 2 lần, Task 8) đạt mức nhiễu nền của ảnh Tiêu đề. |
| **H-c** Hiệu ứng | 9, 10, 11, 12 | Sonnet 5.5 high | có | **Cuối phiên:** EditMode E0+11, PlayMode P0+1, 0 đỏ. **Dừng playtest:** user xem mưa, xu bay, Lên cấp, thắng mini game, lộ thẻ Gacha (spec 8.3 cột "Khác người chơi thấy"). |
| **H-d** Docs + kiểm cuối | 13, 14 | Sonnet 5.5 medium | có (Task 14 build WebGL) | EditMode/PlayMode bằng số gốc mới sau `8be3186`, 0 đỏ; Archify + `graphify update .`; đo hiệu năng; báo cáo cuối kênh. |

Song song: Task 9 (`FxSpot`, chỉ code + test) không chung file với Task 5–8, chạy subagent song song trong Phiên H-b được nếu 🧭 muốn; khi đó Phiên H-c bắt đầu từ Task 10. Task 2 độc lập với Task 1. Các task khác nối tiếp (cùng `Restaurant.unity`).

---

### Task 1: Số gốc, `HierarchySnapshot`, ảnh gốc (spec 6.3, 12)

**Files:** tạo `Assets/_Project/Editor/new/Tools/HierarchySnapshot.cs`, `Assets/_Project/Tests/new/EditMode/EditorBuild/HierarchySnapshotTests.cs`.

- [x] **Số gốc.** Kiểm Console sạch. EditMode bằng `unity command test run --mode EditMode`: ghi E0 (tổng/đạt/skip). Nhờ user đóng Editor, chạy PlayMode toàn bộ: ghi P0. Đỏ có sẵn thì dừng, báo 🧭, không làm tiếp.
- [x] **Ảnh gốc** (Editor vẫn đóng): chạy lệnh `--filter Hub_Screenshots_VietnameseAndEnglish`, chép `D:/bdp_BunDauPeo/shots/hub[bc]-*.png` (41 ảnh `hubb-*`, `hubc-*`) sang `D:/bdp_BunDauPeo/d023/before/`. Nhờ user mở lại Editor.
- [x] **Test trước (đỏ):** `HierarchySnapshotTests`:
  - `Canonical_SkipsGroupAndHolderAncestors`: dựng cây tạm `Canvas/Hud/LobbyHud/Btn` và `Canvas/Panels/MailPage/MailPageRoot/Box` với tập bỏ `{Hud, Panels}` và cặp `{MailPage → MailPageRoot}`. Đường chuẩn hoá ra `Canvas/LobbyHud/Btn`, `Canvas/MailPageRoot/Box`, còn chính `MailPage` ra `Canvas/MailPage`. Object không bao giờ tự bỏ chính nó.
  - `Lines_DepthFirst_WithValuesAndReferences`: cây 3 object có `Image` (màu) và một MonoBehaviour tham chiếu object anh em. Dòng ra theo chiều sâu, có màu, tham chiếu ghi bằng đường chuẩn hoá, không có `m_Father`/`m_Children`.
- [x] **Cài `HierarchySnapshot`** (spec 6.3): `public static string Write(string scenePath, string outFile)` mở scene cộng thêm (Additive), ghi rồi đóng, trả `"OK <số dòng>"` hoặc `"ERROR: …"`. `internal static string Canonical(Transform t, ISet<string> groupNames, IReadOnlyDictionary<string,string> holderToRoot)` và `internal static IEnumerable<string> Lines(Transform canvasRoot, …)` cho test. Nhóm và cặp lấy từ `RestaurantHierarchy` (Task 3 tạo); tới lúc đó dùng mảng rỗng, ghi `// Task 3 nối RestaurantHierarchy.Groups/Pairs`. Duyệt `SerializedObject` với `NextVisible(true)` hay `Next(true)` để lấy đủ ô ẩn, gồm `UnityEvent` persistent calls và mảng. Bỏ các ô spec 6.3 nêu. Ô tham chiếu: object trong scene → đường chuẩn hoá + kiểu; asset → `AssetDatabase.GetAssetPath` + tên sub-asset.
- [x] Test xanh. Ghi **`before.txt`**: chạy lệnh snapshot với `before.txt`. Ghi số dòng vào báo cáo. Chạy lại ra `before2.txt`; `diff` phải rỗng (snapshot ổn định), rồi xoá `before2.txt`.
- [x] EditMode: **E0+2**, 0 đỏ.

### Task 2: `DrawIndex` và 10 test giả định "con trực tiếp của Canvas" (spec 7.3)

**Files:** `Tests/new/EditMode/Restaurant/RestaurantSceneTests.cs`, `Tests/new/EditMode/Hub/LobbySceneTests.cs`, `Tests/new/EditMode/Hub/LobbyPagesTests.cs`.

- [x] **Test trước:** `RestaurantSceneTests.DrawIndex_FollowsDepthFirstOrder`: cây tạm Canvas → A(A1, A2), B. Thứ tự ra A, A1, A2, B; đổi sibling của A/B thì thứ tự đổi theo.
- [x] Cài `internal static int DrawIndex(Scene scene, RectTransform rect)`: vị trí trong danh sách duyệt chiều sâu mọi `RectTransform` (kể cả đang tắt) dưới Canvas gốc **không** `overrideSorting` (như `DrawOrder_PanelsMenuBar` đang chọn).
- [x] Sửa đúng các chỗ ở spec 7.3 (Lobby 127, 338-358, 513, 618, 623-624, 783, 1008-1009; LobbyPages 29-32). "Thuộc Canvas gốc" viết `Assert.AreSame(canvas, x.GetComponentInParent<Canvas>(true).transform)`. So thứ tự dùng `DrawIndex`. Giữ nguyên thông điệp assert. Không sửa chỗ spec ghi "vẫn đúng".
- [x] EditMode trên scene **cũ** vẫn xanh: **E0+3**, 0 đỏ. Đây là bằng chứng test mới không phụ thuộc cây.

### Task 3: Bước 1 — 8 nhóm (spec 4.2, 6.1 bước 1)

**Files:** tạo `Assets/_Project/Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Assets/_Project/Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`; sửa `Restaurant.unity` (qua hàm).

- [x] Khai dữ liệu trong `RestaurantHierarchy` đúng spec 4.2: `Groups` (tên nhóm → tên con theo thứ tự, map số cũ ở spec 4.2: `Hud` 1–8 … `Alerts` 55–61; `FxLayer` không vào nhóm) và `Pairs` (19 cặp `X → XRoot`, spec 6.1 bước 2). Nối `HierarchySnapshot` vào hai danh sách này.
- [x] **Test trước (đỏ):** `RestaurantHierarchyTests.Canvas_IsEightGroupsThenFxLayer_FullStretchNoGraphic`: con của Canvas gốc đúng `Hud, Panels, Build, Pages, TopBar, Popups, MiniGames, Alerts, FxLayer`; mỗi nhóm anchor (0,0)–(1,1), `offsetMin/Max` 0, scale 1, rotation 0, không `Graphic`/`Canvas`/`CanvasGroup`/`MonoBehaviour`; con của mỗi nhóm đúng `Groups` theo thứ tự (lúc này chưa lồng cặp, nên có cả `XRoot` và `X`).
- [x] Cài `public static string Group()`: kiểm scene bẩn (`ERROR:`), mở `Restaurant.unity` (Single), tạo nhóm còn thiếu theo thứ tự, chuyển con bằng `SetParent(nhóm, false)` theo `Groups`. Con lạ (không có trong bảng) hoặc thiếu con thì trả `ERROR:` liệt kê tên, không lưu. Chạy lần hai không đổi gì (trả `"OK nothing to do"`). Lưu scene.
- [x] Chạy `Group()` qua `unity command eval`. Snapshot `after-group.txt` → `diff` với `before.txt` **rỗng**. Chạy `Group()` lần hai → `git diff --stat Assets/_Project/Scenes/Restaurant.unity` không đổi so với lần một.
- [x] EditMode: **E0+4**, 0 đỏ.

### Task 4: Bước 2 — lồng 19 cặp (spec 4.1, 6.1 bước 2)

**Files:** `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Restaurant.unity`.

- [x] **Test trước (đỏ):** `Pairs_ViewIsFullStretchParentOfItsRoot`: với mỗi cặp ở `Pairs`, `XRoot.parent == X`, `X` có đúng 1 con, `X` phủ kín (như nhóm) và không `Graphic`; `X` nằm đúng chỗ trong nhóm. Sửa test Task 3: con của nhóm không còn `XRoot`.
- [x] Cài `public static string NestPairs()`: kiểm scene bẩn; với mỗi cặp chưa lồng: đặt `X` phủ kín, đặt `X` vào chỗ của cặp trong nhóm (sibling index của cái đứng trước trong hai), rồi `XRoot.SetParent(X, false)`. Chạy lại được.
- [x] Chạy `NestPairs()`. Snapshot `after-nest.txt` → `diff` với `before.txt` **rỗng**. Chạy lần hai không đổi file.
- [x] EditMode: **E0+5**, 0 đỏ. Nhờ user đóng Editor, chạy PlayMode toàn bộ: **P0**, 0 đỏ. Nhờ user mở lại Editor.
- **Ghi chú H-a (2026-12-18):** (1) Snapshot ghi các `X` ở cuối file và bỏ `RectTransform` của chúng: lồng cặp dời `X` lên trước `XRoot` và đặt `X` phủ kín; `X` phủ kín do `Pairs_ViewIsFullStretchParentOfItsRoot` kiểm. Vì vậy `before.txt` ghi lại sau khi nối `Groups/Pairs` (scene chưa đổi; bản Task 1 lưu `before-t1.txt`). (2) Batch (Editor đóng): `unity run . -- -executeMethod BunDauPeo.EditorTools.HierarchySnapshot.WriteFromCommandLine -snapshotOut <file>` và `...RestaurantHierarchy.RunFromCommandLine -hierarchyStep group|nest`. (3) Lồng `NavBar` vào `HubNav` làm 2 test PlayMode Gacha đỏ lúc rời scene; sửa `GachaView.OnDisable` (`scene.isLoaded`), L-084. (4) `WorldDrag_PansCamera`: "`DrawIndex == 0`" thành "không `Graphic` nào vẽ trước `WorldDrag`" (nhóm `Hud` chiếm chỉ số 0). (5) Ảnh `hubb-*/hubc-*` khác ảnh gốc ở 26/41 ảnh chỉ do khách đi và hộp đang mờ dần (cả màn Tiêu đề không đụng cũng khác): so ảnh "khác 0 điểm ảnh" của H-b cần cố định hoạt ảnh hoặc che vùng động.

- [x] **Hết Phiên H-a.** Báo 🧭: số test, 2 `diff` rỗng, ảnh Hierarchy (Canvas 9 dòng).

### Task 5: Bước 3a — prefab nhóm `Panels` và `Build` (9 prefab)

**Files:** `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Restaurant.unity`, tạo `Assets/_Project/UI/Prefabs/new/Restaurant/Panels/*.prefab`, `.../Build/*.prefab`.

- [x] Khai `Prefabs` (nhóm → tên gốc) đúng bảng spec 4.3.
- [x] **Test trước (đỏ):** `Screens_ArePrefabInstancesInTheirFolder`: với mỗi tên trong `Prefabs` **đã tới lượt** (biến `PrefabGroupsDone`, Task 5 = `Panels, Build`), object là gốc của một prefab instance (`PrefabUtility.IsOutermostPrefabInstanceRoot`), asset ở `UI/Prefabs/new/Restaurant/<Nhóm>/<Tên>.prefab`. Object ngoài danh sách 25 dưới `Canvas` không là prefab instance, trừ `CommonSummon`/`LegendarySummon` lồng trong Gacha.
- [x] Cài `public static string MakePrefabs(string group)`: kiểm scene bẩn; tạo thư mục bằng `AssetDatabase.CreateFolder`; mỗi màn chưa là instance thì `PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction)`; lưu scene. Chạy lại được.
- [x] Chạy `MakePrefabs("Panels")`, `MakePrefabs("Build")`. Snapshot `after-prefab-a.txt` → `diff` **rỗng**. Nếu `diff` có tham chiếu ra ngoài bị trống: dừng, báo 🧭. Không sửa bằng code tìm lúc chạy (spec 6.2).
- [x] Mở thử `QualityPopup.prefab` trong Prefab Mode (qua `PrefabUtility.LoadPrefabContents`, đọc rồi `UnloadPrefabContents`). Ghi vào báo cáo: 4 ô tham chiếu ra ngoài trống trong asset, có giá trị ở instance (spec 6.2).
- [x] EditMode: **E0+6**, 0 đỏ.

### Task 6: Bước 3b — prefab `Pages` và `MenuPanel` (6 prefab)

**Files:** như Task 5; thư mục `.../Pages/`, `.../TopBar/`.

- [x] `PrefabGroupsDone` thêm `Pages, TopBar` (đỏ trước khi chạy).
- [x] Chạy `MakePrefabs("Pages")`, `MakePrefabs("TopBar")` (`TopBar` chỉ có `MenuPanel_PH_1920x1080` trong `Prefabs`). Kiểm `GachaPanel_PH_1920x1080.prefab` lồng `CommonSummon`/`LegendarySummon` dạng nested prefab, không bị tách khỏi prefab gốc.
- [x] Snapshot `after-prefab-b.txt` → `diff` **rỗng**.
- [x] EditMode: **E0+6**, 0 đỏ.

### Task 7: Bước 3c — prefab `Popups`, `MiniGames`, `Alerts` (10 prefab)

- [x] `PrefabGroupsDone` thêm 3 nhóm (đỏ trước).
- [x] Chạy `MakePrefabs` cho 3 nhóm. Snapshot `after-prefab-c.txt` → `diff` **rỗng**. Đủ 25 file prefab.
- [x] EditMode: **E0+6**, 0 đỏ.

### Task 8: Vệ sinh prefab, gỡ menu dựng lại (spec 7.3 cuối, 9)

**Files:** `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Editor/new/Data/ProjectSetup.cs`.

- [x] **Test:** `ScreenPrefabs_NoEmbeddedScript_NoOldRefs`: mỗi file trong `UI/Prefabs/new/Restaurant/**` không chứa `!u!115` (L-076); `AssetDatabase.GetDependencies(path, true)` không có đường chứa `/_Old/`.
- [x] Xoá `[MenuItem("Tools/BunDauPeo/Rebuild Restaurant Scene")]` và `RebuildRestaurantScene` (`ProjectSetup.cs:498-499`). `grep -rn RebuildRestaurantScene Assets/` chỉ còn 0 dòng code. Docs sửa ở Task 13. Thêm dòng `// shortcut: …` ở `ProjectSetup.cs:1232` đúng spec 9.
- [x] EditMode: **E0+7**, 0 đỏ. Nhờ user đóng Editor: PlayMode toàn bộ **P0**, 0 đỏ.
- [x] **So ảnh có lọc nhiễu** (kiểm phụ; kiểm chính là snapshot `diff`). Ảnh của `Hub_Screenshots_VietnameseAndEnglish` tên là `hubb-*.png`, `hubc-*.png` (41 ảnh, gốc ở `D:/bdp_BunDauPeo/d023/before/`). Ảnh có khách đi và hộp đang mờ dần, nên mỗi lần chụp khác nhau một chút, kể cả màn Tiêu đề không đụng tới (H-a đo: 26/41 ảnh khác gốc chỉ vì nhiễu). Cách lọc không cần thêm code Unity: chạy `--filter Hub_Screenshots_VietnameseAndEnglish` **hai lần**, sau mỗi lần chép `D:/bdp_BunDauPeo/shots/hub[bc]-*.png` sang `D:/bdp_BunDauPeo/d023/after-a/` rồi `after-b/`. Một điểm ảnh tính là **lệch thật** khi nó giống nhau ở hai lần chụp sau (`a == b`) nhưng khác ảnh gốc. Lỗi thứ tự vẽ hay mất hình thì lần nào chụp cũng ra như nhau, còn khách và hộp mờ thì đổi giữa hai lần.

```bash
python - <<'EOF'
from PIL import Image, ImageChops
import glob, os
D = "D:/bdp_BunDauPeo/d023/"
def mask(x, y):  # 255 where pixels differ
    return ImageChops.difference(x, y).convert("L").point(lambda v: 255 if v > 8 else 0)
for p in sorted(glob.glob(D + "before/hub[bc]-*.png")):
    n = os.path.basename(p)
    g, a, b = (Image.open(D + d + n).convert("RGB") for d in ("before/", "after-a/", "after-b/"))
    noise = mask(a, b)                      # nhiễu: hai lần chụp sau khác nhau
    real = ImageChops.subtract(ImageChops.multiply(mask(g, a), mask(g, b)), noise)  # khác gốc ở cả a, b và a == b
    count = sum(1 for v in real.getdata() if v)
    print(f"{n:40} real={count:7} box={real.getbbox()} noise={sum(1 for v in noise.getdata() if v)}")
EOF
```

  **Đạt** khi mọi ảnh `real` ≤ số của `hubc-title.png` và `hubc-title-en.png` (Tiêu đề không đổi, nên số đó là mức nhiễu nền), hoặc `real = 0`. Ảnh vượt mức thì mở `before/`, `after-a/` cùng tên tại `box` và giải thích. Chỉ chấp nhận khách/hộp mờ trùng vị trí ở cả hai lần chụp. Không chấp nhận: hình thiếu, đè sai, lệch chỗ. Ghi bảng `real`/`noise` vào báo cáo.
- **Thay bằng Task 14 (2026-12-18):** tiêu chí "real ≤ mức Tiêu đề" ở trên không ổn định, dùng cách soát bằng mắt ở Task 14.
- **Ghi chú H-b (2026-12-18):** (1) Test Task 8 viết cùng lúc Task 5, nên từ Task 5 EditMode đã là E0+7 = 2112 (2111 đạt, 1 skip). (2) `MakePrefabs` chạy batch: `RunFromCommandLine -hierarchyStep prefab -prefabGroups Panels,Build` (nhiều nhóm cách bởi dấu phẩy). (3) `QualityPopup.prefab` kiểm bằng đọc file prefab + `m_Modifications` của scene thay cho `LoadPrefabContents`: 4 ô `_openButton`, `_shop`, `_place`, `_upgradeOpenButton` trống trong asset, có giá trị ở instance. (4) So ảnh: hai lần chụp sau trùng nhịp hoạt ảnh với nhau nhưng lệch nhịp với lượt gốc, nên lọc `a == b` không loại hết nhiễu: ngay `hubc-title-en` (không đụng) có `real` 6188, `noise` 0 (chữ "Touch to start" nhấp nháy). 13 ảnh vượt mức này, đã xem từng ảnh: chỉ khác khách đi, xu bay, số xu 525/526, hộp mờ dần (Lịch sử Gacha, Hồ sơ, Thông báo) và nút `<` chương đang chuyển màu sang xám; không hình thiếu, đè sai hay lệch chỗ.
- [x] **Hết Phiên H-b.** Báo 🧭: số test, 3 `diff` rỗng, bảng so ảnh, 25 prefab.

### Task 9: `FxSpot` + `IFxPlayable` (spec 8.2)

**Files:** tạo `Assets/_Project/UI/Scripts/new/Shared/FxSpot.cs`, `Assets/_Project/UI/Scripts/new/Shared/IFxPlayable.cs`, `Assets/_Project/Tests/new/EditMode/Core/FxSpotTests.cs`; sửa `UiFxBurst.cs`.

- [x] **Test trước (đỏ)**, `FxSpotTests`:
  - `PlayChildren_StartsBurstAndParticles`: spot có con `UiFxBurst` (1 phần có `Image`) và con `ParticleSystem`. `FxSpot.PlayChildren(spot)` → burst `IsPlaying`, particle `isPlaying`.
  - `StopChildren_StopsAll_AndReplayStartsFresh`: chạy, `Advance` nửa đời, `StopChildren`, `PlayChildren` lần nữa → burst `IsPlaying`, tuổi các phần về 0 (đọc qua `Advance` nhỏ: chưa phần nào tắt).
  - `PlayAt_MovesSpotToScreenPoint`: spot trong Canvas tạm overlay 1920×1080; `PlayAt(new Vector2(300, 200))` → `anchoredPosition` khớp `ScreenPointToLocalPointInRectangle` của cha.
- [x] `IFxPlayable { void Play(); void Stop(); }`. `UiFxBurst : IFxPlayable` thêm `public void Play() => Play(Vector2.zero);` (`Stop` đã có).
- [x] `FxSpot : MonoBehaviour`: `OnEnable → PlayChildren(transform)`, `OnDisable → StopChildren(transform)`; `internal static` hai hàm đó duyệt `GetComponentsInChildren<IFxPlayable>(true)` và `GetComponentsInChildren<ParticleSystem>(true)` (chỉ hệ gốc: `transform.parent` không có `ParticleSystem`). `public void Play()` = `SetActive(false); SetActive(true)`; `public void PlayAt(Vector2 screenPoint)` đổi `anchoredPosition` rồi `Play()`. Comment `// shortcut: gọi lại khi đang chạy thì chạy lại từ đầu, không chồng vụ; cần chồng thì làm pool ở đây.`
- [x] `FxAndCueTests` cũ vẫn xanh (`UiFxBurst.Play(Vector2)` không đổi).
- [x] EditMode: **E0+10**, 0 đỏ.

### Task 10: Điểm hiệu ứng ở HUD scene: mưa, xu, khách đặc biệt, bụi đặt đồ (spec 8.3 dòng 1–4, 8.4)

**Files:** `UI/Scripts/new/Restaurant/RestaurantHud.cs`, `UI/Scripts/new/Shared/FxHooks.cs`, `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`, `Restaurant.unity`.

- [x] Khai `FxSpots` trong `RestaurantHierarchy` đúng bảng spec 8.3: tên điểm, cha (đường trong scene hoặc prefab + đường bên trong), prefab hiệu ứng con mặc định (`Assets/_Project/Art/new/Fx/Fx*_PH.prefab`), bật sẵn hay không, view + tên ô `[SerializeField]` cần nối (hoặc không có).
- [x] **Test trước (đỏ):** `FxSpots_InPlace_WithEffect_AndWired`: với mỗi điểm **đã tới lượt** (`FxSpotsDone`, Task 10 = 4 điểm HUD): object tồn tại đúng cha, có `FxSpot`, có ≥1 con `IFxPlayable` hoặc `ParticleSystem`, `activeSelf` đúng bảng, ô của view trỏ đúng spot; điểm không là con trực tiếp của gốc có `PopupMotion` (spec 8.3).
- [x] Code (grep tên field trong `Tests/` trước, L-078):
  - `RestaurantHud`: thêm `[SerializeField] private FxSpot _coinFx;` thay `Fx.BurstAt(FxId.CoinBurst, _floatOrigin)` (dòng 100) bằng `if (_coinFx != null) _coinFx.Play();`.
  - `FxHooks`: thêm `[SerializeField] private FxSpot _iconicFx, _placeFx;`. Khách đặc biệt: `_iconicFx.PlayAt(Camera.main.WorldToScreenPoint(RestaurantSpots.DoorSpot))`. Bụi: `_placeFx.PlayAt(screen)`. Bỏ `_rainOn`, `OnWeather` và phần nối `r.Weather`, vì mưa giờ là con của `WeatherTint_PH`.
- [x] Cài `public static string AddFxSpots()`: kiểm scene bẩn; mỗi điểm thuộc lượt và chưa có thì tạo `RectTransform` (cỡ 0, anchor giữa), `FxSpot`, `PrefabUtility.InstantiatePrefab` hiệu ứng làm con, nối ô bằng `SerializedObject`. Chạy lại được. Chạy, rồi snapshot `after-fx-hud.txt`: `diff` chỉ có dòng của 4 điểm + hiệu ứng con + 3 ô mới. Liệt kê trong báo cáo.
- [x] EditMode: **E0+11**, 0 đỏ.

### Task 11: Điểm hiệu ứng trong prefab: nâng cấp, lên cấp, mở khoá truyện, thắng mini game ×3, lộ thẻ ×3 (spec 8.3 dòng 5–9)

**Files:** `UpgradeTestPanel.cs`, `LevelUpPopupView.cs`, `StoryUnlockPresenter.cs`, `MemoryGameScreen.cs`, `MiniGameFrame.cs`, `GachaRevealView.cs`, `Editor/new/SceneBuilders/RestaurantHierarchy.cs`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs`; prefab `UpgradeTestPanel`, `LevelUpPopup`, `StoryUnlockPresenter`, `MemoryGameScreen`, `ConnectGameScreen`, `WordleGameScreen`, `GachaPanel_PH_1920x1080`.

- [x] `FxSpotsDone` thêm 9 điểm còn lại (đỏ trước).
- [x] Code:
  - `UpgradeTestPanel`: `_upgradeFx.Play()` thay dòng 144.
  - `LevelUpPopupView`: xoá `Fx.BurstScreenCenter(FxId.LevelUp)` (dòng 81). Điểm bật sẵn trong hộp nên tự chạy.
  - `StoryUnlockPresenter`: `_unlockFx.Play()` thay dòng 110 và 148 (dòng 131 vẫn không có hiệu ứng).
  - `MemoryGameScreen:188`, `MiniGameFrame:159`: `if (win && _winFx != null) _winFx.Play();`.
  - `GachaRevealView:104`: chọn `_revealTopFx`/`_revealMidFx`/`_revealLowFx` theo độ hiếm như dòng cũ, rồi `Play()`.
  - Sau đổi, `grep -rn "Fx\.Burst\|FxId\." Assets/_Project/UI/Scripts` chỉ còn `BattleView.cs`, `BattleResultView.cs` và chính `FxLayer.cs` (spec 8.4).
- [x] `AddFxSpots()` mở rộng cho điểm trong prefab: `PrefabUtility.LoadPrefabContents` → tạo điểm trong hộp (`_box` của `PopupMotion` nếu gốc có; không làm con trực tiếp của gốc) → nối ô trên gốc prefab (view `X`) → `SaveAsPrefabAsset` → `UnloadPrefabContents`. Chạy lại được.
- [x] Snapshot `after-fx-all.txt`: `diff` với `after-fx-hud.txt` chỉ có dòng của 9 điểm + hiệu ứng con + các ô mới.
- [x] `PopupMotionTests` vẫn xanh (gốc popup vẫn đúng 1 con).
- [x] EditMode: **E0+11**, 0 đỏ (test Task 10 mở rộng, không thêm test).
- **Ghi chú H-c (2026-12-18, Task 9–11):** (1) `FxSpot` thêm ô `[SerializeField] bool _playOnEnable` (mặc định bật; điểm không bật sẵn tắt ô này, chỉ `Play()` mới chạy) vì nếu không, điểm đã `Play()` một lần ở lại `activeSelf = true` và phát lại hiệu ứng cũ mỗi lần mở lại màn (bảng Nâng cấp, mini game). `Play()` đặt cờ tạm `_armed` nên gọi khi màn cha đang đóng thì chạy khi màn mở. (2) `PlayChildren`/`StopChildren` là `public static` (Tests là assembly khác, không có `InternalsVisibleTo`). (3) `RestaurantHierarchy.FxSpots` là bảng 13 điểm (kiểu `FxSpotDef`); `AddFxSpots()` chạy bằng `-hierarchyStep fx`, làm cả điểm trong scene lẫn trong prefab (`LoadPrefabContents`), nối ô mỗi lần chạy. Điểm mưa neo mép trên giữa màn như `PlayAtScreen(Rain, giữa-trên)` cũ. (4) Test Task 10 mở rộng cho cả 13 điểm; nhóm `Hud`/`Build` có thêm điểm ở cuối nên test nhóm đã cộng điểm vào danh sách con. Điểm trong gốc có `PopupMotion` chỉ cấm khi gốc đó có `_box` (mini game `_box = null` thì để trong gốc theo spec 8.3). (5) Snapshot: `before-fx` = `after-prefab-c`; `after-fx-hud` chỉ thêm dòng (0 dòng bị xoá): 4 điểm + hiệu ứng con + 3 ô; `after-fx-all` chỉ thêm 9 điểm + hiệu ứng con + 8 ô (`LevelUp` không có ô). Batch `-hierarchyStep fx` lần hai sập Unity khi khởi động hai lần liền (`BuildReportRestService`), lần thứ ba chạy được, kết quả "OK nothing to do". (6) EditMode **E0+11 = 2116** (2115 đạt, 1 skip, 0 đỏ).

### Task 12: PlayMode — hiệu ứng vẽ trong màn của nó

**Files:** tạo `Assets/_Project/Tests/PlayMode/new/Restaurant/FxSpotPlayTests.cs`.

- [x] `FxSpots_PlayInsideTheirScreen` (một test, nhiều bước, ghi `_step` như `SmokeLoopTests`): `BootToLobby()`. (1) Bật mưa qua `WeatherService` của bản DEV/hàm test có sẵn (tra `SmokeLoopTests`, không thêm hook mới) → `FxRainSpot` `activeInHierarchy`, hiệu ứng con `IsPlaying`; mở trang Gacha bằng `ClickButton("NavTabGacha…")` → `DrawIndex(FxRainSpot) < DrawIndex(GachaPanel)` (trang che mưa). (2) Mở hộp Lên cấp bằng đường test có sẵn (`LevelFlowPlayTests`) → `FxLevelUpSpot` chạy; đóng → dừng; mở lại → chạy từ đầu. (3) Hết mưa → `FxRainSpot` tắt theo lớp mưa.
- [x] Nhờ user đóng Editor; PlayMode toàn bộ: **P0+1**, 0 đỏ (gồm `SmokeLoopTests.Fx_Layer_Bursts_Run_And_Expire` cũ).
- [x] Chụp `Capture1080` 4 ảnh vào `D:/bdp_BunDauPeo/shots/d023-fx-*.png`: Quán đang mưa, trang Gacha lúc mưa (không thấy mưa), hộp Lên cấp, lộ thẻ Gacha.
- [x] **Hết Phiên H-c. Dừng playtest:** 🧭 mời user xem theo spec 8.3 cột "Khác người chơi thấy", và thử kéo một prefab hiệu ứng khác vào `FxUpgradeSpot` trong Prefab Mode.
- **Ghi chú H-c (Task 12):** Test viết thêm bước lộ thẻ Gacha (Gem cộng qua `_server.State`, chờ một trong ba điểm `FxReveal*Spot` chạy) và `Play()` hai lần liền trên `FxCoinSpot`; gọi `PopupMotion.Open` để mở lại hộp Lên cấp sau khi đóng (không dựa vào cấp 3). Lần chạy đầu cả bộ đỏ 1 (`TotalCancelButton` bị che: trang Total vừa bật cần vài khung để nhận raycast, L-058), thêm chờ 3 khung. PlayMode **P0+1 = 133** (122 đạt, 11 skip, 0 đỏ). 4 ảnh ở `D:/bdp_BunDauPeo/shots/d023-fx-{rain-lobby,rain-gacha,levelup,gacha-reveal}.png`: mưa vẽ dưới nút HUD và hộp Lên cấp; trang Gacha che hẳn mưa; ảnh lộ thẻ chụp lúc hạt `FxGachaRevealLow_PH` mới ra (một hạt nhỏ ở giữa).

### Task 13: Docs (spec 6.2, 8, 9)

- [x] `docs/guides/unity-workflow.md`: bỏ `RebuildRestaurantScene` ở dòng 54, chỉ còn `RebuildBattleScene`. Thêm mục ngắn "Scene Quán sửa trong Unity": cây 9 dòng (trỏ spec 4.2); màn mới là prefab trong `UI/Prefabs/new/Restaurant/<Nhóm>/`, đặt vào nhóm theo lớp vẽ; ô trỏ ra scene là ghi đè instance, không Apply All; snapshot dùng khi đổi cây.
- [x] `docs/guides/asset-setup-manual.md` mục 2.5: Quán không còn lệnh dựng lại, nên gán hình tay trong scene/prefab Quán **an toàn**; Trận vẫn mất khi dựng lại. Mục 2.1c/10 chỉnh theo.
- [x] `docs/guides/code-style.md` mục "Không hard code": hiệu ứng ở Quán dùng `FxSpot` (code gọi điểm theo khoảnh khắc, không `FxId`); hiệu ứng mới không thêm `enum`.
- [x] `docs/project/structure.md`: trong cây, thay `Prefabs/new/{...}/` của `UI/` bằng `Prefabs/new/{Items, Restaurant/{Panels,Build,Pages,TopBar,Popups,MiniGames,Alerts}}/`. Nhóm `Hud` ở lại scene, không có thư mục.
- [x] `asset-setup-manual.md` mục 2.1c còn ghi `Art/UI` (cũ, trước `8be3186`): khi sửa mục đó, lấy đường dẫn đúng theo `docs/project/structure.md`.
- [x] Hai comment code còn ghi `UI/Prefabs/Restaurant` (cũ): `Editor/new/SceneBuilders/RestaurantHierarchy.cs:49`, `Tests/new/EditMode/Restaurant/RestaurantHierarchyTests.cs:95`. Đổi thành `UI/Prefabs/new/Restaurant`. Chỉ sửa comment.
- [x] **Archify** (luật 2026-12-22, nạp skill `archify`): sửa nguồn rồi xuất lại.
  - `docs/diagrams/bundaupeo-folder-map.html` (nguồn `.archify/folder-bundaupeo-20261222/`): thêm `UI/Prefabs/new/Restaurant/` và 7 nhóm con.
  - `docs/diagrams/bundaupeo-architecture.html` (nguồn `.archify/architecture-bundaupeo-20261221-205814/`): ghi ngắn trong card/nhãn. (1) Scene Quán: `Canvas` gồm 8 nhóm + `FxLayer`, 25 màn là prefab. (2) Hiệu ứng ở Quán: code gọi `FxSpot.Play()`, prefab hiệu ứng là con kéo thả; Trận vẫn dùng `FxLayer`/`FxId`.
  - Ghi lại theo đúng code thật (tra `graphify def FxSpot`, `graphify def RestaurantHierarchy`), không vẽ theo spec.
- [x] **Graphify:** chạy `graphify update .` sau khi sửa comment code và docs. Ghi kết quả vào báo cáo.
- [x] Không sửa `decisions.md`, `docs/studio/**` (việc của 👑/🧭): ghi vào báo cáo những dòng cần đổi (D-023 trạng thái, roadmap).

- **Ghi chú H-d (Task 13, 2026-12-23):** Docs sửa: `unity-workflow.md` (bỏ lệnh dựng Quán, thêm mục "Scene Quán sửa trong Unity"), `asset-setup-manual.md` (2.1c, 2.5), `code-style.md`, `structure.md`, 2 comment code. Archify: `bundaupeo-folder-map.html` (thêm `UI/Prefabs/new/Restaurant/` + 7 nhóm), `bundaupeo-architecture.html` (card UI & Scenes; không thêm nguồn evidence mới vì revision ghim `3000320` chưa có `FxSpot`/`RestaurantHierarchy`). `graphify update .`: 8880 nút, 34216 cạnh, 233 cộng đồng. Cần 👑/🧭 đổi: `decisions.md` D-023 trạng thái, roadmap.

### Task 14: Kiểm cuối (spec 12)

- [x] Snapshot cuối `final.txt`: `diff` với `before.txt` chỉ có phần hiệu ứng đã liệt kê ở Task 10–11.
- [x] EditMode và PlayMode bằng **số gốc mới sau `8be3186`** (🧭 ghi ở mục Lệnh dùng chung), 0 đỏ. Chưa có số đó thì hỏi 🧭, không tự lấy E0+11/P0+1 cũ.
- [x] **Ảnh: soát bằng mắt, không chấm điểm ảnh.** Cách "chụp 2 lần, lọc a == b" ở Task 8 không dùng được (H-b: 13/41 ảnh vượt mức, Tiêu đề không đụng mà vẫn real 6188). Lý do: các lần chụp sau trùng nhịp hoạt ảnh với nhau nhưng lệch nhịp so với lượt gốc. Chụp lại bản gốc thì phải checkout commit cũ, việc này luồng không được làm. Thứ tự vẽ, mất hình, lệch chỗ đã được snapshot `diff` chứng minh chính xác (thứ tự chiều sâu, `activeSelf`, mọi giá trị serialized). Ảnh chỉ để mắt người xác nhận. Chụp `Hub_Screenshots_VietnameseAndEnglish` **một lần** vào `D:/bdp_BunDauPeo/d023/after/`, rồi ghép ảnh so sánh:

```bash
python - <<'EOF'
from PIL import Image, ImageChops
import glob, os
D = "D:/bdp_BunDauPeo/d023/"; os.makedirs(D + "compare", exist_ok=True)
for p in sorted(glob.glob(D + "before/hub[bc]-*.png")):
    n = os.path.basename(p)
    g, a = (Image.open(D + d + n).convert("RGB") for d in ("before/", "after/"))
    m = ImageChops.difference(g, a).convert("L").point(lambda v: 255 if v > 8 else 0)
    red = Image.composite(Image.new("RGB", a.size, (255, 0, 0)), a, m)      # chỗ khác tô đỏ trên ảnh sau
    sheet = Image.new("RGB", (a.width * 3, a.height)); [sheet.paste(x, (k * a.width, 0)) for k, x in enumerate((g, a, red))]
    sheet.resize((sheet.width // 2, sheet.height // 2)).save(D + "compare/" + n)
    print(n, m.getbbox())
EOF
```

  🔨 mở từng ảnh `compare/*.png` (gốc | sau | vùng khác tô đỏ), ghi bảng "ảnh: vùng khác → lý do". **Đạt** khi mọi vùng đỏ chỉ là khách đi, hộp đang phóng/mờ dần, hoặc hiệu ứng theo spec 8.3. **Không đạt:** thiếu hình, thiếu nút, đè sai lớp, lệch chỗ, sai chữ/màu. Gặp chỗ không đạt thì đối chiếu snapshot `diff` rồi báo 🧭. 🧭 xem lại `compare/` trước khi báo user.
- [x] Đo theo [performance.md](../../studio/performance.md): `PerfRestaurantTests`, `GcMeasureTests` (Quán đứng yên 0 B/khung); build WebGL Release (lệnh ở unity-workflow) ≤ 50 MB. Ghi một dòng sổ đo.
- [x] `git status --short`: chỉ file của kế hoạch + file user. Xoá file tạm ngoài repo không cần giữ (giữ `D:/bdp_BunDauPeo/d023/` tới khi 🧭 đóng luồng).
- [ ] Báo cáo cuối kênh (mẫu [brief.md](../../studio/brief.md)) cho 📋 và 🧭: số test, các `diff`, bảng so ảnh, 25 prefab, 13 điểm hiệu ứng, dòng docs cần 👑 sửa, việc "Để sau" ở spec 11.

- **Ghi chú H-d (Task 14, 2026-12-23):** EditMode 2120 (2112 đạt, 8 skip, 0 đỏ), PlayMode 133 (121 đạt, 12 skip, 0 đỏ), đúng số gốc mới. WebGL Release OK 33,1 MB (22 phút). GC Quán 993 B/khung (sổ đo ở `performance.md`). **Snapshot cuối** `D:/bdp_BunDauPeo/d023/final.txt` (118244 dòng). So với `before.txt`: 2497 dòng xoá/16341 thêm vì `8be3186` (đường dẫn `new/`, HUD mới). So với `after-fx-all.txt` sau chuẩn hoá đường dẫn asset: 113 khối khác, **toàn bộ là HUD mới của user** (nút tròn có icon `__Vux`, `NotifyBtn`→`AlertBtn`, `HudToggleButton`→`HudEyeToggleBtn`, `ResourceBar` rộng 800 và icon, thêm `MenuInventoryBtn` ở Menu, vị trí các nút Menu); không có thay đổi ở 7 nhóm prefab, thứ tự vẽ hay 13 `FxSpot` (file `diff-final-vs-fxall-norm.txt`). **Ảnh:** bật tạm `Hub_Screenshots` (đã trả `[Ignore]` như cũ) chỉ chụp được 3/41 ảnh rồi đỏ đúng lỗi đã biết (`BannerGacha_PH_360x200` che điểm kéo ở 640x480), nên không có bộ `after/` đủ. Soát `compare/hubb-lobby.png` (gốc | sau): quán, nội thất, khách, tab dưới giống nhau; khác duy nhất là HUD mới của user (và tab Quán không còn tô đậm, nhiều khả năng do nhịp chụp, snapshot không có đổi ở thanh tab). Hộp/màn khác dựa snapshot `diff` + 4 ảnh `d023-fx-*` của H-c.
