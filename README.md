# VWAPPro for cTrader

`VWAP Indicator.rtf` is the authoritative Pine Script v6 specification. The
cTrader port targets XAU, FX, and CFD charts using cTrader tick volume and the
timeframe of the chart where the indicator is attached.

## Build and test

```bash
dotnet test VWAPPro.Tests/VWAPPro.Tests.csproj
dotnet build VWAPPro/VWAPPro.csproj
```

The build creates `VWAP-Pro.algo` under `VWAPPro/bin/<configuration>/net6.0/`.
`AlgoPublish` is disabled, so compilation does not install or overwrite an
indicator in the user's cTrader sources directory.

## Porting notes

- TradingView Earnings, Dividends, Splits, and alternate calculation-timeframe
  anchors are intentionally excluded.
- cTrader tick volume is used in place of the source vendor's `volume`; values
  can therefore differ when TradingView and cTrader use different data feeds.
- The anchor time zone and reset hour are configurable. UTC midnight is the
  default. An evening reset labels the new session by its ending date, so a New
  York 17:00 reset starts Monday's trading day on Sunday evening.
- Positive plot offsets are preserved across available cTrader bars, but native
  indicator outputs cannot project values beyond the current final chart bar.
- Compilation and unit tests do not replace visual comparison against the Pine
  indicator on equivalent XAUUSD data and settings.
