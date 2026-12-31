using System;
using System.Collections.Generic;

namespace MMOincr.Economy
{
    // Independent of Unity UI and the current inventory implementation.
    // The adapter must either commit each operation in full or return false without mutation.
    public interface IMarketAccount
    {
        bool TryPurchase(string itemId, int quantity, int totalCost);
        bool TryReserveSale(string itemId, int quantity);
        bool TryCreditSale(int proceeds);
    }

    [Serializable]
    public sealed class MarketProduct
    {
        public string Id;
        public int BasePrice;
        public int SupplyPerHour;
        public MarketProduct(string id, int basePrice, int supplyPerHour)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Item ID required.", nameof(id));
            if (basePrice <= 0 || basePrice > 1000000) throw new ArgumentOutOfRangeException(nameof(basePrice));
            if (supplyPerHour <= 0) throw new ArgumentOutOfRangeException(nameof(supplyPerHour));
            Id = id;
            BasePrice = basePrice;
            SupplyPerHour = supplyPerHour;
        }
    }

    public readonly struct MarketQuote
    {
        public readonly string ItemId;
        public readonly long Period;
        public readonly int BuyPrice;
        public readonly int SellPrice;
        public readonly int Available;
        public MarketQuote(string itemId, long period, int buyPrice, int sellPrice, int available)
        {
            ItemId = itemId; Period = period; BuyPrice = buyPrice;
            SellPrice = sellPrice; Available = available;
        }
    }

    [Serializable]
    public sealed class PendingSale
    {
        public string ItemId;
        public int Quantity;
        public int Proceeds;
        public long DueGameMinute;
    }

    [Serializable]
    public sealed class MarketStock
    {
        public string ItemId;
        public int Remaining;
    }

    [Serializable]
    public sealed class MarketSnapshot
    {
        public int Seed;
        public long GameMinute;
        public List<MarketStock> Stock = new List<MarketStock>();
        public List<PendingSale> PendingSales = new List<PendingSale>();
    }

    public sealed class MarketEngine
    {
        public const int MinutesPerPeriod = 60;
        private readonly Dictionary<string, MarketProduct> catalog =
            new Dictionary<string, MarketProduct>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> stock =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<PendingSale> pending = new List<PendingSale>();
        private readonly int seed;
        private bool inTransaction;
        public long GameMinute { get; private set; }
        public int PendingSaleCount => pending.Count;
        private long Period => GameMinute / MinutesPerPeriod;

        public MarketEngine(IEnumerable<MarketProduct> products, int seed, long gameMinute = 0)
        {
            if (products == null) throw new ArgumentNullException(nameof(products));
            if (gameMinute < 0) throw new ArgumentOutOfRangeException(nameof(gameMinute));
            foreach (var p in products)
            {
                if (p == null) throw new ArgumentException("Null market product.");
                // Copy and validate so later Inspector/input mutations cannot invalidate prices.
                var copy = new MarketProduct(p.Id, p.BasePrice, p.SupplyPerHour);
                catalog.Add(copy.Id, copy);
                stock.Add(copy.Id, copy.SupplyPerHour);
            }
            this.seed = seed;
            GameMinute = gameMinute;
        }

        // Stable across sessions, machines and save/load, unlike string.GetHashCode().
        private uint Hash(string itemId, long period)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)seed;
                foreach (char c in itemId) h = (h ^ c) * 16777619u;
                h = (h ^ (uint)period) * 16777619u;
                h = (h ^ (uint)(period >> 32)) * 16777619u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                return h;
            }
        }

        public bool TryQuote(string itemId, out MarketQuote quote)
        {
            quote = default;
            if (itemId == null || !catalog.TryGetValue(itemId, out var item)) return false;
            // Prototype parameters: +/-20% reference price; 15% bid/ask spread on each side.
            int factor = 80 + (int)(Hash(itemId, Period) % 41u);
            int referencePrice = Math.Max(1, (int)(((long)item.BasePrice * factor + 50) / 100));
            int buy = Math.Max(2, (referencePrice * 115 + 99) / 100);
            int sell = Math.Max(1, referencePrice * 85 / 100);
            quote = new MarketQuote(itemId, Period, buy, sell, stock[itemId]);
            return true;
        }

        // Prices and supply are derived from simulation time, never wall-clock time.
        // On pause this method is called with the same game minute.
        public void AdvanceTo(long gameMinute)
        {
            if (inTransaction) throw new InvalidOperationException("Cannot advance during a market operation.");
            if (gameMinute < GameMinute) throw new ArgumentOutOfRangeException(nameof(gameMinute));
            long oldPeriod = Period;
            GameMinute = gameMinute;
            if (Period == oldPeriod) return;
            foreach (var p in catalog.Values) stock[p.Id] = p.SupplyPerHour;
        }

        public bool TryBuy(MarketQuote displayed, int quantity, IMarketAccount account)
        {
            if (inTransaction || account == null || quantity <= 0 || !TryQuote(displayed.ItemId, out var current)) return false;
            if (displayed.Period != current.Period || displayed.BuyPrice != current.BuyPrice ||
                quantity > current.Available) return false;
            long total = (long)current.BuyPrice * quantity;
            if (total > int.MaxValue) return false;
            inTransaction = true;
            try
            {
                if (!account.TryPurchase(current.ItemId, quantity, (int)total)) return false;
                stock[current.ItemId] -= quantity;
                return true;
            }
            finally { inTransaction = false; }
        }

        // Debits stock immediately, locks quoted proceeds, pays only after the configured delay.
        public bool TryListSale(MarketQuote displayed, int quantity, int delayGameMinutes, IMarketAccount account)
        {
            if (inTransaction || account == null || quantity <= 0 || delayGameMinutes <= 0 ||
                !TryQuote(displayed.ItemId, out var current)) return false;
            if (displayed.Period != current.Period || displayed.SellPrice != current.SellPrice) return false;
            long proceeds = (long)current.SellPrice * quantity;
            if (proceeds > int.MaxValue || GameMinute > long.MaxValue - delayGameMinutes) return false;
            var sale = new PendingSale
            {
                ItemId = current.ItemId, Quantity = quantity,
                Proceeds = (int)proceeds, DueGameMinute = GameMinute + delayGameMinutes
            };
            inTransaction = true;
            try
            {
                if (!account.TryReserveSale(current.ItemId, quantity)) return false;
                pending.Add(sale);
                return true;
            }
            finally { inTransaction = false; }
        }

        public int SettleDueSales(IMarketAccount account)
        {
            if (inTransaction || account == null) return 0;
            int settled = 0;
            inTransaction = true;
            try
            {
                // Failed credits remain pending for a later tick.
                for (int i = 0; i < pending.Count;)
                {
                    var sale = pending[i];
                    if (sale.DueGameMinute <= GameMinute && account.TryCreditSale(sale.Proceeds))
                    {
                        pending.RemoveAt(i);
                        settled++;
                    }
                    else i++;
                }
                return settled;
            }
            finally { inTransaction = false; }
        }

        public MarketSnapshot Capture()
        {
            if (inTransaction) throw new InvalidOperationException("Cannot save during a market operation.");
            var result = new MarketSnapshot { Seed = seed, GameMinute = GameMinute };
            foreach (var pair in stock)
                result.Stock.Add(new MarketStock { ItemId = pair.Key, Remaining = pair.Value });
            foreach (var sale in pending)
                result.PendingSales.Add(CopySale(sale));
            return result;
        }

        public static MarketEngine Restore(IEnumerable<MarketProduct> products, MarketSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Stock == null || snapshot.PendingSales == null)
                throw new ArgumentException("Invalid market snapshot.", nameof(snapshot));
            var engine = new MarketEngine(products, snapshot.Seed, snapshot.GameMinute);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in snapshot.Stock)
            {
                if (entry == null || entry.ItemId == null ||
                    !engine.catalog.TryGetValue(entry.ItemId, out var product) ||
                    !seen.Add(entry.ItemId) || entry.Remaining < 0 || entry.Remaining > product.SupplyPerHour)
                    throw new ArgumentException("Invalid stock entry.", nameof(snapshot));
                engine.stock[entry.ItemId] = entry.Remaining;
            }
            if (seen.Count != engine.catalog.Count)
                throw new ArgumentException("Incomplete stock snapshot.", nameof(snapshot));
            foreach (var sale in snapshot.PendingSales)
            {
                if (sale == null || sale.ItemId == null || !engine.catalog.ContainsKey(sale.ItemId) ||
                    sale.Quantity <= 0 || sale.Proceeds <= 0 || sale.DueGameMinute < 0)
                    throw new ArgumentException("Invalid pending sale.", nameof(snapshot));
                engine.pending.Add(CopySale(sale));
            }
            return engine;
        }

        private static PendingSale CopySale(PendingSale source) => new PendingSale
        {
            ItemId = source.ItemId, Quantity = source.Quantity,
            Proceeds = source.Proceeds, DueGameMinute = source.DueGameMinute
        };
    }
}
