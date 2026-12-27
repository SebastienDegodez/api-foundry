namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E1.9): what is expected of a contract whatever the rules a team chose, as
/// plain records. Synchronous while the downstream port it serves is. Implemented by ContractExpectationsReads.
/// </summary>
public interface IContractExpectations
{
    /// <summary>None when the text is not an OpenAPI 3.x document the audit can read.</summary>
    ContractExpectations? Read(string content);

    /// <summary>Why the audit cannot read this text; none when it can.</summary>
    ContractNotReadableReason? Flaw(string content);
}

/// <summary>
/// The statuses of the client errors expected of each operation (<c>GET /claims/{claimId}</c>: <c>404</c>), declared or not, and
/// whether a reference of the contract leads to nothing it declares.
/// </summary>
public sealed record ContractExpectations(IReadOnlyDictionary<string, IReadOnlyList<string>> Errors, bool HasBrokenReference);
