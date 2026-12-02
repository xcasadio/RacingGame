# ADR-0049: RacingGameCasaEngine occludes the sun's lens flare instead of cutting it in tunnels

- **Status**: Proposed
- **Date**: 2026-12-02
- **Source**: this chantier: `ai-agent/tasks/rgce-lens-flare-tasks.md` (decisions D7 to D10, points P6 to P8, slices G7 and G8); the
  author's answers of 2026-12-02 to open point O3 ("Occlusion moteur") and to the four questions on the technique ("Requête
  d'occlusion GPU", "Le retirer", "Fondu réglable", "Non, à activer"). The engine side is ADR-0187 of CasaEngine. The
  original's commented-out occlusion call: `RacingGameOriginal/Core/Graphics/LensFlare.cs:292-295`; its smoothing: `:296`.

## Context

- ADR-0048 draws the sun's lens flare of the original and turns it off while the player's car is on a road segment of a tunnel
  (`RaceSunTunnelComponent`), as the original does. The original's flare has no occlusion: it shows through the scenery.
- The bench's tunnel views (`artifacts/pbr-handover/s3/ref-tunnel/views.json`) pose only the camera
  (`RacingGameCasaEngine/Bootstrap/ReferenceViewCaptureValidator.cs`); the car stays on the start grid, so the cut did not apply
  and the flare showed under the roof of the tunnel, in the port as in the original's captures. The rule of slice G4 failed on
  the E of the tunnels against `full` for that reason (open point O3).
- The author asked that no flare be seen in a tunnel, since the sky is not visible there, and chose an occlusion in the engine.
  CasaEngine now occludes a `LensFlareComponent` whose `Occlusion` is set, with GPU occlusion queries (ADR-0187); it is off by
  default.

## Decision

- The `Sun` entity's `LensFlareComponent` sets `Occlusion` to true, `OcclusionSize` to 0.2 (the `ScreenFlareSize / 5` of the
  original's commented-out call) and `OcclusionFadeSpeed` to 6.3 per second (about 10 % of the gap per frame at 60 frames per
  second, the original's smoothing). The last two are the engine's defaults; the worlds hold only the key `occlusion`.
- `RaceSunTunnelComponent` is removed from the game and from `RaceRoot`: the roof of a tunnel hides the sun, so the flare goes
  out there, whatever pose the capture tools give.
- The cooker compares the three occlusion settings in `--worlds --verify`.

## Consequences

- Bench slice `lf-g8` against `lf-g2` (no sun) and `lf-g7` (the flare without occlusion), measured by the frozen script
  `artifacts/original-race-camera/scripts/measure_occlusion.py`:
  - every pixel of every picture is between the one without the sun and the one with the unoccluded flare;
  - the two tunnel views and the chase view inside the tunnel of `Advanced` (road point 680) are byte-identical to the
    pictures without the sun; the E of the tunnels returns to its value without the sun (linear `full` 14.744, legacy `full`
    15.171), below the values of G4 (15.700, 16.999);
  - the flare stays where the sun is visible: `Advanced-sector-20` unchanged against `lf-g7`; on the witness chase view
    (road point 434) it is still drawn, partly faded;
  - the passes `-a` and `-b` are byte-identical, the track audit included.
- The flare is now hidden by the scenery, which the original's flare goes through: `Beginner-sector-20` (palms),
  `Advanced-start`, the chase views `Beginner-chase-sector-20` and `-50` and `Advanced-chase-start`, and nine audit pictures
  lose all or part of it. The E of those sets rises slightly against `lf-g7` (15 views linear `full` 28.329 to 28.360, chases
  linear `full` 31.825 to 31.973) and stays below its value without the sun; noted, not compensated.
- The flare fades in and out over a fraction of a second when the sun passes behind the scenery; it is read one or two frames
  late (ADR-0187).
- The track audit photographs 250 ms after its pose, before the fade ends (open point O4 of the plan, for the author at G5).
