using System;
using System.IO;
using System.Linq;
using CasaEngine.Core.Log;
using CasaEngine.Engine;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Game;
using CasaEngine.Framework.GUI;
using RacingGameCasaEngine.Bootstrap;
using RacingGameCasaEngine.Worlds;

public static class Program
{
    private const string ApplicationName = "RacingGameCasaEngine";
    private const string DisplaySettingsFileName = "display-settings.json";
    private const string FrontEndOptionsFileName = "front-end-options.json";

    [STAThread]
    private static void Main()
    {
        string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();

        bool validateFrontEndNavigation = args.Contains("--smoke-frontend", StringComparer.OrdinalIgnoreCase);
        bool captureTrackAudit = args.Contains("--capture-track-audit", StringComparer.OrdinalIgnoreCase);
        bool captureUiScreens = args.Contains("--capture-ui-screens", StringComparer.OrdinalIgnoreCase);
        bool captureCarProfileAudit = args.Contains("--capture-car-profile-audit", StringComparer.OrdinalIgnoreCase);
        bool captureCarTopSpeedAudit = args.Contains("--capture-car-top-speed-audit", StringComparer.OrdinalIgnoreCase);
        bool exportTrackRuntimeScene = args.Contains("--export-track-runtime-scene", StringComparer.OrdinalIgnoreCase);
        bool verifyLegacyImportProfile = args.Contains("--verify-legacy-import-profile", StringComparer.OrdinalIgnoreCase);
        bool captureReferenceViews = args.Contains("--capture-reference-views", StringComparer.OrdinalIgnoreCase);
        bool captureChaseViews = args.Contains("--capture-chase-views", StringComparer.OrdinalIgnoreCase);
        EnsureSingleAutomationMode(validateFrontEndNavigation, captureTrackAudit, captureUiScreens, captureCarProfileAudit, captureCarTopSpeedAudit, exportTrackRuntimeScene, verifyLegacyImportProfile, captureReferenceViews, captureChaseViews);

        Logs.AddLogger(new DebugLogger());
        string logFileName = Path.Combine(AppContext.BaseDirectory, $"racinggame-casaengine-{Environment.ProcessId}.log");
        Logs.AddLogger(new FileLogger(logFileName));
        Logs.Verbosity = LogVerbosity.Trace;

        string projectPath = Path.Combine(AppContext.BaseDirectory, "Content");
        EngineEnvironment.ProjectPath = projectPath;

        if (verifyLegacyImportProfile)
        {
            Environment.ExitCode = LegacyImportProfileVerifier.Run(projectPath);
            return;
        }

        AssetCatalog.Load(Path.Combine(projectPath, "AssetInfos.json"));

        var runtimeContext = GameSettings.CreateRuntimeContext();
        runtimeContext.UIViewRuntimeFactory = new MguiViewRuntimeFactory();
        runtimeContext.ProjectSettings.ProjectName = ApplicationName;
        // The game's first world is the front end, an asset of the catalogue: the engine loads it at the end of LoadContent.
        runtimeContext.ProjectSettings.FirstWorldLoaded = RaceWorldFactory.FrontEndWorldFileName;
        string userSettingsDirectory = GetUserSettingsDirectory(runtimeContext.ProjectSettings.ProjectName);
        string displaySettingsPath = Path.Combine(userSettingsDirectory, DisplaySettingsFileName);
        string frontEndOptionsPath = Path.Combine(userSettingsDirectory, FrontEndOptionsFileName);

        DisplaySettings persistedDisplaySettings = DisplaySettingsPersistence.Load(
            displaySettingsPath,
            new DisplaySettings(
                runtimeContext.ProjectSettings.DebugWidth,
                runtimeContext.ProjectSettings.DebugHeight,
                runtimeContext.ProjectSettings.DebugIsFullScreen,
                runtimeContext.ProjectSettings.VSyncEnabled));

        runtimeContext.ProjectSettings.DebugWidth = persistedDisplaySettings.Width;
        runtimeContext.ProjectSettings.DebugHeight = persistedDisplaySettings.Height;
        runtimeContext.ProjectSettings.DebugIsFullScreen = persistedDisplaySettings.IsFullScreen;
        runtimeContext.ProjectSettings.VSyncEnabled = persistedDisplaySettings.IsVSyncEnabled;

        var launchOptions = new RaceLaunchOptions
        {
            ValidateFrontEndNavigation = validateFrontEndNavigation,
            CaptureTrackAudit = captureTrackAudit,
            CaptureUiScreens = captureUiScreens,
            CaptureCarProfileAudit = captureCarProfileAudit,
            CaptureCarTopSpeedAudit = captureCarTopSpeedAudit,
            ExportTrackRuntimeScene = exportTrackRuntimeScene,
            RuntimeSceneExportFilePath = GetOptionValue(args, "--track-runtime-export-file"),
            CarProfileAuditFilePath = GetOptionValue(args, "--car-profile-audit-file"),
            CarTopSpeedAuditFilePath = GetOptionValue(args, "--car-top-speed-audit-file"),
            CarTopSpeedAuditTrackName = GetOptionValue(args, "--car-top-speed-audit-track"),
            CaptureReferenceViews = captureReferenceViews,
            ReferenceViewsFilePath = captureReferenceViews ? GetOptionValue(args, "--capture-reference-views") : null,
            ReferenceCaptureOutputDirectory = GetOptionValue(args, "--reference-capture-out"),
            CaptureChaseViews = captureChaseViews,
            ChaseViewsFilePath = captureChaseViews ? GetOptionValue(args, "--capture-chase-views") : null,
            ChaseCaptureOutputDirectory = GetOptionValue(args, "--chase-capture-out"),
            UseLinearColorPipeline = ParseColorPipeline(GetOptionValue(args, "--color-pipeline")),
        };

        if (launchOptions.IsAutomation)
        {
            AutomationPlayerInput.Ignore(runtimeContext);
        }

        using var game = new RacingGameCasaEngineGame(runtimeContext, displaySettingsPath, frontEndOptionsPath, launchOptions)
        {
            Arguments = args,
            ContentPath = projectPath,
        };
        game.Run();
    }

    private static void EnsureSingleAutomationMode(
        bool validateFrontEndNavigation,
        bool captureTrackAudit,
        bool captureUiScreens,
        bool captureCarProfileAudit,
        bool captureCarTopSpeedAudit,
        bool exportTrackRuntimeScene,
        bool verifyLegacyImportProfile,
        bool captureReferenceViews,
        bool captureChaseViews)
    {
        int enabledModes = 0;
        if (validateFrontEndNavigation)
        {
            enabledModes++;
        }

        if (captureTrackAudit)
        {
            enabledModes++;
        }

        if (captureUiScreens)
        {
            enabledModes++;
        }

        if (captureCarProfileAudit)
        {
            enabledModes++;
        }

        if (captureCarTopSpeedAudit)
        {
            enabledModes++;
        }

        if (exportTrackRuntimeScene)
        {
            enabledModes++;
        }

        if (verifyLegacyImportProfile)
        {
            enabledModes++;
        }

        if (captureReferenceViews)
        {
            enabledModes++;
        }

        if (captureChaseViews)
        {
            enabledModes++;
        }

        if (enabledModes > 1)
        {
            throw new InvalidOperationException("Choose only one automation mode at a time.");
        }
    }

    private static string? GetOptionValue(string[] args, string optionName)
    {
        for (int index = 0; index < args.Length; index++)
        {
            if (!string.Equals(args[index], optionName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (index + 1 >= args.Length)
            {
                throw new ArgumentException($"Missing value for {optionName}.");
            }

            return args[index + 1];
        }

        return null;
    }

    private static bool ParseColorPipeline(string? value)
    {
        if (value == null || string.Equals(value, "linear", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(value, "legacy", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        throw new ArgumentException($"Unknown value '{value}' for --color-pipeline (expected legacy or linear).");
    }

    private static string GetUserSettingsDirectory(string projectName)
    {
        string effectiveProjectName = string.IsNullOrWhiteSpace(projectName)
            || string.Equals(projectName, "Project name undefined", StringComparison.Ordinal)
            ? ApplicationName
            : projectName;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CasaEngine",
            effectiveProjectName);
    }
}