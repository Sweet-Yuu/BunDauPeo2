#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Enum có thể ghi log dạng số: chỉ thêm ở cuối.
    public enum ChessReplayStatus { Won, Lost, Unfinished, IllegalMove, TooManyMoves }

    public struct ChessReplayResult
    {
        public ChessReplayStatus Status;
        public int TurnsUsed;
        public uint Checksum;
    }

    // Server chơi lại trận từ hạt giống và các nước của người chơi (spec Trận cờ 5.4); nước của địch do AI tự tính lại.
    public static class ChessReplay
    {
        public static ChessReplayResult Run(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed, IReadOnlyList<ChessMove> playerMoves)
        {
            playerMoves ??= Array.Empty<ChessMove>();
            // Mỗi lượt người chơi có nhiều nhất hai nước: nước chính và nước đi thêm.
            if (playerMoves.Count > data.Chess.TurnLimit * 2) return new ChessReplayResult { Status = ChessReplayStatus.TooManyMoves };
            var s = ChessRules.Create(data, stage, team, seed);
            var used = 0;
            while (s.Result == (int)ChessResult.None)
            {
                if (s.Side == (int)ChessSide.Enemy)
                {
                    ChessRules.ApplyLegal(data, s, ChessAi.Choose(data, s, stage.AiLevel), null);
                    continue;
                }
                if (used == playerMoves.Count) return Result(s, ChessReplayStatus.Unfinished);
                var move = playerMoves[used++];
                if (!ChessRules.IsLegal(data, s, move)) return Result(s, ChessReplayStatus.IllegalMove);
                ChessRules.ApplyLegal(data, s, move, null);
            }
            if (used < playerMoves.Count) return Result(s, ChessReplayStatus.IllegalMove);
            return Result(s, s.Result == (int)ChessResult.Won ? ChessReplayStatus.Won : ChessReplayStatus.Lost);
        }

        private static ChessReplayResult Result(ChessState s, ChessReplayStatus status) =>
            new ChessReplayResult { Status = status, TurnsUsed = s.TurnsUsed, Checksum = s.Checksum() };

        // Phiên bản code luật trận. Đổi ChessRules, ChessSkills, ChessBoard, ChessRandom hoặc ChessAi mà kết quả trận có thể khác thì TĂNG số này
        // (ParityExpected đổi là dấu hiệu chắc chắn): DataMark không tự thấy code đổi, máy cũ sẽ đánh theo luật khác server.
        // 2: số của quân địch gõ thẳng ở màn (Hp, Attack, CritPercent), không còn tính theo cấp (user 2026-12-25).
        public const int RulesVersion = 2;

        // Dấu của phiên bản luật và riêng số liệu ảnh hưởng tới trận; máy và server khác dấu thì chơi lại sẽ lệch. Thêm trường trận mới thì thêm vào đây.
        // Ải ngoài chương không nằm trong dấu chung, để thêm hay sửa ải của mèo khách không chặn máy cũ ở mọi màn; vào ải nào thì truyền chính ải đó.
        public static string DataMark(GameData data, StageData stage = null, int rulesVersion = RulesVersion)
        {
            var h = ChessHash.Start;
            h.Add(rulesVersion);
            var rules = data.Chess;
            Add(ref h, rules.TurnLimit, rules.CritPercent, rules.UltimateStartCooldown, rules.SlotLimit, rules.PercentPerLevel, rules.PercentPerStar, rules.Classes.Count);
            foreach (var c in rules.Classes) Add(ref h, c.Class, c.Slots, c.MaxCount);
            h.Add(data.Characters.Count);
            foreach (var c in data.Characters)
            {
                h.Add(c.Id);
                Add(ref h, c.ChessClass, c.Hp, c.Attack, c.CritPercent, c.Skills.Count);
                foreach (var skill in c.Skills) Add(ref h, skill);
                Add(ref h, c.Ultimate);
                Add(ref h, c.Promotion.Class, c.Promotion.HpPercent, c.Promotion.AttackPercent, c.Promotion.HealPercent);
                Add(ref h, c.Promotion.Ultimate);
            }
            var chapterStages = data.Stages.FindAll(s => !s.OffChapter);
            h.Add(chapterStages.Count);
            foreach (var s in chapterStages) Add(ref h, s);
            if (stage is { OffChapter: true }) Add(ref h, stage);
            return h.Value.ToString("x8");
        }

        private static void Add(ref ChessHash h, StageData stage)
        {
            h.Add(stage.Id);
            Add(ref h, stage.AiLevel, stage.Enemies.Count);
            foreach (var e in stage.Enemies)
            {
                h.Add(e.CharacterId);
                Add(ref h, e.Level, e.Column, e.Row, e.Hp, e.Attack, e.CritPercent);
            }
        }

        private static void Add(ref ChessHash h, ChessSkillData skill)
        {
            h.Add(skill.Id);
            Add(ref h, skill.Cooldown, skill.Target, skill.Range, skill.RangeCells, skill.Area, skill.Effects.Count);
            foreach (var e in skill.Effects)
                Add(ref h, e.Kind, e.Value, e.Turns, e.MoveClass, e.MoveLimit, e.IgnoreBlockers ? 1 : 0, e.OnAllies ? 1 : 0);
        }

        private static void Add(ref ChessHash h, params int[] numbers)
        {
            foreach (var number in numbers) h.Add(number);
        }
    }
}
