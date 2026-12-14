using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Reads the <c>.foundry/mappings.yaml</c> of one team space: its section <c>gherkin</c> (PRD §10, §14).
/// </summary>
public interface ITeamMappingsGateway
{
    /// <summary>The mappings, read without blocking.</summary>
    ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
