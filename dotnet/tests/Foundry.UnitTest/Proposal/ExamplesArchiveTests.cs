using System.Text;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The archive of an approved proposal and the export of a checked delivery (E1.5, E1.6): through the use cases, the
/// archive writer a double that answers the paths as bytes (the Java <c>FixedArchiveWriter</c>). The proposal is approved
/// through the delivery gate, where the scenarios go through <c>ApproveProposalHandler</c> (EP-011-S11 proposal half). The
/// rows of AbsentProposalTest.java for the three queries of this half are here.
/// </summary>
public sealed class ExamplesArchiveTests
{
    private static readonly ProposalId Pastry = new("proposal-archive");
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly OperationKey List = new("GET /pastries");
    private static readonly string Examples = "examples/api-pastry-2.0.examples.yaml";

    private readonly InMemoryProposalRepository proposals = new();
    private static readonly IProposalRepository NoProposal = new NoProposalRepository();

    private readonly ScriptedDeliveryChecks checks = new();

    [Fact]
    public void NoArchiveIsOfferedBeforeTheApproval()
    {
        Submit();

        Assert.Throws<ArchiveUnavailableException>(() => Download().Handle(new DownloadExamplesArchiveQuery(Pastry, Payments)));
    }

    [Fact]
    public void TheApprovedArchiveHoldsTheFilesOfTheSnapshotInOrder()
    {
        Submit();
        Accept();
        Gate().Approve(proposals.Find(Pastry, Payments)!, Payments);

        var archive = Download().Handle(new DownloadExamplesArchiveQuery(Pastry, Payments));

        Assert.Equal(new ArchiveName("api-pastry-2.0-examples.zip"), archive.ArchiveName);
        Assert.Equal([Examples], archive.Entries);
        Assert.Equal(Examples, Encoding.UTF8.GetString(archive.Content.Span));
    }

    [Fact]
    public void TheExportHoldsACopyOfTheArchiveAndTheCheckedFiles()
    {
        Submit();

        var export = new ExportDeliveryUseCase(proposals, Gate(), new FixedArchiveWriter()).Handle(new ExportDeliveryQuery(Pastry, Payments));

        Assert.Equal([Examples], export.Files.Select(file => file.Path));
        var archive = export.Archive();
        archive[0] = 0;
        Assert.Equal(Examples, Encoding.UTF8.GetString(export.Archive()));
    }

    [Fact]
    public void AFailingCheckRefusesTheExport()
    {
        Submit();
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.UnknownProperty, Examples, "comment"));

        var refusal = Assert.Throws<DeliveryBlockedException>(() =>
            new ExportDeliveryUseCase(proposals, Gate(), new FixedArchiveWriter()).Handle(new ExportDeliveryQuery(Pastry, Payments)));

        Assert.Equal([DeliveryCheck.ApiExamplesValid], refusal.Failed().Select(result => result.Check));
    }

    [Fact]
    public void AnAbsentProposalIsRefusedByTheThreeQueries()
    {
        var absent = new ProposalId("absent-proposal");
        var nothingPacked = new NothingPacked();
        var nothingLeaves = DeliveryGates.Gate(new NothingFiltered(), new NothingChecked());

        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new DownloadExamplesArchiveUseCase(NoProposal, nothingPacked).Handle(new DownloadExamplesArchiveQuery(absent, Payments))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new ReportOperationCoverageUseCase(NoProposal).Handle(new ReportOperationCoverageQuery(absent, Payments, new ValueList<OperationKey>(new[] { new OperationKey("GET /pastry") })))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new ExportDeliveryUseCase(NoProposal, nothingLeaves, nothingPacked).Handle(new ExportDeliveryQuery(absent, Payments))).ProposalId);
    }

    private DownloadExamplesArchiveUseCase Download() => new(proposals, new FixedArchiveWriter());

    private DeliveryGate Gate() => DeliveryGates.Gate(DeliveryGates.KeepFiles, checks);

    private void Submit() =>
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", "api-pastry-2.0",
            [new SubmittedFile(Examples, "")], [new ReviewItemDraft(List, "nominal", "nominal")]));

    private void Accept()
    {
        var proposal = proposals.Find(Pastry, Payments)!;
        proposal.Decide(new ReviewItemKey(List, new ItemName("nominal")),
            new Ruling(Verdict.Accepted(), new DecisionStamp(new Reviewer("Claire"), DateTimeOffset.Parse("2026-11-16T10:30:00Z", System.Globalization.CultureInfo.InvariantCulture))));
        proposals.Save(proposal);
    }

    /// <summary>The repository of AbsentProposalTest: it holds no proposal and fails if anything is saved.</summary>
    private sealed class NoProposalRepository : IProposalRepository
    {
        public IReadOnlyList<Foundry.Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) => [];

        public Foundry.Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) => null;

        public void Save(Foundry.Domain.Proposal.Proposal proposal) => throw new InvalidOperationException("nothing is saved for an absent proposal");
    }

    private sealed class NothingFiltered : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) =>
            throw new InvalidOperationException("nothing is filtered for an absent proposal");
    }

    private sealed class NothingChecked : IDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate) => throw new InvalidOperationException("nothing is checked for an absent proposal");
    }

    private sealed class NothingPacked : IArchiveWriterGateway
    {
        public byte[] Pack(ProposedFiles files) => throw new InvalidOperationException("nothing is packed for an absent proposal");
    }
}
