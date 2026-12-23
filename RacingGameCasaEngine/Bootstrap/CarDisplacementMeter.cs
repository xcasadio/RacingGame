using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Cars;

namespace RacingGameCasaEngine.Bootstrap;

/// <summary>
/// The way a car covers in the world during an audit sample, from its position alone: the speed the car shows is not used, so
/// a wrong speed scale cannot hide.
/// </summary>
internal sealed class CarDisplacementMeter
{
    private Vector3 _lastPosition;
    private TimeSpan _lastTime;

    /// <summary>The way covered since <see cref="Start"/>, in world units.</summary>
    public float Units { get; private set; }

    /// <summary>The last displacement divided by its time, in the mph of the original's speed scale (ADR-0053).</summary>
    public float Mph { get; private set; }

    public void Start(Vector3 position, TimeSpan time)
    {
        _lastPosition = position;
        _lastTime = time;
        Units = 0f;
        Mph = 0f;
    }

    public void Add(Vector3 position, TimeSpan time)
    {
        float seconds = (float)(time - _lastTime).TotalSeconds;
        if (seconds <= 0f)
        {
            return;
        }

        float displacement = Vector3.Distance(_lastPosition, position);
        Units += displacement;
        Mph = displacement / seconds / VehicleSpeedCalibration.OriginalUnitsPerSecondPerMph;
        _lastPosition = position;
        _lastTime = time;
    }
}
