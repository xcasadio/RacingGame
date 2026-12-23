using CasaEngine.Framework.Gameplay;
using Microsoft.Xna.Framework;
using RacingGame.Gameplay.GameFramework;
using RacingGame.Gameplay.Race;

namespace RacingGame.Gameplay.Components;

/// <summary>
/// The race camera of the original game (RacingGameOriginal/Core/GameLogic/CarPhysics.cs:1164-1214, ChaseCamera.cs:232-268 and
/// 410-453, Player.cs:108-118; ADR-0047). The camera looks at the point 2 m above the car along the car's up and keeps the car's
/// up; its eye is that point plus a look vector that moves towards its target by a tenth per frame at 60 frames per second.
/// <list type="bullet">
/// <item>During the race the target puts the eye d / 1.125 behind the car and 0.8 m above the point it looks at, with
/// d = (4.25 + 9.75 · speed / top speed) · view distance; in reverse the speed counts as 0, unlike the original (ADR-0052).</item>
/// <item>During the start countdown it replays the original's descent: the countdown of 3 s stands for the original's 5000 ms;
/// the eye comes down from about 80 m above and 100 m behind the car, posed without smoothing, until 3000 ms remain; its
/// target then stays d behind the car and 0.6 m above the point it looks at, until the race target replaces it at 1500 ms.</item>
/// <item>At the finish the eye turns on a horizontal circle of 30 m, one turn in 2593 · 2π ms, looking at the car; the centre of
/// the circle is 20 m above the car and 5 m from it along the world's Z axis.</item>
/// </list>
/// The view distance (1 at the start, at least 0.4, at most 1.8 once the countdown is over) changes with PageUp / PageDown, the
/// X / Y buttons of the pad and the mouse wheel, as in the original. The collision shake and the collision zoom of the original are not reproduced.
/// </summary>
public sealed class ChaseCameraRigComponent : EntityComponent
{
    /// <summary>CarPhysics.CarHeight: the camera looks at this height above the car, along its up.</summary>
    private const float LookAtHeight = 2.0f;

    private const float BaseDistance = 4.25f;
    private const float DistanceBySpeed = 9.75f;
    private const float ChaseDistanceDivisor = 1.125f;
    private const float ChaseLowering = 0.8f;

    /// <summary>BasePlayer.StartGameZoomTimeMilliseconds and StartGameZoomedInTime, and the thresholds of the descent.</summary>
    private const float DescentMilliseconds = 5000f;
    private const float ZoomedInMilliseconds = 3000f;
    private const float DescentEndMilliseconds = 1500f;
    private const float DescentForward = 250f;
    private const float DescentDown = 200f;
    private const float DescentLowering = 0.6f;

    /// <summary>
    /// The original moves its look vector by a tenth of the remaining distance per frame (ChaseCamera.cs:418-420). This is the
    /// same rate per second at 60 frames per second: 60 · ln(1 / 0.9).
    /// </summary>
    private static readonly float LookVectorSmoothing = 60f * MathF.Log(1f / 0.9f);

    private const float MinViewDistance = 0.4f;
    private const float MaxViewDistance = 1.8f;
    private const float ViewDistanceKeyRate = 2.0f;
    private const float ViewDistanceWheelDivisor = 500f;

    /// <summary>Player.cs:115-117, converted to the race world by (x, z, -y): the offset of the orbit's centre from the car, and the orbit.</summary>
    private static readonly Vector3 FinishOrbitOffset = new(0f, 20f, 5f);
    private const float FinishOrbitRadius = 30f;
    private const float FinishOrbitMillisecondsPerRadian = 2593f;

    private Vector3 _lookVector;
    private bool _hasInitializedPosition;
    private bool _wasDebugCameraEnabled;
    private float _viewDistance = 1f;
    private float _finishSeconds;

    /// <summary>The view distance of the original (CarPhysics.viewDistance): 1 at the start, at least 0.4, at most 1.8 once the countdown is over.</summary>
    public float ViewDistance => _viewDistance;

    public override EntityComponent Clone()
    {
        return new ChaseCameraRigComponent();
    }

    public override void Update(float elapsedTime)
    {
        if (Owner?.RootComponent is not PerspectiveCameraComponent camera)
        {
            return;
        }

        if (Owner.World?.Game is not IRaceGameHost game)
        {
            return;
        }

        if (game.RaceSession.IsDebugCameraEnabled)
        {
            _wasDebugCameraEnabled = true;
            return;
        }

        if (_wasDebugCameraEnabled)
        {
            // Back from the free camera: the next pose is applied without smoothing.
            _hasInitializedPosition = false;
            _wasDebugCameraEnabled = false;
        }

        RuntimeRaceSession session = game.RaceSession;
        Entity? car = session.PlayerCar;
        RaceCarStateComponent? carState = session.PlayerCarState;
        RaceGameMode? gameMode = session.GameMode;
        if (car?.RootComponent == null || carState == null)
        {
            return;
        }

        Vector3 carPosition = car.RootComponent.Position;
        Vector3 carUp = car.RootComponent.Up;
        Vector3 carDirection = car.RootComponent.Forward;

        if (gameMode?.IsRaceFinished == true)
        {
            UpdateFinishOrbit(camera, carPosition, carUp, elapsedTime, gameMode.PinScreenAnimations);
            return;
        }

        _finishSeconds = 0f;

        // The original's descent time: its 5000 ms are the 3 s of the game's countdown.
        float countdownSeconds = gameMode?.CountdownSecondsRemaining ?? 0f;
        float zoomInTime = DescentMilliseconds * countdownSeconds / RaceGameMode.CountdownStartSeconds;
        float elapsedZoomTime = DescentMilliseconds * elapsedTime / RaceGameMode.CountdownStartSeconds;

        UpdateViewDistance(game, session.PlayerController, elapsedTime, zoomInTime);

        // In reverse the camera keeps its distance at standstill: the signed speed of the original would bring the eye almost
        // above the car (ADR-0052).
        float speedRatio = carState.IsReversing || carState.TargetTopSpeedMph <= 0.01f
            ? 0f
            : carState.CurrentSpeedMph / carState.TargetTopSpeedMph;
        float distance = (BaseDistance + DistanceBySpeed * speedRatio) * _viewDistance;
        Vector3 lookAt = carPosition + carUp * LookAtHeight;

        // The look vector of the original is LookAtPos minus the position its CarPhysics asks for (ChaseCamera.cs:239, 266),
        // and the eye is LookAtPos plus that vector (ChaseCamera.cs:423): the eye ends up behind the car.
        Vector3 targetLookVector;
        bool snap;
        if (zoomInTime > DescentEndMilliseconds)
        {
            float descent = MathF.Max(zoomInTime - ZoomedInMilliseconds, 0f) / DescentMilliseconds;
            Vector3 asked = carPosition + carUp * LookAtHeight
                + carDirection * (distance + descent * DescentForward)
                - carUp * (DescentLowering + descent * DescentDown);
            targetLookVector = lookAt - asked;
            snap = zoomInTime - elapsedZoomTime >= ZoomedInMilliseconds;
        }
        else
        {
            Vector3 asked = carPosition + carUp * LookAtHeight
                + carDirection * (distance / ChaseDistanceDivisor)
                - carUp * ChaseLowering;
            targetLookVector = lookAt - asked;
            snap = false;
        }

        if (!_hasInitializedPosition || snap)
        {
            _lookVector = targetLookVector;
            _hasInitializedPosition = true;
        }
        else
        {
            float blend = 1f - MathF.Exp(-LookVectorSmoothing * elapsedTime);
            _lookVector = Vector3.Lerp(_lookVector, targetLookVector, blend);
        }

        ApplyCameraPose(camera, lookAt + _lookVector, lookAt, carUp);
    }

    private void UpdateFinishOrbit(PerspectiveCameraComponent camera, Vector3 carPosition, Vector3 carUp, float elapsedTime, bool isPinned)
    {
        // The original turns with the clock of the game (Player.cs:116): here the angle starts at 0 at the finish. While the
        // capture automation pins the animations it stays 0, so that two runs give the same race-finished image (ADR-0009).
        _finishSeconds = isPinned ? 0f : _finishSeconds + elapsedTime;
        float angle = _finishSeconds * 1000f / FinishOrbitMillisecondsPerRadian;
        Vector3 eye = carPosition + FinishOrbitOffset + Vector3.Transform(new Vector3(FinishOrbitRadius, 0f, 0f), Matrix.CreateRotationY(angle));
        _hasInitializedPosition = false;
        ApplyCameraPose(camera, eye, carPosition, carUp);
    }

    private void UpdateViewDistance(IRaceGameHost game, RacingPlayerController? playerController, float elapsedTime, float zoomInTime)
    {
        // CarPhysics.cs:620-635: the keys and the pad change the distance by 2 per second, the wheel by its delta / 500; the
        // range applies once the countdown is over, before it only the minimum.
        float moveFactor = Math.Clamp(elapsedTime, 0.001f, 0.5f);
        CasaEngine.Engine.Input.GamePad? gamePad = TryGetPlayerGamePad(game, playerController);
        bool padConnected = gamePad?.IsConnected == true;
        if (game.InputComponent.KeyboardManager.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.PageUp) || (padConnected && gamePad!.XPressed))
        {
            _viewDistance -= moveFactor * ViewDistanceKeyRate;
        }

        if (game.InputComponent.KeyboardManager.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.PageDown) || (padConnected && gamePad!.YPressed))
        {
            _viewDistance += moveFactor * ViewDistanceKeyRate;
        }

        int wheelDelta = game.InputComponent.MouseManager.WheelDelta;
        if (wheelDelta != 0)
        {
            _viewDistance -= wheelDelta / ViewDistanceWheelDivisor;
        }

        _viewDistance = zoomInTime <= 0f
            ? Math.Clamp(_viewDistance, MinViewDistance, MaxViewDistance)
            : Math.Max(_viewDistance, MinViewDistance);
    }

    private static void ApplyCameraPose(PerspectiveCameraComponent camera, Vector3 eye, Vector3 lookAt, Vector3 up)
    {
        // The camera is posed by its transform (it has no parent): it looks at lookAt with the given up, as
        // Matrix.CreateLookAt(eye, lookAt, up) does in the original.
        camera.LocalPosition = eye;
        camera.LocalOrientation = Quaternion.CreateFromRotationMatrix(Matrix.CreateWorld(Vector3.Zero, Vector3.Normalize(lookAt - eye), up));
    }

    private static CasaEngine.Engine.Input.GamePad? TryGetPlayerGamePad(IRaceGameHost game, RacingPlayerController? playerController)
    {
        if (playerController?.Player is not LocalPlayer localPlayer)
        {
            return null;
        }

        return game.InputComponent.GamePadManager.GetGamePad(localPlayer.ControllerId);
    }
}
