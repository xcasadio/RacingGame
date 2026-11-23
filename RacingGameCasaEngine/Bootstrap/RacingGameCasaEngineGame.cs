using System;
using System.Collections.Generic;
using System.IO;
using CasaEngine.Core.Log;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Loaders;
using CasaEngine.Framework.Entities;
using CasaEngine.Framework.Game;
using CasaEngine.Framework.Game.Components;
using CasaEngine.Framework.World;
using MGUI.Core.UI.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Media;
using RacingGameCasaEngine.Persistence;
using RacingGameCasaEngine.UI;
using RacingGameCasaEngine.Worlds;
using Color = Microsoft.Xna.Framework.Color;
using XnaKeys = Microsoft.Xna.Framework.Input.Keys;
using RacingGame.Gameplay;
using RacingGame.Gameplay.GameFramework;
using RacingGame.Gameplay.Race;

namespace RacingGameCasaEngine.Bootstrap;

public sealed class RacingGameCasaEngineGame : CasaEngineGame, IRaceGameHost
{
    private static readonly (int Width, int Height)[] MenuResolutions =
    [
        (1280, 720),
        (1920, 1080),
        (2560, 1440),
        (3840, 2160),
    ];

    // The catalogue entry of the sky cube, for the car selection carousel (the race worlds name it by id).

    private readonly RaceFrontEndFlow _frontEndFlow;
    private readonly RuntimeRaceWorldBinder _raceWorldBinder;
    private readonly FrontEndNavigationSmokeValidator? _navigationSmokeValidator;
    private readonly TrackMigrationCaptureValidator? _trackMigrationCaptureValidator;
    private readonly UiScreenCaptureValidator? _uiScreenCaptureValidator;
    private readonly CarProfileAuditValidator? _carProfileAuditValidator;
    private readonly CarTopSpeedAuditValidator? _carTopSpeedAuditValidator;
    private readonly TrackRuntimeSceneExportValidator? _trackRuntimeSceneExportValidator;
    private readonly ReferenceViewCaptureValidator? _referenceViewCaptureValidator;
    private readonly ChaseViewCaptureValidator? _chaseViewCaptureValidator;
    private readonly string _displaySettingsFileName;
    private readonly string _frontEndOptionsFileName;
    private readonly bool _ignorePlayerInput;

    // The race sky, by the id of the cubemap asset a race world carries (Guid.Empty: a world without one). A cube that could
    // not be loaded is kept as null, so that its loading is attempted once.
    private readonly Dictionary<Guid, TextureCube?> _raceSkyCubes = [];
    private readonly Dictionary<Guid, IViewRenderPipeline> _raceSkyViewPipelines = [];
    private TextureCube? _raceSkyFallbackReflectionCube;
    private IDisposable? _gameFontHold;
    private AssetHandle<CasaEngine.Framework.Assets.Fonts.BitmapFont>? _gameFontMetrics;
    private CarSelectionCarousel? _carSelectionCarousel;

    /// <summary>The menu sounds, held for the game's life (ADR-0009).</summary>
    internal MenuSounds? MenuSounds { get; private set; }

    /// <summary>
    /// The car selection's 3D carousel, built when the car selection first asks for it and kept for the game's life; it
    /// renders only while the car selection asks for it every frame (ADR-0009).
    /// </summary>
    internal CarSelectionCarousel CarSelectionCarousel => _carSelectionCarousel ??= new CarSelectionCarousel(this);

    internal RacingGameCasaEngineGame(EngineRuntimeContext runtimeContext, string displaySettingsFileName, string frontEndOptionsFileName, RaceLaunchOptions? launchOptions = null)
        : base(runtimeContext: runtimeContext)
    {
        launchOptions ??= new RaceLaunchOptions();
        UseLinearColorPipeline = launchOptions.UseLinearColorPipeline;
        _displaySettingsFileName = displaySettingsFileName;
        _frontEndOptionsFileName = frontEndOptionsFileName;
        _ignorePlayerInput = launchOptions.IsAutomation;

        ExecutionPolicy = new GameplayExecutionPolicy
        {
            IsEditorPreview = GameplayExecutionPolicies.Runtime.IsEditorPreview,
            UseExternalViewManagement = GameplayExecutionPolicies.Runtime.UseExternalViewManagement,
            InitializePlayerControllers = false,
            InitializeGameplayOnLoad = GameplayExecutionPolicies.Runtime.InitializeGameplayOnLoad,
            RunBeginPlay = GameplayExecutionPolicies.Runtime.RunBeginPlay,
            UpdateGameplayScripts = GameplayExecutionPolicies.Runtime.UpdateGameplayScripts,
            UpdateAnimatedSprites = GameplayExecutionPolicies.Runtime.UpdateAnimatedSprites,
            UpdatePhysicsComponents = GameplayExecutionPolicies.Runtime.UpdatePhysicsComponents,
            UpdatePhysicsEngine = GameplayExecutionPolicies.Runtime.UpdatePhysicsEngine,
            RaiseGameplayNotifications = GameplayExecutionPolicies.Runtime.RaiseGameplayNotifications,
            ThrowOnScriptTypeResolution = GameplayExecutionPolicies.Runtime.ThrowOnScriptTypeResolution,
        };

        _frontEndFlow = new RaceFrontEndFlow(this);
        FrontEndOptionsPersistence.Load(_frontEndOptionsFileName, _frontEndFlow.State);
        _raceWorldBinder = new RuntimeRaceWorldBinder(this);
        RaceSession = new RuntimeRaceSession();
        RaceVibration = new RaceGamepadVibration(this, () => _frontEndFlow.State.EnableVibration);

        if (launchOptions.ValidateFrontEndNavigation)
        {
            _navigationSmokeValidator = new FrontEndNavigationSmokeValidator(this, _frontEndFlow);
        }

        if (launchOptions.CaptureTrackAudit)
        {
            _trackMigrationCaptureValidator = new TrackMigrationCaptureValidator(this, _frontEndFlow);
        }

        if (launchOptions.CaptureUiScreens)
        {
            _uiScreenCaptureValidator = new UiScreenCaptureValidator(this, _frontEndFlow);
        }

        if (launchOptions.CaptureCarProfileAudit)
        {
            _carProfileAuditValidator = new CarProfileAuditValidator(this, _frontEndFlow, launchOptions.CarProfileAuditFilePath);
        }

        if (launchOptions.CaptureCarTopSpeedAudit)
        {
            _carTopSpeedAuditValidator = new CarTopSpeedAuditValidator(this, _frontEndFlow, launchOptions.CarTopSpeedAuditFilePath, launchOptions.CarTopSpeedAuditTrackName);
        }

        if (launchOptions.ExportTrackRuntimeScene)
        {
            _trackRuntimeSceneExportValidator = new TrackRuntimeSceneExportValidator(this, _frontEndFlow, launchOptions.RuntimeSceneExportFilePath);
        }

        if (launchOptions.CaptureReferenceViews)
        {
            _referenceViewCaptureValidator = new ReferenceViewCaptureValidator(this, _frontEndFlow, launchOptions.ReferenceViewsFilePath, launchOptions.ReferenceCaptureOutputDirectory);
        }

        if (launchOptions.CaptureChaseViews)
        {
            _chaseViewCaptureValidator = new ChaseViewCaptureValidator(this, _frontEndFlow, launchOptions.ChaseViewsFilePath, launchOptions.ChaseCaptureOutputDirectory);
        }

        GameManager.WorldLoaded += OnWorldLoaded;
    }

    internal RuntimeRaceSession RaceSession { get; }

    /// <summary>True when the race world renders in linear HDR (--color-pipeline linear, the default).</summary>
    internal bool UseLinearColorPipeline { get; }

    /// <summary>True during an automation mode: the player input does not reach the game (ADR-0021).</summary>
    internal bool IgnoresPlayerInput => _ignorePlayerInput;

    /// <summary>Gamepad vibration on guard-rail hits (Gamepad Vibration option).</summary>
    internal RaceGamepadVibration RaceVibration { get; }

    RuntimeRaceSession IRaceGameHost.RaceSession => RaceSession;

    RaceGamepadVibration IRaceGameHost.RaceVibration => RaceVibration;

    internal void SyncOptionsState(RaceFrontEndState state)
    {
        DisplaySettings displaySettings = GetDisplaySettings();
        state.SelectedResolutionIndex = GetResolutionIndex(displaySettings.Width, displaySettings.Height);
        state.IsFullscreen = displaySettings.IsFullScreen;
        state.EnableVSync = displaySettings.IsVSyncEnabled;
        state.ShowFps = GameManager.ViewManager.Views.Any(static view => view.ShowDebugOverlay);
        state.SoundVolume = (int)Math.Round(Math.Clamp(SoundEffect.MasterVolume, 0f, 1f) * 100f);
        state.MusicVolume = (int)Math.Round(Math.Clamp(MediaPlayer.Volume, 0f, 1f) * 100f);
    }

    /// <summary>
    /// Applies only the sound and music volumes, as RacingGame's Options screen did every frame while the player moved its
    /// sliders (Sound.SetVolumes); the other options apply when the player leaves the screen (ADR-0014).
    /// </summary>
    internal void ApplyFrontEndVolumes(RaceFrontEndState state)
    {
        SoundEffect.MasterVolume = Math.Clamp(state.SoundVolume, 0, 100) / 100f;
        MediaPlayer.Volume = Math.Clamp(state.MusicVolume, 0, 100) / 100f;
    }

    internal void ApplyFrontEndOptions(RaceFrontEndState state)
    {
        state.SoundVolume = Math.Clamp(state.SoundVolume, 0, 100);
        state.MusicVolume = Math.Clamp(state.MusicVolume, 0, 100);
        state.ControllerSensitivity = Math.Clamp(state.ControllerSensitivity, 0, 100);

        DisplaySettings currentDisplaySettings = GetDisplaySettings();
        int width = currentDisplaySettings.Width;
        int height = currentDisplaySettings.Height;
        if (TryGetResolution(state.SelectedResolutionIndex, out int selectedWidth, out int selectedHeight))
        {
            width = selectedWidth;
            height = selectedHeight;
        }

        ApplyDisplaySettings(new DisplaySettings(width, height, state.IsFullscreen, state.EnableVSync));

        SoundEffect.MasterVolume = state.SoundVolume / 100f;
        MediaPlayer.Volume = state.MusicVolume / 100f;

        foreach (var view in GameManager.ViewManager.Views)
        {
            view.ShowDebugOverlay = state.ShowFps;
            view.Invalidate();
        }
    }

    /// <summary>
    /// Saves the applied display settings and the front-end options to the user settings files. Only the Options screen
    /// calls it, when the player leaves it (ADR-0014): world loads and the automation modes apply the options without saving them.
    /// </summary>
    internal void SaveFrontEndOptions(RaceFrontEndState state)
    {
        SaveDisplaySettings(_displaySettingsFileName);
        FrontEndOptionsPersistence.Save(_frontEndOptionsFileName, state);
    }

    protected override void Initialize()
    {
        GameSettings.ProjectSettings.WindowTitle = "RacingGameCasaEngine";
        // An automation run keeps the size its validator sets: the user cannot resize or maximize the window (ADR-0022).
        GameSettings.ProjectSettings.AllowUserResizing = !_ignorePlayerInput;
        GameSettings.ProjectSettings.IsMouseVisible = true;
        GameSettings.ProjectSettings.IsFixedTimeStep = true;

        base.Initialize();

        if (_ignorePlayerInput)
        {
            // The window input is already empty (Program); the gamepad is read through the input component's own provider.
            AutomationPlayerInput.Ignore(InputComponent);

            // MonoGame sleeps InactiveSleepTime (20 ms) every tick while the window is inactive, which would change the
            // cadence of the run whenever the window loses the focus (ADR-0022).
            InactiveSleepTime = TimeSpan.Zero;
        }
    }

    protected override void LoadContentPrivate()
    {
        HoldGameFont();
        MenuSounds = new MenuSounds(this);
        // No world is built here: the engine loads ProjectSettings.FirstWorldLoaded (the front end, set in Program) at the end of
        // LoadContent.
    }

    /// <summary>
    /// Holds RacingGame's bitmap font (TextureFont, GameFont.png) for the game's life, so that XAML can name it as
    /// <c>FontFamily="GameFont"</c> (CasaEngine ADR-0036; RGCE ADR-0009).
    /// </summary>
    private void HoldGameFont()
    {
        const string gameFontAssetName = "Font.GameFont";
        if (AssetCatalog.Get(gameFontAssetName) is not { } assetInfo)
        {
            Logs.WriteWarning($"Bitmap font '{gameFontAssetName}' is not in AssetInfos.json.");
            return;
        }

        try
        {
            _gameFontHold = UIFonts.Acquire(assetInfo.Id);
            _gameFontMetrics = AssetContentManager.Acquire<CasaEngine.Framework.Assets.Fonts.BitmapFont>(assetInfo.Id);
        }
        catch (Exception exception)
        {
            Logs.WriteWarning($"Bitmap font '{gameFontAssetName}' cannot be loaded. {exception.Message}");
        }
    }

    /// <summary>
    /// Width of <paramref name="text"/> in GameFont at its native size, as TextureFont.GetTextWidth before its XToRes1400;
    /// 0 when the font is missing. The screens scale it as they scale their GameFont texts.
    /// </summary>
    internal float MeasureGameFontText(string text) => _gameFontMetrics?.Asset?.Font.MeasureString(text).X ?? 0f;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _gameFontHold?.Dispose();
            _gameFontHold = null;
            _gameFontMetrics?.Dispose();
            _gameFontMetrics = null;
            MenuSounds?.Dispose();
            MenuSounds = null;
            _carSelectionCarousel?.Dispose();
            _carSelectionCarousel = null;
        }

        base.Dispose(disposing);
    }

    private void OnWorldLoaded(object? sender, EventArgs e)
    {
        ApplyRaceWorldEnvironmentOptions();
        _raceWorldBinder.BindCurrentWorld(_frontEndFlow.State);
        ApplyFrontEndOptions(_frontEndFlow.State);
        ConfigureCurrentWorldSky();
        ApplyDebugMouseCursorState();
        ApplyRaceWorldVisibilityState();
        _frontEndFlow.InitializeForCurrentWorld();
    }

    /// <summary>
    /// What a race world file leaves to the game (the file carries the shadows on, a key light that casts them and the linear
    /// colour pipeline): the Shadows option, on the world's shadows and on the key light, and, in --color-pipeline legacy, the
    /// default colour pipeline.
    /// </summary>
    private void ApplyRaceWorldEnvironmentOptions()
    {
        if (GameManager.CurrentWorld is not { } world || !RaceWorldFactory.IsRaceWorld(world))
        {
            return;
        }

        bool shadowsEnabled = _frontEndFlow.State.EnableShadows;
        world.EnvironmentSettings.Shadows.Enabled = shadowsEnabled;
        if (world.Entities.FirstOrDefault(entity => entity.Name == RaceWorldFactory.KeyLightEntityName)?.RootComponent is LightComponent keyLight)
        {
            keyLight.CastShadows = shadowsEnabled;
        }

        if (!UseLinearColorPipeline)
        {
            world.EnvironmentSettings.ColorPipeline.ResetToDefaults();
        }

        world.EnvironmentSettings.MarkDirty();
    }

    protected override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        _carSelectionCarousel?.UpdateView(gameTime);
        HandleRuntimeDebugHotkeys();
        _frontEndFlow.UpdateRuntimeRaceUi(gameTime);
    }

    private void ConfigureCurrentWorldSky()
    {
        World? currentWorld = GameManager.CurrentWorld;
        bool isRaceWorld = currentWorld is { } world && RaceWorldFactory.IsRaceWorld(world);

        // A race world names its sky cube by the id of a catalogue asset; the id is read before it is cleared below. The front
        // end has no sky: a null cube and no pipeline, whatever id it carries.
        Guid skyCubeAssetId = isRaceWorld
            ? currentWorld!.EnvironmentSettings.SpecularEnvironmentCubemapAssetId
            : Guid.Empty;

        if (currentWorld != null)
        {
            currentWorld.EnvironmentSettings.SpecularEnvironmentCubemapAssetId = Guid.Empty;
            currentWorld.EnvironmentSettings.SpecularEnvironmentCubemap = isRaceWorld
                ? GetOrCreateReflectionCube(skyCubeAssetId)
                : null;
            currentWorld.EnvironmentSettings.MarkDirty();
        }

        IViewRenderPipeline? pipeline = isRaceWorld ? GetOrCreateRaceSkyViewPipeline(skyCubeAssetId) : null;
        // The front end clears to black, as RacingGame did (BaseGame.BackgroundColor): the menu background is drawn at
        // 0.85 opacity over it (ADR-0009).
        Color clearColor = isRaceWorld ? RaceSkySystem.Settings.HorizonColor : Color.Black;

        foreach (RenderView view in GameManager.ViewManager.Views)
        {
            if (GameManager.CurrentWorld != null && !ReferenceEquals(view.World, GameManager.CurrentWorld))
            {
                continue;
            }

            view.Pipeline = pipeline;
            view.ClearColor = clearColor;
            view.Invalidate();
        }
    }

    private IViewRenderPipeline GetOrCreateRaceSkyViewPipeline(Guid skyCubeAssetId)
    {
        if (_raceSkyViewPipelines.TryGetValue(skyCubeAssetId, out IViewRenderPipeline? cachedPipeline))
        {
            return cachedPipeline;
        }

        IViewRenderPipeline pipeline;
        if (TryGetOrCreateRaceSkyCube(skyCubeAssetId) is { } legacySkyCube)
        {
            Effect effect = Content.Load<Effect>("Shaders\\LegacySkyCube").Clone();
            pipeline = new LegacySkyCubeViewPipeline(effect, legacySkyCube, RaceSkySystem.LegacySkyCubeTintColor);
        }
        else
        {
            pipeline = new SkyBackgroundViewPipeline(RaceSkySystem.Settings);
        }

        _raceSkyViewPipelines[skyCubeAssetId] = pipeline;
        return pipeline;
    }

    /// <summary>
    /// The reflection cube of the catalogue asset <paramref name="skyCubeAssetId"/>, for a race world and for the car selection
    /// carousel's world; the same cache. The procedural cube when the id is empty or its cube cannot be loaded.
    /// </summary>
    internal TextureCube GetOrCreateReflectionCube(Guid skyCubeAssetId)
        => TryGetOrCreateRaceSkyCube(skyCubeAssetId)
            ?? (_raceSkyFallbackReflectionCube ??= ProceduralSkyCubeFactory.CreateReflectionCube(GraphicsDevice, RaceSkySystem.Settings));

    /// <summary>
    /// The cube of the catalogue asset <paramref name="skyCubeAssetId"/>, loaded once with the texture cube loader; null, with a
    /// warning, when the world names no asset, the catalogue does not know it, or its file is missing or cannot be loaded (the
    /// callers then use the procedural race sky).
    /// </summary>
    private TextureCube? TryGetOrCreateRaceSkyCube(Guid skyCubeAssetId)
    {
        if (_raceSkyCubes.TryGetValue(skyCubeAssetId, out TextureCube? cachedCube))
        {
            return cachedCube;
        }

        TextureCube? cube = LoadRaceSkyCube(skyCubeAssetId);
        _raceSkyCubes[skyCubeAssetId] = cube;
        return cube;
    }

    private TextureCube? LoadRaceSkyCube(Guid skyCubeAssetId)
    {
        if (skyCubeAssetId == Guid.Empty)
        {
            Logs.WriteWarning("The race world names no sky cubemap asset. Falling back to the procedural race sky.");
            return null;
        }

        if (AssetCatalog.Get(skyCubeAssetId) is not { } assetInfo)
        {
            Logs.WriteWarning($"Race sky cubemap asset '{skyCubeAssetId}' is not in the asset catalog. Falling back to the procedural race sky.");
            return null;
        }

        string skyCubePath = AssetContentManager.ResolveAssetFullPath(assetInfo.FileName);
        if (!File.Exists(skyCubePath))
        {
            Logs.WriteWarning($"Race sky cubemap '{skyCubePath}' was not found. Falling back to the procedural race sky.");
            return null;
        }

        try
        {
            return TextureCubeLoader.LoadTextureCube(skyCubePath, GraphicsDevice);
        }
        catch (Exception ex)
        {
            Logs.WriteException(ex);
            Logs.WriteWarning($"Race sky cubemap '{skyCubePath}' could not be loaded. Falling back to the procedural race sky.");
            return null;
        }
    }

    private void HandleRuntimeDebugHotkeys()
    {
        if (InputComponent == null)
        {
            return;
        }

        if (InputComponent.KeyboardManager.IsKeyJustPressed(XnaKeys.F1)
            && GameManager.CurrentWorld is { } raceWorldForDebugCamera
            && RaceWorldFactory.IsRaceWorld(raceWorldForDebugCamera)
            && RaceSession.IsActive)
        {
            bool debugCameraEnabled = RaceSession.ToggleDebugCamera();
            ApplyDebugMouseCursorState();
            Logs.WriteInfo(debugCameraEnabled ? "Debug camera enabled" : "Debug camera disabled");
        }

        if (InputComponent.KeyboardManager.IsKeyJustPressed(XnaKeys.F2))
        {
            CaptureScreenshot();
        }

        if (InputComponent.KeyboardManager.IsKeyJustPressed(XnaKeys.F3)
            && GameManager.CurrentWorld is { } raceWorldForCircuitOnlyView
            && RaceWorldFactory.IsRaceWorld(raceWorldForCircuitOnlyView)
            && RaceSession.IsActive)
        {
            bool circuitOnlyViewEnabled = RaceSession.ToggleCircuitOnlyView();
            ApplyRaceWorldVisibilityState();
            Logs.WriteInfo(circuitOnlyViewEnabled ? "Circuit-only view enabled" : "Circuit-only view disabled");
        }

        if (InputComponent.KeyboardManager.IsKeyJustPressed(XnaKeys.F5))
        {
            CaptureMovementDebugReport();
        }
    }

    private void ApplyDebugMouseCursorState()
    {
        bool debugCameraActive = GameManager.CurrentWorld is { } world
            && RaceWorldFactory.IsRaceWorld(world)
            && RaceSession.IsDebugCameraEnabled;
        IsMouseVisible = !debugCameraActive && RuntimeContext.ProjectSettings.IsMouseVisible;
    }

    private string? _endOfDrawScreenshotPath;

    /// <summary>
    /// Number of completed draws. <see cref="CaptureScreenshotWithStem"/>, called during an update, reads a frame already presented
    /// (on the machine measured, the draw before the last; this depends on the driver's swap chain), so automation that uses
    /// it waits on draws, not on game time.
    /// </summary>
    internal long DrawCount { get; private set; }

    /// <summary>True from <see cref="RequestScreenshotAtEndOfDraw"/> until the next draw has tried to save the screenshot.</summary>
    internal bool IsEndOfDrawScreenshotPending => _endOfDrawScreenshotPath is not null;

    /// <summary>Whether the last screenshot asked with <see cref="RequestScreenshotAtEndOfDraw"/> was saved; false while it is pending.</summary>
    internal bool IsEndOfDrawScreenshotSaved { get; private set; }

    /// <summary>
    /// Saves the back buffer as a PNG at <paramref name="filePath"/> at the end of the next draw, before the frame is presented.
    /// Unlike <see cref="CaptureScreenshotWithStem"/>, the image is the one drawn for the latest update, whatever the frame pacing
    /// (provided each draw follows a single update). A failed save is logged and leaves <see cref="IsEndOfDrawScreenshotSaved"/>
    /// false; a partial file may remain.
    /// </summary>
    internal void RequestScreenshotAtEndOfDraw(string filePath)
    {
        _endOfDrawScreenshotPath = filePath;
        IsEndOfDrawScreenshotSaved = false;
    }

    protected override void Draw(GameTime gameTime)
    {
        base.Draw(gameTime);
        DrawCount++;

        if (_endOfDrawScreenshotPath is { } screenshotPath)
        {
            _endOfDrawScreenshotPath = null;
            IsEndOfDrawScreenshotSaved = SaveBackBuffer(screenshotPath);
        }
    }

    internal void SetDebugCameraEnabled(bool enabled)
    {
        RaceSession.SetDebugCameraEnabled(enabled);
        ApplyDebugMouseCursorState();
    }

    internal void SetCameraPosedByAutomation(bool posed)
    {
        RaceSession.SetCameraPosedByAutomation(posed);
    }

    internal void SetCircuitOnlyViewEnabled(bool enabled)
    {
        RaceSession.SetCircuitOnlyViewEnabled(enabled);
        ApplyRaceWorldVisibilityState();
    }

    internal void ApplyRaceWorldVisibilityState()
    {
        if (GameManager.CurrentWorld is not { } world || !RaceWorldFactory.IsRaceWorld(world))
        {
            return;
        }

        bool circuitOnlyViewEnabled = RaceSession.IsCircuitOnlyViewEnabled;
        foreach (Entity entity in world.Entities)
        {
            ApplyRaceEntityVisibility(entity, circuitOnlyViewEnabled);
        }

        // During OnWorldLoaded the player's car, spawned by the binder, is not in the world's entity list yet.
        if (RaceSession.PlayerCar is { } playerCar)
        {
            ApplyRaceEntityVisibility(playerCar, circuitOnlyViewEnabled);
        }
    }

    private static void ApplyRaceEntityVisibility(Entity entity, bool circuitOnlyViewEnabled)
    {
        if (!RaceWorldFactory.IsRaceRenderableEntity(entity))
        {
            return;
        }

        entity.IsVisible = !circuitOnlyViewEnabled || RaceWorldFactory.IsVisibleInCircuitOnlyView(entity);
    }

    private void CaptureScreenshot()
    {
        CaptureScreenshotWithStem(null);
    }

    private void CaptureMovementDebugReport()
    {
        if (!RaceSession.IsActive)
        {
            Logs.WriteInfo("Movement debug report unavailable because no race session is active.");
            return;
        }

        try
        {
            string report = RaceSession.BuildMovementDebugReport();
            string diagnosticsDirectory = Path.Combine(GetUserDataDirectory(), "Diagnostics");
            Directory.CreateDirectory(diagnosticsDirectory);

            string filePath = Path.Combine(
                diagnosticsDirectory,
                $"movement-debug-{DateTime.Now:yyyyMMdd-HHmmssfff}.txt");
            File.WriteAllText(filePath, report);
            new StringClipboard().Text = report;
            Logs.WriteInfo($"Movement debug report copied to clipboard and saved: {filePath}");
        }
        catch (Exception ex)
        {
            Logs.WriteException(ex);
            Logs.WriteWarning("Failed to capture the movement debug report.");
        }
    }

    internal string CaptureScreenshotWithStem(string? fileStem)
    {
        try
        {
            string screenshotDirectory = Path.Combine(GetUserDataDirectory(), "Screenshots");
            string effectiveStem = string.IsNullOrWhiteSpace(fileStem)
                ? "screenshot"
                : fileStem;
            string filePath = Path.Combine(
                screenshotDirectory,
                $"{effectiveStem}-{DateTime.Now:yyyyMMdd-HHmmssfff}.png");

            return SaveBackBuffer(filePath) ? filePath : string.Empty;
        }
        catch (Exception ex)
        {
            Logs.WriteException(ex);
            return string.Empty;
        }
    }

    private bool SaveBackBuffer(string filePath)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            int width = GraphicsDevice.PresentationParameters.BackBufferWidth;
            int height = GraphicsDevice.PresentationParameters.BackBufferHeight;
            byte[] backBuffer = new byte[width * height * 4];
            GraphicsDevice.GetBackBufferData(backBuffer);

            using var screenshot = new Texture2D(
                GraphicsDevice,
                width,
                height,
                false,
                GraphicsDevice.PresentationParameters.BackBufferFormat);
            screenshot.SetData(backBuffer);

            using FileStream stream = File.Create(filePath);
            screenshot.SaveAsPng(stream, width, height);
            Logs.WriteInfo($"Screenshot saved: {filePath}");
            return true;
        }
        catch (Exception ex)
        {
            Logs.WriteException(ex);
            return false;
        }
    }

    internal string GetUserDataDirectory()
    {
        string projectName = RuntimeContext.ProjectSettings.ProjectName;
        string effectiveProjectName = string.IsNullOrWhiteSpace(projectName)
            || string.Equals(projectName, "Project name undefined", StringComparison.Ordinal)
            ? "RacingGameCasaEngine"
            : projectName;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CasaEngine",
            effectiveProjectName);
    }

    /// <summary>The Options screen's resolution labels: the menu resolutions, then "Auto" (keep the current size).</summary>
    internal static string[] GetResolutionLabels() => [.. MenuResolutions.Select(static r => $"{r.Width}x{r.Height}"), "Auto"];

    internal static int GetResolutionIndex(int width, int height)
    {
        for (int i = 0; i < MenuResolutions.Length; i++)
        {
            if (MenuResolutions[i].Width == width && MenuResolutions[i].Height == height)
            {
                return i;
            }
        }

        return MenuResolutions.Length;
    }

    private static bool TryGetResolution(int resolutionIndex, out int width, out int height)
    {
        if (resolutionIndex >= 0 && resolutionIndex < MenuResolutions.Length)
        {
            width = MenuResolutions[resolutionIndex].Width;
            height = MenuResolutions[resolutionIndex].Height;
            return true;
        }

        width = 0;
        height = 0;
        return false;
    }
}