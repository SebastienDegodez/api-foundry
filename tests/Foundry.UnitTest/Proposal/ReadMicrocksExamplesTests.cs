using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.Design;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// What a pass of the Microcks reading asks Microcks (FR-104, NFR-03), beyond delivered-examples-in-microcks.feature: it
/// reads only the versions the delivered examples need, each once, so that a version nobody needs, however it fails, never
/// stops the writing of a reading.
/// </summary>
public sealed class ReadMicrocksExamplesTests
{
    private static readonly TeamSpaceId Team = new("payments-team");
    private static readonly ReviewItemKey Nominal = new(new OperationKey("POST /refunds"), new ItemName("remboursement-nominal"));
    private static readonly DateTimeOffset OpenedAt = new(2027, 1, 5, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryDeliveredExamplesJournal journal = new();
    private readonly InMemoryMicrocksReadings readings = new();
    private readonly RecordingMicrocks microcks = new();

    [Fact]
    public async Task A_pass_reads_only_the_own_version_and_the_most_recent_later_one_of_each_api_once()
    {
        Deliver("acme-payments", "2.3.0");
        Deliver("acme-payments", "2.3.0");
        Deliver("acme-orders", "1.0.0");
        foreach (var version in new[] { "2.2.0", "2.3.0", "2.4.0", "2.5.0" })
        {
            microcks.Hold("acme-payments", version);
        }

        microcks.Hold("acme-orders", "1.0.0");

        await Pass();

        Assert.Equal(["acme-orders 1.0.0", "acme-payments 2.3.0", "acme-payments 2.5.0"], microcks.Reads.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_version_nobody_needs_that_fails_leaves_the_reading_written()
    {
        Deliver("acme-payments", "2.3.0");
        microcks.Hold("acme-payments", "2.2.0");
        microcks.Hold("acme-payments", "2.3.0");
        microcks.Hold("acme-payments", "2.4.0");
        microcks.FailOn("acme-payments", "2.2.0");

        await Pass();

        var reading = Assert.IsType<MicrocksReading>(readings.Read(Team));
        Assert.Single(reading.Examples);
    }

    private async Task Pass() =>
        await new ReadMicrocksExamplesUseCase(journal, microcks, new NoHiddenApis(), readings, TimeProvider.System)
            .HandleAsync(new ReadMicrocksExamplesCommand(PassId.New()), TestContext.Current.CancellationToken);

    private void Deliver(string api, string version)
    {
        var address = new Uri("https://git.acme.local/paiements/" + api + "/pull/" + version);
        journal.Record(Team, new ExamplePullRequestOpened(
            new DeliveredExample(new ExampleSubject(ApiIdentity.Of(api, version), Nominal),
                new ExampleReview(new ExampleProduction("nominal", new ValueOrigins([OriginKind.Contract])), new Reviewer("alice"))),
            new PullRequestOpening(
                new PullRequestLocation(new PullRequestBranches(RepositoryBranch.Of(Forge.GitHub, "paiements/" + api, "main"), new BranchName("foundry/" + version)),
                    address, new PullRequestPin(version, new MergeCommit("c0ffee" + version))),
                OpenedAt)));
    }

    /// <summary>The in-memory Microcks that remembers each examples read and fails on the versions it is told to.</summary>
    private sealed class RecordingMicrocks : IMicrocksExamplesGateway
    {
        private readonly InMemoryMicrocks inner = new();
        private readonly HashSet<ApiIdentity> failing = [];

        public List<string> Reads { get; } = [];

        public void Hold(string api, string version) => inner.Import(ApiIdentity.Of(api, version), [Nominal]);

        public void FailOn(string api, string version) => failing.Add(ApiIdentity.Of(api, version));

        public ValueTask<IReadOnlyList<ApiVersion>> VersionsOfAsync(ApiName api, CancellationToken cancellationToken) =>
            inner.VersionsOfAsync(api, cancellationToken);

        public ValueTask<MicrocksExamples> ExamplesOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            Reads.Add(api.Name.Value + " " + api.Version.Value);
            return failing.Contains(api) ? ValueTask.FromException<MicrocksExamples>(new MicrocksUnavailableException()) : inner.ExamplesOfAsync(api, cancellationToken);
        }
    }
}
