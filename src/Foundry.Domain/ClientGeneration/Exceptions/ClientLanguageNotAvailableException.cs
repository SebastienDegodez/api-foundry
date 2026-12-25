namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language asked for a typed client, or for an SDK repository, is not delivered yet (FR-410): only
/// <paramref name="delivered"/> are.
/// </summary>
public sealed class ClientLanguageNotAvailableException(string language, IReadOnlyList<ClientLanguage> delivered) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLanguageNotAvailable";

    public string Language { get; } = language;

    public IReadOnlyList<ClientLanguage> Delivered { get; } = delivered;
}
