using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.TeamContext;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenPullRequestCommand"/> (E1.5, P-I7). A base repository the team space's settings do not allow is
/// refused first, as one the forge does not reach (<see cref="ForgeRepositoryNotFoundException"/>), so the answer never
/// tells whether another team's repository exists and nothing is approved (§11 Isolation). A repository an administrator
/// bound to another team is refused next, with <c>RepositoryOwnedByAnotherTeamException</c>, whatever the team's own
/// settings list (API ownership rule): only its team opens pull requests onto it; so is a proposal
/// about an API an administrator assigned to another team since (<c>ApiOwnedByAnotherTeamException</c>, A4.1). Then the proposal is approved through
/// the delivery gate when nobody approved it yet (refused while an item awaits a decision or a check fails, before the
/// forge is asked) and committed; then the forge opens the pull request of the approved snapshot onto the base branch,
/// from the proposal's own branch. A refusal of the forge leaves the approval as it is. The pull request opened is
/// journaled for every item it delivers, in the name of the person who opened it (E1.13; nothing on a refusal), then
/// published (<see cref="PullRequestOpened"/>) and, pinned by its number and the commit Foundry pushed, handed to the team's
/// rule of automatic merge (<see cref="ProposalPullRequestOpened"/>, E4.3); one the forge did not pin is left to a person.
/// The command returns nothing: the entry point reads the opening back with <see cref="RetrieveOpenedPullRequestQuery"/>,
/// by the same proposal.
/// </summary>
public sealed class OpenPullRequestUseCase
{
    private readonly IProposalAccess proposals;
    private readonly IUnitOfWork unitOfWork;
    private readonly IOpenPullRequestSources sources;
    private readonly IPullRequestForgeGateway forge;
    private readonly IPullRequestJournals journals;

    /// <summary>The time the forge call, the traces and the events of the opening may take once the approval is saved.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    /// <summary>
    /// A use case that traces each pull request it opened in the team space's journals (E1.13) and publishes it; whatever
    /// the journals cannot keep is logged through <paramref name="journals"/>, the opening stands.
    /// </summary>
    public OpenPullRequestUseCase(IProposalAccess proposals, IUnitOfWork unitOfWork, IOpenPullRequestSources sources,
        IPullRequestForgeGateway forge, IPullRequestJournals journals)
    {
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.sources = sources;
        this.forge = forge;
        this.journals = journals;
    }

    public async Task HandleAsync(OpenPullRequestCommand command, CancellationToken cancellationToken)
    {
        var proposal = await proposals.ToChangeAsync(command.ProposalId, command.TeamSpaceId, cancellationToken);
        if (!(await sources.SettingsOfAsync(command.TeamSpaceId, cancellationToken)).Reaches(command.Base.Repository, await sources.BoundToAsync(command.TeamSpaceId, cancellationToken)))
        {
            throw new ForgeRepositoryNotFoundException(command.Base);
        }

        var repository = command.Base.Repository;
        var owner = await sources.OwnerOfAsync(repository, cancellationToken);
        owner.RequireChangeBy(command.TeamSpaceId, repository);
        (await sources.AssignedAsync(cancellationToken)).OwnerOf(proposal.Api().Name, owner).RequireChangeBy(command.TeamSpaceId, proposal.Api());
        var writer = await sources.WriterAsync(command.TeamSpaceId, cancellationToken);
        if (!proposal.IsApproved())
        {
            var candidate = proposal.ApprovalCandidate(sources.Filter, writer);
            proposal.Approve(candidate, await sources.CheckAsync(candidate, cancellationToken));
        }

        ApprovedSnapshot snapshot = proposal.ApprovedSnapshot();
        // The commit honours the stop token before it writes: the approval is the first write.
        await unitOfWork.CommitAsync(proposal, cancellationToken);
        // The forge call, the traces and the events finish under a budget, so a stop cannot leave a pull request the forge
        // opened and Foundry recorded nothing of. A forge call may take longer than the default budget of the other writes.
        using WriteBudget budget = new(ForgeWrites);
        PullRequestDelivery delivery = PullRequestDelivery.Of(command.Base, command.ProposalId, snapshot);
        OpenedPullRequest opened = await forge.OpenAsync(delivery, budget.Token);
        await TraceAsync(proposal, command, (opened, delivery.Branches, snapshot.Files()), budget.Token);
        await journals.PublishAsync(new PullRequestOpened(delivery.Branch().Value, opened.Address.OriginalString), budget.Token);
        if (opened.Pin is { } pin)
        {
            await journals.PublishAsync(new ProposalPullRequestOpened(command.ProposalId, command.TeamSpaceId,
                new PullRequestLocation(delivery.Branches, opened.Address, pin)), budget.Token);
        }
    }

    /// <summary>
    /// Journals the opening for every item of the frozen snapshot, in the name of the person who opened it, then keeps each
    /// example it delivers in the delivered examples journal, with the person who accepted it (FR-104); an entry a journal
    /// could not keep is logged, the opening stands. A pull request the forge did not pin cannot be followed: its examples
    /// are not kept, and that is logged.
    /// </summary>
    private async Task TraceAsync(DomainProposal proposal, OpenPullRequestCommand command, (OpenedPullRequest Opened, PullRequestBranches Branches, ProposedFiles Files) delivery,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = journals.Now();
        try
        {
            foreach (ProposalItemDecided decided in proposal.JournalPullRequest(PullRequestTraces.RulingOf(command, delivery.Opened, now)))
            {
                await journals.RecordAsync(command.TeamSpaceId, decided, cancellationToken);
            }
        }
#pragma warning disable CA1031 // The journal, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            journals.JournalNotKept(command.ProposalId.Value, failed.Message);
        }

        if (PullRequestTraces.OpeningOf(delivery.Opened, delivery.Branches, now) is not { } opening)
        {
            journals.DeliveredExamplesNotPinned(command.ProposalId.Value);
            return;
        }

        await KeepDeliveredExamplesAsync(proposal, command, opening, delivery.Files, cancellationToken);
    }

    private async Task KeepDeliveredExamplesAsync(DomainProposal proposal, OpenPullRequestCommand command, PullRequestOpening opening, ProposedFiles files,
        CancellationToken cancellationToken)
    {
        try
        {
            var decisions = await journals.DecisionsAsync(command.TeamSpaceId, cancellationToken);
            foreach (ExamplePullRequestOpened opened in PullRequestTraces.Delivered(proposal, command, opening, decisions, journals.StatusesOf(files)))
            {
                await journals.DeliverAsync(command.TeamSpaceId, opened, cancellationToken);
            }
        }
#pragma warning disable CA1031 // The journal, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            journals.DeliveredExamplesNotKept(command.ProposalId.Value, failed.Message);
        }
    }
}
