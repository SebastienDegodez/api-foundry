using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The calls of the old and the new version of the most recent comparison of each API by calling service, as a pass of the
/// projection counted them in its window, first-class collection (FR-305, FR-303, NFR-02): dated by that pass, names and
/// numbers only, never a value.
/// </summary>
public sealed class VersionCalls : IEnumerable<VersionCall>
{
    private readonly IReadOnlyList<VersionCall> calls;

    private VersionCalls(DateTimeOffset? countedAt, IEnumerable<VersionCall> calls)
    {
        CountedAt = countedAt;
        this.calls = [.. calls];
    }

    /// <summary>Before the first count.</summary>
    public static VersionCalls None { get; } = new(null, []);

    /// <summary>When the pass counted them; none before the first count.</summary>
    public DateTimeOffset? CountedAt { get; }

    /// <summary>These calls, counted by the pass at <paramref name="at"/>: the calls of a service of a version summed into one.</summary>
    public static VersionCalls Counted(DateTimeOffset at, IEnumerable<VersionCall> calls) =>
        new(at, calls.GroupBy(call => call.Caller).Select(same => new VersionCall(same.Key, same.Sum(call => call.Calls))));

    /// <summary>The teams migrated from the old version to the new one this comparison compares (Q1, Q5).</summary>
    public TeamMigrations MigrationOf(VersionComparison comparison, ServiceTeams teams, ApiSubscriptions subscriptions) =>
        TeamMigrations.Of(comparison, calls, teams, subscriptions);

    public IEnumerator<VersionCall> GetEnumerator() => calls.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
