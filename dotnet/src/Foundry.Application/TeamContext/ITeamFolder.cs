using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamContext;

/// <summary>Port: what the application reads of a team space's own folder (<c>.foundry</c>).</summary>
public interface ITeamFolder
{
    DictionaryNames Dictionaries(TeamSpaceId teamSpaceId);
}
