using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Restaurant
{
    // Nguồn bàn cho khách iconic: RestaurantSimulation cài đặt; test dùng bàn giả.
    public interface IIconicSeats
    {
        int FreeTables { get; }
        // Giữ một bàn trống cho khách iconic và trả chỉ số bàn (mô phỏng không xếp khách thường vào bàn này).
        int ReserveTable();
        void ReleaseTable(int index);
    }

    public enum IconicGuestState { Waiting, Playing, Eating }

    public sealed class IconicGuest
    {
        internal IconicGuest(int id, IconicCustomerDefinition definition, int tableIndex, float waitSeconds)
        {
            Id = id;
            Definition = definition;
            TableIndex = tableIndex;
            WaitRemaining = waitSeconds;
        }

        public int Id { get; }
        public IconicCustomerDefinition Definition { get; }
        public int TableIndex { get; }
        public IconicGuestState State { get; internal set; } = IconicGuestState.Waiting;
        // Giây còn lại để bắt đầu ván (chỉ chạy ở màn quán, đứng yên khi đang chơi).
        public float WaitRemaining { get; internal set; }
        public float EatRemaining { get; internal set; }
    }

    public readonly struct IconicReward
    {
        public IconicReward(long coin, int potion, AffinityChange change)
        {
            Coin = coin;
            Potion = potion;
            Change = change;
        }

        public long Coin { get; }
        public int Potion { get; }
        public AffinityChange Change { get; }
    }

    // Sinh và điều khiển khách iconic (spec redesign 6.2). Thuần C#: chỉ chạy khi người chơi ở màn quán (present = true);
    // rời quán, ra nền, vào trận thì Tick(…, false) không làm gì nên đếm ngược tạm dừng. Không lưu: tắt app thì khách biến mất, không phạt.
    public sealed class IconicDirector
    {
        private const float Epsilon = 1e-4f;

        private readonly IconicConfig _config;
        private readonly IIconicSeats _seats;
        private readonly AffinityService _affinity;
        private readonly Wallet _wallet;
        private readonly Random _random;
        private readonly List<IconicGuest> _guests = new();
        private float _checkTimer;
        private float _sinceLast;
        private int _nextId;

        public IconicDirector(IconicConfig config, IIconicSeats seats, AffinityService affinity, Wallet wallet, Random random)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _seats = seats ?? throw new ArgumentNullException(nameof(seats));
            _affinity = affinity ?? throw new ArgumentNullException(nameof(affinity));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public IReadOnlyList<IconicGuest> Guests => _guests;
        public event Action<IconicGuest> GuestArrived;
        public event Action<IconicGuest> GuestLeft;

        public bool IsSeated(IconicGuest guest) => guest != null && _guests.Contains(guest);

        public bool HasWaiting
        {
            get
            {
                foreach (var guest in _guests)
                    if (guest.State == IconicGuestState.Waiting) return true;
                return false;
            }
        }

        public void Tick(float dt, bool present)
        {
            if (!present || !(dt > 0f)) return;
            for (var i = _guests.Count - 1; i >= 0; i--)
            {
                var guest = _guests[i];
                if (guest.State == IconicGuestState.Waiting)
                {
                    guest.WaitRemaining -= dt;
                    if (guest.WaitRemaining <= Epsilon) Leave(guest, win: false, paid: false);
                }
                else if (guest.State == IconicGuestState.Eating)
                {
                    guest.EatRemaining -= dt;
                    if (guest.EatRemaining <= Epsilon) Finish(guest);
                }
            }

            if (_guests.Count == 0) _sinceLast += dt;
            _checkTimer += dt;
            while (_checkTimer >= _config.SpawnCheckSeconds - Epsilon)
            {
                _checkTimer -= _config.SpawnCheckSeconds;
                if (_forcedNext == null && _random.NextDouble() < _config.SpawnChance) TrySpawn();
            }

            if (_guests.Count == 0 && _sinceLast >= _config.MinSpawnSeconds - Epsilon) TrySpawn();
        }

        // Người chơi bấm "Chơi": đếm ngược đứng yên tới khi có kết quả.
        public void BeginGame(IconicGuest guest)
        {
            if (guest != null && guest.State == IconicGuestState.Waiting) guest.State = IconicGuestState.Playing;
        }

        // "Để sau" / đóng popup: ván chưa bắt đầu, đếm ngược vẫn chạy.
        public void CancelGame(IconicGuest guest)
        {
            if (guest != null && guest.State == IconicGuestState.Playing) guest.State = IconicGuestState.Waiting;
        }

        // Thắng: quà theo hệ số mức hiện tại (Coin làm tròn, thuốc làm tròn xuống), +điểm, khách ăn rồi trả tiền. Thua: khách đi ngay.
        public IconicReward Resolve(IconicGuest guest, bool win)
        {
            if (guest == null || guest.State == IconicGuestState.Eating || !_guests.Contains(guest)) return default;
            if (!win)
            {
                var lost = Leave(guest, win: false, paid: false);
                return new IconicReward(0, 0, lost);
            }

            var definition = guest.Definition;
            var multiplier = _affinity.RewardMultiplier(definition.Id);
            var coin = (long)Math.Round(definition.RewardCoin * multiplier, MidpointRounding.AwayFromZero);
            var potion = (int)Math.Floor(definition.RewardPotion * multiplier + 1e-9);
            if (coin > 0) _wallet.Add(CurrencyType.Coin, coin);
            if (potion > 0) _wallet.Add(CurrencyType.ExpPotion, potion);
            var change = _affinity.Win(definition);
            guest.State = IconicGuestState.Eating;
            guest.EatRemaining = _config.EatSeconds;
            return new IconicReward(coin, potion, change);
        }

        // Reset Save Data hoặc dọn trạng thái chạy: nhả bàn, không phạt.
        public void Clear()
        {
            foreach (var guest in _guests)
            {
                _seats.ReleaseTable(guest.TableIndex);
                GuestLeft.SafeInvoke(guest);
            }
            _guests.Clear();
            _checkTimer = 0f;
            _sinceLast = 0f;
        }

        private void Finish(IconicGuest guest)
        {
            var pay = (long)Math.Round(guest.Definition.PayCoin * _affinity.RewardMultiplier(guest.Definition.Id), MidpointRounding.AwayFromZero);
            if (pay > 0) _wallet.Add(CurrencyType.Coin, pay);
            Leave(guest, win: true, paid: true);
        }

        // Rời quán: nhả bàn; hết hạn hoặc thua thì trừ thân thiết.
        private AffinityChange Leave(IconicGuest guest, bool win, bool paid)
        {
            _guests.Remove(guest);
            _seats.ReleaseTable(guest.TableIndex);
            _sinceLast = 0f;
            var change = win || paid ? default : _affinity.Lose(guest.Definition.Id);
            GuestLeft.SafeInvoke(guest);
            return change;
        }

        // Khách iconic kế tiếp là khách `id` (một lần, và tới khi đó không sinh khách ngẫu nhiên); dùng cho test PlayMode và chụp ảnh, không phải luật chơi.
        public void ForceNext(string id) => _forcedNext = id;

        private string _forcedNext;

        private void TrySpawn()
        {
            // Chống kẹt quán (user chốt): sau khi ngồi phải còn ≥ 1 bàn cho khách thường.
            if (_seats.FreeTables < 2) return;
            var definition = Pick();
            if (definition == null) return;
            var table = _seats.ReserveTable();
            var guest = new IconicGuest(_nextId++, definition, table, _config.WaitSeconds);
            _guests.Add(guest);
            _sinceLast = 0f;
            GuestArrived.SafeInvoke(guest);
        }

        // Chưa đang ngồi; thân thiết thấp được ưu tiên nhẹ (trọng số 1 + 0,25 mỗi mức còn thiếu).
        private IconicCustomerDefinition Pick()
        {
            if (_forcedNext != null)
            {
                var forced = _config.Find(_forcedNext);
                _forcedNext = null;
                if (forced != null && !Sitting(forced)) return forced;
            }
            var candidates = new List<(IconicCustomerDefinition Def, double Weight)>();
            var total = 0.0;
            foreach (var definition in _config.Customers)
            {
                if (definition == null || Sitting(definition)) continue;
                var weight = 1.0 + 0.25 * (_affinity.MaxLevel - _affinity.Level(definition.Id));
                candidates.Add((definition, weight));
                total += weight;
            }
            if (candidates.Count == 0) return null;
            var roll = _random.NextDouble() * total;
            var cumulative = 0.0;
            foreach (var (definition, weight) in candidates)
            {
                cumulative += weight;
                if (roll < cumulative) return definition;
            }
            return candidates[candidates.Count - 1].Def;
        }

        private bool Sitting(IconicCustomerDefinition definition)
        {
            foreach (var guest in _guests)
                if (guest.Definition == definition) return true;
            return false;
        }
    }
}
