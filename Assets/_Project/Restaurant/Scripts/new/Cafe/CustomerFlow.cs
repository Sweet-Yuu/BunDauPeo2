using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    public enum CafeCustomerState { Entering, Ordering, ToSeat, Sitting, Leaving, Confused }

    // Một khách. Cell là vị trí tính bằng ô trên sàn quán (tâm ô (c, r) là (c, r)); ngoài cửa thì x lớn hơn 15.
    public sealed class CafeCustomer
    {
        public int Id;
        public Vector2 Cell;
        public CafeCustomerState State;
        // Món đã mua; "" = chưa gọi hoặc quầy hết món.
        public string DishId = "";
        // Đã tới quầy mà không có món nào.
        public bool FoundNothing;
        // -1 khi không có chỗ ngồi.
        public int Table = -1, Seat;
        // Hướng bước gần nhất, theo ô.
        public Vector2Int Facing = Vector2Int.left;
        public bool Walking;

        internal readonly List<Vector2Int> Path = new();
        internal int Step;
        internal int CounterSpot;
        internal float Timer;
        internal CafeCustomerState Resume;
        internal Vector2Int Goal;
        // Đi xuyên đồ tới hết chặng này.
        internal bool Ghost;
        internal Vector2Int At => Vector2Int.RoundToInt(Cell);
    }

    // Khách thường (spec Quán 3.3): vào cửa, tới quầy, mua một phần, ngồi một lúc hoặc về. Chỉ để ngắm và bán món; không phạt, không lưu.
    public sealed class CustomerFlow
    {
        private static readonly Vector2Int DoorCell = CafeLayout.Door.min;
        // Đầu lối khách ngoài sân, theo ô sàn quán.
        private static readonly Vector2Int Outside = new(CafeLayout.GuestLane.xMax - 1 - CafeLayout.FloorOrigin.x, DoorCell.y);

        private readonly CafeConfig _config;
        private readonly System.Random _random;
        private readonly List<CafeCustomer> _customers = new();
        private readonly Stack<CafeCustomer> _pool = new();
        private readonly bool[] _spotTaken = new bool[CafeLayout.Counter.height];
        private readonly bool[] _seatTaken = new bool[CafeLayout.Tables.Count * CafeLayout.SeatsPerTable];
        private float _spawnTimer;
        private int _nextId = 1;

        public CustomerFlow(CafeConfig config, System.Random random)
        {
            _config = config != null ? config : throw new ArgumentNullException(nameof(config));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<CafeCustomer> Customers => _customers;

        public event Action<CafeCustomer, string> Bought;

        // blocked: CafeLayout.FillBlocked. tryBuy trừ một phần trên quầy, false khi món đó vừa hết. onCounter: các món đang có.
        public void Tick(float dt, bool[] blocked, Func<string, bool> tryBuy, IReadOnlyList<string> onCounter)
        {
            _spawnTimer += dt;
            if (_spawnTimer >= _config.CustomerIntervalSeconds && Spawn(blocked)) _spawnTimer = 0f;

            for (var i = _customers.Count - 1; i >= 0; i--)
            {
                var c = _customers[i];
                switch (c.State)
                {
                    case CafeCustomerState.Ordering:
                        c.Timer -= dt;
                        if (c.Timer <= 0f) LeaveCounter(c, blocked);
                        break;
                    case CafeCustomerState.Sitting:
                        c.Timer -= dt;
                        if (c.Timer <= 0f) GoHome(c, blocked);
                        break;
                    case CafeCustomerState.Confused:
                        c.Timer -= dt;
                        if (c.Timer <= 0f) WalkThrough(c);
                        break;
                    default:
                        if (Walk(c, dt, blocked) && Arrive(c, tryBuy, onCounter))
                        {
                            _customers.RemoveAt(i);
                            _pool.Push(c);
                        }

                        break;
                }
            }
        }

        public void Clear()
        {
            foreach (var c in _customers) _pool.Push(c);
            _customers.Clear();
            Array.Clear(_spotTaken, 0, _spotTaken.Length);
            Array.Clear(_seatTaken, 0, _seatTaken.Length);
            _spawnTimer = 0f;
        }

        // Hết chỗ đứng trước quầy thì chờ: khách sau vào khi có người gọi món xong.
        private bool Spawn(bool[] blocked)
        {
            if (_customers.Count >= _config.MaxCustomers) return false;
            var spot = Array.IndexOf(_spotTaken, false);
            if (spot < 0) return false;
            _spotTaken[spot] = true;

            var c = _pool.Count > 0 ? _pool.Pop() : new CafeCustomer();
            c.Id = _nextId++;
            c.Cell = Outside;
            c.DishId = "";
            c.FoundNothing = false;
            c.Table = -1;
            c.Seat = 0;
            c.CounterSpot = spot;
            Go(c, CafeCustomerState.Entering, new Vector2Int(CafeLayout.Counter.xMax, CafeLayout.Counter.yMin + spot), blocked);
            _customers.Add(c);
            return true;
        }

        // Chặng ngoài cửa đi thẳng; trong nhà mới tìm đường.
        private void Go(CafeCustomer c, CafeCustomerState state, Vector2Int goal, bool[] blocked)
        {
            c.State = state;
            c.Goal = goal;
            c.Step = 0;
            c.Ghost = false;
            var from = c.At;
            if (from.x >= CafeLayout.FloorSize)
            {
                c.Path.Clear();
                AddStraight(c.Path, from, DoorCell);
                return;
            }

            if (GuestPath.TryFind(blocked, from, goal, c.Path)) return;
            c.Resume = state;
            c.State = CafeCustomerState.Confused;
            c.Timer = _config.ConfusedSeconds;
            c.Walking = false;
        }

        private static void WalkThrough(CafeCustomer c)
        {
            c.State = c.Resume;
            c.Ghost = true;
            c.Step = 0;
            c.Path.Clear();
            AddStraight(c.Path, c.At, c.Goal);
        }

        private static void AddStraight(List<Vector2Int> path, Vector2Int from, Vector2Int to)
        {
            while (from != to)
            {
                if (from.x != to.x) from.x += Math.Sign(to.x - from.x);
                else from.y += Math.Sign(to.y - from.y);
                path.Add(from);
            }
        }

        // true khi tới hết đường.
        private bool Walk(CafeCustomer c, float dt, bool[] blocked)
        {
            var left = dt * _config.WalkCellsPerSecond;
            while (c.Step < c.Path.Count)
            {
                var next = c.Path[c.Step];
                // Đồ vừa được đặt lên đường đi: tìm lại từ ô đang đứng. Còn ở ngoài thì chỉ có đường thẳng, tìm lại sẽ lặp mãi khi ô cửa bị chặn.
                if (!c.Ghost && next != c.Goal && c.At.x < CafeLayout.FloorSize && next.x < CafeLayout.FloorSize && blocked[next.y * CafeLayout.FloorSize + next.x])
                {
                    Go(c, c.State, c.Goal, blocked);
                    if (c.State == CafeCustomerState.Confused) return false;
                    continue;
                }

                var delta = next - c.Cell;
                var distance = delta.magnitude;
                if (distance > 0.001f)
                    c.Facing = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? new Vector2Int(Math.Sign(delta.x), 0) : new Vector2Int(0, Math.Sign(delta.y));
                if (distance > left)
                {
                    c.Cell += delta / distance * left;
                    c.Walking = true;
                    return false;
                }

                c.Cell = next;
                left -= distance;
                c.Step++;
            }

            // Vừa qua cửa: giờ mới biết đồ đạc bên trong.
            if (c.At == DoorCell && c.Goal != DoorCell)
            {
                if (c.Goal.x >= CafeLayout.FloorSize)
                {
                    c.Path.Clear();
                    c.Step = 0;
                    AddStraight(c.Path, DoorCell, c.Goal);
                }
                else
                {
                    Go(c, c.State, c.Goal, blocked);
                }

                return false;
            }

            c.Walking = false;
            return true;
        }

        // true khi khách đã ra tới ngoài và biến mất.
        private bool Arrive(CafeCustomer c, Func<string, bool> tryBuy, IReadOnlyList<string> onCounter)
        {
            if (c.State == CafeCustomerState.Leaving)
            {
                if (c.Goal == Outside) return true;
                c.Goal = Outside;
                return false;
            }

            if (c.State == CafeCustomerState.ToSeat)
            {
                c.State = CafeCustomerState.Sitting;
                c.Timer = Mathf.Lerp(_config.SitSeconds.x, _config.SitSeconds.y, (float)_random.NextDouble());
                return false;
            }

            c.State = CafeCustomerState.Ordering;
            c.Timer = _config.OrderSeconds;
            c.Facing = Vector2Int.left;
            var first = onCounter.Count == 0 ? 0 : _random.Next(onCounter.Count);
            // Món vừa bị khách khác mua hết thì thử món kế.
            for (var i = 0; i < onCounter.Count && c.DishId == ""; i++)
            {
                var dish = onCounter[(first + i) % onCounter.Count];
                if (tryBuy(dish)) c.DishId = dish;
            }

            c.FoundNothing = c.DishId == "";
            if (!c.FoundNothing) Bought.SafeInvoke(c, c.DishId);
            return false;
        }

        // Có món thì ngồi nếu còn ghế; không có món thì nửa số khách vẫn ngồi chơi.
        private void LeaveCounter(CafeCustomer c, bool[] blocked)
        {
            _spotTaken[c.CounterSpot] = false;
            var seat = c.FoundNothing && _random.Next(2) == 0 ? -1 : FreeSeat();
            if (seat < 0)
            {
                GoHome(c, blocked);
                return;
            }

            _seatTaken[seat] = true;
            c.Table = seat / CafeLayout.SeatsPerTable;
            c.Seat = seat % CafeLayout.SeatsPerTable;
            Go(c, CafeCustomerState.ToSeat, CafeLayout.SeatCell(c.Table, c.Seat), blocked);
        }

        private int FreeSeat()
        {
            var first = _random.Next(_seatTaken.Length);
            for (var i = 0; i < _seatTaken.Length; i++)
                if (!_seatTaken[(first + i) % _seatTaken.Length]) return (first + i) % _seatTaken.Length;
            return -1;
        }

        private void GoHome(CafeCustomer c, bool[] blocked)
        {
            if (c.Table >= 0) _seatTaken[c.Table * CafeLayout.SeatsPerTable + c.Seat] = false;
            c.Table = -1;
            Go(c, CafeCustomerState.Leaving, DoorCell, blocked);
        }
    }
}
