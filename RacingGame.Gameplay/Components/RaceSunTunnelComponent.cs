using CasaEngine.Framework.Scene.Entities.Components;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Race;
using RacingGame.Gameplay.Track;

namespace RacingGame.Gameplay.Components;

/// <summary>
/// Turns the sun's lens flare off while the player's car is in a tunnel, as the original does (RacingGameOriginal
/// Core/Tracks/Track.cs:1491-1494 and 1514-1528, Core/Graphics/UIRenderer.cs:430-431): the flare has no occlusion, so
/// inside a tunnel it would show through the roof. On <c>RaceRoot</c>: it computes the layout of the track from the assets
/// of the race's <see cref="RaceTrackPhysicsComponent"/>, keeps its tunnels and its road profile, finds the car and the
/// <c>Sun</c> entity by their names (as <see cref="RaceShadowFocusComponent"/> finds the car), samples the road segment of the
/// car from the segment it found last, and sets the flare's intensity to 0 in a tunnel and to 1 elsewhere, at every frame
/// (the original every 10 frames). Without a car the flare stays on. Nothing is saved with the world (ADR-0048).
/// </summary>
public sealed class RaceSunTunnelComponent : EntityComponent
{
    // Farther than this from the segment found around the last one, the car has been moved and the whole road is searched.
    private const float LostSegmentDistance = 30f;

    private IReadOnlyList<RaceTrackTunnelSpan> _tunnels = [];
    private RaceTrackPhysicsProfile? _profile;
    private int _segmentHint = -1;
    private Entity? _car;
    private LensFlareComponent? _sun;

    /// <summary>Whether the car was in a tunnel at the last update. Runtime value, read by tests and tools.</summary>
    public bool CarInTunnel { get; private set; }

    public override EntityComponent Clone()
    {
        return new RaceSunTunnelComponent();
    }

    public override void InitializeWithWorld(World world)
    {
        base.InitializeWithWorld(world);

        _tunnels = [];
        _profile = null;
        _segmentHint = -1;
        RaceTrackPhysicsComponent? physics = Owner?.GetComponent<RaceTrackPhysicsComponent>();
        if (physics == null)
        {
            return;
        }

        string owner = $"{nameof(RaceSunTunnelComponent)} '{Owner?.Name}'";
        try
        {
            if (LegacyTrackSceneFactory.TryResolveTrackSource(owner, physics.TrackAssetId, physics.HeightmapAssetId, out RaceTrackSource? source))
            {
                RaceTrackLayout layout = LegacyTrackSceneFactory.ComputeGeneratorLayout(source!, RaceTrackLayoutSettings.Default);
                _tunnels = layout.TunnelSpans;
                _profile = layout.PhysicsProfile;
            }
        }
        catch (Exception exception)
        {
            Exception cause = exception.GetBaseException();
            Logs.WriteWarning($"{owner}: the tunnels of the track could not be computed: {cause.GetType().Name}: {cause.Message}");
        }
    }

    public override void Update(float elapsedTime)
    {
        World? world = Owner?.World;
        if (world == null)
        {
            return;
        }

        if (_sun == null || !ReferenceEquals(_sun.Owner?.World, world))
        {
            _sun = FindEntity(world, RaceWorldNames.SunEntityName)?.RootComponent as LensFlareComponent;
        }

        if (_sun == null)
        {
            return;
        }

        if (_car == null || !ReferenceEquals(_car.World, world))
        {
            _car = FindEntity(world, RaceWorldNames.PlayerCarEntityName);
        }

        CarInTunnel = false;
        if (_car?.RootComponent != null && _profile != null)
        {
            Vector3 position = _car.RootComponent.Position;
            bool found = _profile.TrySample(position, _segmentHint, out RaceTrackSurfaceSample sample);

            // The search around the last segment follows a car that drives; one that was moved far away (the capture tools
            // pose the car) leaves it on a segment far from the car, so the whole road is searched again.
            if (found && _segmentHint >= 0 && sample.DistanceSquared > LostSegmentDistance * LostSegmentDistance)
            {
                found = _profile.TrySample(position, -1, out sample);
            }

            if (found)
            {
                _segmentHint = sample.SegmentIndex;
                CarInTunnel = IsTunnel(sample.SegmentIndex);
            }
        }

        _sun.Intensity = CarInTunnel ? 0f : 1f;
    }

    // Track.IsTunnel: a segment is in a tunnel when its index is within the road points of one, both ends included.
    private bool IsTunnel(int segmentIndex)
    {
        for (int index = 0; index < _tunnels.Count; index++)
        {
            RaceTrackTunnelSpan tunnel = _tunnels[index];
            if (segmentIndex >= tunnel.StartIndex && segmentIndex <= tunnel.EndIndex)
            {
                return true;
            }
        }

        return false;
    }

    private static Entity? FindEntity(World world, string name)
    {
        IList<Entity> entities = world.Entities;
        for (int index = 0; index < entities.Count; index++)
        {
            if (entities[index].Name == name)
            {
                return entities[index];
            }
        }

        return null;
    }
}
