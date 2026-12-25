using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// The last thing the identity provider said of the people who created a personal token, of nobody else (A6.1). The most recent reading
/// wins, whatever the order they come in: an older identity shown again never gives a group back.
/// </summary>
public interface IPersonReadingsGateway
{
    /// <summary>The last reading of this person; none when none was kept.</summary>
    Task<PersonReading?> FindAsync(PersonId person, CancellationToken cancellationToken);

    /// <summary>Keeps this reading, unless a more recent one is kept.</summary>
    Task KeepAsync(PersonReading reading, CancellationToken cancellationToken);

    /// <summary>Keeps this reading in place of an older one, and nothing for a person of whom none is kept; tells whether it kept it.</summary>
    Task<bool> RefreshAsync(PersonReading reading, CancellationToken cancellationToken);
}
