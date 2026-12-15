using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The contract changes journal kept on disk (E1.13, §11 Audit): a delivery survives a restart, a team space reads only its
/// own file, and a line it cannot read is skipped. Real temporary directories, no double.
/// </summary>
public sealed class FileContractChangeJournalTests : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-contract-changes-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task KeepsADeliveryAcrossARestartAndReadsOnlyItsOwnTeamSpace()
    {
        var delivered = Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/44", "2026-12-04T10:00:00Z");
        var later = Delivered(ContractChange.Correction, "https://github.com/payments/order-api/pull/45", "2026-12-05T09:30:00.123Z");

        await Journal().RecordAsync(Payments, delivered, TestContext.Current.CancellationToken);
        await Journal().RecordAsync(Payments, later, TestContext.Current.CancellationToken);

        Assert.Equal([delivered, later], await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Empty(await Journal().DeliveriesAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken));
        Assert.True(File.Exists(Path.Combine(directory, "payments-team", "contract-changes.jsonl")));
    }

    [Fact]
    public async Task KeepsTheIdentifierAnOpeningWasMadeByAndReadsAnOlderLineWithoutIt()
    {
        var opened = Delivered(ContractChange.Correction, "https://github.com/payments/order-api/pull/46", "2026-12-06T08:00:00Z") with
        {
            Opening = new ContractChangeDelivered.OpenedBy("git:openapi.yaml", "sha256:abc", new BranchName("foundry/openapi")),
        };
        var file = Path.Combine(directory, Payments.Value, "contract-changes.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, """{"change":"update","file":"openapi.yaml","address":"https://github.com/payments/order-api/pull/44","reviewer":"ines","deliveredAt":"2026-12-04T10:00:00Z"}""" + "\n");

        await Journal().RecordAsync(Payments, opened, TestContext.Current.CancellationToken);

        var deliveries = await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken);
        Assert.Null(deliveries[0].Opening);
        Assert.Equal(opened, deliveries[1]);
        Assert.Empty(skipped);
    }

    [Fact]
    public async Task SkipsALineItCannotReadAndIgnoresUnknownFields()
    {
        var file = Path.Combine(directory, Payments.Value, "contract-changes.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{torn\n"
            + "{\"change\":\"merge\",\"file\":\"a\",\"address\":\"x\",\"reviewer\":\"r\",\"deliveredAt\":\"2026-12-04T10:00:00Z\"}\n"
            + "{\"change\":\"correction\",\"file\":\"openapi.yaml\",\"address\":\"x\",\"reviewer\":\" \",\"deliveredAt\":\"2026-12-04T10:00:00Z\"}\n"
            + "{\"change\":\"correction\",\"file\":\"openapi.yaml\",\"address\":\"x\",\"reviewer\":\"ines\"}\n"
            + "\n"
            + "{\"change\":\"correction\",\"file\":\"openapi.yaml\",\"address\":\"https://github.com/o/r/pull/1\","
            + "\"reviewer\":\"ines\",\"deliveredAt\":\"2026-12-04T10:00:00Z\",\"later\":1}\n");

        var read = await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken);

        Assert.Equal(["https://github.com/o/r/pull/1"], read.Select(delivered => delivered.Delivered.Address.Value));
        Assert.Equal(4, skipped.Count);
    }

    [Fact]
    public async Task KeepsDeliveriesAsynchronouslySkippingALineItCannotRead()
    {
        var token = TestContext.Current.CancellationToken;
        var delivered = Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/44", "2026-12-04T10:00:00Z");
        Assert.Empty(await Journal().DeliveriesAsync(Payments, token));
        await Journal().RecordAsync(Payments, delivered, token);
        File.AppendAllText(Path.Combine(directory, Payments.Value, "contract-changes.jsonl"), "{torn\n");

        Assert.Equal([delivered], await Journal().DeliveriesAsync(Payments, token));
        Assert.Single(skipped);
        Assert.Empty(await Journal().DeliveriesAsync(new TeamSpaceId("claims-team"), token));
    }

    [Fact]
    public async Task ALineTornByACrashIsClosedBeforeTheNextDelivery()
    {
        var file = Path.Combine(directory, Payments.Value, "contract-changes.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "{\"change\":\"correction\",\"file\":");
        var delivered = Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/44", "2026-12-04T10:00:00Z");

        await Journal().RecordAsync(Payments, delivered, TestContext.Current.CancellationToken);

        Assert.Equal([delivered], await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(2, File.ReadAllLines(file).Length);
    }

    [Fact]
    public async Task AJournalThatCannotBeReadIsRefused()
    {
        Directory.CreateDirectory(Path.Combine(directory, Payments.Value, "contract-changes.jsonl"));

        await Assert.ThrowsAnyAsync<Exception>(async () => await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AJournalLinkedOutsideTheStoreIsRefused()
    {
        var outside = Directory.CreateTempSubdirectory("foundry-outside-").FullName;
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value), outside);
            var delivered = Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/44", "2026-12-04T10:00:00Z");

            await Assert.ThrowsAsync<IOException>(async () => await Journal().RecordAsync(Payments, delivered, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFileSystemEntries(outside));
        }
        finally
        {
            Directory.Delete(outside, recursive: true);
        }
    }

    [Fact]
    public async Task ConcurrentDeliveriesAreAllKept()
    {
        await Parallel.ForAsync(0, 40, async (index, _) => await Journal().RecordAsync(Payments,
            Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/" + index, "2026-12-04T10:00:00Z"), TestContext.Current.CancellationToken));

        Assert.Equal(40, (await Journal().DeliveriesAsync(Payments, TestContext.Current.CancellationToken)).Select(delivered => delivered.Delivered.Address).Distinct().Count());
        Assert.Empty(skipped);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ABlankDirectoryIsRefused(string blank)
    {
        Assert.ThrowsAny<ArgumentException>(() => new FileContractChangeJournal(blank));
    }

    [Theory]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "delivered")]
    [InlineData("Deliveries", "teamSpaceId")]
    public async Task EveryArgumentIsRequired(string member, string parameter)
    {
        Func<Task> call = (member, parameter) switch
        {
            ("Record", "teamSpaceId") => async () => await Journal().RecordAsync(null!,
                Delivered(ContractChange.Update, "https://github.com/payments/order-api/pull/44", "2026-12-04T10:00:00Z"), TestContext.Current.CancellationToken),
            ("Record", _) => async () => await Journal().RecordAsync(Payments, null!, TestContext.Current.CancellationToken),
            _ => async () => await Journal().DeliveriesAsync(null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    private FileContractChangeJournal Journal() => new(directory, message => { lock (skipped) { skipped.Add(message); } });

    private static ContractChangeDelivered Delivered(ContractChange change, string address, string at) => new(
        new ChangedContract(change, new DocumentPath("openapi.yaml")),
        new ContractChangeDelivered.DeliveredBy(new PullRequestAddress(address),
            new DecisionStamp(new Reviewer("ines"), DateTimeOffset.Parse(at, CultureInfo.InvariantCulture))));
}
