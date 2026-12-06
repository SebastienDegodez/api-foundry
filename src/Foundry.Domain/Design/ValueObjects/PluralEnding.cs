namespace Foundry.Domain.Design;

/// <summary>
/// The English plural endings <c>path.naming v2</c> turns into the singular when it names a parameter after the word
/// before it (<c>categories</c> → <c>category</c>, <c>addresses</c> → <c>address</c>, <c>carts</c> → <c>cart</c>); a
/// word that ends with none stays as it is (<c>status</c>, <c>basis</c>).
/// </summary>
internal sealed class PluralEnding
{
    private readonly string plural;
    private readonly string singular;

    private PluralEnding(string plural, string singular)
    {
        this.plural = plural;
        this.singular = singular;
    }

    private static IReadOnlyList<PluralEnding> Values { get; } =
    [
        new("ies", "y"), new("sses", "ss"), new("xes", "x"), new("ches", "ch"), new("shes", "sh"), new("ss", "ss"),
        new("us", "us"), new("is", "is"), new("s", ""),
    ];

    internal static string SingularOf(string word) =>
        Values.FirstOrDefault(ending => ending.EndsLonger(word))?.ReplacedIn(word) ?? word;

    private bool EndsLonger(string word) => word.Length > plural.Length && word.EndsWith(plural, StringComparison.Ordinal);

    private string ReplacedIn(string word) => word[..(word.Length - plural.Length)] + singular;
}
