using System;
using System.IO;
using Newtonsoft.Json.Linq;
using RacingGameCasaEngine.Bootstrap;
using RacingGame.Gameplay.Components;
using RacingGame.Gameplay.Race;

namespace RacingGameCasaEngine.Persistence;

internal static class FrontEndOptionsPersistence
{
    /// <summary>
    /// Reads every value before it changes <paramref name="state"/>: a file that cannot be read, or that holds a value that
    /// cannot be converted, is logged and leaves the whole state as it was. The file itself is not touched.
    /// </summary>
    internal static void Load(string fileName, RaceFrontEndState state)
    {
        try
        {
            if (!File.Exists(fileName))
            {
                return;
            }

            JObject rootElement = JObject.Parse(File.ReadAllText(fileName));
            string playerName = rootElement["PlayerName"]?.Value<string>() ?? state.PlayerName;
            bool enablePostEffects = rootElement["EnablePostEffects"]?.Value<bool>() ?? state.EnablePostEffects;
            bool enableShadows = rootElement["EnableShadows"]?.Value<bool>() ?? state.EnableShadows;
            bool showFps = rootElement["ShowFps"]?.Value<bool>() ?? state.ShowFps;
            bool enableVibration = rootElement["EnableVibration"]?.Value<bool>() ?? state.EnableVibration;
            int soundVolume = ClampPercentage(rootElement["SoundVolume"]?.Value<int>() ?? state.SoundVolume);
            int musicVolume = ClampPercentage(rootElement["MusicVolume"]?.Value<int>() ?? state.MusicVolume);
            int controllerSensitivity = ClampPercentage(rootElement["ControllerSensitivity"]?.Value<int>() ?? state.ControllerSensitivity);
            string? selectedDrivingMode = rootElement["SelectedDrivingMode"]?.Value<string>();

            state.PlayerName = playerName;
            state.EnablePostEffects = enablePostEffects;
            state.EnableShadows = enableShadows;
            state.ShowFps = showFps;
            state.EnableVibration = enableVibration;
            state.SoundVolume = soundVolume;
            state.MusicVolume = musicVolume;
            state.ControllerSensitivity = controllerSensitivity;
            if (Enum.TryParse(selectedDrivingMode, ignoreCase: true, out VehicleDrivingMode drivingMode)
                && Enum.IsDefined(drivingMode))
            {
                state.SelectedDrivingMode = drivingMode;
            }
        }
        catch (Exception exception)
        {
            Logs.WriteException(exception);
        }
    }

    internal static void Save(string fileName, RaceFrontEndState state)
    {
        string? directoryName = Path.GetDirectoryName(fileName);
        if (!string.IsNullOrWhiteSpace(directoryName))
        {
            Directory.CreateDirectory(directoryName);
        }

        var rootElement = new JObject
        {
            ["PlayerName"] = state.PlayerName,
            ["EnablePostEffects"] = state.EnablePostEffects,
            ["EnableShadows"] = state.EnableShadows,
            ["ShowFps"] = state.ShowFps,
            ["EnableVibration"] = state.EnableVibration,
            ["SoundVolume"] = ClampPercentage(state.SoundVolume),
            ["MusicVolume"] = ClampPercentage(state.MusicVolume),
            ["ControllerSensitivity"] = ClampPercentage(state.ControllerSensitivity),
            ["SelectedDrivingMode"] = state.SelectedDrivingMode.ToString(),
        };

        File.WriteAllText(fileName, rootElement.ToString());
    }

    private static int ClampPercentage(int value)
    {
        return Math.Clamp(value, 0, 100);
    }
}