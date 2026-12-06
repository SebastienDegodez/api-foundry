namespace Foundry.Domain.Proposal;

/// <summary>
/// Refusal of an approval while a check of E1.10 fails (P-I5). Carries the failed checks and their findings.
/// </summary>
public sealed class DeliveryBlockedException : Exception
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "DeliveryBlocked";

    private readonly CheckResults failed;

    internal DeliveryBlockedException(CheckResults failed) : base(Reason)
    {
        this.failed = failed;
    }

    public IReadOnlyList<CheckResult> Failed()
    {
        return failed.AsList();
    }
}
