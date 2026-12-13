using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Reads the <c>.foundry/mappings.yaml</c> of one team space: its section <c>gherkin</c> (PRD §10, §14).
/// </summary>
public interface ITeamMappingsGateway
{
    GherkinMappings Gherkin(TeamSpaceId teamSpaceId);

    /// <summary>The mappings of an instance that declares none: no scenario and no step is mapped.</summary>
    static ITeamMappingsGateway None() => new NoMappings();

    private sealed class NoMappings : ITeamMappingsGateway
    {
        public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();
    }
}
