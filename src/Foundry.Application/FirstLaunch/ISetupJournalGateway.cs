using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.FirstLaunch;

/// <summary>Port: the audit of first launches (E5.6, §11 Audit): who set a team space up and with which choices; appended, never rewritten.</summary>
public interface ISetupJournalGateway
{
    void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup);

    /// <summary>The async twin of <see cref="Record"/>: the same line, appended without blocking.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup, CancellationToken cancellationToken);
}
