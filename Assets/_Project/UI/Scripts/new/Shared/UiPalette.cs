using System;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Bảng màu UI còn lại (D-022 bước 3+4, spec 4.3): chỉ màu chữ, độ mờ hàng và panel DEV.
    // Hình ảnh UI tự có màu gốc (user chốt 2026-12-20) nên không còn màu để tô lên Image/SpriteRenderer.
    // Chỉnh trong asset Resources/UiPalette; màu mặc định ở đây = màu cũ của code, để thiếu asset vẫn ra như cũ.
    [CreateAssetMenu(menuName = "BunDauPeo/UI Palette", fileName = "UiPalette")]
    public sealed class UiPalette : ScriptableObject
    {
        public const string ResourcePath = "new/UiPalette";

        [SerializeField] private BattlePalette _battle = new();
        [SerializeField] private GachaPalette _gacha = new();
        [SerializeField] private RestaurantPalette _restaurant = new();
        [SerializeField] private HubPalette _hub = new();
        [SerializeField] private MiniGamesPalette _miniGames = new();
        [SerializeField] private InventoryPalette _inventory = new();
        [SerializeField] private DevPalette _dev = new();

        public BattlePalette Battle => _battle;
        public GachaPalette Gacha => _gacha;
        public RestaurantPalette Restaurant => _restaurant;
        public HubPalette Hub => _hub;
        public MiniGamesPalette MiniGames => _miniGames;
        public InventoryPalette Inventory => _inventory;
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
    public sealed class BattlePalette
    {
        [Tooltip("Số sát thương bay lên địch.")]
        public Color DamageOnEnemy = Color.white;
        [Tooltip("Số sát thương bay lên đồng minh.")]
        public Color DamageOnAlly = new(1f, 0.55f, 0.45f);
        [Tooltip("Số hồi máu bay lên.")]
        public Color Heal = new(0.55f, 0.95f, 0.55f);
        [Tooltip("Màu chữ tiền Coin.")]
        public Color CurrencyCoin = new(0.95f, 0.80f, 0.25f);
        [Tooltip("Màu chữ Gem và loại khác.")]
        public Color CurrencyOther = new(0.35f, 0.65f, 0.95f);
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
        [Tooltip("Hàng chất lượng không áp dụng: chỉ dùng độ mờ (alpha).")]
        public Color QualityDim = new(1f, 1f, 1f, 0.35f);
    }

    [Serializable]
    public sealed class HubPalette
    {
        [Tooltip("Chữ nút Đi tới (nền sáng).")]
        public Color MissionGotoText = new(0.2f, 0.22f, 0.3f);
        [Tooltip("Chữ các nút nhiệm vụ còn lại.")]
        public Color MissionButtonText = Color.white;
    }

    [Serializable]
    public sealed class InventoryPalette
    {
        [Tooltip("Kho đồ: tab đang chọn (nền cam); tab khác chữ cam trên nền trắng.")]
        public Color TabOn = new(0.79f, 0.54f, 0.23f, 1f);
        public Color TabOff = Color.white;
        [Tooltip("Kho đồ: chữ tab đang chọn (trắng trên nền cam).")]
        public Color TabLabelOn = Color.white;
        [Tooltip("Kho đồ: số đếm ở đáy bình thường, và đỏ khi đầy.")]
        public Color CapNormal = new(0.2f, 0.2f, 0.2f, 1f);
        public Color CapFull = new(0.85f, 0.2f, 0.2f, 1f);
        [Tooltip("Kho đồ: icon của Id lạ (xám) và nhãn thẻ nguyên liệu / mảnh-vé.")]
        public Color UnknownIcon = new(0.55f, 0.55f, 0.55f, 1f);
        [Tooltip("Kho đồ: icon của Item đã biết (không nhuộm).")]
        public Color KnownIcon = Color.white;
        public Color IngredientTag = new(0.40f, 0.65f, 0.35f, 1f);
        public Color KeyTag = new(0.35f, 0.55f, 0.75f, 1f);
    }

    [Serializable]
    public sealed class MiniGamesPalette
    {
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
        [Tooltip("Nút hành động trong panel DEV.")]
        public Color Accent = new(0.3921569f, 0.5843138f, 0.9294118f);
    }
}
