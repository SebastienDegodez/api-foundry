using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The translation of Contract governance's published answers into Proposal's own records: field by field, in the same order,
/// with no rule (the anti-corruption layer of the governed adapters).
/// </summary>
internal static class GovernedViews
{
    internal static ContractCorrectionDraft Draft(ContractCorrectionViewModel correction) => new(
        correction.Contract,
        correction.Api,
        correction.Source,
        correction.Path,
        correction.Branch,
        correction.Current,
        correction.Revised,
        [.. correction.Corrections.Select(Finding)]);

    internal static ProposedCompatibility Compatibility(ContractCompatibilityViewModel compatibility) => new(
        compatibility.Algorithm,
        compatibility.Compatibility,
        compatibility.CurrentVersion,
        compatibility.SuggestedVersion,
        [.. compatibility.Changes.Select(Change)]);

    private static CorrectionFinding Finding(FindingCorrectionViewModel finding) => new(
        finding.Rule,
        finding.Citation,
        finding.Arguments,
        finding.Site,
        finding.Line,
        finding.Places,
        finding.Outcome,
        finding.Correction);

    private static ProposedCompatibilityChange Change(CompatibilityChangeViewModel change) => new(
        change.Operation,
        change.Part,
        change.Location,
        change.Kind,
        change.Value,
        change.Sign,
        change.Verdict);
}
