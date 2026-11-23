using System.Text.Json;
using CasaEngine.Core.Log;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Entities;
using CasaEngine.Framework.Entities.Components;
using CasaEngine.Framework.World;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.GameFramework;
using RacingGame.Gameplay.Race;
using RacingGameCasaEngine.Worlds;

namespace RacingGameCasaEngine.Bootstrap;

/// <summary>
/// --capture-chase-views &lt;views.json&gt; [--chase-capture-out &lt;folder&gt;]: replays the chase views exported by the original
/// game (RacingGame.exe --capture-track-audit --chase-views) through the game's own race camera. For each view the car is posed
/// on the car frame the original's chase camera used (converted to the race world), the start countdown is held at the time
/// that matches the original's descent time (3 s of countdown for its 5000 ms), the chase camera runs, and one
/// &lt;Track&gt;-&lt;view&gt;.png is saved after the camera has settled. poses.json, in the output folder, holds for each view the
/// camera (eye, forward, up) and the car frame, converted back to the original's coordinates, and for each track the car at rest
/// on the start grid before it is posed. Nothing is saved to the settings.
/// </summary>
internal sealed class ChaseViewCaptureValidator
{
    private static readonly TimeSpan RaceSettleDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ViewSettleDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MinimumStepInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(300);

    /// <summary>The original's descent lasts 5000 ms (BasePlayer.StartGameZoomTimeMilliseconds); the game's countdown 3 s.</summary>
    private const float OriginalDescentMilliseconds = 5000f;

    private enum CaptureStep
    {
        WaitForFrontEnd,
        StartRace,
        WaitForRace,
        PrepareView,
        CaptureView,
        ResolveCapture,
        ReturnToFrontEnd,
        Completed,
        Failed,
    }

    private sealed record ChaseView(string Name, Vector3 CarPosition, Vector3 CarUp, Vector3 CarDirection, float ZoomInTime);

    private sealed record ChaseTrack(string Name, IReadOnlyList<ChaseView> Views);

    private readonly RacingGameCasaEngineGame _game;
    private readonly RaceFrontEndFlow _flow;
    private readonly string _outputDirectory;
    private readonly List<ChaseTrack> _tracks = [];
    private readonly List<object> _exportedTracks = [];
    private readonly int _width;
    private readonly int _height;
    private readonly string? _loadError;
    private List<object>? _exportedViews;
    private object? _restPose;
    private CaptureStep _step = CaptureStep.WaitForFrontEnd;
    private TimeSpan _startedAt;
    private TimeSpan _lastTransitionAt;
    private TimeSpan? _readySince;
    private bool _started;
    private int _trackIndex;
    private int _viewIndex;
    private int _captureCount;
    private ReferenceTrackSpace? _trackSpace;
    private string? _pendingCaptureName;

    public ChaseViewCaptureValidator(RacingGameCasaEngineGame game, RaceFrontEndFlow flow, string? viewsFilePath, string? outputDirectory)
    {
        _game = game;
        _flow = flow;
        _outputDirectory = string.IsNullOrWhiteSpace(outputDirectory)
            ? Path.Combine(_game.GetUserDataDirectory(), "Screenshots", $"chase-run-{DateTime.Now:yyyyMMdd-HHmmss}")
            : Path.GetFullPath(outputDirectory);

        try
        {
            if (string.IsNullOrWhiteSpace(viewsFilePath) || !File.Exists(viewsFilePath))
            {
                throw new FileNotFoundException($"views.json not found: {viewsFilePath}");
            }

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(viewsFilePath));
            JsonElement root = document.RootElement;
            _width = root.GetProperty("width").GetInt32();
            _height = root.GetProperty("height").GetInt32();
            if (root.TryGetProperty("seed", out JsonElement seed) && seed.GetInt32() != RacingGame.Gameplay.Track.RaceTrackLayout.ScenerySeed)
            {
                throw new InvalidDataException(
                    $"views.json was exported with the scenery seed {seed.GetInt32()}, the game draws its scenery with the seed {RacingGame.Gameplay.Track.RaceTrackLayout.ScenerySeed}.");
            }

            foreach (JsonElement track in root.GetProperty("tracks").EnumerateArray())
            {
                var views = new List<ChaseView>();
                foreach (JsonElement view in track.GetProperty("views").EnumerateArray())
                {
                    // The car frame the original's chase camera used (cameraCar), not the posed car alone
                    JsonElement car = view.GetProperty("cameraCar");
                    views.Add(new ChaseView(
                        view.GetProperty("name").GetString()!,
                        ReadVector(car.GetProperty("position")),
                        ReadVector(car.GetProperty("up")),
                        ReadVector(car.GetProperty("direction")),
                        car.GetProperty("zoomInTime").GetSingle()));
                }

                _tracks.Add(new ChaseTrack(track.GetProperty("name").GetString()!, views));
            }
        }
        catch (Exception ex)
        {
            _loadError = $"Unable to read the chase views: {ex.Message}";
        }

        _game.PreviewUpdate += OnPreviewUpdate;
    }

    private void OnPreviewUpdate(object? sender, TimeSpan totalTime)
    {
        if (!_started)
        {
            _started = true;
            _startedAt = totalTime;
            _lastTransitionAt = totalTime;
            if (_loadError != null)
            {
                Fail(_loadError);
                return;
            }

            // Same car and colour as the original's capture (first car, first colour), fixed size, nothing saved.
            _flow.State.SelectedCarIndex = 0;
            _flow.State.SelectedCarColorIndex = 0;
            _flow.State.PinScreenAnimations = true;
            DisplaySettings current = _game.GetDisplaySettings();
            _game.ApplyDisplaySettings(new DisplaySettings(_width, _height, false, current.IsVSyncEnabled), persistToProjectSettings: false);
            _flow.State.SelectedResolutionIndex = RacingGameCasaEngineGame.GetResolutionIndex(_width, _height);
            _flow.State.IsFullscreen = false;
            _flow.State.EnableVSync = current.IsVSyncEnabled;

            // One update per draw, no catch-up update, so the draw that follows the capture update shows that update.
            _game.MaxElapsedTime = _game.TargetElapsedTime;
            Logs.WriteInfo($"Chase view capture started, output folder {_outputDirectory}");
        }

        if (_step is CaptureStep.Completed or CaptureStep.Failed)
        {
            return;
        }

        if (totalTime - _startedAt > Timeout)
        {
            Fail($"Chase view capture timed out at step {_step}.");
            return;
        }

        // The posed car and the held countdown are written on every update of a view, before the step interval check, so
        // nothing else can move them between two steps.
        if ((_step is CaptureStep.CaptureView or CaptureStep.ResolveCapture) && !PoseView(_tracks[_trackIndex].Views[_viewIndex]))
        {
            Fail("Unable to pose the car for a chase view.");
            return;
        }

        if (totalTime - _lastTransitionAt < MinimumStepInterval)
        {
            return;
        }

        switch (_step)
        {
            case CaptureStep.WaitForFrontEnd:
                if (_game.GameManager.CurrentWorld?.Name == RaceWorldFactory.FrontEndWorldName)
                {
                    Advance(CaptureStep.StartRace, totalTime, "Front-end ready");
                }
                break;

            case CaptureStep.StartRace:
                if (_trackIndex >= _tracks.Count)
                {
                    Complete();
                    return;
                }

                int catalogIndex = FindCatalogTrackIndex(_tracks[_trackIndex].Name);
                if (catalogIndex < 0)
                {
                    Fail($"Track '{_tracks[_trackIndex].Name}' of the chase views is not in the track catalog.");
                    return;
                }

                _flow.State.SelectedTrackIndex = catalogIndex;
                _flow.StartRaceForAutomation();
                _viewIndex = 0;
                _trackSpace = null;
                Advance(CaptureStep.WaitForRace, totalTime, $"Loading track {_tracks[_trackIndex].Name}");
                break;

            case CaptureStep.WaitForRace:
                if (IsSettled(IsRaceReady() && HasCaptureSize(), totalTime, RaceSettleDelay))
                {
                    // No HUD in the pictures (the original's capture draws none); the chase camera drives the race camera.
                    _game.GameManager.ScreenManager.ClearState();
                    _game.SetDebugCameraEnabled(false);
                    _game.SetCameraPosedByAutomation(false);
                    _game.SetCircuitOnlyViewEnabled(false);
                    RemoveCourseDebugLines();

                    if (!ReferenceTrackSpace.TryCreate(_game.GameManager.CurrentWorld!, out _trackSpace))
                    {
                        Fail($"Unable to resolve the track assets of {_tracks[_trackIndex].Name}.");
                        return;
                    }

                    if (_game.RaceSession.PlayerCar?.RootComponent is not { } carRoot)
                    {
                        Fail("Unable to locate the player car.");
                        return;
                    }

                    // The car at rest on the start grid, before the capture poses it (point P4 of the plan).
                    _restPose = new
                    {
                        position = ToArray(_trackSpace!.ToLegacy(carRoot.Position)),
                        up = ToArray(LegacyDirection(carRoot.Up)),
                        direction = ToArray(LegacyDirection(carRoot.Forward)),
                    };
                    _exportedViews = [];
                    Advance(CaptureStep.PrepareView, totalTime, $"Race world ready for {_tracks[_trackIndex].Name}");
                }
                break;

            case CaptureStep.PrepareView:
                if (!PoseView(_tracks[_trackIndex].Views[_viewIndex]))
                {
                    Fail("Unable to pose the car for a chase view.");
                    return;
                }

                Advance(CaptureStep.CaptureView, totalTime, $"Prepared view {_tracks[_trackIndex].Views[_viewIndex].Name}");
                break;

            case CaptureStep.CaptureView:
                if (!IsSettled(true, totalTime, ViewSettleDelay))
                {
                    return;
                }

                _pendingCaptureName = $"{_tracks[_trackIndex].Name}-{_tracks[_trackIndex].Views[_viewIndex].Name}";
                Directory.CreateDirectory(_outputDirectory);
                _game.RequestScreenshotAtEndOfDraw(Path.Combine(_outputDirectory, $"{_pendingCaptureName}.png"));
                Advance(CaptureStep.ResolveCapture, totalTime, $"Capture requested for {_pendingCaptureName}");
                break;

            case CaptureStep.ResolveCapture:
                if (_game.IsEndOfDrawScreenshotPending)
                {
                    return;
                }

                if (!_game.IsEndOfDrawScreenshotSaved)
                {
                    Fail($"Unable to save {_pendingCaptureName}.png.");
                    return;
                }

                if (!RecordView(_tracks[_trackIndex].Views[_viewIndex]))
                {
                    Fail($"Unable to read the race camera for {_pendingCaptureName}.");
                    return;
                }

                _captureCount++;
                _viewIndex++;
                if (_viewIndex >= _tracks[_trackIndex].Views.Count)
                {
                    _exportedTracks.Add(new { name = _tracks[_trackIndex].Name, rest = _restPose, views = _exportedViews });
                }

                Advance(
                    _viewIndex < _tracks[_trackIndex].Views.Count ? CaptureStep.PrepareView : CaptureStep.ReturnToFrontEnd,
                    totalTime,
                    $"Captured {_pendingCaptureName}.png");
                break;

            case CaptureStep.ReturnToFrontEnd:
                if (_game.RaceSession.GameMode is { } gameMode)
                {
                    gameMode.CountdownHoldSeconds = null;
                }

                _flow.ReturnToFrontEndForAutomation();
                _trackIndex++;
                Advance(CaptureStep.WaitForFrontEnd, totalTime, "Returning to front-end for next track");
                break;
        }
    }

    // Poses the car on the converted car frame of the view and holds the countdown at the time of the original's descent time.
    private bool PoseView(ChaseView view)
    {
        if (_trackSpace == null
            || _game.RaceSession.PlayerCar?.RootComponent is not { } carRoot
            || _game.RaceSession.GameMode is not RaceGameMode gameMode)
        {
            return false;
        }

        gameMode.CountdownHoldSeconds = RaceGameMode.CountdownStartSeconds * view.ZoomInTime / OriginalDescentMilliseconds;

        Vector3 forward = RaceDirection(view.CarDirection);
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, RaceDirection(view.CarUp)));
        Vector3 up = Vector3.Cross(right, forward);
        Matrix rotation = Matrix.Identity;
        rotation.Right = right;
        rotation.Up = up;
        rotation.Forward = forward;
        carRoot.LocalPosition = _trackSpace.ToRaceWorld(view.CarPosition);
        carRoot.LocalOrientation = Quaternion.CreateFromRotationMatrix(rotation);
        return true;
    }

    private bool RecordView(ChaseView view)
    {
        Entity? cameraEntity = _game.GameManager.CurrentWorld?.Entities.FirstOrDefault(entity => entity.Name == RaceWorldFactory.CameraEntityName);
        if (cameraEntity?.RootComponent is not PerspectiveCameraComponent camera
            || _game.RaceSession.PlayerCar?.RootComponent is not { } carRoot
            || _trackSpace == null)
        {
            return false;
        }

        Matrix cameraWorld = camera.WorldMatrixNoScale;
        _exportedViews!.Add(new
        {
            name = view.Name,
            camera = new
            {
                eye = ToArray(_trackSpace.ToLegacy(cameraWorld.Translation)),
                forward = ToArray(LegacyDirection(cameraWorld.Forward)),
                up = ToArray(LegacyDirection(cameraWorld.Up)),
                fieldOfView = camera.FieldOfView,
                nearPlane = camera.NearPlane,
                farPlane = camera.FarPlane,
            },
            car = new
            {
                position = ToArray(_trackSpace.ToLegacy(carRoot.Position)),
                up = ToArray(LegacyDirection(carRoot.Up)),
                direction = ToArray(LegacyDirection(carRoot.Forward)),
            },
            countdownSeconds = _game.RaceSession.GameMode?.CountdownSecondsRemaining,
            file = $"{_pendingCaptureName}.png",
        });
        return true;
    }

    // A direction of the original's coordinates in the race world, and back, as the track space converts points.
    private Vector3 RaceDirection(Vector3 legacyDirection)
    {
        return Vector3.Normalize(_trackSpace!.ToRaceWorld(legacyDirection) - _trackSpace.ToRaceWorld(Vector3.Zero));
    }

    private Vector3 LegacyDirection(Vector3 worldDirection)
    {
        return Vector3.Normalize(_trackSpace!.ToLegacy(worldDirection) - _trackSpace.ToLegacy(Vector3.Zero));
    }

    private void RemoveCourseDebugLines()
    {
        // The race world draws the checkpoint course as debug lines, which the original does not have.
        foreach (Entity entity in _game.GameManager.CurrentWorld!.Entities.ToList())
        {
            if (entity.GetComponent<RaceCourseDebugComponent>() is { } courseDebug)
            {
                entity.RemoveComponent(courseDebug);
            }
        }
    }

    private bool IsRaceReady()
    {
        return _game.GameManager.CurrentWorld is { } world
            && RaceWorldFactory.IsRaceWorld(world)
            && _game.RaceSession.IsActive;
    }

    private bool HasCaptureSize()
    {
        DisplaySettings settings = _game.GetDisplaySettings();
        return settings.Width == _width && settings.Height == _height;
    }

    private bool IsSettled(bool condition, TimeSpan totalTime, TimeSpan delay)
    {
        if (!condition)
        {
            _readySince = null;
            return false;
        }

        _readySince ??= totalTime;
        return totalTime - _readySince.Value >= delay;
    }

    private static int FindCatalogTrackIndex(string trackName)
    {
        for (int index = 0; index < RaceFrontEndCatalog.Tracks.Count; index++)
        {
            if (string.Equals(RaceFrontEndCatalog.Tracks[index].Name, trackName, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static Vector3 ReadVector(JsonElement element)
    {
        return new Vector3(element[0].GetSingle(), element[1].GetSingle(), element[2].GetSingle());
    }

    private static float[] ToArray(Vector3 vector)
    {
        return [vector.X, vector.Y, vector.Z];
    }

    private void Advance(CaptureStep nextStep, TimeSpan totalTime, string message)
    {
        Logs.WriteInfo($"Chase view capture: {message}");
        _step = nextStep;
        _lastTransitionAt = totalTime;
        _readySince = null;
    }

    private void Complete()
    {
        Directory.CreateDirectory(_outputDirectory);
        File.WriteAllText(
            Path.Combine(_outputDirectory, "poses.json"),
            JsonSerializer.Serialize(new { schema = 1, coordinateSystem = "racinggame-z-up", tracks = _exportedTracks }, new JsonSerializerOptions { WriteIndented = true }));
        Logs.WriteInfo($"Chase view capture completed successfully ({_captureCount} file(s)) in {_outputDirectory}");
        Environment.ExitCode = 0;
        _step = CaptureStep.Completed;
        _game.Exit();
    }

    private void Fail(string message)
    {
        Logs.WriteError(message);
        Environment.ExitCode = 1;
        _step = CaptureStep.Failed;
        _game.Exit();
    }
}
