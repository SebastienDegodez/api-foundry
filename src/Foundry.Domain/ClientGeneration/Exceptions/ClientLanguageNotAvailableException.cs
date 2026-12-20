namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language asked for a typed client is not delivered yet: only <c>csharp</c> is (FR-410, EP-004-S02 Q1).
/// </summary>
public sealed class ClientLanguageNotAvailableException(string language) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLanguageNotAvailable";

    public string Language { get; } = language;
}
