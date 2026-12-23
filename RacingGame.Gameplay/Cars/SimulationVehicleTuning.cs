using System.Globalization;
using RacingGame.Gameplay.Components;

namespace RacingGame.Gameplay.Cars;

/// <summary>The tuning of the three cars in simulation mode, and its speed scale.</summary>
internal static class SimulationVehicleTuning
{
    /// <summary>The world units per second of one mph shown to the player.</summary>
    public const float UnitsPerSecondPerMph = 38f / 275f;

    public static SimulationVehicleTuningProfile Car1 { get; } = new(
        ChassisMass: 1015f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        MaxDriveForce: 7400f,
        MaxReverseDriveForce: 4000f,
        MaxBrakeForce: 8900f,
        RollingResistanceForce: 65f,
        LongitudinalDamping: 12f,
        LateralGrip: 2550f,
        SuspensionSpringStrength: 27000f,
        SuspensionDamperStrength: 3400f,
        TireGripScale: 1.08f,
        LinearDrag: 0.12f,
        AngularDrag: 3.05f,
        ChassisYawInertia: 2860f,
        OrientationStabilization: 8.0f,
        RideHeightCorrection: 9.2f,
        FallbackForwardAcceleration: 11.5f,
        FallbackReverseAcceleration: 9.0f,
        FallbackIdleDeceleration: 13.0f,
        FallbackSteeringRateRadiansPerSecond: 0.56f);

    public static SimulationVehicleTuningProfile Car2 { get; } = new(
        ChassisMass: 1175f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        MaxDriveForce: 8450f,
        MaxReverseDriveForce: 4600f,
        MaxBrakeForce: 9600f,
        RollingResistanceForce: 75f,
        LongitudinalDamping: 8f,
        LateralGrip: 2500f,
        SuspensionSpringStrength: 30000f,
        SuspensionDamperStrength: 3800f,
        TireGripScale: 1.05f,
        LinearDrag: 0.13f,
        AngularDrag: 3.35f,
        ChassisYawInertia: 3480f,
        OrientationStabilization: 8.8f,
        RideHeightCorrection: 9.8f,
        FallbackForwardAcceleration: 12.5f,
        FallbackReverseAcceleration: 9.5f,
        FallbackIdleDeceleration: 14.0f,
        FallbackSteeringRateRadiansPerSecond: 0.52f);

    public static SimulationVehicleTuningProfile Car3 { get; } = new(
        ChassisMass: 875f,
        MaxReverseSpeedUnitsPerSecond: 12f,
        MaxDriveForce: 7800f,
        MaxReverseDriveForce: 4300f,
        MaxBrakeForce: 9000f,
        RollingResistanceForce: 60f,
        LongitudinalDamping: 70f,
        LateralGrip: 3250f,
        SuspensionSpringStrength: 25500f,
        SuspensionDamperStrength: 3250f,
        TireGripScale: 1.22f,
        LinearDrag: 0.11f,
        AngularDrag: 2.95f,
        ChassisYawInertia: 2550f,
        OrientationStabilization: 8.2f,
        RideHeightCorrection: 9.0f,
        FallbackForwardAcceleration: 12.0f,
        FallbackReverseAcceleration: 9.2f,
        FallbackIdleDeceleration: 12.5f,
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
