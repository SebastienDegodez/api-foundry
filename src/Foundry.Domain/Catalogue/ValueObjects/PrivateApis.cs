using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs whose visibility in force is <see cref="ApiVisibility.Private"/> (A5.2, NFR-A02), first-class collection: an API
/// private to its owner team exists for no other person, signed in or not.
/// </summary>
public sealed class PrivateApis
{
    private readonly HashSet<ApiName> names;

    private PrivateApis(IEnumerable<ApiName> names)
    {
        this.names = [.. names];
    }

    /// <summary>Before the first decision: every API is internal.</summary>
    public static PrivateApis None { get; } = new([]);

    /// <summary>The APIs whose last decision made them private, among these journals of each API.</summary>
    public static PrivateApis Of(IEnumerable<KeyValuePair<ApiName, VisibilityDecisions>> decided) =>
        new(decided.Where(journal => journal.Value.Current == ApiVisibility.Private).Select(journal => journal.Key));

    /// <summary>
    /// Whether this entry is hidden from a person of these teams: private, and owned by none of them. A private API whose
    /// owner is no longer known is hidden from everyone.
    /// </summary>
    public bool Hides(CatalogueEntry entry, IReadOnlyCollection<TeamSpaceId> teams) =>
        Hold(entry.Name()) && entry.OwnerTeamAmong(teams) is null;

    /// <summary>Whether this API is one of them: no partner is told of it, opened to them or not.</summary>
    public bool Hold(ApiName api) => names.Contains(api);

    /// <summary>The private APIs these entries no longer name.</summary>
    internal IEnumerable<ApiName> GoneFrom(CatalogueEntries entries) => names.Where(api => entries.Named(api) is null);
}
