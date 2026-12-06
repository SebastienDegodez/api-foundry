using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A value observed in traffic a person promotes into the dictionary it is proposed to, by a pull request (E4.7): that
/// dictionary and the value.
/// </summary>
public sealed record DictionaryAddition(string? Dictionary, string? Value) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId) =>
        revise.DictionaryValue(teamSpaceId, Dictionary, Value);
}
