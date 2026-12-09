using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Khách quen có cốt truyện (spec redesign 6.2): tên, mini game riêng, 4 đoạn truyện (mở theo mức thân thiết), thưởng và quà lên mức.
    // Câu chữ cốt truyện là nháp 🎨 (Phụ lục A), chờ user duyệt.
    [CreateAssetMenu(menuName = "BunDauPeo/Restaurant/Iconic Customer")]
    public class IconicCustomerDefinition : ScriptableObject
    {
        public const int StoryCount = 4;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName = "Khách quen";
        [SerializeField] private string _displayNameEn;
        // "memory" (Lật hình), sau này "connect", "wordle" (Phiên 5).
        [SerializeField] private string _miniGameId = "memory";
        [SerializeField] private Sprite _sprite;
        [TextArea] [SerializeField] private string[] _storyVi = new string[StoryCount];
        [TextArea] [SerializeField] private string[] _storyEn = new string[StoryCount];
        // Thưởng mỗi ván thắng (trước hệ số mức thân thiết) và tiền món khi ăn xong.
        [SerializeField] private long _rewardCoin = 100;
        [SerializeField] private int _rewardPotion = 1;
        [SerializeField] private long _payCoin = 60;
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

        // Đoạn truyện 0..3; thiếu dữ liệu thì chuỗi rỗng.
        public string Story(int index)
        {
            var vi = index >= 0 && index < _storyVi.Length ? _storyVi[index] : "";
            var en = index >= 0 && index < _storyEn.Length ? _storyEn[index] : "";
            return GameLanguage.Pick(vi, en);
        }

        // Quà khi lên mức `level` (1..4); không có quà thì Amount = 0.
        public CurrencyAmount LevelGift(int level) =>
            level >= 1 && level <= _levelGifts.Length ? _levelGifts[level - 1] : default;
    }
}
