using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the path decisions journal of each team space (Java's <c>FilePathDecisionJournal</c>, being ported in its
/// own story). Since nothing can be recorded on this host, every team space has decided no path pattern yet: each one
/// reads as proposed. Fails closed on a write: a confirmation or a correction is <see cref="AdapterNotPortedException"/>
/// (501), never dropped silently.
/// </summary>
public sealed class PendingPathDecisionJournal : IPathDecisionJournalGateway
{
    public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided) => throw new AdapterNotPortedException("path decisions journal");

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => [];
}
