using System.Text.RegularExpressions;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The text of a team's <c>.foundry/config.yaml</c> (PRD §10), as written. It reads its confidence threshold, the top-level
/// key <c>confidenceThreshold</c>, whether the team allows automatic acceptance, <c>autoAccept: true</c>, and automatic
/// merge, <c>autoMerge: true</c>, and revises the threshold by replacing only the value on that line, or by adding that line
/// at its end when the key is absent: every other line stays byte for byte (E5.3). It also revises, line by line, the pull
/// request language (<c>prLanguage</c>) and the retention of the traffic (<c>retentionDays</c> of the block <c>traffic</c>)
/// of the Settings screen (PRD §19, §11 Languages and Données).
/// </summary>
public sealed partial record ConfigurationText(string Value)
{
    private const string Key = "confidenceThreshold: ";

    private static readonly ConfigurationSetting Language = ConfigurationSetting.TopLevel("prLanguage");
    private static readonly ConfigurationSetting Retention = ConfigurationSetting.Under("traffic", "retentionDays");

    /// <summary>Its threshold; the default one when it names none.</summary>
    public ConfidenceThreshold Threshold()
    {
        var line = ThresholdLine().Match(Value);
        return line.Success ? ConfidenceThreshold.Written(WithoutQuotes().Replace(line.Groups[2].Value, "")) : ConfidenceThreshold.Unset();
    }

    /// <summary>
    /// Whether the team allows Foundry to accept items on its own above its threshold (E4.3, E1.13): only a single YAML
    /// document whose last top-level <c>autoAccept</c> line says <c>true</c>, and which writes its
    /// <c>confidenceThreshold</c> explicitly, does; an absent key, any other value, a later <c>autoAccept: false</c> and a
    /// second document allow nothing.
    /// </summary>
    public bool AllowsAutomaticAcceptance() => IsSingleDocument() && ThresholdLine().IsMatch(Value) && AllowedBy(AutomaticAcceptance());

    /// <summary>
    /// Whether the team also lets Foundry merge on the forge the pull request it opened for a proposal the rule accepted
    /// whole (E4.3, E1.13): only while it allows automatic acceptance, and only by its last top-level <c>autoMerge: true</c>
    /// line; anything else allows nothing.
    /// </summary>
    public bool AllowsAutomaticMerge() => AllowsAutomaticAcceptance() && AllowedBy(AutomaticMerge());

    /// <summary>The same configuration with this threshold.</summary>
    public ConfigurationText WithThreshold(ConfidenceThreshold threshold)
    {
        var line = ThresholdLine().Match(Value);
        return line.Success
            ? new ConfigurationText(Value[..line.Index] + line.Groups[1].Value + threshold.Text() + Value[(line.Index + line.Length)..])
            : new ConfigurationText(EndedValue() + Key + threshold.Text() + Ending());
    }

    /// <summary>The same configuration with this pull request language.</summary>
    public ConfigurationText WithLanguage(PullRequestLanguage language) => new(Language.WrittenIn(Value, language.Code));

    /// <summary>The same configuration with this retention of the traffic.</summary>
    public ConfigurationText WithRetention(RetentionDays retention) => new(Retention.WrittenIn(Value, retention.Text()));

    private bool AllowedBy(Regex key)
    {
        var last = key.Matches(Value).Select(line => line.Groups[1].Value).LastOrDefault();
        return last is not null && Allowed().IsMatch(last);
    }

    /// <summary>No document marker after its first content: a leading <c>---</c> only.</summary>
    private bool IsSingleDocument() =>
        DocumentMarker().Matches(Value).All(marker => !Content().IsMatch(Value[..marker.Index]));

    private string EndedValue() => Value.Length == 0 || Value.EndsWith('\n') ? Value : Value + Ending();

    /// <summary>The line ending the configuration writes: <c>\r\n</c> when it has one.</summary>
    private string Ending() => Value.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";

    [GeneratedRegex(JavaLineAnchors.LineStart + "autoAccept:(" + JavaLineAnchors.AnyCharacter + "*)" + JavaLineAnchors.LineEnd, RegexOptions.CultureInvariant)]
    private static partial Regex AutomaticAcceptance();

    [GeneratedRegex(JavaLineAnchors.LineStart + "autoMerge:(" + JavaLineAnchors.AnyCharacter + "*)" + JavaLineAnchors.LineEnd, RegexOptions.CultureInvariant)]
    private static partial Regex AutomaticMerge();

    [GeneratedRegex(@"\A[ \t]+true[ \t]*(?:#" + JavaLineAnchors.AnyCharacter + @"*)?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Allowed();

    [GeneratedRegex(JavaLineAnchors.LineStart + @"(?:---|\.\.\.)(?:[ \t]" + JavaLineAnchors.AnyCharacter + "*)?" + JavaLineAnchors.LineEnd, RegexOptions.CultureInvariant)]
    private static partial Regex DocumentMarker();

    [GeneratedRegex(JavaLineAnchors.LineStart + @"[ \t]*" + JavaLineAnchors.NotSpaceNorHash, RegexOptions.CultureInvariant)]
    private static partial Regex Content();

    [GeneratedRegex(JavaLineAnchors.LineStart + "(confidenceThreshold:[ \\t]*)(\"[^\"\\r\\n]*\"|'[^'\\r\\n]*'|" + JavaLineAnchors.NotSpaceNorHash + "*)", RegexOptions.CultureInvariant)]
    private static partial Regex ThresholdLine();

    /// <summary>Java <c>replaceAll("^[\"']|[\"']$", "")</c>: a quote opening the text, a quote closing it (before a final line terminator too).</summary>
    [GeneratedRegex(@"\A[""']|[""'](?=(?:\r\n|[\n\r\u0085\u2028\u2029])?\z)", RegexOptions.CultureInvariant)]
    private static partial Regex WithoutQuotes();
}
