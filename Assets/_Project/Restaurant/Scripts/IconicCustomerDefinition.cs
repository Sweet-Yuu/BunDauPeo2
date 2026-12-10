using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Khách quen có cốt truyện (spec redesign 6.2): tên, mini game riêng, 4 đoạn truyện (mở theo mức thân thiết), thưởng và quà lên mức.
    // Câu chữ cốt truyện là nháp 🎨 (Phụ lục A), chờ user duyệt; sửa trong các asset StoryScript.
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Iconic Customer")]
    public class IconicCustomerDefinition : ScriptableObject
    {
        public const int StoryCount = 4;
        // Mức mở đoạn 4 (và quà nội thất).
        public const int GiftLevel = StoryCount;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName = "Khách quen";
        [SerializeField] private string _displayNameEn;
        // "memory" (Lật hình), sau này "connect", "wordle" (Phiên 5).
        [SerializeField] private string _miniGameId = "memory";
        [SerializeField] private Sprite _sprite;
        // 4 đoạn cốt truyện (mở theo mức thân thiết), mỗi đoạn là một kịch bản visual novel (StoryScript).
        [SerializeField] private StoryScript[] _stories = new StoryScript[StoryCount];
        // Thưởng mỗi ván thắng (trước hệ số mức thân thiết) và tiền món khi ăn xong.
        [SerializeField] private long _rewardCoin = 100;
        [SerializeField] private int _rewardPotion = 1;
        [SerializeField] private long _payCoin = 60;
        // Id món nội thất tặng khi lên mức 4 (FurnitureDefinition.StoryGift); trống = không tặng.
        [SerializeField] private string _giftFurnitureId;
        // Quà một lần khi lên mức 1..4 (chỉ số 0 = mức 1); mức 4 còn nội thất trang trí độc quyền (chưa có, Phiên 5). Không dùng Gem.
        [SerializeField] private CurrencyAmount[] _levelGifts =
        {
            new(CurrencyType.Coin, 100), new(CurrencyType.Material, 5), new(CurrencyType.ExpPotion, 3), default,
        };

        public string Id => _id;
        public string DisplayName => GameLanguage.Pick(_displayName, _displayNameEn);
        public string MiniGameId => _miniGameId;
        public Sprite Sprite => _sprite;
        public long RewardCoin => _rewardCoin;
        public int RewardPotion => _rewardPotion;
        public long PayCoin => _payCoin;
        public string GiftFurnitureId => _giftFurnitureId;

        // Đoạn truyện 0..3; null khi thiếu.
        public StoryScript Story(int index) => _stories != null && index >= 0 && index < _stories.Length ? _stories[index] : null;

        // Quà khi lên mức `level` (1..4); không có quà thì Amount = 0.
        public CurrencyAmount LevelGift(int level) =>
            level >= 1 && level <= _levelGifts.Length ? _levelGifts[level - 1] : default;
    }
}
