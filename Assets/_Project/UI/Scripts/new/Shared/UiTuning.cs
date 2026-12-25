using System;
using DG.Tweening;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Thời gian, độ mạnh, easing của hiệu ứng UI và số bố cục (D-022 bước 3+4, spec 4.1/4.4). Chỉnh trong asset
    // Resources/UiTuning; số mặc định ở đây = số user duyệt, để thiếu asset vẫn chạy như cũ.
    [CreateAssetMenu(menuName = "BunDauPeo/UI Tuning", fileName = "UiTuning")]
    public sealed class UiTuning : ScriptableObject
    {
        public const string ResourcePath = "new/UiTuning";

        [SerializeField] private BattleTuning _battle = new();
        [SerializeField] private ChessTuning _chess = new();
        [SerializeField] private ChessFeelTuning _chessFeel = new();
        [SerializeField] private ShakeTuning _shake = new();
        [SerializeField] private GachaTuning _gacha = new();
        [SerializeField] private RestaurantTuning _restaurant = new();
        [SerializeField] private StageMapTuning _stageMap = new();
        [SerializeField] private TitleTuning _title = new();
        [SerializeField] private WaitTuning _wait = new();
        [SerializeField] private ToastTuning _toast = new();
        [SerializeField] private LayoutTuning _layout = new();

        public BattleTuning Battle => _battle;
        public ChessTuning Chess => _chess;
        public ChessFeelTuning ChessFeel => _chessFeel;
        public ShakeTuning Shake => _shake;
        public GachaTuning Gacha => _gacha;
        public RestaurantTuning Restaurant => _restaurant;
        public StageMapTuning StageMap => _stageMap;
        public TitleTuning Title => _title;
        public WaitTuning Wait => _wait;
        public ToastTuning Toast => _toast;
        public LayoutTuning Layout => _layout;

        private static UiTuning _current;

        public static UiTuning Current
        {
            get
            {
                if (_current != null) return _current;
                _current = Resources.Load<UiTuning>(ResourcePath);
                if (_current != null) return _current;
                Debug.LogError($"Missing Resources/{ResourcePath} (UiTuning); using defaults.");
                return _current = CreateInstance<UiTuning>();
            }
        }

        // Tắt domain reload thì biến tĩnh sống qua lần Play trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => _current = null;
    }

    [Serializable]
    public sealed class BattleTuning
    {
        [Tooltip("Người ra đòn nhích tới bao nhiêu px (đi rồi về trong một đòn).")]
        public float StrikeDistance = 60f;
        [Tooltip("Thời gian một đòn ở tốc độ x1 (giây). Đây là nhịp trận: đòn chạm ở nửa thời gian.")]
        [Min(0.01f)]
        public float ActionSeconds = 0.6f;
        [Tooltip("Thời gian một đòn ở tốc độ x2 (giây).")]
        [Min(0.01f)]
        public float FastActionSeconds = 0.3f;
        [Tooltip("Easing mỗi lượt đi/về của cú nhích. OutSine = đường sin cũ.")]
        public Ease StrikeEase = Ease.OutSine;
        [Tooltip("Số bay lên bao nhiêu px trong cả đời.")]
        public float FloatRise = 90f;
        [Tooltip("Đời của số bay = thời gian một đòn × hệ số này.")]
        [Min(0.01f)]
        public float FloatLifeFactor = 1.5f;
        [Tooltip("Easing mờ dần của số bay. InQuad = 1 − t² như cũ.")]
        public Ease FloatFadeEase = Ease.InQuad;
        [Tooltip("Băng \"Đợt n\" hiện bao lâu (giây, theo đồng hồ trận).")]
        public float WaveBannerSeconds = 1f;
        [Tooltip("Thanh máu chạy bao nhiêu thanh mỗi giây.")]
        [Min(0.01f)]
        public float HpFillPerSecond = 2.5f;
        [Tooltip("Chớp màu khi trúng đòn nhạt dần trong bao lâu (giây).")]
        [Min(0.01f)]
        public float HitFlashSeconds = 0.25f;
        [Tooltip("Mờ dần khi chết trong bao lâu (giây).")]
        [Min(0.01f)]
        public float DeathFadeSeconds = 0.4f;
    }

    // Trận cờ. Mọi thời gian là giây ở tốc độ x1.
    [Serializable]
    public sealed class ChessTuning
    {
        [Tooltip("Địch nghĩ bao lâu trước khi đi.")]
        public float EnemyDelay = 0.4f;
        [Tooltip("Đi từ ô này sang ô khác.")]
        public float MoveSeconds = 0.3f;
        [Tooltip("Một đòn đánh, hồi máu hoặc choáng.")]
        public float StrikeSeconds = 0.45f;
        [Tooltip("Ngã và mờ dần khi bị hạ.")]
        public float DeathSeconds = 0.5f;
        [Tooltip("Thông báo ngắn: qua lượt, phong cấp, nhập thành, sắp hết lượt.")]
        public float NoticeSeconds = 1f;
        [Tooltip("Giữ một ô bao lâu thì tính là xem.")]
        public float HoldSeconds = 0.5f;
        [Tooltip("Số sát thương bay lên bao nhiêu px.")]
        public float FloatRise = 70f;
        [Tooltip("Số sát thương hiện bao lâu.")]
        [Min(0.01f)]
        public float FloatSeconds = 0.8f;
        [Tooltip("Tốc độ của nút x2.")]
        public float FastSpeed = 2f;
        [Tooltip("Chữ trên dải Ulti trượt vào trong bao lâu.")]
        public float UltimateSlideSeconds = 0.2f;
        [Tooltip("Ghi tên class dưới chân quân, ở trận và bàn Đội hình. Tắt khi mỗi mèo đã có hình riêng.")]
        public bool ShowClassText = true;
    }

    // Một bậc lực của đòn đánh (spec game feel 3.1).
    [Serializable]
    public sealed class HitStyle
    {
        [Tooltip("Khựng lại lúc chạm bao lâu (giây).")]
        public float Stop;
        [Tooltip("Rung ngang bao nhiêu px.")]
        public float ShakePx;
        [Tooltip("Rung trong bao lâu (giây).")]
        public float ShakeSeconds;
        [Tooltip("Con trúng đòn bật lùi (hoặc bay) bao nhiêu px.")]
        public float KnockPx;
        [Tooltip("Hiệu ứng trúng đòn phóng to bao nhiêu lần.")]
        public float FxScale;
        [Tooltip("Cỡ chữ của số sát thương trong cảnh phóng to.")]
        public int NumberSize;

        public HitStyle(float stop, float shakePx, float shakeSeconds, float knockPx, float fxScale, int numberSize)
        {
            Stop = stop;
            ShakePx = shakePx;
            ShakeSeconds = shakeSeconds;
            KnockPx = knockPx;
            FxScale = fxScale;
            NumberSize = numberSize;
        }
    }

    // Lực của đòn trong Trận cờ (spec 2026-12-25 game feel). Giây ở Pace 1, tốc độ x1. Nhịp riêng từng mèo ở CharacterDefinition, từng chiêu ở ChessSkillDefinition.
    [Serializable]
    public sealed class ChessFeelTuning
    {
        [Tooltip("Nhân vào MỌI thời gian của trận, kể cả lúc địch nghĩ. 0,8 là ngắn đi 20%, 1,2 là dài thêm 20%.")]
        [Min(0.01f)]
        public float Pace = 1f;
        [Header("Bốn bậc lực")]
        [Tooltip("Đòn thường.")]
        public HitStyle Normal = new(0.07f, 5f, 0.15f, 44f, 1.5f, 76);
        [Tooltip("Chí mạng.")]
        public HitStyle Crit = new(0.11f, 14f, 0.22f, 78f, 1.83f, 100);
        [Tooltip("Hạ gục.")]
        public HitStyle Kill = new(0.14f, 20f, 0.28f, 170f, 2.16f, 100);
        [Tooltip("Hạ Vua.")]
        public HitStyle King = new(0.20f, 28f, 0.40f, 150f, 2.49f, 104);
        [Header("Cảnh phóng to")]
        [Tooltip("Lớn dần từ bàn cờ trong bao lâu (giây).")]
        public float ZoomSeconds = 0.22f;
        [Tooltip("Người đánh bắt đầu lấy đà lúc nào (giây).")]
        public float WindUpAt = 0.14f;
        [Tooltip("Lấy đà lùi bao nhiêu px.")]
        public float WindUpPx = 46f;
        [Tooltip("Lao tới bao nhiêu px.")]
        public float ReachPx = 390f;
        [Tooltip("Độ nhún (tỉ lệ), dùng cả trên bàn cờ.")]
        public float Squash = 0.10f;
        [Tooltip("Đòn đầu hết khựng bao lâu thì bên kia lấy đà đánh trả (giây).")]
        public float CounterGap = 0.13f;
        [Tooltip("Lấy đà của đòn đánh trả = lấy đà của mèo đó × số này.")]
        public float CounterWindUp = 0.7f;
        [Tooltip("Đòn cuối hết khựng thì giữ cảnh bao lâu (giây).")]
        public float HoldSeconds = 0.5f;
        [Tooltip("Như trên, khi hạ gục.")]
        public float KillSeconds = 0.55f;
        [Tooltip("Như trên, khi hạ Vua.")]
        public float KingSeconds = 0.85f;
        [Tooltip("Bị hạ thì bay trong bao lâu (giây).")]
        public float FlySeconds = 0.30f;
        [Tooltip("Vua bị hạ thì bay trong bao lâu (giây).")]
        public float KingFlySeconds = 0.46f;
        [Tooltip("Bị hạ thì bay cao bao nhiêu px.")]
        public float FlyHeight = 90f;
        [Tooltip("Vua bị hạ thì bay cao bao nhiêu px.")]
        public float KingFlyHeight = 150f;
        [Tooltip("Hạ Vua: máy quay đẩy gần bao nhiêu lần.")]
        public float CameraPush = 1.08f;
        [Header("Số và máu")]
        [Tooltip("Mỗi chữ số bật từ bao nhiêu lần về 1.")]
        public float NumberPop = 1.7f;
        [Tooltip("Hai chữ số bật cách nhau (giây).")]
        public float DigitGap = 0.03f;
        [Tooltip("Một chữ số bật trong bao lâu (giây).")]
        public float DigitSeconds = 0.13f;
        [Tooltip("Số của đòn nặng trắng bao lâu rồi mới ra màu (giây).")]
        public float NumberWhite = 0.08f;
        [Tooltip("Vệt máu vừa mất rút trong bao lâu (giây).")]
        public float TrailSeconds = 0.24f;
        [Header("Trên bàn cờ")]
        [Tooltip("Đi quân nhấc cao bao nhiêu px.")]
        public float HopPx = 26f;
        [Tooltip("Đáp xuống nhún trong bao lâu (giây).")]
        public float LandSeconds = 0.13f;
        [Tooltip("Đứng yên: số khung hình mỗi giây.")]
        [Min(0.1f)]
        public float IdleFps = 2.5f;
        [Tooltip("Chọn quân: nhún rồi nảy trong bao lâu (giây).")]
        public float SelectSeconds = 0.28f;
        [Header("Chiêu và Ulti")]
        [Tooltip("Một chiêu trúng nhiều quân: các đòn cách nhau (giây).")]
        public float MultiHitGap = 0.10f;
        [Tooltip("Chữ \"Tổng\" hiện bao lâu (giây).")]
        public float TotalSeconds = 0.8f;
        [Tooltip("Độ đậm của chớp khi hạ Vua (0–1).")]
        public float KingFlash = 0.45f;
        [Tooltip("Độ đậm của chớp khi Ulti nổ (0–1).")]
        public float UltiFlash = 0.40f;
    }

    [Serializable]
    public sealed class ShakePreset
    {
        [Tooltip("Biên độ rung ngang (px).")]
        public float Amplitude;
        [Tooltip("Thời gian rung (giây).")]
        [Min(0.01f)]
        public float Seconds;

        public ShakePreset(float amplitude, float seconds)
        {
            Amplitude = amplitude;
            Seconds = seconds;
        }
    }

    [Serializable]
    public sealed class ShakeTuning
    {
        [Tooltip("Rung mặc định.")]
        public ShakePreset Default = new(10f, 0.2f);
        [Tooltip("Nút bị chặn bấm.")]
        public ShakePreset Deny = new(8f, 0.2f);
        [Tooltip("Boss ra chiêu.")]
        public ShakePreset BossSkill = new(14f, 0.3f);
        [Tooltip("Thua trận.")]
        public ShakePreset Lose = new(12f, 0.3f);
        [Tooltip("Số nửa nhịp rung mỗi giây (vibrato của DOTween). 22 ≈ 11 lần qua lại mỗi giây như rung cũ.")]
        [Min(1)]
        public int Vibrato = 22;
    }

    [Serializable]
    public sealed class GachaTuning
    {
        [Tooltip("Lóe sáng khi lộ thẻ: cả lên và xuống (giây).")]
        [Min(0.01f)]
        public float FlashSeconds = 1f;
        [Tooltip("Độ đậm cao nhất của lóe (0–1).")]
        public float FlashPeak = 0.85f;
        [Tooltip("Easing mỗi lượt lên/xuống của lóe. OutSine = đường sin cũ.")]
        public Ease FlashEase = Ease.OutSine;
        [Tooltip("Thẻ phóng về cỡ thật trong bao lâu (giây).")]
        [Min(0.01f)]
        public float PopSeconds = 0.35f;
        [Tooltip("Thẻ bắt đầu ở cỡ này.")]
        public float PopFromScale = 0.88f;
        [Tooltip("Easing phóng thẻ. OutQuad = 1 − (1−p)² như cũ.")]
        public Ease PopEase = Ease.OutQuad;
        [Tooltip("Lộ thẻ xong bao lâu mới nhận chạm để sang thẻ kế (giây).")]
        public float TapDelaySeconds = 0.7f;
        [Tooltip("Bảng tổng: icon hiện lần lượt cách nhau (giây).")]
        public float IconInterval = 0.08f;
    }

    [Serializable]
    public sealed class RestaurantTuning
    {
        [Tooltip("Số \"+Coin\" bay trong bao lâu (giây).")]
        [Min(0.01f)]
        public float CoinFloatSeconds = 1f;
        [Tooltip("Số \"+Coin\" bay lên bao nhiêu px.")]
        public float CoinFloatRise = 90f;
        [Tooltip("Món nội thất trượt về chỗ trong bao lâu (giây).")]
        [Min(0.01f)]
        public float FurnitureSlideSeconds = 0.15f;
        [Tooltip("Easing trượt món nội thất.")]
        public Ease FurnitureSlideEase = Ease.InOutSine;
        [Tooltip("Người/mèo đi một ô hết bao lâu (giây).")]
        [Min(0.01f)]
        public float WalkSeconds = 1.5f;
        [Tooltip("Dáng đi: số bước mỗi giây.")]
        [Min(0.01f)]
        public float StepsPerSecond = 2f;
        [Tooltip("Dáng đi: nhún lên bao nhiêu px mỗi bước.")]
        public float LiftPx = 6f;
        [Tooltip("Dáng đi: nghiêng tối đa (độ).")]
        public float SwayDegrees = 6f;
        [Tooltip("Dáng đi: co giãn khi chạm đất (tỉ lệ).")]
        public float SquashAmount = 0.07f;
        [Tooltip("Đứng yên: thở phồng bao nhiêu (tỉ lệ).")]
        public float BreatheAmount = 0.03f;
        [Tooltip("Đứng yên: số lần thở mỗi giây.")]
        [Min(0.01f)]
        public float BreathePerSecond = 0.35f;
        [Tooltip("Nhấp nhô: lên bao nhiêu px.")]
        public float BounceLiftPx = 3f;
        [Tooltip("Nhấp nhô: số lần mỗi giây.")]
        [Min(0.01f)]
        public float BouncePerSecond = 1.6f;
    }

    [Serializable]
    public sealed class StageMapTuning
    {
        [Tooltip("Dấu màn kế nhấp nháy: độ mờ thấp nhất (0–1).")]
        public float MarkerMinAlpha = 0.35f;
        [Tooltip("Dấu màn kế nhấp nháy: thời gian mỗi chiều (giây).")]
        [Min(0.01f)]
        public float MarkerHalfPeriod = 0.6667f;
        [Tooltip("Chữ gợi ý hiện bao lâu (giây).")]
        public float HintSeconds = 2f;
    }

    [Serializable]
    public sealed class TitleTuning
    {
        [Tooltip("Chữ \"Chạm để vào\" nhấp nháy: độ mờ thấp nhất (0–1).")]
        public float PulseMinAlpha = 0.35f;
        [Tooltip("Thời gian mỗi chiều nhấp nháy (giây).")]
        [Min(0.01f)]
        public float PulseHalfPeriod = 0.8f;
        [Tooltip("Easing nhấp nháy. InSine = |cos| như cũ.")]
        public Ease PulseEase = Ease.InSine;
    }

    [Serializable]
    public sealed class WaitTuning
    {
        [Tooltip("Chờ bao lâu mới hiện ô xoay (giây).")]
        public float ShowAfterSeconds = 0.5f;
        [Tooltip("Ô xoay quay bao nhiêu độ mỗi giây.")]
        [Min(0.01f)]
        public float SpinDegreesPerSecond = 360f;
    }

    [Serializable]
    public sealed class ToastTuning
    {
        [Tooltip("Thông báo \"Sắp có\" hiện bao lâu (giây).")]
        public float ComingSoonSeconds = 2f;
        [Tooltip("Thông báo ở trang Thư hiện bao lâu (giây).")]
        public float MailSeconds = 2.5f;
        [Tooltip("Chữ \"Đã chép\" hiện bao lâu (giây).")]
        public float CopiedSeconds = 2f;
    }

    [Serializable]
    public sealed class LayoutTuning
    {
        [Tooltip("Bản đồ: cỡ một nút màn (px).")]
        public float StageNodeSize = 120f;
        [Tooltip("Bản đồ: độ dày đường nối (px).")]
        public float StageLinkThickness = 14f;
        [Tooltip("Đặt đồ: thanh nút nổi có đỉnh cao hơn vạch này (đơn vị canvas từ mép trên) thì lật xuống dưới món. Phải khớp đáy HUD trên trong scene.")]
        public float PlaceHudTopLimit = 176f;
        [Tooltip("Đặt đồ: khi lật xuống mà đáy thanh nút nổi thấp hơn vạch này (đơn vị canvas từ mép dưới) thì ở lại trên. Phải khớp đỉnh hàng nút Build trong scene.")]
        public float PlaceBuildRowLimit = 230f;
        [Tooltip("Hồ sơ: khoảng cách giữa hai ô avatar (px).")]
        public float ProfilePitch = 130f;
        [Tooltip("Hồ sơ: cỡ một ô avatar (px).")]
        public float ProfileCellSize = 120f;
        [Tooltip("Hồ sơ: lề trong khung avatar (px).")]
        public float ProfilePad = 8f;
        [Tooltip("Chiều cao thanh điều hướng dưới (px). Builder đọc khi dựng scene; scene đã dựng không tự đổi.")]
        public float NavBarHeight = 120f;
        [Tooltip("Thanh tài nguyên: rộng một ô (px).")]
        public float ResourceSlotWidth = 175f;
        [Tooltip("Thanh tài nguyên: cao (px).")]
        public float ResourceBarHeight = 76f;
        [Tooltip("Thanh tài nguyên: lề (px).")]
        public float ResourceMargin = 20f;
        [Tooltip("Thanh tài nguyên ở Lobby: cách mép trái (px).")]
        public float ResourceLobbyLeft = 460f;
    }
}
