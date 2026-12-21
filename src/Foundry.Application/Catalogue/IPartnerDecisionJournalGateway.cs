using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <c>DecidePartnerOpeningUseCase</c> (FR-601, Q1): the journal of the openings of the APIs to partner companies,
/// read to know what is open, and appended, never rewritten; a decision of an identifier already traced is never kept twice.
/// </summary>
public interface IPartnerDecisionJournalGateway : IKeptPartnerDecisionsGateway
{
    /// <summary>Traces this decision under its identifier.</summary>
    Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken);
}
