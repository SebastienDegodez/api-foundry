using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The last reading of Microcks of each team space on disk (FR-104, NFR-03): read back as it was written, replaced whole by
/// the next one, none before the first one, none (and told) when it cannot be read, and each team space its own.
/// </summary>
public sealed class FileMicrocksReadingsTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly DateTimeOffset ReadAt = new(2027, 1, 7, 8, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-microcks-reading-").FullName;
    private readonly List<string> skipped = [];

    [Fact]
    public void A_reading_is_read_back_as_it_was_written()
    {
        var reading = new MicrocksReading(ReadAt,
        [
            new ExampleReading(Subject("2.3.0", "remboursement-nominal"),
                ExampleInMicrocks.ImportedWith(new LastTest(TestOutcome.Passed, new DateTimeOffset(2027, 1, 6, 9, 12, 0, TimeSpan.Zero)))),
            new ExampleReading(Subject("2.3.0", "devise-inconnue"),
                ExampleInMicrocks.ImportedWith(new LastTest(TestOutcome.Failed, new DateTimeOffset(2027, 1, 7, 14, 3, 0, TimeSpan.Zero)))),
            new ExampleReading(Subject("2.3.0", "remboursement-en-double"), ExampleInMicrocks.ImportedWith(null)),
            new ExampleReading(Subject("2.3.0", "remboursement-partiel"), ExampleInMicrocks.NotImported),
            new ExampleReading(Subject("2.2.0", "remboursement-ancien"), ExampleInMicrocks.NotYetIn(new ApiVersion("2.4.0"))),
        ]);
        var store = Store();

        store.Write(Payments, reading);
        var read = Store().Read(Payments);

        Assert.NotNull(read);
        Assert.Equal(ReadAt, read.ReadAt);
        Assert.Equal(reading.Examples, read.Examples);
        Assert.Empty(skipped);
    }

    [Fact]
    public void The_next_reading_replaces_the_former_whole()
    {
        var store = Store();
        store.Write(Payments, new MicrocksReading(ReadAt, [new ExampleReading(Subject("2.3.0", "remboursement-nominal"), ExampleInMicrocks.NotImported)]));

        store.Write(Payments, new MicrocksReading(ReadAt.AddDays(1), []));

        var read = store.Read(Payments);
        Assert.NotNull(read);
        Assert.Equal(ReadAt.AddDays(1), read.ReadAt);
        Assert.Empty(read.Examples);
    }

    [Fact]
    public void There_is_no_reading_before_the_first_one_and_another_team_space_reads_none_of_this_one()
    {
        var store = Store();
        Assert.Null(store.Read(Payments));

        store.Write(Payments, new MicrocksReading(ReadAt, []));

        Assert.Null(store.Read(new TeamSpaceId("claims-team")));
    }

    [Fact]
    public void A_document_it_cannot_read_is_no_reading_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        File.WriteAllText(Path.Combine(directory, Payments.Value, "microcks-reading.json"), "{\"readAt\": \"2027-01-07T08:00:00Z\", \"examples\": [{\"import\": \"lost\"");

        Assert.Null(Store().Read(Payments));
        Assert.Single(skipped);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private FileMicrocksReadings Store() => new(directory, skipped.Add);

    private static ExampleSubject Subject(string version, string example) =>
        new(ApiIdentity.Of("acme-payments", version), new ReviewItemKey(new OperationKey("POST /refunds"), new ItemName(example)));
}
