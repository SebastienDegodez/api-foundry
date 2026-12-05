namespace Foundry.Domain.Proposal;

/// <summary>
/// What the checks of E1.10 read: what would leave Foundry and the contract it is designed from, when its producer
/// gave it.
/// </summary>
public sealed record DeliveryCandidate(DeliveryContent Content, SourceContract? Contract)
{
    public ProposedFiles Files()
    {
        return Content.Files();
    }

    public ProposedContent Proposed()
    {
        return Content.Content;
    }

    public DeliveryContent CheckedWith(IDeliveryChecks checks)
    {
        checks.Check(this).RequireDeliverable(this);
        return Content;
    }

    public DeliveryContent CheckedWholeWith(IDeliveryChecks checks)
    {
        checks.Check(this).ReadingItsContract().RequireDeliverable(this);
        return Content;
    }

    public CheckReport Report(IReadOnlyList<CheckResult> formatResults)
    {
        return new CheckReport(this, new CheckResults([.. formatResults, .. ContentChecks.Of(Content)]));
    }
}
