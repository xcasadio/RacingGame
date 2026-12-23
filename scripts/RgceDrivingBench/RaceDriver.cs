using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Components;

namespace RgceDrivingBench;

/// <summary>
/// The speeds a car can hold on a track: its tightest circle at each speed and its braking are measured on the plain first,
/// then the speed of every point follows from the curvature of the road and from the braking to the next bends.
/// </summary>
internal sealed class RaceDriver
{
    // The part of the measured ability the driver uses.
    private const float RadiusMargin = 1.4f;
    private const float BrakingMargin = 0.7f;
    private const int CurvatureSpan = 3;

    private static readonly float[] MeasuredMph = [40f, 70f, 100f, 130f, 160f, 190f, 220f, 250f, 275f];

    private readonly BenchCar _car;
    private readonly Autopilot _pilot;
    private readonly float[] _speeds;

    private RaceDriver(BenchCar car, float[] speeds)
    {
        _car = car;
        _pilot = new Autopilot(car);
        _speeds = speeds;
    }

    /// <summary>What a car can do, in world units: its tightest radius by speed, and its braking.</summary>
    public sealed record Ability((float Speed, float Radius)[] Circles, float Deceleration);

    public static Ability Measure(BenchTrack plain, int carIndex, VehicleDrivingMode mode)
    {
        var circles = new List<(float, float)>();
        foreach (float mph in MeasuredMph)
        {
            BenchCar car = new(carIndex, mode, plain, new Vector3(0f, 0f, 2900f), Vector3.Forward);
            while (car.MeterMph < mph && car.Time < 30f)
            {
                car.Step(1f, 0f);
            }

            if (car.MeterMph < mph)
            {
                break;
            }

            float speed = car.WorldSpeed;
            float heading = 0f;
            float start = 0f;
            for (int frame = 0; frame < 45; frame++)
            {
                Vector3 before = car.Forward;
                car.Step(car.MeterMph < mph ? 1f : 0f, 1f);
                start = frame == 14 ? car.Distance : start;
                heading += frame > 14 ? MathF.Abs(MathF.Atan2(Vector3.Cross(before, car.Forward).Y, Vector3.Dot(before, car.Forward))) : 0f;
            }

            circles.Add((speed, (car.Distance - start) / heading));
        }

        BenchCar braking = new(carIndex, mode, plain, new Vector3(0f, 0f, 2900f), Vector3.Forward);
        while (braking.Time < 20f)
        {
            braking.Step(1f, 0f);
        }

        float from = braking.WorldSpeed;
        float startTime = braking.Time;
        while (braking.WorldSpeed > from * 0.3f)
        {
            braking.Step(-1f, 0f);
        }

        return new Ability([.. circles], (from - braking.WorldSpeed) / (braking.Time - startTime));
    }

    public static RaceDriver Create(BenchCar car, Ability ability)
    {
        BenchTrack track = car.Track;
        int count = track.Centers.Count;
        var speeds = new float[count];
        for (int index = 0; index < count; index++)
        {
            speeds[index] = SpeedForRadius(ability, 1f / MathF.Max(Curvature(track, index), 0.0001f) / RadiusMargin);
        }

        // Twice around: the braking for the first bends starts before the line.
        for (int step = (2 * count) - 1; step >= 0; step--)
        {
            int index = step % count;
            int next = (index + 1) % count;
            float length = Vector3.Distance(track.Centers[index], track.Centers[next]);
            speeds[index] = MathF.Min(speeds[index], MathF.Sqrt((speeds[next] * speeds[next]) + (2f * ability.Deceleration * BrakingMargin * length)));
        }

        return new RaceDriver(car, speeds);
    }

    public void Step()
    {
        float allowed = _speeds[_car.Track.WrapIndex(_car.SegmentHint + 1)];
        float throttle = _car.WorldSpeed < allowed ? 1f : _car.WorldSpeed > allowed * 1.04f ? -1f : 0f;
        _car.Step(throttle, _pilot.Steering(Math.Clamp(_car.WorldSpeed * 0.3f, 8f, 25f)));
    }

    private static float SpeedForRadius(Ability ability, float radius)
    {
        float speed = 10f;
        foreach ((float measuredSpeed, float tightest) in ability.Circles)
        {
            if (tightest > radius)
            {
                return speed;
            }

            speed = measuredSpeed;
        }

        return float.MaxValue;
    }

    // The bend of the road seen from above its own surface: a loop is a slope and not a bend.
    private static float Curvature(BenchTrack track, int index)
    {
        Vector3 before = track.Centers[index] - track.Centers[track.WrapIndex(index - CurvatureSpan)];
        Vector3 after = track.Centers[track.WrapIndex(index + CurvatureSpan)] - track.Centers[index];
        track.Physics.TrySampleSurface(track.Centers[index], index, out var road);
        float length = 0.5f * (before.Length() + after.Length());
        before -= road.Up * Vector3.Dot(before, road.Up);
        after -= road.Up * Vector3.Dot(after, road.Up);
        float angle = MathF.Atan2(Vector3.Cross(before, after).Length(), Vector3.Dot(before, after));
        return angle / MathF.Max(length, 0.001f);
    }
}
