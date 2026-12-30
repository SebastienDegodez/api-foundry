using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.GraphQl;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Reads what a contract describes in its text (<see cref="TranslatedEvents.IsWrittenIn"/>), one that names AsyncAPI nowhere without parsing it as such; a GraphQL schema by its first word that is none.</summary>
internal sealed class ParsedContractProtocols : IContractProtocols
{
    public ContractProtocol Of(SourceContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        if (TranslatedEvents.IsWrittenIn(contract.Content.Value))
        {
            return ContractProtocol.Events;
        }

        return TranslatedGraphQl.IsWrittenIn(contract.Content.Value) ? ContractProtocol.GraphQl : ContractProtocol.Rest;
    }
}
