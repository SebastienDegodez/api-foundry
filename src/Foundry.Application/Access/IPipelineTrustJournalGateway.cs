using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the trusted pipelines (EP-007, principle 7), appended, never rewritten, read again on every call. One that cannot be read
/// trusts nobody (<see cref="TrustedPipelinesUnreadableException"/>).
/// </summary>
public interface IPipelineTrustJournalGateway
{
    /// <summary>The pipelines as the decisions tell them.</summary>
    Task<TrustedPipelines> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the pipelines as they stand while nobody else decides on them, so
    /// that of two persons who authorise one at once the second is refused. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<TrustedPipelines, PipelineDecision> decide, CancellationToken cancellationToken);
}
