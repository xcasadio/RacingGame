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

/// <remarks>
/// The straight-line and turning values were fitted by <c>scripts/RgceDrivingBench</c>: the first against the figures of the
/// original, the second against the radius each car had at the same shown speed before the scale changed (ADR-0053). Forces are
/// in mass x world units per second squared.
/// </remarks>
/// <param name="ChassisMass">The mass; it also gives the static load of the wheels.</param>
/// <param name="MaxReverseSpeedUnitsPerSecond">The reverse drive stops at this speed: 131, 149 and 159 mph, as in the original.</param>
/// <param name="MaxDriveForce">The force of full throttle, multiplied by the gear and the torque curve.</param>
/// <param name="MaxReverseDriveForce">The force of the reverse throttle; it adds to the brake while the car still rolls forward.</param>
/// <param name="MaxBrakeForce">The brake at the top speed.</param>
/// <param name="BrakeForceAtRest">The brake near a stop. Between the two it follows the speed: the original brakes harder when fast.</param>
/// <param name="RollingResistanceForce">The constant resistance without throttle.</param>
/// <param name="LongitudinalDamping">The resistance of the wheels, per unit of speed; the tyres carry it.</param>
/// <param name="LateralGrip">The sideways force of the tyres per unit of sideways speed, before their limit: the sharpness of a turn.</param>
/// <param name="SuspensionSpringStrength">The spring; its compression adds to the load of a wheel, and so to its grip.</param>
/// <param name="SuspensionDamperStrength">The damper of that spring.</param>
/// <param name="TireGripScale">The largest force of a tyre per unit of load, drive, brake and turn together: the radius at the limit.</param>
/// <param name="LinearDrag">The resistance of the air, per second.</param>
/// <param name="AngularDrag">The fading of the yaw rate, per second: more of it widens every turn.</param>
/// <param name="ChassisYawInertia">The resistance to a change of the yaw rate.</param>
/// <param name="OrientationStabilization">The pace, per second, at which the body lines up with the road.</param>
/// <param name="RideHeightCorrection">The pace, per second, at which the body returns to its height over the road.</param>
/// <param name="FallbackForwardAcceleration">Used with the three next values only when no wheel finds the road.</param>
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
