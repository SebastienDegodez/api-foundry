namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (E1.9): the client errors each operation of a contract is expected to
/// declare, whatever the rules a team chose. Synchronous while the downstream port it serves is. Implemented by
/// ContractExpectedErrors.
/// </summary>
public interface IContractExpectedErrors
{
    /// <summary>
    /// The statuses expected of each operation (<c>GET /claims/{claimId}</c>: <c>404</c>), declared or not; none when the text
    /// is not an OpenAPI 3.x document the audit can read.
    /// </summary>
    IReadOnlyDictionary<string, IReadOnlyList<string>>? ExpectedErrors(string content);
}
