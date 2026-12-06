using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.Configuration;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// Foundry does not start with a span queue that holds no span (E2.1, §11 Scalabilité): the composition root builds the
/// queue when the receiver starts, and its refusal names the setting an operator changes. The team spaces are read under
/// <c>team-spaces</c> when no directory, or an empty one, is set.
/// </summary>
public sealed class TrafficQueueStartupTest
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_queue_of_no_span_stops_the_start_naming_its_setting(int spans)
    {
        var refusal = Assert.Throws<ArgumentException>(() => TrafficObservationServices.TrafficQueue(spans));

        Assert.Contains("foundry.traffic.queue-spans", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_missing_or_empty_team_spaces_directory_reads_as_team_spaces(string? directory) =>
        Assert.Equal("team-spaces", TeamFolderServices.TeamSpacesDirectoryOf(new ConfigurationBuilder()
            .AddInMemoryCollection([new("foundry:team-spaces:directory", directory)]).Build()));
}
