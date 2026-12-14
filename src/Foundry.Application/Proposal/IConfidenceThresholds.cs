using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: « Under which confidence score is an item of this team space below its threshold, and does the team space
/// write that threshold validly? » (E4.3, E5.3). The composition root answers it from Team context's published
/// <c>RetrieveConfidenceThreshold</c>: the key <c>confidenceThreshold</c> of the team space's
/// <c>.foundry/config.yaml</c>, 0.80 when absent, 0.80 marked not valid when written wrongly or unreadable. Evolution
/// rule: additions only; the question and its answer keep their meaning.
/// </summary>
public interface IConfidenceThresholds
{
    /// <summary>The threshold of every team space, for a reader that holds none: 0.80.</summary>
    static readonly IConfidenceThresholds Unset = new UnsetConfidenceThresholds();

    ReviewThreshold Of(TeamSpaceId teamSpaceId);

    ValueTask<ReviewThreshold> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}

internal sealed class UnsetConfidenceThresholds : IConfidenceThresholds
{
    public ReviewThreshold Of(TeamSpaceId teamSpaceId) => ReviewThreshold.Unset;

    public ValueTask<ReviewThreshold> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReviewThreshold.Unset);
}
