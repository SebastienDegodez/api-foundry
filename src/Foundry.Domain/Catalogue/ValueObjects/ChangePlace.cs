using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Where a change sits in its operation, as <c>diff.classifier v1</c> places it: its part (<c>request</c> or the response status) and its location (<c>body</c>, <c>reason</c>).</summary>
public sealed record ChangePlace(MessagePart Part, ValueList<string> Location)
{
    private const string Request = "request";
    private const string ArrayItems = "[]";

    internal bool IsIn(string part) => Part.Text == part;

    /// <summary>
    /// The field it is, as the contract in force names it (FR-602): <c>body</c>, <c>lines</c>, <c>[]</c>, <c>sku</c> of the
    /// request is <c>lines[].sku</c> of its <c>body</c>, an alternative of <c>oneOf</c> or <c>anyOf</c> left out; none for the
    /// operation, a response or a body whole.
    /// </summary>
    internal FieldSpot? Spot()
    {
        var path = Location.Skip(1).Where((segment, rank) => !IsAlternative(segment) && !IsAlternative(Location[rank])).Aggregate(string.Empty, Joined);
        return path.Length == 0 ? null : new FieldSpot(Place(), path);
    }

    /// <summary>Whether this field is there, or under it: any field of a body or of a response whole.</summary>
    internal bool Holds(FieldSpot field) => Spot()?.Holds(field) ?? field.Place == Place();

    /// <summary>The names of the alternatives on its way, which are no fields: <c>Transfer</c>.</summary>
    internal IEnumerable<string> Alternatives() => Location.Skip(1).Where((_, rank) => IsAlternative(Location[rank]));

    /// <summary>The same place without the alternatives that are <paramref name="hidden"/>, each with the word that announces it: the field stays the same.</summary>
    internal ChangePlace Without(Predicate<string> hidden)
    {
        var left = Enumerable.Range(0, Location.Count).Where(rank => IsAlternativeAt(rank) && hidden(Location[rank])).ToHashSet();
        return this with { Location = [.. Location.Where((_, rank) => !left.Contains(rank) && !left.Contains(rank + 1))] };
    }

    private bool IsAlternativeAt(int rank) => rank > 0 && IsAlternative(Location[rank - 1]);

    /// <summary>Where a mask says it is: <c>body</c>, <c>query</c> or <c>response 201</c>.</summary>
    private string Place() => IsIn(Request) ? Location[0] : MaskableField.PlaceOf(Part.Text);

    private static bool IsAlternative(string segment) => segment is "[oneOf]" or "[anyOf]";

    private static string Joined(string path, string segment) => path.Length == 0 || segment == ArrayItems ? path + segment : path + "." + segment;

    internal IEnumerable<string> Fingerprint() => [Part.Text, string.Join('/', Location)];
}
