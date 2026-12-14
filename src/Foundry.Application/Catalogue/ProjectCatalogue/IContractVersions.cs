using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301): what a contract text is, as Contract governance publishes it,
/// the name of its API, its version, the print of its shape and its operations. None when the text is no OpenAPI 3.x
/// document or is beyond the bounds of its shape. Owned by the catalogue: the adapter asks the published use case.
/// </summary>
public interface IContractVersions
{
    IdentifiedContract? Identify(string content);
}
