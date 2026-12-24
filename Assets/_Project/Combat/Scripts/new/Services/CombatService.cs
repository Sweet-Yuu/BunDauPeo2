using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Combat
{
    public enum StartBattleStatus { Success, UnknownStage, NotBattle, EmptyTeam, InvalidCharacter, InvalidConfig }

    public readonly struct StartBattleResult
    {
        public StartBattleResult(StartBattleStatus status, BattleSession session = null)
        {
            Status = status;
            Session = session;
        }

        public StartBattleStatus Status { get; }
        public BattleSession Session { get; }
    }

    public enum EnterStageStatus
    {
        Entered, InvalidConfig, Unknown, Invalid, WrongKind, Locked, EmptyTeam, NotEnoughStamina, InvalidCharacter, Offline, BadFormation
    }

    public readonly struct EnterStageResult
    {
        public EnterStageResult(EnterStageStatus status, ChessBattle battle = null, int staminaSpent = 0, bool saved = false)
        {
            Status = status;
            Battle = battle;
            StaminaSpent = staminaSpent;
            Saved = saved;
        }

        public EnterStageStatus Status { get; }
        public ChessBattle Battle { get; }
        public int StaminaSpent { get; }
        public bool Saved { get; }
    }

    // EnterStage là đường vào trận cờ thật: server kiểm màn và đội hình, trừ thể lực, cấp vé và hạt giống.
    // StartBattle và Current là trận cũ, chỉ còn dải DEV mở được, tới khi Task 13 của kế hoạch Trận cờ gỡ.
    public sealed class CombatService
    {
        private readonly Roster _roster;
        private readonly CharacterLevelService _levels;
        private readonly PlayerLevelService _playerLevel;
        private readonly LevelConfig _levelConfig;
        private readonly StarConfig _starConfig;
        private readonly System.Random _random;
        private readonly Func<bool> _persist;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly GameData _data;

        // apply chép state server vào PlayerSave và báo view; trả false khi lưu bản đệm thất bại.
        public CombatService(CombatConfig config, Roster roster, StarService stars, CharacterLevelService levels,
            PlayerLevelService playerLevel, LevelConfig levelConfig, StarConfig starConfig, StaminaService stamina,
            StageProgressService progress, System.Random random, Func<bool> persist,
            IGameServer server, CommandGate gate, Func<ServerState, bool> apply, GameData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            Config = config ?? throw new ArgumentNullException(nameof(config));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            Stars = stars ?? throw new ArgumentNullException(nameof(stars));
            _levels = levels ?? throw new ArgumentNullException(nameof(levels));
            _playerLevel = playerLevel ?? throw new ArgumentNullException(nameof(playerLevel));
            _levelConfig = levelConfig ?? throw new ArgumentNullException(nameof(levelConfig));
            _starConfig = starConfig ?? throw new ArgumentNullException(nameof(starConfig));
            Stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            Progress = progress ?? throw new ArgumentNullException(nameof(progress));
            Chapters = new ChapterService(config, progress);
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));

            // Config lỗi thì không dùng gì từ nó nữa: Boot vẫn chạy Gacha và quán.
            var errors = config.Validate();
            IsRunning = errors.Count == 0;
            if (!IsRunning) Debug.LogError($"{nameof(CombatService)}: invalid config, combat not running:\n- {string.Join("\n- ", errors)}");
        }

        public CombatConfig Config { get; }
        public StarService Stars { get; }
        public StaminaService Stamina { get; }
        public StageProgressService Progress { get; }
        public ChapterService Chapters { get; }
        public bool IsRunning { get; }
        public BattleSession Current { get; private set; }
        // Nhớ giữa các trận trong phiên chơi, không lưu.
        public bool AutoEnabled { get; set; }
        public bool FastEnabled { get; set; }
        // Trả true khi người chơi đã đạt cấp cao nhất (config MaxPlayerLevel).
        public bool IsPlayerAtMaxLevel => _playerLevel != null && _playerLevel.IsMaxLevel;

        // Thất bại thì Current giữ nguyên.
        public StartBattleResult StartBattle(string stageId)
        {
            if (!IsRunning) return new StartBattleResult(StartBattleStatus.InvalidConfig);
            if (!Config.Stages.TryGet(stageId, out var stage)) return new StartBattleResult(StartBattleStatus.UnknownStage);
            if (stage.Kind != StageKind.Battle) return new StartBattleResult(StartBattleStatus.NotBattle);

            var team = _roster.GetBattleTeam();
            if (team.Count == 0) return new StartBattleResult(StartBattleStatus.EmptyTeam);
            if (team.Any(c => !IsBattleReady(c))) return new StartBattleResult(StartBattleStatus.InvalidCharacter);

            Current = new BattleSession(team, stage, Config, _random, StatsOf);
            return new StartBattleResult(StartBattleStatus.Success, Current);
        }

        // Máy kiểm trước để không gửi lệnh thừa; server kiểm lại tất cả, trừ thể lực và cấp vé, hạt giống, cấp và sao của đội
        // (spec Trận cờ 5.4). Thất bại thì thể lực, ví, save đều nguyên. Bấm đôi: cổng lệnh chỉ nhận một lệnh mỗi lúc.
        public async Task<EnterStageResult> EnterStageAsync(string stageId, IReadOnlyList<ChessPlacement> team)
        {
            if (!IsRunning) return new EnterStageResult(EnterStageStatus.InvalidConfig);
            var can = Progress.CanEnter(stageId, team?.Count ?? 0);
            if (can != StageEnterStatus.Ready) return new EnterStageResult(RejectionOf(can));

            // Màn chưa có đội địch (chương chưa làm).
            var stage = _data.Stages.Find(s => s.Id == stageId);
            if (stage == null || stage.Enemies.Count == 0) return new EnterStageResult(EnterStageStatus.Invalid);
            if (ChessRules.CheckFormation(_data, team) != ChessFormationError.None) return new EnterStageResult(EnterStageStatus.BadFormation);

            if (!await Progress.SendUnsentAsync()) return new EnterStageResult(EnterStageStatus.Offline);

            var mark = ChessReplay.DataMark(_data);
            var result = await _gate.RunAsync(id => _server.EnterStageAsync(id, stageId, team, mark));
            // Lỗi mạng cuối cùng, phiên hỏng hoặc số liệu khác server (hộp đã hiện): không đổi gì.
            if (!result.Ok) return new EnterStageResult(EnterStageStatus.Offline);

            var response = result.Value;
            if ((CommandCode)response.Code != CommandCode.Ok) return new EnterStageResult(RejectionOf((CommandCode)response.Code));

            EnterStagePayload payload;
            try
            {
                payload = JsonUtility.FromJson<EnterStagePayload>(response.ResultJson);
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e);
                return new EnterStageResult(EnterStageStatus.Offline);
            }

            if (payload == null || response.State == null || string.IsNullOrEmpty(payload.Ticket))
                return new EnterStageResult(EnterStageStatus.Offline);

            // EXP và Coin lên cấp do server cộng, đã nằm trong state.
            var saved = _apply(response.State);
            var battle = new ChessBattle(_data, stage, payload.Team, payload.Seed) { Ticket = payload.Ticket };
            return new EnterStageResult(EnterStageStatus.Entered, battle, payload.StaminaCost, saved);
        }

        // Chỉ số trong trận = gốc + % sao + % cấp; config cấp hoặc sao lỗi thì dùng chỉ số theo sao như trước.
        private CombatStats StatsOf(CharacterDefinition c) =>
            _levels.IsConfigValid && Stars.IsConfigValid
                ? GrowthStats.Get(c, Stars.GetStarUps(c.Id), _levels.GetLevel(c.Id), _starConfig.StatPercentPerStar, _levelConfig.StatPercentPerLevel)
                : Stars.GetCombatStats(c);

        private static EnterStageStatus RejectionOf(CommandCode code) => code switch
        {
            CommandCode.Invalid => EnterStageStatus.Invalid,
            CommandCode.WrongKind => EnterStageStatus.WrongKind,
            CommandCode.Locked => EnterStageStatus.Locked,
            CommandCode.EmptyTeam => EnterStageStatus.EmptyTeam,
            CommandCode.NotEnoughStamina => EnterStageStatus.NotEnoughStamina,
            CommandCode.NotOwned => EnterStageStatus.InvalidCharacter,
            CommandCode.BadFormation => EnterStageStatus.BadFormation,
            _ => EnterStageStatus.Unknown,
        };

        // Trạng thái nào CanEnter thêm về sau mà chưa ánh xạ thì bị từ chối (Unknown), không rơi xuống bước trừ thể lực.
        private static EnterStageStatus RejectionOf(StageEnterStatus status) => status switch
        {
            StageEnterStatus.Invalid => EnterStageStatus.Invalid,
            StageEnterStatus.WrongKind => EnterStageStatus.WrongKind,
            StageEnterStatus.Locked => EnterStageStatus.Locked,
            StageEnterStatus.EmptyTeam => EnterStageStatus.EmptyTeam,
            StageEnterStatus.NotEnoughStamina => EnterStageStatus.NotEnoughStamina,
            _ => EnterStageStatus.Unknown,
        };

        public void EndBattle() => Current = null;

        public bool Persist() => _persist();

        // Dữ liệu trong PlayerSave đã bị ghi đè trước khi gọi; ở đây chỉ xoá trạng thái chạy (D-005).
        public void ResetRuntime()
        {
            Current = null;
            Progress.ResetRuntime();
            AutoEnabled = false;
            FastEnabled = false;
        }

        private static bool IsBattleReady(CharacterDefinition c) =>
            c.Validate().Count == 0
            && CombatSkillRules.Validate(c.BasicAttack, SkillKind.Basic).Count == 0
            && CombatSkillRules.Validate(c.Skill, SkillKind.Skill).Count == 0
            && CombatSkillRules.Validate(c.Ultimate, SkillKind.Ultimate).Count == 0;
    }
}
