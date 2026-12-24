using System;
using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Combat
{
    // Một trận cờ đang đánh. Màn hình chỉ đổi trận qua lớp này, nên danh sách nước đã ghi luôn đủ để máy chủ chạy lại (spec 5.3).
    public sealed class ChessBattle
    {
        private readonly GameData _data;
        private readonly List<ChessMove> _playerMoves = new();

        public ChessBattle(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, uint seed)
        {
            _data = data;
            Stage = stage;
            Team = team;
            Seed = seed;
            State = ChessRules.Create(data, stage, team, seed);
            Stats = new BattleStats(State);
        }

        public StageData Stage { get; }
        public IReadOnlyList<ChessPlacement> Team { get; }
        public uint Seed { get; }
        // Vé server cấp lúc vào trận; rỗng là trận thử của dải DEV, thắng không có thưởng.
        public string Ticket { get; set; } = "";
        public bool RewardsClaimed { get; set; }
        public ChessState State { get; }
        // Thống kê cho màn thắng (spec 6, khung G); cộng từ mọi sự kiện của cả hai bên.
        public BattleStats Stats { get; }
        public GameData Data => _data;
        public IReadOnlyList<ChessMove> PlayerMoves => _playerMoves;
        public bool IsOver => State.Result != (int)ChessResult.None;
        public bool IsPlayerTurn => !IsOver && State.Side == (int)ChessSide.Player;

        public List<ChessMove> LegalMoves() => ChessRules.LegalMoves(_data, State);

        public List<ChessEvent> Play(ChessMove move)
        {
            if (!IsPlayerTurn) throw new InvalidOperationException("not the player's turn");
            var events = new List<ChessEvent>();
            ChessRules.Apply(_data, State, move, events);
            _playerMoves.Add(move);
            events.ForEach(Stats.Add);
            return events;
        }

        // Nút Auto: AI Khó chọn hộ. Nước này vẫn phải đi qua Play để được ghi lại cho server.
        public ChessMove ChooseForPlayer()
        {
            if (!IsPlayerTurn) throw new InvalidOperationException("not the player's turn");
            return ChessAi.Choose(_data, State, (int)ChessAiLevel.Hard);
        }

        public List<ChessEvent> PlayEnemy()
        {
            if (IsOver || IsPlayerTurn) throw new InvalidOperationException("not the enemy's turn");
            var events = new List<ChessEvent>();
            ChessRules.Apply(_data, State, ChessAi.Choose(_data, State, Stage.AiLevel), events);
            events.ForEach(Stats.Add);
            return events;
        }
    }
}
