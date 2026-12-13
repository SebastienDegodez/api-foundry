using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IGenerationSettings"/> answered by Team context's open host service
/// <see cref="RetrieveGenerationSettingsUseCase"/> (E1.7, E1.16): the reads are delegated to it.
/// </summary>
public sealed class TeamGenerationSettings(RetrieveGenerationSettingsUseCase settings) : IGenerationSettings
{
    public GenerationSettings Of(TeamSpaceId teamSpaceId) => settings.Retrieve(teamSpaceId);

    public GenerationSettings? IfSeeded(TeamSpaceId teamSpaceId) => settings.RetrieveIfSeeded(teamSpaceId);
}
