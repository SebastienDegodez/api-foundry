using Foundry.Api.Proposals;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Proposal;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The audits of a team space (Java's <c>AuditOverview</c>, zones 1 and 2 of the Audit screen, E1.9, E1.18): the ruleset
/// of the latest audit and the rules disabled in it, each audited contract, the sources that did not answer and the
/// contracts left out. Its times as Java's <c>Instant</c> writes them.
/// </summary>
internal sealed record AuditOverviewView(
    string Ruleset,
    IReadOnlyList<string> DisabledRules,
    IReadOnlyList<AuditOverviewView.AuditSummaryView> Contracts,
    IReadOnlyList<string> Unreached,
    IReadOnlyList<string> Unreadable)
{
    /// <summary>One audited contract: its key, API, source, artifact, ruleset, counts, time, whether its API is common, and the part of its source.</summary>
    internal sealed record AuditSummaryView(
        string Key,
        string ApiName,
        string ApiVersion,
        string Source,
        string Artifact,
        string Ruleset,
        long Errors,
        long Warnings,
        string AuditedAt,
        bool Common,
        string Role);

    public static AuditOverviewView Of(AuditOverviewViewModel overview) => new(
        overview.Ruleset,
        overview.DisabledRules,
        [.. overview.Contracts.Select(summary => new AuditSummaryView(summary.Key, summary.ApiName, summary.ApiVersion, summary.Source, summary.Artifact,
            summary.Ruleset, summary.Errors, summary.Warnings, DecisionHistoryView.InstantText(summary.AuditedAt), summary.Common, summary.Role))],
        overview.Unreached,
        overview.Unreadable);
}

/// <summary>The audit of one contract (Java's <c>ContractAuditView</c>, zone 3 of the Audit screen, E1.9): the contract, and each finding with its rule, version, family, level, arguments and places.</summary>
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
    internal sealed record AuditFindingView(string Rule, int Version, string Citation, string Family, string Level, IReadOnlyList<string> Arguments, IReadOnlyList<AuditPlaceView> Places);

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
        return new AuditFindingView(identity.Id, identity.Version, identity.Text(), finding.Citation.Rule.Family.Identifier, finding.Level.Identifier,
            finding.Observation.Arguments.Values, [.. finding.Observation.Locations.Values.Select(place => new AuditPlaceView(place.Site.Name, place.Site.Kind.Identifier, place.Line.Number))]);
    }
}

/// <summary>
/// The pull request a contract correction would open (Java's <c>ContractCorrectionPreview</c>, E1.9, E1.15): the contract,
/// its file and target, whether it can be delivered, its diff, why each change, its title and body, the corrected text and
/// its digest, its compatibility (E1.14) and the checks of E1.10, as the application's records (Jackson writes them as they are).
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
    IReadOnlyList<FindingCorrectionViewModel> Corrections,
    long Corrected,
    string Title,
    string Body,
    string Revised,
    string Digest,
    ContractCompatibilityViewModel Compatibility,
    ContractCorrectionPreviewView.CorrectionChecksView Checks)
{
    /// <summary>The repository and base branch the pull request opens onto; empty names for a contract read in Microcks.</summary>
    internal sealed record CorrectionTargetView(string Forge, string Repository, string Base);

    /// <summary>A line of the diff: <c>ADDED</c>, <c>REMOVED</c> or <c>UNCHANGED</c>, as Jackson writes the Java enum.</summary>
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

/// <summary>The pull requests a team space opened to correct or update a contract (Java's <c>ContractChangesView</c>, E1.13), most recent first.</summary>
internal sealed record ContractChangesView(IReadOnlyList<ContractChangesView.ContractChangeView> Changes)
{
    /// <summary>One pull request: how it changes which file, where it is, who opened it and when.</summary>
    internal sealed record ContractChangeView(string Change, string File, string Address, string Reviewer, string OpenedAt);

    public static ContractChangesView Of(ContractChangeHistoryViewModel history) => new(
        [.. history.Deliveries.Select(delivered => new ContractChangeView(delivered.Changed.Change.Text(), delivered.Changed.File.Value,
            delivered.Delivered.Address.Value, delivered.Delivered.Stamp.Reviewer.Name, DecisionHistoryView.InstantText(delivered.Delivered.Stamp.DecidedAt)))]);
}
