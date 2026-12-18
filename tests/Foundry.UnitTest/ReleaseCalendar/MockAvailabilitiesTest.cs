using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ReleaseCalendar;

/// <summary>
/// The availability of a version proposed on the mock (FR-305): dated by the first pass that sees it in Microcks, kept by
/// the next ones; no longer available once Microcks no longer holds it, or once no comparison proposes it; dated again by
/// the pass that sees it back.
/// </summary>
public sealed class MockAvailabilitiesTest
{
    private static readonly ApiIdentity Proposed = ApiIdentity.Of("acme-payments", "3.0.0");
    private static readonly DateTimeOffset First = new(2027, 1, 12, 10, 50, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Next = new(2027, 1, 12, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_first_pass_that_sees_the_version_dates_it_and_the_next_ones_keep_that_date()
    {
        var seen = MockAvailabilities.None.SeenAt(Comparisons(), Held(Proposed), First);

        Assert.Equal(First, seen.Since(Proposed));
        Assert.Equal(First, seen.SeenAt(Comparisons(), Held(Proposed), Next).Since(Proposed));
    }

    [Fact]
    public void A_version_Microcks_no_longer_holds_is_no_longer_available_and_dated_again_once_back()
    {
        var gone = MockAvailabilities.None.SeenAt(Comparisons(), Held(Proposed), First).SeenAt(Comparisons(), Held(), Next);

        Assert.Null(gone.Since(Proposed));
        Assert.Equal(Next, gone.SeenAt(Comparisons(), Held(Proposed), Next).Since(Proposed));
    }

    [Fact]
    public void A_version_no_comparison_proposes_is_never_available()
    {
        var seen = MockAvailabilities.None.SeenAt(VersionComparisons.None, Held(Proposed), First);

        Assert.Empty(seen);
        Assert.Null(seen.Since(Proposed));
    }

    private static HashSet<ApiIdentity> Held(params ApiIdentity[] versions) => [ApiIdentity.Of("acme-payments", "2.4.1"), .. versions];

    private static VersionComparisons Comparisons() => VersionComparisons.Of([ReleaseCalendarComparisons.Proposing("2.4.1", "3.0.0")]);
}
