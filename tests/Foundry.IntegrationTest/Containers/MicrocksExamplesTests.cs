using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The reading of the delivered examples in the real Microcks of the run (FR-104, EP-001-S12 AC-01, AC-02, AC-04):
/// acme-refunds 2.3.0 imported with one example per operation, then tested as a team's CI tests it, once against
/// Microcks' own mocks (passed) and once more for « devise-inconnue » against an endpoint that does not answer (failed).
/// The adapter reads, with the read-only service account, the examples Microcks imported and each one's last test, and
/// launches no test while reading.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class MicrocksExamplesTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Api = "acme-refunds";
    private const string Version = "2.3.0";

    private static readonly ReviewItemKey Nominal = Key("POST /refunds", "remboursement-nominal");
    private static readonly ReviewItemKey UnknownCurrency = Key("POST /refunds/quotes", "devise-inconnue");
    private static readonly ReviewItemKey Duplicate = Key("POST /refunds/duplicates", "remboursement-en-double");

    [Fact]
    public async Task The_examples_Microcks_imported_and_the_last_test_of_each_are_read_without_launching_any()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        ImportAcmeRefunds(infrastructure);
        var tests = new MicrocksLaunchedTests(microcks);
        var passed = await tests.LaunchAsync(Api + ":" + Version, MicrocksLaunchedTests.ItsOwnMocks + Api + "/" + Version,
            [Nominal.Operation.Value, UnknownCurrency.Operation.Value], cancellation);
        var failed = await tests.LaunchAsync(Api + ":" + Version, MicrocksLaunchedTests.Nowhere, [UnknownCurrency.Operation.Value], cancellation);
        var service = await tests.ServiceIdAsync(Api, Version, cancellation);
        var launchedBefore = await tests.CountAsync(service, cancellation);

        var reader = new MicrocksRestExamples(microcks, TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous());
        var versions = reader.VersionsOf(new ApiName(Api));
        var examples = reader.ExamplesOf(ApiIdentity.Of(Api, Version));

        Assert.Contains(new ApiVersion(Version), versions);
        Assert.All([Nominal, UnknownCurrency, Duplicate], example => Assert.True(examples.Holds(example), example + " is not read as imported"));
        Assert.Equal(new LastTest(TestOutcome.Passed, passed), examples.LastTestOf(Nominal));
        Assert.Equal(new LastTest(TestOutcome.Failed, failed), examples.LastTestOf(UnknownCurrency));
        Assert.Null(examples.LastTestOf(Duplicate));
        Assert.Equal(launchedBefore, await tests.CountAsync(service, cancellation));
    }

    [Fact]
    public void An_API_or_a_version_Microcks_does_not_hold_has_no_version_and_no_example()
    {
        ImportAcmeRefunds(infrastructure);
        var reader = new MicrocksRestExamples(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous());

        Assert.Empty(reader.VersionsOf(new ApiName("acme-unheard-of")));
        Assert.Equal(MicrocksExamples.None, reader.ExamplesOf(ApiIdentity.Of(Api, "9.9.9")));
        Assert.True(reader.ExamplesOf(ApiIdentity.Of(Api, Version)).Holds(Nominal));
    }

    [Fact]
    public async Task The_examples_and_the_versions_are_read_asynchronously_as_the_synchronous_reads_give_them()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = infrastructure.Microcks.GetHttpEndpoint();
        ImportAcmeRefunds(infrastructure);
        var tests = new MicrocksLaunchedTests(microcks);
        var passed = await tests.LaunchAsync(Api + ":" + Version, MicrocksLaunchedTests.ItsOwnMocks + Api + "/" + Version,
            [Nominal.Operation.Value, UnknownCurrency.Operation.Value], cancellation);

        var reader = new MicrocksRestExamples(microcks, TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous());
        var examples = await reader.ExamplesOfAsync(ApiIdentity.Of(Api, Version), cancellation);

        Assert.Contains(new ApiVersion(Version), await reader.VersionsOfAsync(new ApiName(Api), cancellation));
        Assert.Equal(reader.VersionsOf(new ApiName(Api)), await reader.VersionsOfAsync(new ApiName(Api), cancellation));
        Assert.All([Nominal, UnknownCurrency, Duplicate], example => Assert.True(examples.Holds(example), example + " is not read as imported"));
        Assert.Equal(passed, examples.LastTestOf(Nominal)?.At);
        Assert.Equal(reader.ExamplesOf(ApiIdentity.Of(Api, Version)), examples);
    }

    [Fact]
    public async Task An_API_or_a_version_Microcks_does_not_hold_has_no_version_and_no_example_asynchronously()
    {
        var cancellation = TestContext.Current.CancellationToken;
        ImportAcmeRefunds(infrastructure);
        var reader = new MicrocksRestExamples(infrastructure.Microcks.GetHttpEndpoint(), TimeSpan.FromSeconds(10), MicrocksServiceAccount.Anonymous());

        Assert.Empty(await reader.VersionsOfAsync(new ApiName("acme-unheard-of"), cancellation));
        Assert.Equal(MicrocksExamples.None, await reader.ExamplesOfAsync(ApiIdentity.Of(Api, "9.9.9"), cancellation));
        Assert.True((await reader.ExamplesOfAsync(ApiIdentity.Of(Api, Version), cancellation)).Holds(Nominal));
    }

    /// <summary>Imports acme-refunds 2.3.0 under its one artifact name: imported again, it replaces itself.</summary>
    internal static void ImportAcmeRefunds(SharedInfrastructure infrastructure) =>
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/delivered-examples-in-microcks/acme-refunds-2.3.0.yaml"));

    private static ReviewItemKey Key(string operation, string example) => new(new OperationKey(operation), new ItemName(example));
}
