using System;
using NUnit.Framework;

namespace MMOincr.Economy.Tests
{
    public sealed class MarketEngineTests
    {
        private class Account : IMarketAccount
        {
            public int Gold = 1000;
            public int Stock = 10;
            public bool BlockCredit;
            public bool TryPurchase(string id, int quantity, int cost)
            {
                if (Gold < cost) return false;
                Gold -= cost; Stock += quantity; return true;
            }
            public bool TryReserveSale(string id, int quantity)
            {
                if (Stock < quantity) return false;
                Stock -= quantity; return true;
            }
            public bool TryCreditSale(int proceeds)
            {
                if (BlockCredit) return false;
                Gold += proceeds; return true;
            }
        }

        private static MarketProduct[] Products() => new[] { new MarketProduct("ore", 20, 5) };
        private static MarketEngine Engine() => new MarketEngine(Products(), seed: 42);

        [Test] public void QuoteIsStableAndSpreadPreventsInstantProfit()
        {
            var a = Engine(); var b = Engine();
            Assert.That(a.TryQuote("ore", out var x), Is.True);
            Assert.That(b.TryQuote("ore", out var y), Is.True);
            Assert.That(x.BuyPrice, Is.EqualTo(y.BuyPrice));
            Assert.That(x.SellPrice, Is.EqualTo(y.SellPrice));
            Assert.That(x.BuyPrice, Is.GreaterThan(x.SellPrice));
            Assert.That(x.Available, Is.EqualTo(5));
        }

        [Test] public void PurchaseConsumesGoldAndMarketSupplyExactlyOnce()
        {
            var market = Engine(); var account = new Account();
            market.TryQuote("ore", out var quote);
            Assert.That(market.TryBuy(quote, 3, account), Is.True);
            Assert.That(account.Gold, Is.EqualTo(1000 - 3 * quote.BuyPrice));
            Assert.That(account.Stock, Is.EqualTo(13));
            Assert.That(market.TryBuy(quote, 3, account), Is.False);
            market.TryQuote("ore", out var current);
            Assert.That(current.Available, Is.EqualTo(2));
        }

        [Test] public void InsufficientFundsAndInvalidQuantityNeverMutateState()
        {
            var market = Engine(); var account = new Account { Gold = 0 };
            market.TryQuote("ore", out var quote);
            Assert.That(market.TryBuy(quote, 1, account), Is.False);
            Assert.That(market.TryBuy(quote, -1, account), Is.False);
            Assert.That(market.TryListSale(quote, 11, 10, account), Is.False);
            Assert.That(account.Stock, Is.EqualTo(10));
            Assert.That(market.PendingSaleCount, Is.Zero);
            market.TryQuote("ore", out var current);
            Assert.That(current.Available, Is.EqualTo(5));
        }

        [Test] public void SaleReservesStockThenPaysOnlyOnceAfterGameTimeDelay()
        {
            var market = Engine(); var account = new Account();
            market.TryQuote("ore", out var quote);
            Assert.That(market.TryListSale(quote, 2, 15, account), Is.True);
            Assert.That(account.Stock, Is.EqualTo(8));
            Assert.That(account.Gold, Is.EqualTo(1000));
            market.AdvanceTo(14);
            Assert.That(market.SettleDueSales(account), Is.Zero);
            market.AdvanceTo(15);
            Assert.That(market.SettleDueSales(account), Is.EqualTo(1));
            Assert.That(account.Gold, Is.EqualTo(1000 + 2 * quote.SellPrice));
            Assert.That(market.SettleDueSales(account), Is.Zero);
        }

        [Test] public void HourChangeRestocksAndInvalidatesOldQuote()
        {
            var market = Engine(); var account = new Account();
            market.TryQuote("ore", out var quote);
            Assert.That(market.TryBuy(quote, 5, account), Is.True);
            market.AdvanceTo(59);
            market.TryQuote("ore", out var before);
            Assert.That(before.Available, Is.Zero);
            market.AdvanceTo(60);
            Assert.That(market.TryBuy(quote, 1, account), Is.False);
            market.TryQuote("ore", out var after);
            Assert.That(after.Available, Is.EqualTo(5));
            Assert.That(after.Period, Is.EqualTo(1));
        }

        [Test] public void SnapshotPreservesSupplyPendingSalesAndPrices()
        {
            var market = Engine(); var account = new Account();
            market.TryQuote("ore", out var quote);
            market.TryBuy(quote, 1, account);
            market.TryListSale(quote, 1, 10, account);
            var restored = MarketEngine.Restore(Products(), market.Capture());
            restored.TryQuote("ore", out var after);
            Assert.That(after.Available, Is.EqualTo(4));
            Assert.That(after.SellPrice, Is.EqualTo(quote.SellPrice));
            Assert.That(restored.PendingSaleCount, Is.EqualTo(1));
            restored.AdvanceTo(10);
            Assert.That(restored.SettleDueSales(account), Is.EqualTo(1));
            Assert.That(restored.SettleDueSales(account), Is.Zero);
        }

        [Test] public void FailedCreditKeepsOrderPending()
        {
            var market = Engine(); var account = new Account { BlockCredit = true };
            market.TryQuote("ore", out var quote);
            market.TryListSale(quote, 1, 1, account);
            market.AdvanceTo(1);
            Assert.That(market.SettleDueSales(account), Is.Zero);
            Assert.That(market.PendingSaleCount, Is.EqualTo(1));
            account.BlockCredit = false;
            Assert.That(market.SettleDueSales(account), Is.EqualTo(1));
        }

        [Test] public void InvalidTimeAndUnknownItemsAreRejected()
        {
            var market = Engine();
            Assert.That(market.TryQuote("unknown", out _), Is.False);
            Assert.That(market.TryQuote(null, out _), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => market.AdvanceTo(-1));
        }
    }
}
