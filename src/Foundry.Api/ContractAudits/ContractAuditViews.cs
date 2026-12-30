using Foundry.Api.Proposals;
using Foundry.Api.Shared;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Proposal;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The audits of a team space (zones 1 and 2 of the Quality screen, E1.9, E1.18): the ruleset of the latest audit and the
/// rules disabled in it, each audited contract, their findings by type, the sources that did not answer and the contracts left out. Its times in
/// ISO-8601, UTC.
/// </summary>
internal sealed record AuditOverviewView(
    string Ruleset,
    IReadOnlyList<string> DisabledRules,
    IReadOnlyList<AuditOverviewView.AuditSummaryView> Contracts,
    IReadOnlyList<TypeTallyViewModel> Types,
    IReadOnlyList<string> Unreached,
    IReadOnlyList<string> Unreadable)
{
    /// <summary>One audited contract: its key, API, source, artifact, ruleset, counts in all and by type, time, and the part of its source.</summary>
    internal sealed record AuditSummaryView(
        string Key,
        string ApiName,
        string ApiVersion,
        string Source,
        string Artifact,
        string Ruleset,
        long Errors,
        long Warnings,
        IReadOnlyList<TypeTallyViewModel> Types,
        string AuditedAt,
        string Role);

    public static AuditOverviewView Of(AuditOverviewViewModel overview) => new(
        overview.Ruleset,
        overview.DisabledRules,
        [.. overview.Contracts.Select(summary => new AuditSummaryView(summary.Key, summary.ApiName, summary.ApiVersion, summary.Source, summary.Artifact,
            summary.Ruleset, summary.Errors, summary.Warnings, summary.Types, DecisionHistoryView.InstantText(summary.AuditedAt), summary.Role))],
        overview.Types,
        overview.Unreached,
        overview.Unreadable);
}

/// <summary>A page of the contracts of the audit, and all the rest of <see cref="AuditOverviewView"/>.</summary>
internal sealed record AuditOverviewPageView(
    string Ruleset,
    IReadOnlyList<string> DisabledRules,
    IReadOnlyList<AuditOverviewView.AuditSummaryView> Contracts,
    IReadOnlyList<TypeTallyViewModel> Types,
    IReadOnlyList<string> Unreached,
    IReadOnlyList<string> Unreadable,
    PageView Page)
{
    public static AuditOverviewPageView Of(AuditOverviewView overview, Paging paging)
    {
        var (rows, page) = paging.Cut(overview.Contracts);
        return new(overview.Ruleset, overview.DisabledRules, rows, overview.Types, overview.Unreached, overview.Unreadable, page);
    }
}

/// <summary>The audit of one contract (zone 3 of the Quality screen, E1.9): the contract, and each finding with its rule, version, family, level, arguments and places.</summary>
internal sealed record ContractAuditView(
    string Key,
    string ApiName,
    string ApiVersion,
    string Source,
    string Artifact,
    string AuditedAt,
    IReadOnlyList<ContractAuditView.AuditFindingView> Findings)
{
    /// <summary>One finding: the rule cited and what it saw.</summary>
    internal sealed record AuditFindingView(string Rule, int Version, string Citation, string Family, string Type, string Level, IReadOnlyList<string> Arguments, IReadOnlyList<AuditPlaceView> Places);

    /// <summary>One place: the operation or component, and its line.</summary>
    internal sealed record AuditPlaceView(string Site, string Kind, int Line);

    public static ContractAuditView Of(ContractAudited audited)
    {
        var contract = audited.Audit.Contract;
        return new ContractAuditView(audited.Key(), contract.Api.Name.Value, contract.Api.Version.Value, contract.Origin.Source.Identifier, contract.Origin.Artifact,
            DecisionHistoryView.InstantText(audited.AuditedAt), [.. audited.Audit.Report.Findings.Values.Select(Finding)]);
    }

    private static AuditFindingView Finding(Finding finding)
    {
        var identity = finding.Citation.Rule.Identity;
        return new AuditFindingView(identity.Id, identity.Version, identity.Text(), finding.Citation.Rule.Family.Identifier, finding.Type.Identifier, finding.Level.Identifier,
            finding.Observation.Arguments.Values, [.. finding.Observation.Locations.Values.Select(place => new AuditPlaceView(place.Site.Name, place.Site.Kind.Identifier, place.Line.Number))]);
    }
}

/// <summary>
/// The pull request a contract correction would open (E1.9, E1.15): the contract, its file and target, whether it can be
/// delivered, its diff, why each change, its title and body, the corrected text and its digest, its compatibility (E1.14) and the
/// checks of E1.10, as the application's records, written as they are.
/// </summary>
internal sealed record ContractCorrectionPreviewView(
    string Contract,
    string ApiName,
    string ApiVersion,
    string Source,
    string Path,
    ContractCorrectionPreviewView.CorrectionTargetView Target,
    bool Deliverable,
    string Branch,
    int AddedLines,
    int RemovedLines,
    IReadOnlyList<ContractCorrectionPreviewView.CorrectionDiffLineView> Diff,
    IReadOnlyList<CorrectionFinding> Corrections,
    long Corrected,
    string Title,
    string Body,
    string Revised,
    string Digest,
    ProposedCompatibility Compatibility,
    ContractCorrectionPreviewView.CorrectionChecksView Checks)
{
    /// <summary>The repository and base branch the pull request opens onto; empty names for a contract read in Microcks.</summary>
    internal sealed record CorrectionTargetView(string Forge, string Repository, string Base);

    /// <summary>A line of the diff: <c>ADDED</c>, <c>REMOVED</c> or <c>UNCHANGED</c>: the enumeration's name.</summary>
    internal sealed record CorrectionDiffLineView(string Kind, string Text);

    /// <summary>The checks of E1.10, as the application's <c>DeliveryVerdict</c> record.</summary>
    internal sealed record CorrectionChecksView(bool Deliverable, IReadOnlyList<CorrectionCheckView> Checks);

    /// <summary>A check: its code, its outcome and its findings.</summary>
    internal sealed record CorrectionCheckView(string Check, string Outcome, IReadOnlyList<CheckIssue> Findings);

    public static ContractCorrectionPreviewView Of(ContractCorrectionPreviewViewModel preview) => new(
        preview.Contract,
        preview.ApiName,
        preview.ApiVersion,
        preview.Source,
        preview.Path,
        new CorrectionTargetView(preview.Target.Forge, preview.Target.Repository, preview.Target.Base),
        preview.Deliverable,
        preview.Branch,
        preview.AddedLines,
        preview.RemovedLines,
        [.. preview.Diff.Select(line => new CorrectionDiffLineView(EnumText.Upper(line.Kind), line.Text))],
        preview.Corrections,
        preview.Corrected,
        preview.Title,
        preview.Body,
        preview.Revised,
        preview.Digest,
        preview.Compatibility,
        new CorrectionChecksView(preview.Checks.Deliverable, [.. preview.Checks.Checks.Select(check => new CorrectionCheckView(check.Check, check.Outcome, check.Findings))]));
}

/// <summary>The pull requests a team space opened to correct or update a contract (E1.13), most recent first.</summary>
internal sealed record ContractChangesView(IReadOnlyList<ContractChangesView.ContractChangeView> Changes)
{
    /// <summary>One pull request: how it changes which file, where it is, who opened it and when.</summary>
    internal sealed record ContractChangeView(string Change, string File, string Address, string Reviewer, string OpenedAt);

    public static ContractChangesView Of(ContractChangeHistoryViewModel history) => new(
        [.. history.Deliveries.Select(delivered => new ContractChangeView(delivered.Changed.Change.Text(), delivered.Changed.File.Value,
            delivered.Delivered.Address.Value, delivered.Delivered.Stamp.Reviewer.Name, DecisionHistoryView.InstantText(delivered.Delivered.Stamp.DecidedAt)))]);
}
