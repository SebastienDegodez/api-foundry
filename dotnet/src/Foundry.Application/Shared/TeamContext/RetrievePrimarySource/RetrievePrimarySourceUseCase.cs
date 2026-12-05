using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>The source of a contract a team space holds as primary: Microcks or its repository.</summary>
public sealed class RetrievePrimarySourceUseCase(ITeamContractSourcesGateway sources)
{
    public PrimarySource Retrieve(TeamSpaceId teamSpaceId) => sources.PrimarySource(teamSpaceId);
}
