using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// Where a delivered example stands in what Microcks holds of its API, beyond delivered-examples-in-microcks.feature
/// (branches the acceptance criteria do not reach): a later version that holds the example leaves it as its own version
/// holds it, an earlier version never counts, the most recent later version decides, a version not written as dotted
/// numbers has no later one, a version Microcks does not hold reads not imported without being read, and a reading holds
/// each example of the journal once, however many times it was delivered.
/// </summary>
public sealed class ApiInMicrocksTests
{
    private static readonly ReviewItemKey Nominal = new(new OperationKey("POST /refunds"), new ItemName("remboursement-nominal"));
    private static readonly MicrocksExamples WithNominal = new([Nominal], []);

    private readonly List<string> read = [];

    [Fact]
    public void A_later_version_that_holds_the_example_leaves_it_as_its_own_version_holds_it()
    {
        var api = Api(("2.3.0", WithNominal), ("2.4.0", WithNominal));

        Assert.Equal(ExampleInMicrocks.ImportedWith(null), api.StateOf(Subject("2.3.0")));
    }

    [Fact]
    public void An_earlier_version_without_the_example_never_counts()
    {
        var api = Api(("2.2.0", MicrocksExamples.None), ("2.3.0", WithNominal));

        Assert.Equal(ExampleInMicrocks.ImportedWith(null), api.StateOf(Subject("2.3.0")));
    }

    [Fact]
    public void The_most_recent_later_version_decides()
    {
        var api = Api(("2.3.0", WithNominal), ("2.10.0", MicrocksExamples.None), ("2.4.0", WithNominal));

        Assert.Equal(ExampleInMicrocks.NotYetIn(new ApiVersion("2.10.0")), api.StateOf(Subject("2.3.0")));
    }

    [Fact]
    public void A_version_not_written_as_dotted_numbers_has_no_later_one()
    {
        var api = Api(("latest", WithNominal), ("2.4.0", MicrocksExamples.None));

        Assert.Equal(ExampleInMicrocks.ImportedWith(null), api.StateOf(Subject("latest")));
    }

    [Fact]
    public void A_version_Microcks_does_not_hold_reads_not_imported_without_being_read()
    {
        var api = Api(("2.2.0", WithNominal));

        Assert.Equal(ExampleInMicrocks.NotImported, api.StateOf(Subject("2.3.0")));
        Assert.DoesNotContain("2.3.0", read);
    }

    [Fact]
    public void The_last_test_is_the_most_recently_launched_whatever_the_order_Microcks_gives()
    {
        var older = new DateTimeOffset(2027, 1, 6, 10, 0, 0, TimeSpan.Zero);
        var newer = new DateTimeOffset(2027, 1, 7, 14, 3, 0, TimeSpan.Zero);
        var examples = new MicrocksExamples([Nominal],
        [
            new MicrocksTestRun(older, [new ExampleReplay(Nominal, TestOutcome.Passed)]),
            new MicrocksTestRun(newer, [new ExampleReplay(Nominal, TestOutcome.Failed)]),
            new MicrocksTestRun(newer.AddDays(1), [new ExampleReplay(new ReviewItemKey(Nominal.Operation, new ItemName("autre")), TestOutcome.Passed)]),
        ]);

        Assert.Equal(new LastTest(TestOutcome.Failed, newer), examples.LastTestOf(Nominal));
    }

    [Fact]
    public void A_reading_holds_each_example_of_the_journal_once()
    {
        var api = Api(("2.3.0", WithNominal));
        var at = new DateTimeOffset(2027, 1, 6, 9, 20, 0, TimeSpan.Zero);

        var reading = MicrocksReading.Read(at, [Subject("2.3.0"), Subject("2.3.0")], _ => api);

        Assert.Equal([new ExampleReading(Subject("2.3.0"), ExampleInMicrocks.ImportedWith(null))], reading.Examples);
    }

    [Fact]
    public void The_versions_to_read_are_the_own_version_when_held_and_the_most_recent_later_one()
    {
        ApiVersion[] held = [new("2.2.0"), new("2.3.0"), new("2.10.0"), new("2.4.0")];

        Assert.Equal([new ApiVersion("2.10.0"), new ApiVersion("2.3.0")], ApiInMicrocks.VersionsToRead(held, [Subject("2.3.0")]));
    }

    [Fact]
    public void A_version_Microcks_does_not_hold_and_a_version_without_a_later_one_add_nothing_to_read()
    {
        ApiVersion[] held = [new("2.2.0"), new("latest")];

        Assert.Equal([new ApiVersion("latest")], ApiInMicrocks.VersionsToRead(held, [Subject("latest"), Subject("latest")]));
        Assert.Empty(ApiInMicrocks.VersionsToRead(held, [Subject("2.3.0x")]));
    }

    private ApiInMicrocks Api(params (string Version, MicrocksExamples Examples)[] versions) =>
        new([.. versions.Select(held => new ApiVersion(held.Version))], version =>
        {
            read.Add(version.Value);
            return versions.Single(held => held.Version == version.Value).Examples;
        });

    private static ExampleSubject Subject(string version) => new(ApiIdentity.Of("acme-payments", version), Nominal);
}
