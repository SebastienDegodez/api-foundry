using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractGrpc"/>: what the contract of a gRPC service describes, read by <see cref="IGrpcDescriptions"/>;
/// none when it cannot be read. No entry point: the catalogue's adapter calls it through the interface, the composition root registers it.
/// </summary>
public sealed class ContractGrpcDescriptions(IGrpcDescriptions descriptions) : IContractGrpc
{
    public ContractGrpc? Service(GrpcContractSource source)
    {
        try
        {
            return descriptions.Service(source);
        }
        catch (ContractNotReadableException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }
}
