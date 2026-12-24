using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEditor;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Ảnh chụp bộ nhớ ngay lúc persist chạy: để test thấy "đã đổi xong chưa".
    internal readonly struct PersistSnapshot
    {
        public PersistSnapshot(long coin, long gem, string cleared, int staminaCurrent, long staminaAnchor, bool? watchedClaimed)
        {
            Coin = coin;
            Gem = gem;
            Cleared = cleared;
            StaminaCurrent = staminaCurrent;
            StaminaAnchor = staminaAnchor;
            WatchedClaimed = watchedClaimed;
        }

        public long Coin { get; }
        public long Gem { get; }
        public string Cleared { get; }
        public int StaminaCurrent { get; }
        public long StaminaAnchor { get; }
        public bool? WatchedClaimed { get; }
    }

    // Một save, một ví, một đồng hồ giả và mọi dịch vụ Combat nối đúng như GameBootstrap; persist là stub đếm và chụp.
    internal sealed class CombatRig
    {
        public static readonly DateTime T0 = new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        private readonly List<PersistSnapshot> _snapshots = new List<PersistSnapshot>();

        public CombatRig(StageDefinition[] stages, CharacterDefinition[] team = null, Action<SerializedObject> configEdit = null)
        {
            Now = T0;
            Save = new PlayerSave();
            Wallet = new Wallet(Save);
            team ??= new[] { CombatTestData.Hero("a"), CombatTestData.Hero("b") };
            var catalog = TestData.Catalog(team);
            Roster = new Roster(Save, catalog);
            foreach (var hero in team)
            {
                Roster.Add(hero.Id);
                Roster.AddToTeam(hero.Id);
            }

            Config = CombatTestData.Config(so =>
            {
                so.FindProperty("_stages").objectReferenceValue = CombatTestData.Catalog(stages);
                configEdit?.Invoke(so);
            });
            // Server trong bộ nhớ chạy lệnh thật, đồng hồ theo Now; mốc ban đầu là save của rig (đội, thể lực, màn đã qua).
            Server = new LocalGameServer(() => Now, Data = ServerData(catalog, Config));
            Gate = new CommandGate(_ => new TaskCompletionSource<bool>().Task);
            Server.SignInAsync().Sync();
            Server.Seed(JsonUtility.ToJson(Save));
            Server.BootstrapAsync().Sync();
            Stamina = new StaminaService(Save, Config, () => Now);
            Progress = new StageProgressService(Save, Config.Stages, Stamina, Server, Gate, Apply, Persist);
            Stars = ServerRig.IdleStars(Save, Roster, catalog, ScriptableObject.CreateInstance<StarConfig>());
            LevelConfig = ScriptableObject.CreateInstance<LevelConfig>();
            StarConfig = ScriptableObject.CreateInstance<StarConfig>();
            PlayerLevel = new PlayerLevelService(Save, LevelConfig, Persist);
            Levels = new CharacterLevelService(Save, Roster, Wallet, catalog, LevelConfig, Server, Gate, Apply);
            Service = CombatTestData.Service(Config, Roster, Persist, Stamina, Progress, Stars, Server, Gate, Apply,
                Levels, PlayerLevel, LevelConfig, StarConfig, Data);
        }

        // Dữ liệu cân bằng server đang dùng: test sửa thẳng (thưởng Item, trần kho).
        public GameData Data { get; }
        public LocalGameServer Server { get; }
        public CommandGate Gate { get; }

        // Giống GameSession.ApplyServerState: chép state server vào save, báo view, lưu một lần.
        public bool Apply(ServerState state)
        {
            ServerStateApplier.Apply(Save, state);
            Wallet.NotifyChanged();
            Roster.NotifyChanged();
            PlayerLevel.NotifyStateApplied();
            return Persist();
        }

        private static GameData ServerData(CharacterCatalog characters, CombatConfig config)
        {
            var data = ChessTestData.Data();
            data.MaxStars = 5;
            data.MaxTeamSize = 5;
            data.StarCosts = new List<int> { 2, 4, 6, 8 };
            data.Stamina = new StaminaData { Max = config.MaxStamina, RegenSeconds = config.StaminaRegenSeconds };
            // Đội của rig theo thứ tự Vua, Mã, Xe, Tượng, Tốt, khoẻ gấp nhiều lần địch để thắng ngay nước đầu.
            for (var i = 0; i < characters.Items.Count; i++)
            {
                var c = characters.Items[i];
                var chess = data.Characters.Find(d => d.Id == ChessTestData.Id(TeamClasses[Math.Min(i, TeamClasses.Length - 1)]));
                data.Characters.Add(new CharacterData
                {
                    Id = c.Id, BaseStars = Math.Max(c.Stars, 1), ChessClass = chess.ChessClass, Hp = 3000, Attack = 1000, CritPercent = 0,
                    Skills = chess.Skills, Ultimate = chess.Ultimate, Promotion = chess.Promotion,
                });
            }

            if (config.Stages != null)
                foreach (var s in config.Stages.Items)
                {
                    if (s == null) continue;
                    data.Stages.Add(new StageData
                    {
                        Id = s.Id,
                        Kind = (int)s.Kind,
                        StaminaCost = s.StaminaCost,
                        FirstClear = Reward(s.FirstClearReward),
                        Repeat = Reward(s.RepeatReward),
                        // Vua địch đứng ngay trước mặt Vua của rig.Team.
                        Enemies = s.Kind == StageKind.Battle ? new List<ChessEnemyData> { ChessTestData.Enemy(ChessClass.King, 0, 2) } : new List<ChessEnemyData>(),
                    });
                }

            return data;
        }

        private static RewardData Reward(IReadOnlyList<CurrencyAmount> lines) => new()
        {
            Gem = lines.Where(l => l.Type == CurrencyType.Gem).Sum(l => l.Amount),
            Coin = lines.Where(l => l.Type == CurrencyType.Coin).Sum(l => l.Amount),
        };

        private static readonly ChessClass[] TeamClasses = { ChessClass.King, ChessClass.Knight, ChessClass.Rook, ChessClass.Bishop, ChessClass.Pawn };

        // Đội đang có, xếp ở hàng thứ hai từ trái sang.
        public List<ChessPlacement> Team => Roster.GetBattleTeam().Select((c, i) => new ChessPlacement { CharacterId = c.Id, Cell = ChessBoard.Cell(i, 1) }).ToList();

        // Vào trận bằng đường thật: có trả thể lực, có vé.
        public ChessBattle Enter(string stageId)
        {
            var entered = Service.EnterStageAsync(stageId, Team).Sync();
            NUnit.Framework.Assert.AreEqual(EnterStageStatus.Entered, entered.Status, $"stage '{stageId}'");
            return entered.Battle;
        }

        public ChessBattle Win(string stageId)
        {
            var battle = Enter(stageId);
            CombatTestData.PlayToWin(battle);
            return battle;
        }

        public DateTime Now { get; set; }
        public PlayerSave Save { get; }
        public Wallet Wallet { get; }
        public Roster Roster { get; }
        public CombatConfig Config { get; }
        public StaminaService Stamina { get; }
        public StageProgressService Progress { get; }
        public StarService Stars { get; }
        public LevelConfig LevelConfig { get; }
        public StarConfig StarConfig { get; }
        public PlayerLevelService PlayerLevel { get; }
        public CharacterLevelService Levels { get; }
        public CombatService Service { get; }
        public bool PersistResult { get; set; } = true;
        // Persist ném lỗi (đĩa hỏng giữa chừng); đếm lần gọi trước khi ném.
        public bool PersistThrows { get; set; }
        public int PersistCalls { get; private set; }
        // Trận mà test muốn biết RewardsClaimed của nó lúc persist chạy.
        public ChessBattle Watched { get; set; }
        public IReadOnlyList<PersistSnapshot> Snapshots => _snapshots;

        public bool Persist()
        {
            PersistCalls++;
            if (PersistThrows) throw new InvalidOperationException("boom");
            _snapshots.Add(new PersistSnapshot(Wallet.Get(CurrencyType.Coin), Wallet.Get(CurrencyType.Gem),
                string.Join(",", Save.ClearedStages), Save.Stamina.Current, Save.Stamina.AnchorUtcTicks,
                Watched?.RewardsClaimed));
            return PersistResult;
        }

        // Đặt thể lực thô đang hồi dở: Current điểm, mốc cách bây giờ `secondsAgo` giây.
        public void SetStamina(int current, double secondsAgo = 0)
        {
            Save.Stamina.Current = current;
            Save.Stamina.AnchorUtcTicks = Now.Ticks - (long)(secondsAgo * TimeSpan.TicksPerSecond);
            Server.State.Stamina = new StaminaState { Current = Save.Stamina.Current, AnchorUtcTicks = Save.Stamina.AnchorUtcTicks };
        }

        // Mọi thứ một lần thử có thể làm đổi (trừ trận hiện tại và số lần persist): so hai chuỗi này để chứng minh "không đổi gì".
        // extraPersists: số lần lưu mong đợi thêm (gửi trận thắng thì ghi UnsentWin trước, không đổi gì khác).
        public string State(int extraPersists = 0)
        {
            _ = Stamina.Current; // chốt phần hồi trước khi đọc số thô, vì đọc là chốt
            return string.Join("|", Wallet.Get(CurrencyType.Coin), Wallet.Get(CurrencyType.Gem),
                string.Join(",", Save.ClearedStages), Save.Stamina.Current, Save.Stamina.AnchorUtcTicks, PersistCalls + extraPersists);
        }

        // Nâng sao do server làm: ghi ở cả hai nơi, vì mỗi lệnh áp state server đè lên save của máy.
        public void StarUp(string id, int count)
        {
            Save.StarUps.Add(new StarUpEntry { CharacterId = id, Count = count });
            Server.State.StarUps.Add(new StarUpEntry { CharacterId = id, Count = count });
        }

        public void Clear(params string[] ids)
        {
            Save.ClearedStages.AddRange(ids.Where(id => !Save.ClearedStages.Contains(id)));
            Server.State.ClearedStages = new List<string>(Save.ClearedStages);
        }
    }
}
