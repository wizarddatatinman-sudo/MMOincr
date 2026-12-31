# MMOincr — Market foundations (MMOIN-23)

This isolated C# domain module targets Unity 2022.3 and can be integrated after synchronizing the more recent local prototype. It does not modify existing scenes, assets or systems.

## Integration contract

- Build the eligible product catalogue from stable item IDs, base prices and configurable supply.
- Instantiate MarketEngine and advance it using the absolute GameClock time in **whole simulated minutes** (including previous days). Call SettleDueSales on ticks.
- Implement IMarketAccount via the existing inventory and gold systems: each method is atomic, rejects insufficient funds/stock and must not mutate on failure. Enforce a single execution path and prevent event callbacks from re-entering the market engine.
- Market UI displays current quotes, refreshes after each transaction and period change, and uses the displayed quote to prevent stale-price transactions.
- Persist Capture() alongside the player state and Restore() before settling pending sales on the next tick.
- Price fluctuations, spread, stock and delay are provisional gameplay parameters. No actual currency or online trading.
- Run the EditMode tests with Unity Test Runner before integration. Actual scene, compile and PlayMode validation are not performed by this commit.

## Current limitations

This module does not add a scene or UI, does not replace the original tradeSystem, and is not connected to the existing inventory or GameClock. Future work: adapter, UI, data assets, UI/PlayMode tests, tuning and build.
