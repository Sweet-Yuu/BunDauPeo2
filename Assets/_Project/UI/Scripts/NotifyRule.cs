using System;
using System.Collections.Generic;
using BunDauPeo.Missions;

namespace BunDauPeo.UI
{
    // Alerts chỉ còn thưởng chưa nhận (spec 2026-12-04 Việc 2). Thứ tự hiện trong hộp = thứ tự enum.
    public enum NotifyKind { MissionReward, GiftReward }

    public readonly struct NotifySnapshot
    {
        public NotifySnapshot(bool dailyMissionReward, bool newbieMissionReward, bool hasGiftReward)
        {
            DailyMissionReward = dailyMissionReward;
            NewbieMissionReward = newbieMissionReward;
            HasGiftReward = hasGiftReward;
        }

        // Thưởng nhiệm vụ nhận được ở từng tab; quà (gồm thư quà đính kèm) chưa nhận trong hạn.
        public bool DailyMissionReward { get; }
        public bool NewbieMissionReward { get; }
        public bool HasGiftReward { get; }
        public bool HasMissionReward => DailyMissionReward || NewbieMissionReward;
    }

    public static class NotifyRule
    {
        public static IReadOnlyList<NotifyKind> Rows(NotifySnapshot s)
        {
            var rows = new List<NotifyKind>();
            if (s.HasMissionReward) rows.Add(NotifyKind.MissionReward);
            if (s.HasGiftReward) rows.Add(NotifyKind.GiftReward);
            return rows;
        }

        // Bấm dòng thưởng nhiệm vụ: tab Ngày nếu tab đó có thưởng, không thì Tân thủ .
        public static int MissionTab(NotifySnapshot s) => s.DailyMissionReward ? MissionService.TabDaily : MissionService.TabNewbie;

        public static bool HasAny(NotifySnapshot s) => Rows(s).Count > 0;

        public static string Text(NotifyKind kind, NotifySnapshot s) => kind switch
        {
            NotifyKind.MissionReward => UiText.Get("notify.mission_reward"),
            NotifyKind.GiftReward => UiText.Get("notify.gift_reward"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };
    }
}
