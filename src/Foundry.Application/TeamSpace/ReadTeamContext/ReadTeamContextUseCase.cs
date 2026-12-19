namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ReadTeamContextQuery"/> (FR-203, FR-205, NFR-02): the team context of the space the person
/// consented the agent for, and of no other. Reads, never writes.
/// </summary>
public sealed class ReadTeamContextUseCase(ITeamFolderGateway folder, ITeamAuditRulesGateway rules, ITeamSkillFilesGateway skills)
{
    public Task<TeamContextViewModel> HandleAsync(ReadTeamContextQuery query, CancellationToken cancellationToken)
    {
        // Walking skeleton: the ports are read in DELIVER.
        GC.KeepAlive((folder, rules, skills, query));
        return Task.FromResult(new TeamContextViewModel([], null));
    }
}
