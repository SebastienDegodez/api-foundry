namespace Foundry.Application.Design;

/// <summary>Refusal of a feature file longer than the bound allows, left unread; it names the file.</summary>
// Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
public sealed class ScenarioFileTooLongException(string path, int longest) : Exception(Reason + " " + path)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "ScenarioFileTooLong";

    public string Path { get; } = path;

    public int Longest { get; } = longest;
}
