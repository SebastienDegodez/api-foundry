using Foundry.Application.Catalogue.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The proposals of the store, the rights of the user of the request, and the APIs without owner of the catalogue.</summary>
internal sealed class ProposalAccess(IProposalRepository proposals, IUserAuthorization user, IUnownedApis unowned) : IProposalAccess
{
    public IProposalRepository Proposals() => proposals;

    public IUserAuthorization User() => user;

    public Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken) => unowned.UnownedAsync(cancellationToken);
}
