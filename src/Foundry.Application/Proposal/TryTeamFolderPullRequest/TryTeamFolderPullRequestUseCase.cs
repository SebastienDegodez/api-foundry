#pragma warning disable CS9113, CA1822 // a stub: its tests come first
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

public sealed class TryTeamFolderPullRequestUseCase(IOpenTeamFolderSources reads, ITeamFolderRevisionSources sources, ITeamFolderWording wording)
{
    public ValueTask<TeamFolderChangePreviewViewModel> HandleAsync(TryTeamFolderPullRequestQuery query, CancellationToken cancellationToken) =>
        ValueTask.FromResult(new TeamFolderChangePreviewViewModel("", "", 0, 0, [], "", "", []));
}
