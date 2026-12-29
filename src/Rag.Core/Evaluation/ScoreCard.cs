using System.Text.RegularExpressions;

namespace Rag.Core.Evaluation;

/// <summary>Collects every target of a measurement, met or missed, for one table at the end.</summary>
public sealed class ScoreCard(TextWriter output)
{
    private readonly List<(string Part, bool IsMet, string Text)> _targets = [];

    /// <summary>What is being measured now. It names the targets that follow.</summary>
    public string Part { get; set; } = "";

    public int Met => _targets.Count(target => target.IsMet);

    public int Total => _targets.Count;

    /// <summary>Shows a target at once, and keeps it for the table.</summary>
    public void Show(bool isMet, string text)
    {
        _targets.Add((Part, isMet, text));
        output.WriteLine($"  {Word(isMet),-8}{text}");
    }

    public void ShowAll()
    {
        output.WriteLine($"All targets: {Met} of {Total} met\n");
        foreach (var (part, isMet, text) in _targets)
            output.WriteLine($"  {Word(isMet),-8}{part,-12}{Regex.Replace(text, " {2,}", " ")}");
    }

    private static string Word(bool isMet) => isMet ? "Met" : "MISSED";
}
