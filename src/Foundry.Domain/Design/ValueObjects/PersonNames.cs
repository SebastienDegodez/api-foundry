using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>Fictitious first and last names of a language, and the email address made of them on the domain reserved for examples.</summary>
internal sealed record PersonNames(ValueList<string> First, ValueList<string> Last)
{
    internal string FirstName(IDraws draws) => draws.OneOf(First);

    internal string LastName(IDraws draws) => draws.OneOf(Last);

    /// <summary><c>lea.durand@example.com</c>.</summary>
    internal string Email(IDraws draws) => Ascii(FirstName(draws)) + "." + Ascii(LastName(draws)) + "@example.com";

    private static string Ascii(string name) => PlainText.LowerCaseRoot(Unaccented.Of(name));
}
