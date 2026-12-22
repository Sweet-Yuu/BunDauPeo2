using BunDauPeo.Restaurant;

namespace BunDauPeo.UI
{
    // Chữ hiển thị của khách quen (spec redesign 8): tên mức, dòng điểm, dòng thưởng. Tách khỏi view để test.
    public static class IconicText
    {
        // Luật một dòng của trò (mockup 4), kèm số lượt/giây theo mức thân thiết (spec 6.3).
        public static string Rule(IconicConfig config, string miniGameId, int level) => miniGameId switch
        {
            "connect" => UiText.Format("iconic.rule_connect", config.ConnectTimeSeconds + config.ConnectTimePerLevel * level),
            "wordle" => UiText.Format("iconic.rule_wordle", config.WordleGuesses, config.WordleTimeSeconds + config.WordleTimePerLevel * level),
            _ => UiText.Format("iconic.rule_memory", config.MemoryBaseTurns + config.MemoryTurnsPerLevel * level),
        };

        // Tên đoạn cốt truyện (rỗng nếu thiếu dữ liệu).
        public static string StoryTitle(IconicCustomerDefinition customer, int index)
        {
            var script = customer.Story(index);
            return script == null ? "" : script.Title;
        }

        // "Cô Mai · Đoạn 2: Mùi mắm tôm" (popup mở khoá).
        public static string StoryLine(IconicCustomerDefinition customer, int index) =>
            UiText.Format("story.unlock_line", customer.DisplayName, index + 1, StoryTitle(customer, index));

        // Dòng Alerts của đoạn mới chưa xem; null nếu không có.
        public static string StoryNewAlert(RestaurantService service)
        {
            var first = service?.Affinity?.FirstUnseen();
            var customer = first == null ? null : service.Config.Iconic?.Find(first.Value.CustomerId);
            return customer == null ? null : UiText.Format("notify.story_new", customer.DisplayName, first.Value.Index + 1, StoryTitle(customer, first.Value.Index));
        }

        public static string LevelName(int level) => UiText.Get($"iconic.level_{level}");

        public static string LevelLine(int level) => UiText.Format("iconic.level_line", LevelName(level));

        // "54/80 điểm" tới mức kế, hoặc "280 điểm · Tối đa" ở mức cao nhất.
        public static string PointsLine(AffinityService affinity, string id)
        {
            var level = affinity.Level(id);
            var points = affinity.Points(id);
            return level >= affinity.MaxLevel
                ? UiText.Format("iconic.points_max", points)
                : UiText.Format("iconic.points_line", points, affinity.Threshold(level + 1));
        }

        // Phần thanh tới mức kế (0..1); mức cao nhất = 1.
        public static float Progress(AffinityService affinity, string id)
        {
            var level = affinity.Level(id);
            if (level >= affinity.MaxLevel) return 1f;
            var from = affinity.Threshold(level);
            var span = affinity.Threshold(level + 1) - from;
            return span <= 0 ? 1f : System.Math.Clamp((affinity.Points(id) - from) / (float)span, 0f, 1f);
        }

        public static string RewardLine(IconicCustomerDefinition customer, AffinityService affinity)
        {
            var multiplier = affinity.RewardMultiplier(customer.Id);
            var coin = (long)System.Math.Round(customer.RewardCoin * multiplier, System.MidpointRounding.AwayFromZero);
            var potion = (int)System.Math.Floor(customer.RewardPotion * multiplier + 1e-9);
            return UiText.Format("iconic.reward_line", coin, potion);
        }

        // Giây còn lại dạng m:ss cho vòng đếm.
        public static string Clock(float seconds)
        {
            var total = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.CeilToInt(seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
