using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the trusted pipelines (EP-007, principle 7), appended, never rewritten. Whoever only reads it holds
/// <see cref="ITrustedPipelinesGateway"/>.
/// </summary>
public interface IPipelineTrustJournalGateway : ITrustedPipelinesGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the pipelines as they stand while nobody else decides on them, so
    /// that of two persons who authorise one at once the second is refused. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<TrustedPipelines, PipelineDecision> decide, CancellationToken cancellationToken);
}
