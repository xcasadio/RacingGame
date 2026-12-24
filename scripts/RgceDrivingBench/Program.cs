using CasaEngine.Core.Logging;
using RacingGame.Gameplay.Components;

namespace RgceDrivingBench;

internal static class Program
{
    private const string Usage = """
        RgceDrivingBench: drives the cars of RacingGameCasaEngine without a window and measures them in world units.

        Usage: RgceDrivingBench [--report-only] [--out <file>] [--content <Content folder>] [--only <section>,...]

          --report-only  Records the measurements and exits 0 even when a target is missed.
          --out          Also writes the report to this file.
          --content      The project Content folder (default: RacingGameCasaEngine/Content of the repository).
          --only         Some of the sections: straight, turn, rail, slide, cadence, line, race.

        Exits 1 when a target is missed. Reads no player setting and writes nothing but --out. Two runs give the same bytes.
        """;

    private static readonly string[] TrackNames = ["Beginner", "Advanced", "Expert"];

    private static int Main(string[] args)
    {
        string? contentDirectory = null;
        string? outputFile = null;
        bool reportOnly = false;
        string[] sections = ["straight", "turn", "rail", "slide", "cadence", "line", "race"];
        for (int index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--report-only":
                    reportOnly = true;
                    break;
                case "--out" when index + 1 < args.Length:
                    outputFile = Path.GetFullPath(args[++index]);
                    break;
                case "--content" when index + 1 < args.Length:
                    contentDirectory = Path.GetFullPath(args[++index]);
                    break;
                case "--only" when index + 1 < args.Length:
                    string[] chosen = args[++index].Split(',');
                    if (chosen.Except(sections).Any())
                    {
                        Console.Error.WriteLine(Usage);
                        return 2;
                    }

                    sections = chosen;
                    break;
                default:
                    Console.Error.WriteLine(Usage);
                    return args[index] is "--help" or "-h" ? 0 : 2;
            }
        }

        contentDirectory ??= FindContentDirectory();
        if (contentDirectory == null || !File.Exists(Path.Combine(contentDirectory, "AssetInfos.json")))
        {
            Console.Error.WriteLine("Content folder not found: pass --content <folder>.");
            return 2;
        }

        Logs.AddLogger(new ConsoleWarningLogger());
        BenchTrack.OpenContent(contentDirectory);

        var report = new BenchReport();
        var trials = new DrivingTrials(report);
        ForEachCar(sections, "straight", "Straight line", report, trials.RunStraightLine);
        ForEachCar(sections, "turn", "Turns", report, (car, mode) =>
        {
            trials.RunTurns(car, mode);
            trials.RunOpenRoadSteering(car, mode);
        });
        ForEachCar(sections, "rail", "Guard rails", report, trials.RunGuardRails);
        BenchTrack[] tracks = sections.Contains("slide") || sections.Contains("line") || sections.Contains("race") ? TrackNames.Select(BenchTrack.Load).ToArray() : [];
        ForEachCar(sections, "slide", "Slides along a guard rail", report, (car, mode) =>
        {
            trials.RunRailSlides(car, mode);
            trials.RunAuditTurn(tracks[0], car, mode);
        });
        ForEachCar(sections, "cadence", "Frame rates", report, trials.RunCadences);
        if (sections.Contains("line"))
        {
            report.Section("Road surface");
            foreach (BenchTrack track in tracks)
            {
                trials.WriteSurfaceDigest(track);
            }

            ForEachCar(sections, "line", "Start line", report, (car, mode) =>
            {
                foreach (BenchTrack track in tracks)
                {
                    trials.RunStartLine(track, car, mode);
                    trials.RunParked(track, car, mode);
                }
            });
        }

        ForEachCar(sections, "race", "Races", report, (car, mode) =>
        {
            for (int track = 0; track < tracks.Length; track++)
            {
                trials.RunRace(tracks[track], track, car, mode);
            }
        });

        string text = report.Build();
        Console.Write(text);
        if (outputFile != null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputFile)!);
            File.WriteAllText(outputFile, text);
        }

        foreach (string missed in report.Missed)
        {
            Console.Error.WriteLine($"MISSED {missed}");
        }

        return report.Missed.Count == 0 || reportOnly ? 0 : 1;
    }

    private static void ForEachCar(string[] sections, string section, string title, BenchReport report, Action<int, VehicleDrivingMode> run)
    {
        if (!sections.Contains(section))
        {
            return;
        }

        report.Section(title);
        foreach (VehicleDrivingMode mode in new[] { VehicleDrivingMode.Arcade, VehicleDrivingMode.Simulation })
        {
            for (int car = 0; car < BenchTargets.Cars.Length; car++)
            {
                run(car, mode);
            }
        }
    }

    private static string? FindContentDirectory()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            string content = Path.Combine(folder.FullName, "RacingGameCasaEngine", "Content");
            if (File.Exists(Path.Combine(content, "AssetInfos.json")))
            {
                return content;
            }
        }

        return null;
    }

    private sealed class ConsoleWarningLogger : ILogger
    {
        public void Close()
        {
        }

        public void WriteTrace(string msg)
        {
        }

        public void WriteDebug(string msg)
        {
        }

        public void WriteInfo(string msg)
        {
        }

        public void WriteWarning(string msg) => Console.Error.WriteLine($"warning: {msg}");

        public void WriteError(string msg) => Console.Error.WriteLine($"error: {msg}");
    }
}
