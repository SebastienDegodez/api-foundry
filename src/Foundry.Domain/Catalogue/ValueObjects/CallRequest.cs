namespace Foundry.Domain.Catalogue;

/// <summary>
/// The request of a verified example, as a migration guide calls it (FR-304, NFR-02): its address and its body, none when it
/// has none. A place of a change (<c>body</c> then the members, <c>query</c> then the parameter) is one the call can show
/// with and without what sits there.
/// </summary>
public sealed record CallRequest(CallAddress Address, CallValue? Body)
{
    private const string BodyPart = "body";
    private const string QueryPart = "query";

    /// <summary>Whether a change at this location adds or removes something the call writes: a member of its body or a query parameter.</summary>
    internal static bool Shows(IReadOnlyList<string> location) => location.Count > 1 && location[0] is BodyPart or QueryPart;

    /// <summary>Whether something sits at this location of the request (<see cref="Shows"/>).</summary>
    internal bool Holds(IReadOnlyList<string> location) => location[0] == QueryPart
        ? location.Count == 2 && Address.HasQuery(location[1])
        : Body is CallObject body && body.Has(Under(location));

    /// <summary>The same request without what sits at this location (<see cref="Shows"/>).</summary>
    internal CallRequest Without(IReadOnlyList<string> location) => location[0] == QueryPart
        ? this with { Address = Address.WithoutQuery(location[1]) }
        : this with { Body = ((CallObject)Body!).Without(Under(location)) };

    private static List<string> Under(IReadOnlyList<string> location) => [.. location.Skip(1)];
}
