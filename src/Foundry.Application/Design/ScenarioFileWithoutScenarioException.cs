namespace Foundry.Application.Design;

/// <summary>
/// Refusal of a feature file that holds no scenario the Gherkin reader can read: a file that is not Gherkin, or a feature
/// without scenario (E1.3). It names the file.
/// </summary>
// Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
public sealed class ScenarioFileWithoutScenarioException(string path) : Exception(Reason + " " + path)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ScenarioFileWithoutScenario";

    public string Path { get; } = path;
}
