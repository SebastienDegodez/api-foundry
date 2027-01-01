namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// The <c>.proto</c> files a pull request changes, beside the contract in force of a gRPC service (the text of a <c>GrpcContractText</c>), and the
/// full name of the service whose contract to make of both: that service, or its next version.
/// </summary>
public sealed record GrpcContractChange(string InForce, string Service, IReadOnlyList<GrpcContractFile> Files);

/// <summary>A <c>.proto</c> file of a repository: its path and its text.</summary>
public sealed record GrpcContractFile(string Path, string Text);
