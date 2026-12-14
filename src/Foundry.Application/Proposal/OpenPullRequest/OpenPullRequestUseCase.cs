using Foundry.Application.Shared;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.TeamContext;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="OpenPullRequestCommand"/> (E1.5, P-I7). A base repository the team space's settings do not allow is
/// refused first, as one the forge does not reach (<see cref="ForgeRepositoryNotFoundException"/>), so the answer never
/// tells whether another team's repository exists and nothing is approved (§11 Isolation). A repository an administrator
/// bound to another team is refused next, with <c>RepositoryOwnedByAnotherTeamException</c>, whatever the team's own
/// settings list (API ownership rule): only its team opens pull requests onto it. Then the proposal is approved through
/// the delivery gate when nobody approved it yet (refused while an item awaits a decision or a check fails, before the
/// forge is asked) and committed; then the forge opens the pull request of the approved snapshot onto the base branch,
/// from the proposal's own branch. A refusal of the forge leaves the approval as it is. The pull request opened is
/// journaled for every item it delivers, in the name of the person who opened it (E1.13; nothing on a refusal), then
/// handed to the team's rule of automatic merge (E4.3), pinned by its number and the commit Foundry pushed; one the
/// forge did not pin is left to a person.
/// </summary>
public sealed class OpenPullRequestUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDeliverySources deliveries;
    private readonly IPullRequestForgeGateway forge;
    private readonly ITeamRepositoryReads reads;
    private readonly IRepositoryOwners owners;
    private readonly Func<ScheduleAutomaticMergeCommand, CancellationToken, Task> automaticMerge;
    private readonly IPullRequestJournals journals;
    private readonly IPullRequestLog log;

    /// <summary>The time the forge call, the traces and the first save of the merge scheduling may take once the approval is saved.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromSeconds(30);

    /// <summary>
    /// A use case that traces each pull request it opened in the team space's journal (E1.13) and hands it to the team's
    /// rule of automatic merge (E4.3); whatever the journal or that rule cannot do is logged to <paramref name="log"/>, the
    /// opening stands.
    /// </summary>
    public OpenPullRequestUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDeliverySources deliveries,
        IPullRequestForgeGateway forge, ITeamRepositoryReads reads, IRepositoryOwners owners,
        Func<ScheduleAutomaticMergeCommand, CancellationToken, Task> automaticMerge, IPullRequestJournals journals, IPullRequestLog log)
    {
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.deliveries = deliveries;
        this.forge = forge;
        this.reads = reads;
        this.owners = owners;
        this.automaticMerge = automaticMerge;
        this.journals = journals;
        this.log = log;
    }

    public async ValueTask<OpenedPullRequest> HandleAsync(OpenPullRequestCommand command, CancellationToken cancellationToken)
    {
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        if (!(await reads.SettingsOfAsync(command.TeamSpaceId, cancellationToken)).Reaches(command.Base.Repository, () => reads.BoundTo(command.TeamSpaceId)))
        {
            throw new ForgeRepositoryNotFoundException(command.Base);
        }

        var repository = command.Base.Repository;
        (await owners.OwnerOfAsync(repository, cancellationToken)).RequireChangeBy(command.TeamSpaceId, repository);
        var writer = await deliveries.WriterAsync(command.TeamSpaceId, cancellationToken);
        if (!proposal.IsApproved())
        {
            var candidate = proposal.ApprovalCandidate(deliveries.Filter, writer);
            proposal.Approve(candidate, await deliveries.CheckAsync(candidate, cancellationToken));
        }

        ApprovedSnapshot snapshot = proposal.ApprovedSnapshot();
        cancellationToken.ThrowIfCancellationRequested();
        await unitOfWork.CommitAsync(proposal, cancellationToken);
        // The approval is the first write: the forge call, the traces and the first save of the merge scheduling finish
        // under a budget, so a stop cannot leave a pull request the forge opened and Foundry recorded nothing of. A forge
        // call may take longer than the default budget of the other writes.
        using WriteBudget budget = new(ForgeWrites);
        PullRequestDelivery delivery = PullRequestDelivery.Of(command.Base, command.ProposalId, snapshot);
        OpenedPullRequest opened = await forge.OpenAsync(delivery, budget.Token);
        await TraceAsync(proposal, command, (opened, delivery.Branches, snapshot.Files()), budget.Token);
        if (opened.Pin is { } pin)
        {
            await ScheduleAutomaticMergeAsync(new ScheduleAutomaticMergeCommand(command.ProposalId, command.TeamSpaceId,
                new PullRequestLocation(delivery.Branches, opened.Address, pin)), budget.Token);
        }

        return opened;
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
            log.JournalNotKept(command.ProposalId.Value, failed.Message);
        }

        if (PullRequestTraces.OpeningOf(delivery.Opened, delivery.Branches, now) is not { } opening)
        {
            log.DeliveredExamplesNotPinned(command.ProposalId.Value);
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
            log.DeliveredExamplesNotKept(command.ProposalId.Value, failed.Message);
        }
    }

    private async Task ScheduleAutomaticMergeAsync(ScheduleAutomaticMergeCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await automaticMerge(command, cancellationToken);
        }
#pragma warning disable CA1031 // The team's rule, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            log.AutomaticMergeNotTaken(command.ProposalId.Value, failed.Message);
        }
    }
}
