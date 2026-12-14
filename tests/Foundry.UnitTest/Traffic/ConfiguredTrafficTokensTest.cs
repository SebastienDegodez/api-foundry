using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;

namespace Foundry.UnitTest.Traffic;

/// <summary>The team tokens an administrator issued in a file (E2.7).</summary>
public sealed class ConfiguredTrafficTokensTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TrafficToken PaymentsToken = new("fdy_5b0e9c71d4a2e83f2a");

    private readonly string directory = Directory.CreateTempSubdirectory("traffic-tokens").FullName;

    [Fact]
    public async Task Each_token_designates_its_team_space()
    {
        var tokens = Read("# issued 2026-12-01\n\npayments-team = fdy_5b0e9c71d4a2e83f2a\n" + "claims-team=fdy_c1a1m5c1a1m5c1a1m5\n");

        Assert.Equal(Payments, await tokens.TeamSpaceOfAsync(PaymentsToken, TestContext.Current.CancellationToken));
        Assert.Equal(new TeamSpaceId("claims-team"), await tokens.TeamSpaceOfAsync(new TrafficToken("fdy_c1a1m5c1a1m5c1a1m5"), TestContext.Current.CancellationToken));
        Assert.Null(await tokens.TeamSpaceOfAsync(new TrafficToken("fdy_5b0e9c71d4a2e83f2b"), TestContext.Current.CancellationToken));
        Assert.Equal(PaymentsToken, await tokens.TokenOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await tokens.TokenOfAsync(new TeamSpaceId("qa-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Without_file_no_token_is_issued() =>
        Assert.Null(await ConfiguredTrafficTokens.Read(null).TeamSpaceOfAsync(PaymentsToken, TestContext.Current.CancellationToken));

    [Theory]
    [InlineData("fdy_5b0e9c71d4a2e83f2a\n")]
    [InlineData("=fdy_5b0e9c71d4a2e83f2a\n")]
    [InlineData("payments-team=fdy_5b0e9c71d4a2e83f2a\nclaims-team=fdy_5b0e9c71d4a2e83f2a\n")]
    [InlineData("payments-team=fdy_5b0e9c71d4a2e83f2a\npayments-team=fdy_c1a1m5c1a1m5c1a1m5\n")]
    public void A_malformed_line_or_a_token_issued_twice_stops_the_start_without_naming_the_token(string content)
    {
        var refused = Assert.ThrowsAny<ArgumentException>(() => Read(content));

        Assert.DoesNotContain("5b0e9c71", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_invalid_token_stops_the_start() => Assert.Throws<TrafficTokenInvalidException>(() => Read("payments-team=short\n"));

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private ConfiguredTrafficTokens Read(string content)
    {
        var file = Path.Combine(directory, "tokens.properties");
        File.WriteAllText(file, content);
        return ConfiguredTrafficTokens.Read(file);
    }
}
