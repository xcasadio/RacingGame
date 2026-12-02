# ADR-0048: RacingGameCasaEngine draws the sun and its lens flare of the original

- **Status**: Proposed; tunnel cut superseded by ADR-0049
- **Date**: 2026-12-01
- **Source**: this chantier: `ai-agent/tasks/rgce-lens-flare-tasks.md` (decisions D1, D2 and D4; points P1 to P4, approved with the plan
  by the author on 2026-11-30; slice G4). The engine component is ADR-0261 of CasaEngine. The original's flare:
  `RacingGameOriginal/Core/Graphics/LensFlare.cs` (`DefaultSunPos` at lines 38-39, `flareTypes` at lines 164-222, `Render` at lines
  277-343), its tunnel cut: `RacingGameOriginal/Core/Tracks/Track.cs:1491-1494, 1514-1528` and `Core/Graphics/UIRenderer.cs:430-431`.

## Context

- The original draws its sun as a lens flare over the race: 17 sprites of 7 textures on the line from the sun to the centre of
  the screen, additive, with no occlusion. The sun is the camera position plus `DefaultSunPos = (2500, -22500, 15000)`
  in its Z-up space. Its intensity rises from 0 to 0.75 by 10 % of the gap per frame. The sun and the glow take that
  intensity; the other elements take its square times a fade at the screen edge.
- The original stops drawing the flare while the player's car is on a road segment of a tunnel; it tests the segment every
  10 frames. Its segment search follows the car at most 100 steps, so a car moved by its capture tools is not followed:
  its tunnel captures show the flare (open point O4 of the render fidelity plan).
- The port had no sun. CasaEngine now has `LensFlareComponent` (ADR-0261), and the seven textures are cooked as `Texture.*`
  assets with the sampler `LinearClamp` (slice G3).

## Decision

- **The sun** is an entity `Sun` of each race world, after `Light.Key`, with the policy `StaticDecoration`. Its root is a
  `LensFlareComponent`:
  - `CameraRelative`, at the local position `(2500, 15000, 22500)` (the original's axes `(x, z, -y)`);
  - `Size` 250 / 1024 and `EdgeFadeStart` 1 / 1.75 (the original's reference size and fade);
  - the 17 elements of `flareTypes` in their order, on the cooked `Texture.*` assets;
  - the original's steady intensity, without its rise (point P2): the sun and the glow at `Intensity` 0.75 and without fade,
    the other elements at 0.5625 (0.75 squared) with the fade; the component's `Intensity` is 1; the sun colour is white.
- **The tunnel cut** (point P1) is `RaceSunTunnelComponent`, a component of `RaceRoot` that saves nothing:
  - it computes the layout of the track from the assets of the `RaceTrackPhysicsComponent` of `RaceRoot`, and keeps its
    tunnel spans and its road profile;
  - it finds the car and the `Sun` entity by their names;
  - at every frame it samples the car's road segment from the segment it found last. When that segment is more than 30 m
    from the car, the car has been moved and it searches the whole road;
  - it sets the flare's `Intensity` to 0 when the segment is within a tunnel (both ends included, as `Track.IsTunnel`), to 1
    otherwise; without a car the flare stays on.
- The cooker writes the `Sun` entity in the three race worlds (662, 917 and 1758 entities) and compares the flare's settings
  and elements one by one in `--worlds --verify`.

## Consequences

- The flare is drawn where the original draws it. Bench slice `lf-g4` against `lf-g2` (the same state without the sun),
  measured by the frozen script `artifacts/original-race-camera/scripts/measure_flare.py`:
  - **Shape**: the light only grows (no channel of any pixel is lower), every changed pixel is in the boxes the original's
    formulas predict, and every view without a predicted flare is byte-identical.
  - **Box gap** (sum over the nine views where the original shows its flare): `linear` 199.4 to 166.3 (`nopost`) and 298.0 to
    255.0 (`full`); `legacy` 204.6 to 162.4 and 313.6 to 270.2.
  - **E**: it falls for the 15 views, the 18 chase views and the tunnels against `nopost` (`linear` 12.471 to 9.909). It rises
    for the tunnels against `full` (`linear` 14.744 to 15.700, `legacy` 15.171 to 16.999): `Advanced-tunnel` goes from 16.241
    to 19.168, because the original's `full` capture was taken while its flare was still rising (intensity 0.43), and the
    port draws the steady 0.75.
  - So the rule of point P3 does not hold on those two values, and the plan stops for the author's decision (open point O3 of
    the plan). This record stays Proposed until then.
- The tunnel cut is checked by a chase view on road point 680 of `Advanced`, inside the tunnel, where the sun falls in the
  image: that picture is the one without the sun, byte for byte. A witness view outside the tunnel shows the flare.
- The reference views and the tunnel views do not move the car, so the flare stays on in the tunnel views, as in the
  original's captures. The game drives the car into the tunnel and the flare goes off.
- Recooking the worlds also writes the key `picture_scale` (1, 1) of the cameras. The engine serializer writes that key
  since `remaster`'s engine; the worlds had not been recooked since then, and the value is the default, so nothing that is
  loaded changes.
- No occlusion, as in the original; no rise of the intensity; the flare is not in the menus (open point O2 of the plan).
