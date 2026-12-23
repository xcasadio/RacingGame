namespace RacingGame.Gameplay.Components;

/// <summary>
/// The straight-line law of the original game (<c>RacingGameOriginal/Core/GameLogic/CarPhysics.cs:660-800</c>), used by the
/// arcade mode (ADR-0053). A force builds up while the player accelerates and fades with the resistance of the road and of
/// the air; the speed follows the force and fades with the same resistance; the Down key reverses the force and brakes.
/// <para/>
/// The original wrote its factors for one frame of 1/60 s: they are raised here to the power of the frame's share of 1/60 s.
/// The speed given and returned is in world units per second; inside, it is in the metres per second of the original.
/// </summary>
internal sealed class OriginalLongitudinalModel
{
    private const float UnitsPerMeter = 1.75f;
    private const float ReferenceFrameRate = 60f;
    private const float ForcePerAcceleration = 85f;
    private const float MaximumForwardAcceleration = 5.75f;
    private const float MaximumReverseAcceleration = 3.25f;
    private const float RoadFriction = 17.523456789f;
    private const float AirFrictionPerSpeed = 0.66f;
    private const float MaximumAirFriction = AirFrictionPerSpeed * 200f;
    private const float ForceFadePerFriction = 0.275f * 0.02125f * 0.2f;
    private const float SpeedFadePerFriction = 0.01f * 0.1f * 0.02125f;

    // The largest speed the resistance takes in 1/60 s.
    private const float MaximumSpeedFade = 1f;

    // The Down key takes half of the speed per second, and a third of that in reverse.
    private const float BrakePerSecond = 0.5f;
    private const float ReverseBrakeScale = 0.33f;
    private const float MaximumSpeedChangePerSecond = 100f;

    private float _force;

    /// <summary>Drops the force, at a reset and at every contact with a guard rail, frontal or not; the speed is not changed.</summary>
    public void Stop()
    {
        _force = 0f;
    }

    /// <summary>The speed of the car after <paramref name="elapsedTime"/> seconds, before any limit of the track.</summary>
    /// <param name="speedUnitsPerSecond">The present speed in world units per second, negative in reverse.</param>
    /// <param name="throttle">From -1 (the Down key: brake, then reverse) to 1 (full throttle).</param>
    /// <param name="massKilograms">The mass of the car.</param>
    /// <param name="acceleration">The acceleration of the car in the original's units.</param>
    /// <param name="maximumSpeedUnitsPerSecond">The nominal top speed, in both directions.</param>
    /// <param name="elapsedTime">The time of the step in seconds.</param>
    public float Advance(float speedUnitsPerSecond, float throttle, float massKilograms, float acceleration, float maximumSpeedUnitsPerSecond, float elapsedTime)
    {
        if (elapsedTime <= 0f)
        {
            return speedUnitsPerSecond;
        }

        float frames = elapsedTime * ReferenceFrameRate;
        float speed = speedUnitsPerSecond / UnitsPerMeter;
        float startSpeed = speed;

        float wantedAcceleration = throttle * acceleration;
        if (speed > 0f)
        {
            wantedAcceleration = Math.Min(wantedAcceleration, MaximumForwardAcceleration);
        }

        wantedAcceleration = Math.Max(wantedAcceleration, -MaximumReverseAcceleration);
        _force += wantedAcceleration * ForcePerAcceleration * elapsedTime;
        speed += _force / massKilograms * frames;

        float friction = RoadFriction + Math.Min(AirFrictionPerSpeed * Math.Abs(speed), MaximumAirFriction);
        _force *= MathF.Pow(1f - (ForceFadePerFriction * friction), frames);
        speed = Math.Max(speed * MathF.Pow(1f - (SpeedFadePerFriction * friction), frames), speed - (MaximumSpeedFade * frames));

        if (throttle < 0f)
        {
            float brake = BrakePerSecond * -throttle * (speed < 0f ? ReverseBrakeScale : 1f);
            speed *= MathF.Pow(1f - (brake / ReferenceFrameRate), frames);
            float maximumChange = MaximumSpeedChangePerSecond * elapsedTime;
            speed = Math.Clamp(speed, startSpeed - maximumChange, startSpeed + maximumChange);
        }

        return Math.Clamp(speed * UnitsPerMeter, -maximumSpeedUnitsPerSecond, maximumSpeedUnitsPerSecond);
    }

    /// <summary>
    /// The largest acceleration of a car, in world units per second squared: that of the force it settles at against the road
    /// alone.
    /// </summary>
    public static float MaximumAcceleration(float massKilograms, float acceleration)
    {
        float settledForce = acceleration * ForcePerAcceleration / ReferenceFrameRate / (ForceFadePerFriction * RoadFriction);
        return settledForce / massKilograms * ReferenceFrameRate * UnitsPerMeter;
    }
}
