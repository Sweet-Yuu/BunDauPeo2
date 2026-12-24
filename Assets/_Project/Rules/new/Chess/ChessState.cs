#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Kind là ChessEffectKind. TurnsLeft đếm theo lượt của bên ĐẶT hiệu ứng; FromFoe: bên đặt là đối thủ của quân này.
    // Fresh: vừa đặt trong nước đang đi, nước đó không bị trừ lượt.
    [Serializable]
    public struct ChessStatus
    {
        public int Kind;
        public int Value;
        public int TurnsLeft;
        public bool Fresh;
        public bool FromFoe;
    }

    [Serializable]
    public class ChessPiece
    {
        public int Id;
        public int Class;
        public int Side;
        public int Cell;
        public int Hp;
        public int MaxHp;
        public int Attack;
        public int Crit;
        public string CharacterId = "";
        public int[] Cooldowns = Array.Empty<int>();
        public List<ChessStatus> Statuses = new();
        public bool Promoted;

        public ChessPiece Clone()
        {
            var copy = new ChessPiece();
            copy.CopyFrom(this);
            return copy;
        }

        internal void CopyFrom(ChessPiece other)
        {
            Id = other.Id;
            Class = other.Class;
            Side = other.Side;
            Cell = other.Cell;
            Hp = other.Hp;
            MaxHp = other.MaxHp;
            Attack = other.Attack;
            Crit = other.Crit;
            CharacterId = other.CharacterId;
            Promoted = other.Promoted;
            if (Cooldowns.Length != other.Cooldowns.Length) Cooldowns = new int[other.Cooldowns.Length];
            Array.Copy(other.Cooldowns, Cooldowns, Cooldowns.Length);
            Statuses.Clear();
            foreach (var status in other.Statuses) Statuses.Add(status);
        }
    }

    // Toàn bộ trạng thái một trận. Pieces xếp theo Id tăng dần, chỉ gồm quân còn sống; Id bắt đầu từ 1.
    [Serializable]
    public class ChessState
    {
        public List<ChessPiece> Pieces = new();
        public int Side;
        public int TurnsUsed;
        public int ExtraMovePieceId;   // 0: không ai đang được đi thêm
        public bool[] Castled = new bool[2];
        public uint Random;
        public bool NoCrit;
        public int Result;

        public ChessState Clone()
        {
            var copy = new ChessState();
            copy.CopyFrom(this);
            return copy;
        }

        // Dùng lại vùng nhớ của trạng thái này: AI thử hàng trăm nước mỗi lượt. Thêm trường mới thì thêm vào đây và Checksum.
        internal void CopyFrom(ChessState other)
        {
            Side = other.Side;
            TurnsUsed = other.TurnsUsed;
            ExtraMovePieceId = other.ExtraMovePieceId;
            Random = other.Random;
            NoCrit = other.NoCrit;
            Result = other.Result;
            Array.Copy(other.Castled, Castled, Castled.Length);
            if (Pieces.Count > other.Pieces.Count) Pieces.RemoveRange(other.Pieces.Count, Pieces.Count - other.Pieces.Count);
            for (var i = 0; i < other.Pieces.Count; i++)
                if (i < Pieces.Count) Pieces[i].CopyFrom(other.Pieces[i]);
                else Pieces.Add(other.Pieces[i].Clone());
        }

        public uint Checksum()
        {
            var h = ChessHash.Start;
            h.Add(Side);
            h.Add(TurnsUsed);
            h.Add(ExtraMovePieceId);
            foreach (var castled in Castled) h.Add(castled ? 1 : 0);
            h.Add((int)Random);
            h.Add(NoCrit ? 1 : 0);
            h.Add(Result);
            h.Add(Pieces.Count);
            foreach (var p in Pieces)
            {
                h.Add(p.Id);
                h.Add(p.Class);
                h.Add(p.Side);
                h.Add(p.Cell);
                h.Add(p.Hp);
                h.Add(p.MaxHp);
                h.Add(p.Attack);
                h.Add(p.Crit);
                h.Add(p.CharacterId);
                foreach (var cooldown in p.Cooldowns) h.Add(cooldown);
                h.Add(p.Promoted ? 1 : 0);
                h.Add(p.Statuses.Count);
                foreach (var status in p.Statuses)
                {
                    h.Add(status.Kind);
                    h.Add(status.Value);
                    h.Add(status.TurnsLeft);
                    h.Add(status.Fresh ? 1 : 0);
                    h.Add(status.FromFoe ? 1 : 0);
                }
            }
            return h.Value;
        }
    }

    // FNV-1a 32 bit trên số nguyên và chuỗi; dùng cho Checksum và dấu dữ liệu trận.
    internal struct ChessHash
    {
        public uint Value;

        public static ChessHash Start => new ChessHash { Value = 2166136261 };

        public void Add(int number)
        {
            for (var shift = 0; shift < 32; shift += 8) Value = unchecked((Value ^ (uint)((number >> shift) & 0xFF)) * 16777619);
        }

        public void Add(string text)
        {
            text ??= "";
            Add(text.Length);
            foreach (var c in text) Add(c);
        }
    }
}
