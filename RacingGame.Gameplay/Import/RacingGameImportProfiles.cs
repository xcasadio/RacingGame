using CasaEngine.Framework.Assets.Loaders;

namespace RacingGame.Gameplay.Import;

/// <summary>
/// Central bootstrap point for game-side import profiles.
/// The asset cooker (scripts/RgceAssetCooker) takes the profile from here to read the glTF models, so the project can
/// replace the implementation without touching CasaEngine itself. The game loads the cooked assets and does not use it.
/// </summary>
internal static class RacingGameImportProfiles
{
    public static ILegacyMaterialImportProfile LegacyMaterialProfile { get; } = new RacingGameLegacyMaterialImportProfile();
}