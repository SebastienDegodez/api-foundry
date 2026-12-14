using System.Text;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;

namespace Foundry.UnitTest.Proposal;

/// <summary>
/// The export of a checked delivery (E1.6) hands out copies of its archive, which no scenario reads, and an absent
/// proposal for the three queries of the archive and the pipeline. The approval, the download and the refused export
/// are proven by nominal-examples-zip, delivery-preview and pipeline-generation.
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

    private IDeliverySources Gate() => DeliveryGates.Sources(DeliveryGates.KeepFiles, checks);

    private void Submit() =>
        new SubmitProposalUseCase(proposals).Handle(new SubmitProposalCommand(Pastry.Value, Payments, "API Pastry", "2.0", "api-pastry-2.0",
            [new SubmittedFile(Examples, "")], [new ReviewItemDraft(List, "nominal", "nominal")]));

    /// <summary>The repository of AbsentProposalTest: it holds no proposal and fails if anything is saved.</summary>
    private sealed class NoProposalRepository : IProposalRepository
    {
        public IReadOnlyList<Foundry.Domain.Proposal.Proposal> AllIn(TeamSpaceId teamSpaceId) => [];

        public Foundry.Domain.Proposal.Proposal? Find(ProposalId id, TeamSpaceId teamSpaceId) => null;

        public void Save(Foundry.Domain.Proposal.Proposal proposal) => throw new InvalidOperationException("nothing is saved for an absent proposal");

        public ValueTask<IReadOnlyList<Foundry.Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<Foundry.Domain.Proposal.Proposal>>([]);

        public ValueTask<Foundry.Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<Foundry.Domain.Proposal.Proposal?>(null);

        public ValueTask SaveAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("nothing is saved for an absent proposal");
    }

    private sealed class NothingFiltered : IRejectionFilter
    {
        public ProposedFiles WithoutRejected(ProposedFiles files, IReadOnlyList<ReviewItemKey> rejected) =>
            throw new InvalidOperationException("nothing is filtered for an absent proposal");
    }

    private sealed class NothingChecked : IAsyncDeliveryChecks
    {
        public CheckReport Check(DeliveryCandidate candidate) => throw new InvalidOperationException("nothing is checked for an absent proposal");
    }

    private sealed class NothingPacked : IArchiveWriterGateway
    {
        public byte[] Pack(ProposedFiles files) => throw new InvalidOperationException("nothing is packed for an absent proposal");

        public ValueTask<byte[]> PackAsync(ProposedFiles files, CancellationToken cancellationToken) => ValueTask.FromException<byte[]>(new InvalidOperationException("nothing is packed for an absent proposal"));
    }
}
