using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Proposal;

/// <summary>Commits a changed proposal by saving it through the proposal repository: no transaction to open or roll back (a file store keeps one document per proposal).</summary>
public sealed class RepositoryUnitOfWork(IProposalRepository proposals) : IUnitOfWork
{
    public void Commit(Domain.Proposal.Proposal proposal) => proposals.Save(proposal);

    public ValueTask CommitAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken) =>
        proposals.SaveAsync(proposal, cancellationToken);
}
