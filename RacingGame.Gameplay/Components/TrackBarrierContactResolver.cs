using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Entities;
using RacingGame.Gameplay.Track;

namespace RacingGame.Gameplay.Components;

/// <summary>
/// The contact of a car with the guard rails, for both driving modes: where the car may be, how hard it hits and on which
/// side. Each solver applies the result to its own speed.
/// </summary>
internal static class TrackBarrierContactResolver
{
    // The original pushes the car a few hundredths of a unit off the rail at each contact, so that it touches again in the next
    // 1/60 s only above some sideways speed. Below this one, in world units per second, the friction fades with it.
    private const float FullFrictionSidewaysSpeed = 3f;

    public static TrackBarrierContact Resolve(RaceTrackPhysicsComponent trackPhysics, RaceTrackSurfaceSample surface, Vector3 movementForward)
    {
        Vector3 carForward = VehicleDynamicsMath.ProjectDirectionOntoSurface(movementForward, surface.Up, surface.Forward);
        Vector3 carRight = Vector3.Cross(surface.Up, carForward);
        carRight = VehicleDynamicsMath.NormalizeOrFallback(carRight, surface.Right);

        float halfCarWidth = RaceCarEntityFactory.CollisionWidth * 0.5f;
        float halfCarLength = RaceCarEntityFactory.CollisionLength * 0.5f;
        float lateralExtent =
            Math.Abs(Vector3.Dot(carRight, surface.Right)) * halfCarWidth +
            Math.Abs(Vector3.Dot(carForward, surface.Right)) * halfCarLength;

        float roadCenterHalfWidth = Math.Max(0f, surface.HalfWidth - lateralExtent);
        float guardRailHalfWidth = Math.Max(0f, surface.HalfWidth - trackPhysics.GuardRailInset);
        float barrierCenterHalfWidth = Math.Max(0f, guardRailHalfWidth - lateralExtent);
        float resolvedCenterHalfWidth = Math.Max(0f, barrierCenterHalfWidth - trackPhysics.BarrierContactMargin);
        bool touchedBarrier = Math.Abs(surface.LateralOffset) > resolvedCenterHalfWidth;
        bool outsideRoadBounds = Math.Abs(surface.LateralOffset) > roadCenterHalfWidth;

        float resolvedLateralOffset = Math.Clamp(surface.LateralOffset, -resolvedCenterHalfWidth, resolvedCenterHalfWidth);
        Vector3 barrierNormal = Vector3.Zero;
        float impactStrength = 0f;
        float angleToRail = 0f;
        bool isFrontCorner = false;

        if (touchedBarrier)
        {
            barrierNormal = surface.LateralOffset >= 0f ? -surface.Right : surface.Right;
            barrierNormal = VehicleDynamicsMath.NormalizeOrFallback(barrierNormal, surface.Right);
            float noseTowardRoad = Math.Clamp(Vector3.Dot(carForward, barrierNormal), -1f, 1f);
            impactStrength = Math.Abs(noseTowardRoad);
            isFrontCorner = noseTowardRoad < 0f;

            // carRight is on the left of the car: a positive turn moves the nose toward it.
            angleToRail = -MathF.Asin(noseTowardRoad) * (Vector3.Dot(carRight, barrierNormal) >= 0f ? 1f : -1f);
        }

        return new TrackBarrierContact(
            resolvedLateralOffset,
            barrierCenterHalfWidth,
            roadCenterHalfWidth,
            lateralExtent,
            touchedBarrier,
            outsideRoadBounds,
            barrierNormal,
            impactStrength,
            angleToRail,
            isFrontCorner);
    }

    /// <summary>
    /// The share of the speed that a slide along the rail leaves after <paramref name="elapsedTime"/> seconds: 0.93 per 1/60 s for
    /// the front corner and 0.96 for the rear one, as in the original (<c>CarPhysics.cs:980-992</c>).
    /// </summary>
    /// <param name="velocity">The velocity of the car, which moves into the rail.</param>
    public static float ComputeSlideSpeedFactor(RaceTrackPhysicsComponent trackPhysics, TrackBarrierContact contact, Vector3 velocity, float elapsedTime)
    {
        float retainFactor = Math.Clamp(contact.IsFrontCorner ? trackPhysics.EdgeSpeedRetainFactor : trackPhysics.BarrierGlancingSpeedRetainFactor, 0f, 1f);
        float contactShare = Math.Clamp(-Vector3.Dot(velocity, contact.BarrierNormal) / FullFrictionSidewaysSpeed, 0f, 1f);
        return MathF.Pow(retainFactor, Math.Max(0f, elapsedTime * 60f) * contactShare);
    }
}

internal readonly struct TrackBarrierContact(
    float resolvedLateralOffset,
    float allowedCenterHalfWidth,
    float roadCenterHalfWidth,
    float lateralExtent,
    bool touchedBarrier,
    bool outsideRoadBounds,
    Vector3 barrierNormal,
    float impactStrength,
    float angleToRail,
    bool isFrontCorner)
{
    // |car forward . rail normal| at 45 degrees, as RaceGamepadVibration.
    private const float FrontalImpactStrength = 0.70710678f;

    public float ResolvedLateralOffset { get; } = resolvedLateralOffset;

    public float AllowedCenterHalfWidth { get; } = allowedCenterHalfWidth;

    public float RoadCenterHalfWidth { get; } = roadCenterHalfWidth;

    public float LateralExtent { get; } = lateralExtent;

    public bool TouchedBarrier { get; } = touchedBarrier;

    public bool OutsideRoadBounds { get; } = outsideRoadBounds;

    public Vector3 BarrierNormal { get; } = barrierNormal;

    public float ImpactStrength { get; } = impactStrength;

    /// <summary>The turn that lines the car up with the rail, in radians, positive to the left.</summary>
    public float AngleToRail { get; } = angleToRail;

    /// <summary>True when the nose points at the rail, false when the tail does.</summary>
    public bool IsFrontCorner { get; } = isFrontCorner;

    /// <summary>True when the car touches the rail and moves toward it. A car that moves away from the rail is free to go.</summary>
    public bool MovesIntoRail(Vector3 velocity) => TouchedBarrier && Vector3.Dot(velocity, BarrierNormal) < 0f;

    /// <summary>
    /// True for a hit at 45 degrees or more, which stops the car as in the original
    /// (<c>RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1008-1023</c>).
    /// </summary>
    public bool IsFrontalHit(Vector3 velocity)
    {
        return MovesIntoRail(velocity) && ImpactStrength >= FrontalImpactStrength;
    }
}
