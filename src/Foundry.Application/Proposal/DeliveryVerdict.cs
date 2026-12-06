using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Published read model: whether a proposal may leave Foundry, and the verdict of each check of E1.10 in catalogue
/// order. Evolution rule: additions only; a reader ignores the checks it does not know.
/// </summary>
public sealed record DeliveryVerdict(bool Deliverable, ValueList<CheckVerdict> Checks)
{
    /// <summary>The verdict of a check report, in plain records.</summary>
    public static DeliveryVerdict Of(CheckReport report)
    {
        return new DeliveryVerdict(report.Deliverable(), report.Results().Select(Verdict).ToValueList());
    }

    private static CheckVerdict Verdict(CheckResult result)
    {
        return new CheckVerdict(result.Check.Code(), result.Outcome().ToString().ToLowerInvariant(),
            result.Findings.Select(finding => new CheckIssue(finding.Reason.Code(), finding.Path(), finding.Detail()))
                .ToValueList());
    }
}
