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
    public async Task A_reading_is_read_back_as_it_was_written()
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

        await store.WriteAsync(Payments, reading, TestContext.Current.CancellationToken);
        var read = await Store().ReadAsync(Payments, TestContext.Current.CancellationToken);

        Assert.NotNull(read);
        Assert.Equal(ReadAt, read.ReadAt);
        Assert.Equal(reading.Examples, read.Examples);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task The_next_reading_replaces_the_former_whole()
    {
        var store = Store();
        await store.WriteAsync(Payments, new MicrocksReading(ReadAt, [new ExampleReading(Subject("2.3.0", "remboursement-nominal"), ExampleInMicrocks.NotImported)]), TestContext.Current.CancellationToken);

        await store.WriteAsync(Payments, new MicrocksReading(ReadAt.AddDays(1), []), TestContext.Current.CancellationToken);

        var read = await store.ReadAsync(Payments, TestContext.Current.CancellationToken);
        Assert.NotNull(read);
        Assert.Equal(ReadAt.AddDays(1), read.ReadAt);
        Assert.Empty(read.Examples);
    }

    [Fact]
    public async Task There_is_no_reading_before_the_first_one_and_another_team_space_reads_none_of_this_one()
    {
        var store = Store();
        Assert.Null(await store.ReadAsync(Payments, TestContext.Current.CancellationToken));

        await store.WriteAsync(Payments, new MicrocksReading(ReadAt, []), TestContext.Current.CancellationToken);

        Assert.Null(await store.ReadAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_document_it_cannot_read_is_no_reading_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        File.WriteAllText(Path.Combine(directory, Payments.Value, "microcks-reading.json"), "{\"readAt\": \"2027-01-07T08:00:00Z\", \"examples\": [{\"import\": \"lost\"");

        Assert.Null(await Store().ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task A_reading_written_asynchronously_is_read_back_asynchronously_and_by_the_synchronous_read()
    {
        var token = TestContext.Current.CancellationToken;
        var reading = new MicrocksReading(ReadAt,
        [
            new ExampleReading(Subject("2.3.0", "remboursement-nominal"),
                ExampleInMicrocks.ImportedWith(new LastTest(TestOutcome.Passed, new DateTimeOffset(2027, 1, 6, 9, 12, 0, TimeSpan.Zero)))),
            new ExampleReading(Subject("2.2.0", "remboursement-ancien"), ExampleInMicrocks.NotYetIn(new ApiVersion("2.4.0"))),
        ]);
        var store = Store();
        Assert.Null(await store.ReadAsync(Payments, token));

        await store.WriteAsync(Payments, reading, token);
        await store.WriteAsync(Payments, new MicrocksReading(ReadAt.AddDays(1), reading.Examples), token);

        var read = await Store().ReadAsync(Payments, token);
        Assert.NotNull(read);
        Assert.Equal(ReadAt.AddDays(1), read.ReadAt);
        Assert.Equal(reading.Examples, read.Examples);
        Assert.Equal(read.ReadAt, (await store.ReadAsync(Payments, TestContext.Current.CancellationToken))!.ReadAt);
        Assert.Null(await store.ReadAsync(new TeamSpaceId("claims-team"), token));
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task A_document_it_cannot_read_is_no_reading_asynchronously_and_is_told()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
        File.WriteAllText(Path.Combine(directory, Payments.Value, "microcks-reading.json"), "{\"readAt\": \"2027-01-07T08:00:00Z\", \"examples\": [{\"import\": \"lost\"");

        Assert.Null(await Store().ReadAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Single(skipped);
    }

    [Fact]
    public async Task A_cancelled_asynchronous_read_is_cancelled_not_told_as_unreadable()
    {
        await Store().WriteAsync(Payments, new MicrocksReading(ReadAt, []), TestContext.Current.CancellationToken);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await Store().ReadAsync(Payments, cancelled.Token));
        Assert.Empty(skipped);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private FileMicrocksReadings Store() => new(directory, skipped.Add);

    private static ExampleSubject Subject(string version, string example) =>
        new(ApiIdentity.Of("acme-payments", version), new ReviewItemKey(new OperationKey("POST /refunds"), new ItemName(example)));
}
