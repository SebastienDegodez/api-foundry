using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the team spaces, whose register knows those archived now (A2.2): they are listed, joined and renamed no more, whatever
/// they were born from, and their identifiers stay taken. What <paramref name="spaces"/> records stays whole.
/// </summary>
internal sealed class SpacesNotArchived(ISpaceJournalGateway spaces, IArchivedSpaces archives) : ISpaceJournalGateway
{
    public async Task<SpaceRegister> ReadAsync(CancellationToken cancellationToken) =>
        (await spaces.ReadAsync(cancellationToken).ConfigureAwait(false)).Archiving(await archives.ReadAsync(cancellationToken).ConfigureAwait(false));

    public Task RecordAsync(RoleDecisionId id, SpaceDecision decision, CancellationToken cancellationToken) => spaces.RecordAsync(id, decision, cancellationToken);
}
