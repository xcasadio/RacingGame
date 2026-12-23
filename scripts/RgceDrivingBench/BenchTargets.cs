using RacingGame.Gameplay.Components;

namespace RgceDrivingBench;

/// <summary>A speed and a distance from a standing start, at a time in seconds.</summary>
internal readonly record struct LaunchPoint(float Seconds, float Mph, float Units);

/// <summary>The time and distance needed to fall to a fraction of the starting speed.</summary>
internal readonly record struct SlowdownPoint(float Fraction, float Seconds, float Units);

internal sealed record CarTargets(
    float TopSpeedMph,
    LaunchPoint[] Forward,
    float ReverseTopSpeedMph,
    LaunchPoint[] Reverse,
    SlowdownPoint[] Brake,
    SlowdownPoint[] Coast);

/// <summary>
/// What the cars must do, in world units: the tables of the design of <c>restore-original-speed-scale</c>, with two more
/// decimals. They come from the formula of the original game (<c>RacingGameOriginal/Core/GameLogic/CarPhysics.cs</c>) at 60
/// frames per second on flat ground, computed outside the game's code: the bench never compares the game with itself.
/// </summary>
internal static class BenchTargets
{
    /// <summary>1.75 units per metre of the original, at 1.609344 x 3.6 mph per metre per second.</summary>
    public const float UnitsPerSecondPerMph = 1.75f / (1.609344f * 3.6f);

    /// <summary>The largest gap between the speed the car shows and the speed it moves at in the world.</summary>
    public const float MeterTolerance = 0.01f;

    public const float CadenceTolerance = 0.02f;

    /// <summary>The turn rate of the original at full lock with the default sensitivity, in radians per second.</summary>
    public const float TurnRate = 1.625f;

    public const float TurnRateAtQuarterSecond = 1.12f;

    public const float TurnRateAtHalfSecond = 1.46f;

    /// <summary>The speeds the turns start from, before the top speed of the car.</summary>
    public static readonly float[] TurnEntryMph = [100f, 150f, 200f];

    /// <summary>The steering inputs of the turns in simulation mode.</summary>
    public static readonly float[] SimulationTurnLocks = [0.1f, 0.3f, 1f];

    /// <summary>
    /// The radius of the turns in simulation mode before the speed scale changed, by car, entry speed and steering input:
    /// at a shown speed, the car must keep it. Measured by this bench on commit <c>127e46a</c>.
    /// </summary>
    private static readonly float[][][] SimulationTurnRadius =
    [
        [[136.12f, 45.48f, 20.64f], [133.84f, 46.82f, 39.25f], [131.86f, 71.41f, 58.38f], [132.54f, 119.95f, 106.64f]],
        [[150.12f, 50.01f, 20.30f], [139.81f, 45.99f, 34.02f], [131.40f, 63.57f, 49.77f], [123.65f, 94.66f, 83.83f]],
        [[108.24f, 36.19f, 20.05f], [109.90f, 40.88f, 38.33f], [111.51f, 66.34f, 55.95f], [112.78f, 82.60f, 73.48f]],
    ];

    /// <summary>The shown speed the car held in each of those turns: at full lock it is well below the entry speed.</summary>
    private static readonly float[][][] SimulationTurnMph =
    [
        [[100.3f, 100.2f, 99.8f], [150.1f, 150.0f, 145.2f], [200.0f, 199.8f, 178.0f], [278.8f, 264.3f, 243.3f]],
        [[100.3f, 100.2f, 99.8f], [150.1f, 149.9f, 135.9f], [199.9f, 197.8f, 167.3f], [270.0f, 250.4f, 227.1f]],
        [[100.3f, 100.2f, 99.8f], [150.0f, 149.8f, 144.9f], [199.8f, 199.7f, 176.3f], [237.7f, 225.4f, 202.7f]],
    ];

    public const float SimulationTurnRadiusTolerance = 0.15f;

    /// <summary>
    /// The radius the car had at a shown speed and a steering input before the scale changed, read between the measured
    /// turns: the car may hold another speed than before in the same turn, and the radius follows the speed.
    /// </summary>
    public static float SimulationRadiusAt(int carIndex, int lockIndex, float mph)
    {
        float[][] speeds = SimulationTurnMph[carIndex];
        float[][] radii = SimulationTurnRadius[carIndex];
        int next = 1;
        while (next < speeds.Length - 1 && speeds[next][lockIndex] < mph)
        {
            next++;
        }

        float share = MathF.Log(mph / speeds[next - 1][lockIndex]) / MathF.Log(speeds[next][lockIndex] / speeds[next - 1][lockIndex]);
        return radii[next - 1][lockIndex] * MathF.Pow(radii[next][lockIndex] / radii[next - 1][lockIndex], share);
    }

    public static readonly CarTargets[] Cars =
    [
        new(
            281.09f,
            [new(1f, 21.27f, 2.44f), new(2f, 57.84f, 14.43f), new(3f, 91.48f, 37.21f), new(5f, 142.17f, 108.88f), new(10f, 214.57f, 385.38f), new(15f, 249.02f, 738.66f), new(20f, 265.66f, 1128.87f)],
            131.07f,
            [new(1f, 20.01f, 2.34f), new(2f, 51.06f, 13.21f), new(3f, 75.72f, 32.63f), new(5f, 104.24f, 88.16f), new(10f, 126.27f, 266.93f)],
            [new(0.75f, 0.504f, 37.17f), new(0.50f, 1.121f, 69.46f), new(0.25f, 1.983f, 96.14f), new(0.05f, 2.995f, 108.35f)],
            [new(0.75f, 5.261f, 389.33f), new(0.50f, 13.822f, 834.08f)]),
        new(
            275f,
            [new(1f, 25.85f, 2.97f), new(2f, 69.38f, 17.44f), new(3f, 108.11f, 44.54f), new(5f, 164.60f, 128.23f), new(10f, 242.18f, 443.55f), new(15f, 275.00f, 839.01f), new(20f, 275.00f, 1254.33f)],
            148.67f,
            [new(1f, 24.32f, 2.84f), new(2f, 61.26f, 15.96f), new(3f, 89.55f, 39.08f), new(5f, 120.93f, 104.02f), new(10f, 144.04f, 309.22f)],
            [new(0.75f, 0.503f, 36.34f), new(0.50f, 1.097f, 66.78f), new(0.25f, 1.897f, 91.03f), new(0.05f, 2.780f, 101.53f)],
            [new(0.75f, 5.403f, 391.90f), new(0.50f, 14.062f, 832.08f)]),
        new(
            242f,
            [new(1f, 28.85f, 3.32f), new(2f, 76.81f, 19.40f), new(3f, 118.61f, 49.26f), new(5f, 178.46f, 140.43f), new(10f, 242.00f, 475.53f), new(15f, 242.00f, 841.02f), new(20f, 242.00f, 1206.51f)],
            159.44f,
            [new(1f, 27.15f, 3.18f), new(2f, 67.84f, 17.76f), new(3f, 98.29f, 43.23f), new(5f, 131.27f, 114.04f), new(10f, 154.92f, 335.49f)],
            [new(0.75f, 0.508f, 32.36f), new(0.50f, 1.072f, 57.81f), new(0.25f, 1.791f, 77.06f), new(0.05f, 2.534f, 84.87f)],
            [new(0.75f, 5.953f, 381.29f), new(0.50f, 15.191f, 794.68f)]),
    ];

    public static float SpeedTolerance(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 0.02f : 0.10f;

    public static float DistanceTolerance(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 0.03f : 0.10f;

    public static float TopSpeedTolerance(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 0.02f : 0.03f;

    public static float ForwardJudgedFrom(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 2f : 3f;

    public static float ReverseSpeedTolerance(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 0.02f : 0.15f;

    public static float ReverseDistanceTolerance(VehicleDrivingMode mode) => mode == VehicleDrivingMode.Arcade ? 0.03f : 0.15f;
}
