using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The last verification of the catalogue (NFR-03) on the branches no acceptance criterion reaches, each value of an
/// acceptance criterion being a whole minute after a pass: the threshold of the instance is strictly positive, the age is
/// shown to the whole minute below, a pass stamped ahead of the clock of the instance that answers (clock skew between
/// replicas) is zero minutes old, and before the first pass the catalogue has no date, no age and is never stale.
/// </summary>
public sealed class CatalogueVerificationTest
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_staleness_threshold_of_zero_or_less_is_refused(int minutes) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new StalenessThreshold(TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(59, 0)]
    [InlineData(8 * 60 + 59, 8)]
    public void The_age_of_the_verification_is_shown_to_the_whole_minute_below(int seconds, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), CatalogueVerification.Of(Pass, Pass.AddSeconds(seconds)).Age);

    [Theory]
    [InlineData(61)]
    [InlineData(120)]
    public void A_pass_stamped_ahead_of_the_clock_of_the_instance_is_zero_minutes_old(int seconds) =>
        Assert.Equal(TimeSpan.Zero, CatalogueVerification.Of(Pass, Pass.AddSeconds(-seconds)).Age);

    [Fact]
    public void Before_the_first_pass_the_catalogue_has_no_date_no_age_and_is_never_stale()
    {
        var verification = CatalogueVerification.None;

        Assert.Equal((null, null, false), (verification.At, verification.Age, verification.IsStaleUnder(new StalenessThreshold(TimeSpan.FromMinutes(1)))));
    }
}
