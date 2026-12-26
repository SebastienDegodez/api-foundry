using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Port: the journal of the archiving of the team spaces (A2.2, principle 7), read, and appended, never rewritten.</summary>
public interface ISpaceArchiveJournalGateway : IKeptSpaceArchivesGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from the archives and from the APIs assigned as they stand at
    /// that very moment: nobody archives a space nor assigns an API meanwhile, on any replica, so that no API joins a space between the two.
    /// A refusal of it records nothing; a decision of an identifier already recorded is never kept twice.
    /// </summary>
    Task RecordAsync(RoleDecisionId id, Func<SpaceArchives, AssignedApis, SpaceArchiveDecision> decide, CancellationToken cancellationToken);
}
