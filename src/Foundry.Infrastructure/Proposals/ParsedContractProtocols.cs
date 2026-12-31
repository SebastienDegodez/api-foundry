using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.Proposals;

/// <summary>Reads what a contract describes in its text (<see cref="TranslatedEvents.IsWrittenIn"/>), one that names AsyncAPI nowhere without parsing it.</summary>
internal sealed class ParsedContractProtocols : IContractProtocols
{
    public bool DescribesMessages(SourceContract contract)
    {
        ArgumentNullException.ThrowIfNull(contract);
        return TranslatedEvents.IsWrittenIn(contract.Content.Value);
    }
}
