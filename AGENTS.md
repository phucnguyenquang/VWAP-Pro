# Repository Guidelines

## Project Structure & Module Organization

- `VWAPPro/VWAPPro.algo.cs` implements the cTrader indicator, parameters, chart outputs, and tick-volume integration.
- `VWAPPro/VwapCore.cs` contains platform-independent VWAP mathematics, anchor clocks, and output policies. Keep calculation logic here so it remains unit-testable.
- `VWAPPro.Tests/` contains xUnit tests and links `VwapCore.cs` directly into the test project.
- `VWAP Indicator.rtf` is the authoritative Pine Script v6 specification; `README.md` documents porting differences and usage.
- `bin/` and `obj/` contain generated build artifacts. Do not edit or commit them. There is no separate assets directory.

## Build, Test, and Development Commands

Use a .NET SDK capable of targeting `net6.0`. Run from the repository root:

```bash
dotnet test VWAPPro.Tests/VWAPPro.Tests.csproj -c Release
dotnet build VWAPPro/VWAPPro.csproj -c Release
```

The first command restores dependencies and runs unit tests; the second builds the indicator and produces `VWAPPro/bin/Release/net6.0/VWAP-Pro.algo`. Import that package into cTrader and attach it to a chart for manual testing. Keep `AlgoPublish` disabled so builds do not overwrite installed indicators.

## Coding Style & Naming Conventions

Follow existing C# style: four-space indentation, braces on separate lines, explicit `using` directives, and block-scoped namespaces. Use PascalCase for types, methods, and properties; camelCase for parameters and locals; and `_camelCase` for private fields. No formatter or lint configuration is provided. The indicator project lists compile files explicitly; register any new source file in its `.csproj`.

## Testing Guidelines

Use xUnit `[Fact]` or `[Theory]` tests in `*Tests.cs`, with descriptive PascalCase names such as `AdvanceReturnsSinglePriceWithZeroDeviation`. Add regression coverage for changed behavior, including invalid inputs, zero volume, anchor boundaries, and offsets where relevant. No numeric coverage threshold is configured.

Preserve volume-weighted population variance and repeated-bar calculation behavior. For rendering changes, compare against Pine on equivalent data and settings; record feed differences because cTrader uses tick volume.

## Commit & Pull Request Guidelines

Use concise imperative commit subjects, for example `Fix weekly anchor reset`. PRs should describe the behavior change, reference relevant issues, report build/test results, and include chart screenshots for visual changes. Update `README.md` when parameters or porting limitations change.
