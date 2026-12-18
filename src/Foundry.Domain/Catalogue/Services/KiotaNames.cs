using System.Globalization;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The public names of the .NET client Kiota generates, as the contract determines them (FR-410, Q2): a name in Pascal
/// case, each run of letters and digits starting with a capital (<c>merchantReference</c> → <c>MerchantReference</c>,
/// <c>payment-methods</c> → <c>PaymentMethods</c>), and an operation as its HTTP method followed by <c>Async</c>
/// (<c>PostAsync</c>).
/// </summary>
internal static class KiotaNames
{
    /// <summary>The property Kiota names for this name of the contract.</summary>
    internal static string Property(string name) =>
        string.Concat(name.Split(Separators(name), StringSplitOptions.RemoveEmptyEntries).Select(Capitalized));

    /// <summary>The method Kiota names for this HTTP method: <c>POST</c> → <c>PostAsync</c>.</summary>
    internal static string Method(string verb) => Capitalized(verb.ToLowerInvariant()) + "Async";

    private static char[] Separators(string name) => [.. name.Where(character => !char.IsLetterOrDigit(character)).Distinct()];

    private static string Capitalized(string word) => char.ToUpper(word[0], CultureInfo.InvariantCulture) + word[1..];
}
