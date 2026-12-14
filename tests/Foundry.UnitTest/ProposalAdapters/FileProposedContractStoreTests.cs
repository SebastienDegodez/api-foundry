using System.Globalization;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposal;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The proposed contracts kept on disk (FR-107, decision Q3): a contract and its decision survive a restart, a new contract
/// never overwrites one kept, a decision on a contract changed meanwhile is refused, a team space reads only its own
/// contracts, an id that is no digest names no document, a document it cannot read is skipped and told, and a link is
/// refused. Real temporary directories, no double.
/// </summary>
public sealed class FileProposedContractStoreTests : IDisposable
{
    private const string Id = "0f4c2a9e7b1d3c5f8a6e2b4d9c1f7a3e5b8d2c6f0a9e4b1d7c3f5a8e2b6d4c90";

    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly DateTimeOffset ProposedAt = At("2026-12-09T10:00:00Z");
    private static readonly DecisionStamp InesAt1420 = new(new Reviewer("Inès"), At("2026-12-11T14:20:00Z"));

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-proposed-contracts-").FullName;
    private readonly List<string> skipped = [];

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task KeepsAContractAndItsDecisionAcrossARestartAndReadsOnlyItsOwnTeamSpace()
    {
        await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken);
        var found = (await Store().FindAsync(new ProposedContractId(Id), Payments, TestContext.Current.CancellationToken))!;
        found.Reject(new DecisionReason("legacy"), InesAt1420);
        await Store().SaveAsync(found, TestContext.Current.CancellationToken);

        var read = Recorded((await Store().FindAsync(new ProposedContractId(Id), Payments, TestContext.Current.CancellationToken))!);

        Assert.Equal(Recorded(found), read);
        Assert.Equal(new Ruling(Verdict.Rejected(new DecisionReason("legacy")), InesAt1420), read.Timeline!.Ruling);
        Assert.Null(await Store().FindAsync(new ProposedContractId(Id), new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken));
        Assert.Empty(await Store().AllInAsync(new TeamSpaceId("claims-team"), TestContext.Current.CancellationToken));
        Assert.Single(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ANewContractNeverOverwritesOneKeptAndADecisionOnAContractChangedMeanwhileIsRefused()
    {
        await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken);
        var first = (await Store().FindAsync(new ProposedContractId(Id), Payments, TestContext.Current.CancellationToken))!;
        var second = (await Store().FindAsync(new ProposedContractId(Id), Payments, TestContext.Current.CancellationToken))!;
        first.Accept(InesAt1420);
        await Store().SaveAsync(first, TestContext.Current.CancellationToken);

        await Store().SaveAsync(Proposed("another-flow"), TestContext.Current.CancellationToken);
        second.Reject(DecisionReason.None(), InesAt1420);

        await Assert.ThrowsAsync<ProposalChangedMeanwhileException>(async () => await Store().SaveAsync(second, TestContext.Current.CancellationToken));
        var kept = Recorded((await Store().FindAsync(new ProposedContractId(Id), Payments, TestContext.Current.CancellationToken))!);
        Assert.Equal((new TrafficFlowName("payment-webhooks"), Verdict.Accepted()), (kept.Content!.Flow.Name, kept.Timeline!.Ruling!.Verdict));
    }

    [Theory]
    [InlineData("")]
    [InlineData("../claims-team/proposed-contracts/" + Id)]
    [InlineData("0F4C2A9E7B1D3C5F8A6E2B4D9C1F7A3E5B8D2C6F0A9E4B1D7C3F5A8E2B6D4C90")]
    public async Task AnIdThatIsNoDigestNamesNoDocument(string id)
    {
        await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken);

        Assert.Null(await Store().FindAsync(new ProposedContractId(id), Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(async () => await Store().SaveAsync(ProposedContract.Propose(new ProposedContractId(id), Payments, Content("x"), ProposedAt), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SkipsADocumentItCannotReadAndTellsWhy()
    {
        await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken);
        var folder = Path.Combine(directory, Payments.Value, "proposed-contracts");
        File.WriteAllText(Path.Combine(folder, new string('a', 64) + ".json"), "{torn");
        File.WriteAllText(Path.Combine(folder, new string('b', 64) + ".json"), "{\"id\":\"" + new string('b', 64) + "\"}");

        Assert.Single(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(2, skipped.Count);
        Assert.All(skipped, reason => Assert.StartsWith("Skipped the unreadable proposed contract", reason, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RefusesToWriteThroughALink()
    {
        var elsewhere = Directory.CreateTempSubdirectory("foundry-elsewhere-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(directory, Payments.Value));
            Directory.CreateSymbolicLink(Path.Combine(directory, Payments.Value, "proposed-contracts"), elsewhere);

            await Assert.ThrowsAsync<IOException>(async () => await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(elsewhere));
            Assert.Empty(await Store().AllInAsync(Payments, TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    /// <summary>EP-001-S15: the team spaces keeping proposed contracts, for the catalogue; a folder naming no team space or a link is none.</summary>
    [Fact]
    public async Task ListsTheTeamSpacesKeepingProposedContractsInOrdinalOrder()
    {
        Assert.Empty(await new FileProposedContractStore(Path.Combine(directory, "absent")).TeamSpacesAsync(TestContext.Current.CancellationToken));
        await Store().SaveAsync(Proposed("payment-webhooks"), TestContext.Current.CancellationToken);
        await Store().SaveAsync(ProposedContract.Propose(new ProposedContractId(Id), new TeamSpaceId("claims-team"), Content("claims-flow"), ProposedAt), TestContext.Current.CancellationToken);
        Directory.CreateDirectory(Path.Combine(directory, "orders-team", "audits"));
        Directory.CreateDirectory(Path.Combine(directory, ".catalogue", "proposed-contracts"));
        Directory.CreateSymbolicLink(Path.Combine(directory, "linked-team"), Path.Combine(directory, "payments-team"));

        Assert.Equal([new TeamSpaceId("claims-team"), new TeamSpaceId("payments-team")], await Store().TeamSpacesAsync(TestContext.Current.CancellationToken));
    }

    private FileProposedContractStore Store() => new(directory, skipped.Add);

    private static ProposedContract Proposed(string flow) => ProposedContract.Propose(new ProposedContractId(Id), Payments, Content(flow), ProposedAt);

    private static ProposedContractContent Content(string flow) => new(
        new ProposedFlow(new TrafficFlowName(flow), new ItemName(flow + ".openapi.yaml")),
        new ContractStructure(
            new ProposedOperations([new ProposedOperation(
                new OperationRoute(new RouteMethod("POST"), new RoutePath("/webhooks/settlements")),
                new OperationEvidence(new CallsSeen(230), new ProposedFields([
                    new ProposedField(new FieldPlacement(new BodyPlace("request"), new BodyPath("iban")),
                        new FieldSchema(FieldPresence.Required, new FieldTypes([new FieldType("string")]))),
                    new ProposedField(new FieldPlacement(new BodyPlace("response 202"), new BodyPath("reference")),
                        new FieldSchema(FieldPresence.Optional, new FieldTypes([new FieldType("string"), new FieldType("integer")]))),
                ])))]),
            new DocumentText("openapi: 3.1.0\n")));

    private static Recording Recorded(ProposedContract contract)
    {
        var recording = new Recording();
        contract.RecordTo(recording);
        return recording;
    }

    private static DateTimeOffset At(string instant) => DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture);

    /// <summary>What a contract tells about itself, compared field by field.</summary>
    private sealed record Recording : IProposedContractRecording
    {
        public (ProposedContractId, TeamSpaceId)? Identified { get; private set; }

        public ProposedContractContent? Content { get; private set; }

        public ReviewTimeline? Timeline { get; private set; }

        public void Identity(ProposedContractId id, TeamSpaceId teamSpaceId) => Identified = (id, teamSpaceId);

        void IProposedContractRecording.Content(ProposedContractContent content) => Content = content;

        void IProposedContractRecording.Timeline(ReviewTimeline timeline) => Timeline = timeline;
    }
}
