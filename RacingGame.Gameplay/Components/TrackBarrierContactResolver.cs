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
        bool touchedBarrier = Math.Abs(surface.LateralOffset) > barrierCenterHalfWidth;
        bool outsideRoadBounds = Math.Abs(surface.LateralOffset) > roadCenterHalfWidth;

        float resolvedCenterHalfWidth = touchedBarrier
            ? Math.Max(0f, barrierCenterHalfWidth - trackPhysics.BarrierContactMargin)
            : barrierCenterHalfWidth;

        float resolvedLateralOffset = Math.Clamp(surface.LateralOffset, -resolvedCenterHalfWidth, resolvedCenterHalfWidth);
        Vector3 barrierNormal = Vector3.Zero;
        float impactStrength = 0f;

        if (touchedBarrier)
        {
            barrierNormal = surface.LateralOffset >= 0f ? -surface.Right : surface.Right;
            barrierNormal = VehicleDynamicsMath.NormalizeOrFallback(barrierNormal, surface.Right);
            impactStrength = Math.Clamp(Math.Abs(Vector3.Dot(carForward, barrierNormal)), 0f, 1f);
        }

        return new TrackBarrierContact(
            resolvedLateralOffset,
            barrierCenterHalfWidth,
            roadCenterHalfWidth,
            lateralExtent,
            touchedBarrier,
            outsideRoadBounds,
            barrierNormal,
            impactStrength);
    }

    public static float ApplySpeedPenalty(float speed, RaceTrackPhysicsComponent trackPhysics, float impactStrength, float elapsedTime)
    {
        float retainFactor = MathHelper.Lerp(trackPhysics.BarrierGlancingSpeedRetainFactor, trackPhysics.EdgeSpeedRetainFactor, impactStrength);
        retainFactor = Math.Clamp(retainFactor, 0f, 1f);
        float frameRateAdjustedRetainFactor = MathF.Pow(retainFactor, Math.Clamp(elapsedTime * 60f, 0f, 8f));
        return speed * frameRateAdjustedRetainFactor;
    }

    public static Vector3 ProjectDirectionAlongBarrier(Vector3 direction, Vector3 barrierNormal, Vector3 surfaceUp, Vector3 fallbackDirection)
    {
        if (barrierNormal.LengthSquared() < 0.0001f)
        {
            return VehicleDynamicsMath.ProjectDirectionOntoSurface(direction, surfaceUp, fallbackDirection);
        }

        float penetrationSpeed = Vector3.Dot(direction, barrierNormal);
        if (penetrationSpeed > 0f)
        {
            direction -= barrierNormal * penetrationSpeed;
        }

        return VehicleDynamicsMath.ProjectDirectionOntoSurface(direction, surfaceUp, fallbackDirection);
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
    float impactStrength)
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

    /// <summary>
    /// True for a hit at 45 degrees or more, which stops the car as in the original
    /// (<c>RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1008-1023</c>). A car that moves away from the rail is free to go.
    /// </summary>
    public bool IsFrontalHit(Vector3 velocity)
    {
        return TouchedBarrier && ImpactStrength >= FrontalImpactStrength && Vector3.Dot(velocity, BarrierNormal) < 0f;
    }
}
