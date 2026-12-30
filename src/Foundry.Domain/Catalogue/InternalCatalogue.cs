using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The internal view of the catalogue (FR-101, FR-102, FR-301): its entries (<see cref="CatalogueEntries"/>, one per API
/// name) and the pass of the projection that read them, with the comparisons of the versions proposed it kept.
/// </summary>
public sealed class InternalCatalogue
{
    private readonly CataloguePass pass;

    private InternalCatalogue(CatalogueEntries entries, CataloguePass pass)
    {
        Entries = entries;
        this.pass = pass;
    }

    public CatalogueEntries Entries { get; }

    public DateTimeOffset ProjectedAt => pass.At;

    /// <summary>The comparisons of the versions proposed before their merge, the most recent first.</summary>
    public VersionComparisons Comparisons => pass.Comparisons;

    /// <summary>The replays of the versions proposed this pass kept (FR-302).</summary>
    public VersionReplays Replays => pass.Replays;

    /// <summary>The versions proposed available on the mock, as the passes saw them in Microcks (FR-305).</summary>
    public MockAvailabilities Availabilities => pass.Availabilities;

    /// <summary>The calls of the old and the new version of each API by calling service, as the last count kept them (FR-305).</summary>
    public VersionCalls VersionCalls => pass.Proposed.Calls;

    /// <summary>The versions the passes saw in force (FR-405).</summary>
    public VersionsInForce InForce => pass.InForce;

    /// <summary>
    /// The most recent comparison of this API with another version; none while no pull request proposes one (FR-301): a change that keeps
    /// the version, as a GraphQL API often makes, has no old version to leave.
    /// </summary>
    public VersionComparison? LatestComparisonOf(ApiName api) => Comparisons.Of(api).Latest().FirstOrDefault();

    /// <summary>Since when the version this comparison proposes is available on the mock; none while Microcks does not hold it (FR-305).</summary>
    public DateTimeOffset? AvailableSince(VersionComparison comparison) => Availabilities.Since(comparison.Replayed());

    /// <summary>
    /// Whether this version of an API the catalogue holds was in force, so that it is served to a typed client's generator
    /// (FR-405, EP-004-S04 Q1): the version in force, or one before it. Never a version ranked after the one in force, nor
    /// one a pull request proposes that no merged pull request proposed, unless a pass saw it in force: such a version was
    /// only proposed.
    /// </summary>
    public bool HasBeenInForce(ApiIdentity version)
    {
        ArgumentNullException.ThrowIfNull(version);
        return Entries.Named(version.Name) is { } entry
            && (entry.Version() == version.Version || (!entry.PrecedesVersion(version.Version) && IsMoreThanProposed(version)));
    }

    /// <summary>
    /// The version in force of this API, the one its SDK follows (FR-405, EP-007): the one the catalogue holds; none for an API
    /// it does not hold, whose contract is only proposed from its traffic, or whose version Microcks serves for a pull request
    /// nobody merged.
    /// </summary>
    public ApiVersion? VersionInForceOf(ApiName api) =>
        Entries.Named(api) is { Proposal: null } entry && IsMoreThanProposed(entry.Api.Identity) ? entry.Version() : null;

    /// <summary>
    /// The last version of this API that was in force, the one its SDK is compared with (EP-007): the version in force, still while
    /// Microcks serves a version a pull request proposes; none for an API without history (<see cref="HistoryOf"/>).
    /// </summary>
    public ApiVersion? LastVersionInForceOf(ApiName api) => HistoryOf(api)?.Versions.InForce;

    /// <summary>
    /// What Foundry knows of the past of this API (FR-301): each version that was in force, seen by a pass or compared; none for an API it
    /// does not hold, whose contract is only proposed, or no version of which was in force.
    /// </summary>
    public VersionHistory? HistoryOf(ApiName api) => HistoryOf(api, Comparisons.WithReplacedOf(api));

    /// <summary>
    /// The same past, with the version of another name a merged pull request brought it after: that of a gRPC service, whose version is in
    /// its package, which a client of the former version asks what changed since.
    /// </summary>
    public VersionHistory? HistoryFromFormerOf(ApiName api) => HistoryOf(api, Comparisons.WithReplacedOf(api).After(Comparisons.Bringing(api)));

    private VersionHistory? HistoryOf(ApiName api, VersionComparisons comparisons)
    {
        if (Entries.Named(api) is not { Proposal: null } entry)
        {
            return null;
        }

        return InForceOf(entry, comparisons) is { } inForce ? new VersionHistory(KnownVersions.Of(PastOf(api, comparisons, inForce), inForce), comparisons) : null;
    }

    /// <summary>
    /// What Foundry told of the change that brought the version in force of this API (<see cref="VersionHistory.LastChange"/>). A version
    /// in force that Microcks holds beside an older one is not the first, even when no pass ever saw that one in force: nobody told its change.
    /// </summary>
    public LastChange LastChangeOf(ApiName api)
    {
        var told = HistoryOf(api)?.LastChange() ?? LastChange.None;
        return told is LastChange.None && VersionInForceOf(api) is not null && !Entries.IsFirstVersion(api) ? LastChange.NotTold : told;
    }

    /// <summary>
    /// The version in force of this entry: its own, unless Microcks serves it for a pull request nobody merged; then the last one a pass saw
    /// in force, or without memory the one its most recent comparison started from.
    /// </summary>
    private ApiVersion? InForceOf(CatalogueEntry entry, VersionComparisons comparisons) => IsServedForAProposal(entry.Api.Identity)
        ? InForce.Of(entry.Name()).LastOrDefault() ?? comparisons.FirstOrDefault()?.Versions().Current
        : entry.Version();

    /// <summary>
    /// The versions of this API that were in force, in the order they came: first those its comparisons started from, or that a merged pull
    /// request brought under a number before the one in force, then those a pass saw. A version merged under another number or
    /// under a name counts once a pass sees it: until then nothing tells that Microcks imported it.
    /// </summary>
    private IEnumerable<ApiVersion> PastOf(ApiName api, VersionComparisons comparisons, ApiVersion inForce)
    {
        var merged = comparisons.Merged().Select(comparison => comparison.Versions().Proposed).Where(version => NumberedVersion.Precedes(version, inForce));
        var started = comparisons.Merged().Concat(comparisons).Select(comparison => comparison.Versions().Current).Where(version => !IsServedForAProposal(new ApiIdentity(api, version)));
        IReadOnlyList<ApiVersion> seen = [.. InForce.Of(api)];
        return started.Concat(merged).Except(seen).Concat(seen);
    }

    /// <summary>Whether Microcks holds this version for the replays of a pull request nobody merged, without its being in force.</summary>
    private bool IsServedForAProposal(ApiIdentity version) => InForce.OnlyProposed.Contains(version) || !IsMoreThanProposed(version);

    /// <summary>Whether a pass saw it in force, or no pull request alone proposes it, a version set apart whose comparison is gone included.</summary>
    private bool IsMoreThanProposed(ApiIdentity version) => InForce.Hold(version) || !(InForce.OnlyProposed.Contains(version) || Comparisons.OnlyPropose(version));

    /// <summary>The first team owning the API of this name that is among <paramref name="teams"/>; none for an API it does not hold, one without owner or of an unknown owner, or none among them.</summary>
    public TeamSpaceId? OwnerTeamOf(ApiName api, IReadOnlyCollection<TeamSpaceId> teams) => Entries.Named(api)?.OwnerTeamAmong(teams);

    /// <summary>The names of the APIs this team owns, alone or with another one, in alphabetical order.</summary>
    public IReadOnlyList<ApiName> ApisOf(TeamSpaceId team) => [.. Entries.Where(entry => entry.OwnerTeamAmong([team]) is not null).Select(entry => entry.Name())];

    /// <summary>
    /// The versions proposed whose replay is to open (FR-302): each version a pull request still open proposes, whose replay
    /// is not opened yet, of an API this catalogue holds, whose version in force has a verified example of an operation the
    /// new version keeps.
    /// </summary>
    public IEnumerable<ReplaySource> ReplaysToOpen() => Sources().Where(source => Replays.Of(source.Comparison) is null);

    /// <summary>
    /// The replays whose version was proposed again before its merge (Q2): each replay not imported yet whose version the
    /// most recent comparison, its pull request still open, compared with other shapes; their pull request is rewritten.
    /// </summary>
    public IEnumerable<ReplayToRewrite> ReplaysToRewrite() =>
        Sources()
            .Select(source => Replays.Of(source.Comparison) is { } replay && replay.IsBehind(source.Comparison) ? new ReplayToRewrite(replay, source) : null)
            .OfType<ReplayToRewrite>();

    /// <summary>
    /// The replays whose test to read (FR-302, Q4 of the replayed impact): each replay kept, named after the version in force
    /// its examples come from, <c>rejeu-2.3.0</c>, even once the version replayed is the one in force; none whose version in
    /// force is unknown.
    /// </summary>
    public IEnumerable<ReplayUnderTest> ReplaysUnderTest() =>
        Replays.Select(replay => replay.Proposal.Test is { } test ? new ReplayUnderTest(replay, test) : null).OfType<ReplayUnderTest>();

    /// <summary>
    /// What the replays write from: the most recent comparison of each version proposed, its pull request still open, of an
    /// REST API this catalogue holds, whose version in force has a verified example of an operation the new version keeps: a
    /// replay sends requests, which an Events API does not receive.
    /// </summary>
    private IEnumerable<ReplaySource> Sources() =>
        Comparisons
            .Where(comparison => !comparison.IsMerged())
            .DistinctBy(comparison => comparison.Replayed())
            .Select(comparison => Entries.Named(comparison.Api()) is { } entry && entry.Api.HasOpenApiContract() ? new ReplaySource(comparison, entry) : null)
            .OfType<ReplaySource>()
            .Where(source => !source.Selection().IsEmpty());

    /// <summary>
    /// The names this catalogue holds that belong to the company (FR-607): its APIs, those once in force included, the teams that
    /// own them, the repositories of their contracts and of the versions proposed, and the services seen calling a version.
    /// </summary>
    internal IEnumerable<string> Names() =>
    [
        .. Entries.Select(entry => entry.Name().Value),
        .. InForce.Select(version => version.Name.Value),
        .. Entries.SelectMany(entry => entry.Owner().Teams).Select(team => team.Value),
        .. Entries.Select(entry => entry.Import.Repository).Concat(Comparisons.Concat(Comparisons.Replaced).Select(comparison => comparison.PullRequest().Repository))
            .OfType<RepositoryName>().SelectMany(InternalNames.NamesOf),
        .. VersionCalls.Select(call => call.Service.Text),
    ];

    /// <summary>The names of the private APIs none of these teams owns, which a person of these teams is never told of (A5.2, NFR-A02).</summary>
    public IReadOnlySet<ApiName> HiddenFrom(IReadOnlyCollection<TeamSpaceId> teams, PrivateApis privates) =>
        Entries.Where(entry => privates.Hides(entry, teams)).Select(entry => entry.Name()).ToHashSet();

    /// <summary>
    /// The names of the private APIs an administrator of these teams is not told of to assign them (A4.1): those hidden from them but the
    /// ones no team owns, which nobody else could give a team.
    /// </summary>
    public IReadOnlySet<ApiName> UnassignableBy(IReadOnlyCollection<TeamSpaceId> teams, PrivateApis privates) =>
        Entries.Where(entry => privates.Hides(entry, teams) && !entry.Owner().IsCommon()).Select(entry => entry.Name()).ToHashSet();

    /// <summary>The names of the private APIs this catalogue holds no more, whose team it cannot tell.</summary>
    public IReadOnlySet<ApiName> GonePrivate(PrivateApis privates) => privates.GoneFrom(Entries).ToHashSet();

    /// <summary>
    /// The catalogue as a person of these teams sees it (A5.2, NFR-A02): without the private APIs none of these teams owns,
    /// nor their comparisons and replays; the same catalogue when none is hidden from them.
    /// </summary>
    public InternalCatalogue SeenBy(IReadOnlyCollection<TeamSpaceId> teams, PrivateApis privates) => Without(HiddenFrom(teams, privates));

    /// <summary>Whether a person of this team reads this comparison: none of the APIs it tells of is hidden from them (A5.2, NFR-A02).</summary>
    public bool Shows(VersionComparison comparison, TeamSpaceId team, PrivateApis privates) => !comparison.TellsOfOne(HiddenFrom([team], privates));

    /// <summary>The same catalogue without the APIs of these names, nor their comparisons and replays.</summary>
    public InternalCatalogue Without(IReadOnlySet<ApiName> names) => new(Entries.Except(names), pass with { Proposed = pass.Proposed.Except(names) });

    /// <summary>
    /// Whether the partners this API is open to read it, or would if it were not deleted (A2.9): never one private to its team (A5.2) nor one
    /// no team owns (A4.2). One this catalogue holds no more counts as read: they would read it once it is imported again.
    /// </summary>
    public bool ShowsOutside(ApiName api, PrivateApis privates) => Entries.Named(api)?.Owner().IsCommon() is not true && !privates.Hold(api);

    /// <summary>
    /// The same catalogue, each API no team owns with its four facts alone, without its comparisons nor its replays (A4.2): what anyone of
    /// the company reads of it, whatever the pass kept.
    /// </summary>
    public InternalCatalogue WithoutDetailOfTheUnowned() =>
        new(Entries.Each(entry => entry.AsTheCompanyReads()), pass with { Proposed = pass.Proposed.Except(Entries.Unowned()) });

    /// <summary>The same catalogue, of the same pass, with these replays.</summary>
    public InternalCatalogue WithReplays(VersionReplays replays) => new(Entries, pass with { Proposed = pass.Proposed.WithReplays(replays) });

    /// <summary>The same catalogue, with these calls of each version by calling service (FR-305).</summary>
    public InternalCatalogue WithVersionCalls(VersionCalls calls) => new(Entries, pass with { Proposed = pass.Proposed.WithCalls(calls) });

    /// <summary>The verification of this catalogue, its pass, as seen at <paramref name="now"/>.</summary>
    public CatalogueVerification VerificationAt(DateTimeOffset now) => CatalogueVerification.Of(ProjectedAt, now);

    /// <summary>The state of the audit this catalogue keeps for the API of the same name as the entry (FR-102).</summary>
    public CatalogueAudit AuditOf(CatalogueEntry entry) => Entries.AuditOf(entry);

    /// <summary>
    /// The catalogue of these imported APIs, as the pass made at <paramref name="projectedAt"/> read them, with no
    /// comparison. It expects the raw imports, every version Microcks holds of each name: it keeps the most recent of each
    /// and tells the first versions from the number of versions of a name, so entries already reduced to one per name would
    /// make every name a first version (<see cref="Of(CatalogueEntries, CataloguePass)"/> keeps them as they are).
    /// </summary>
    public static InternalCatalogue Of(IEnumerable<CatalogueEntry> entries, DateTimeOffset projectedAt) =>
        new(CatalogueEntries.MostRecentOf(entries), new CataloguePass(projectedAt, VersionComparisons.None));

    /// <summary>The same catalogue, of the same pass, each entry as <paramref name="changed"/> makes it (EP-001-S07).</summary>
    public InternalCatalogue WithEach(Func<CatalogueEntry, CatalogueEntry> changed) => new(Entries.Each(changed), pass);

    /// <summary>The repositories the importers of its APIs read or lost, each once.</summary>
    public IReadOnlyCollection<RepositoryName> ImportingRepositories() =>
        [.. Entries.Select(entry => entry.Import.Origin.Importers).OfType<ImportingRepositories>().SelectMany(importers => importers.All).Distinct()];

    /// <summary>The same catalogue, each API owned by the space it is assigned to now, else by the teams its repositories belong to (A2.8, A4.1, API ownership rule); itself when it knows no importer, none is assigned and no space is archived (A2.2).</summary>
    public InternalCatalogue OwnedAs(Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned) =>
        assigned.TellOwners || Entries.Any(entry => entry.Import.Origin.Importers is not null) ? WithEach(entry => entry.OwnedAs(ownerOf, assigned)) : this;

    /// <summary>
    /// The APIs with a contract to transfer to another space before this one is archived (A2.2): those it owns, alone or not, and those of an
    /// unknown owner that a repository of this space may still import, since nobody can tell that they are not its own; and those of
    /// <paramref name="assigned"/> to it that this catalogue holds no more, since it owns them all the same. Those of these names are counted alone.
    /// </summary>
    public ApisToTransfer ToTransferFrom(TeamSpaceId space, IReadOnlyCollection<ApiName> assigned, Func<RepositoryName, ApiOwner> ownerOf, IReadOnlySet<ApiName> untold)
    {
        List<ApiName> held =
        [
            .. Entries.Where(entry => entry.MayBelongTo(space, ownerOf)).Select(entry => entry.Name()),
            .. assigned.Where(api => Entries.Named(api) is null),
        ];
        return new ApisToTransfer(held.Except(untold), held.Count(untold.Contains));
    }

    /// <summary>The names of the APIs that would have no owner any more if their owners were told so (A4.2), in alphabetical order; never one that has none already.</summary>
    public IReadOnlyList<ApiName> LeftUnownedUnder(Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned) =>
        [.. OwnedAs(ownerOf, assigned).Entries.Unowned().Except(Entries.Unowned()).OrderBy(api => api.Value, StringComparer.Ordinal)];

    /// <summary>The names of the APIs that would have no owner if their repositories, owned so, told it alone, none being assigned (A4.2).</summary>
    public IReadOnlySet<ApiName> UnownedWithoutAssignment(Func<RepositoryName, ApiOwner> ownerOf) => OwnedAs(ownerOf, AssignedApis.None).Entries.Unowned();

    /// <summary>The same catalogue while nobody can tell which team a repository belongs to: no API imported admits a team.</summary>
    public InternalCatalogue OwnedByNobodyKnown() => WithEach(entry => entry.OwnedByNobodyKnown());

    /// <summary>
    /// The same catalogue, each API whose version in force did not change since <paramref name="previous"/> with the examples
    /// kept of it, until this pass reads them again: a reader between the two never finds an API without its examples (FR-104).
    /// </summary>
    public InternalCatalogue WithExamplesOf(InternalCatalogue? previous) =>
        previous is null ? this : WithEach(entry => previous.Entries.Named(entry.Name()) is { } kept && kept.Version() == entry.Version() ? entry.ExaminedAs(kept.Examples) : entry);

    /// <summary>
    /// The same catalogue, which remembers the versions <paramref name="previous"/> remembered, those it had in force, which a
    /// document written before this memory does not name, and those in force at this pass (FR-405).
    /// </summary>
    public InternalCatalogue RememberingInForce(InternalCatalogue? previous) =>
        new(Entries, pass with
        {
            Timeline = pass.Timeline with { InForce = (previous?.InForce.SeenIn(previous.Entries, previous.Comparisons) ?? VersionsInForce.None).SeenIn(Entries, Comparisons) },
        });

    /// <summary>The catalogue of these entries, as this pass read them.</summary>
    public static InternalCatalogue Of(CatalogueEntries entries, CataloguePass pass) => new(entries, pass);
}
