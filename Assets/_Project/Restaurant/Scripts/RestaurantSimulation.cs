using System;
using System.Collections.Generic;
using BunDauPeo.Core;

namespace BunDauPeo.Restaurant
{
    // Giá trị số theo thứ tự dây chuyền; test dựa vào việc trạng thái chỉ đi tới.
    public enum CustomerState
    {
        WaitingForTable,
        WaitingForCook,
        Cooking,
        WaitingForServer,
        Serving,
        Eating,
        WaitingForCashier,
        Paying,
    }

    public readonly struct CustomerSnapshot
    {
        public CustomerSnapshot(int id, CustomerDefinition definition, DishDefinition dish, CustomerState state, int tableIndex, float patienceRemaining)
        {
            Id = id;
            Definition = definition;
            Dish = dish;
            State = state;
            TableIndex = tableIndex;
            PatienceRemaining = patienceRemaining;
        }

        public int Id { get; }
        public CustomerDefinition Definition { get; }
        public DishDefinition Dish { get; }
        public CustomerState State { get; }
        // -1 khi chưa có bàn.
        public int TableIndex { get; }
        public float PatienceRemaining { get; }
    }

    public readonly struct WorkerSnapshot
    {
        public WorkerSnapshot(string characterId, StationRole role, int customerId)
        {
            CharacterId = characterId;
            Role = role;
            CustomerId = customerId;
        }

        public string CharacterId { get; }
        public StationRole Role { get; }
        // -1 khi rảnh.
        public int CustomerId { get; }
    }

    // Mô phỏng thuần: không biết Wallet, không biết tọa độ. View đọc Customers và Workers mỗi khung.
    // Thứ tự gọi RNG là hợp đồng (spec 4.3): constructor 1 lần; mỗi lần khách đến còn chỗ: loại, món, khoảng đến kế; hàng đầy: chỉ khoảng đến kế.
    public sealed class RestaurantSimulation : IIconicSeats
    {
        // Giữ chỗ cho khách iconic: một bàn mang đối tượng này không nhận khách thường (SeatWaiting tìm ô null).
        private readonly Customer _reserved = new();

        private const double Step = 0.1;
        // Dung sai so sánh thời gian: cộng dồn 0,1 nhiều lần không đúng tuyệt đối.
        private const double Epsilon = 1e-9;

        private sealed class Customer
        {
            public int Id;
            public CustomerDefinition Definition;
            public DishDefinition Dish;
            public CustomerState State;
            public int Table = -1;
            public double EatRemaining;
            // Đồng hồ kiên nhẫn đang chạy; khi bắt đầu ăn nó đặt lại đầy và đứng yên, nên đây cũng là đồng hồ 2.
            public double Patience;
            // Giây đã chờ từ lúc đến tới lúc bắt đầu ăn (không tính lúc ăn); để chấm Phục vụ nhanh.
            public double Waited;
            public bool Rated;
        }

        private sealed class Worker
        {
            public string CharacterId;
            public StationRole Role;
            public int Stat;
            public Customer Current;
            public double Remaining;
        }

        private readonly RestaurantConfig _config;
        private readonly Random _random;
        private readonly List<Customer> _customers = new();
        private readonly List<Customer> _tableQueue = new();
        private readonly List<Customer> _cookQueue = new();
        private readonly List<Customer> _serveQueue = new();
        private readonly List<Customer> _cashierQueue = new();
        private readonly List<Worker> _workers = new();
        private readonly List<CustomerSnapshot> _customerSnapshots = new();
        private readonly List<WorkerSnapshot> _workerSnapshots = new();

        private RestaurantProfile _profile;
        private bool _hasProfile;
        private Customer[] _tables = Array.Empty<Customer>();
        private double _accumulated;
        private double _arrivalTimer;
        private double _arrivalSlowdown = 1;
        // Khoảng đến đầu tiên bốc ở constructor, khi chưa có hồ sơ nên chưa biết hệ số; tính ở SetProfile đầu tiên.
        private double? _firstArrivalFraction;
        private int _nextCustomerId;
        private double _arrivalQuality = 1;
        private double _patienceQuality = 1;
        private double _coinBonus;

        public RestaurantSimulation(RestaurantConfig config, Random random)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            DrawFirstArrival();
        }

        public IReadOnlyList<CustomerSnapshot> Customers => _customerSnapshots;
        public IReadOnlyList<WorkerSnapshot> Workers => _workerSnapshots;
        public int Served { get; private set; }
        public int Abandoned { get; private set; }
        // Khách bị từ chối ở cửa vì hàng chờ bàn đầy (đã tính trong Abandoned).
        public int TurnedAway { get; private set; }

        // Thời tiết: khoảng cách giữa hai khách nhân lên ngần này (>= 1), có hiệu lực ngay giữa một khoảng chờ.
        public double ArrivalSlowdown
        {
            get => _arrivalSlowdown;
            set => _arrivalSlowdown = Math.Max(1, value);
        }

        // Hệ số theo điểm chất lượng (QualityEffect): nhân khoảng cách khách đến và kiên nhẫn của khách MỚI đến. Áp ngay cho khách đến kế tiếp.
        public double ArrivalQuality
        {
            get => _arrivalQuality;
            set => _arrivalQuality = value > 0 ? value : 1;
        }

        public double PatienceQuality
        {
            get => _patienceQuality;
            set => _patienceQuality = value > 0 ? value : 1;
        }

        // Bonus Coin mỗi khách theo chất lượng (0,10 = +10%); CustomerPaid báo số đã gồm bonus.
        public double CoinBonus
        {
            get => _coinBonus;
            set => _coinBonus = value > 0 ? value : 0;
        }

        public int FreeTables
        {
            get
            {
                if (!_hasProfile) return 0;
                var free = 0;
                for (var i = 0; i < Math.Min(_tables.Length, _profile.Tables); i++) if (_tables[i] == null) free++;
                return free;
            }
        }

        // Bàn trống đầu tiên cho khách iconic; -1 nếu hết. Khách thường đang xếp hàng sẽ không được ngồi vào bàn này.
        public int ReserveTable()
        {
            if (!_hasProfile) return -1;
            var free = Array.IndexOf(_tables, null, 0, Math.Min(_tables.Length, _profile.Tables));
            if (free >= 0) _tables[free] = _reserved;
            return free;
        }

        public void ReleaseTable(int index)
        {
            if (index >= 0 && index < _tables.Length && _tables[index] == _reserved) _tables[index] = null;
        }

        public Func<bool> ArrivalHook { get; set; }

        public event Action<int, long> CustomerPaid;

        // Một khách thường vừa vào hàng chờ bàn (không gồm iconic, sự kiện).
        public event Action CustomerArrived;

        // Chờ món / kiên nhẫn gốc, báo khi khách bắt đầu ăn hoặc bỏ đi vì hết kiên nhẫn (=1 trở lên).
        public event Action<double> ServeRated;

        public void SetProfile(RestaurantProfile profile)
        {
            _profile = profile;
            _hasProfile = true;
            if (_firstArrivalFraction.HasValue)
            {
                _arrivalTimer = ArrivalInterval(_firstArrivalFraction.Value);
                _firstArrivalFraction = null;
            }

            // Bàn đang có khách không biến mất khi số bàn giảm: mảng chỉ co tới bàn cuối còn người ngồi.
            var length = profile.Tables;
            for (var i = _tables.Length - 1; i >= profile.Tables; i--)
            {
                if (_tables[i] == null) continue;
                length = i + 1;
                break;
            }

            if (_tables.Length != length) Array.Resize(ref _tables, length);
            ReconcileWorkers(profile);
            RefreshSnapshots();
        }

        // Người vẫn còn ở cùng vai giữ việc; người bị rút đi hoặc vượt số ô thì việc của họ về ĐẦU hàng đợi của trạm, mất tiến độ.
        private void ReconcileWorkers(RestaurantProfile profile)
        {
            var previous = new List<Worker>(_workers);
            _workers.Clear();
            foreach (var role in new[] { StationRole.Cook, StationRole.Server, StationRole.Cashier })
            {
                foreach (var info in profile.Workers(role))
                {
                    var kept = previous.Find(w => w.Role == role && w.CharacterId == info.CharacterId);
                    if (kept != null)
                    {
                        previous.Remove(kept);
                        kept.Stat = info.Stat;
                        _workers.Add(kept);
                    }
                    else
                    {
                        _workers.Add(new Worker { CharacterId = info.CharacterId, Role = role, Stat = info.Stat });
                    }
                }
            }

            var insertAt = new int[3];
            foreach (var gone in previous)
            {
                if (gone.Current == null) continue;
                QueueOf(gone.Role).Insert(insertAt[(int)gone.Role]++, gone.Current);
                gone.Current.State = gone.Role switch
                {
                    StationRole.Cook => CustomerState.WaitingForCook,
                    StationRole.Server => CustomerState.WaitingForServer,
                    _ => CustomerState.WaitingForCashier,
                };
            }
        }

        // Sự cố: người của vai ngừng nhận việc mới và việc đang làm đóng băng tiến độ.
        public void Reset()
        {
            _customers.Clear();
            _tableQueue.Clear();
            _cookQueue.Clear();
            _serveQueue.Clear();
            _cashierQueue.Clear();
            Array.Clear(_tables, 0, _tables.Length);
            foreach (var worker in _workers) worker.Current = null;
            Served = 0;
            Abandoned = 0;
            TurnedAway = 0;
            _accumulated = 0;
            _arrivalSlowdown = 1;
            DrawFirstArrival();
            RefreshSnapshots();
        }

        private void DrawFirstArrival()
        {
            var fraction = 0.5 + _random.NextDouble();
            if (_hasProfile) _arrivalTimer = ArrivalInterval(fraction);
            else _firstArrivalFraction = fraction;
        }

        // Cộng dồn dt rồi chạy bước cố định 0,1 giây, nên kết quả không phụ thuộc tốc độ khung hình.
        public void Tick(float dt)
        {
            if (!_hasProfile) return;
            _accumulated += dt;
            while (_accumulated >= Step - 1e-6)
            {
                _accumulated -= Step;
                RunStep();
            }

            RefreshSnapshots();
        }

        private void RunStep()
        {
            // Kiên nhẫn và ăn chạy trước worker: khách vừa đổi trạng thái ở bước này không bị trừ giờ ngay trong chính bước đó.
            AdvancePatience();
            AdvanceEating();
            AdvanceWorkers();
            SeatWaiting();
            AdvanceArrivals();
            SeatWaiting();
            AssignWork();
        }

        private void AdvancePatience()
        {
            List<Customer> expired = null;
            foreach (var customer in _customers)
            {
                if (customer.State == CustomerState.Eating) continue;
                customer.Patience -= Step;
                customer.Waited += Step;
                if (customer.Patience <= Epsilon) (expired ??= new List<Customer>()).Add(customer);
            }

            if (expired == null) return;
            foreach (var customer in expired) Abandon(customer);
        }

        // Rời không trả tiền: việc đang làm bị huỷ ngay (người làm rảnh), nhả bàn, rời mọi hàng đợi.
        private void Abandon(Customer customer)
        {
            _tableQueue.Remove(customer);
            _cookQueue.Remove(customer);
            _serveQueue.Remove(customer);
            _cashierQueue.Remove(customer);
            foreach (var worker in _workers)
                if (worker.Current == customer) worker.Current = null;
            Remove(customer);
            Abandoned++;
            if (!customer.Rated) ServeRated.SafeInvoke(Math.Max(1.0, customer.Waited / customer.Definition.PatienceSeconds));
        }

        private void AdvanceWorkers()
        {
            foreach (var worker in _workers)
            {
                if (worker.Current == null) continue;
                worker.Remaining -= Step;
                if (worker.Remaining > Epsilon) continue;

                var customer = worker.Current;
                worker.Current = null;
                switch (worker.Role)
                {
                    case StationRole.Cook:
                        customer.State = CustomerState.WaitingForServer;
                        _serveQueue.Add(customer);
                        break;
                    case StationRole.Server:
                        customer.State = CustomerState.Eating;
                        customer.EatRemaining = _config.EatSeconds;
                        customer.Patience = customer.Definition.PatienceSeconds * _patienceQuality;
                        customer.Rated = true;
                        ServeRated.SafeInvoke(customer.Waited / customer.Definition.PatienceSeconds);
                        break;
                    default:
                        Pay(customer);
                        break;
                }
            }
        }

        private void AdvanceEating()
        {
            foreach (var customer in _customers)
            {
                if (customer.State != CustomerState.Eating) continue;
                customer.EatRemaining -= Step;
                if (customer.EatRemaining > Epsilon) continue;
                customer.State = CustomerState.WaitingForCashier;
                _cashierQueue.Add(customer);
            }
        }

        private void Pay(Customer customer)
        {
            var price = Math.Round(customer.Dish.BasePrice * (double)customer.Definition.PayMultiplier * _profile.PriceMultiplier * (1 + _coinBonus),
                MidpointRounding.AwayFromZero);
            var coins = Math.Max(1L, (long)price);
            Remove(customer);
            Served++;
            CustomerPaid.SafeInvoke(customer.Id, coins);
        }

        private void Remove(Customer customer)
        {
            if (customer.Table >= 0) _tables[customer.Table] = null;
            _customers.Remove(customer);
        }

        private void AdvanceArrivals()
        {
            _arrivalTimer -= Step / (_arrivalSlowdown * _arrivalQuality);
            while (_arrivalTimer <= Epsilon)
            {
                if (_tableQueue.Count >= _profile.MaxWaitingLine)
                {
                    Abandoned++;
                    TurnedAway++;
                }
                // Hook trả true khi lượt khách này thành iconic hoặc sự kiện (RestaurantService.RollArrival): không sinh khách thường.
                else if (ArrivalHook == null || !ArrivalHook()) Spawn();
                _arrivalTimer += ArrivalInterval(0.5 + _random.NextDouble());
            }
        }

        private void Spawn()
        {
            var customer = new Customer
            {
                Id = _nextCustomerId++,
                Definition = PickCustomer(),
                State = CustomerState.WaitingForTable,
            };
            customer.Patience = customer.Definition.PatienceSeconds * _patienceQuality;
            var dishes = _config.Dishes;
            var menu = Math.Clamp(_profile.MenuDishes, 1, dishes.Count);
            customer.Dish = dishes[Math.Min((int)(_random.NextDouble() * menu), menu - 1)];
            _customers.Add(customer);
            _tableQueue.Add(customer);
            CustomerArrived.SafeInvoke();
        }

        private CustomerDefinition PickCustomer()
        {
            var total = 0.0;
            foreach (var customer in _config.Customers) total += customer.SpawnWeight;
            var roll = _random.NextDouble() * total;
            var cumulative = 0.0;
            foreach (var customer in _config.Customers)
            {
                cumulative += customer.SpawnWeight;
                if (roll < cumulative) return customer;
            }

            return _config.Customers[_config.Customers.Count - 1];
        }

        private double ArrivalInterval(double fraction) =>
            _config.BaseArrivalInterval * _profile.ArrivalIntervalMultiplier * fraction;

        private void SeatWaiting()
        {
            while (_tableQueue.Count > 0)
            {
                var free = Array.IndexOf(_tables, null, 0, Math.Min(_tables.Length, _profile.Tables));
                if (free < 0) return;
                var customer = _tableQueue[0];
                _tableQueue.RemoveAt(0);
                _tables[free] = customer;
                customer.Table = free;
                // Hàng chờ chỉ tiêu thời gian chờ bàn: được xếp bàn thì kiên nhẫn và đồng hồ "chờ món" làm lại từ đầu (user chốt 2026-12-09).
                customer.Patience = customer.Definition.PatienceSeconds * _patienceQuality;
                customer.Waited = 0;
                // Đặt món tự động ngay khi ngồi xuống.
                customer.State = CustomerState.WaitingForCook;
                _cookQueue.Add(customer);
            }
        }

        private void AssignWork()
        {
            foreach (var worker in _workers)
            {
                if (worker.Current != null) continue;
                var queue = QueueOf(worker.Role);
                if (queue.Count == 0) continue;

                var customer = queue[0];
                queue.RemoveAt(0);
                worker.Current = customer;
                worker.Remaining = BaseSeconds(worker.Role, customer) * 100.0 / (100.0 + worker.Stat);
                customer.State = worker.Role switch
                {
                    StationRole.Cook => CustomerState.Cooking,
                    StationRole.Server => CustomerState.Serving,
                    _ => CustomerState.Paying,
                };
            }
        }

        private List<Customer> QueueOf(StationRole role) => role switch
        {
            StationRole.Cook => _cookQueue,
            StationRole.Server => _serveQueue,
            _ => _cashierQueue,
        };

        private double BaseSeconds(StationRole role, Customer customer) => role switch
        {
            StationRole.Cook => customer.Dish.CookSeconds,
            StationRole.Server => _config.ServeSeconds,
            _ => _config.CashierSeconds,
        } * _profile.TimeMultiplier(role);

        private void RefreshSnapshots()
        {
            _customerSnapshots.Clear();
            foreach (var customer in _customers)
                _customerSnapshots.Add(new CustomerSnapshot(customer.Id, customer.Definition, customer.Dish, customer.State, customer.Table, (float)customer.Patience));
            _workerSnapshots.Clear();
            foreach (var worker in _workers)
                _workerSnapshots.Add(new WorkerSnapshot(worker.CharacterId, worker.Role, worker.Current?.Id ?? -1));
        }
    }
}
