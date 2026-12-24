using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The proposals of the store and the rights of the user of the request.</summary>
internal sealed class ProposalAccess(IProposalRepository proposals, IUserAuthorization user) : IProposalAccess
{
    public IProposalRepository Proposals() => proposals;

    public IUserAuthorization User() => user;
}
