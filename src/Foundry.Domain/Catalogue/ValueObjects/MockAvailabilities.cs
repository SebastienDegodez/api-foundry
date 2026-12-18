using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The versions proposed available on the mock, first-class collection (FR-305, NFR-03): one per version a kept comparison
/// proposes and Microcks holds, dated by the first pass that saw it there, never by Microcks' import date, which moves with
/// each refresh of its importer.
/// </summary>
public sealed class MockAvailabilities : IEnumerable<MockAvailability>
{
    private readonly IReadOnlyList<MockAvailability> availabilities;

    private MockAvailabilities(IEnumerable<MockAvailability> availabilities)
    {
        this.availabilities = [.. availabilities];
    }

    /// <summary>Before the first pass that saw a version proposed on the mock.</summary>
    public static MockAvailabilities None { get; } = new([]);

    /// <summary>These availabilities, as a pass kept them.</summary>
    public static MockAvailabilities Of(IEnumerable<MockAvailability> availabilities) => new(availabilities);

    /// <summary>Since when this version is available on the mock; none while Microcks does not hold it.</summary>
    public DateTimeOffset? Since(ApiIdentity version) => availabilities.FirstOrDefault(availability => availability.Version == version)?.Since;

    /// <summary>
    /// The availabilities a pass at <paramref name="at"/> sees: each version these comparisons propose that Microcks holds
    /// (<paramref name="held"/>), since the date these availabilities kept for it, else since this pass; a version Microcks
    /// no longer holds, or that no comparison proposes any more, is no longer available.
    /// </summary>
    public MockAvailabilities SeenAt(VersionComparisons comparisons, IReadOnlySet<ApiIdentity> held, DateTimeOffset at) =>
        new(comparisons.Select(comparison => comparison.Replayed()).Distinct().Where(held.Contains)
            .Select(version => new MockAvailability(version, Since(version) ?? at)));

    public IEnumerator<MockAvailability> GetEnumerator() => availabilities.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
