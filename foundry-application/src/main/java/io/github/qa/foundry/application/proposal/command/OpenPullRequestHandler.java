package io.github.qa.foundry.application.proposal.command;

import io.github.qa.foundry.application.proposal.port.ForgeRepositoryNotFound;
import io.github.qa.foundry.application.proposal.port.OpenedPullRequest;
import io.github.qa.foundry.application.proposal.port.PullRequestForge;
import io.github.qa.foundry.application.proposal.port.UnitOfWork;
import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwner;
import io.github.qa.foundry.application.teamcontext.api.IdentifyRepositoryOwnerHandler;
import io.github.qa.foundry.application.teamcontext.api.RepositoryAccess;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.PullRequestDelivery;
import io.github.qa.foundry.domain.proposal.PullRequestLocation;
import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Optional;
import java.util.function.Consumer;

/**
 * Handles {@link OpenPullRequest} (E1.5, P-I7). A base repository the team
 * space's settings do not allow is refused first, as one the forge does not
 * reach ({@code ForgeRepositoryNotFound}), so the answer never tells whether
 * another team's repository exists and nothing is approved (§11 Isolation). A
 * repository an administrator bound to another team is refused next, with
 * {@code RepositoryOwnedByAnotherTeam}, whatever the team's own settings list
 * (API ownership rule): only its team opens pull requests onto it. Then the
 * proposal is approved through the delivery gate when nobody approved it yet
 * (refused while an item awaits a decision or a check fails, before the forge
 * is asked) and committed; then the forge opens the pull request of the
 * approved snapshot onto the base branch, from the proposal's own branch. A
 * refusal of the forge leaves the approval as it is. The pull request opened is
 * journaled for every item it delivers, in the name of the person who opened it
 * (E1.13; nothing on a refusal), then handed to the team's rule of automatic
 * merge (E4.3), pinned by its number and the commit Foundry pushed; one the
 * forge did not pin is left to a person.
 */
public final class OpenPullRequestHandler {
   private static final System.Logger LOG = System.getLogger(OpenPullRequestHandler.class.getName());
   private final ProposalRepository proposals;
   private final UnitOfWork unitOfWork;
   private final DeliveryGate gate;
   private final PullRequestForge forge;
   private final RepositoryAccess access;
   private final IdentifyRepositoryOwnerHandler owners;
   private final Consumer<ScheduleAutomaticMerge> automaticMerge;
   private final PullRequestTrace trace;

   public OpenPullRequestHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge, RepositoryAccess access, IdentifyRepositoryOwnerHandler owners) {
      this(proposals, unitOfWork, gate, forge, access, owners, opened -> {
      }, PullRequestTrace.untraced());
   }

   /**
    * A handler that traces each pull request it opened in the team space's journal
    * (E1.13) and hands it to the team's rule of automatic merge (E4.3); whatever
    * the journal or that rule cannot do is logged, the opening stands.
    */
   public OpenPullRequestHandler(ProposalRepository proposals, UnitOfWork unitOfWork, DeliveryGate gate,
         PullRequestForge forge, RepositoryAccess access, IdentifyRepositoryOwnerHandler owners,
         Consumer<ScheduleAutomaticMerge> automaticMerge, PullRequestTrace trace) {
      this.proposals = proposals;
      this.unitOfWork = unitOfWork;
      this.gate = gate;
      this.forge = forge;
      this.access = access;
      this.owners = owners;
      this.automaticMerge = automaticMerge;
      this.trace = trace;
   }

   public OpenedPullRequest handle(OpenPullRequest command) {
      Proposal proposal = proposals.find(command.proposalId(), command.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(command.proposalId()));
      if (!access.allows(command.teamSpaceId(), command.base().repository())) {
         throw new ForgeRepositoryNotFound(command.base());
      }
      RepositoryName repository = command.base().repository();
      owners.handle(new IdentifyRepositoryOwner(Optional.of(repository))).requireChangeBy(command.teamSpaceId(),
            repository);
      ApprovedSnapshot snapshot = gate.approvedForDelivery(proposal, command.teamSpaceId());
      unitOfWork.commit(proposal);
      PullRequestDelivery delivery = PullRequestDelivery.of(command.base(), command.proposalId(), snapshot);
      OpenedPullRequest opened = forge.open(delivery);
      trace.trace(proposal, command, opened);
      opened.pin().map(pin -> new PullRequestLocation(delivery.branches(), opened.address(), pin))
            .ifPresent(location -> scheduleAutomaticMerge(
                  new ScheduleAutomaticMerge(command.proposalId(), command.teamSpaceId(), location)));
      return opened;
   }

   private void scheduleAutomaticMerge(ScheduleAutomaticMerge command) {
      try {
         automaticMerge.accept(command);
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING,
               "The pull request of proposal {0} opened; the team''s rule of automatic merge could not take it: {1}",
               Printable.of(command.proposalId().value()), Printable.of(failed.getMessage()));
      }
   }
}
