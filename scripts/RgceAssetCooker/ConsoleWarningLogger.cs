using CasaEngine.Core.Logging;

namespace RgceAssetCooker;

/// <summary>
/// Shows the warnings and errors the engine logs (a model the glTF reader refuses, a material it drops) on the standard
/// error stream: the engine reports them only through <see cref="Logs"/>, which writes nowhere until a logger is added.
/// </summary>
internal sealed class ConsoleWarningLogger : ILogger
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
