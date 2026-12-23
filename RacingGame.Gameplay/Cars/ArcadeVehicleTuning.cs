using System.Globalization;
using RacingGame.Gameplay.Components;

namespace RacingGame.Gameplay.Cars;

/// <summary>The tuning of the three cars in arcade mode, and its speed scale.</summary>
internal static class ArcadeVehicleTuning
{
    /// <summary>The world units per second of one mph shown to the player: the scale of the original.</summary>
    public const float UnitsPerSecondPerMph = VehicleSpeedCalibration.OriginalUnitsPerSecondPerMph;

    // The masses and accelerations of RacingGameOriginal/Core/GameScreens/CarSelection.cs:43-63.
    public static ArcadeVehicleTuningProfile Car1 { get; } = new(
        MassKilograms: 1015f,
        Acceleration: 2.125f,
        TurnRateRadiansPerSecond: 1.68f);

    public static ArcadeVehicleTuningProfile Car2 { get; } = new(
        MassKilograms: 1175f,
        Acceleration: 3.0f,
        TurnRateRadiansPerSecond: 1.60f);

    public static ArcadeVehicleTuningProfile Car3 { get; } = new(
        MassKilograms: 875f,
        Acceleration: 2.5f,
        TurnRateRadiansPerSecond: 1.88f);

    /// <summary>The line of the vehicle debug report.</summary>
    public static string BuildDebugLine(ArcadeVehicleTuningProfile arcade)
    {
        return $"ArcadeTuning: mass={arcade.MassKilograms.ToString("0.00", CultureInfo.InvariantCulture)} accel={arcade.Acceleration.ToString("0.000", CultureInfo.InvariantCulture)} maxUnits={arcade.MaxForwardSpeedUnitsPerSecond.ToString("0.00", CultureInfo.InvariantCulture)} turnRate={arcade.TurnRateRadiansPerSecond.ToString("0.000", CultureInfo.InvariantCulture)}";
    }
}

/// <param name="MassKilograms">The mass of the car in <see cref="OriginalLongitudinalModel"/>.</param>
/// <param name="Acceleration">The acceleration of the car in the units of <see cref="OriginalLongitudinalModel"/>.</param>
/// <param name="TurnRateRadiansPerSecond">The turn rate at full lock, before the steering sensitivity of the player.</param>
internal sealed record ArcadeVehicleTuningProfile(
    float MassKilograms,
    float Acceleration,
    float TurnRateRadiansPerSecond)
{
    public float MaxForwardSpeedUnitsPerSecond { get; init; }

    public ArcadeVehicleTuningProfile WithDerivedForwardSpeed(float targetTopSpeedMph)
    {
        return this with
        {
            MaxForwardSpeedUnitsPerSecond = VehicleSpeedCalibration.ComputeForwardSpeedUnitsPerSecond(targetTopSpeedMph, VehicleDrivingMode.Arcade),
        };
    }
}
