using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Components;

namespace RgceDrivingBench;

/// <summary>Steers a car toward a point of the centre line ahead of it (pure pursuit), and holds a speed.</summary>
internal sealed class Autopilot
{
    private const float WheelBase = 3.6f;

    private readonly BenchCar _car;
    private readonly int _direction;

    /// <param name="car">The car to drive.</param>
    /// <param name="direction">1 to follow the track, -1 to drive it the wrong way round.</param>
    public Autopilot(BenchCar car, int direction = 1)
    {
        _car = car;
        _direction = direction;
    }

    public float Steering(float lookAhead)
    {
        Vector3 toTarget = PointAhead(lookAhead) - _car.Position;
        toTarget -= _car.Up * Vector3.Dot(toTarget, _car.Up);
        float distance = MathF.Max(toTarget.Length(), 0.1f);
        float angle = MathF.Atan2(Vector3.Dot(Vector3.Cross(_car.Forward, toTarget), _car.Up), Vector3.Dot(_car.Forward, toTarget));
        float curvature = 2f * MathF.Sin(Math.Clamp(angle, -MathF.PI / 2f, MathF.PI / 2f)) / distance;
        float steering = _car.Mode == VehicleDrivingMode.Arcade
            ? curvature * MathF.Max(MathF.Abs(_car.WorldSpeed), 5f) / 1.2f
            : MathF.Atan(curvature * WheelBase) / _car.Profile.WheelDefinitions[0].MaxSteeringAngleRadians;
        return Math.Clamp(steering, -1f, 1f);
    }

    /// <summary>Full throttle under the speed, full brake well above it, nothing in between.</summary>
    public static float HoldSpeed(BenchCar car, float mph)
    {
        return car.MeterMph < mph ? 1f : car.MeterMph > mph * 1.05f ? -1f : 0f;
    }

    private Vector3 PointAhead(float lookAhead)
    {
        BenchTrack track = _car.Track;
        int index = track.WrapIndex(_car.SegmentHint + (_direction > 0 ? 1 : 0));
        float left = lookAhead - Vector3.Distance(track.Centers[index], _car.Position);
        while (left > 0f)
        {
            int next = track.WrapIndex(index + _direction);
            left -= Vector3.Distance(track.Centers[index], track.Centers[next]);
            index = next;
        }

        return track.Centers[index];
    }
}
