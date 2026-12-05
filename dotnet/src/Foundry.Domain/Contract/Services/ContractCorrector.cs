using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// Decides the corrected version of a contract (E1.9) as a minimal patch (E1.15): for each finding of its last
/// audit, the edit that corrects it, read against the outline of the contract as it is now. <c>audit.references
/// v1</c> replaces the reference by the one component of its kind closest to it, at most two letters away;
/// <c>audit.error-responses v1</c> adds the response <c>400</c>. A finding the contract no longer holds at its place
/// is not corrected (<c>CONTRACT_CHANGED</c>); the other rules are never corrected automatically: examples come from
/// a generation, a rename changes the contract for its consumers (E1.14). Pure and deterministic.
/// </summary>
public sealed class ContractCorrector(ContractOutline contract)
{
    private static readonly RuleIdentity References = new("audit.references", 1);
    private static readonly RuleIdentity ErrorResponses = new("audit.error-responses", 1);

    /// <summary>One correction per finding, in the order of the findings.</summary>
    public CorrectionPlan Plan(Findings findings) =>
        new([.. findings.Values.Select(finding => new FindingCorrection(finding, Verdict(finding)))]);

    private CorrectionVerdict Verdict(Finding finding)
    {
        var rule = finding.Citation.Rule.Identity;
        if (rule.Equals(References))
        {
            return Reference(finding);
        }
        if (rule.Equals(ErrorResponses))
        {
            return Response(finding.Observation.Locations.Values[0]);
        }
        return CorrectionVerdict.Left(CorrectionOutcome.RuleNotCorrected);
    }

    private CorrectionVerdict Reference(Finding finding)
    {
        var place = finding.Observation.Locations.Values[0];
        bool Seen(Reference reference) =>
            reference.Location.Equals(place) && finding.Observation.Arguments.Values.Contains(reference.Target);
        return contract.References().Unresolved().FirstOrDefault(Seen) is { } unresolved
            ? Replacement(unresolved)
            : CorrectionVerdict.Left(CorrectionOutcome.ContractChanged);
    }

    private CorrectionVerdict Replacement(Reference reference) =>
        contract.References().ClosestDeclared(reference.Target) is { } pointer
            ? CorrectionVerdict.Corrected(new ReferenceReplacement(reference, pointer))
            : CorrectionVerdict.Left(CorrectionOutcome.NoCloseComponent);

    private CorrectionVerdict Response(Location place) =>
        contract.Operations().Values
            .Where(operation => operation.Location.Equals(place))
            .FirstOrDefault(operation => !operation.Responses().DeclareClientError()) is not null
            ? CorrectionVerdict.Corrected(new ResponseAddition(place, AddedResponse.BadRequest))
            : CorrectionVerdict.Left(CorrectionOutcome.ContractChanged);
}
