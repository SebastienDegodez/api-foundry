namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// Refusal: operations asked for the client that the contract does not name by an <c>operationId</c> (FR-401, EP-004-S04
/// AC-04, Q3), each named, before Kiota runs and before anything is written.
/// </summary>
public sealed class OperationsNotInContractException(IReadOnlyList<string> operations) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "OperationsNotInContract";

    /// <summary>The names asked that the contract does not hold, in the order asked.</summary>
    public IReadOnlyList<string> Operations { get; } = operations;
}
