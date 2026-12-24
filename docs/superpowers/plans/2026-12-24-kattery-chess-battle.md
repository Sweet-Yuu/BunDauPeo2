# Kattery v2 phần 2 — Trận cờ 6×6: Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (mặc định, native) hoặc superpowers:subagent-driven-development để làm kế hoạch này từng task (🧭 chọn cách, xem [agent-routing.md](../../studio/agent-routing.md)). Checkbox (`- [ ]`) để đánh dấu tiến độ. Kế hoạch không có bước commit: 📋 commit theo báo cáo cuối kênh.

> **Trạng thái:** user duyệt 2026-12-24 ("Duyệt kế hoạch"). 🎨 Spec Trận cờ.

**Goal:** Thay chiến đấu cũ bằng trận cờ 6×6 chơi trọn chương 1 (10 màn), server chơi lại để tự kết luận thắng thua và trao thưởng.

**Architecture:** Luật là C# thuần trong `Rules/new/Chess/`, dùng chung cho người chơi, AI, `LocalGameServer` và module Cloud Code. Số liệu nằm trong ScriptableObject, xuất ra `GameData`. UI chỉ gửi nước đi vào luật và phát lại danh sách sự kiện bằng ảnh khung.

**Tech Stack:** Unity 6000.3.15f1, C#, uGUI, DOTween qua `UiTween`, Unity Test Framework, Cloud Code C# module, CLI `unity`, `dotnet test`. Không thêm package.

**Spec:** [2026-12-24-kattery-chess-battle-design](../specs/2026-12-24-kattery-chess-battle-design.md) (user duyệt 2026-12-24). "Spec 4.2" = mục 4.2 của spec. Ảnh mô phỏng: [mockup](../specs/2026-12-24-kattery-chess-battle-mockup.html), "khung B" = khung B trong đó. Ảnh tạm: [2026-12-24-battle-art-ph/](../specs/2026-12-24-battle-art-ph/). Số liệu, tên chiêu, tên `_PH`: lấy **đúng** spec và mockup.

## Global Constraints

- **Chỉ bắt đầu khi luồng Item xong Task 12** và nhánh kế hoạch này đã gộp vào `user/temp`.
- `Rules/`: không UnityEngine, `float`, `double`, `System.Random`, giờ hệ thống, hay duyệt `Dictionary`/`HashSet` khi thứ tự ảnh hưởng kết quả. Field công khai kiểu cơ bản để `JsonUtility` và Newtonsoft ra cùng chuỗi. Enum lưu dạng số, chỉ thêm ở cuối.
- Số cố định: bàn 6×6, 50 lượt, 6 chỗ, Hậu 2 chỗ tối đa 1, chí mạng 150%, Ulti chờ đầu trận 2, choáng 1 lượt. Tất cả đọc từ `ChessConfig`, trừ cỡ bàn.
- **Không deploy** module nếu chưa có user cho phép và 👑 báo Bước 0 (xoá save cũ) xong. Deploy chỉ lên `development`.
- Không sửa tay `.unity`, `.prefab`, `.asset`, `.meta`; dùng builder/hàm Editor rồi chạy `unity`. Không đọc `Library/`, `Logs/`, `UserSettings/`, `Temp/`, `_Scratch/` (ghi câu này vào prompt mọi subagent).
- Không vẽ biểu tượng class lên mèo (user). Không sinh hình, hiệu ứng, âm thanh bằng code lúc chạy.
- Chữ qua Localization `vi` + `en`; màu `UiPalette`; thời gian `UiTuning`; chuyển động `UiTween`. Object chưa có hình thật: `<Tên>_PH_<w>x<h>`, component `Image`.
- Lõi cũ giữ chạy được tới Task 13. Folder theo tính năng + `new/`, `old/`; code cũ theo D-025.
- Test: không `[TestCase]` (L-012); test MonoBehaviour EditMode tách hàm tĩnh (L-029, L-034); bấm bằng `UiDriver` (L-036).
- Sau mỗi task: Console không lỗi, không warning mới; `git status --short` chỉ có file của task; `graphify update .`.

### Lệnh dùng chung

Dùng đúng khối lệnh trong [kế hoạch Item](2026-12-23-kattery-item-inventory.md) mục "Lệnh dùng chung". Chạy `unity status` thành một lệnh riêng trước lệnh batch (L-020).

**Số gốc:** Task 1 đo và ghi vào đây: EditMode **E0**, PlayMode **P0**, dotnet **D0**. Đỏ có sẵn thì dừng, báo 🧭. r = số test chuyển vào `old/`.
Đo 2026-12-24 (sau Item I-d, `b837e0e`): **E0 = 2183** (2175 đạt / 8 skip), **P0 = 139** (127 đạt / 12 skip), **D0 = 51** (51 đạt), 0 đỏ.

## Review Focus

1. **Mất phản hồi lúc nhận thưởng:** gửi lại `CompleteStage` cùng `RequestId` → thưởng trao đúng một lần, ô thưởng vẫn hiện đủ. Test ở Task 7.
2. **Bấm dồn dập khi hoạt cảnh đang chạy** (hai ô, hai nút, đổi x2 giữa chừng) → chỉ một nước được ghi, bàn cờ cuối khớp `ChessState`. Test ở Task 6.
3. **Đội hình đã lưu không còn hợp lệ** (Reset Save Data, nhân vật không còn sở hữu, dữ liệu đổi class) → bỏ quân hỏng, không lỗi, nút Vào trận xám kèm lý do. Test ở Task 8.
4. **Cả hai bên không còn nước đi** (choáng, bị vây) → tự qua lượt có thông báo và dừng đúng ở lượt 50, không lặp vô hạn. Test ở Task 2.
5. **Vua mình đi ăn rồi chết vì bị đánh trả** → thua ngay, không xét tiếp; Vua địch chết giữa Ulti vùng → thắng ngay, không đi thêm. Test ở Task 2.

## Điều hướng agent

- **Đọc:** spec mục 3–9; `Rules/new/Commands/ServerHandlers.Stage.cs`, `Rules/new/Data/GameData.cs`, `ServerState.cs`; `Combat/Scripts/new/Data/StageDefinition.cs`, `Services/CombatService.cs`, `StageProgressService.cs`; `Characters/Scripts/new/Data/CharacterDefinition.cs`; `Boot/Scripts/new/Data/GameDataBuilder.cs`; `Editor/new/SceneBuilders/BattleSceneBuilder.cs`; `UI/Scripts/new/Combat/{BattleView,BattleResultView,StageInfoPopup,TeamSelectPopup}.cs`.
- Tra bằng graphify trước (`graphify def`, `graphify callers`), rồi mới đọc file.
- **Bot tham khảo:** `mo-phong-tran-co.js` trong thư mục notes chung của luồng là bản mô phỏng vứt đi của Designer; dùng để so hành vi, không chép code. Spec thắng khi khác nhau.
- **Lesson:** `Grep "#combat\|#server\|#ui\|#process" docs/lessons/lesson.md -A 4`.
- **Skill Unity:** `unity:using-unity` để tìm skill UI/uGUI và sprite. Docs dự án thắng khi mâu thuẫn.

### Task nào chạm gì

| Task | Chạm (mới, trừ khi ghi "sửa") |
|---|---|
| 1 Bàn, đi, ăn | `Rules/new/Chess/{ChessTypes,ChessState,ChessRandom,ChessBoard,ChessRules}.cs`; `Rules/new/Data/ChessData.cs`; sửa `GameData.cs`; test `Tests/new/EditMode/Chess/{ChessTestData,ChessMoveTests,ChessCaptureTests}.cs` |
| 2 Chiêu, phong cấp | `Rules/new/Chess/ChessSkills.cs`; sửa `ChessRules.cs`; test `ChessSkillTests.cs`, `ChessTurnTests.cs` |
| 3 AI, chơi lại | `Rules/new/Chess/{ChessAi,ChessReplay}.cs`; test `ChessAiTests.cs`, `ChessReplayTests.cs`, `ServerModule/BunDauPeoServer.Tests/ChessParityTests.cs` |
| 4 Dữ liệu | `Core/Scripts/new/Animation/FrameClip.cs`; `Characters/Scripts/new/Data/{ChessConfig,ChessSkillDefinition,CharacterAnimationSet}.cs`; sửa `CharacterDefinition.cs`, `StageDefinition.cs`, `GameDataBuilder.cs`, `ServerDataExport.cs`, `ProjectSetup.cs`, `GameData.json`, Localization |
| 5 Ảnh và quân cờ | `Art/new/Battle/{Cat,Fx}/`; `UI/Scripts/new/Shared/FramePlayer.cs`; `UI/Scripts/new/Combat/ChessPieceView.cs` |
| 6 Màn trận tối thiểu | `Combat/Scripts/new/Services/ChessBattle.cs`; `UI/Scripts/new/Combat/{ChessBattleView,ChessBoardView,ChessEventPlayer,ChessSkillPanel,ChessUnitCard}.cs`; `Editor/new/SceneBuilders/ChessBattleBuilder.cs`; sửa `DevOverlay.cs` |
| 7 Server | sửa `CommandRunner.cs`, `CommandGate.cs`, `RestaurantCoinQueue.cs`, `FurniturePurchase.cs` (chỉ phần `AlreadyDone`), `ServerHandlers.Stage.cs`, `ServerState.cs`, `ServerProtocol.cs`, `ServerModule.cs`, `IGameServer.cs`, `LocalGameServer.cs`, `UgsGameServer.cs`, `CombatService.cs`, `StageProgressService.cs` |
| 8 Đội hình | `Combat/Scripts/new/Services/FormationService.cs`; `UI/Scripts/new/Combat/{FormationPage,UnitInfoPanel}.cs`; sửa `PlayerSave.cs`, `ServerStateApplier.cs`, builder Lobby |
| 9 Thông tin màn, quét | sửa `StageInfoPopup.cs`, `StageMapView.cs`, builder; Item mới trong `Items/Data/new/Items/` |
| 10 Chiêu, zoom, Ulti, x2 | `UI/Scripts/new/Combat/{SkillAimView,DuelView,UltimateStrip}.cs`; sửa `AudioSettingsPanel.cs` hoặc trang Cài đặt chứa nó, `ChessEventPlayer.cs` |
| 11 Âm thanh | file tiếng tạm trong `Audio/new/Sfx/Battle/`; sửa `AudioPlayer.cs`, `SoundBank` |
| 12 Kết quả | `Combat/Scripts/new/Services/{BattleStats,PowerTips}.cs`; `UI/Scripts/new/Combat/{ChessWinView,ChessLoseView}.cs` |
| 13 Code cũ | chuyển vào `old/` theo spec 9; sửa csproj server nếu `Rules/old/` có file |
| 14 Tài liệu | spec 10 |
| 15 Kiểm cuối | không sửa code |

## Chia phiên 🔨

| Phiên | Task | Model/effort | Khoá Unity | Điểm dừng kiểm |
|---|---|---|---|---|
| **T-a** Luật | 1, 2, 3 | Opus 5.6 (`claude-opus-5-6`) high; review độc lập xhigh | có (chạy test) | EditMode E0+~70, dotnet D0+~3, 0 đỏ. Review theo Review Focus 4–5 |
| **T-b** Chơi được một màn | 4, 5, 6 | Opus 5.6 high | có | EditMode E0+~101, PlayMode P0+2. **DỪNG CHƠI THỬ 1:** user chơi màn 1-4 trong Editor từ nút dev, đội mẫu, đủ đi/ăn/24 chiêu bằng ảnh tạm. Hỏi: trận dài không, bấm nhầm không, có nhận ra quân không khi không có biểu tượng |
| **T-c** Server và đội hình | 7, 8, 9 | Opus 5.6 high; review độc lập xhigh cho Task 7 | có | EditMode E0+~128, dotnet D0+~20, PlayMode P0+4. Review theo Review Focus 1, 3 |
| **T-d** Hình, tiếng, kết quả | 10, 11, 12 | Sonnet 5.5 high | có | EditMode E0+~149, PlayMode P0+8. **DỪNG CHƠI THỬ 2:** user chơi 1-1 → 1-10 trên **điện thoại thật** và web |
| **T-e** Dọn và kiểm cuối | 13, 14, 15 | Opus 5.6 medium | có | Số test cuối, đo server thật và điện thoại, báo cáo cuối kênh |

Song song: không; các task nối tiếp nhau và chung file. Góp ý của user ở hai lần chơi thử về **con số** thì sửa asset ngay trong phiên; góp ý đổi **luật** thì báo 🧭 để 🎨 sửa spec.

---

### Task 1: Bàn cờ, cách đi, ăn quân (spec 3.1, 4.1, 4.2, 4.4)

**Interfaces — Produces** (namespace `BunDauPeo.Rules`):
- Enum: `ChessClass { None, King, Queen, Rook, Bishop, Knight, Pawn }`; `ChessSide { Player, Enemy }`; `ChessResult { None, Won, Lost }`; `ChessMoveKind { Move, Skill, Castle, SkipExtra }`; `ChessEventKind { Moved, Struck, Bounced, Died, Healed, StatusAdded, CooldownReduced, SkillUsed, Castled, Promoted, ExtraMoveGranted, TurnPassed, Finished }`.
- `[Serializable] struct ChessMove { int Kind; int PieceId; int Skill; int To; }`. Ô = `hàng * 6 + cột`. `Skill` 0–2 là Kĩ năng, 3 là Ulti. Nhập thành: `PieceId` = Vua, `To` = ô của Xe.
- `struct ChessEvent { int Kind, PieceId, OtherId, From, To, Value, Skill; bool Crit; }`.
- `class ChessPlacement { string CharacterId; int Cell; int Level; int StarUps; }`.
- `ChessPiece { int Id, Class, Side, Cell, Hp, MaxHp, Attack, Crit; string CharacterId; int[] Cooldowns; List<ChessStatus> Statuses; bool Promoted; }`; `ChessState { List<ChessPiece> Pieces; int Side, TurnsUsed, ExtraMovePieceId; bool[] Castled; uint Random; bool NoCrit; int Result; ChessState Clone(); uint Checksum(); }`.
- `static class ChessRules`: `ChessState Create(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed)`; `List<ChessMove> LegalMoves(GameData data, ChessState s)`; `void Apply(GameData data, ChessState s, ChessMove m, List<ChessEvent> events)`; `ChessFormationError CheckFormation(GameData data, IReadOnlyList<ChessPlacement> team)` với `{ None, NoKing, TooManyKings, TooManyQueens, TooManySlots, TooFewPieces, DuplicateCharacter, BadCell, UnknownCharacter }`.
- `GameData` thêm `ChessRulesData Chess { int TurnLimit, CritPercent, UltimateStartCooldown, SlotLimit, PercentPerLevel, PercentPerStar; List<ChessClassData> Classes { int Class, Slots, MaxCount } }`. `CharacterData` thêm `ChessClass, Hp, Attack, CritPercent, List<ChessSkillData> Skills, ChessSkillData Ultimate, ChessPromotionData Promotion`. `StageData` thêm `RecommendedLevel, AiLevel, List<ChessEnemyData> Enemies { string CharacterId; int Level, Column, Row }`. Kiểu chiêu ở Task 2.

- [x] **Số gốc** E0, P0, D0, ghi vào mục Lệnh dùng chung.
- [x] **`ChessTestData`** (không dùng Unity, để dotnet biên dịch chung): 6 nhân vật, số giữa khoảng: Vua 300/15/0, Hậu 150/40/20, Xe 170/29/8, Tượng 100/25/12, Mã 118/33/25, Tốt 70/18/10; hàm `Board("...")` dựng bàn từ 6 dòng chữ (hoa = mình, thường = địch).
- [x] **Test trước (đỏ)** `ChessMoveTests`: `King_CenterOfEmptyBoard_8Moves`, `Rook_StopsAtAlly_CapturesFirstEnemy`, `Bishop_…` cùng ý, `Queen_…` cùng ý, `Knight_JumpsOverPieces`, `Pawn_ForwardOneOnly_NotWhenBlocked`, `Pawn_CapturesDiagonalForwardOnly`, `EnemyPawn_MovesTowardRow0`; nhập thành: `Castle_ThreeEmpty_KingMovesTwo_RookBeside`, `Castle_OneEmpty_KingMovesOne`, `Castle_Adjacent_Swap`, `Castle_NotOnHomeRow_Illegal`, `Castle_Blocked_Illegal`, `Castle_SecondTime_Illegal`, `Castle_AfterKingMovedAndReturned_StillLegal`.
- [x] **Test trước** `ChessCaptureTests`:
  - `Capture_DefenderSurvives_CountersAndAttackerBounces`: Mã 118 đánh Vua 300, không chí mạng → Vua 267, Mã 103, Mã ở ô cũ.
  - `Capture_DefenderDies_AttackerTakesCell_NoCounter`; `Capture_AttackerDiesFromCounter_OldCellEmpty`.
  - `Damage_Crit_150Percent` (33 → 50: làm tròn nửa lên từ 49,5), `Damage_Minimum1`, `Damage_IntegerRounding_MultipliesInAppliedOrder`.
  - `Stats_Level5Star1_Plus18Percent_HpAttackOnly` (4 cấp × 2% + 10%; chí mạng không đổi).
  - `CheckFormation_*`: một test mỗi mã lỗi, và `CheckFormation_KingQueenRookBishopKnight_Valid` (đúng 6 chỗ).
- [x] **Cài** các kiểu trên. `ChessRandom`: xorshift32 trên `ChessState.Random`, `int Next(ref uint state, int max)`; seed 0 đổi thành hằng khác 0. Chí mạng: `Next(100) < Crit`. Mỗi đòn luôn rút đúng một số, kể cả khi chí mạng 0%, để thứ tự RNG không phụ thuộc chỉ số.
- [x] `LegalMoves` trả thứ tự cố định: theo `Id` quân, rồi loại nước, rồi chiêu, rồi ô. Test `LegalMoves_OrderIsStable`.
- [x] EditMode **E0+~22**, 0 đỏ.

### Task 2: Chiêu, hiệu ứng, phong cấp, kết thúc trận (spec 3.2, 4.2, 4.3, 4.5)

**Interfaces — Produces:**
- `ChessTarget { Self, Ally, AllyOther, Enemy, Cell, Around, Move }`; `ChessRange { Any, Line, Diagonal, SameRowColumn, KnightJump }`; `ChessArea { Single, Cross, Square3, RowColumn, RowColumnDiagonals }`; `ChessEffectKind { Damage, Heal, AttackPercent, TakenPercent, CritBonus, Stun, ReduceCooldown, MoveAs, DoubleMove, ExtraMoveOnKill }`.
- `ChessSkillData { string Id; int Cooldown, Target, Range, RangeCells, Area; List<ChessEffectData> Effects; }`; `ChessEffectData { int Kind, Value, Turns, MoveClass, MoveLimit; bool IgnoreBlockers, OnAllies; }`; `ChessPromotionData { int Class, HpPercent, AttackPercent, HealPercent; ChessSkillData Ultimate; }` (`Class = 0` là không phong cấp).
- `static List<int> ChessRules.AreaCells(ChessSkillData skill, int casterCell, int targetCell)` và `static List<int> RangeCells(GameData data, ChessState s, int pieceId, int skill)` cho UI tô ô.

`Around` = không cần chọn, vùng tính từ chính quân dùng. `Any` tính cả chéo, bỏ qua quân chắn; `Line` và `Diagonal` bị chắn; `SameRowColumn` không bị chắn.

- [x] **`ChessTestData`** thêm đủ 24 chiêu + phong cấp đúng bảng spec 3.2.
- [x] **Test trước** `ChessSkillTests`: **một test cho mỗi chiêu**, tên `<TênChiêuTiếngAnh>_<kết quả>`, kiểm tầm, vùng, số và CD theo bảng spec 3.2. Các điểm dễ sai phải có tên riêng:
  - `Rally_Stacks_225Percent` (×1,5 hai lần), `Fortress_IncludesKing_3x3Only`, `Command_ReducesUltimateToo_NotSelf`.
  - `DoubleDash_FirstMoveCaptured_NoSecond`, `DoubleDash_SecondMayCapture`, `DoubleDash_SkipExtra_EndsTurn`.
  - `Pierce_BlockedByPiece`, `Shelter_IgnoresBlockers`, `Sweep_HitsThroughPieces_NotAllies`.
  - `Smite_NoDamage_HealsAlliesOnly_NotAboveMax`, `Curse_DiagonalOnly_150Percent`.
  - `KnightDash_PassesOverPieces_RookDashDoesNot`, `FinalPounce_Kill_GrantsExtraMove`, `FinalPounce_NoKill_NoExtra`, `ExtraMove_CannotUseSkill`.
  - `DamageSkill_NoCounter_CasterStays`, `AreaSkill_NoTarget_NotLegal`, `MoveSkill_CapturesWithCounter`.
- [x] **Test trước** `ChessTurnTests`:
  - CD: `Cooldown3_NeedsThreeOwnMoves`, `Ultimate_StartsAt2_SkillsReady`, `Cooldown_CountsOwnSideOnly`.
  - Hiệu ứng: `Buff2Turns_LastsTwoOwnMovesAfterCast`, `Debuff2Turns_CountsVictimSideMoves`, `Stun_NoMoveNoSkillNoCounter_OneTurn`, `CritBonus_TakesHighest_Max100`.
  - Phong cấp: `Pawn_ReachesLastRow_BecomesQueen_Hp150Attack150_Heal50_StatusesCleared`, `Pawn_PromotesBySideStepOrCapture`, `Promoted_OnlyUltimate_Cooldown3_ReadyNextMove`, `Promotion_IgnoresQueenLimit`.
  - Kết thúc: `EnemyKingDies_Won`, `LoneKing_KeepsPlaying`, `Turn50Ends_Lost`, `TurnsUsed_CountsBothSides` (0 lúc đầu, 1 sau nước của địch).
  - Review Focus 4: `NoMoves_PassesWithEvent`, `BothSidesStuck_EndsAtTurn50`.
  - Review Focus 5: `PlayerKingDiesFromCounter_LostImmediately`, `EnemyKingDiesInAreaUltimate_WonNoExtraMove`.
- [x] **Cài** `ChessSkills` (tầm, vùng, áp hiệu ứng; `ChessRules.AreaCells/RangeCells` gọi sang đây) và phần kết thúc nước trong `ChessRules`. `Apply` tự qua lượt cho bên không còn nước, phát `TurnPassed`. Nước không hợp lệ thì ném `ArgumentException`, không đổi state.
- [x] EditMode **E0+~58**, 0 đỏ.

### Task 3: AI địch và chơi lại trận (spec 5.1, 5.3, 5.4)

**Interfaces — Produces:**
- `static class ChessAi { ChessMove Choose(GameData data, ChessState s, int level); }`, `ChessAiLevel { Easy = 0, Normal = 1 }`. Không đổi `s`, không tiêu `s.Random`.
- `static class ChessReplay { ChessReplayResult Run(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed, IReadOnlyList<ChessMove> playerMoves); string DataMark(GameData data); }`; `struct ChessReplayResult { ChessReplayStatus Status; int TurnsUsed; uint Checksum; }`, `ChessReplayStatus { Won, Lost, Unfinished, IllegalMove, TooManyMoves }`.

**Điểm của AI** (số nguyên, đơn vị 1/1000; lấy từ bot đã thử): thắng/thua ±100.000.000. Vua: `10000 × máu/máu tối đa`. Quân khác: `giá × (500 + 500 × máu/tối đa) / 1000`, giá Hậu 9000, Xe 5000, Mã 4000, Tượng 3500, Tốt 1500, đã phong cấp 7000. Tốt +250 mỗi hàng đã tiến. Mỗi buff +120, mỗi debuff −600. Mỗi quân mình (trừ Vua) −90 × khoảng cách ô tới Vua đối phương. Điểm = tổng bên mình − tổng đối phương (khoảng cách chỉ tính cho bên mình). Thử nước với `NoCrit = true`. **Dễ** cộng ngẫu nhiên 0–1999 mỗi nước, RNG lấy từ bản sao `s.Random` trộn hằng số và số lượt (chỉ trộn hằng số thì khi chưa ai đánh, địch lặp lại một nước mãi).

- [x] **Test trước** `ChessAiTests`: `Choose_AlwaysLegal_200RandomPositions`, `Normal_KillsKingWhenPossible`, `Normal_SameState_SameMove`, `Choose_DoesNotChangeState`, `Easy_SometimesDiffersFromNormal`, `Ai_AdvancesTowardKing_WithinTenMoves` (bàn trống hai Vua + 1 Xe địch: khoảng cách giảm).
- [x] **Test trước** `ChessReplayTests`: `Run_RecordedWin_ReturnsWon_SameChecksum`, `Run_IllegalMove_Rejected`, `Run_MovesAfterEnd_Rejected`, `Run_MissingMoves_Unfinished`, `Run_Over100Moves_TooManyMoves` (trần = `TurnLimit × 2`), `DataMark_ChangesWithSkillNumber_NotWithGachaPrice`.
- [x] **So Unity với server:** `ChessParity_200Games_ChecksumMatches`: hai AI mức Vừa (`Normal`) tự đánh 200 ván từ `ChessTestData`, seed 1–200, gộp checksum thành một số. Cùng hằng số mong đợi trong test Unity và `ChessParityTests` (dotnet; csproj test thêm `<Compile Include>` tới `ChessTestData.cs`). Đổi luật thì đổi cả hai trong cùng task.
- [x] **Đo sơ bộ** trong dotnet: `Replay_LongestGame_ReportsTime` (50 lượt, địch 8 quân, trung vị 20 lần; chỉ ghi số, không đặt ngưỡng theo brief T-a). Đo 2026-12-24: khoảng **40 ms**.
- [x] EditMode **E0+~70**, dotnet **D0+~3**, 0 đỏ. Review độc lập xhigh. Hết phiên T-a.

### Task 4: Dữ liệu trong Inspector và xuất cho server (spec 3, 5.2, 7)

**Interfaces — Produces:**
- `FrameClip : ScriptableObject { Sprite[] Frames; float FramesPerSecond; bool Loop; }` (Core).
- `ChessConfig : ScriptableObject` (Characters): các số của `ChessRulesData` + khoảng Máu/Tấn công/Chí mạng của 6 class; `List<string> RangeWarnings(CharacterDefinition c)`.
- `ChessSkillDefinition : GameDefinition` (Characters): icon, các trường của `ChessSkillData`, `FrameClip Effect`, `AudioClip Sound`; `ChessSkillData ToData()`.
- `CharacterAnimationSet : ScriptableObject { FrameClip Idle, Walk, Attack, Hurt, Cast, Down, Promote; }`.
- `CharacterDefinition` thêm `ChessClass, ChessHp, ChessAttack, ChessCrit, ChessSkills (3), ChessUltimate, ChessPromotion, Animations`. `StageDefinition` thêm `RecommendedLevel, AiLevel, Enemies (CharacterDefinition, Level, Column, Row)`.

- [x] **Test trước** `ChessDataTests`: `ChessConfig_RangeWarnings_OutsideWarns_NotError`, `Skill_ToData_CopiesAllFields`, `Skill_Validate_CooldownBelow1_Error`, `Skill_Validate_StunNot1Turn_Error`, `Character_Validate_NeedsThreeSkillsAndUltimate`, `Stage_Validate_{NoKing,TwoKings,SameCell,InPlayerRows,OutsideBoard}_Error`, `Build_ExportsChess_NoSpritesOrSounds`, `Build_StageRewards_FixedAndOnce`.
- [x] **Cài** SO, `GameDataBuilder`, `ServerDataExport`. Nhãn Inspector của `_repeatReward/_repeatItems` → "Thưởng cố định (mọi lần thắng)", `_firstClearReward/_firstClearItems` → "Thưởng một lần (cộng thêm lần đầu)"; **giữ tên field**.
- [x] **Tạo asset** bằng `ProjectSetup` (chạy lại được; asset đã có thì **không ghi đè số** user đã sửa): `ChessConfig`, 24 `ChessSkillDefinition` + Ulti phong cấp đúng spec 3.2, gán 6 nhân vật đúng spec 3.3 với số ở Task 1, 10 màn đúng bảng spec 7. Ô đứng mặc định: Vua (3,5), Hậu (2,5), Xe (0,5), Tượng (4,5), Mã (1,5), Tốt (2,4), Tốt 2 (4,4) theo (cột, hàng). Người chơi mới có Vua, Xe, Tượng, Mã, Tốt.
- [x] Tên nhân vật tạm (Vua, Hậu, Xe, Tượng, Mã, Tốt), tên và mô tả 25 chiêu vào Localization `vi` + `en`; mô tả lấy số từ dữ liệu bằng tham số, không gõ cứng.
- [x] Xuất `GameData.json`; `CommittedJson_*` xanh. EditMode **E0+~86**, 0 đỏ.

### Task 5: Ảnh khung và quân cờ (spec 6, khung J, K)

**Interfaces — Consumes:** `FrameClip`, `CharacterAnimationSet`. **Produces:** `FramePlayer.Play(FrameClip clip, float speed, Action onDone)`, `FramePlayer.Stop()`; `ChessPieceView.Bind(ChessPiece p, CharacterDefinition c, bool enemy)`, `.Face(int fromCell, int toCell)`, `.SetHp(int hp, int max)`.

- [x] Chép 105 PNG vào `Assets/_Project/Art/new/Battle/{Cat,Fx}/`, để Unity tạo `.meta`; import Sprite, mèo pivot (0,5; 0,08), hiệu ứng giữa, tối đa 512, nén theo cấu hình ảnh UI đang dùng. `tools/gen_battle_art.py` là nguồn vẽ lại.
- [x] `ProjectSetup` tạo `FrameClip` (mèo 8 khung/giây, hiệu ứng 12; `Idle`, `Walk` lặp) và gán theo bảng khung K.
- [x] **Test trước:** `FramePlayer_FrameAt_LoopsAndClamps`, `FramePlayer_EmptyClip_CallsDoneNoError`, `PieceView_Face_LeftFlips_SameColumnKeeps`, `PieceView_StartFacing_PlayerRight_EnemyLeft`, `PieceView_NoClassIcon` (prefab không có object biểu tượng class).
- [x] **Cài.** Lật bằng `localScale.x = -1` của riêng hình, không lật thanh máu. Bệ xanh/đỏ và màu hồng của địch lấy từ `UiPalette`.
- [x] EditMode **E0+~91**, 0 đỏ.

### Task 6: Màn trận tối thiểu, chơi được một màn (spec 6, khung B, B2, I)

**Interfaces — Produces:** `sealed class ChessBattle` (Combat): `ChessBattle(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed)`, `ChessState State`, `IReadOnlyList<ChessMove> PlayerMoves`, `List<ChessMove> LegalMoves()`, `List<ChessEvent> Play(ChessMove m)`, `List<ChessEvent> PlayEnemy()`. UI **chỉ** đổi trận qua lớp này.

- [x] **Test trước** EditMode: `ChessBattle_Play_RecordsOnlyPlayerMoves`, `ChessBattle_RecordedMoves_ReplayGivesSameChecksum`, `Tap_RedFramedEnemy_Attacks`, `Tap_OtherEnemy_ShowsInfo`, `Hold_AnyEnemy_ShowsInfo`, `TurnCounter_StartsAt00Of50`, `SkillPanel_CooldownShowsMovesLeft`, `UnitCard_ShowsClassText`, Review Focus 2: `Tap_WhileEventsPlaying_Ignored`.
- [x] **Cài** `ChessBattleBuilder` dựng scene `ChessBattle` (riêng, để trận cũ chạy tới Task 13) theo khung B (tên `_PH` đúng mockup), `ChessBoardView`, `ChessUnitCard`, `ChessSkillPanel`, `ChessEventPlayer` (phát lần lượt sự kiện, chỉ nhận chạm khi phát xong). Chiêu ở task này: bấm chiêu, bấm ô, **Dùng/Huỷ**; vuốt làm ở Task 10. Thông báo khung I. Thắng/thua tạm là một dòng chữ + nút về. AI chạy sau khi hoạt cảnh nước trước xong, chờ `UiTuning.ChessEnemyDelay` 0,4 giây.
- [x] Nút dev **"Đánh thử màn cờ"** trong `DevOverlay`: chọn màn 1-1…1-10, đội mẫu Vua, Xe, Tượng, Mã, Tốt đúng cấp đề xuất (thêm công tắc thay Tượng bằng Hậu), không qua server.
- [x] **PlayMode** `ChessBattle_PlayStage11_ToWin_ByScript` (nước lấy từ `ChessAi`), Review Focus 2: `ChessBattle_SpamTaps_StateMatchesView`.
- [x] EditMode **E0+~101**, PlayMode **P0+2**, 0 đỏ. Ảnh chụp 16:9 so khung B (bỏ 4:3 theo quyết định user 2026-12-09).
- [x] **DỪNG CHƠI THỬ 1** (bảng Chia phiên). Đưa user cách mở nút dev, và hỏi thêm: có muốn tô tạm mỗi mèo một màu thân để dễ nhận ra khi thử không. Ghi nguyên văn trả lời vào báo cáo. Chưa có trả lời thì chưa làm Task 7. Thời gian một trận quá dài thì chỉnh máu Vua hoặc `TurnLimit` trong `ChessConfig` rồi cho user thử lại.

### Trước Task 7: ba luật đổi sau chơi thử 1 (spec 4.2, 4.3)

- [x] **Choáng** giữ qua lượt kế của bên gây choáng, hết ở đầu lượt thứ hai của bên bị choáng. **Nguyền** đủ 2 lượt kế của bên đặt. Cả hai dùng chung một cách đếm: theo lượt của bên đặt (`ChessStatus.FromFoe`). **Chiêu xuất từ chỗ đang đứng** (`ChessTarget.Self`, `Around`) dùng được khi không trúng ai; AI không phí lượt vào đó. Đổi `ParityExpected`, đo lại bằng bot, review độc lập phần luật. EditMode, dotnet, PlayMode trận cờ 0 đỏ.

### Task 7: Server chơi lại, thưởng, quét (spec 5.4, 8)

**Interfaces — Produces:**
- `IGameServer`: `EnterStageAsync(string requestId, string stageId, IReadOnlyList<ChessPlacement> team, string dataMark)`; `CompleteStageAsync(string requestId, string ticket, IReadOnlyList<ChessMove> moves)`; `SweepStageAsync(string requestId, string stageId)`.
- `ServerState.PendingBattle { uint Seed; List<ChessPlacement> Team; }`; `EnterStagePayload` thêm `Seed`, `Team`. `CommandCode` thêm ở cuối: `BadFormation`, `DataMismatch`, `NotCleared`, `NotEnoughTickets`, `BattleRejected`.
- `StageRewardPayload` thêm `RewardData Fixed`, `RewardData Once` (rỗng khi không phải lần đầu).

- [x] **Test trước** (EditMode qua `ServerRig`, phần chính lặp lại ở dotnet):
  - Vào màn: `Enter_BadFormation_NoStaminaSpent`, `Enter_DataMismatch_NoStaminaSpent`, `Enter_UsesServerLevelsAndStars_IgnoresClient`, `Enter_NewTicketReplacesOld`.
  - Kết thúc: `Complete_ReplayWon_GrantsFixedPlusOnce_FirstTime`, `Complete_SecondWin_FixedOnly`, `Complete_IllegalMove_NoReward_TicketCleared`, `Complete_Unfinished_NoReward`, Review Focus 1: `Complete_SameRequestId_RewardOnce_SamePayload`.
  - Quét: `Sweep_NotCleared_Rejected`, `Sweep_NoTicket_Rejected_NoStamina`, `Sweep_GrantsFixed_ExpAndDailyWin`.
  - Khởi đầu: `Bootstrap_MissingStarter_Granted_Once`.
- [x] **Cài.** Seed lấy từ `ctx`, khác 0. Server tự điền `Level`, `StarUps` từ state. `ServerState.Clone` chép `PendingBattle`. Không ghi `StageStars` nữa, giữ field. Tăng `ServerProtocol.Version` và `MinProtocolVersion` thêm 1. Endpoint mới trong `ServerModule.cs`.
- [x] **Máy:** `CombatService` dựng `ChessBattle` từ payload; `StageProgressService.CompleteAsync` gửi `PlayerMoves`. Thắng thì gửi ngay ở nền; thua hoặc bỏ trận thì không gửi. `DataMismatch` hiện hộp "Cần cập nhật game". `BattleRejected` hiện "Không xác nhận được trận" và ghi log đủ vé, seed, nước.
- [x] **Chặn lệnh trễ chạy hai lần** (thêm 2026-12-24, user: "Thêm vào T-c"). Hiện `CommandRunner.Run` chỉ so với `LastRequestId`: gửi A, B, rồi bản A đến trễ thì A chạy lần hai.
  - `ServerState` nhớ 16 `RequestId` đã chạy gần nhất, kiểm ở `CommandRunner.Run`. Trùng mã cuối: trả kết quả cũ như hiện nay. Trùng mã cũ hơn: không chạy, trả `CommandCode.AlreadyDone` (thêm ở cuối enum).
  - Máy coi `AlreadyDone` là **đã xong**, không phải lỗi: nạp lại state, không báo lỗi; `RestaurantCoinQueue` bỏ mục đó; `FurniturePurchase`, `CommandGate` không gửi lại bằng mã mới.
  - Kiểm 16 mã có đủ khi quán báo Coin liên tục (hiện 30 giây/lần, khoảng 8 phút; Quán v2 dự kiến 15 giây/lần, khoảng 4 phút) so với thời gian chờ và gửi lại dài nhất của máy. Không đủ thì tăng số mã, ghi lý do.
    - **Đã chốt 64:** mỗi thao tác tốn 2 mã, bấm dồn thì 16 mã chỉ đủ khoảng 5 giây, ngắn hơn 10 giây chờ của máy. 64 mã đủ khoảng 20 giây, save thêm khoảng 2,2 KB.
  - Test: A, B, A trễ → A không chạy lại, cho mua nội thất, gacha, quét; mã cuối vẫn trả đủ kết quả cũ; state cũ thiếu field đọc được; Reset và `Clone` đúng; mỗi chỗ ở máy nhận `AlreadyDone` không trừ hay cộng hai lần.
- [x] EditMode **E0+~115**, dotnet **D0+~20**, 0 đỏ. Review độc lập xhigh.

### Task 8: Màn Đội hình (spec 6, khung A, A2)

**Interfaces — Produces:** `PlayerSave.Formation` (`List<ChessPlacement>`, chỉ dùng `CharacterId`, `Cell`); `FormationService { IReadOnlyList<ChessPlacement> Current; ChessFormationError Error; bool Place(string id, int cell); bool Remove(string id); int SlotsUsed; event Action Changed; }`.

- [x] **Test trước:** `Place_OutsideTwoRows_Refused`, `Place_OccupiedCell_Swaps`, `Place_SecondQueen_Refused`, `Place_SeventhSlot_Refused`, `Filter_ByClass_OwnedFirst`, `FromLobby_NoEnemies_SaveButton`; Review Focus 3: `Load_UnownedOrInvalid_Dropped_NoError`, `ResetSave_ClearsFormation`.
- [x] **Cài** `FormationPage` trong scene Lobby theo khung A (kéo thả **và** bấm mèo rồi bấm ô), `UnitInfoPanel` khung A2. Nút `FormationButton_PH_110x110` ở cột nút phải Lobby, slot trống kế nút Kho đồ. Nút Vào trận xám kèm lý do (mỗi `ChessFormationError` một khoá chữ).
- [x] **PlayMode** `Formation_FromStage_EntersBattle`. EditMode **E0+~123**, PlayMode **P0+3**, 0 đỏ.

### Task 9: Thông tin màn, Item mới, nút Quét (spec 8, khung L)

- [x] **Dữ liệu** theo quy trình thêm Item (spec Item 5.3): `item_rare_01`, `item_rare_02`, `item_ascension_01`, `item_sweep_ticket`, tên tạm vi + en, icon `_PH`. Thưởng mẫu cho 10 màn: giữ số Coin/Gem đang có; thưởng một lần thêm 1 vé quét; 1-10 cố định thêm 1 `item_ascension_01`. User tự xếp lại sau.
- [x] **Test trước:** `StageInfo_ShowsFixedAndOnce`, `StageInfo_OnceClaimed_Dimmed`, `Sweep_ButtonStates` (chưa thắng, hết vé, thiếu thể lực, bấm được), `StageInfo_ShowsEnemies_RecommendedLevel`, `Sweep_ShowsRewardAndRefreshesTickets`.
- [x] **Cài** theo khung L, nối `SweepStageAsync`. **PlayMode** `Stage_Sweep_GivesReward`. EditMode **E0+~128**, PlayMode **P0+4**, 0 đỏ.

### Task 10: Vuốt chiêu, zoom ăn quân, Ulti, x2, cài đặt cutscene (spec 6, khung C, D, E, F)

**Interfaces — Produces:** `enum CutsceneMode { Always, OncePerDay, Never }` trong `PlayerSave` (mặc định `OncePerDay`); `static bool CutsceneRule.ShouldShow(CutsceneMode mode, string characterId, int today, int lastShownDay)`; ngày xem gần nhất lưu trong `PlayerSave` dạng danh sách `{CharacterId, Day}` (`JsonUtility` không lưu được dictionary), Reset xoá.

- [ ] **Test trước:** `Aim_DragSnapsToNearestCellInRange`, `Aim_TapCell_MovesArea`, `Aim_InvalidCell_UseDisabled`, `ExtraMove_CancelButtonReadsSkip`, `Speed2_HalvesDurations_Remembered`, `Cutscene_OncePerDay_PerCharacter`, `Cutscene_NewDay_ShowsAgain` (cùng mốc ngày với `MissionRules.RollDay`), `Cutscene_Never_EffectStillPlays`.
- [ ] **Cài** `SkillAimView`, `DuelView` (tên trên, máu dưới, 1,5 giây, **không** có chạm bỏ qua), `UltimateStrip` 1 giây, nút x2 (`UiTuning.ChessSpeed`), dòng Cutscene trong Cài đặt. Hiệu ứng từng chiêu lấy `ChessSkillDefinition.Effect`; chiêu vùng phát ở từng ô trúng.
- [ ] **PlayMode** `Skill_DragArea_Confirm_HitsCells`. EditMode **E0+~136**, PlayMode **P0+5**, 0 đỏ.

### Task 11: Âm thanh tạm (spec 6)

- [ ] Tạo file WAV tạm bằng script `tools/gen_battle_sfx.py` (mono, 44,1 kHz, tối đa 1 giây, tên `Sfx_<Tên>_PH.wav`): 25 tiếng chiêu + bước chân, đánh, trúng, chí mạng, ngã, phong cấp, thắng, thua. Gán vào `ChessSkillDefinition.Sound` và `SoundBank` (cue mới thêm ở cuối enum).
- [ ] **Test trước:** `EverySkill_HasEffectAndSound`, `AudioPlayer_PlayClip_RespectsMuteAndVolume`. **Cài** `ISoundPlayer.PlayClip(AudioClip clip)`.
- [ ] Quyền dùng ghi ở `Audio/new/Sfx/README.md`: tự tạo bằng script. EditMode **E0+~138**, 0 đỏ.

### Task 12: Màn thắng và màn thua (spec 6, khung G, H)

**Interfaces — Produces:** `BattleStats.Add(ChessEvent e, ChessState s)`, `.Rows` (`CharacterId, Dealt, Taken, Healed, Kills`), `.Mvp`; `PowerTips.Build(...)` → tối đa 4 `PowerTip { Kind, CharacterId }`, `Kind { LevelUp, StarUp, FillSlot, Gacha }`.

- [ ] **Test trước:** `Stats_DealtCapsAtRemainingHp`, `Stats_CounterDamageCounts`, `Mvp_DealtPlusHealed_TieByKills`, `Stats_DeadPieceStillListed`, `Tips_OnlyAffordable`, `Tips_LowestLevelFirst_Max4`, `Tips_NothingAffordable_ShowsNoList`, `Win_RewardWaitsForServer_ThenShows`, `Win_ServerRejected_ShowsMessageNoReward`, `Win_OverflowToMail_LineShown`, `Lose_ReasonKingOrTurns`.
- [ ] **Cài** `ChessWinView` (MVP bên phải), `ChessLoseView` (nút Đi mở đúng màn và nhân vật; Đổi đội hình; Đánh lại giữ đội hình, trừ thể lực qua `EnterStage`). Mất mạng: dùng hộp mạng đang có, ô thưởng quay tiếp.
- [ ] **PlayMode** `Win_LostResponse_Retry_RewardShownOnce`, `Lose_TipGoesToCharacter`, `Loop_LobbyToRewardAndBack`. EditMode **E0+~149**, PlayMode **P0+8**, 0 đỏ.
- [ ] Build APK và web theo quy trình của dự án. **DỪNG CHƠI THỬ 2:** user chơi 1-1 → 1-10 trên điện thoại và web. Ghi thời gian mỗi trận, tỉ lệ thắng, màn nào quá khó. Chỉnh số trong asset theo ý user.

### Task 13: Code cũ vào `old/` (spec 9)

Chỉ làm khi user đồng ý bản mới ở chơi thử 2.

- [ ] Chuyển bằng `AssetDatabase.MoveAsset` qua `unity command eval`, kèm `.meta`, theo danh sách spec 9; asmdef `.Old` + `BDP_OLD` (D-025). Gỡ field cũ của `CharacterDefinition`, `StageDefinition`, `CombatStats`, `CharacterClass` cũ. Màn nâng cấp bỏ dòng Thủ, hiện Máu và Tấn công từ chỉ số cờ.
- [ ] `Rules/old/` có file thì thêm `Exclude` trong `BunDauPeoServer.csproj`. Bỏ handler cũ nhận `won`, `stars`.
- [ ] **Test:** `StarUpPreview_HpAttackOnly`; scene và prefab không trỏ vào `/old/`. `graphify callers BattleSession` không còn nơi gọi ngoài `old/`.
- [ ] EditMode **E0+~150−r**, PlayMode **P0+8−r'**, dotnet không giảm, 0 đỏ.

### Task 14: Tài liệu, Archify, graphify (spec 10)

- [ ] `game-design.md`, `screen-flow.md`, `structure.md`, `asset-setup-manual.md` (thêm nhân vật, chiêu, màn; thay ảnh khung và tiếng). Ghi "(user chốt 2026-12-24)" ở điều user chốt.
- [ ] Archify `bundaupeo-architecture.html`: luật cờ dùng chung, luồng `EnterStage` → chơi tại máy → `CompleteStage` chơi lại → thưởng. `bundaupeo-folder-map.html`: `Rules/new/Chess/`, `Art/new/Battle/`, phần mới trong `old/`.
- [ ] `graphify update .`; `graphify def ChessRules`, `graphify callers ChessReplay` ra đúng file.

### Task 15: Kiểm cuối và đo thật

- [ ] Toàn bộ EditMode, PlayMode, dotnet: ghi số cuối, liệt kê r.
- [ ] **Điện thoại thật:** nút dev "Kiểm trận cờ" chạy 20 ván AI, hiện thời gian AI lâu nhất và checksum gộp. Đạt khi AI ≤ **100 ms** mỗi nước và checksum **trùng** Editor. Làm cả trên web. Vượt thì báo 🧭, không tự đổi AI.
- [ ] **Server thật (cần user cho phép deploy `development`, Bước 0 đã xong):** đo thời gian đáp `CompleteStage` 20 lần với trận dài nhất, so với `CompleteStage` bản cũ đang chạy trên `development` (đo trước khi deploy). Đạt khi chậm hơn không quá **0,5 giây** (trung vị). Vượt thì **dừng và báo user** (điều kiện user đặt). Chưa được phép deploy thì ghi "chưa đo" vào việc treo.
- [ ] Đo khung hình và bộ nhớ theo `docs/studio/performance.md`: trận ≥ 30 fps trên điện thoại, dung lượng APK tăng bao nhiêu.
- [ ] Báo cáo cuối kênh (mẫu `docs/studio/brief.md`): số test, số đo, lời user ở hai lần chơi thử, việc treo.

## Phủ spec

| Spec | Task | | Spec | Task |
|---|---|---|---|---|
| 3.1–3.2 | 1, 2, 4 | | 6 A, A2, L | 8, 9 |
| 3.3 | 4, 7 | | 6 B, B2, I | 6 |
| 4 | 1, 2 | | 6 C–F, J, K | 5, 10, 11 |
| 5.1, 5.3 | 1–3 | | 6 G, H | 12 |
| 5.2 | 4 | | 7 | 4, 12 |
| 5.4 | 3, 7, 15 | | 8 | 7, 9 |
| 5.5 | 4 (màn không biết mình thuộc chương) | | 9, 10 | 13, 14 |
