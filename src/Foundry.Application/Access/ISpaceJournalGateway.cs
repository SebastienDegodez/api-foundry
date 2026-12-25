using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the team spaces (A2.2, principle 7), read to know them, and appended, never rewritten. The decision is
/// admitted again by those the journal holds under its lock (<see cref="SpaceRegister.Admit"/>), so that two administrators
/// never both create one space; one of an identifier already recorded is never kept twice.
/// </summary>
public interface ISpaceJournalGateway : IKeptSpacesGateway
{
    /// <summary>Records this decision under its identifier.</summary>
    Task RecordAsync(RoleDecisionId id, SpaceDecision decision, CancellationToken cancellationToken);
}
