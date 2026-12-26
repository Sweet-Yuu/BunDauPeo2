using System;
using System.Collections.Generic;
using BunDauPeo.Missions;

namespace BunDauPeo.UI
{
    // Alerts chỉ còn thưởng chưa nhận (spec 2026-12-04 Việc 2). Thứ tự hiện trong hộp = thứ tự enum.
    public enum NotifyKind { MissionReward, GiftReward, IconicWaiting, StoryNew }

    public readonly struct NotifySnapshot
    {
        public NotifySnapshot(bool dailyMissionReward, bool newbieMissionReward, bool hasGiftReward, bool iconicWaiting = false, string storyNewLabel = null, string guestWaiting = null)
        {
            DailyMissionReward = dailyMissionReward;
            NewbieMissionReward = newbieMissionReward;
            HasGiftReward = hasGiftReward;
            IconicWaiting = iconicWaiting;
            StoryNewLabel = storyNewLabel;
            GuestWaiting = guestWaiting;
        }

        // Thưởng nhiệm vụ nhận được ở từng tab; quà (gồm thư quà đính kèm) chưa nhận trong hạn.
        public bool DailyMissionReward { get; }
        public bool NewbieMissionReward { get; }
        public bool HasGiftReward { get; }
        // Có khách quen đang ngồi chờ người chơi bắt đầu ván (spec redesign 6.2.2).
        public bool IconicWaiting { get; }
        // Tên mèo khách của quán mới đang có nhiệm vụ; null/rỗng = không có. Dùng chung dòng với khách quen cũ, dòng cũ bỏ cùng màn cũ ở Task 15.
        public string GuestWaiting { get; }
        public bool HasGuestWaiting => !string.IsNullOrEmpty(GuestWaiting);
        // Dòng cốt truyện mới chưa xem (đã dựng sẵn: "Cốt truyện mới: Cô Mai · Đoạn 2 …"); null/rỗng = không có.
        public string StoryNewLabel { get; }
        public bool HasStoryNew => !string.IsNullOrEmpty(StoryNewLabel);
        public bool HasMissionReward => DailyMissionReward || NewbieMissionReward;
    }

    public static class NotifyRule
    {
        public static IReadOnlyList<NotifyKind> Rows(NotifySnapshot s)
        {
            var rows = new List<NotifyKind>();
            if (s.HasMissionReward) rows.Add(NotifyKind.MissionReward);
            if (s.HasGiftReward) rows.Add(NotifyKind.GiftReward);
            if (s.IconicWaiting || s.HasGuestWaiting) rows.Add(NotifyKind.IconicWaiting);
            if (s.HasStoryNew) rows.Add(NotifyKind.StoryNew);
            return rows;
        }

        // Bấm dòng thưởng nhiệm vụ: tab Ngày nếu tab đó có thưởng, không thì Tân thủ .
        public static int MissionTab(NotifySnapshot s) => s.DailyMissionReward ? MissionService.TabDaily : MissionService.TabNewbie;

        public static bool HasAny(NotifySnapshot s) => Rows(s).Count > 0;

        public static string Text(NotifyKind kind, NotifySnapshot s) => kind switch
        {
            NotifyKind.MissionReward => UiText.Get("notify.mission_reward"),
            NotifyKind.GiftReward => UiText.Get("notify.gift_reward"),
            NotifyKind.IconicWaiting => s.HasGuestWaiting ? UiText.Format("cafe.guest_waiting", s.GuestWaiting) : UiText.Get("iconic.waiting"),
            NotifyKind.StoryNew => s.StoryNewLabel,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
