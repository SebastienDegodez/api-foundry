using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The text a string field's name calls for, first match wins: email, IBAN, SIRET, SIREN, phone, first name, last name,
/// postal code, country, currency; in the language and country of the team space.
/// </summary>
internal sealed class NamedValues
{
    private readonly ValueList<NameRule> rules;

    internal NamedValues(ValueLanguage language)
    {
        var names = language.Names;
        rules =
        [
            new NameRule(["email"], names.Email),
            new NameRule(["iban"], CheckDigits.FrenchIban),
            new NameRule(["siret"], CheckDigits.Siret),
            new NameRule(["siren"], CheckDigits.Siren),
            new NameRule(["phone"], language.Phone),
            new NameRule(["firstname"], names.FirstName),
            new NameRule(["lastname"], names.LastName),
            new NameRule(["zip", "postalcode"], language.PostalCode),
            new NameRule(["country"], draws => language.Country()),
            new NameRule(["currency"], draws => language.Currency()),
        ];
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
