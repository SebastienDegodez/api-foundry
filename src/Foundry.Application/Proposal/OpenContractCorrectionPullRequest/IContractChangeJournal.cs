using Foundry.Application.Proposal.Published;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the raw reads and writes behind the trace of a pull request a person opened to correct or update a contract file
/// (E1.13, PRD §11 Audit): the clock, the team space's contract changes journal, the publisher of the opening, and the log of an entry it could
/// not keep.
/// It holds no rule and catches nothing: <see cref="ContractChangeTraces"/> decides.
/// </summary>
public interface IContractChangeJournal
{
    DateTimeOffset Now();

    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken);

    /// <summary>Publishes the opening, once journaled; a failing handler never fails the opening.</summary>
    Task PublishAsync(PullRequestOpened opened, CancellationToken cancellationToken);

    /// <summary>The journal could not keep the pull request opened; the opening stands.</summary>
    void NotKept(string file, string? failure);
}
