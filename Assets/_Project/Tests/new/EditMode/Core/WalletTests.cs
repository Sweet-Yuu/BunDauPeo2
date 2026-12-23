using System;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class WalletTests
    {
        private PlayerSave _save;
        private Wallet _wallet;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
        }

        [Test]
        public void Set_ChangesBalance_AndRaisesChanged()
        {
            var raised = 0;
            _wallet.Changed += () => raised++;
            _wallet.Grant(CurrencyType.Coin, 100);
            Assert.AreEqual(100, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Balance_IsStoredInSave()
        {
            _wallet.Set(CurrencyType.Coin, 5);
            Assert.AreEqual(5, new Wallet(_save).Get(CurrencyType.Coin));
        }

        // Coin và Gem do server giữ: chỉ ServerStateApplier ghi được; ví chỉ đọc và hỏi CanAfford.
        [Test]
        public void Wallet_AddCoin_Throws()
        {
            ServerStateApplier.Apply(_save, new ServerState { Gem = 100, Coin = 50 });
            var raised = 0;
            _wallet.Changed += () => raised++;

            Assert.Throws<ArgumentException>(() => _wallet.Add(CurrencyType.Gem, 1));
            Assert.Throws<ArgumentException>(() => _wallet.Add(CurrencyType.Coin, 1));
            Assert.Throws<ArgumentException>(() => _wallet.TrySpend(Coin(1)));
            Assert.Throws<ArgumentException>(() => _wallet.TrySpend(new CurrencyAmount(CurrencyType.Gem, 1)));
            Assert.Throws<ArgumentException>(() => _wallet.TrySpend(Coin(1), new CurrencyAmount(CurrencyType.Gem, 1)));
            Assert.Throws<ArgumentException>(() => _wallet.TrySpend(new CurrencyAmount(CurrencyType.Gem, 1000)), "also when it could not afford it");

            Assert.AreEqual((100L, 50L), (_wallet.Get(CurrencyType.Gem), _wallet.Get(CurrencyType.Coin)));
            Assert.AreEqual(0, raised);
            Assert.IsTrue(_wallet.CanAfford(new CurrencyAmount(CurrencyType.Gem, 100)), "reading and asking stay allowed");
            Assert.IsFalse(_wallet.CanAfford(new CurrencyAmount(CurrencyType.Gem, 101)));
        }

        // Coin quán chưa gửi: người chơi thấy ngay, số bản chép của server không đổi, không xuống dưới 0.
        [Test]
        public void PendingCoin_ShownInGet_NotStoredInSave_NeverBelowZero()
        {
            _wallet.Set(CurrencyType.Coin, 100);
            var raised = 0;
            _wallet.Changed += () => raised++;

            _wallet.AddPendingCoin(40);
            Assert.AreEqual((140L, 100L, 1), (_wallet.Get(CurrencyType.Coin), _save.Balances[0].Amount, raised));
            Assert.IsTrue(_wallet.CanAfford(Coin(140)));

            _wallet.AddPendingCoin(-200);
            Assert.AreEqual((0L, -160L), (_wallet.Get(CurrencyType.Coin), _wallet.PendingCoin));

            _wallet.ClearPendingCoin();
            Assert.AreEqual(100, _wallet.Get(CurrencyType.Coin));
        }

        private static CurrencyAmount Coin(long amount) => new(CurrencyType.Coin, amount);

        [Test]
        public void CanAfford_Enough_ReturnsTrue_WithoutChangingBalanceOrRaisingChanged()
        {
            _wallet.Grant(CurrencyType.Coin, 100);
            var raised = 0;
            _wallet.Changed += () => raised++;
            Assert.IsTrue(_wallet.CanAfford(Coin(30)));
            Assert.AreEqual(100, _wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(0, raised);
        }

        [Test]
        public void CanAfford_MissingOneCurrency_ReturnsFalse()
        {
            _wallet.Grant(CurrencyType.Coin, 100);
            Assert.IsFalse(_wallet.CanAfford(Coin(50), new CurrencyAmount(CurrencyType.Gem, 1)));
        }

        [Test]
        public void CanAfford_SameCurrencyLines_AreSummed()
        {
            _wallet.Grant(CurrencyType.Coin, 100);
            Assert.IsFalse(_wallet.CanAfford(Coin(60), Coin(60)));
            Assert.IsTrue(_wallet.CanAfford(Coin(40), Coin(60)));
        }

        [Test]
        public void CanAfford_NegativeLine_ReturnsFalse() => Assert.IsFalse(_wallet.CanAfford(Coin(-1)));

        [Test]
        public void CanAfford_NoCosts_ReturnsTrue() => Assert.IsTrue(_wallet.CanAfford());

        [Test]
        public void CanAfford_HugeLines_DoNotOverflow()
        {
            _wallet.Grant(CurrencyType.Coin, long.MaxValue);
            Assert.IsTrue(_wallet.CanAfford(Coin(long.MaxValue)));
            Assert.IsFalse(_wallet.CanAfford(Coin(long.MaxValue), Coin(long.MaxValue)));
        }
    }
}
