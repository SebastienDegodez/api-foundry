namespace Foundry.Application.Design;

/// <summary>Refusal of a generation sent more feature files than the bound allows.</summary>
// Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
public sealed class TooManyScenarioFilesException(int most) : Exception(Reason + " " + most)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TooManyScenarioFiles";

    public int Most { get; } = most;
}
