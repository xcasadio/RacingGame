using CasaEngine.Engine.Environment;
using CasaEngine.Framework.Assets;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.Race;
using RacingGame.Gameplay.Track;

namespace RgceDrivingBench;

/// <summary>A road to drive on: the physics component the solvers sample, and its centre line.</summary>
internal sealed class BenchTrack
{
    private BenchTrack(string name, RaceTrackPhysicsComponent physics, Vector3[] centers, RaceTrackLayout? layout)
    {
        Name = name;
        Physics = physics;
        Centers = centers;
        Layout = layout;
    }

    public string Name { get; }

    public RaceTrackPhysicsComponent Physics { get; }

    public IReadOnlyList<Vector3> Centers { get; }

    /// <summary>The layout of a real track; null for the straight.</summary>
    public RaceTrackLayout? Layout { get; }

    /// <summary>A flat straight road, open at both ends, centred on the origin and running along -Z.</summary>
    public static BenchTrack CreateStraight(float length, float halfWidth)
    {
        const float spacing = 4f;
        int count = (int)(length / spacing) + 1;
        var points = new RaceTrackPhysicsPoint[count];
        for (int index = 0; index < count; index++)
        {
            var center = new Vector3(0f, 0f, (length * 0.5f) - (index * spacing));
            points[index] = new RaceTrackPhysicsPoint(center, Vector3.Forward, Vector3.Up, Vector3.Cross(Vector3.Up, Vector3.Forward), halfWidth);
        }

        var physics = new RaceTrackPhysicsComponent { TrackPhysicsProfile = new RaceTrackPhysicsProfile(points, isClosed: false) };
        return new BenchTrack("Straight", physics, points.Select(point => point.Center).ToArray(), null);
    }

    /// <summary>A track of the game, computed as the race world computes it.</summary>
    public static BenchTrack Load(string trackName)
    {
        Guid trackId = AssetCatalog.Get(RaceBootstrapAssets.GetTrackDataAssetName(trackName))!.Id;
        Guid heightsId = AssetCatalog.Get(RaceBootstrapAssets.LandscapeHeightsData)!.Id;
        if (!LegacyTrackSceneFactory.TryResolveTrackSource(nameof(RgceDrivingBench), trackId, heightsId, out RaceTrackSource? source))
        {
            throw new InvalidOperationException($"The track '{trackName}' cannot be read.");
        }

        RaceTrackLayout layout = LegacyTrackSceneFactory.ComputeGeneratorLayout(source!, RaceTrackLayoutSettings.Default);
        var physics = new RaceTrackPhysicsComponent { TrackPhysicsProfile = layout.PhysicsProfile };
        Vector3[] centers = layout.RoadPoints.Select(point => RaceTrackSpace.ConvertLegacyPoint(point.Position) - layout.Origin).ToArray();
        return new BenchTrack(trackName, physics, centers, layout);
    }

    /// <summary>Reads the catalogue once; the tracks and their files are resolved against this folder.</summary>
    public static void OpenContent(string contentDirectory)
    {
        AssetCatalog.Load(Path.Combine(contentDirectory, "AssetInfos.json"));
        EngineEnvironment.ProjectPath = contentDirectory;
    }

    /// <summary>The road under a position, searched on the whole track.</summary>
    public RaceTrackSurfaceSample Sample(Vector3 position)
    {
        return Physics.TrySampleSurface(position, -1, out RaceTrackSurfaceSample sample)
            ? sample
            : throw new InvalidOperationException($"No road on '{Name}'.");
    }

    public int WrapIndex(int index) => ((index % Centers.Count) + Centers.Count) % Centers.Count;
}
