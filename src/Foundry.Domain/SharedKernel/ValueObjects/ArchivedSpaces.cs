namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The team spaces an administrator archived (A2.2): the one answer to « is this space archived », and to « how many times was it », which
/// tells what was asked of a space before it was archived without comparing clocks. An archived space gives no right, holds no repository,
/// owns no API and receives nothing; nothing it held is erased. Every context asks it here. Shared kernel.
/// </summary>
public sealed class ArchivedSpaces
{
    private readonly IReadOnlyDictionary<TeamSpaceId, int> times;
    private readonly HashSet<TeamSpaceId> now;

    /// <param name="times">How many times each space was ever archived, those restored since included.</param>
    /// <param name="now">Those archived now.</param>
    public ArchivedSpaces(IReadOnlyDictionary<TeamSpaceId, int> times, IEnumerable<TeamSpaceId> now)
    {
        this.times = times;
        this.now = [.. now];
    }

    /// <summary>No space was ever archived.</summary>
    public static ArchivedSpaces None { get; } = new(new Dictionary<TeamSpaceId, int>(), []);

    /// <summary>Those archived now, by identifier.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces => [.. now.OrderBy(space => space.Value, StringComparer.Ordinal)];

    /// <summary>Those archived now and those restored since: their identifiers name them for ever.</summary>
    public IReadOnlyList<TeamSpaceId> EverArchived => [.. times.Keys.OrderBy(space => space.Value, StringComparer.Ordinal)];

    /// <summary>Whether this space is archived now.</summary>
    public bool Contain(TeamSpaceId space) => now.Contains(space);

    /// <summary>Refuses, with <see cref="SpaceArchivedException"/>, to change anything of a space archived now.</summary>
    public void RequireOpen(TeamSpaceId space)
    {
        if (Contain(space))
        {
            throw new SpaceArchivedException(space);
        }
    }

    /// <summary>How many times this space was archived; it only grows.</summary>
    public int TimesArchived(TeamSpaceId space) => times.GetValueOrDefault(space);
}
