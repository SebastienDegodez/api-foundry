using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.Grpc;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Reads what a contract describes in its text (<see cref="TranslatedEvents.IsWrittenIn"/>), one that names AsyncAPI nowhere without parsing it as such; a GraphQL schema by its first word that is none; else the <c>.proto</c> file of a gRPC service.</summary>
internal sealed class ParsedContractProtocols : IContractProtocols
{
    public ContractProtocol Of(SourceContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        if (TranslatedEvents.IsWrittenIn(contract.Content.Value))
        {
            return ContractProtocol.Events;
        }

        if (TranslatedGraphQl.IsWrittenIn(contract.Content.Value))
        {
            return ContractProtocol.GraphQl;
        }

        return TranslatedGrpc.Of(contract.Content.Value) is null ? ContractProtocol.Rest : ContractProtocol.Grpc;
    }
}
