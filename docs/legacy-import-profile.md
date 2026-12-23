# Legacy Import Profile

This workspace keeps project-specific legacy material interpretation out of CasaEngine while still preserving compatibility with RacingGame content.

## Engine side

- `CasaEngine.Framework.Assets.Loaders.ILegacyMaterialImportProfile` is the neutral extension point for reinterpreting preserved legacy import metadata.
- `NeutralLegacyMaterialImportProfile` is the default fallback. It only consumes explicit metadata already present on imported materials.
- `LegacyImportedMaterialPresentationResolver` is the shared generic mapping from imported hints to render-ready presentation data used by both the editor import path and the RacingGame runtime compatibility path.
- `EditorAssetImportService.ReadStaticModel(...)` (the import read, with no asset written, CasaEngine ADR-0320) and `EditorAssetImportService.ImportFile(...)` both accept an optional legacy import profile. They read glTF with the runtime reader `GltfRiggedModelReader` and convert it to a static model (CasaEngine ADR-0298, which removed `GltfStaticModelReader`).
- The engine only reads glTF models: CasaEngine removed its runtime Assimp importer (`StaticModelImporter`), and its glTF reader does not read the legacy `.x` `EffectInstance` metadata.

## RacingGame converted models

- The legacy `.x` models of `RacingGame/Content/Models` are converted once by `scripts/LegacyModelGltfConverter` (see its README) into `RacingGameCasaEngine/Content/Models/*.gltf` and `*.bin`, with their `.tga` textures converted to `RacingGameCasaEngine/Content/Textures/*.png`.
- The converter stores the legacy material metadata in the glTF material `extras`: `legacyMaterial` (diffuse, specular, emissive, shininess) and `legacyEffect` (raw `EffectInstance`: file, dwords, floats, strings).
- `scripts/RgceAssetCooker/LegacyGltfModelReader.cs` reads a converted model with `EditorAssetImportService.ReadStaticModel`, restores the legacy metadata from the `extras` with the rules of the old importer, then applies the legacy import profile. It lives in the asset cooker: the game loads the cooked `.staticModel` and `.material` assets, never the glTF files, and its runtime does not reference the editor services (ADR-0050).

## RacingGame import profile

- `RacingGame.Gameplay/Import/RacingGameImportProfiles.cs` exposes the project-owned profile instance.
- `RacingGame.Gameplay/Import/RacingGameLegacyMaterialImportProfile.cs` owns the RacingGame-specific rules:
  - exact `LegacyTechniqueIndex` reflection mapping,
  - `Sign` / `Banner` / `Windmill` bright-ambient conventions,
  - `Alpha` / `Palm` / `Leave` / `Ast` / `plants` alpha-cutout conventions.
- `scripts/RgceAssetCooker` cooks the converted models through `LegacyGltfModelReader` with that profile (see its README).
- `scripts/RgceAssetCooker/LegacyImportProfileVerifier.cs` is the bounded regression harness for representative assets, run by the cooker option `--verify-legacy-import-profile`.

## Isolation guarantees

- CasaEngine preserves raw legacy metadata such as effect path, technique index, reflection textures, and imported hints.
- CasaEngine does not hardcode RacingGame asset-name heuristics or RacingGame-specific technique tables.
- CasaEngine only applies generic consequences of imported hints:
  - alpha-cutout queue, alpha cutoff, and cull-none behavior,
  - bright ambient floor,
  - ambient and emissive color clamping.
- Any future game-specific naming convention or technique interpretation must stay in a project-owned profile, not in `CasaEngine/CasaEngine/**` or `CasaEngine/CasaEngine.EditorServices/**`.

## How to plug another game profile

1. Implement `ILegacyMaterialImportProfile` inside the game project.
2. Expose it from a project bootstrap class similar to `RacingGameImportProfiles`.
3. Pass it to `EditorAssetImportService.ReadStaticModel(...)` (or to a project reader that restores the legacy metadata first, like `LegacyGltfModelReader`) and `EditorAssetImportService.ImportFile(...)` where legacy content is imported.
4. Add a bounded verifier on representative assets before deleting any compatibility fallback.

## Bounded verification

```powershell
dotnet build scripts/RgceAssetCooker/RgceAssetCooker.csproj -c Debug
scripts/RgceAssetCooker/bin/Debug/net9.0-windows/RgceAssetCooker.exe --verify-legacy-import-profile
$LASTEXITCODE
```

Expected result: `0`.