# RgceDrivingBench

Drives the cars of RacingGameCasaEngine without a window and measures them by their displacement in the world, never by the speed they show. It runs the game's own solvers (`RacingGame.Gameplay`) on a flat straight road and on the three tracks, for the three cars and both driving modes. The scale and the driving rules are those of ADR-0053: one mph shown is 1.75 / (1.609344 x 3.6) = 0.30206 world units per second.

## Usage

```
dotnet run --project scripts/RgceDrivingBench -- [--report-only] [--out <file>] [--content <Content folder>] [--only <section>,...]
```

- `--report-only`: records the measurements and exits 0 even when a target is missed.
- `--out`: also writes the report to this file. Nothing else is written, and no player setting is read.
- `--content`: the `Content` folder of the game; by default the one of the repository. It reads the catalogue and the track data there.
- `--only`: some of the sections below, separated by commas.

Exit codes: `0` when every target is met, `1` when one is missed (each is named on the error output), `2` on bad arguments or when `Content` is not found.

The report has no date: two runs of the same code on the same machine give the same bytes. To judge a change, compare the reports before and after it.

## Sections

| `--only` | What it measures |
|---|---|
| `straight` | Acceleration, top speed, braking, coasting and reverse; the shown speed, the wheels and the revolution counter against the displacement |
| `turn` | Turn rate and radius; the car keeps its heading after a touch of the steering; the steering on an open road, also after a hit on a rail |
| `rail` | Hits on a guard rail at 20, 50 and 90 degrees at top speed: the car never goes through and can free itself |
| `slide` | Speed and nose of the car after a hit at a small angle, on both sides, at 30, 60 and 144 steps per second; reverse, and steering held into the rail; the turn of the car profile audit of the game, which meets a rail |
| `cadence` | The same run at 30, 60 and 144 frames per second, and one frame of half a second before a rail |
| `line` | The passage of the start line in both directions, a parked car at 20 places of each track, and a digest of the road surface |
| `race` | A whole race on each track with a simple autopilot |

## Targets

`BenchTargets.cs` holds the targets and their tolerances. The straight line and the guard rails come from the formulas of the original game (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs`), computed outside the code of the game. The radii of the simulation mode are those the car had at the same shown speed before ADR-0053. Do not change a target to make a run pass.

## Limits

- The bench gives the car its position, its heading and the road segment it stands on. The game places it at `PlayerStart` and lets it find the road.
- It has no camera, no sound and no display: the look of the wheels and the feel of the driving are judged in the game.
- The game always advances by 1/60 s. The other rates show how much the driving depends on the step.
