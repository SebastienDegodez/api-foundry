using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The text a string field's name calls for, first match wins: email, IBAN, SIRET, SIREN, phone, first name, last name,
/// postal code, country, currency; in the language and country of the team space.
/// </summary>
internal sealed class NamedValues
{
    private static readonly string[] EmailWords = ["email"];
    private static readonly string[] IbanWords = ["iban"];
    private static readonly string[] SiretWords = ["siret"];
    private static readonly string[] SirenWords = ["siren"];
    private static readonly string[] PhoneWords = ["phone"];
    private static readonly string[] FirstnameWords = ["firstname"];
    private static readonly string[] LastnameWords = ["lastname"];
    private static readonly string[] ZipWords = ["zip", "postalcode"];
    private static readonly string[] CountryWords = ["country"];
    private static readonly string[] CurrencyWords = ["currency"];
    private readonly ValueList<NameRule> rules;

    internal NamedValues(ValueLanguage language)
    {
        var names = language.Names;
        rules = new[]
        {
            new NameRule(new ValueList<string>(EmailWords), names.Email),
            new NameRule(new ValueList<string>(IbanWords), CheckDigits.FrenchIban),
            new NameRule(new ValueList<string>(SiretWords), CheckDigits.Siret),
            new NameRule(new ValueList<string>(SirenWords), CheckDigits.Siren),
            new NameRule(new ValueList<string>(PhoneWords), language.Phone),
            new NameRule(new ValueList<string>(FirstnameWords), names.FirstName),
            new NameRule(new ValueList<string>(LastnameWords), names.LastName),
            new NameRule(new ValueList<string>(ZipWords), language.PostalCode),
            new NameRule(new ValueList<string>(CountryWords), draws => language.Country()),
            new NameRule(new ValueList<string>(CurrencyWords), draws => language.Currency()),
        }.ToValueList();
    }

    /// <summary>The text for a field name in lower case, letters and digits only; null when no rule matches.</summary>
    internal string? ValueOf(string normalizedName, IDraws draws) =>
        rules.FirstOrDefault(rule => rule.Matches(normalizedName))?.Value(draws);

    /// <summary>The words a field name contains to get the rule's value.</summary>
    private sealed record NameRule(ValueList<string> Words, Func<IDraws, string> Value)
    {
        internal bool Matches(string normalizedName) => Words.Any(word => normalizedName.Contains(word, StringComparison.Ordinal));
    }
}
