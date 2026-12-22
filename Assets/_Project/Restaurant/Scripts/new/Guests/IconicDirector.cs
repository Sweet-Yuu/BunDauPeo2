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

    public enum ArrivalKind { Regular, Iconic, Event }

    // Một lần bốc cho mỗi khách đến quán (user chốt 2026-12-10): u ∈ [0, 1) rơi vào đoạn iconic, rồi sự kiện, còn lại là khách thường.
    public static class ArrivalRoll
    {
        public static ArrivalKind Decide(double u, double iconicChance, double eventChance) =>
            u < iconicChance ? ArrivalKind.Iconic : u < iconicChance + eventChance ? ArrivalKind.Event : ArrivalKind.Regular;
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
        private readonly List<IconicGuest> _guests = new();
        private int _nextId;

        public IconicDirector(IconicConfig config, IIconicSeats seats, AffinityService affinity, Wallet wallet)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _seats = seats ?? throw new ArgumentNullException(nameof(seats));
            _affinity = affinity ?? throw new ArgumentNullException(nameof(affinity));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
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
            var change = win || paid ? default : _affinity.Lose(guest.Definition.Id);
            GuestLeft.SafeInvoke(guest);
            return change;
        }

        // Xác suất một lượt khách đến là khách iconic (spec 6.2, user chốt 2026-12-10): IconicChance nhân hệ số thân thiết trung bình của những khách
        // chưa ngồi; 0 khi không còn khách để mời hoặc ngồi xong sẽ hết bàn cho khách thường (luật chống kẹt quán).
        public double ArrivalChance()
        {
            if (_seats.FreeTables < 2) return 0.0;
            var total = 0.0;
            var count = 0;
            foreach (var definition in _config.Customers)
            {
                if (definition == null || Sitting(definition)) continue;
                total += Weight(definition);
                count++;
            }
            return count == 0 ? 0.0 : Math.Min(1.0, _config.IconicChance * total / count);
        }

        // Mời một khách iconic chưa ngồi, chọn theo trọng số thân thiết (`pick` ∈ [0, 1)); null nếu không mời được.
        public IconicGuest Spawn(double pick)
        {
            if (_seats.FreeTables < 2) return null;
            var candidates = new List<(IconicCustomerDefinition Def, double Weight)>();
            var total = 0.0;
            foreach (var definition in _config.Customers)
            {
                if (definition == null || Sitting(definition)) continue;
                var weight = Weight(definition);
                candidates.Add((definition, weight));
                total += weight;
            }
            if (candidates.Count == 0) return null;
            var roll = pick * total;
            var cumulative = 0.0;
            var chosen = candidates[candidates.Count - 1].Def;
            foreach (var (definition, weight) in candidates)
            {
                cumulative += weight;
                if (roll < cumulative)
                {
                    chosen = definition;
                    break;
                }
            }
            return Seat(chosen);
        }

        // Mời đúng khách `id` (test PlayMode, chụp ảnh); cùng luật bàn như Spawn.
        public IconicGuest Spawn(string id)
        {
            var definition = _config.Find(id);
            return definition == null || Sitting(definition) || _seats.FreeTables < 2 ? null : Seat(definition);
        }

        private IconicGuest Seat(IconicCustomerDefinition definition)
        {
            var table = _seats.ReserveTable();
            var guest = new IconicGuest(_nextId++, definition, table, _config.WaitSeconds);
            _guests.Add(guest);
            GuestArrived.SafeInvoke(guest);
            return guest;
        }

        // Khách thân thiết cao dễ đến hơn: dùng hệ số thưởng của mức (IconicConfig.AffinityMultipliers).
        private double Weight(IconicCustomerDefinition definition) => _config.AffinityMultipliers[_affinity.Level(definition.Id)];

        private bool Sitting(IconicCustomerDefinition definition)
        {
            foreach (var guest in _guests)
                if (guest.Definition == definition) return true;
            return false;
        }
    }
}
