using Foundry.Application.Access;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IExistingSpaces"/> (A2.2): the spaces where a role or a right on an API was decided, those the settings bind
/// or a folder names (published by Team context) and those that hold proposals (published by Proposal and decision). It decides nothing.
/// </summary>
internal sealed class ExistingSpaces(
    IKeptRolesGateway roles, IKeptApiRightsGateway rights, IDeclaredTeamSpaces declared, IProposalTeamSpaces working, string administratorsGroup) : IExistingSpaces
{
    public async Task<IReadOnlyCollection<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken) =>
    [
        .. (await roles.ReadAllAsync(cancellationToken)).DecidedSpaces,
        .. (await rights.ReadAllAsync(cancellationToken)).Select(given => given.Space),
        .. await declared.DeclaredAsync(cancellationToken),
        .. await working.TeamSpacesAsync(cancellationToken),
    ];

    public IReadOnlyCollection<TeamSpaceId> Reserved() => TeamSpaceId.IsTeamSpace(administratorsGroup) ? [new TeamSpaceId(administratorsGroup)] : [];
}
