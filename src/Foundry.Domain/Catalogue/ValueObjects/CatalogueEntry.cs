using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One API of the catalogue: the API served and its dated facts, its import, which gives its owner and its date, the
/// state of its audit and its contract / traffic divergences (FR-101, FR-102, EP-001-S10).
/// </summary>
public sealed record CatalogueEntry(ServedApi Api, ApiFacts Facts)
{
    /// <summary>An API of the catalogue as Microcks imported it, never audited yet.</summary>
    public CatalogueEntry(ServedApi api, ApiImport import)
        : this(api, new ApiFacts(import, CatalogueAudit.None))
    {
    }

    public ApiImport Import => Facts.Import;

    public CatalogueAudit Audit => Facts.Audit;

    public TrafficDivergences Divergences => Facts.Divergences;

    /// <summary>The examples a merged pull request delivered for its version in force (EP-001-S07).</summary>
    public ApiExamples Examples => Facts.Examples;

    /// <summary>The proposed contract of an API without contract (EP-001-S15); none for an API with a contract.</summary>
    public ContractProposal? Proposal => Facts.Proposal;

    /// <summary>
    /// An API without contract, deduced from traffic (FR-107): served as its proposed contract names it, owned by the team
    /// that received the proposal, with no import date and never audited.
    /// </summary>
    public static CatalogueEntry WithoutContract(ServedApi api, ApiOwner owner, ContractProposal proposal) =>
        new(api, new ApiFacts(new ApiImport(owner, new ImportDate(null)), new ContractStanding(CatalogueAudit.None, proposal)));

    /// <summary>The same API with this state of its audit.</summary>
    public CatalogueEntry AuditedAs(CatalogueAudit audit) => this with { Facts = Facts.AuditedAs(audit) };

    /// <summary>The same API with these contract / traffic divergences.</summary>
    public CatalogueEntry ObservedAs(TrafficDivergences divergences) => this with { Facts = Facts.ObservedAs(divergences) };

    /// <summary>The same API with these delivered examples.</summary>
    public CatalogueEntry ExaminedAs(ApiExamples examples) => this with { Facts = Facts.ExaminedAs(examples) };

    /// <summary>
    /// The same API, owned by the space it is assigned to now (A4.1), else by the teams its repositories belong to (A2.8); one without
    /// contract stays with the team that received its proposal, unless its space is archived (A2.2).
    /// </summary>
    internal CatalogueEntry OwnedAs(Func<RepositoryName, ApiOwner> ownerOf, AssignedApis assigned) =>
        Proposal is null ? this with { Facts = Facts.OwnedAs(ownerOf, owner => assigned.OwnerOf(Name(), owner)) } : this with { Facts = Facts.OwnedAs(assigned.Unarchived) };

    /// <summary>The same API, its owner unknown when a repository tells it.</summary>
    internal CatalogueEntry OwnedByNobodyKnown() => this with { Facts = Facts.OwnedByNobodyKnown() };

    /// <summary>The first team owning this API that is among <paramref name="teams"/>; none without owner, for an unknown owner, or none among them.</summary>
    public TeamSpaceId? OwnerTeamAmong(IReadOnlyCollection<TeamSpaceId> teams) => Owner().FirstTeamAmong(teams);

    /// <summary>Whether this team owns this API with a contract, or may: its owner is unknown and an importer of it named a repository of this team.</summary>
    internal bool MayBelongTo(TeamSpaceId team, Func<RepositoryName, ApiOwner> ownerOf) => Proposal is null
        && (Owner().Teams.Contains(team) || (Owner().IsUnknown() && Import.Origin.Importers?.All.Any(repository => ownerOf(repository).Teams.Contains(team)) is true));

    /// <summary>
    /// What the company reads of this API while no team owns it (A4.2): its name, its protocol, its version, its owner and its import date;
    /// itself when a team owns it, or when its owner is unknown.
    /// </summary>
    internal CatalogueEntry AsTheCompanyReads() => Owner().IsCommon() ? new CatalogueEntry(Api, new ApiImport(Owner(), Imported())) : this;

    internal ApiName Name() => Api.Name();

    /// <summary>When the contract of this API without contract was proposed; none for an API with a contract.</summary>
    internal DateTimeOffset? ProposedAt() => Proposal?.ProposedAt();

    internal ApiVersion Version() => Api.Version();

    internal ImportDate Imported() => Facts.Imported();

    internal ApiOwner Owner() => Facts.Owner();

    /// <summary>Whether this entry and the other are the same API of the catalogue: the same name, whatever the version.</summary>
    internal bool IsTheSameApiAs(CatalogueEntry other) => Name() == other.Name();

    internal bool IsServedWith(ApiProtocol protocol) => Api.Protocol == protocol;

    internal bool HasUnacceptedDivergences() => Divergences.HasUnaccepted();

    /// <summary>The divergences of this API no team accepted, as lines of the « Changements récents » panel (EP-001-S21).</summary>
    internal IEnumerable<RecentDivergence> RecentDivergences() => Divergences.Seen.Select(seen => new RecentDivergence(Name(), seen));

    /// <summary>Whether it is a REST API with a contract, which a team owns or may own: the only contract the recette traffic confronts (EP-001-S20, A4.2).</summary>
    internal bool HasContractToConfront() => IsServedWith(ApiProtocol.Rest) && Proposal is null && !Owner().IsCommon();

    /// <summary>When its contract / traffic divergences were last checked; none when no traffic was observed (EP-001-S19).</summary>
    internal DateTimeOffset? LastVerifiedAt() => Divergences.CheckedAt();

    /// <summary>
    /// Whether <paramref name="version"/> comes after the version of this entry, both written as dotted numbers: the entry is
    /// the most recent version of its API, so such a version was never in force (FR-405).
    /// </summary>
    internal bool PrecedesVersion(ApiVersion version) => NumberedVersion.Precedes(Version(), version);

    internal ImportedVersion ImportedVersion() => new(Version(), Imported().At);
}
