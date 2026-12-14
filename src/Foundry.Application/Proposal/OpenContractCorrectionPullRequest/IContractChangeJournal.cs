using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the raw reads and writes behind the trace of a pull request a person opened to correct or update a contract file
/// (E1.13, PRD §11 Audit): the clock and the team space's contract changes journal. It holds no rule and catches nothing:
/// <see cref="ContractChangeTraces"/> decides, and logs what the journal cannot keep. Synchronous, like the journal it forwards to.
/// </summary>
public interface IContractChangeJournal
{
    DateTimeOffset Now();

    void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered);
}
