# ADR-0047: RacingGameCasaEngine follows the race camera of the original

- **Status**: Proposed
- **Date**: 2026-11-30
- **Source**: this chantier: `ai-agent/tasks/rgce-original-race-camera-tasks.md`. The author's decisions D1 to D5 of 2026-11-23 are at lines 56-60. Points P2 to P7, which the author's approval of the plan ("Approuvé AUTO") validates, are at lines 67-72. P11 is at line 76. The open points O4, O5 and O6 are at lines 339-341; O4 and O6 were closed by the author on 2026-11-23 and 2026-11-30.

## Context

These facts were verified in the plan and the code:

- **The original's projection** has a vertical field of view of π/2, a near plane at 0.5 and a far plane at 1750 (`RacingGameOriginal/Core/Graphics/BaseGame.cs:46-48`). Before this chantier the port used π/4 and the engine's default planes.
- **The original's chase camera** (`RacingGameOriginal/Core/GameLogic/ChaseCamera.cs`, `CarPhysics.UpdateCarMatrixAndCamera` in `Core/GameLogic/CarPhysics.cs`):
  - It aims at `L = carPos + carUp · 2`.
  - Its eye lies behind the car, at a distance `d = (4.25 + 9.75 · speed / maxSpeed) · viewDistance`.
  - It smooths the look vector by 0.9 per frame.
  - During the first 5 s of a race, a timer `ZoomInTime` makes the camera descend from far above the car.
  - At the finish, `Core/GameLogic/Player.cs:115-117` orbits the car at 30 m and 20 m high, one turn every 2593 · 2π ms.
- **The port's countdown is 3 s.** The original's descent lasts 5000 ms.
- **The car frames differ.** The port's car at rest on the grid has the original's position, but its orientation differs by 6.7 to 13.4 mrad. The port keeps the road direction; the original keeps the road up (O5).
- **The engine's shadow pass** read alpha masks through the sampler left by the previous draw. A camera that sees the palms from far above in the first frames then changed the palm leaves of later views. This was found while validating the new camera (O6) and fixed in the engine (`61b7a99b7`, T2.3a).

## Decision

- **Projection** (D1, P2): the race camera, built by `RaceWorldTemplates.CreateCameraEntity`, takes the original's field of view π/2, then the far plane 1750, then the near plane 0.5 (in that order: the near plane is clamped against the far plane). The four worlds are recooked with these values.
- **Chase** (D1, P3, P4, P5): `ChaseCameraRigComponent` follows the original's formulas.
  - The smoothing of 0.9 per frame becomes `exp(-k · dt)` with `k = 60 · ln(1/0.9)`, the same at 60 frames per second and independent of the frame rate.
  - The original's `carPos`, `carUp` and `carDir` are the position, up and forward of the root of the port's car.
  - `speed / maxSpeed` is `CurrentSpeedMph / TargetTopSpeedMph`.
  - The view distance starts at 1. It is bounded to [0.4, 1.8] outside the countdown and changed with the original's keys and the mouse wheel.
- **Start descent** (D2, P6): the original's descent is replayed over the port's 3 s countdown, with `Z = 5000 · R / 3`, where `R` is the remaining countdown time. It uses the original's branches: it is pinned while `Z ≥ 3000`, smoothed while `Z > 1500`, and becomes the normal chase below that.
- **Finish** (D3, P7): the original's orbit, converted by `(x, z, −y)`: `eye = carPos + (0, 20, 5) + RotY(angle) · (30, 0, 0)`, aiming at `carPos` with up `carUp`. The angle starts at 0 at the finish and advances by 1/2593 radian per millisecond.
- **Not taken**: the original's collision effects (shake, approach on the rails) are left for later (D4, O1).
- **Car frame**: the chase follows the port's car (O4, closed by the author on 2026-11-23). The orientation difference with the original's car is left for later (O5).
- **Reference**: the images that change were measured and shown, and the author adopted the new bench reference `c1` (D5, T3.2, 2026-11-30).

## Consequences

- **Pose of the camera.** On the 18 chase and descent views, the angles are within 0.16 mrad of the original. The eye is within 3.2 mm on the chase views. On the descent views it is at 9.5 mm (Beginner) and 6.2 mm (Expert), because the original's car direction is not of unit length at those starts (O5).
- **Images.** The mean image difference against the original on these views drops from 51.8 to 17.9 (`nopost`).
- **Front-end world.** The front-end world shares the camera constructor, so it gets the same projection. It draws nothing in 3D.
- **What changes in the bench.** Only the race screens (`ui-race-hud`, `ui-pause`, `ui-race-finished`) and the chase audit pictures change. The reference views, tunnels, screens without a race, export and car audits are unchanged on the fixed engine (R3 against `r5f`).
- **Dependency on the engine.** The result depends on the engine fix of the shadow pass (`61b7a99b7`). That commit must reach the engine's `main` before this work is merged.
- **Deferred.** The original keeps the view distance from one race to the next in the same process; the port keeps it in the component, which is recreated with each world. The collision effects (O1) and the car orientation (O5) stay open.
