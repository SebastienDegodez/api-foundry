using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The APIs of the catalogue, first-class collection (FR-101, FR-102): one entry per API name, the one
/// <see cref="VersionPrecedence"/> ranks first with its owner and its import date, sorted by name regardless of case.
/// Names are told apart exactly: <c>Orders</c> and <c>orders</c> are two entries. It knows the names Microcks holds in
/// one version alone: their entry is the first version of its name (FR-301, Q3).
/// </summary>
public sealed class CatalogueEntries : IEnumerable<CatalogueEntry>
{
    private static readonly Comparer<ApiName> Alphabetical = Comparer<ApiName>.Create(CompareNames);

    private readonly IReadOnlyList<CatalogueEntry> entries;
    private readonly HashSet<ApiName> firstVersions;

    private CatalogueEntries(IEnumerable<CatalogueEntry> entries, IEnumerable<ApiName> firstVersions)
    {
        this.entries = [.. entries];
        this.firstVersions = firstVersions.ToHashSet();
    }

    /// <summary>The catalogue before its first pass: no API.</summary>
    public static CatalogueEntries None { get; } = new([], []);

    /// <summary>The entries of these imported APIs: the most recent of each name, in alphabetical order.</summary>
    public static CatalogueEntries MostRecentOf(IEnumerable<CatalogueEntry> imports)
    {
        var names = imports.GroupBy(entry => entry.Name()).ToList();
        return new(
            names.Select(MostRecent).OrderBy(entry => entry.Name(), Alphabetical),
            names.Where(versions => versions.Count() == 1).Select(versions => versions.Key));
    }

    /// <summary>These entries, one per name, as a pass kept them, with the names that are a first version.</summary>
    public static CatalogueEntries Of(IEnumerable<CatalogueEntry> entries, IEnumerable<ApiName> firstVersions) =>
        new(entries.OrderBy(entry => entry.Name(), Alphabetical), firstVersions);

    /// <summary>
    /// The divergences of these entries no team accepted, the most recently seen first, at most <paramref name="most"/>
    /// (EP-001-S21); seen in the same hour, by API name, then in the order the pass gave them.
    /// </summary>
    public IReadOnlyList<RecentDivergence> RecentDivergences(int most) =>
        [.. entries.SelectMany(entry => entry.RecentDivergences()).OrderByDescending(recent => recent.Seen.SeenAt).Take(most)];

    /// <summary>The entries the filter keeps, in the same order.</summary>
    public CatalogueEntries KeptBy(CatalogueFilter filter) => new(entries.Where(filter.Keeps), firstVersions);

    /// <summary>The entries but those of these names, in the same order (A5.2).</summary>
    public CatalogueEntries Except(IReadOnlySet<ApiName> names) => new(entries.Where(entry => !names.Contains(entry.Name())), firstVersions.Except(names));

    /// <summary>Whether an entry of this name is among these.</summary>
    public bool Holds(ApiName name) => Named(name) is not null;

    /// <summary>The entries in this state of their contract, in the same order (EP-001-S10, EP-001-S15).</summary>
    public CatalogueEntries KeptBy(ContractState state) => new(entries.Where(state.Keeps), firstVersions);

    /// <summary>The same entries in this order, with the same first versions (EP-001-S19).</summary>
    public CatalogueEntries OrderedBy(CatalogueOrder order) => new(order.Sort(entries), firstVersions);

    /// <summary>How many of these entries the scope keeps (EP-001-S19).</summary>
    public int CountIn(CatalogueScope scope) => entries.Count(entry => scope.Keeps(entry.Owner()));

    /// <summary>How many of these entries are REST APIs with a contract, the contracts the traffic can confront (EP-001-S20).</summary>
    public int ContractCount() => entries.Count(entry => entry.HasContractToConfront());

    /// <summary>
    /// How many of these REST contracts met recette traffic in the window of the divergences (EP-001-S20): the entries whose
    /// divergences were checked, which the pass keeps for a REST API with a contract only.
    /// </summary>
    public int ConfrontedContractCount() => entries.Count(entry => entry.LastVerifiedAt() is not null);

    /// <summary>How many examples of these entries are verified: reviewed and replayed with success in Microcks (EP-001-S20).</summary>
    public int VerifiedExampleCount() => entries.Sum(entry => entry.Examples.VerifiedCount());

    /// <summary>How many of these entries a team owns, never one without owner nor of an unknown owner (EP-001-S20, A4.2).</summary>
    public int OwnedCount() => entries.Count(entry => entry.Owner().Teams.Count > 0);

    /// <summary>The names of the APIs no team owns, never one of an unknown owner (A4.2).</summary>
    public IReadOnlySet<ApiName> Unowned() => entries.Where(entry => entry.Owner().IsCommon()).Select(entry => entry.Name()).ToHashSet();

    /// <summary>How many teams own these entries: a team once whatever its APIs, none without owner or for an unknown owner (EP-001-S19).</summary>
    public int TeamCount() => entries.SelectMany(entry => entry.Owner().Teams).Distinct().Count();

    /// <summary>
    /// These entries and the APIs without contract of these proposals (EP-001-S15, FR-107): for each name no entry holds,
    /// the most recent proposal by its date of proposal; a name an entry holds keeps its entry with contract. Sorted by
    /// name as the others.
    /// </summary>
    public CatalogueEntries With(IEnumerable<CatalogueEntry> withoutContract) =>
        new(entries.Concat(withoutContract
                .Where(proposed => !entries.Any(proposed.IsTheSameApiAs))
                .GroupBy(proposed => proposed.Name())
                .Select(MostRecentlyProposed))
            .OrderBy(entry => entry.Name(), Alphabetical), firstVersions);

    /// <summary>Each entry as <paramref name="changed"/> makes it, in the same order, with the same first versions.</summary>
    public CatalogueEntries Each(Func<CatalogueEntry, CatalogueEntry> changed) => new(entries.Select(changed), firstVersions);

    /// <summary>
    /// The names of the APIs this team owns, alone or with others (FR-601): never one without owner nor of an unknown owner.
    /// </summary>
    public IReadOnlySet<ApiName> OwnedBy(TeamSpaceId team) =>
        entries.Where(entry => entry.OwnerTeamAmong([team]) is not null).Select(entry => entry.Name()).ToHashSet();

    /// <summary>The entry of this name; none when the catalogue does not hold it.</summary>
    public CatalogueEntry? Named(ApiName name) => entries.FirstOrDefault(entry => entry.Name() == name);

    /// <summary>Whether Microcks holds this name in one version alone: its entry is the first version of its name.</summary>
    public bool IsFirstVersion(ApiName name) => firstVersions.Contains(name);

    /// <summary>Whether these hold a former version of this gRPC service, which Microcks names otherwise: it is not the first one, whatever its name says.</summary>
    public bool HoldFormerOf(ApiName name) =>
        entries.Any(entry => entry.Api.ServesGrpc() && new GrpcServiceName(name.Value).IsLaterThan(new GrpcServiceName(entry.Name().Value)));

    /// <summary>The state of the audit of the API of the same name as this entry; never audited when there is none.</summary>
    public CatalogueAudit AuditOf(CatalogueEntry entry) =>
        entries.Where(entry.IsTheSameApiAs).Select(kept => kept.Audit).FirstOrDefault(CatalogueAudit.None);

    public IEnumerator<CatalogueEntry> GetEnumerator() => entries.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static CatalogueEntry MostRecent(IEnumerable<CatalogueEntry> versions) => versions.Aggregate(VersionPrecedence.First);

    private static CatalogueEntry MostRecentlyProposed(IEnumerable<CatalogueEntry> proposals) =>
        proposals.MaxBy(proposal => proposal.ProposedAt())!;

    private static int CompareNames(ApiName? name, ApiName? other)
    {
        var ignoringCase = string.Compare(name?.Value, other?.Value, StringComparison.OrdinalIgnoreCase);
        return ignoringCase != 0 ? ignoringCase : string.CompareOrdinal(name?.Value, other?.Value);
    }
}
