namespace Foundry.Domain.Catalogue;

/// <summary>An operation of a GraphQL API: its verb, and the field of the root type that gives it.</summary>
public sealed record GraphQlOperation(string Verb, GraphQlField Field)
{
    /// <summary>How a page names it (<c>QUERY film</c>): a query and a mutation may have the same name.</summary>
    public string Key() => KeyOf(Verb, Field.Name());

    public static string KeyOf(string verb, string name) => verb + " " + name;

    /// <summary>Its name alone, as Microcks names it (<c>film</c> for <c>QUERY film</c>).</summary>
    public static string NameIn(string key) => key[(key.IndexOf(' ', StringComparison.Ordinal) + 1)..];
}
