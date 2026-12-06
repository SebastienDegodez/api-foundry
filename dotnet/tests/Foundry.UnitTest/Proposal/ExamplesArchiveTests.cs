using System.Text;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The export of a checked delivery (E1.6) hands out copies of its archive, which no scenario reads, and the rows of
/// AbsentProposalTest.java for the three queries of the archive and the pipeline. The approval, the download and the
/// refused export are proven by nominal-examples-zip, delivery-preview and pipeline-generation.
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
    public void AnAbsentProposalIsRefusedByEveryProposalQuery()
    {
        var absent = new ProposalId("absent-proposal");
        var nothingPacked = new NothingPacked();
        var nothingLeaves = DeliveryGates.Gate(new NothingFiltered(), new NothingChecked());

        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new DownloadExamplesArchiveUseCase(NoProposal, nothingPacked).Handle(new DownloadExamplesArchiveQuery(absent, Payments))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new ReportOperationCoverageUseCase(NoProposal).Handle(new ReportOperationCoverageQuery(absent, Payments, new ValueList<OperationKey>(new[] { new OperationKey("GET /pastry") })))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new RetrieveSourceContractUseCase(NoProposal).Handle(new RetrieveSourceContractQuery(absent, Payments))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new ReportScenarioTracesUseCase(NoProposal).Handle(new ReportScenarioTracesQuery(absent, Payments))).ProposalId);
        Assert.Equal(absent, Assert.Throws<ProposalNotFoundException>(() =>
            new ExportDeliveryUseCase(NoProposal, nothingLeaves, nothingPacked).Handle(new ExportDeliveryQuery(absent, Payments))).ProposalId);
    }

    private DeliveryGate Gate() => DeliveryGates.Gate(DeliveryGates.KeepFiles, checks);

    private void Submit() =>
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", "api-pastry-2.0",
            [new SubmittedFile(Examples, "")], [new ReviewItemDraft(List, "nominal", "nominal")]));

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
