using System;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Bảng màu UI (D-022 bước 3+4, spec 4.3). Chỉnh trong asset Resources/UiPalette; màu mặc định ở đây = màu cũ
    // của code, để thiếu asset vẫn ra như cũ. Màu trùng y hệt giữa các màn gom về Common; màu gần giống vẫn để riêng.
    [CreateAssetMenu(menuName = "BunDauPeo/UI Palette", fileName = "UiPalette")]
    public sealed class UiPalette : ScriptableObject
    {
        public const string ResourcePath = "UiPalette";

        [SerializeField] private CommonPalette _common = new();
        [SerializeField] private BattlePalette _battle = new();
        [SerializeField] private CharactersPalette _characters = new();
        [SerializeField] private GachaPalette _gacha = new();
        [SerializeField] private RestaurantPalette _restaurant = new();
        [SerializeField] private HubPalette _hub = new();
        [SerializeField] private MiniGamesPalette _miniGames = new();
        [SerializeField] private DevPalette _dev = new();

        public CommonPalette Common => _common;
        public BattlePalette Battle => _battle;
        public CharactersPalette Characters => _characters;
        public GachaPalette Gacha => _gacha;
        public RestaurantPalette Restaurant => _restaurant;
        public HubPalette Hub => _hub;
        public MiniGamesPalette MiniGames => _miniGames;
        public DevPalette Dev => _dev;

        private static UiPalette _current;

        public static UiPalette Current
        {
            get
            {
                if (_current != null) return _current;
                _current = Resources.Load<UiPalette>(ResourcePath);
                if (_current != null) return _current;
                Debug.LogError($"Missing Resources/{ResourcePath} (UiPalette); using defaults.");
                return _current = CreateInstance<UiPalette>();
            }
        }

        // Tắt domain reload thì biến tĩnh sống qua lần Play trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _current = null;
    }

    [Serializable]
    public sealed class CommonPalette
    {
        [Tooltip("Xanh nhấn: tab/ô đang chọn, nút mở, ô đồng minh, thẻ chưa chọn ở Xếp nhân vật, nút DEV.")]
        public Color Accent = new(0.30f, 0.50f, 0.90f);
        [Tooltip("Viền thẻ đang chọn / đang trong đội (Trận, Chọn đội).")]
        public Color FrameOn = new(1f, 0.85f, 0.25f);
        [Tooltip("Viền thẻ không chọn; cũng là nút AUTO tắt.")]
        public Color FrameOff = new(0.30f, 0.33f, 0.45f);
        [Tooltip("Tab/ô lọc không chọn (Nhân vật).")]
        public Color TabIdle = new(0.30f, 0.34f, 0.46f);
        [Tooltip("Màn/đường nối chưa mở (Bản đồ).")]
        public Color Locked = new(0.35f, 0.36f, 0.42f);
        [Tooltip("Màn/đường nối đã qua (Bản đồ).")]
        public Color Cleared = new(0.30f, 0.70f, 0.40f);
        [Tooltip("Chấm/nút cam đang bật (hồ sơ khách, giới thiệu khách đặc trưng).")]
        public Color Gold = new(0.91f, 0.62f, 0.10f);
        [Tooltip("Nút/tab xám tắt (hồ sơ khách, tab Truyện).")]
        public Color Muted = new(0.45f, 0.47f, 0.55f);
        [Tooltip("Hàng truyện đã mở.")]
        public Color RowOpen = new(0.93f, 0.95f, 0.99f);
        [Tooltip("Hàng truyện còn khoá.")]
        public Color RowLocked = new(0.80f, 0.84f, 0.90f);
        [Tooltip("Quân địch thường (thẻ trong trận, thông tin màn).")]
        public Color EnemyRed = new(0.55f, 0.12f, 0.15f);
    }

    [Serializable]
    public sealed class BattlePalette
    {
        [Tooltip("Số sát thương bay lên địch.")]
        public Color DamageOnEnemy = Color.white;
        [Tooltip("Số sát thương bay lên đồng minh.")]
        public Color DamageOnAlly = new(1f, 0.55f, 0.45f);
        [Tooltip("Số hồi máu bay lên.")]
        public Color Heal = new(0.55f, 0.95f, 0.55f);
        [Tooltip("Nút AUTO đang bật.")]
        public Color AutoOn = new(0.95f, 0.75f, 0.20f);
        [Tooltip("Ô lượt của địch.")]
        public Color EnemyCell = new(0.70f, 0.22f, 0.25f);
        [Tooltip("Ô lượt đầu pha với màu này...")]
        public Color TurnCellMixTarget = Color.white;
        [Tooltip("...theo hệ số này (0 = giữ màu gốc, 1 = hẳn màu pha).")]
        public float TurnCellMix = 0.6f;
        [Tooltip("Độ đặc của các ô lượt sau ô đầu.")]
        public float TurnCellAlpha = 0.7f;
        [Tooltip("Thủ lĩnh (vẽ bằng ô màu khi chưa có hình).")]
        public Color BossUnit = new(0.40f, 0.06f, 0.10f);
        [Tooltip("Chớp khi trúng đòn, đối với nhân vật có hình.")]
        public Color SpriteFlash = new(1f, 0.45f, 0.45f);
        [Tooltip("Ô nhân vật chưa có hình, theo lớp: Đỡ đòn.")]
        public Color ClassTank = new(0.45f, 0.55f, 0.68f);
        [Tooltip("Lớp Chiến binh.")]
        public Color ClassFighter = new(0.92f, 0.42f, 0.27f);
        [Tooltip("Lớp Hỗ trợ.")]
        public Color ClassSupport = new(0.47f, 0.78f, 0.47f);
        [Tooltip("Lớp Xạ thủ.")]
        public Color ClassMarksman = new(0.95f, 0.80f, 0.25f);
        [Tooltip("Lớp Pháp sư.")]
        public Color ClassMage = new(0.66f, 0.46f, 0.86f);
        [Tooltip("Lớp Sát thủ.")]
        public Color ClassAssassin = new(0.22f, 0.72f, 0.74f);
        [Tooltip("Lớp khác.")]
        public Color ClassOther = new(0.7f, 0.7f, 0.7f);
        [Tooltip("Màu chữ tiền Coin.")]
        public Color CurrencyCoin = new(0.95f, 0.80f, 0.25f);
        [Tooltip("Màu chữ Material.")]
        public Color CurrencyMaterial = new(0.65f, 0.45f, 0.28f);
        [Tooltip("Màu chữ thuốc EXP.")]
        public Color CurrencyExpPotion = new(0.55f, 0.85f, 0.45f);
        [Tooltip("Màu chữ Gem và loại khác.")]
        public Color CurrencyOther = new(0.35f, 0.65f, 0.95f);
                [Tooltip("Thủ lĩnh trong thông tin màn.")]
        public Color StageBoss = new(0.80f, 0.20f, 0.20f);
        [Tooltip("Chip ô đội trống ở Chọn đội.")]
        public Color TeamChipOn = new(0.20f, 0.23f, 0.32f);
    }

    [Serializable]
    public sealed class CharactersPalette
    {
        [Tooltip("Viền thẻ nhân vật đang chọn.")]
        public Color SelectedFrame = new(1f, 0.82f, 0.25f);
        [Tooltip("Thẻ chưa có chân dung.")]
        public Color NoPortrait = new(0.54f, 0.56f, 0.61f);
        [Tooltip("Ô đại diện trống.")]
        public Color AvatarNone = new(0.55f, 0.57f, 0.62f);
    }

    [Serializable]
    public sealed class GachaPalette
    {
        [Tooltip("Độ hiếm R.")]
        public Color RarityR = new(0.62f, 0.62f, 0.66f);
        [Tooltip("Độ hiếm SR.")]
        public Color RaritySR = new(0.35f, 0.62f, 1f);
        [Tooltip("Độ hiếm SSR.")]
        public Color RaritySSR = new(1f, 0.82f, 0.25f);
    }

    [Serializable]
    public sealed class RestaurantPalette
    {
        [Tooltip("Số \"+Coin\" bay lên ở HUD quán (nền sáng nên cam đậm).")]
        public Color HudBonus = new(0.92f, 0.50f, 0.05f, 1f);
        [Tooltip("Sắc nội thất trong quán.")]
        public Color FurnitureTint = new(0.95f, 0.95f, 0.95f);
        [Tooltip("Đặt nội thất: chỗ đặt được.")]
        public Color PlaceValid = new(0.25f, 0.85f, 0.35f, 0.65f);
        [Tooltip("Đặt nội thất: chỗ không đặt được.")]
        public Color PlaceInvalid = new(0.95f, 0.25f, 0.25f, 0.65f);
        [Tooltip("Đặt nội thất: viền khung.")]
        public Color PlaceOutline = new(1f, 0.85f, 0.2f, 0.95f);
        [Tooltip("Hàng chất lượng không áp dụng: chỉ dùng độ mờ (alpha).")]
        public Color QualityDim = new(1f, 1f, 1f, 0.35f);
        [Tooltip("Xếp nhân vật vào quán: thẻ nhân vật đã chọn (thẻ chưa chọn dùng Common.Accent).")]
        public Color CastOn = new(0.20f, 0.60f, 0.35f);
        [Tooltip("Sự kiện chưa mở.")]
        public Color EventLocked = new(0.55f, 0.58f, 0.66f);
        [Tooltip("Chấm cấp ở giới thiệu khách đặc trưng chưa tới.")]
        public Color PipOff = new(0.80f, 0.80f, 0.82f);
        [Tooltip("Hồ sơ khách: truyện đã mở.")]
        public Color GuestStoryOpen = new(0.22f, 0.36f, 0.62f);
        [Tooltip("Hồ sơ khách: truyện còn khoá.")]
        public Color GuestStoryLocked = new(0.26f, 0.28f, 0.36f);
        [Tooltip("Hồ sơ khách: viền khung đang chọn.")]
        public Color GuestFrameOn = new(1f, 0.85f, 0.4f);
        [Tooltip("Hồ sơ khách: viền khung không chọn (trong suốt).")]
        public Color GuestFrameOff = new(0f, 0f, 0f, 0f);
    }

    [Serializable]
    public sealed class HubPalette
    {
        [Tooltip("Tab thanh dưới (không chọn).")]
        public Color NavTab = new(0.20f, 0.23f, 0.31f);
        [Tooltip("Nút Nhận của nhiệm vụ.")]
        public Color MissionClaim = new(0.20f, 0.65f, 0.35f);
        [Tooltip("Nút Đi tới của nhiệm vụ.")]
        public Color MissionGoto = new(0.92f, 0.93f, 0.96f);
        [Tooltip("Nút nhiệm vụ không bấm được.")]
        public Color MissionDisabled = new(0.55f, 0.57f, 0.63f);
        [Tooltip("Chữ nút Đi tới (nền sáng).")]
        public Color MissionGotoText = new(0.2f, 0.22f, 0.3f);
        [Tooltip("Chữ các nút nhiệm vụ còn lại.")]
        public Color MissionButtonText = Color.white;
        [Tooltip("Tab nhiệm vụ không chọn.")]
        public Color MissionTabOff = new(0.30f, 0.33f, 0.42f);
        [Tooltip("Hàng thư đang chọn.")]
        public Color MailRowOn = new(0.36f, 0.42f, 0.60f);
        [Tooltip("Hàng thư không chọn.")]
        public Color MailRowOff = new(0.27f, 0.30f, 0.40f);
        [Tooltip("Tab Truyện đang chọn.")]
        public Color StoryTabOn = new(0.35f, 0.31f, 0.66f);
        [Tooltip("Nút Xem truyện.")]
        public Color StoryWatch = new(0.20f, 0.44f, 0.85f);
        [Tooltip("Nút Xem truyện mới.")]
        public Color StoryWatchNew = new(0.18f, 0.54f, 0.23f);
    }

    [Serializable]
    public sealed class MiniGamesPalette
    {
        [Tooltip("Trí nhớ: ô cặp đã khớp.")]
        public Color MemoryMatched = new(0.55f, 0.80f, 0.55f);
        [Tooltip("Nối chữ: ô thường.")]
        public Color ConnectIdle = new(0.96f, 0.93f, 0.80f);
        [Tooltip("Nối chữ: ô đang chọn.")]
        public Color ConnectSelected = new(1f, 0.80f, 0.25f);
        [Tooltip("Wordle: ô trống.")]
        public Color WordleEmpty = new(0.93f, 0.93f, 0.93f);
        [Tooltip("Wordle: ô đang gõ.")]
        public Color WordleTyping = new(1f, 1f, 1f);
        [Tooltip("Wordle: chữ không có trong từ.")]
        public Color WordleAbsent = new(0.47f, 0.47f, 0.50f);
        [Tooltip("Wordle: chữ có nhưng sai chỗ.")]
        public Color WordlePresent = new(0.85f, 0.64f, 0.23f);
        [Tooltip("Wordle: chữ đúng chỗ.")]
        public Color WordleCorrect = new(0.23f, 0.60f, 0.29f);
        [Tooltip("Wordle: phím bàn phím.")]
        public Color WordleKey = new(0.78f, 0.80f, 0.86f);
        [Tooltip("Wordle: chữ tối trên nền sáng.")]
        public Color WordleDarkText = new(0.13f, 0.13f, 0.20f);
        [Tooltip("Wordle: chữ trắng trên ô đã chấm.")]
        public Color WordleTileLetter = Color.white;
    }

    // DevOverlay chỉ có trong Editor/Development; dựng bằng code là ngoại lệ (user chốt 2026-12-17), màu vào bảng.
    [Serializable]
    public sealed class DevPalette
    {
        [Tooltip("Nền mờ phủ màn.")]
        public Color Dim = new(0f, 0f, 0f, 0.7f);
        [Tooltip("Hộp panel.")]
        public Color Box = new(0.12f, 0.12f, 0.16f, 1f);
        [Tooltip("Hộp xác nhận Reset.")]
        public Color Confirm = new(0.35f, 0.1f, 0.1f, 1f);
        [Tooltip("Dòng hỏi xác nhận (vàng).")]
        public Color Prompt = new(1f, 0.9f, 0.3f);
        [Tooltip("Nút Có.")]
        public Color Yes = new(0.85f, 0.2f, 0.2f);
        [Tooltip("Chữ trắng của panel.")]
        public Color Text = Color.white;
    }
}
