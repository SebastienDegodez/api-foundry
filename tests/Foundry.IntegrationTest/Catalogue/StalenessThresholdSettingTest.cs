using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Catalogue;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Catalogue;

/// <summary>
/// The staleness threshold of the instance (EP-001-S02, NFR-03), set by the administrator as
/// <c>foundry.catalogue.stale-after</c> (<c>FOUNDRY_CATALOGUE_STALE_AFTER</c>, Helm value <c>catalogue.staleAfter</c>):
/// seven days by default, written as Foundry durations are; one that cannot be read, zero or negative stops the start
/// naming the setting.
/// </summary>
public sealed class StalenessThresholdSettingTest
{
    private static IConfiguration Settings(string? staleAfter) => new ConfigurationBuilder()
        .AddInMemoryCollection(staleAfter is null ? [] : [new("FOUNDRY_CATALOGUE_STALE_AFTER", staleAfter)]).Build();

    [Theory]
    [InlineData(null, 7 * 24)]
    [InlineData("P7D", 7 * 24)]
    [InlineData("7d", 7 * 24)]
    [InlineData("PT12H", 12)]
    [InlineData("12h", 12)]
    public void Reads_the_threshold_as_a_Foundry_duration_seven_days_by_default(string? staleAfter, int hours)
    {
        using var services = new ServiceCollection().AddFoundryCatalogue(Settings(staleAfter)).BuildServiceProvider();

        Assert.Equal(TimeSpan.FromHours(hours), services.GetRequiredService<StalenessThreshold>().Duration);
    }

    [Theory]
    [InlineData("PT0S")]
    [InlineData("0")]
    [InlineData("-P1D")]
    [InlineData("a week")]
    public void A_threshold_of_zero_or_less_or_no_duration_stops_the_start_naming_the_setting(string staleAfter)
    {
        var refused = Assert.ThrowsAny<ArgumentException>(() => new ServiceCollection().AddFoundryCatalogue(Settings(staleAfter)));

        Assert.StartsWith("foundry.catalogue.stale-after cannot be read", refused.Message, StringComparison.Ordinal);
    }
}
