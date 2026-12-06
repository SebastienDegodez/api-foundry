namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The team spaces an AI provider serves, as the instance administrator enables it (E4.5, §11 Isolation): every team
/// space, or the ones named.
/// </summary>
public sealed class EnabledSpaces : IEquatable<EnabledSpaces>
{
    private readonly bool every;
    private readonly IReadOnlyList<TeamSpaceId> spaces;

    private EnabledSpaces(bool every, IReadOnlyList<TeamSpaceId> spaces)
    {
        this.every = every;
        this.spaces = spaces;
    }

    /// <summary>The team spaces it names, in order; none when it serves every one.</summary>
    public IReadOnlyList<TeamSpaceId> Named => spaces;

    /// <summary>Every team space.</summary>
    public static EnabledSpaces Every() => new(true, []);

    /// <summary>Only these team spaces.</summary>
    public static EnabledSpaces Only(IEnumerable<TeamSpaceId> spaces) => new(false, [.. spaces]);

    /// <summary>Whether it serves this team space.</summary>
    public bool Admits(TeamSpaceId teamSpaceId) => every || spaces.Contains(teamSpaceId);

    /// <summary>Whether it serves every team space.</summary>
    public bool IsEvery() => every;

    public bool Equals(EnabledSpaces? other) => other is not null && every == other.every && spaces.SequenceEqual(other.spaces);

    public override bool Equals(object? obj) => Equals(obj as EnabledSpaces);

    public override int GetHashCode() => spaces.Aggregate(every.GetHashCode(), HashCode.Combine);
}
