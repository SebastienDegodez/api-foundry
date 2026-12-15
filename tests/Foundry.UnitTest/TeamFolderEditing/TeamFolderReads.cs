using Foundry.Application.Proposal;
using Foundry.Infrastructure.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ContractTrafficCoverage;

namespace Foundry.UnitTest.TeamFolderEditing;

/// <summary>The reads of a team folder revision over a folder whose texts are in memory, with no memory and no journal.</summary>
internal static class TeamFolderReads
{
    internal static ITeamFolderRevisionSources Of(ITeamFolderFilesGateway files) =>
        new TeamFolderRevisionSources(files, new TeamSpaceMemory(new NoDictionaries(), IMemoryJournalGateway.None()));
}
