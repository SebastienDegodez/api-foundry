using System.Globalization;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The language and country of a team space that the name, postal code, phone, country and currency generators follow
/// (PRD §9): <c>fr</c> is France, <c>en</c> the United States.
/// </summary>
public abstract class ValueLanguage
{
    private static readonly string[] FrenchFirstNames = ["Léa", "Hugo", "Chloé", "Louis", "Emma", "Gabriel", "Manon", "Jules", "Camille", "Arthur"];
    private static readonly string[] FrenchLastNames = ["Durand", "Martin", "Bernard", "Petit", "Moreau", "Lefèvre", "Garnier", "Roux", "Fournier", "Girard"];
    private static readonly string[] EnglishFirstNames = ["Emma", "Oliver", "Ava", "Noah", "Mia", "Liam", "Grace", "Ethan", "Chloe", "Henry"];
    private static readonly string[] EnglishLastNames = ["Smith", "Johnson", "Brown", "Taylor", "Walker", "Wright", "Harris", "Clarke", "Turner", "Parker"];
    private readonly CountryCodes codes;
    private readonly PersonNames names;

    private ValueLanguage(CountryCodes codes, PersonNames names)
    {
        this.codes = codes;
        this.names = names;
    }

    public static ValueLanguage French { get; } = new FrenchLanguage();

    public static ValueLanguage English { get; } = new EnglishLanguage();

    internal PersonNames Names => names;

    /// <summary>The language a team space names: <c>fr</c> is French, any other English.</summary>
    public static ValueLanguage Of(string code) => code == "fr" ? French : English;

    internal abstract string Phone(IDraws draws);

    internal abstract string PostalCode(IDraws draws);

    internal string Country() => codes.Country;

    internal string Currency() => codes.Currency;

    private static string Padded(int number, string format) => number.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>The ISO codes of a country and of its currency.</summary>
    private sealed record CountryCodes(string Country, string Currency);

    private sealed class FrenchLanguage()
        : ValueLanguage(
            new CountryCodes("FR", "EUR"),
            new PersonNames(
                new ValueList<string>(FrenchFirstNames),
                new ValueList<string>(FrenchLastNames)))
    {
        /// <summary>The fictitious range 01 99 00 of the ARCEP.</summary>
        internal override string Phone(IDraws draws) =>
            "+33 1 99 00 " + Padded(draws.Below(100), "D2") + " " + Padded(draws.Below(100), "D2");

        /// <summary>A department from 01 to 95, Corsica (20) left out, then three digits.</summary>
        internal override string PostalCode(IDraws draws)
        {
            var department = 1 + draws.Below(94);
            return Padded(department >= 20 ? department + 1 : department, "D2") + Padded(draws.Below(1000), "D3");
        }
    }

    private sealed class EnglishLanguage()
        : ValueLanguage(
            new CountryCodes("US", "USD"),
            new PersonNames(
                new ValueList<string>(EnglishFirstNames),
                new ValueList<string>(EnglishLastNames)))
    {
        /// <summary>The fictitious range 555-0100 to 555-0199.</summary>
        internal override string Phone(IDraws draws) => "+1 202 555 01" + Padded(draws.Below(100), "D2");

        internal override string PostalCode(IDraws draws) => Padded(10000 + draws.Below(90000), "D5");
    }
}
