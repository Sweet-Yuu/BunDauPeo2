using System;
using System.Collections.Generic;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Mọi chọn chữ và màu của màn Gacha nằm ở đây để test được mà không cần dựng scene.
    public static class GachaViewText
    {
        public static string Describe(GachaPullEntry entry) =>
            entry.IsNew ? UiText.Get("gacha.new") : UiText.Format("gacha.duplicate", entry.FragmentsGained);

        public static Color RarityColor(Rarity rarity) => rarity switch
        {
            Rarity.R => UiPalette.Current.Gacha.RarityR,
            Rarity.SR => UiPalette.Current.Gacha.RaritySR,
            Rarity.SSR => UiPalette.Current.Gacha.RaritySSR,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity), rarity, null),
        };

        // Tối thiểu 1: bộ đếm đã chạm hoặc vượt ngưỡng (hạ ngưỡng sau khi đã quay) thì lượt tới vẫn là lượt ép SSR.
        public static string PityLine(int threshold, int pulls) =>
            threshold <= 0 ? UiText.Get("gacha.pity_off") : UiText.Format("gacha.pity_left", Math.Max(1, threshold - pulls));

        public static string StatusMessage(GachaPullStatus status, bool saved) => status switch
        {
            GachaPullStatus.Success => saved ? "" : UiText.Get("gacha.status_unsaved"),
            GachaPullStatus.UnknownBanner => UiText.Get("gacha.status_unknown_banner"),
            GachaPullStatus.InvalidBanner => UiText.Get("gacha.status_invalid_banner"),
            GachaPullStatus.NotEnoughCurrency => UiText.Get("gacha.status_not_enough"),
            GachaPullStatus.FreePullUsed => UiText.Get("gacha.status_free_used"),
            // Hộp Mất kết nối đã báo; không thêm dòng lỗi.
            GachaPullStatus.Offline => "",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
        };

        // Số lấy từ banner để chỉnh chi phí trong Inspector thì nút không ghi sai giá.
        public static string PullLabel(int count, IReadOnlyList<CurrencyAmount> cost) => UiText.Format("gacha.pull_label", count, CostText(cost));

        public static string RollAgainLabel(IReadOnlyList<CurrencyAmount> cost) => UiText.Format("gacha.roll_again_cost", CostText(cost));

        public static string InsufficientGemText(long needed) => UiText.Format("gacha.need_gem", needed);

        // Điều kiện duy nhất để bật nút Quay tiếp: đủ tiền cho đúng lượt vừa quay.
        public static bool CanRollAgain(Wallet wallet, CurrencyAmount[] cost) => wallet.CanAfford(cost);

        public static string StarsText(int stars) => new string('★', stars);

        // Giờ máy (địa phương); Utc là ticks server ghi, đợt 1 đã được ServerStateApplier đổi từ giây Unix.
        public static string HistoryTime(long utcTicks) => new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm dd/MM/yyyy");

        public static string RarityLabel(Rarity? rarity) => rarity.HasValue ? rarity.Value.ToString() : "-";

        // Id lạ (rarity null) xám như R.
        public static Color HistoryRarityColor(Rarity? rarity) => RarityColor(rarity ?? Rarity.R);

        public static string PageText(int page, int pages) => UiText.Format("gacha.history_page", page, pages);

        private static string CostText(IReadOnlyList<CurrencyAmount> cost)
        {
            var lines = new string[cost.Count];
            for (var i = 0; i < lines.Length; i++) lines[i] = $"{cost[i].Amount} {CombatViewText.CurrencyName(cost[i].Type)}";
            return string.Join(" + ", lines);
        }
    }
}
