using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the journal of the visibility of the APIs (A5.2, principle 7), read to know the visibility in force, and appended,
/// never rewritten; a decision of an identifier already recorded is never kept twice.
/// </summary>
public interface IApiVisibilityJournalGateway
{
    /// <summary>The decisions of this API, in the order they were recorded; none before the first one.</summary>
    Task<VisibilityDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken);

    /// <summary>Records this decision on the visibility of this API under its identifier.</summary>
    Task RecordAsync(ApiName api, VisibilityDecisionId id, VisibilityDecision decision, CancellationToken cancellationToken);
}
