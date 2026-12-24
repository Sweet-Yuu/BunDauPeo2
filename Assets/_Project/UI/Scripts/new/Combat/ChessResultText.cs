using System.Collections.Generic;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.UI
{
    // Chữ của màn Thắng và màn Thua (spec Trận cờ 6, khung G và H). Thuần chuỗi, để test không cần scene.
    public static class ChessResultText
    {
        // Phần thưởng đang hiện: Waiting là chưa có trả lời của server; Status là dòng dưới (EXP, phần dư vào thư, lý do không có thưởng).
        public readonly struct WinReward
        {
            public WinReward(bool waiting, string fixedText, string onceText, string status)
            {
                Waiting = waiting;
                Fixed = fixedText;
                Once = onceText;
                Status = status;
            }

            public bool Waiting { get; }
            public string Fixed { get; }
            public string Once { get; }
            public string Status { get; }
        }

        public static string WinLine(string stageName, int turnsUsed, int turnLimit) =>
            UiText.Format("chess.win_line", stageName, turnsUsed, turnLimit);

        // result null = chưa có trả lời: màn Thắng đã hiện, vùng thưởng chờ.
        public static WinReward Reward(StageCompleteResult result)
        {
            if (result == null) return new WinReward(true, "", "", UiText.Get("chess.reward_wait"));
            if (result.Status == StageCompleteStatus.Offline) return new WinReward(false, "", "", UiText.Get("chess.reward_offline"));
            if (result.Status != StageCompleteStatus.Success) return new WinReward(false, "", "", CombatViewText.NoRewardLine(result.Status));

            var status = new List<string>();
            if (result.StaminaSpent > 0) status.Add(CombatViewText.ExpGained(result.StaminaSpent));
            var overflow = CombatViewText.OverflowLine(result.Mailed);
            if (overflow != "") status.Add(overflow);
            return new WinReward(false, Block("chess.reward_fixed", result.Fixed), Block("chess.reward_once", result.Once), string.Join("\n", status));
        }

        // Rỗng khi khối không có gì: màn Thắng ẩn cả khung.
        private static string Block(string titleKey, RewardData data)
        {
            var lines = GiftFormat.Lines(data.Gem, data.Coin);
            lines.AddRange(GiftFormat.ItemLines(data.Items));
            return lines.Count == 0 ? "" : $"{UiText.Get(titleKey)}\n{string.Join("\n", lines)}";
        }

        // Vua còn sống nghĩa là hết lượt mà chưa hạ được Vua địch.
        public static string LoseReason(bool kingAlive, int turnsUsed, int turnLimit) =>
            kingAlive ? UiText.Format("chess.lose_turns", turnLimit) : UiText.Format("chess.lose_king", turnsUsed, turnLimit);

        public static string TipTitle(PowerTip tip, string name) => tip.Kind switch
        {
            PowerTipKind.LevelUp => UiText.Format("chess.tip_level_title", name),
            PowerTipKind.StarUp => UiText.Format("chess.tip_star_title", name),
            PowerTipKind.FillSlot => UiText.Get("chess.tip_slot_title"),
            _ => UiText.Get("chess.tip_gacha_title"),
        };

        // name: mèo của gợi ý; level và recommended chỉ dùng cho gợi ý lên cấp.
        public static string TipDetail(PowerTip tip, string name, int level, int recommended) => tip.Kind switch
        {
            PowerTipKind.LevelUp => UiText.Format("chess.tip_level_detail", level, recommended),
            PowerTipKind.StarUp => UiText.Get("chess.tip_star_detail"),
            PowerTipKind.FillSlot => UiText.Format("chess.tip_slot_detail", name),
            _ => UiText.Get("chess.tip_gacha_detail"),
        };
    }
}
