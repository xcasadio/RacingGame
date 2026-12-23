namespace RacingGame.Gameplay.Components;

/// <summary>
/// The turn a guard rail gives to the car that hits it, as in the original
/// (<c>RacingGameOriginal/Core/GameLogic/CarPhysics.cs:592-642</c> and <c>:978-995</c>): each contact asks for a part of the angle
/// to the rail, the car takes it at 1.625 rad/s at most and with the delay of the steering. The delay carries the nose a few
/// degrees past the rail, and the car leaves it.
/// </summary>
internal sealed class GuardRailDeflection
{
    private const float MaximumTurnRate = 1.625f;
    private const float FrontCornerDivisor = 1.5f;
    private const float RearCornerDivisor = 2.5f;

    private float _pendingAngle;
    private float _turnRate;

    /// <summary>The steering the player keeps: while the rail turns the car, no steering back into it.</summary>
    public float LimitSteering(float steering) => steering * _pendingAngle < 0f ? 0f : steering;

    public void Reset()
    {
        _pendingAngle = 0f;
        _turnRate = 0f;
    }

    public void Hit(TrackBarrierContact contact)
    {
        _pendingAngle = contact.AngleToRail / (contact.IsFrontCorner ? FrontCornerDivisor : RearCornerDivisor);
    }

    /// <summary>The turn rate of this step in radians per second, positive to the left.</summary>
    public float Advance(float elapsedTime)
    {
        if (elapsedTime <= 0f)
        {
            return _turnRate;
        }

        float turn = Math.Clamp(_pendingAngle, -MaximumTurnRate * elapsedTime, MaximumTurnRate * elapsedTime);
        _pendingAngle -= turn;
        _turnRate += ((turn / elapsedTime) - _turnRate) * (1f - MathF.Exp(-elapsedTime / VehicleDynamicsMath.SteeringResponseSeconds));
        return _turnRate;
    }
}
