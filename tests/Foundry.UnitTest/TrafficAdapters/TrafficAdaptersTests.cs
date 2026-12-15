using Foundry.Infrastructure.Design;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TrafficAdapters;

/// <summary>
/// The adapters of the traffic routes (EP-014-S06): the divergence settings of a team's <c>config.yaml</c>, the test launcher
/// of a Microcks service on the console.
/// </summary>
public sealed class TrafficAdaptersTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly TeamSpaceId Claims = new("claims-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-team-spaces-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task TheDivergenceSettingsOfATeamAreReadFromItsConfiguration()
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

        var handling = await new FileSystemTeamDivergenceSettings(directory).HandlingOfAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(DivergenceMode.AlertAndPullRequest, handling.Modes.Team);
        Assert.Equal(DivergenceMode.PullRequestOnly, handling.Modes.Of(ApiIdentity.Of("order-api", "1.3")));
        Assert.Single(handling.Modes.Apis);
        Assert.Equal(ContractUpdateMode.AddNew, handling.Policy.Update);
        Assert.Equal(RuleTreatment.Ignore, handling.Policy.Treatments.Of(DivergenceRule.ValueOutsideEnum));
        Assert.Single(handling.Policy.Treatments.Values);
    }

    [Fact]
    public async Task ATeamWithoutDivergenceSettingsFollowsTheDefaults()
    {
        Configure(Payments, "seed: \"42\"\ndivergences:\n  mode: [not, a, mode]\n");

        Assert.Equal(DivergenceHandling.Standard(), await new FileSystemTeamDivergenceSettings(directory).HandlingOfAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(DivergenceHandling.Standard(), await new FileSystemTeamDivergenceSettings(directory).HandlingOfAsync(Claims, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AMicrocksServiceIsTestedFromTheConsoleFoundryRunsBeside()
    {
        var service = new MicrocksService("order-api:1.3", new Uri("/tests/create?service=order-api%3A1.3", UriKind.Relative));

        Assert.Equal("https://microcks.example.com/tests/create?service=order-api%3A1.3",
            (await new MicrocksConsoleServices(new HeldServices(service), "https://microcks.example.com//").ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), TestContext.Current.CancellationToken))!.TestLauncher.ToString());
        Assert.Equal("/tests/create?service=order-api%3A1.3",
            (await new MicrocksConsoleServices(new HeldServices(service), null).ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), TestContext.Current.CancellationToken))!.TestLauncher.ToString());
        Assert.Null(await new MicrocksConsoleServices(new HeldServices(null), "https://microcks.example.com").ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AMicrocksServiceIsTestedFromTheConsoleFoundryRunsBeside_asynchronously()
    {
        var token = TestContext.Current.CancellationToken;
        var service = new MicrocksService("order-api:1.3", new Uri("/tests/create?service=order-api%3A1.3", UriKind.Relative));

        Assert.Equal("https://microcks.example.com/tests/create?service=order-api%3A1.3",
            (await new MicrocksConsoleServices(new HeldServices(service), "https://microcks.example.com//")
                .ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), token))!.TestLauncher.ToString());
        Assert.Equal("/tests/create?service=order-api%3A1.3",
            (await new MicrocksConsoleServices(new HeldServices(service), null).ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), token))!.TestLauncher.ToString());
        Assert.Null(await new MicrocksConsoleServices(new HeldServices(null), "https://microcks.example.com").ServiceOfAsync(ApiIdentity.Of("order-api", "1.3"), token));
    }

    private void Configure(TeamSpaceId teamSpace, string yaml)
    {
        var folder = Directory.CreateDirectory(Path.Combine(directory, teamSpace.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(folder, "config.yaml"), yaml);
    }

    private sealed class HeldServices(MicrocksService? service) : IMicrocksContractsGateway, IMicrocksServicesGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<MicrocksService?> ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<MicrocksService?>(ServiceOf(api));

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public static IReadOnlyList<ImportedApi> ImportedApis() => [];

        public static ContractDocument? ContractOf(ApiIdentity api) => null;

        private MicrocksService? ServiceOf(ApiIdentity api) => service;
    }
}
