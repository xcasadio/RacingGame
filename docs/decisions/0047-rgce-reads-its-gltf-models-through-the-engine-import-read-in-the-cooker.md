# ADR-0047: RacingGameCasaEngine reads its glTF models through the engine's import read, in the cooker

- **Status**: Accepted
- **Date**: 2026-12-14
- **Source**: this chantier: `ai-agent/tasks/rgce-engine-single-gltf-reader-tasks.md` (decisions D1 to D4 of the author, 2026-12-14); CasaEngine ADR-0298 and ADR-0320

## Context

- CasaEngine removed `GltfStaticModelReader` (engine commit `1848d5708`, ADR-0298): one glTF reader, `GltfRiggedModelReader`, serves the runtime and the editor, and the editor import converts its output to a static model.
- `RacingGame.Gameplay/Import/LegacyGltfModelReader.cs` read the converted RacingGame models with `GltfStaticModelReader`, then restored the legacy metadata of the glTF `extras` and applied the RacingGame import profile. Its only callers were tooling: the asset cooker `scripts/RgceAssetCooker` (`CookPlan.cs`) and the `--verify-legacy-import-profile` mode of the game executable (`LegacyImportProfileVerifier`). The game itself loads the cooked `.staticModel` and `.material` assets.
- The cooker references `CasaEngine.EditorServices`; the game runtime (`RacingGame.Gameplay`, `RacingGameCasaEngine`) does not.

## Decision

- The game reads its glTF models through the engine's single reader: `LegacyGltfModelReader` calls `EditorAssetImportService.ReadStaticModel` (CasaEngine ADR-0320), not a copy of the removed reader.
- `LegacyGltfModelReader` and `LegacyImportProfileVerifier` move to `scripts/RgceAssetCooker`. The game executable loses `--verify-legacy-import-profile`; the cooker gets the option of the same name. The game runtime keeps no reference to the editor services.
- The change is accepted only if the cooked assets stay byte-identical to those cooked before it.

## Consequences

- No second glTF reader to keep in step with the engine; a change of the engine's import conversion shows up as a cooked byte that changes on the next cook.
- The legacy import profile check runs from the cooker (`RgceAssetCooker --verify-legacy-import-profile`), on the `Content` folder given by `--content`, not on the game's build folder.
- Plans and documents written before 2026-12-14 that cite `GltfStaticModelReader` or the executable mode describe the former state and are not rewritten.
