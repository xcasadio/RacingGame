using System.Globalization;
using System.Text;

namespace RgceDrivingBench;

/// <summary>The lines of the bench: fixed format, no date, invariant culture, so that two runs give the same bytes.</summary>
internal sealed class BenchReport
{
    private readonly StringBuilder _text = new();
    private readonly List<string> _missed = [];

    public int Checks { get; private set; }

    public IReadOnlyList<string> Missed => _missed;

    public void Section(string title)
    {
        _text.Append('\n').Append("## ").Append(title).Append('\n');
    }

    /// <summary>A measurement that is recorded and not judged.</summary>
    public void Note(string subject, string quantity, float measured)
    {
        Write(subject, quantity, measured, string.Empty);
    }

    public void Text(string subject, string text)
    {
        _text.Append(subject.PadRight(34)).Append(' ').Append(text).Append('\n');
    }

    /// <summary>A measurement that must be within <paramref name="tolerance"/> (a fraction) of its target.</summary>
    public void Near(string subject, string quantity, float measured, float target, float tolerance)
    {
        float gap = (measured - target) / target;
        Judge(subject, quantity, measured, $"target {Format(target)} gap {Percent(gap)} max {Percent(tolerance)}", MathF.Abs(gap) <= tolerance);
    }

    /// <summary>A measurement that must not be above a limit.</summary>
    public void AtMost(string subject, string quantity, float measured, float limit)
    {
        Judge(subject, quantity, measured, $"at most {Format(limit)}", measured <= limit);
    }

    public void AtLeast(string subject, string quantity, float measured, float limit)
    {
        Judge(subject, quantity, measured, $"at least {Format(limit)}", measured >= limit);
    }

    public string Build()
    {
        var builder = new StringBuilder("# Driving bench of RacingGameCasaEngine, in world units\n");
        builder.Append(_text);
        builder.Append("\n## Result\n").Append(Checks.ToString(CultureInfo.InvariantCulture)).Append(" checks, ")
            .Append(_missed.Count.ToString(CultureInfo.InvariantCulture)).Append(" missed\n");
        return builder.ToString();
    }

    private void Judge(string subject, string quantity, float measured, string rule, bool passed)
    {
        Checks++;
        if (!passed)
        {
            _missed.Add($"{subject} {quantity}: {Format(measured)}, {rule}");
        }

        Write(subject, quantity, measured, $"{(passed ? "ok  " : "MISS")} {rule}");
    }

    private void Write(string subject, string quantity, float measured, string verdict)
    {
        _text.Append($"{subject,-34} {quantity,-28} {Format(measured),10}  {verdict}".TrimEnd()).Append('\n');
    }

    private static string Format(float value)
    {
        string text = value.ToString("0.000", CultureInfo.InvariantCulture);
        return text == "-0.000" ? "0.000" : text;
    }

    private static string Percent(float value) => (value * 100f).ToString("0.0", CultureInfo.InvariantCulture) + "%";
}
