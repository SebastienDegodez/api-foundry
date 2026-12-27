using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the journal of the validation by another team (A4.7, principle 7), read, and appended, never rewritten.</summary>
public interface IOtherTeamValidationJournalGateway : IKeptOtherTeamValidationGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from what holds, while nobody else decides on it and while no
    /// claim is made nor answered: once disabled, no validation by another team follows. Nothing when it decides nothing.
    /// </summary>
    Task RecordAsync(OtherTeamValidationDecisionId id, Func<OtherTeamValidation, OtherTeamValidationDecision?> decide, CancellationToken cancellationToken);
}
