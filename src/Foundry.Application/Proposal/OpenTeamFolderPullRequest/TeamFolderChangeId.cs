using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The identifier of a team folder change a person opens as a pull request (E5.3): the edit and the base branch it is
/// opened onto. The entry point has both before it opens the pull request, and reads the opening back by them: the edit
/// gives the revised file again, and so its branch.
/// </summary>
public sealed record TeamFolderChangeId(TeamFolderEdit Edit, RepositoryBranch Base);
