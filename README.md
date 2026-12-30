# TapX Stabilizer

An OpenTabletDriver filter for osu! tapX players whose cursor jumps when the pen taps. It holds the cursor still for a moment when the pen touches down or lifts. Real aim movement ends the hold early.

Built for OpenTabletDriver 0.6.7. It has passed simulated-input tests but hasn't been tried on a real tablet yet.

## Build

You need the .NET 8 SDK or newer.

    dotnet build -c Release TapXStabilizer

The DLL ends up in `TapXStabilizer/bin/Release/net8.0/`.

## Install

In OpenTabletDriver, open the Plugin Manager, choose "Install plugin..." and select `TapXStabilizer.dll`. Then enable the filter in the Filters tab and save.

## Settings

| Setting | Default | What it does |
|---|---|---|
| Tap hold time | 25 ms | Longest freeze after touching down |
| Lift hold time | 15 ms | Longest freeze after lifting |
| Release distance | 1 mm | Movement that ends a freeze early |
| Blend time | 10 ms | Glide back to the pen position |
| Contact threshold | 0% | Pressure needed to count as touching |

Small aim movements can be delayed by up to the hold time. Lower it if aim feels sticky.

## License

WTFPL v2. See `LICENSE`. Provided as is, with no warranty.
