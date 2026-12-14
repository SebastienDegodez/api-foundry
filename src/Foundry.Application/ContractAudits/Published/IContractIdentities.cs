using Foundry.Application.ContractAudits;
namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (FR-301): what a contract text is, as plain records (its API, its
/// version, the print of its shape and its operations). Synchronous while the downstream port it serves is. Implemented by
/// <see cref="ContractIdentities"/>.
/// </summary>
public interface IContractIdentities
{
    /// <summary>None when the text is not an OpenAPI 3.x document or is beyond the bounds of the shape.</summary>
    IdentifiedContract? Identify(string content);
}
