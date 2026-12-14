using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Reads the <c>.foundry/mappings.yaml</c> of one team space: its section <c>gherkin</c> (PRD §10, §14).
/// </summary>
public interface ITeamMappingsGateway
{
    GherkinMappings Gherkin(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="Gherkin"/>: the same mappings, read without blocking.</summary>
    ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
