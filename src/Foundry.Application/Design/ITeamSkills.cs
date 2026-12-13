using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the skills and agents a team space applies through its AI (E4.1), read by Test design's AI gap filling and example
/// generation. Test design reads no skill file itself: the composition root answers it through Team context's published query
/// <c>ITeamSpaceSkills</c>. Holds only the read Test design makes.
/// </summary>
public interface ITeamSkills
{
    TeamSkills Of(TeamSpaceId teamSpaceId);
}
