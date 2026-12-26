using System;
using System.IO;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Restaurant;
using BunDauPeo.Missions;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Boot
{
    // Đăng nhập → Bootstrap (giờ server) → tải save → dựng session → đăng ký service (spec 5.4).
    // Mỗi bước thành công mới ghi vào trường của nó, nên Thử lại chạy tiếp từ bước lỗi và lệnh lỗi không đổi gì.
    public sealed class OnlineStartup : IGameStarter
    {
        private readonly IGameServer _server;
        private readonly ServerTime _time;
        private readonly string _savePath;
        private readonly CharacterCatalog _catalog;
        private readonly NewGameConfig _newGame;
        private readonly GachaBannerCatalog _banners;
        private readonly RestaurantConfig _restaurantConfig;
        private readonly CombatConfig _combatConfig;
        private readonly StarConfig _starConfig;
        private readonly LevelConfig _levelConfig;
        private readonly CafeConfig _cafeConfig;
        private readonly GameData _data;
        private readonly CommandGate _gate = new(CommandGate.RealtimeDelay);
        private readonly GameObject _host;
        private readonly IAccountService _account;

        private bool _signedIn;
        private bool _saveLoaded;
        private PlayerSave _serverSave;
        private BootstrapResponse _bootstrap;
        private UnsentWin _unsentWin = new();
        private Task<OnlineStatus> _running;
        private RestaurantRunner _runner;
        private MailService _mail;
        private GiftService _gifts;

        public OnlineStartup(IGameServer server, ServerTime time, string savePath, CharacterCatalog catalog,
            NewGameConfig newGame, GachaBannerCatalog banners, RestaurantConfig restaurantConfig,
            CombatConfig combatConfig, StarConfig starConfig, GameData data, GameObject host, IAccountService account = null,
            LevelConfig levelConfig = null, CafeConfig cafeConfig = null)
        {
            // Test dựng thẳng không có asset thì dùng số khởi điểm trong code.
            _levelConfig = levelConfig != null ? levelConfig : ScriptableObject.CreateInstance<LevelConfig>();
            _cafeConfig = cafeConfig != null ? cafeConfig : ScriptableObject.CreateInstance<CafeConfig>();
            _account = account ?? new LocalAccountService();
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _savePath = savePath ?? throw new ArgumentNullException(nameof(savePath));
            _catalog = catalog;
            _newGame = newGame;
            _banners = banners;
            _restaurantConfig = restaurantConfig;
            _combatConfig = combatConfig;
            _starConfig = starConfig;
            // Cổng sống suốt app nên nối một lần ở đây: lệnh game báo state mất cũng về Tiêu đề, như đẩy save.
            _gate.NoState += () => NoState.SafeInvoke();
            _gate.AlreadyDone += state => Session?.ApplyServerState(state);
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _host = host != null ? host : throw new ArgumentNullException(nameof(host));
        }

        // Cài đặt âm thanh sống suốt app (Tiêu đề cần trước khi có session); GameBootstrap gán trước RegisterBase.
        public SoundSettings Sound { get; set; }
        // Tên, icon Item cho Kho đồ (GameBootstrap gán); null = mọi Id hiện như Id lạ.
        public BunDauPeo.Items.ItemLookup Items { get; set; }
        public GameSession Session { get; private set; }
        public RestaurantService Restaurant { get; private set; }
        public CloudSync Sync { get; private set; }
        public RestaurantCoinQueue Coins { get; private set; }
        public DishSaleQueue Sales { get; private set; }
        public CommandGate Gate => _gate;
        public bool IsStarted => Session != null;

        public event Action<OnlineStatus> ConnectionProblem;
        public event Action ConnectionRestored;
        public event Action NoState;

        // Ba service sống qua Shutdown: Tiêu đề cần chúng để dựng lại session.
        public void RegisterBase()
        {
            ServiceLocator.Register<IGameStarter>(this);
            if (Sound != null) ServiceLocator.Register(Sound);
            if (Items != null) ServiceLocator.Register(Items);
            ServiceLocator.Register(_server);
            ServiceLocator.Register(_time);
            ServiceLocator.Register(_data);
            ServiceLocator.Register(_gate);
            ServiceLocator.Register(_account);
            ServiceLocator.Register(new AccountSwitcher(SwitchAccountAsync));
            // Đọc lại mỗi lần hỏi: Tiêu đề có thể mở lại trong cùng một lần chạy app (spec 5.7).
            ServiceLocator.Register(new LocalProgress(() => System.IO.File.Exists(_savePath),
                () => ReadFirstRunPending(_savePath),
                () => Session?.ClearFirstRunBox()));
        }

        // Dấu hộp lần đầu (spec 5.7); Tiêu đề hỏi mỗi lần chạm. File đang bị khoá thì coi như không có dấu:
        // không phải save hỏng (L-003), không ghi gì, lần chạm sau đọc lại.
        public static bool ReadFirstRunPending(string savePath)
        {
            if (!System.IO.File.Exists(savePath)) return false;
            try
            {
                return new SaveService(savePath).Load()?.ShowFirstRunBox == true;
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"{nameof(OnlineStartup)}: save locked, first run flag read as false: {e.Message}");
                return false;
            }
        }

        public Task<OnlineStatus> StartAsync()
        {
            if (IsStarted) return Task.FromResult(OnlineStatus.Ok);
            if (_running == null || _running.IsCompleted) _running = RunAsync();
            return _running;
        }

        // Đăng nhập giữ nguyên (cùng người chơi); Bootstrap và tải save chạy lại để lấy bản mới trên server.
        public void Shutdown()
        {
            // Lệnh đang chờ Thử lại thuộc phiên cũ: nhả cổng, không thì Busy kẹt sang phiên sau.
            _gate.Abort();
            TearDownGame();
            _saveLoaded = false;
            _serverSave = null;
            _bootstrap = null;
        }

        private void TearDownGame()
        {
            _mail?.Dispose();
            _mail = null;
            if (_runner != null)
            {
                // Destroy chờ cuối khung: tắt ngay để quán không ghi bản đệm sau khi Xoá tài khoản đã xoá nó.
                _runner.enabled = false;
                if (Application.isPlaying) UnityEngine.Object.Destroy(_runner);
                else UnityEngine.Object.DestroyImmediate(_runner);
            }

            // Session cũ bị bỏ cùng các handler đã gắn vào nó; ResetCompleted không còn ai bắn.
            Sync?.Stop();
            // Scene quán huỷ sau khi về Tiêu đề vẫn báo Left: không gửi Coin chờ của phiên cũ qua cổng dùng chung.
            _ = Coins?.SuspendAsync();
            _ = Sales?.SuspendAsync();
            _runner = null;
            Session = null;
            Restaurant = null;
            Sync = null;
            Coins = null;
            Sales = null;
            Sound?.Unbind();
            ServiceLocator.Clear();
            RegisterBase();
        }

        // JSON hỏng không phải "chưa có save": tạo game mới lúc đó sẽ đè save thật trên server.
        public static bool TryParseSave(string json, out PlayerSave save)
        {
            save = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                save = JsonUtility.FromJson<PlayerSave>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            return save != null;
        }

        private async Task<OnlineStatus> RunAsync()
        {
            if (!_signedIn)
            {
                var status = await _server.SignInAsync();
                if (status != OnlineStatus.Ok) return status;
                _signedIn = true;
                // Danh tính đã liên kết (Hồ sơ, thư ghim, việc tân thủ); lỗi thì giữ danh sách cũ.
                await _account.RefreshAsync();
            }

            // State và save luôn tải lại cùng nhau: ghép state cũ với save mới hơn (máy khác vừa ghi) thì món đã mua bị cộng hai lần.
            if (!_saveLoaded)
            {
                var boot = await _server.BootstrapAsync();
                if (!boot.Ok) return boot.Status;
                if (boot.Value.State == null)
                {
                    Debug.LogError($"{nameof(OnlineStartup)}: bootstrap returned no state, game not started");
                    return OnlineStatus.ServerError;
                }

                _time.Sync(boot.Value.ServerUtcTicks);
                var expected = DataHash.Of(GameDataBuilder.ToJson(_data));
                // Không chặn: server khác bản dữ liệu chỉ lệch số liệu, còn lệnh vẫn chạy đúng luật của server.
                if (boot.Value.DataHash != expected)
                    Debug.LogWarning($"{nameof(OnlineStartup)}: server data hash {boot.Value.DataHash} differs from this build {expected}");
                _bootstrap = boot.Value;

                var load = await _server.LoadSaveAsync();
                if (!load.Ok) return load.Status;
                PlayerSave save = null;
                if (load.Value != null && !TryParseSave(load.Value, out save))
                {
                    Debug.LogError($"{nameof(OnlineStartup)}: server save is not valid JSON, game not started");
                    return OnlineStatus.ServerError;
                }

                var sent = await SendUnsentWinAsync();
                if (sent != OnlineStatus.Ok) return sent;

                _serverSave = save;
                _saveLoaded = true;
            }

            try
            {
                Build();
            }
            catch (Exception e)
            {
                // Không để nửa số service đã đăng ký; lần Thử lại dựng lại từ bản đã tải.
                Debug.LogException(e);
                TearDownGame();
                return OnlineStatus.ServerError;
            }

            // Không chặn vào game: lỗi mạng thì Hộp thư thử lại khi mở (RefreshAsync không ném lỗi).
            _ = _gifts.RefreshAsync();
            return OnlineStatus.Ok;
        }

        // Thắng trận rồi tắt game lúc mất mạng: trận còn ở bản đệm, gửi trước khi Build ghi đè bản đệm bằng save server.
        // Vé khác vé server đang giữ (đã trao thưởng, đã vào trận khác, Reset, đổi tài khoản) thì bỏ.
        // Mất mạng trả lỗi để Tiêu đề Thử lại từ Bootstrap; server lỗi thì vẫn cho vào game và giữ trận cho lần mở sau.
        private async Task<OnlineStatus> SendUnsentWinAsync()
        {
            _unsentWin = new UnsentWin();
            var win = ReadUnsentWin();
            if (string.IsNullOrEmpty(win?.Ticket) || win.Ticket != _bootstrap.State.PendingTicket) return OnlineStatus.Ok;

            var result = await _server.CompleteStageAsync(Guid.NewGuid().ToString("N"), win.Ticket, win.Moves);
            if (result.Status == OnlineStatus.NetworkError) return result.Status;
            // Máy khác vừa giành phiên, hoặc server chưa có state: lệnh chưa chạy, trận vẫn còn nguyên giá trị.
            if (!result.Ok || (CommandCode)result.Value.Code is CommandCode.OtherDevice or CommandCode.NoState)
            {
                Debug.LogWarning($"{nameof(OnlineStartup)}: unsent win kept for the next start ({result.Status}, code {result.Value?.Code})");
                _unsentWin = win;
                return OnlineStatus.Ok;
            }

            if ((CommandCode)result.Value.Code != CommandCode.Ok)
                Debug.LogWarning($"{nameof(OnlineStartup)}: unsent win refused, code {result.Value.Code}, stage {_bootstrap.State.PendingStageId}");
            if (result.Value.State != null) _bootstrap.State = result.Value.State;
            return OnlineStatus.Ok;
        }

        // Bản đệm không đọc được thì chỉ mất trận chờ gửi, không chặn vào game.
        private UnsentWin ReadUnsentWin()
        {
            if (!File.Exists(_savePath)) return null;
            try
            {
                return new SaveService(_savePath).Load()?.UnsentWin;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"{nameof(OnlineStartup)}: cache not readable, unsent win skipped: {e.Message}");
                return null;
            }
        }

        // Đăng nhập tài khoản khác (spec đợt 3 8.3): dừng đẩy save trước, để save cũ không ghi vào người chơi mới.
        // Lỗi thì giữ nguyên session và đẩy lại; thành công thì bỏ session, người gọi nạp Tiêu đề (cache được server ghi đè).
        private async Task<AccountResult> SwitchAccountAsync(Func<Task<AccountResult>> signIn)
        {
            var sync = Sync;
            if (sync != null) await sync.StopAsync();
            // Gửi nốt Coin quán cho người chơi cũ rồi ngừng, để số chờ không cộng vào tài khoản mới.
            var coins = Coins;
            var sales = Sales;
            if (coins != null)
            {
                await coins.FlushAsync();
                await coins.SuspendAsync();
                await sales.FlushAsync();
                await sales.SuspendAsync();
            }

            var result = await signIn();
            if (!result.Ok)
            {
                coins?.Resume();
                sales?.Resume();
                if (sync != null)
                {
                    sync.Resume();
                    sync.MarkDirty();
                }

                // Đăng nhập ẩn danh lại ở bước sau nếu phiên SDK mất đúng lúc mất mạng (UgsGameServer.SignInAsync bỏ qua khi còn đăng nhập).
                _signedIn = false;
                return result;
            }

            Shutdown();
            return result;
        }

        // Xoá tài khoản (spec 5.8): server xoá dữ liệu và tài khoản trước; lỗi thì không xoá gì trên máy và đẩy lại save.
        private async Task<OnlineStatus> DeleteAccountAsync(CloudSync sync, RestaurantCoinQueue coins, DishSaleQueue sales)
        {
            await sync.StopAsync();
            await coins.SuspendAsync();
            await sales.SuspendAsync();
            var status = await _server.DeleteAccountAsync();
            if (status != OnlineStatus.Ok)
            {
                // UGS xoá dữ liệu rồi mới xoá tài khoản: bước sau lỗi thì server có thể đã trống, nên đẩy lại save trong bộ nhớ ngay.
                sync.Resume();
                sync.MarkDirty();
                coins.Resume();
                sales.Resume();
                return status;
            }

            _signedIn = false;
            Shutdown();
            // Tài khoản đã mất nên bản đệm chỉ còn là rác; xoá lỗi thì lần sau vẫn là game mới (server không có save), chỉ cần log.
            new SaveService(_savePath).DeleteAll();
            // Như cài mới: Tiêu đề tiếng Anh tới khi người chơi chọn (D-012).
            GameLanguage.Current = GameLanguage.Resolve("");
            return OnlineStatus.Ok;
        }

        private void Build()
        {
            var session = new GameSession(new SaveService(_savePath), _catalog, _newGame, _serverSave, _data);
            // Server là bản chính của Coin, Gem, Item, cấp, nhân vật… (spec con 4.3, spec Item 8.1); save đợt 1 còn đội/nhân viên/avatar trỏ tới nhân vật server không biết.
            session.Save.UnsentWin = _unsentWin;
            session.ApplyServerState(_bootstrap.State);
            var pruned = ServerStateApplier.PruneUnowned(session.Save);
            if (pruned) session.Persist();
            if (Sound != null)
            {
                Sound.Bind(session.Save, session.Persist);
                session.ResetCompleted += Sound.NotifyReset;
            }
            ServiceLocator.Register(session.Wallet);
            ServiceLocator.Register(session.Inventory);
            ServiceLocator.Register(session.Roster);
            ServiceLocator.Register(new CharacterListSettings(session.Save, session.Persist));
            ServiceLocator.Register(new BattleSettings(session.Save, session.Persist, () => _time.UtcNow));
            session.ApplyLanguage();
            ServiceLocator.Register(new LanguageSwitcher(session.SetLanguage));
            ServiceLocator.Register(new PlayerProfile(() => session.Save.PlayerName, () => session.Save.AvatarCharacterId,
                session.SetPlayerName, session.SetAvatar,
                n => session.RenamePlayer(n, _time.UtcNow.Ticks), () => session.NameDaysLeft(_time.UtcNow.Ticks)));
            ServiceLocator.Register(new DevCommands(_server, _gate, session.ApplyServerState));
            ServiceLocator.Register(new GachaService(session.Save, session.Wallet, _catalog, _banners,
                _server, _gate, session.ApplyServerState, () => _time.UtcNow));

            ServiceLocator.Register(new MissionService(session.Save, _data, _server, _gate, session.ApplyServerState,
                () => _time.UtcNow, () => MissionService.ClientDoneFromSave(session.Save, _account.IsLinked)));
            _mail?.Dispose();
            var gifts = _gifts = new GiftService(_server, _gate, session.ApplyServerState,
                () => GameLanguage.Code(GameLanguage.Current), () => _time.UtcNow.Ticks);
            ServiceLocator.Register(gifts);
            var rewardMails = new RewardMailService(_server, _gate, session.ApplyServerState);
            session.StateApplied += rewardMails.NotifyStateApplied;
            ServiceLocator.Register(rewardMails);
            var rewardSource = new RewardMailSource(session.Save);
            _mail = new MailService(session.Save, session.Persist,
                WebDemo.IsWeb
                    ? new IMailSource[] { new GiftMailSource(gifts, session.Save), rewardSource } // web: nhắc đăng nhập đã nằm ở Hồ sơ (D-021)
                    : new IMailSource[] { new LinkAccountMailSource(_account), new GiftMailSource(gifts, session.Save), rewardSource },
                _account, gifts, rewardMails);
            ServiceLocator.Register(_mail);
            var playerLevel = new PlayerLevelService(session.Save, _levelConfig, session.Persist);
            session.StateApplied += playerLevel.NotifyStateApplied;
            var features = new FeatureGate(session.Save, _data,
                id => _combatConfig.Stages.TryGet(id, out var stage) ? stage.DisplayName : id, session.Persist);
            session.StateApplied += features.NotifyStateApplied;
            ServiceLocator.Register(features);
            var coins = new RestaurantCoinQueue(_server, _gate, session.Wallet, session.ApplyServerState);
            var cafe = new CafeService(session.Save, _data, session.Wallet, _server, _gate, session.ApplyServerState,
                () => _time.UtcNow, _cafeConfig.SellFlushSeconds, session.Persist);
            session.StateApplied += cafe.Rebuild;
            ServiceLocator.Register(cafe);
            ServiceLocator.Register(_cafeConfig);
            // Coin đang hiện mà server chưa có phải tới server trước lệnh tiêu Coin. Cổng chỉ có một chỗ nên khi cả hai cùng chờ thì Coin quán cũ đi trước.
            void StageEarnings()
            {
                coins.Stage();
                cafe.Sales.Stage();
            }

            var purchase = new FurniturePurchase(_server, _gate, session.ApplyServerState, StageEarnings);
            var restaurant = new RestaurantService(_restaurantConfig, session.Save, session.Wallet, session.Roster,
                new System.Random(), new ServerClock(_time), _levelConfig, session.Persist, playerLevel,
                payFurniture: purchase.PayAsync);
            restaurant.Left += () => _ = coins.FlushAsync();
            _runner = _host.AddComponent<RestaurantRunner>();
            _runner.Init(restaurant);
            ServiceLocator.Register(restaurant);
            session.ResetCompleted += restaurant.ResetRuntime;

            var stars = new StarService(session.Save, session.Roster, _catalog, _starConfig,
                _server, _gate, session.ApplyServerState);
            ServiceLocator.Register(stars);

            var characterLevels = new CharacterLevelService(session.Save, session.Roster, session.Wallet, _catalog, _data,
                _server, _gate, session.ApplyServerState, StageEarnings);
            ServiceLocator.Register(_starConfig);
            ServiceLocator.Register(_levelConfig);
            ServiceLocator.Register(playerLevel);
            ServiceLocator.Register(new GuestVisits(cafe, _cafeConfig, () => playerLevel.Level, () => Time.realtimeSinceStartupAsDouble));
            ServiceLocator.Register(characterLevels);

            var stamina = new StaminaService(session.Save, _combatConfig, () => _time.UtcNow);
            var progress = new StageProgressService(session.Save, _combatConfig.Stages, stamina,
                _server, _gate, session.ApplyServerState, session.Persist) { QuestStageOpen = cafe.QuestStageOpen };
            var combat = new CombatService(_combatConfig, stars, playerLevel, stamina, progress, session.Persist, _server, _gate, session.ApplyServerState, _data);
            ServiceLocator.Register(combat);
            session.ResetCompleted += combat.ResetRuntime;
            var formation = new FormationService(session.Save, session.Roster, _data, session.Persist);
            ServiceLocator.Register(formation);
            session.ResetCompleted += formation.Reload;

            var sessionId = _bootstrap.SessionId;
            var sync = new CloudSync(_server, () => ServerStateApplier.ToUploadJson(session.Save), () => session.Save.SaveRevision++,
                () => sessionId);
            session.Persisted += sync.MarkDirty;
            // Game mới đã ghi bản đệm trong constructor, trước khi có người nghe Persisted: tự đánh dấu để server có save.
            if (session.IsNewGame || pruned) sync.MarkDirty();
            sync.Lost += () => ConnectionProblem.SafeInvoke(OnlineStatus.NetworkError);
            sync.Restored += () => ConnectionRestored.SafeInvoke();
            sync.OtherDevice += () => ConnectionProblem.SafeInvoke(OnlineStatus.OtherDevice);
            sync.NoState += () => NoState.SafeInvoke();

            // Hộp Mất kết nối: Thử lại đẩy ngay qua đây.
            ServiceLocator.Register(sync);
            ServiceLocator.Register(new GameResetter(() => session.ResetToDefaultsAsync(_server, sync, coins, cafe.Sales)));
            ServiceLocator.Register(new AccountDeleter(() => DeleteAccountAsync(sync, coins, cafe.Sales)));

            Session = session;
            Restaurant = restaurant;
            Sync = sync;
            Coins = coins;
            Sales = cafe.Sales;
        }
    }
}
