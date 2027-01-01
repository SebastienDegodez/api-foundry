namespace Foundry.Application.Catalogue;

/// <summary>
/// The <c>.proto</c> files a pull request changes, beside the contract in force of a gRPC service, and the full name of the service whose
/// proposed contract to make of both: that one, or its next version (FR-301).
/// </summary>
public sealed record ProposedGrpcFiles(string InForce, string Service, IReadOnlyList<PullRequestContract> Files);
