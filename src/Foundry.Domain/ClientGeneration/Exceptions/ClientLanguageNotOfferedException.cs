namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The language asked for a typed client, or for an SDK repository, is one Foundry delivers, but the administrator of this
/// instance does not offer it (FR-410): only <paramref name="offered"/> are.
/// </summary>
public sealed class ClientLanguageNotOfferedException(ClientLanguage language, IReadOnlyList<ClientLanguage> offered) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "ClientLanguageNotOffered";

    public ClientLanguage Language { get; } = language;

    /// <summary>What is offered instead, as the person types it: <c>csharp, typescript</c>.</summary>
    public string Offered { get; } = string.Join(", ", offered.Select(found => found.Value));
}
