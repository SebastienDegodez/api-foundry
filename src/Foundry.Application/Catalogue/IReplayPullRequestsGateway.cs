namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="PrepareVersionReplaysUseCase"/> (FR-302): opens, in the repository of the pull request that proposes a
/// version, the replay pull request that writes the examples of the delivery as examples of that version, from the branch
/// that pull request targets, by the forge of the repository; the replay already opened from its branch stands for it. The
/// version proposed again before its merge (Q2), it rewrites the replay pull request open from that branch: its examples
/// file written again there, its body counting the examples of the delivery. Refused with
/// <see cref="CatalogueRepositoryUnavailableException"/> when the forge does not open or rewrite it, or when the proposing
/// pull request is no longer open.
/// </summary>
public interface IReplayPullRequestsGateway
{
    /// <summary>Opens the replay pull request of this delivery, or finds the one opened from its branch; its address.</summary>
    ValueTask<Uri> OpenAsync(ReplayDelivery delivery, CancellationToken cancellationToken);

    /// <summary>Rewrites the replay pull request open from the branch of this delivery (Q2); its address, none when none is open from that branch.</summary>
    ValueTask<Uri?> UpdateAsync(ReplayDelivery delivery, CancellationToken cancellationToken);
}
