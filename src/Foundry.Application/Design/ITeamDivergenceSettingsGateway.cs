using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « How does this team space follow its divergences up? » (E2.6, E2.10, E2.13, PRD §10): the block
/// <c>divergences</c> of its own <c>.foundry/config.yaml</c>; the default for anything it does not set, or sets to a value
/// Foundry does not know.
/// </summary>
public interface ITeamDivergenceSettingsGateway
{
    DivergenceHandling HandlingOf(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="HandlingOf"/>: the same handling, read without blocking.</summary>
    ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
