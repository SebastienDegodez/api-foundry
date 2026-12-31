using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port of the description of the contract of a gRPC service, read alone, without fetching anything. Refuses with
/// <see cref="ContractNotReadableException"/> one it cannot read, that is not written in proto3, that does not describe the service, or that is beyond its bounds.
/// </summary>
public interface IGrpcDescriptions
{
    ContractGrpc Service(GrpcContractSource source);
}
