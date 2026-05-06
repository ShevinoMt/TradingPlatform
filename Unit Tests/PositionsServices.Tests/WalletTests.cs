using FinancialPositions.Wallet.Core.Entities;

namespace PositionsServices.Tests
{
    public class WalletTests
    {
        [Fact]
        public void TryLock_WithSufficientBalance_MovesAvailableToLocked()
        {
            var w = new Wallet { AvailableBalance = 1000m };
            var ok = w.TryLock(300m);
            Assert.True(ok);
            Assert.Equal(700m, w.AvailableBalance);
            Assert.Equal(300m, w.LockedBalance);
        }

        [Fact]
        public void TryLock_WithInsufficientBalance_Fails()
        {
            var w = new Wallet { AvailableBalance = 100m };
            var ok = w.TryLock(101m);
            Assert.False(ok);
            Assert.Equal(100m, w.AvailableBalance);
            Assert.Equal(0m, w.LockedBalance);
        }

        [Fact]
        public void Unlock_RestoresPreviouslyLockedFunds()
        {
            var w = new Wallet { AvailableBalance = 700m, LockedBalance = 300m };
            w.Unlock(300m);
            Assert.Equal(1000m, w.AvailableBalance);
            Assert.Equal(0m, w.LockedBalance);
        }

        [Fact]
        public void Unlock_NeverGoesBelowZeroLocked()
        {
            var w = new Wallet { AvailableBalance = 700m, LockedBalance = 100m };
            w.Unlock(500m);
            Assert.Equal(800m, w.AvailableBalance);
            Assert.Equal(0m, w.LockedBalance);
        }

        [Fact]
        public void ConfirmDebit_RefundsDifferenceWhenActualLessThanLocked()
        {
            var w = new Wallet { AvailableBalance = 700m, LockedBalance = 300m };
            w.ConfirmDebit(lockedAmount: 300m, actualAmount: 250m);
            Assert.Equal(750m, w.AvailableBalance);
            Assert.Equal(0m, w.LockedBalance);
        }

        [Fact]
        public void ConfirmDebit_FullDebitWhenActualEqualsLocked()
        {
            var w = new Wallet { AvailableBalance = 700m, LockedBalance = 300m };
            w.ConfirmDebit(lockedAmount: 300m, actualAmount: 300m);
            Assert.Equal(700m, w.AvailableBalance);
            Assert.Equal(0m, w.LockedBalance);
        }
    }
}
