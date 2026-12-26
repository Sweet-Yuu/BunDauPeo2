using System.Collections;
using System.IO;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Missions;
using BunDauPeo.Gacha;
using BunDauPeo.Items;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BunDauPeo.Boot
{
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private CharacterCatalog _catalog;
        [SerializeField] private NewGameConfig _newGameConfig;
        [SerializeField] private GachaBannerCatalog _bannerCatalog;
        [SerializeField] private RestaurantConfig _restaurantConfig;
        [SerializeField] private CombatConfig _combatConfig;
        [SerializeField] private StarConfig _starConfig;
        [SerializeField] private LevelConfig _levelConfig;
        [SerializeField] private MissionCatalog _missionCatalog;
        [SerializeField] private ItemCatalog _itemCatalog;
        [SerializeField] private ChessConfig _chessConfig;
        [SerializeField] private CafeConfig _cafeConfig;
        [SerializeField] private FeatureUnlockConfig _featureConfig;
        [SerializeField] private string _startScene;
        // Quá hạn này mà bảng chữ chưa nạp xong (mạng web lỗi) thì vẫn vào Tiêu đề.
        [SerializeField] private float _textLoadTimeoutSeconds;

        // Chỉ bản khởi động thành công mới là "active"; nạp lại scene Boot sẽ sinh bản thứ hai và hai session cùng ghi đè save của nhau.
        private static GameBootstrap _active;

        private OnlineStartup _startup;

        // Dùng chung cho game và công cụ Editor để cả hai luôn trỏ tới cùng một file save.
        public static string SavePath => SavePathOverride ?? Path.Combine(Application.persistentDataPath, "save.json");

        // Không đặt lại trong ResetStatics: tắt domain reload thì giá trị sống tiếp, nên người đặt phải tự trả về null.
        public static string SavePathOverride { get; set; }

        // Test đặt server giả ở đây và tự trả về null như SavePathOverride; null = Boot tự chọn server.
        public static System.Func<IGameServer> ServerFactory { get; set; }

        // Test đặt tài khoản giả ở đây và tự trả về null; null = UGS cho server UGS, còn lại LocalAccountService.
        public static System.Func<IAccountService> AccountFactory { get; set; }

        // Test đặt một lần nạp treo ở đây và tự trả về null; null = nạp bảng chữ thật.
        public static System.Func<System.Threading.Tasks.Task> TextLoader { get; set; }

        // Menu Tools/BunDauPeo/Online Mode ghi vào đây (EditorPrefs); bản build bỏ qua.
        public static bool UseUgsInEditor { get; set; }

        // null cho tới khi Tiêu đề dựng xong session từ server.
        public GameSession Session => _startup?.Session;

        // Tắt domain reload thì static còn nguyên sang lần Play sau.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _active = null;

        private void Awake()
        {
            if (_catalog == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_catalog)} is not assigned.", this);
                return;
            }

            if (_newGameConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_newGameConfig)} is not assigned.", this);
                return;
            }

            if (_bannerCatalog == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_bannerCatalog)} is not assigned.", this);
                return;
            }

            if (_restaurantConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_restaurantConfig)} is not assigned.", this);
                return;
            }

            if (_combatConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_combatConfig)} is not assigned.", this);
                return;
            }

            if (_starConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_starConfig)} is not assigned.", this);
                return;
            }

            if (_levelConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_levelConfig)} is not assigned.", this);
                return;
            }

            if (_missionCatalog == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_missionCatalog)} is not assigned.", this);
                return;
            }

            if (_itemCatalog == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_itemCatalog)} is not assigned.", this);
                return;
            }

            if (_chessConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_chessConfig)} is not assigned.", this);
                return;
            }

            if (_cafeConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_cafeConfig)} is not assigned.", this);
                return;
            }

            if (_featureConfig == null)
            {
                Debug.LogError($"{nameof(GameBootstrap)}: field {nameof(_featureConfig)} is not assigned.", this);
                return;
            }

            if (_active != null && _active != this)
            {
                Destroy(gameObject);
                return;
            }

            // Xoá service của lần Play trước; session chỉ dựng sau khi đăng nhập (Tiêu đề gọi IGameStarter.StartAsync).
            ServiceLocator.Clear();
            var cached = ReadCache();
            GameLanguage.Current = GameLanguage.Resolve(cached?.Language ?? "");

            // Dữ liệu cân bằng dựng một lần từ các SO: server Local dùng để chạy luật, máy so mã băm với server thật.
            var gameData = GameDataBuilder.Build(_catalog, _bannerCatalog, _starConfig, _combatConfig, _newGameConfig, _missionCatalog,
                _itemCatalog, _levelConfig, _restaurantConfig, _chessConfig, _cafeConfig, _featureConfig);

            var server = ServerFactory != null
                ? ServerFactory()
                : ServerChoice.Create(Application.isEditor, UseUgsInEditor, Debug.isDebugBuild);
            if (server == null)
            {
                // Editor chế độ Local: bản đệm làm dữ liệu "server" để tiến độ còn qua các lần Play.
                var local = new LocalGameServer(gameData);
                if (cached != null) local.Seed(JsonUtility.ToJson(cached));
                server = local;
            }

            (server as LocalGameServer)?.UseDataIfEmpty(gameData);
            // Quà Local đọc từ gifts.json cạnh save (spec đợt 4 mục 3.7); không có file = không có quà. Test gán Gifts thì file bị bỏ qua.
            if (server is LocalGameServer localServer && string.IsNullOrEmpty(localServer.GiftsPath))
                localServer.GiftsPath = Path.Combine(Path.GetDirectoryName(SavePath) ?? "", "gifts.json");
            IAccountService account = AccountFactory?.Invoke();
            // Google dời sang sau (plugin cần Unity 6.5+): chưa có nguồn ID token nên không có nút Google.
            if (account == null && server is Online.UgsGameServer ugs) account = new Online.UgsAccountService(ugs.Environment, allowUserPass: !WebDemo.IsWeb,
                itch: WebDemo.IsWeb ? new ItchAuthorizer(new Online.ItchBrowser()) : null);
            _startup = new OnlineStartup(server, new ServerTime(), SavePath, _catalog, _newGameConfig, _bannerCatalog,
                _restaurantConfig, _combatConfig, _starConfig, gameData, gameObject, account, _levelConfig, _cafeConfig);
            // Cache có thể null (game mới): khi đó chỉ giữ trong bộ nhớ tới lúc session dựng (Bind lưu hộ).
            _startup.Sound = new SoundSettings(cached, () => cached == null || new SaveService(SavePath).Save(cached));
            _startup.Items = new ItemLookup(_itemCatalog);
            _startup.RegisterBase();

            _active = this;
            DontDestroyOnLoad(gameObject);

            // Scene khởi đầu do dữ liệu quyết định để spec hub sau này đổi scene mà không sửa code.
            if (!string.IsNullOrEmpty(_startScene)) StartCoroutine(LoadStartScene());
        }

        // Chờ nạp bảng chữ rồi mới vào Tiêu đề: WebGL không đọc đồng bộ được, vào sớm sẽ thấy "#key".
        // Đếm hạn theo frame: Task.Delay cần timer thread, WebGL không có.
        private IEnumerator LoadStartScene()
        {
            var load = TextLoader != null ? TextLoader() : GameText.InitializeAsync();
            var deadline = Time.realtimeSinceStartup + _textLoadTimeoutSeconds;
            while (!load.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

            // Vẫn vào game: thiếu chữ còn hơn treo ở Boot.
            if (!load.IsCompleted) Debug.LogError($"{nameof(GameBootstrap)}: text tables not loaded after {_textLoadTimeoutSeconds} s.", this);
            else if (load.IsFaulted) Debug.LogException(load.Exception, this);

            SceneManager.LoadScene(_startScene);
        }

        // Bản đệm chỉ để hiện ngôn ngữ đã lưu ở Tiêu đề; đọc lỗi thì tiếng Anh, không chặn khởi động.
        private PlayerSave ReadCache()
        {
            try
            {
                return new SaveService(SavePath).Load();
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning($"{nameof(GameBootstrap)}: cannot read save cache: {e.Message}", this);
                return null;
            }
        }

        private void Update()
        {
            _startup?.Sync?.Tick(Time.unscaledDeltaTime);
            _startup?.Coins?.Tick(Time.unscaledDeltaTime);
            _startup?.Sales?.Tick(Time.unscaledDeltaTime);
        }

        // Heartbeat TRƯỚC Persist, gọi tường minh vì Unity không đảm bảo thứ tự giữa các MonoBehaviour (spec 10).
        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveAndFlush();
            else _startup?.Restaurant?.OnAppResume();
        }

        private void OnApplicationQuit() => SaveAndFlush();

        // Đẩy ngay, không đợi gộp lượt: hệ điều hành có thể giết app sau khi vào nền (spec 5.5).
        private void SaveAndFlush()
        {
            _startup?.Restaurant?.OnAppPause();
            _startup?.Session?.Persist();
            _ = _startup?.Coins?.FlushAsync();
            _ = _startup?.Sales?.FlushAsync();
            _ = _startup?.Sync?.FlushAsync();
        }
    }
}
