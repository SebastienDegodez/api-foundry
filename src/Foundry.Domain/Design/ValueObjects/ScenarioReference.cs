using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A stable reference to a scenario: its feature's path and its normalized name, written
/// <c>features/pastry.feature#commander-un-millefeuille</c> (E1.3). The name, not the line, so that the reference survives
/// edits of the file.
/// </summary>
public sealed record ScenarioReference
{
    /// <summary>The reason given when a reference names no feature or no scenario.</summary>
    public const string NamesNoFeatureOrScenario = "scenario-reference-names-a-feature-and-a-scenario";

    /// <summary>The reason given when a text is not written <c>feature#scenario</c>.</summary>
    public const string NotWritten = "scenario-reference-is-written-feature-hash-scenario";

    private const char Separator = '#';
    private const string Unnamed = "scenario";
    private const string Placeholder = "\0";

    public ScenarioReference(string feature, string name)
    {
        Feature = string.IsNullOrWhiteSpace(feature) ? throw new ArgumentException(NamesNoFeatureOrScenario, nameof(feature)) : feature;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException(NamesNoFeatureOrScenario, nameof(name)) : name;
    }

    public string Feature { get; }

    public string Name { get; }

    /// <summary>
    /// The reference of the scenario of this name in this feature; a scenario whose name holds no letter or digit (Gherkin
    /// allows <c>Scenario:</c> alone) is named <c>scenario</c>.
    /// </summary>
    public static ScenarioReference Of(string feature, string scenarioName)
    {
        var normalized = Normalized(scenarioName);
        return new ScenarioReference(feature, normalized.Length == 0 ? Unnamed : normalized);
    }

    /// <summary>A reference as a mapping writes it: <c>path#name</c>.</summary>
    public static ScenarioReference Parse(string text) =>
        Parsed(text) ?? throw new ArgumentException(NotWritten, nameof(text));

    /// <summary>A reference as a mapping writes it, <c>path#name</c>; null when the text names no feature or no scenario.</summary>
    public static ScenarioReference? Parsed(string text)
    {
        var separator = text.LastIndexOf(Separator);
        if (separator < 0)
        {
            return null;
        }

        var feature = text[..separator];
        var scenario = Normalized(text[(separator + 1)..]);
        return string.IsNullOrWhiteSpace(feature) || scenario.Length == 0 ? null : new ScenarioReference(feature, scenario);
    }

    public string Text() => Feature + Separator + Name;

    /// <summary>
    /// Lower case, accents removed, each run of characters other than letters and digits one <c>-</c>, no <c>-</c> at either
    /// end: « Commander une pâtisserie » is <c>commander-une-patisserie</c>; letters of other scripts are kept.
    /// </summary>
    internal static string Normalized(string scenarioName)
    {
        var kept = Unaccented.Of(scenarioName).ToLowerInvariant().EnumerateRunes()
            .Select(rune => Rune.IsLetter(rune) || Rune.IsNumber(rune) ? rune.ToString() : Placeholder);
        return string.Join('-', string.Concat(kept).Split(Placeholder, StringSplitOptions.RemoveEmptyEntries));
    }
}
