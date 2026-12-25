using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;

namespace BunDauPeo.Tests
{
    // CafeService nối với server giả chạy luật thật; giờ server do test đặt, giờ máy lấy qua ServerTime như trong game.
    internal sealed class CafeRig
    {
        public readonly GameData Data = CafeTestData.Data();
        public readonly PlayerSave Save = new();
        public DateTime Now;

        public CafeRig(int day)
        {
            Now = CafeTestData.At(day, 12, 0);
            Server = new LocalGameServer(() => Now, Data);
            Server.SignInAsync().Sync();
            Server.BootstrapAsync().Sync();
            Wallet = new Wallet(Save);
            Gate = new CommandGate(_ => new TaskCompletionSource<bool>().Task);
            Cafe = new CafeService(Save, Data, Wallet, Server, Gate, Apply, () => Now, 15f);
            Gate.AlreadyDone += state => Apply(state);
        }

        public LocalGameServer Server { get; }
        public Wallet Wallet { get; }
        public CommandGate Gate { get; }
        public CafeService Cafe { get; }

        // Như GameSession.ApplyServerState.
        public bool Apply(ServerState state)
        {
            ServerStateApplier.Apply(Save, state);
            Wallet.NotifyChanged();
            Cafe.Rebuild();
            return true;
        }

        public void Seed(Action<ServerState> change)
        {
            change(Server.State);
            Apply(Server.State);
        }
    }
}
