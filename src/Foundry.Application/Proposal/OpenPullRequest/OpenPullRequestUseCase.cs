using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.TeamContext;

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
    private readonly DeliveryGate gate;
    private readonly IDeliverySources deliveries;
    private readonly IPullRequestForgeGateway forge;
    private readonly ITeamRepositoryReads reads;
    private readonly IRepositoryOwners owners;
    private readonly Action<ScheduleAutomaticMergeCommand> automaticMerge;
    private readonly PullRequestTrace trace;
    private readonly IPullRequestLog log;

    public OpenPullRequestUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, DeliveryGate gate, IDeliverySources deliveries,
        IPullRequestForgeGateway forge, ITeamRepositoryReads reads, IRepositoryOwners owners)
        : this(proposals, unitOfWork, gate, deliveries, forge, reads, owners, _ => { }, PullRequestTrace.Untraced())
    {
    }

    /// <summary>
    /// A use case that traces each pull request it opened in the team space's journal (E1.13) and hands it to the team's
    /// rule of automatic merge (E4.3); whatever the journal or that rule cannot do is logged, the opening stands.
    /// </summary>
    public OpenPullRequestUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, DeliveryGate gate, IDeliverySources deliveries,
        IPullRequestForgeGateway forge, ITeamRepositoryReads reads, IRepositoryOwners owners,
        Action<ScheduleAutomaticMergeCommand> automaticMerge, PullRequestTrace trace)
        : this(proposals, unitOfWork, gate, deliveries, forge, reads, owners, automaticMerge, trace, new NoPullRequestLog())
    {
    }

    /// <summary>The same use case, whose rule of automatic merge tells <paramref name="log"/> what it could not take.</summary>
    public OpenPullRequestUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, DeliveryGate gate, IDeliverySources deliveries,
        IPullRequestForgeGateway forge, ITeamRepositoryReads reads, IRepositoryOwners owners,
        Action<ScheduleAutomaticMergeCommand> automaticMerge, PullRequestTrace trace, IPullRequestLog log)
    {
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.gate = gate;
        this.deliveries = deliveries;
        this.forge = forge;
        this.reads = reads;
        this.owners = owners;
        this.automaticMerge = automaticMerge;
        this.trace = trace;
        this.log = log;
    }

    public OpenedPullRequest Handle(OpenPullRequestCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        if (!reads.SettingsOf(command.TeamSpaceId).Reaches(command.Base.Repository, () => reads.BoundTo(command.TeamSpaceId)))
        {
            throw new ForgeRepositoryNotFoundException(command.Base);
        }

        var repository = command.Base.Repository;
        owners.OwnerOf(repository).RequireChangeBy(command.TeamSpaceId, repository);
        ApprovedSnapshot snapshot = gate.ApprovedForDelivery(proposal, deliveries.Writer(command.TeamSpaceId));
        unitOfWork.Commit(proposal);
        PullRequestDelivery delivery = PullRequestDelivery.Of(command.Base, command.ProposalId, snapshot);
        OpenedPullRequest opened = forge.Open(delivery);
        trace.Trace(proposal, command, opened, delivery.Branches, snapshot.Files());
        if (opened.Pin is { } pin)
        {
            ScheduleAutomaticMerge(new ScheduleAutomaticMergeCommand(command.ProposalId, command.TeamSpaceId,
                new PullRequestLocation(delivery.Branches, opened.Address, pin)));
        }

        return opened;
    }

    private void ScheduleAutomaticMerge(ScheduleAutomaticMergeCommand command)
    {
        try
        {
            automaticMerge(command);
        }
#pragma warning disable CA1031 // The team's rule, whatever the reason it fails, never fails an opened pull request.
        catch (Exception failed) when (failed is not OutOfMemoryException)
#pragma warning restore CA1031
        {
            log.AutomaticMergeNotTaken(command.ProposalId.Value, failed.Message);
        }
    }
}
