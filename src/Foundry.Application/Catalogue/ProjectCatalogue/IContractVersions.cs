
namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301): what a contract text is, as Contract governance publishes it,
/// the name of its API, its version, the print of its shape and its operations. None when the text is no OpenAPI 3.x
/// nor AsyncAPI document, or is beyond the bounds of its shape. Owned by the catalogue: the adapter asks Contract governance's published interface.
/// </summary>
public interface IContractVersions
{
    ProposedVersionIdentity? Identify(string content);
}
