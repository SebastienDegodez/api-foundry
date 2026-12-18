namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="PrepareVersionReplaysUseCase"/> (FR-302): opens, in the repository of the pull request that proposes a
/// version, the replay pull request that writes the examples of the delivery as examples of that version, from the branch
/// that pull request targets, by the forge of the repository; the replay already opened from its branch stands for it
/// (Q2). Answers the address of the replay pull request. Refused with <see cref="CatalogueRepositoryUnavailableException"/>
/// when the forge does not open it.
/// </summary>
public interface IReplayPullRequestsGateway
{
    /// <summary>Opens the replay pull request of this delivery, or finds the one opened from its branch; its address.</summary>
    ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken);
}
