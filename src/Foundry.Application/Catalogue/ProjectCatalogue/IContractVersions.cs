
namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of the comparison of proposed versions (FR-301): what a contract text is, as Contract governance publishes it,
/// the name of its API, its version, the print of its shape and its operations. None when the text is no OpenAPI 3.x
/// nor AsyncAPI document, or is beyond the bounds of its shape. Owned by the catalogue: the adapter asks Contract governance's published interface.
/// </summary>
public interface IContractVersions
{
    ProposedVersionIdentity? Identify(string content);

    /// <summary>The full names of the gRPC services these <c>.proto</c> files declare.</summary>
    IReadOnlyList<string> GrpcServices(IReadOnlyList<PullRequestContract> files);

    /// <summary>The contract of a gRPC service once these files are changed, as one text to identify and to compare; none when they change nothing of it.</summary>
    string? GrpcProposal(ProposedGrpcFiles proposed);
}
