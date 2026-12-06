using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>A unit of work that saves the proposal it commits to the repository.</summary>
public sealed class RepositoryUnitOfWork(IProposalRepository proposals) : IUnitOfWork
{
    public void Commit(DomainProposal proposal) => proposals.Save(proposal);
}
