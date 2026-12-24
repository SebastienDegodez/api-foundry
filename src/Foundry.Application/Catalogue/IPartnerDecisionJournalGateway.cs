using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <c>DecidePartnerOpeningUseCase</c> and <c>DecidePartnerMaskUseCase</c> (FR-601, FR-602, Q1): the one journal of the
/// decisions about the partner companies, read to know what is open and what is masked, and appended, never rewritten; a
/// decision of an identifier already traced is never kept twice.
/// </summary>
public interface IPartnerDecisionJournalGateway : IKeptPartnerDecisionsGateway
{
    /// <summary>Traces this opening or closing under its identifier.</summary>
    Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken);

    /// <summary>
    /// Traces this answer under its identifier when the openings and closings kept before it admit it (<paramref name="admitted"/>), which the
    /// store asks while it holds the journal: of two answers at once, the second is decided on the first. One not admitted, or
    /// refused by an exception, traces nothing.
    /// </summary>
    Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken);

    /// <summary>Traces this masking or lifting under its identifier.</summary>
    Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken);
}
