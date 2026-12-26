using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Restaurant
{
    // Mèo khách tới quán (spec Quán 3.5): đủ cấp và đã mở game 3 phút thì tới, ở lại tới khi tắt game. Chưa từng giúp khách nào thì con đầu tới ngay.
    // Sống theo phiên chơi chứ không theo màn: đổi tab hay đánh xong một trận thì khách vẫn ngồi đó.
    public sealed class GuestVisits
    {
        private readonly CafeService _cafe;
        private readonly CafeConfig _config;
        private readonly Func<int> _playerLevel;
        private readonly Func<double> _secondsOpen;
        private readonly HashSet<string> _here = new();

        // secondsOpen: số giây từ lúc mở game.
        public GuestVisits(CafeService cafe, CafeConfig config, Func<int> playerLevel, Func<double> secondsOpen)
        {
            _cafe = cafe ?? throw new ArgumentNullException(nameof(cafe));
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _playerLevel = playerLevel ?? throw new ArgumentNullException(nameof(playerLevel));
            _secondsOpen = secondsOpen ?? throw new ArgumentNullException(nameof(secondsOpen));
        }

        public IReadOnlyList<GuestDefinition> Guests => _config.Guests;

        public bool IsHere(GuestDefinition guest)
        {
            var level = _playerLevel();
            // Đổi tài khoản hoặc Reset lúc game đang mở: cấp tụt thì khách cũng đi.
            if (level < guest.PlayerLevel)
            {
                _here.Remove(guest.Id);
                return false;
            }

            if (_here.Contains(guest.Id)) return true;
            if (_cafe.State.Guests.Count > 0 && _secondsOpen() < _config.GuestArrivalSeconds) return false;
            _here.Add(guest.Id);
            return true;
        }

        public GuestProgress Progress(GuestDefinition guest) => _cafe.State.Guests.Find(g => g.GuestId == guest.Id);

        // Số thứ tự nhiệm vụ đang làm; Quests.Count = nhiệm vụ ẩn đã đủ điều kiện; -1 = không còn gì để giao.
        public int QuestIndex(GuestDefinition guest)
        {
            var done = Progress(guest)?.QuestsDone ?? 0;
            if (done < guest.Quests.Count) return done;
            return _cafe.HiddenReady(guest.Id) ? guest.Quests.Count : -1;
        }

        public bool HiddenReady(GuestDefinition guest) => QuestIndex(guest) == guest.Quests.Count;

        // Dấu "!" trên đầu và dòng trong 🔔.
        public bool HasMark(GuestDefinition guest) => IsHere(guest) && QuestIndex(guest) >= 0;

        // Mẩu truyện đã mở, theo thứ tự; tính từ tiến trình ở server nên tắt game giữa lúc đang xem không mất.
        public List<StoryScript> Stories(GuestDefinition guest)
        {
            var progress = Progress(guest);
            var stories = new List<StoryScript>();
            for (var i = 0; i < (progress?.QuestsDone ?? 0) && i < guest.Stories.Count; i++)
                if (guest.Stories[i] != null) stories.Add(guest.Stories[i]);
            if (progress is { HiddenDone: true } && guest.HiddenStory != null) stories.Add(guest.HiddenStory);
            return stories;
        }
    }
}
