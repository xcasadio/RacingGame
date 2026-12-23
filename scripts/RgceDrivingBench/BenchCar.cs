using System.Reflection;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Cars;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.Entities;
using RacingGame.Gameplay.GameFramework;
using RacingGame.Gameplay.Race;
using RacingGame.Gameplay.Track;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Scene.Entities;
using World = CasaEngine.Framework.Scene.World.World;

namespace RgceDrivingBench;

/// <summary>
/// The player car of the game with its solver and no window. It measures itself by its position only: <see cref="Distance"/>
/// adds the displacements in the world and <see cref="WorldSpeed"/> is the last one divided by its time.
/// </summary>
internal sealed class BenchCar
{
    private readonly Entity _car;
    private readonly RaceCarStateComponent _state;
    private readonly IVehicleDynamicsSolver _solver;
    private readonly VehicleTelemetrySnapshot _telemetry = new();
    private readonly VehicleTransmissionRuntimeState _transmission = new();
    private readonly VehicleChassisRuntimeState _chassis = new();
    private readonly VehicleWheelRuntimeState[] _wheels;

    public BenchCar(int carIndex, VehicleDrivingMode mode, BenchTrack track, Vector3 position, Vector3 forward)
    {
        Track = track;
        Mode = mode;
        CarIndex = carIndex;
        Profile = RaceFrontEndCatalog.ResolveCarProfile(carIndex);
        _car = RaceCarEntityFactory.Create();
        _state = _car.GetComponent<RaceCarStateComponent>()!;
        _state.SelectedCarIndex = carIndex;
        _state.CarProfile = Profile;
        _state.DrivingMode = mode;
        _state.TargetTopSpeedMph = Profile.TargetTopSpeedMph;
        GiveController(_car);

        RaceTrackSurfaceSample road = track.Sample(position);
        _chassis.Position = position;
        _chassis.MovementForward = VehicleDynamicsMath.ProjectDirectionOntoSurface(forward, road.Up, road.Forward);
        _chassis.SurfaceUp = road.Up;
        _chassis.Orientation = VehicleDynamicsMath.CreateSurfaceOrientation(_chassis.MovementForward, road.Up);
        _chassis.SurfaceSegmentHint = road.SegmentIndex;
        // The arcade solver keeps a given heading only when it is told that the car already has a surface.
        _chassis.HasValidSurface = true;

        _wheels = Profile.WheelDefinitions.Select(definition => new VehicleWheelRuntimeState(definition.Slot)).ToArray();
        for (int index = 0; index < _wheels.Length; index++)
        {
            _wheels[index].SurfaceSegmentHint = road.SegmentIndex;
            _wheels[index].AttachmentPointWorld = position + VehicleDynamicsMath.TransformLocalOffset(_chassis.Orientation, Profile.WheelDefinitions[index].LocalAttachmentOffset);
            VehicleDynamicsMath.ClearWheelState(Profile.WheelDefinitions[index], _wheels[index]);
        }

        _solver = mode == VehicleDrivingMode.Simulation ? new SimulationVehicleDynamicsSolver() : new ArcadeVehicleDynamicsSolver();
        _solver.Reset(CreateContext(VehicleControlInput.Zero, 0f));
    }

    public BenchTrack Track { get; }

    public VehicleDrivingMode Mode { get; }

    public int CarIndex { get; }

    public CarPerformanceProfile Profile { get; }

    public Vector3 Position => _chassis.Position;

    public Vector3 Forward => _chassis.MovementForward;

    public Vector3 Up => _chassis.SurfaceUp;

    public int SegmentHint => _chassis.SurfaceSegmentHint;

    public float Time { get; private set; }

    /// <summary>The path covered in the world since the start, in units.</summary>
    public float Distance { get; private set; }

    /// <summary>The last displacement in the world divided by its time, in units per second.</summary>
    public float WorldSpeed { get; private set; }

    /// <summary>The speed of the last displacement, in the mph of the original scale.</summary>
    public float WorldMph => WorldSpeed / BenchTargets.UnitsPerSecondPerMph;

    /// <summary>The speed the car shows, in mph.</summary>
    public float MeterMph => _telemetry.CurrentSpeedMph;

    /// <summary>The speed the solver believes in, in units per second; negative in reverse.</summary>
    public float MeterSpeed => _telemetry.SpeedUnitsPerSecond;

    public float Tachometer => _telemetry.TachometerAcceleration;

    public float EngineRpm => _telemetry.EngineRpm;

    public IReadOnlyList<VehicleWheelRuntimeState> Wheels => _wheels;

    public void Step(float throttle, float steering, float elapsedTime = 1f / 60f)
    {
        Vector3 before = _chassis.Position;
        VehicleDynamicsStepper.Advance(_solver, CreateContext(new VehicleControlInput(throttle, steering), elapsedTime));
        float displacement = Vector3.Distance(before, _chassis.Position);
        Time += elapsedTime;
        Distance += displacement;
        WorldSpeed = displacement / elapsedTime;
    }

    /// <summary>The distance of the car's outermost corner from the centre of the road, and the road under the car.</summary>
    public float OuterCornerOffset(out RaceTrackSurfaceSample road)
    {
        road = Track.Physics.TrySampleSurface(Position, SegmentHint, out RaceTrackSurfaceSample sample) ? sample : Track.Sample(Position);
        Vector3 side = Vector3.Cross(Up, Forward);
        float extent = (MathF.Abs(Vector3.Dot(side, road.Right)) * RaceCarEntityFactory.CollisionWidth * 0.5f)
            + (MathF.Abs(Vector3.Dot(Forward, road.Right)) * RaceCarEntityFactory.CollisionLength * 0.5f);
        return MathF.Abs(road.LateralOffset) + extent;
    }

    private VehicleDynamicsExecutionContext CreateContext(VehicleControlInput input, float elapsedTime)
    {
        return new VehicleDynamicsExecutionContext(
            _car, _state, elapsedTime, input, Track.Physics, null, Profile, _telemetry,
            Profile.TransmissionDefinition, _transmission, _chassis, Profile.WheelDefinitions, _wheels);
    }

    // The solvers read the steering sensitivity from the car's controller, which they look for in its world. The world here is
    // never initialized, so the car and its controller are put in it directly.
    private static void GiveController(Entity car)
    {
        var controller = new RacingPlayerController { Player = new LocalPlayer() };
        controller.Configure(new RaceFrontEndState());
        controller.Possess(car);
        var world = new World();
        typeof(Entity).GetProperty(nameof(Entity.World))!.GetSetMethod(nonPublic: true)!.Invoke(car, [world]);
        var controllers = (List<PlayerController>)typeof(World).GetField("_playerControllers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(world)!;
        controllers.Add(controller);
    }
}
