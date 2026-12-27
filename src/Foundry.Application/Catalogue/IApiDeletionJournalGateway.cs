using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the journal of the administrators' deletions and restorations (A2.9, principle 7), to which one is appended, never rewritten; read
/// through <see cref="IKeptApiDeletionsGateway"/>.
/// </summary>
public interface IApiDeletionJournalGateway : IKeptApiDeletionsGateway
{
    /// <summary>
    /// Records, under this identifier, what <paramref name="decide"/> decides from what is held at that very moment: nobody else records
    /// meanwhile, so that the partners it reads itself are as recent as can be. A refusal of it records nothing, nor an identifier recorded
    /// before.
    /// </summary>
    Task RecordAsync(ApiDeletionDecisionId id, Func<ApiDeletions, CancellationToken, Task<ApiDeletionDecision>> decide, CancellationToken cancellationToken);
}
