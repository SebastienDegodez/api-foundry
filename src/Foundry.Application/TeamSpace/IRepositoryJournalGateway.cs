using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port: the journal of the administrators' decisions on the repositories of the team spaces (A2.8, principle 7), to which one is
/// appended, never rewritten; read through <see cref="IKeptRepositoriesGateway"/>.
/// </summary>
public interface IRepositoryJournalGateway : IKeptRepositoriesGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from what is held at that very moment: nobody else
    /// records meanwhile, so that a confirmation always answers the owners in force. A refusal of it records nothing.
    /// </summary>
    Task RecordAsync(RepositoryDecisionId id, Func<SpaceRepositories, RepositoryDecision> decide, CancellationToken cancellationToken);
}
