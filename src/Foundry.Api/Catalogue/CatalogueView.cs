using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue as JSON: each API with its name, version, protocol, owner (<c>team</c>, <c>common</c> or
/// <c>unknown</c>, and its teams) and import date, written <c>null</c> when Microcks gave none. <c>unknown</c> is only an
/// owner Foundry cannot tell; <c>common</c>, an API no team owns, of which only these facts are read (A4.2). Then its last verification (NFR-03): the date of the last pass, how many
/// whole minutes ago it ran at the clock of the instance (both <c>null</c> before the first pass), whether it is stale;
/// the protocols the protocol filter offers; and the « Changements récents » panel (FR-301): each comparison kept, the most
/// recent first, its API, the version in force and the version proposed, how many changes break a consumer, and when it
/// was compared. Each API carries the dated summary of its audit (EP-001-S03): <c>audit</c>, its <c>errors</c>,
/// <c>warnings</c>, <c>auditedAt</c> and <c>failedAt</c>, each <c>null</c> when there is none; never its detail. An API
/// without contract carries its <c>proposedContract</c> (EP-001-S15): the <c>state</c> of its review (<c>inReview</c>,
/// <c>accepted</c> or <c>rejected</c>) and the date it shows (<c>at</c>); <c>null</c> for an API with a contract. Each API
/// carries its contract / traffic divergences too (EP-001-S10): <c>divergences</c>, its <c>breaking</c>,
/// <c>nonBreaking</c> and <c>accepted</c> divergences, when they were checked (<c>checkedAt</c>) and how many whole
/// minutes ago (<c>ageMinutes</c>), each <c>null</c> when no traffic was observed; never a value of the traffic. Last,
/// <c>counts</c> (EP-001-S19): the APIs listed (<c>apis</c>), the teams that own them (<c>teams</c>) and, under the other
/// filters chosen, the APIs of each scope (<c>scopes</c>: <c>all</c>, <c>mine</c>, <c>common</c>); and <c>reliability</c>,
/// the « Fiabilité du catalogue » panel over the whole catalogue (EP-001-S20). Each API says whether a version proposed of it
/// breaks a consumer (<c>breaking</c>), each recent change what it changes (<c>headline</c>, <c>otherChanges</c>), and
/// <c>recentDivergences</c> lists the divergences no team accepted, the most recently seen first, ten at most (EP-001-S21).
/// <c>myTeams</c> names the team spaces of the person who asks (FR-501), empty when they have none.
/// </summary>
internal sealed record CatalogueView(
    IReadOnlyList<CatalogueApiView> Apis,
    DateTimeOffset? VerifiedAt,
    long? AgeMinutes,
    bool Stale,
    IReadOnlyList<string> Protocols,
    IReadOnlyList<RecentChangeView> RecentChanges,
    CatalogueCountsView Counts,
    CatalogueReliabilityView? Reliability,
    IReadOnlyList<RecentDivergenceView> RecentDivergences,
    IReadOnlyList<string> MyTeams)
{
    public static CatalogueView Of(CatalogueViewModel catalogue) =>
        new([.. catalogue.Apis.Select(api => new CatalogueApiView(
            api.Api.Name.Value, api.Api.Version.Value, api.Protocol, CatalogueOwnerView.Of(api.Owner), api.ImportedAt, api.Audit,
            CatalogueProposalView.Of(api.Proposal), CatalogueDivergencesView.Of(api.Divergences), api.Examples, api.Breaking))],
            catalogue.VerifiedAt, catalogue.Age is { } age ? (long)age.TotalMinutes : null, catalogue.Stale,
            [.. catalogue.Protocols.Select(protocol => protocol.Name)],
            [.. catalogue.RecentChanges.Select(RecentChangeView.Of)],
            new(catalogue.Counts.Apis, catalogue.Counts.Teams, new(catalogue.Counts.Scopes.All, catalogue.Counts.Scopes.Mine, catalogue.Counts.Scopes.Common)),
            CatalogueReliabilityView.Of(catalogue.Reliability),
            [.. catalogue.RecentDivergences.Select(divergence => new RecentDivergenceView(
                divergence.Api.Value, divergence.Operation, divergence.Rule, divergence.Part, divergence.Field, divergence.SeenAt))],
            [.. catalogue.MyTeams.Select(team => team.Value)]);
}

/// <summary>
/// A divergence line of the « Changements récents » panel as JSON (EP-001-S21): the API, the operation, the rule, the part
/// of the call and the field, empty for a status, and when the pass first saw it. Names only, never a value.
/// </summary>
internal sealed record RecentDivergenceView(string Api, string Operation, string Rule, string Part, string Field, DateTimeOffset SeenAt);

/// <summary>
/// The « Fiabilité du catalogue » panel as JSON (EP-001-S20): the REST contracts confronted with the traffic among those with
/// a contract, the examples replayed with success in Microcks, the APIs with an owner among every API; <c>null</c> before the
/// first pass.
/// </summary>
internal sealed record CatalogueReliabilityView(CatalogueShareView TrafficConfronted, int ReplayedExamples, CatalogueShareView Owned)
{
    public static CatalogueReliabilityView? Of(CatalogueReliabilityViewModel? reliability) => reliability is null
        ? null
        : new(new(reliability.TrafficConfronted.Count, reliability.TrafficConfronted.Of), reliability.ReplayedExamples, new(reliability.Owned.Count, reliability.Owned.Of));
}

/// <summary>A count among a total as JSON: <c>count</c> of <c>of</c>.</summary>
internal sealed record CatalogueShareView(int Count, int Of);

/// <summary>What the catalogue counts as JSON (EP-001-S19): the APIs listed, their teams, and the APIs of each scope under the other filters.</summary>
internal sealed record CatalogueCountsView(int Apis, int Teams, CatalogueScopeCountsView Scopes);

/// <summary>The APIs « Toutes », « Mes API » and « Sans propriétaire » would each list, as JSON.</summary>
internal sealed record CatalogueScopeCountsView(int All, int Mine, int Common);

/// <summary>
/// A line of the « Changements récents » panel as JSON, with the change that says what the version proposed changes
/// (<c>headline</c>, <c>null</c> when it found none) and how many other changes it found (<c>otherChanges</c>, EP-001-S21).
/// </summary>
internal sealed record RecentChangeView(string Api, string CurrentVersion, string ProposedVersion, int Breaking, DateTimeOffset ComparedAt, RecentChangeHeadlineView? Headline, int OtherChanges)
{
    public static RecentChangeView Of(RecentChangeViewModel change) => new(
        change.Api.Value, change.CurrentVersion, change.ProposedVersion, change.Breaking, change.ComparedAt,
        change.Headline is { } headline ? new(headline.Part, headline.Location, headline.Kind, headline.Value, headline.Sign, headline.Verdict) : null,
        change.OtherChanges);
}

/// <summary>A change as <c>diff.classifier v1</c> gave it, as JSON: the page writes it with the words of the « Changements » page.</summary>
internal sealed record RecentChangeHeadlineView(string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict);

/// <summary>An API of the catalogue as JSON.</summary>
internal sealed record CatalogueApiView(
    string Name,
    string Version,
    string Protocol,
    CatalogueOwnerView Owner,
    DateTimeOffset? ImportedAt,
    CatalogueAuditViewModel Audit,
    CatalogueProposalView? ProposedContract,
    CatalogueDivergencesView Divergences,
    CatalogueExamplesViewModel Examples,
    bool Breaking);

/// <summary>The dated review of the proposed contract of an API without contract as JSON; never its reason nor who decided.</summary>
internal sealed record CatalogueProposalView(string State, DateTimeOffset At)
{
    public static CatalogueProposalView? Of(CatalogueProposalViewModel? proposal) => proposal is null ? null : new(StateOf(proposal.State), proposal.At);

    private static string StateOf(ProposalReviewState state) => state switch
    {
        ProposalReviewState.Accepted => "accepted",
        ProposalReviewState.Rejected => "rejected",
        _ => "inReview",
    };
}

/// <summary>The contract / traffic divergences of an API of the catalogue as JSON, their age in whole minutes.</summary>
internal sealed record CatalogueDivergencesView(int? Breaking, int? NonBreaking, int? Accepted, DateTimeOffset? CheckedAt, long? AgeMinutes)
{
    public static CatalogueDivergencesView Of(CatalogueDivergencesViewModel divergences) =>
        new(divergences.Breaking, divergences.NonBreaking, divergences.Accepted, divergences.CheckedAt, divergences.Age is { } age ? (long)age.TotalMinutes : null);
}

/// <summary>The owner of an API of the catalogue as JSON: its kind and its teams.</summary>
internal sealed record CatalogueOwnerView(string Kind, IReadOnlyList<string> Teams)
{
    public static CatalogueOwnerView Of(ApiOwner owner) => new(KindOf(owner), [.. owner.Teams.Select(team => team.Value)]);

    private static string KindOf(ApiOwner owner) => owner.IsUnknown() ? "unknown" : owner.IsCommon() ? "common" : "team";
}
