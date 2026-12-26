using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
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
        [SerializeField] private ChessPalette _chess = new();
        [SerializeField] private GachaPalette _gacha = new();
        [SerializeField] private RestaurantPalette _restaurant = new();
        [SerializeField] private HubPalette _hub = new();
        [SerializeField] private MiniGamesPalette _miniGames = new();
        [SerializeField] private InventoryPalette _inventory = new();
        [SerializeField] private CafePalette _cafe = new();
        [SerializeField] private DevPalette _dev = new();

        public BattlePalette Battle => _battle;
        public ChessPalette Chess => _chess;
        public GachaPalette Gacha => _gacha;
        public RestaurantPalette Restaurant => _restaurant;
        public HubPalette Hub => _hub;
        public MiniGamesPalette MiniGames => _miniGames;
        public InventoryPalette Inventory => _inventory;
        public CafePalette Cafe => _cafe;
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

    // Trận cờ dùng chung một bộ hình cho hai phe nên phải tô màu lên hình (spec Trận cờ 6, user duyệt).
    [Serializable]
    public sealed class ChessPalette
    {
        [Tooltip("Trận cờ: màu chữ tên class trong ô thông tin, để phân biệt khi mèo còn dùng chung hình.")]
        public Color KingText = new(0.6f, 0.38f, 0f);
        public Color QueenText = new(0.63f, 0.14f, 0.56f);
        public Color RookText = new(0.12f, 0.37f, 0.75f);
        public Color BishopText = new(0.09f, 0.48f, 0.26f);
        public Color KnightText = new(0.76f, 0.25f, 0.05f);
        public Color PawnText = new(0.35f, 0.39f, 0.44f);

        public Color ClassText(ChessClass chessClass) => chessClass switch
        {
            ChessClass.King => KingText,
            ChessClass.Queen => QueenText,
            ChessClass.Rook => RookText,
            ChessClass.Bishop => BishopText,
            ChessClass.Knight => KnightText,
            _ => PawnText,
        };

        [Tooltip("Trận cờ: màu nhân lên hình mèo của mình (trắng là giữ màu gốc).")]
        public Color PlayerCat = new(1f, 1f, 1f);
        [Tooltip("Trận cờ: tô hồng hình mèo của địch.")]
        public Color EnemyCat = new(1f, 0.68f, 0.76f);
        [Tooltip("Trận cờ: bệ dưới chân quân mình, quân địch, quân đang chọn.")]
        public Color PlayerBase = new(0.184f, 0.435f, 0.816f, 0.667f);
        public Color EnemyBase = new(0.776f, 0.227f, 0.227f, 0.667f);
        public Color SelectedBase = new(1f, 0.882f, 0.29f);
        [Tooltip("Trận cờ: thanh máu của mình và của địch.")]
        public Color PlayerHp = new(0.263f, 0.769f, 0.388f);
        public Color EnemyHp = new(0.941f, 0.518f, 0.235f);
        [Tooltip("Trận cờ: viền ô thông tin khi xem quân mình, quân địch.")]
        public Color PlayerFrame = new(0.788f, 0.541f, 0.227f);
        public Color EnemyFrame = new(0.776f, 0.227f, 0.227f);
        [Tooltip("Đội hình: nền thẻ mèo khi đang chọn, đã có, chưa có; màu nhân lên mèo chưa có.")]
        public Color CardSelected = new(1f, 0.882f, 0.29f);
        public Color CardOwned = new(0.957f, 0.937f, 0.894f);
        public Color CardMissing = new(0.42f, 0.44f, 0.48f);
        public Color CatMissing = new(0.12f, 0.12f, 0.14f, 0.8f);
        [Tooltip("Đội hình: nút lọc class đang chọn và không chọn.")]
        public Color FilterOn = new(0.788f, 0.541f, 0.227f);
        public Color FilterOff = new(0.176f, 0.227f, 0.302f);
        [Tooltip("Trận cờ: băng Lượt của bạn, Lượt của địch.")]
        public Color PlayerBanner = new(0.184f, 0.435f, 0.816f);
        public Color EnemyBanner = new(0.549f, 0.184f, 0.184f);
        // Nút Auto và băng "Tự động đánh".
        public Color AutoOn = new(0.851f, 0.451f, 0.102f);
        public Color AutoOff = new(0.357f, 0.4f, 0.471f);
        [Tooltip("Trận cờ: số lượt, và khi còn ít lượt.")]
        public Color TurnsNormal = new(1f, 1f, 1f);
        public Color TurnsLate = new(1f, 0.478f, 0.416f);
        [Tooltip("Trận cờ: nền ô chiêu dùng được, Ulti, đang chờ.")]
        public Color SkillReady = new(0.957f, 0.937f, 0.894f);
        public Color SkillUltimate = new(1f, 0.965f, 0.847f);
        public Color SkillWait = new(0.788f, 0.788f, 0.788f);
        [Tooltip("Trận cờ: số sát thương bay lên.")]
        public Color Damage = new(1f, 0.45f, 0.4f);
        [Tooltip("Trận cờ: số đòn thường trong cảnh phóng to và chữ Tổng; số của đòn chí mạng trở lên.")]
        public Color LightNumber = new(1f, 0.882f, 0.29f);
        public Color HeavyNumber = new(1f, 0.541f, 0.235f);
        [Tooltip("Trận cờ: vệt máu vừa mất; màu nhuộm mèo lúc trúng đòn; lớp tối bàn cờ khi ra Ulti.")]
        public Color HpTrail = new(1f, 0.953f, 0.69f);
        public Color HurtTint = new(1f, 0.416f, 0.353f);
        public Color UltiDim = new(0.173f, 0.086f, 0.361f, 0.74f);
        [Tooltip("Trận cờ: viền nút Ulti.")]
        public Color UltimateFrame = new(0.851f, 0.635f, 0.102f);
        [Tooltip("Trận cờ: hiệu ứng trên nút chiêu mờ còn bao nhiêu khi chiêu đang chờ.")]
        [Range(0f, 1f)] public float SkillOffAlpha = 0.6f;
        [Tooltip("Thông tin màn: nền và chữ nút Quét khi bấm được, khi chưa.")]
        public Color SweepReady = new(0.851f, 0.451f, 0.102f);
        public Color SweepReadyText = new(1f, 1f, 1f);
        public Color SweepLocked = new(0.725f, 0.725f, 0.725f);
        public Color SweepLockedText = new(0.29f, 0.29f, 0.29f);
        [Header("Mục Cutscene Ulti trong Menu")]
        public Color OptionOn = new(0.851f, 0.451f, 0.102f);
        public Color OptionOnText = new(1f, 1f, 1f);
        public Color OptionOff = new(1f, 1f, 1f);
        public Color OptionOffText = new(0.62f, 0.365f, 0.067f);

        [Tooltip("Trận cờ: icon và màu chữ của từng hiệu ứng, dùng cho nút chiêu, trạng thái và bảng khi giữ.")]
        public List<ChessEffectStyle> Effects = new()
        {
            new ChessEffectStyle { Kind = ChessEffectKind.Damage, Text = new Color(0.753f, 0.204f, 0.173f) },
            new ChessEffectStyle { Kind = ChessEffectKind.Heal, Text = new Color(0.122f, 0.478f, 0.227f) },
            new ChessEffectStyle { Kind = ChessEffectKind.AttackPercent, Text = new Color(0.722f, 0.333f, 0f) },
            new ChessEffectStyle { Kind = ChessEffectKind.TakenPercent, Text = new Color(0.114f, 0.384f, 0.71f) },
            new ChessEffectStyle { Kind = ChessEffectKind.TakenPercent, Harmful = true, Text = new Color(0.478f, 0.208f, 0.71f) },
            new ChessEffectStyle { Kind = ChessEffectKind.CritBonus, Text = new Color(0.702f, 0.149f, 0.118f) },
            new ChessEffectStyle { Kind = ChessEffectKind.Stun, Text = new Color(0.541f, 0.396f, 0f) },
            new ChessEffectStyle { Kind = ChessEffectKind.ReduceCooldown, Text = new Color(0.051f, 0.447f, 0.447f) },
            new ChessEffectStyle { Kind = ChessEffectKind.MoveAs, Text = new Color(0.208f, 0.341f, 0.498f) },
            new ChessEffectStyle { Kind = ChessEffectKind.DoubleMove, Text = new Color(0.208f, 0.341f, 0.498f) },
            new ChessEffectStyle { Kind = ChessEffectKind.ExtraMoveOnKill, Text = new Color(0.208f, 0.341f, 0.498f) },
        };

        // Hiệu ứng lạ (thêm loại mới mà chưa thêm dòng) vẫn có chữ, chỉ thiếu hình.
        public ChessEffectStyle Effect(ChessEffectKind kind, int value) =>
            Effects.Find(e => e.Kind == kind && (kind != ChessEffectKind.TakenPercent || e.Harmful == value > 100)) ?? new ChessEffectStyle { Kind = kind };
    }

    [Serializable]
    public sealed class ChessEffectStyle
    {
        public ChessEffectKind Kind;
        [Tooltip("Chỉ để tách Nguyền (nhận hơn 100% sát thương) khỏi Giảm sát thương nhận")]
        public bool Harmful;
        public Sprite Icon;
        public Color Text = Color.black;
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
        [Tooltip("Nhân vào mọi hình và chữ của nút chưa mở.")]
        public Color LockedTint = new(0.42f, 0.42f, 0.42f, 1f);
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
        [Tooltip("Độ hiếm, dùng chung cho mọi ô vật phẩm: Thường, Hiếm, Huyền thoại.")]
        public Color RarityCommon = new(0.49f, 0.55f, 0.6f, 1f);
        public Color RarityRare = new(0.25f, 0.55f, 1f, 1f);
        public Color RarityLegendary = new(0.94f, 0.63f, 0.13f, 1f);

        public Color RarityOf(BunDauPeo.Rules.ItemRarity rarity) => rarity switch
        {
            BunDauPeo.Rules.ItemRarity.Legendary => RarityLegendary,
            BunDauPeo.Rules.ItemRarity.Rare => RarityRare,
            _ => RarityCommon,
        };
    }

    [Serializable]
    public sealed class CafePalette
    {
        [Tooltip("Bong bóng trên công trình: bình thường và khi kho đầy.")]
        public Color Bubble = new(1f, 1f, 1f, 0.94f);
        public Color BubbleFull = new(1f, 0.84f, 0.24f, 1f);
        [Tooltip("Điều kiện nâng: đủ và thiếu.")]
        public Color NeedMet = new(0.16f, 0.52f, 0.2f, 1f);
        public Color NeedMissing = new(0.79f, 0.16f, 0.16f, 1f);
        [Tooltip("Ô đang chọn trong Bếp: viền chỗ nấu và món.")]
        public Color Selected = new(0.85f, 0.45f, 0.1f, 1f);
        public Color Unselected = new(0.85f, 0.8f, 0.72f, 1f);
        [Tooltip("Số \"+Coin\" và \"+nguyên liệu\" bay lên.")]
        public Color Gain = new(1f, 0.88f, 0.29f, 1f);
        [Tooltip("Chế độ Xây: dấu chân của món đang cầm khi đặt được và không đặt được.")]
        public Color PlaceValid = new(0.22f, 0.82f, 0.42f, 0.6f);
        public Color PlaceInvalid = new(0.88f, 0.22f, 0.22f, 0.65f);
        [Tooltip("Dòng cá được giá, và nền chân dung của nhiệm vụ ẩn.")]
        public Color HotRow = new(1f, 0.945f, 0.81f, 1f);
        public Color PlainRow = new(1f, 1f, 1f, 1f);
        [Tooltip("Popup mèo khách: viền và nền chân dung thường, viền và dấu ! của nhiệm vụ ẩn.")]
        public Color QuestFrame = new(0.996f, 0.969f, 0.914f, 1f);
        public Color QuestPortrait = new(0.984f, 0.89f, 0.918f, 1f);
        public Color HiddenQuest = new(0.94f, 0.63f, 0.125f, 1f);
        [Tooltip("Nút trên màn truyện.")]
        public Color StoryButton = new(0.2f, 0.16f, 0.14f, 0.8f);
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
