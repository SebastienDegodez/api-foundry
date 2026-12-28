namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// The languages an instance offers its typed clients in (FR-410, FR-411): those its administrator chose among
/// <see cref="ClientLanguage.Delivered"/>, in their order, each once; every one of them unless they chose
/// (<see cref="All"/>). The list replaces the one of Foundry, it never adds to it.
/// </summary>
public sealed record OfferedLanguages
{
    private OfferedLanguages(IReadOnlyList<ClientLanguage> languages) => Languages = languages;

    /// <summary>Every language Foundry delivers: what an instance offers unless its administrator chose.</summary>
    public static OfferedLanguages All { get; } = new(ClientLanguage.Delivered);

    /// <summary>In the order they are shown, the first one chosen.</summary>
    public IReadOnlyList<ClientLanguage> Languages { get; }

    /// <summary>
    /// The languages these names give: one Foundry does not deliver is refused (<see cref="ClientLanguageNotAvailableException"/>),
    /// and so is a list that names none (<see cref="NoLanguageOfferedException"/>).
    /// </summary>
    public static OfferedLanguages Of(IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        ClientLanguage[] languages = [.. names.Select(ClientLanguage.Of).Distinct()];
        return languages.Length == 0 ? throw new NoLanguageOfferedException() : new OfferedLanguages(languages);
    }

    public bool Offers(ClientLanguage language) => Languages.Contains(language);

    /// <summary>Refuses a language the instance does not offer (<see cref="ClientLanguageNotOfferedException"/>).</summary>
    public void Require(ClientLanguage language)
    {
        if (!Offers(language))
        {
            throw new ClientLanguageNotOfferedException(language, Languages);
        }
    }
}
