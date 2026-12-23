using Microsoft.Xna.Framework;
using Color = Microsoft.Xna.Framework.Color;
using RacingGame.Gameplay.Components;

namespace RacingGame.Gameplay.Cars;

internal sealed class CarPerformanceProfile
{
    public CarPerformanceProfile(
        string id,
        string name,
        string summary,
        Color accentColor,
        float targetTopSpeedMph,
        float legacyMassKilograms,
        float legacyMaxAccelerationPerSecond,
        VehicleTransmissionDefinition transmissionDefinition,
        VehicleWheelDefinition[] wheelDefinitions,
        ArcadeVehicleTuningProfile arcade,
        SimulationVehicleTuningProfile simulation)
    {
        Id = id;
        Name = name;
        Summary = summary;
        AccentColor = accentColor;
        TargetTopSpeedMph = targetTopSpeedMph;
        LegacyMassKilograms = legacyMassKilograms;
        LegacyMaxAccelerationPerSecond = legacyMaxAccelerationPerSecond;
        TransmissionDefinition = transmissionDefinition;
        WheelDefinitions = wheelDefinitions;
        Arcade = arcade.WithDerivedForwardSpeed(targetTopSpeedMph);
        Simulation = simulation.WithDerivedForwardSpeed(targetTopSpeedMph);
    }

    public string Id { get; }

    public string Name { get; }

    public string Summary { get; }

    public Color AccentColor { get; }

    public float TargetTopSpeedMph { get; }

    public float LegacyMassKilograms { get; }

    public float LegacyMaxAccelerationPerSecond { get; }

    public VehicleTransmissionDefinition TransmissionDefinition { get; }

    public VehicleWheelDefinition[] WheelDefinitions { get; }

    public ArcadeVehicleTuningProfile Arcade { get; }

    public SimulationVehicleTuningProfile Simulation { get; }
}

internal static class VehicleSpeedCalibration
{
    /// <summary>
    /// The world units per second of one mph in the original game, about 0.30206 (ADR-0053): it shows
    /// <c>speed * 1.609344 * 3.6</c> mph and moves the car by <c>speed * 1.75</c> units per second.
    /// </summary>
    public const float OriginalUnitsPerSecondPerMph = 1.75f / (1.609344f * 3.6f);

    public static float ComputeForwardSpeedUnitsPerSecond(float targetTopSpeedMph, VehicleDrivingMode drivingMode)
    {
        if (targetTopSpeedMph <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(targetTopSpeedMph));
        }

        return targetTopSpeedMph * GetForwardSpeedUnitsPerMph(drivingMode);
    }

    public static float ConvertSpeedUnitsToDisplayMph(float speedUnitsPerSecond, VehicleDrivingMode drivingMode)
    {
        float unitsPerMph = GetForwardSpeedUnitsPerMph(drivingMode);
        return unitsPerMph <= 0.0001f
            ? 0f
            : Math.Abs(speedUnitsPerSecond) / unitsPerMph;
    }

    private static float GetForwardSpeedUnitsPerMph(VehicleDrivingMode drivingMode)
    {
        return drivingMode == VehicleDrivingMode.Simulation
            ? SimulationVehicleTuning.UnitsPerSecondPerMph
            : ArcadeVehicleTuning.UnitsPerSecondPerMph;
    }
}