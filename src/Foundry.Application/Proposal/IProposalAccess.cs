using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// What a use case that changes a proposal finds it through: the proposals, the rights of the user on the API each one is about, and
/// the APIs no team owns, which nobody changes (A4.2). <see cref="ChangeableProposals"/> asks them, so that no use case forgets one.
/// </summary>
public interface IProposalAccess
{
    IProposalRepository Proposals();

    IUserAuthorization User();

    /// <summary>The APIs no team owns now, as the catalogue shows them (A4.2).</summary>
    Task<IReadOnlySet<ApiName>> UnownedAsync(CancellationToken cancellationToken);
}
