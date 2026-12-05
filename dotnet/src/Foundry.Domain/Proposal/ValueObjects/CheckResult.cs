using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The result of one check of E1.10: the check and what it found.</summary>
public sealed record CheckResult(DeliveryCheck Check, ValueList<CheckFinding> Findings)
{
    public static CheckResult Passed(DeliveryCheck check)
    {
        return new CheckResult(check, []);
    }

    public CheckOutcome Outcome()
    {
        if (Findings.Any(finding => finding.Reason.Fails()))
        {
            return CheckOutcome.Failed;
        }

        if (Findings.Count == 0)
        {
            return CheckOutcome.Passed;
        }

        return CheckOutcome.Flagged;
    }

    internal CheckResult Adding(IReadOnlyList<CheckFinding> more)
    {
        return new CheckResult(Check, Findings.Concat(more).ToValueList());
    }

    /// <summary>As the Java record: <c>CheckResult[check=..., findings=[...]]</c>.</summary>
    public override string ToString() => $"CheckResult[check={Check}, findings={Findings}]";

    internal bool Failed()
    {
        return Outcome() == CheckOutcome.Failed;
    }
}
