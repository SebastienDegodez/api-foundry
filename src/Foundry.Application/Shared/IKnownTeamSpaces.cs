using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// Whether Foundry knows a team space, whatever it was born from (A2.2), so that nothing is given to a space nobody has. In
/// <c>Shared</c>, as <see cref="IGivenSpaceNames"/>, and served by Access: Team context asks for it and Access already reads Team
/// context, so a query published by Access would close a loop between the two.
/// </summary>
public interface IKnownTeamSpaces
{
    /// <summary>Fails when one source of the spaces cannot be read: a space must not be taken for an unknown one.</summary>
    Task<bool> KnowsAsync(TeamSpaceId space, CancellationToken cancellationToken);
}
