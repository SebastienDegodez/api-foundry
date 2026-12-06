using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TrafficAdapters;

/// <summary>
/// The adapters of the traffic routes (EP-014-S06): the divergence settings of a team's <c>config.yaml</c>, the previews of
/// a contract from traffic kept a short while, the test launcher of a Microcks service on the console.
/// </summary>
public sealed class TrafficAdaptersTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-team-spaces-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void TheDivergenceSettingsOfATeamAreReadFromItsConfiguration()
    {
        Configure(Payments, """
            divergences:
              mode: alert-and-pr
              update: add-new
              rules:
                value-outside-enum: ignore
                unknown-rule: signal
                field-not-declared: unknown-treatment
              apis:
                - api: order-api
                  version: "1.3"
                  mode: pr-only
                - api: order-api
                  version: "1.3"
                  mode: alert-and-pr
                - api: shop-api
                  mode: pr-only
            """);

        var handling = new FileSystemTeamFolder(directory).HandlingOf(Payments);

        Assert.Equal(DivergenceMode.AlertAndPullRequest, handling.Modes.Team);
        Assert.Equal(DivergenceMode.PullRequestOnly, handling.Modes.Of(ApiIdentity.Of("order-api", "1.3")));
        Assert.Single(handling.Modes.Apis);
        Assert.Equal(ContractUpdateMode.AddNew, handling.Policy.Update);
        Assert.Equal(RuleTreatment.Ignore, handling.Policy.Treatments.Of(DivergenceRule.ValueOutsideEnum));
        Assert.Single(handling.Policy.Treatments.Values);
    }

    [Fact]
    public void ATeamWithoutDivergenceSettingsFollowsTheDefaults()
    {
        Configure(Payments, "seed: \"42\"\ndivergences:\n  mode: [not, a, mode]\n");

        Assert.Equal(DivergenceHandling.Standard(), new FileSystemTeamFolder(directory).HandlingOf(Payments));
        Assert.Equal(DivergenceHandling.Standard(), new FileSystemTeamFolder(directory).HandlingOf(Claims));
    }

    [Fact]
    public void APreviewIsKeptForItsTeamSpaceAndItsTimeOnly()
    {
        var clock = new SettableClock { Now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero) };
        var previews = new InMemoryPreviewedTrafficContracts(clock, TimeSpan.FromMinutes(15), 10, 1000);
        previews.Keep(Payments, "digest-1", Contract("a"));

        Assert.Equal(Contract("a"), previews.Previewed(Payments, "digest-1"));
        Assert.Null(previews.Previewed(Claims, "digest-1"));
        clock.Now += TimeSpan.FromMinutes(15);
        Assert.Null(previews.Previewed(Payments, "digest-1"));
    }

    [Fact]
    public void TheOldestPreviewsAreForgottenPastTheirBounds()
    {
        var previews = new InMemoryPreviewedTrafficContracts(TimeProvider.System, TimeSpan.FromMinutes(15), 2, 10);
        previews.Keep(Payments, "1", Contract("a"));
        previews.Keep(Payments, "2", Contract("b"));
        previews.Keep(Payments, "3", Contract("c"));
        previews.Keep(Claims, "4", Contract("ddddddddd"));

        Assert.Null(previews.Previewed(Payments, "1"));
        Assert.Null(previews.Previewed(Payments, "2"));
        Assert.NotNull(previews.Previewed(Payments, "3"));
        Assert.NotNull(previews.Previewed(Claims, "4"));
    }

    [Fact]
    public void AMicrocksServiceIsTestedFromTheConsoleFoundryRunsBeside()
    {
        var service = new MicrocksService("order-api:1.3", new Uri("/tests/create?service=order-api%3A1.3", UriKind.Relative));

        Assert.Equal("https://microcks.example.com/tests/create?service=order-api%3A1.3",
            new MicrocksConsoleServices(new HeldServices(service), "https://microcks.example.com//").ServiceOf(ApiIdentity.Of("order-api", "1.3"))!.TestLauncher.ToString());
        Assert.Equal("/tests/create?service=order-api%3A1.3",
            new MicrocksConsoleServices(new HeldServices(service), null).ServiceOf(ApiIdentity.Of("order-api", "1.3"))!.TestLauncher.ToString());
        Assert.Null(new MicrocksConsoleServices(new HeldServices(null), "https://microcks.example.com").ServiceOf(ApiIdentity.Of("order-api", "1.3")));
    }

    private void Configure(TeamSpaceId teamSpace, string yaml)
    {
        var folder = Directory.CreateDirectory(Path.Combine(directory, teamSpace.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(folder, "config.yaml"), yaml);
    }

    private static ConsolidatedContractViewModel Contract(string document) => new("orders", new ValueList<string>([]),
        new ValueList<ConsolidatedContractViewModel.OperationView>([]), new ValueList<ConsolidatedContractViewModel.PatternToConfirmView>([]), 0,
        new ValueList<ConsolidatedContractViewModel.UnreadView>([]), document);

    private sealed class SettableClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class HeldServices(MicrocksService? service) : IMicrocksContractsGateway, IMicrocksServicesGateway
    {
        public IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => null;

        public MicrocksService? ServiceOf(ApiIdentity api) => service;
    }
}
