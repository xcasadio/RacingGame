# ADR-0052: The race camera keeps its standstill distance in reverse

- **Status**: Accepted
- **Date**: 2026-12-23
- **Source**: this chantier, `openspec/changes/fix-code-reading-defects/design.md` (decision 2; the author's answer of 2026-12-23)

## Context

The chase distance is d = (4.25 + 9.75 · speed / top speed) · view distance (ADR-0047). In the original the speed is signed (`RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1218-1220`), so the camera comes closer in reverse. In the port `CurrentSpeedMph` has no sign (`VehicleSpeedCalibration.ConvertSpeedUnitsToDisplayMph`), so the camera moved away in reverse, as it does going forward. At the port's top reverse speed in arcade mode, 12 units per second, the signed formula would put the eye 0.5 to 1.0 m behind the centre of the car and 2.8 m above it: a view that looks 40 to 60 degrees down, from almost above the car.

## Decision

- While the car moves backwards the speed ratio is 0: the camera keeps the distance it has at standstill, about 3.8 m behind the car at view distance 1. This departs from the original on purpose.
- `RaceCarStateComponent.IsReversing` carries the direction, from the signed speed of the vehicle telemetry. `CurrentSpeedMph` stays unsigned.

## Consequences

- The view in reverse stays readable; it is not the original's.
- The distance is continuous when the speed goes through 0, and the smoothing of ADR-0047 is unchanged.
- The HUD and the car audits, which read `CurrentSpeedMph`, do not change.
- This completes ADR-0047, whose other parts stand.
