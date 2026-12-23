namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: paths the lock of Kiota includes that name no operation of the contract to generate from, removed or renamed
/// since (FR-405, EP-004-S04 AC-03), each named, before Kiota runs: Kiota would write a client without them and succeed.
/// </summary>
public sealed class LockedOperationsNotInContractException(IReadOnlyList<string> filters) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "LockedOperationsNotInContract";

    /// <summary>The paths of the lock, as Kiota wrote them: <c>/payments/{paymentId}/refunds#POST</c>.</summary>
    public IReadOnlyList<string> Filters { get; } = filters;
}
