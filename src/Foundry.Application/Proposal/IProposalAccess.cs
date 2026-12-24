using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case that changes a proposal finds it through: the proposals, and the rights of the user on the API each one is
/// about. <see cref="ChangeableProposals"/> asks both, so that no use case forgets the right.
/// </summary>
public interface IProposalAccess
{
    IProposalRepository Proposals();

    IUserAuthorization User();
}
