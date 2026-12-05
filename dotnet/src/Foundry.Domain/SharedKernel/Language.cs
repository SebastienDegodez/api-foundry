namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A language Foundry speaks, French or English (E1.21, §11 Langues). A person reads Foundry in their own language; a
/// team space writes its pull requests in its own. Never an input of generation: artefacts are never translated.
/// Shared kernel.
/// </summary>
public sealed class Language
{
    private Language(string tag)
    {
        Tag = tag;
    }

    public static Language French { get; } = new("fr");

    public static Language English { get; } = new("en");

    /// <summary>The language tag of the message file: <c>fr</c>, <c>en</c>.</summary>
    public string Tag { get; }

    /// <summary>
    /// The first supported language among a person's preferred ones, in their order of preference; English when none
    /// is supported.
    /// </summary>
    public static Language PreferredAmong(IReadOnlyList<string> languageTags) =>
        languageTags.Select(Supporting).OfType<Language>().FirstOrDefault() ?? English;

    private static Language? Supporting(string languageTag)
    {
        var primary = PlainText.Strip(languageTag).Split('-', 2)[0].ToLowerInvariant();
        return new[] { French, English }.FirstOrDefault(language => language.Tag == primary);
    }
}
