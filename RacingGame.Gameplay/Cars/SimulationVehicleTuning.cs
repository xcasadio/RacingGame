using System.Globalization;
using RacingGame.Gameplay.Components;

namespace RacingGame.Gameplay.Cars;

/// <summary>The tuning of the three cars in simulation mode, and its speed scale.</summary>
internal static class SimulationVehicleTuning
{
    /// <summary>The world units per second of one mph shown to the player: the scale of the original.</summary>
    public const float UnitsPerSecondPerMph = VehicleSpeedCalibration.OriginalUnitsPerSecondPerMph;

    public static SimulationVehicleTuningProfile Car1 { get; } = new(
        ChassisMass: 1015f,
        MaxReverseSpeedUnitsPerSecond: 39.6f,
        MaxDriveForce: 8900f,
        MaxReverseDriveForce: 7800f,
        MaxBrakeForce: 32800f,
        BrakeForceAtRest: 4000f,
        RollingResistanceForce: 65f,
        LongitudinalDamping: 5f,
        LateralGrip: 10770f,
        SuspensionSpringStrength: 27000f,
        SuspensionDamperStrength: 3400f,
        TireGripScale: 6.11f,
        LinearDrag: 0.075f,
        AngularDrag: 6.15f,
        ChassisYawInertia: 2860f,
        OrientationStabilization: 17.5f,
        RideHeightCorrection: 20.1f,
        FallbackForwardAcceleration: 9.2f,
        FallbackReverseAcceleration: 7.6f,
        FallbackIdleDeceleration: 4.0f,
        FallbackSteeringRateRadiansPerSecond: 0.56f);

    public static SimulationVehicleTuningProfile Car2 { get; } = new(
        ChassisMass: 1175f,
        MaxReverseSpeedUnitsPerSecond: 44.9f,
        MaxDriveForce: 11800f,
        MaxReverseDriveForce: 10700f,
        MaxBrakeForce: 35000f,
        BrakeForceAtRest: 6700f,
        RollingResistanceForce: 75f,
        LongitudinalDamping: 8f,
        LateralGrip: 10860f,
        SuspensionSpringStrength: 30000f,
        SuspensionDamperStrength: 3800f,
        TireGripScale: 6.71f,
        LinearDrag: 0.074f,
        AngularDrag: 7.83f,
        ChassisYawInertia: 3480f,
        OrientationStabilization: 19.2f,
        RideHeightCorrection: 21.4f,
        FallbackForwardAcceleration: 10.9f,
        FallbackReverseAcceleration: 9.0f,
        FallbackIdleDeceleration: 3.9f,
        FallbackSteeringRateRadiansPerSecond: 0.52f);

    public static SimulationVehicleTuningProfile Car3 { get; } = new(
        ChassisMass: 875f,
        MaxReverseSpeedUnitsPerSecond: 48.2f,
        MaxDriveForce: 9200f,
        MaxReverseDriveForce: 8600f,
        MaxBrakeForce: 22700f,
        BrakeForceAtRest: 5400f,
        RollingResistanceForce: 60f,
        LongitudinalDamping: 20f,
        LateralGrip: 9120f,
        SuspensionSpringStrength: 25500f,
        SuspensionDamperStrength: 3250f,
        TireGripScale: 6.82f,
        LinearDrag: 0.024f,
        AngularDrag: 5.29f,
        ChassisYawInertia: 2550f,
        OrientationStabilization: 17.9f,
        RideHeightCorrection: 19.7f,
        FallbackForwardAcceleration: 11.9f,
        FallbackReverseAcceleration: 9.9f,
        FallbackIdleDeceleration: 3.1f,
        FallbackSteeringRateRadiansPerSecond: 0.62f);

    /// <summary>The line of the vehicle debug report.</summary>
    public static string BuildDebugLine(SimulationVehicleTuningProfile simulation)
    {
        return $"SimulationTuning: mass={simulation.ChassisMass.ToString("0.00", CultureInfo.InvariantCulture)} maxUnits={simulation.MaxForwardSpeedUnitsPerSecond.ToString("0.00", CultureInfo.InvariantCulture)} maxDrive={simulation.MaxDriveForce.ToString("0.00", CultureInfo.InvariantCulture)} reverseDrive={simulation.MaxReverseDriveForce.ToString("0.00", CultureInfo.InvariantCulture)} brake={simulation.MaxBrakeForce.ToString("0.00", CultureInfo.InvariantCulture)} longDamp={simulation.LongitudinalDamping.ToString("0.00", CultureInfo.InvariantCulture)} linearDrag={simulation.LinearDrag.ToString("0.000", CultureInfo.InvariantCulture)} lateralGrip={simulation.LateralGrip.ToString("0.00", CultureInfo.InvariantCulture)} tireGripScale={simulation.TireGripScale.ToString("0.00", CultureInfo.InvariantCulture)}";
    }
}

internal sealed record SimulationVehicleTuningProfile(
    float ChassisMass,
    float MaxReverseSpeedUnitsPerSecond,
    float MaxDriveForce,
    float MaxReverseDriveForce,
    float MaxBrakeForce,
    float BrakeForceAtRest,
    float RollingResistanceForce,
    float LongitudinalDamping,
    float LateralGrip,
    float SuspensionSpringStrength,
    float SuspensionDamperStrength,
    float TireGripScale,
    float LinearDrag,
    float AngularDrag,
    float ChassisYawInertia,
    float OrientationStabilization,
    float RideHeightCorrection,
    float FallbackForwardAcceleration,
    float FallbackReverseAcceleration,
    float FallbackIdleDeceleration,
    float FallbackSteeringRateRadiansPerSecond)
{
    public float MaxForwardSpeedUnitsPerSecond { get; init; }

    public SimulationVehicleTuningProfile WithDerivedForwardSpeed(float targetTopSpeedMph)
    {
        return this with
        {
            MaxForwardSpeedUnitsPerSecond = VehicleSpeedCalibration.ComputeForwardSpeedUnitsPerSecond(targetTopSpeedMph, VehicleDrivingMode.Simulation),
        };
    }
}
