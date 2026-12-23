using System.Globalization;
using RacingGame.Gameplay.Components;

namespace RacingGame.Gameplay.Cars;

/// <summary>The tuning of the three cars in arcade mode, and its speed scale.</summary>
internal static class ArcadeVehicleTuning
{
    /// <summary>The world units per second of one mph shown to the player.</summary>
    public const float UnitsPerSecondPerMph = 36f / 275f;

    public static ArcadeVehicleTuningProfile Car1 { get; } = new(
        ForwardAcceleration: 18.5f,
        ReverseAcceleration: 13.0f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        TurnRateRadiansPerSecond: 1.68f,
        IdleDeceleration: 17.5f);

    public static ArcadeVehicleTuningProfile Car2 { get; } = new(
        ForwardAcceleration: 24.0f,
        ReverseAcceleration: 15.0f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        TurnRateRadiansPerSecond: 1.60f,
        IdleDeceleration: 19.0f);

    public static ArcadeVehicleTuningProfile Car3 { get; } = new(
        ForwardAcceleration: 21.0f,
        ReverseAcceleration: 14.5f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        TurnRateRadiansPerSecond: 1.88f,
        IdleDeceleration: 16.5f);

    /// <summary>The line of the vehicle debug report.</summary>
    public static string BuildDebugLine(ArcadeVehicleTuningProfile arcade)
    {
        return $"ArcadeTuning: accel={arcade.ForwardAcceleration.ToString("0.00", CultureInfo.InvariantCulture)} reverseAccel={arcade.ReverseAcceleration.ToString("0.00", CultureInfo.InvariantCulture)} maxUnits={arcade.MaxForwardSpeedUnitsPerSecond.ToString("0.00", CultureInfo.InvariantCulture)} idleDecel={arcade.IdleDeceleration.ToString("0.00", CultureInfo.InvariantCulture)} turnRate={arcade.TurnRateRadiansPerSecond.ToString("0.00", CultureInfo.InvariantCulture)}";
    }
}

internal sealed record ArcadeVehicleTuningProfile(
    float ForwardAcceleration,
    float ReverseAcceleration,
    float MaxReverseSpeedUnitsPerSecond,
    float TurnRateRadiansPerSecond,
    float IdleDeceleration)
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
