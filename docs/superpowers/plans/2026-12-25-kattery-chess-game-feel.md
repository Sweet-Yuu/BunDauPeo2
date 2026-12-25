# Trận cờ: game feel — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) để làm kế hoạch này từng task (🧭 chọn cách, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

> **Trạng thái:** spec user duyệt 2026-12-25 ("Duyệt spec"); chờ 🧭 mở phiên 🔨.

**Goal:** Đòn đánh, chiêu và Ulti trong Trận cờ có lực, mỗi mèo và mỗi chiêu có nhịp riêng, chỉ bằng phần trình diễn.

**Architecture:** Cảnh phóng to đổi từ "chờ mốc rồi gọi hoạt ảnh" sang một `DuelTimeline` thuần C#: đưa giây vào, trả tư thế hai mèo ra, nên tạm dừng và x2 tự đúng và test được không cần scene. Trên bàn cờ, chuyển động là tween thủ công (`UiTween`, `manual: true`) như hiện nay. Nhịp riêng là số trên `CharacterDefinition` và `ChessSkillDefinition`, không xuất ra `GameData`.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI, DOTween qua `UiTween`, Unity Test Framework, CLI `unity`. Không thêm package.

**Spec:** [2026-12-25-kattery-chess-game-feel-design](../specs/2026-12-25-kattery-chess-game-feel-design.md). Mọi con số lấy **đúng** spec mục 2 và 3. **Demo:** [mockup](../specs/2026-12-25-kattery-chess-game-feel-mockup.html); công thức chuyển động là các hàm `duelCase` (`strike`, `struck`, `trail`), `skill`, `hop`, `shakeX`, `num`, `flash` trong đó. File có ảnh nhúng rất dài: `grep -n "^function duelCase"` rồi đọc theo số dòng, đừng mở cả file.

## Global Constraints

- **Một phiên 🔨, cần Khoá Unity.** Không chạy song song với phiên khác sửa scene hay code Trận cờ. Task 1 trước; Task 2 và 3 đều sửa `ChessEventPlayer` và `ChessBattleBuilder` nên làm lần lượt.
- Không đổi `Rules/`, server, `GameData`, luật chơi, kết quả trận. Không deploy.
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`; sửa builder rồi chạy. Không đọc `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (ghi câu này vào prompt mọi subagent).
- Thời gian trận chỉ đến từ `ChessEventPlayer.Tick` và `DOTween.ManualUpdate`. Không `Time.timeScale`, không `Fx.Shake`, không tween `manual: false` trong Trận cờ.
- Hình là object có sẵn trong scene hoặc prefab, tên `<Tên>_PH_<w>x<h>`, component `Image`; không vẽ bằng code lúc chạy. Chữ trong trận ≥ 28 px, qua bảng chữ vi và en. Màu ở `UiPalette`, số ở `UiTuning`.
- Không cấp phát bộ nhớ theo từng khung hình trong `Tick` và các hàm tư thế (dùng struct).
- Test: không `[TestCase]` (L-012); tách hàm tĩnh cho MonoBehaviour (L-029, L-034); bấm bằng `UiDriver` (L-036).
- Lệnh: khối "Lệnh dùng chung" trong [kế hoạch Item](2026-12-23-kattery-item-inventory.md). Dựng lại dữ liệu: `ChessDataSetup.Run`; scene: `ChessBattleBuilder.Rebuild`.
- **Số gốc:** đo trước Task 1 và ghi vào đây: EditMode **E0** = 2479 đạt/2487, PlayMode **P0** = 143 đạt/156, dotnet 61/61 (🧭 đo 2026-12-25, cây chưa đổi). Đỏ có sẵn thì dừng, báo 🧭.

## Review Focus

1. **Vua chết giữa Ulti nhiều quân, hoặc trận hết khi bàn đang tối:** hộp kết quả hiện trên bàn sáng, không sót lớp tối, chớp, "Tổng" hay bàn lệch. Test ở Task 3.
2. **Tạm dừng rồi bỏ trận:** vào trận sau hoặc màn Đội hình, mèo vẫn cử động (cờ tạm dừng dùng chung phải được trả lại). Test ở Task 4.
3. **Một quân đi hai lần liền (Lướt đôi), hoặc bấm chọn dồn dập:** nhún cũ chưa xong đã nhún mới, hết thì hình đúng cỡ, đúng hướng mặt. Test ở Task 3.
4. **Mèo thiếu bộ hoạt ảnh, hoặc bộ ảnh thật sau này có số khung khác:** không lỗi, giữ khung gần nhất. Test ở Task 2.
5. **Người đánh chết vì bị đánh trả:** ngã trong cảnh phóng to, bên kia không nhảy vào ô, bàn cờ khớp `ChessState`. Test ở Task 2.

## Điều hướng agent

- **Đọc:** spec; `UI/Scripts/new/Combat/{ChessEventPlayer,DuelView,DuelSideView,UltimateStrip,ChessPieceView,ChessBoardView,ChessBattleView}.cs`; `UI/Scripts/new/Shared/{UiTween,FramePlayer,UiTuning,UiPalette}.cs`; `Editor/new/SceneBuilders/ChessBattleBuilder.cs`; `Editor/new/Data/ChessDataSetup.cs`. (Đường dẫn tính từ `Assets/_Project/`.) Tra bằng graphify trước.
- **Lesson:** `Grep "#ui\|#combat\|#process" docs/lessons/lesson.md -A 4`; đọc kỹ L-059 (Image Filled cần sprite), L-071, L-079, L-099.

---

### Task 1: Số chỉnh, nhịp riêng, cài đặt

**Files:**
- Modify: `UI/Scripts/new/Shared/{UiTuning,UiPalette,UiTween,FramePlayer}.cs`, `Characters/Scripts/new/Data/{CharacterDefinition,ChessSkillDefinition}.cs`, `Core/Scripts/new/Save/{PlayerSave,BattleSettings}.cs`, `Editor/new/Data/ChessDataSetup.cs`, `UI/Scripts/new/Combat/ChessBattleView.cs` (chỉ `Speed`)
- Test: `Tests/new/EditMode/Core/UiTuningTests.cs`, `Tests/new/EditMode/Chess/ChessFeelTests.cs` (mới), `ChessAimDuelTests.cs`

**Interfaces — Produces:**
```csharp
// UiTuning.cs — UiTuning.Current.ChessFeel; mọi field có [Tooltip] tiếng Việt
public sealed class HitStyle { public float Stop, ShakePx, ShakeSeconds, KnockPx, FxScale; public int NumberSize; }
public sealed class ChessFeelTuning {
  [Min(0.01f)] public float Pace = 1f;
  public HitStyle Normal, Crit, Kill, King;          // spec 3.1, bảng bốn bậc
  public float ZoomSeconds = .22f, WindUpAt = .14f, WindUpPx = 46f, ReachPx = 390f, Squash = .10f;
  public float CounterGap = .13f, CounterWindUp = .7f, HoldSeconds = .5f, KillSeconds = .55f, KingSeconds = .85f;
  public float FlySeconds = .30f, KingFlySeconds = .46f, FlyHeight = 90f, KingFlyHeight = 150f, CameraPush = 1.08f;
  public float NumberPop = 1.7f, DigitGap = .03f, DigitSeconds = .13f, NumberWhite = .08f, TrailSeconds = .24f;
  public float HopPx = 26f, LandSeconds = .13f, IdleFps = 2.5f, SelectSeconds = .28f;
  public float MultiHitGap = .10f, TotalSeconds = .8f, KingFlash = .45f, UltiFlash = .40f;
}
// CharacterDefinition: [SerializeField] float _attackWindUp, _attackLunge → public AttackPace AttackPace
public readonly struct AttackPace { public readonly float WindUp, Lunge; public AttackPace(float windUp, float lunge); }
// ChessSkillDefinition: [SerializeField] float _castSeconds, _stripSeconds → CastSeconds, StripSeconds
// BattleSettings: bool Shake { get; set; }  ← PlayerSave.BattleShake = true
// UiTween: 0→1 theo ease, gọi pose(k); seconds ≤ 0 thì pose(1) và trả null
public static Tween Value(Component target, float seconds, Ease ease, Action<float> pose, bool manual = false)
// FramePlayer
public static bool Paused;                            // true: Update không chạy
public void Play(FrameClip clip, float speed, Action onDone = null, float startAt = 0f)
```
Xoá khỏi `ChessTuning`: `SkillSeconds, UltimateSeconds, DuelSeconds, DuelZoomSeconds, DuelHitSeconds, DuelCounterSeconds` ở Task 2 và 3, lúc hết chỗ dùng. Màu mới trong `UiPalette.Chess`: `HpTrail, HurtTint, HeavyNumber, UltiDim` (mã ở spec mục 6).

- [x] **Step 1: Đo số gốc** E0, P0, ghi vào Global Constraints.
- [x] **Step 2: Viết test (đỏ)**
  - `ChessFeel_Defaults_MatchSpec`: 4 × 6 số của bảng bốn bậc (Normal `0.07, 5, 0.15, 44, 1.5, 76`; Crit `0.11, 14, 0.22, 78, 1.83, 100`; Kill `0.14, 20, 0.28, 170, 2.16, 100`; King `0.20, 28, 0.40, 150, 2.49, 104`), và `Pace == 1`.
  - `Characters_AttackPace_MatchSpec`: 6 mèo đúng bảng 2.1. `Skills_CastAndStrip_MatchSpec`: 25 chiêu đúng bảng 2.2; chiêu thường có `StripSeconds == 0`.
  - `Pace_NotInGameData`: chuỗi JSON của `GameData` dựng từ asset không chứa `windUp`, `lunge`, `cast`, `strip` (không phân biệt hoa thường).
  - `Shake_DefaultOn_SavedAndReset`: save JSON cũ thiếu trường → `Shake == true`; tắt → `PlayerSave.BattleShake == false` và có lưu; Reset → `true`. Viết cạnh `Speed2_HalvesDurations_Remembered`.
  - `Speed_DividedByPace`: `Pace = 0.5` → `view.Speed == 2`; bật x2 → `4`. Trả lại `Pace` trong `finally`.
  - `UiTween_Value_ZeroSeconds_PosesEnd`; `FramePlayer_Paused_KeepsFrame`; `FramePlayer_StartAt_OffsetsFrame`.
- [x] **Step 3: Viết code.** `Speed => (Fast ? FastSpeed : 1) / Pace`. `ChessDataSetup`: thêm cột nhịp vào `CharacterTable`, `SkillTable`; `Ensure()` ghi vào asset đã có **chỉ khi số đang là 0**, để số user đã sửa không bị đè. Thêm 3 dòng chữ ở spec mục 6 vào `UiRows`.
- [x] **Step 4:** Chạy `ChessDataSetup.Run` hai lần; lần hai `git status` không đổi thêm. Test EditMode xanh. So `ServerModule/BunDauPeoServer/GameData.json` xuất lại: không đổi byte nào.

### Task 2: Cảnh phóng to theo dòng thời gian

**Files:**
- Create: `UI/Scripts/new/Combat/DuelTimeline.cs`, `UI/Scripts/new/Combat/HitNumber.cs`
- Modify: `DuelView.cs`, `DuelSideView.cs`, `ChessEventPlayer.cs`, `ChessPieceView.cs` (`Remove`), `ChessBattleBuilder.cs` (`BuildDuel`, `BuildDuelSide`, `BuildPlayer`), `UiTuning.cs`
- Test: `Tests/new/EditMode/Chess/DuelTimelineTests.cs` (mới), `ChessAimDuelTests.cs`

**Interfaces:**
- Consumes: `ChessFeelTuning`, `HitStyle`, `AttackPace`, `BattleSettings.Shake`, `UiTween.Value`.
- Produces:
```csharp
public enum HitTier { Normal, Crit, Kill, King }
public enum DuelClip { Idle, Attack, Hurt, Down }
public struct DuelPose { public DuelClip Clip; public int Frame; public Vector2 Offset, Scale; public float Angle, Red; } // Offset.x dương = về phía đối thủ
public sealed class DuelTimeline {                    // C# thuần, giây ở Pace 1
  public DuelTimeline(ChessFeelTuning feel, AttackPace first, HitTier firstTier, AttackPace? counter = null, HitTier counterTier = HitTier.Normal);
  public float Contact1 { get; } public float Contact2 { get; } /* -1 nếu không đánh trả */ public float End { get; }
  public DuelPose Attacker(float t); public DuelPose Target(float t);
  public float ShakeX(float t); public float Push(float t); public float Trail(int blow, float t); // Trail: 0 → 1
}
public static class HitFeel { public static float ShakeX(float elapsed, HitStyle style); public static HitTier Tier(bool crit, bool dies, bool king); }
public sealed class HitNumber : MonoBehaviour { public void Show(string text, Color color, int size, bool whiteFirst); } // từng chữ bật; chạy bằng UiTween.Value manual
// DuelView: float Show(ChessPieceView attacker, ChessPieceView target, ChessEvent hit, ChessEvent? counter, bool dies, bool shake) → End
```

- [x] **Step 1: Test dòng thời gian (đỏ).** Hậu `(0.20, 0.07)`, Tốt `(0.16, 0.06)`, sai số 0.001:
  - `Contact1 == 0.41`; `End`: thường `0.98`, chí mạng `1.02`, hạ gục `1.10`, hạ Vua `1.46`.
  - Tốt đánh trả Hậu: `Contact2 == 0.782`, `End == 1.352`. 36 cặp mèo có đánh trả: trung bình `End ≤ 1.50`.
  - `Attacker(Contact1)`: `Clip == Attack`, `Frame == 1`, `Offset.x == 390`. `Attacker(End)` và `Target(End)` khi không ai chết: `Offset == 0`, `Scale == 1`, `Angle == 0`, `Red == 0`.
  - Trong lúc khựng (`Contact1 + 0.03`) người đánh không đổi `Offset`. `Trail(0, Contact1) == 0`, `Trail(0, End) == 1`.
  - `ShakeX` bằng 0 trước `Contact1` và sau `ShakeSeconds`; biên độ không vượt `ShakePx`.
  - Đánh trả hạ gục: `Attacker(End).Clip == Down`, `Target(End).Clip == Idle`.
- [x] **Step 2: Viết `DuelTimeline`, `HitFeel`.** `Contact2 = Contact1 + stop1 + CounterGap + CounterWindUp × counter.WindUp + counter.Lunge`; `End = đòn cuối + stop + (HoldSeconds | KillSeconds | KingSeconds)`. Tư thế theo `strike`, `struck` trong demo. Test xanh.
- [x] **Step 3: Test cảnh (đỏ).** Sửa `Duel_StrikeAndCounter_ShareOneScene` dùng `Contact1`, `Contact2`, `End`. Thêm:
  - `Duel_ContactFrame_SwingHpNumberTogether`: ngay trước `Contact1` máu cũ, không có số; ngay sau: sprite là khung thứ hai của clip Attack, máu mới, có số, `FxHit` đang hiện.
  - `Duel_Kill_ConsumesDied`: Struck, Died, Moved → quân bị hạ ẩn khi cảnh đóng, không có `DeathSeconds` chờ thêm, rồi tới Moved.
  - `Duel_CounterKillsAttacker`: Struck, Struck, Died(người đánh) → quân đó mất, bên kia đứng nguyên ô.
  - `Duel_NoAnimationSet_And_ShortClips_DoNotThrow`: `Animations` null; clip chỉ có 1 khung.
  - `Duel_ShakeOff_NoOffsetNoFlashNoPush`.
- [x] **Step 4: Viết cảnh.** `ChessEventPlayer.Duel` xem trước hàng đợi: lấy đòn đánh trả, rồi lấy `Died` nếu quân chết là một trong hai con; `ChessPieceView.Remove()` đặt alpha 0. `DuelSideView.Apply(in DuelPose)` đặt sprite `Frames[min(frame, count-1)]`, vị trí, góc, tỉ lệ (nhân hướng lật sẵn có), màu nhân. Neo hình ở chân (demo: 42% dưới tâm) để nhún không trượt. Rung và đẩy máy quay cộng lên `_zoom`; hiệu ứng, khói lúc rơi, `QueenBlast`, tiếng theo spec 3.1.
- [x] **Step 5: Builder:** vệt máu `DuelHpBarTrail` nằm dưới `Fill`, cùng sprite vuông (L-059); "CHÍ MẠNG!" chuyển lên trên số và cỡ 42; `HitFlash_PH_1920x1080` phủ cả Canvas, `raycastTarget` tắt, nằm trên Duel và dải Ulti, dưới hộp tạm dừng. Xoá field cũ của cảnh phóng to trong `ChessTuning` và các chỗ test đặt chúng về 0 (`ChessSteps.cs`, `ChessBattlePlayTests.cs`, `ChessResultPlayTests.cs`; thay bằng `ChessFeel.Pace = 0.01f`, có trả lại). Dựng lại scene. EditMode xanh.

### Task 3: Bàn cờ, chiêu, Ulti

**Files:**
- Modify: `ChessPieceView.cs`, `ChessBoardView.cs`, `ChessEventPlayer.cs`, `UltimateStrip.cs`, `ChessBattleBuilder.cs` (`BuildPiecePrefab`, `BuildBoard`, `BuildStrip`, `BuildPlayer`), `UiTuning.cs`
- Test: `ChessFeelTests.cs`, `ChessBattleTests.cs` (chỗ dùng thời gian cũ)

**Interfaces:**
- Consumes: `HitFeel`, `HitNumber`, `UiTween.Value`, `CastSeconds`, `StripSeconds`, `FramePlayer.Play(…, startAt)`.
- Produces:
```csharp
// ChessPieceView — mọi tư thế đặt lên _picture (không đụng Rect của quân), giữ dấu hướng mặt; gọi mới thì huỷ cái cũ
public void Hop(float seconds); public void Land(); public void Select(); public void Cast(float castSeconds, float speed, int direction);
public void Hurt(float speed, float knockPx, int direction); public void DropHp(int hp);  // DropHp: máu đổi ngay, vệt rút sau
// ChessBoardView
public void Shake(float x);                            // lệch cả bàn so với vị trí gốc; 0 = đúng chỗ
public void Float(string text, Color color, int cell, bool heavy);
// UltimateStrip.Show(CharacterDefinition character, bool enemy, string skill, float seconds)
```

- [x] **Step 1: Test (đỏ)**
  - `Move_HopsAndLands_BackToRest`: giữa đường `_picture` cao hơn gốc 26 px; sau `MoveSeconds + LandSeconds` về gốc, tỉ lệ ±1; sự kiện kế vẫn bắt đầu ở `MoveSeconds`.
  - `Move_TwiceQuickly_And_SelectSpam_EndsUndistorted` (Review Focus 3): kiểm cả `FacingRight`.
  - `Idle_PiecesOutOfPhase`: hai quân khác ô có thời điểm bắt đầu khác nhau, 2,5 khung/giây.
  - `Skill_HitLandsAtCastSeconds`: "Đạp" (0,30): máu chưa đổi ở 0,29, đã đổi ở 0,31. `Skill_NameShown`: `SkillName_PH_300x56` có tên chiêu.
  - `Ultimate_ThreeTargets_2_25Seconds`: "Càn quét" trúng 3, không ai chết → xong ở 2,25 ± 0,02; chữ `Tổng` + đúng tổng máu mất; trúng 1 quân thì không có chữ này.
  - `Ultimate_KillsInMiddle_DoesNotWaitDeath`: Struck, Died, Struck → đòn hai trúng sau đòn một 0,10.
  - `Ultimate_KingDies_BoardClean` (Review Focus 1): khi `Playing == false`, lớp tối, chớp, dải, "Tổng" đều tắt và bàn đúng vị trí gốc.
  - `Ultimate_CutsceneOff_NoStripNoFlash_StillDims`. `HealMany_StaggeredNoTotal`.
- [x] **Step 2: Quân cờ:** `Hop`, `Land`, `Select`, `Cast`, `Hurt`, vệt máu `PieceHpTrail`, `CastRing_PH_138x36` (sprite Knob, tắt sẵn). `Select` chỉ chạy khi chuyển từ chưa chọn sang chọn. Đứng yên: tốc độ `IdleFps / clip.FramesPerSecond`, `startAt` theo số ô.
- [x] **Step 3: Chiêu:** `UseSkill` trả `CastSeconds`; khung Cast và `Effect` trải theo `CastSeconds`. Luật chờ sau mỗi đòn (và mỗi lần hồi máu) của chiêu: hàng đợi còn đòn cùng loại → `MultiHitGap`; sự kiện kế là `Died` → `Kill.Stop`; còn lại → `StrikeSeconds`. `Died` khi còn đòn sau → 0.
- [x] **Step 4: Ulti:** `StripSeconds`, mèo chạy Cast, tên bật, trượt ra 0,12 cuối; `BoardTint_PH_900x900` ngay trên lớp Cells và dưới Pieces, chỉ ở scene trận (builder bàn dùng chung với Đội hình); `TotalText_PH_400x80` tâm (960, 116); rung bàn tính trong `ChessEventPlayer.Tick` bằng `HitFeel.ShakeX`. Dọn mọi lớp ở một hàm `Clear()`, gọi khi `Play` bắt đầu và khi hết hàng đợi (lớp tối được phép mờ nốt 0,25 giây nếu trận chưa hết).
- [x] **Step 5:** Xoá `SkillSeconds`, `UltimateSeconds`; dựng lại prefab, scene Trận và Đội hình; EditMode xanh; `git status` chỉ có file của task.

### Task 4: Nút "Rung và chớp", tạm dừng, x2

**Files:**
- Modify: `ChessBattleView.cs`, `ChessBattleBuilder.cs` (`BuildBox`)
- Test: `ChessFeelTests.cs`, `Tests/PlayMode/new/Gameplay/ChessBattlePlayTests.cs`

**Interfaces — Consumes:** `BattleSettings.Shake`, `FramePlayer.Paused`, khoá chữ `chess.shake_on`, `chess.shake_off`.

- [x] **Step 1: Test (đỏ)**
  - EditMode `PauseBox_ShakeButton_TogglesAndSaves`: chữ đổi "Rung và chớp: Bật" ↔ "Tắt"; ẩn khi hộp mở vì hết trận.
  - EditMode `Pause_StopsFrames_LeavingResets` (Review Focus 2): tạm dừng → `FramePlayer.Paused == true`; tiếp tục hoặc tắt object trận → `false`.
  - PlayMode `Pause_MidSkill_NothingMoves`: tạm dừng giữa lúc thi triển, chụp vị trí, sprite, máu của mọi quân; chờ 1 giây thật; không đổi. Tiếp tục → nước đi xong, `AssertViewMatches`.
  - PlayMode `Speed2_Midway_StillMatchesState`: đổi x2 giữa cảnh phóng to và giữa Ulti → `AssertViewMatches`, checksum chạy lại khớp.
- [x] **Step 2: Viết code.** Hộp `EndBox_PH_900x530`; `ShakeButton_PH_740x90` ở (80, 400), cam khi Bật (`OptionOn`), xám khi Tắt. `SetPaused` đặt `FramePlayer.Paused`; `OnDisable` trả `false`. Chữ do View ghi nên không gắn `LocalizedText` (L-065).
- [x] **Step 3:** Dựng lại scene; EditMode và PlayMode xanh.

### Task 5: Kiểm mắt, đo, tài liệu

- [x] Ảnh 16:9 và 19,5:9: khung chạm của đòn thường, chí mạng, hạ gục, hạ Vua; giữa thi triển chiêu; Ulti lúc tối bàn và lúc có "Tổng"; hộp Tạm dừng vi và en. So với demo, chữ không bị cắt hay đè.
- [x] Chơi trọn màn 1-4 trong Play mode ở x1 và x2: Console không lỗi, không cảnh báo mới. Bật rồi tắt "Rung và chớp".
- [x] Đo theo [performance](../../studio/performance.md): ms/khung và GC/khung lúc phóng to và lúc Ulti trúng nhiều quân, so với trước. Đo điện thoại thật nếu user cắm máy; không có thì ghi "chưa đo".
- [x] Docs: [spec Trận cờ](../specs/2026-12-24-kattery-chess-battle-design.md) mục 6 (bỏ "1,5 giây", trỏ sang spec này); `screen-flow.md` dòng Trận cờ (nút Rung và chớp); `asset-setup-manual.md` (chỗ sửa nhịp từng mèo, từng chiêu, `ChessFeel.Pace`); `docs/roadmap.md`.
- [x] Card UI của `docs/diagrams/bundaupeo-architecture.html`: thêm `DuelTimeline` và nhịp riêng. `graphify update .`; `graphify def DuelTimeline` ra đúng file.
- [x] Báo cáo cuối kênh (mẫu `docs/studio/brief.md`): số test, số đo, việc treo. User chơi thử để chốt tiêu chí 9.

## Phủ spec

| Spec | Task | | Spec | Task |
|---|---|---|---|---|
| 2.1 | 1, 2 | | 4 | 1, 2, 4 |
| 2.2 | 1, 3 | | 5 | 1, 2, 4 |
| 2.3 | 1 | | 6 | 1–4 |
| 3.1 | 2 | | 7 (1, 2, 3) | 2, 3 |
| 3.2, 3.3 | 3 | | 7 (4–9) | 1, 3, 4, 5 |
